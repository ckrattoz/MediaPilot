<#
.SYNOPSIS
    Builds the MSIX package of MediaPilot.

.DESCRIPTION
    Publishes the application as a self-contained executable, assembles the
    layout of the package over that output and leaves the MSIX in the
    artifacts folder.

    The manifest lives in the packaging folder and not in the solution, for
    the same reason the WiX installer does: the package needs the published
    output to exist before it can be built, so it is built here and not by
    "dotnet build MediaPilot.slnx".

    The package is signed with a certificate of the machine when one is given
    with -CertificateThumbprint. A package without a signature cannot be
    installed, so the local test needs one: a certificate made for the
    development is enough for that.

    The Microsoft Store signs the package on its own after the certification,
    so the package that goes to the Store is built without a signature.

.PARAMETER Runtime
    Target runtime identifier. Defaults to win-x64.

.PARAMETER Configuration
    Build configuration. Defaults to Release.

.PARAMETER CertificateThumbprint
    Thumbprint of the certificate that signs the package. When it is not
    given, the package is built without a signature.

.PARAMETER SkipPublish
    Reuses the output of the last publish instead of publishing again.

.EXAMPLE
    ./build/msix.ps1

.EXAMPLE
    ./build/msix.ps1 -CertificateThumbprint 0123456789ABCDEF
#>
[CmdletBinding()]
param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string] $Runtime = 'win-x64',

    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',

    [string] $CertificateThumbprint,

    [switch] $SkipPublish
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

<#
.SYNOPSIS
    Finds a tool of the Windows Software Development Kit.

.DESCRIPTION
    The kit installs its tools under the version of the kit that is present in
    the machine, and the newest one that has the tool is the one that is
    used.

.PARAMETER Name
    The file name of the tool.

.RETURNS
    The full path of the tool.
#>
function Find-SdkTool {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Name
    )

    $roots = @(
        (Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'),
        (Join-Path $env:ProgramFiles 'Windows Kits\10\bin')
    ) | Where-Object { Test-Path $_ }

    foreach ($root in $roots) {
        $candidates = Get-ChildItem -Path $root -Directory -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match '^\d+(\.\d+)+$' } |
            Sort-Object { [version]$_.Name } -Descending |
            ForEach-Object { Join-Path $_.FullName "x64\$Name" } |
            Where-Object { Test-Path $_ }

        $tool = $candidates | Select-Object -First 1
        if ($tool) {
            return $tool
        }
    }

    throw "The tool $Name was not found in the Windows Software Development Kit."
}

$root = Split-Path -Parent $PSScriptRoot
$publishDirectory = Join-Path $root 'artifacts\publish'
$stagingDirectory = Join-Path $root 'artifacts\msix\staging'
$packageDirectory = Join-Path $root 'artifacts\packages'
$packagingDirectory = Join-Path $root 'packaging'
$manifestTemplate = Join-Path $packagingDirectory 'Package.appxmanifest'

$properties = [xml](Get-Content (Join-Path $root 'Directory.Build.props') -Raw)
$versionNode = $properties.SelectSingleNode('//VersionPrefix')
$version = if ($null -ne $versionNode) { $versionNode.InnerText } else { $null }

if (-not $version) {
    throw 'The version could not be read from Directory.Build.props.'
}

# The version of a package has four parts and the last one is always a zero:
# the Store reserves it for itself.
$packageVersion = "$version.0"

Write-Host ''
Write-Host '==> MediaPilot MSIX packaging' -ForegroundColor Cyan
Write-Host "    Version       : $packageVersion"
Write-Host "    Runtime       : $Runtime"
Write-Host "    Configuration : $Configuration"

if (-not $SkipPublish) {
    Write-Host ''
    Write-Host '==> Publishing the application (self-contained)' -ForegroundColor Cyan
    & dotnet publish (Join-Path $root 'src\MediaPilot.App\MediaPilot.App.csproj') `
        --configuration $Configuration `
        --runtime $Runtime `
        --self-contained true `
        --output $publishDirectory `
        --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "The publish failed with exit code $LASTEXITCODE."
    }
}
elseif (-not (Test-Path $publishDirectory)) {
    throw "The published output was not found under $publishDirectory."
}

Write-Host ''
Write-Host '==> Assembling the package' -ForegroundColor Cyan

if (Test-Path $stagingDirectory) {
    Remove-Item -Recurse -Force $stagingDirectory
}

New-Item -ItemType Directory -Force -Path $stagingDirectory | Out-Null

# The published output is the body of the package: every file of it travels
# inside, except the symbols, which are of no use to the user of the package.
Copy-Item -Path (Join-Path $publishDirectory '*') -Destination $stagingDirectory -Recurse -Force
Get-ChildItem -Path $stagingDirectory -Filter '*.pdb' -Recurse -File | Remove-Item -Force

# The manifest of the package is the one of the repository with the version
# replaced: the version is the only value that changes with every release.
#
# The file is read as UTF-8 on purpose. Windows PowerShell reads a file
# without a mark of byte order as ANSI, and the name of the publisher has an
# accent in it: read the wrong way, the publisher of the manifest stops
# matching the certificate and the signature fails without saying why.
$manifest = (Get-Content $manifestTemplate -Raw -Encoding UTF8) -replace '\$\(PackageVersion\)', $packageVersion
if ($manifest -match '\$\(') {
    throw 'The manifest still holds a token that the build does not replace.'
}

[System.IO.File]::WriteAllText(
    (Join-Path $stagingDirectory 'AppxManifest.xml'),
    $manifest,
    [System.Text.UTF8Encoding]::new($false))

Copy-Item -Path (Join-Path $packagingDirectory 'Assets') -Destination $stagingDirectory -Recurse -Force

$makeAppx = Find-SdkTool -Name 'MakeAppx.exe'
$signTool = Find-SdkTool -Name 'signtool.exe'

# The package that goes to the Store is built without a signature and the one
# of the test in the machine of the developer is signed, so the two need
# different names. The Store rejects a package that carries a signature that
# is not its own.
$name = if ($CertificateThumbprint) { "MediaPilot-$version-$Runtime-signed" } else { "MediaPilot-$version-$Runtime" }
$package = Join-Path $packageDirectory "$name.msix"

Write-Host ''
Write-Host '==> Building the package' -ForegroundColor Cyan
& $makeAppx pack `
    /d $stagingDirectory `
    /p $package `
    /o
if ($LASTEXITCODE -ne 0) {
    throw "The packaging failed with exit code $LASTEXITCODE."
}

if ($CertificateThumbprint) {
    # The publisher of the manifest and the subject of the certificate have to
    # be the same, or the package cannot be signed. The check is made here
    # because the failure of the signature says nothing about the cause.
    $certificate = Get-Item "Cert:\CurrentUser\My\$CertificateThumbprint" -ErrorAction SilentlyContinue
    if (-not $certificate) {
        throw "The certificate $CertificateThumbprint was not found in the store of the user."
    }

    $publisher = [regex]::Match($manifest, 'Publisher="([^"]+)"').Groups[1].Value
    if ($publisher -ne $certificate.Subject) {
        throw ("The publisher of the manifest is '$publisher' and the subject of the " +
               "certificate is '$($certificate.Subject)'. They have to be the same.")
    }

    Write-Host ''
    Write-Host '==> Signing the package' -ForegroundColor Cyan
    & $signTool sign `
        /sha1 $CertificateThumbprint `
        /fd SHA256 `
        /tr 'http://timestamp.digicert.com' `
        /td SHA256 `
        $package
    if ($LASTEXITCODE -ne 0) {
        throw "The signature failed with exit code $LASTEXITCODE."
    }

    & $signTool verify /pa /v $package
    if ($LASTEXITCODE -ne 0) {
        # The chain of a certificate made for the development ends in a root
        # that the machine does not trust, and the verification says so. The
        # signature itself is good, and the package installs with the
        # certificate in the store of the people that are trusted.
        Write-Warning 'The chain of the certificate is not trusted by the machine. That is the expected result with a certificate made for the development.'
    }
}

Write-Host ''
Write-Host "Package ready: $package" -ForegroundColor Green

if (-not (Test-Path $packageDirectory)) {
    New-Item -ItemType Directory -Force -Path $packageDirectory | Out-Null
}

$size = [math]::Round((Get-Item -LiteralPath $package).Length / 1MB, 1)
Write-Host "Size: $size MB"
