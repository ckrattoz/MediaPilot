# The Microsoft Store

MediaPilot is published in the Microsoft Store as an MSIX package, and it is
also published as an MSI that anybody can download from the GitHub release of
the project. The two channels carry the same program and the same version.

| Channel | Package | Signature | Update |
| --- | --- | --- | --- |
| Microsoft Store | `.msix` | Microsoft, after the certification | The Store delivers it |
| GitHub release | `.msi` | None | The visitor downloads it |

The MSI is not signed because a certificate of a certification authority costs
money and the project does not pay for one. The package of the Store is signed
by Microsoft, so the visitor of the Store never sees the warning of Windows.
The page says so, and the notice of the download applies to the MSI only.

## The identity of the package

Three values come from the account of Partner Center and they are written in
the manifest of the package:

| Value | Where | Notes |
| --- | --- | --- |
| Package identity name | `Identity/@Name` | `CKRATTOZ.MediaPilot`, the name that was reserved in Partner Center |
| Publisher | `Identity/@Publisher` | `CN=97D58431-B88A-4655-B671-3B17D62D59B1`, the value that Partner Center assigned. The Store refuses a submission whose manifest does not match it |
| Publisher display name | `Properties/@PublisherDisplayName` | `CKRATTOZ`, the name that the visitor reads |

The publisher is also the subject of the certificate that signs the package
when it is signed outside the Store, so the two have to be the same string.

The version is the only value that changes with every release. The manifest
holds the token `$(PackageVersion)` and the build replaces it with the four
parts of the version: the last one is always a zero, because the Store
reserves it for itself.

## The tooling

The package is built with the Windows Software Development Kit and it does not
need Visual Studio:

| Tool | What it does |
| --- | --- |
| `MakeAppx.exe` | Builds the package over the published output |
| `SignTool.exe` | Signs it and checks the signature |
| `dotnet publish` | Publishes the application as a self-contained executable |

The manifest is written by hand in `packaging/Package.appxmanifest`, for the
same reason the WiX installer is a project outside the solution: the package
needs the published output to exist before it can be built, so it is built by
`build/msix.ps1` and not by `dotnet build MediaPilot.slnx`.

## Building the package

```powershell
./build/msix.ps1
```

The script publishes the application, assembles the layout of the package,
builds it and leaves it in `artifacts/packages/`. The package of the Store is
built **without a signature**, because the Store signs it after the
certification.

For the installation in the machine of the developer, the package is signed
with a certificate of the machine:

```powershell
./build/msix.ps1 -CertificateThumbprint 0123456789ABCDEF
```

The two packages have different names, because the Store rejects a package
that carries a signature that is not its own:

| Package | Name | Where it goes |
| --- | --- | --- |
| Without a signature | `MediaPilot-<version>-win-x64.msix` | The submission to the Store |
| Signed | `MediaPilot-<version>-win-x64-signed.msix` | The test in the machine of the developer |

### Two traps of Windows PowerShell

- The manifest is read as **UTF-8** on purpose. PowerShell reads a file
  without a mark of byte order as ANSI, and the publisher can hold an accent:
  read the wrong way, the publisher stops matching the certificate and the
  signature fails without saying why. The script also compares the publisher of
  the manifest with the subject of the certificate before it signs, so the
  cause is clear when it does not match.
- The package cannot be installed **without a signature**. Windows rejects the
  activation of an executable in a package without one, so a test in the
  machine of the developer needs a certificate that the machine trusts.

### Trusting the certificate of the development

The service that installs the packages validates the chain against the store
of the **machine**, so the root of the certificate has to be trusted there,
and that needs a PowerShell with administrator rights:

```powershell
certutil -addstore Root "%TEMP%\mp-dev-store.cer"
```

The certificate of the development is made for the publisher of the package,
because the subject of the certificate and the publisher of the manifest have
to be the same string. It is exported to `%TEMP%\mp-dev-store.cer`, and that
file is what the command trusts.

## The assets of the package

The logos of the package, the icon of the listing and the artwork of the
listing come from the master of the mark, which is code:

```powershell
dotnet run --project tools/MediaPilot.Brand/MediaPilot.Brand.csproj -c Release -- store <repository>
```

The command writes the logos of the package under `packaging/Assets/` and the
images of the listing under `store/listing/`. The files are versioned, like the
other files that the master of the mark writes.

## What MSIX changes in the program

A package gives the application an identity, and that identity comes with a
container. Windows copies the writes of the registry to a private hive of the
package, and it removes them when the package is uninstalled. The writes to
the file system pass through, so the application chooses the folder of its
data on purpose. Two behaviors of the product have to be looked at with it.
The decision is written in
[ADR 0020](../../docs/architecture/adr/0020-msix-package-and-the-package-identity.md).

### The automatic start

The installer writes an entry in the `Run` key of the user, and the
application reconciles it with the setting of the user when it starts. See
[ADR 0017](../../docs/architecture/adr/0017-startup-entry-ownership.md).

Inside a package, the writes under `HKEY_CURRENT_USER` are copied to a
private place of the package, and Windows does not honor a `Run` entry that
lives there: the program would write the key, report that it did, and never
start with Windows. The manifest of the package declares a `startupTask`
extension instead, with the identifier `MediaPilotStartup`, and the program
asks the system to enable it when the visitor turns the setting on.

A packaged desktop program does not show the dialog of the consent, so the
task is enabled at once. The decision of the user in the Task Manager still
wins, and the program never overrides it. Because the user can turn the task
on and off in the settings of Windows at any moment, the setting of the
application follows the system instead of fighting it: when the two disagree
at the start, the state of the system is the one that is stored.

The program asks the identity of the package to the API of the package
itself, `Windows.ApplicationModel.Package.Current`, and `StartupServiceFactory`
builds the service that fits the situation: the startup task of the package
when the program has an identity, and the `Run` key of the user otherwise.

### The folder of the settings

`AppPaths.Root` is `%LOCALAPPDATA%\MediaPilot` for the program installed with
the installer.

Inside a package, the program sets the root of the data to the private folder
of the package, which is
`%LOCALAPPDATA%\Packages\<family>\LocalCache\Local\MediaPilot`. The data of
the package and the data of the installer never share a file, and Windows
removes the data of the package when the package is uninstalled.

## The listing

The texts of the two listings are in the repository:

| File | Listing |
| --- | --- |
| `store/listing/listing.es-MX.md` | Spanish of Mexico |
| `store/listing/listing.en-US.md` | American English |

The application speaks the two languages, so the two listings follow the same
order. Each one has its own set of texts, and the icon of the listing is
shared.

The images of the listing are in the same folder:

| File | What it shows | Size |
| --- | --- | --- |
| `icon-512.png` | The icon of the listing | 512x512 |
| `icon-300.png` | The icon of the application, without text | 300x300 |
| `icon-150.png` | The same icon, for the small places of the Store | 150x150 |
| `icon-71.png` | The same icon, for the places of the shell | 71x71 |
| `poster-720x1080.png` | The poster art of the listing | 720x1080 |
| `poster-1440x2160.png` | The same poster, at the large size | 1440x2160 |
| `box-1080x1080.png` | The box art of the listing | 1080x1080 |
| `box-2160x2160.png` | The same box, at the large size | 2160x2160 |
| `screenshot-01-settings-light.png` | The settings window and the notice of the volume | 1280x720 |
| `screenshot-02-settings-dark.png` | The same, with the dark theme | 1280x720 |
| `screenshot-03-about-light.png` | The about window and the notice of the first run | 1280x720 |
| `screenshot-04-about-dark.png` | The same, with the dark theme | 1280x720 |

The Store asks for the images of the listing at 1280x720 or at 1920x1080, and
the first one is the one that the tile of the application shows.

The images are composed with the palette of the public page, over the windows
that the application renders. The renders come from the harness of the
captures, which draws the windows of the product off screen, and the
composition is a page of HTML that Chrome photographs at the size that the
Store asks for.

### The artwork of the listing

The poster and the box are the artwork that the Store shows when it needs a
picture of the application that is not a screenshot of it. They are composed
over the mark of the product, with the name of the product under it, and they
are the only images of the listing that carry text.

**The Store writes its own text over the bottom third of the poster and of
the box, and it may apply a gradient there**, so nothing is drawn in that
band: the mark, the name and the line of the brand live in the two thirds
above. The rule comes from the documentation of the Store and it is the reason
why the artwork has its content in the upper part and an empty field below.

The icon of the application carries **no text at all**. The Store writes the
name of the application next to it, and the icon of the listing is used as it
is.

The name of the product is in two colors: the first part in the color of the
text and the second one in the orange of the brand, which is the color of the
bars of the mark. The face is the one of the interface of the product, so the
name of the application and the name in the window look the same.

The privacy policy is part of the public site, in the two languages:

| Language | Address |
| --- | --- |
| Spanish | `https://ckrattoz.github.io/MediaPilot/privacidad.html` |
| English | `https://ckrattoz.github.io/MediaPilot/privacy.html` |

The policy says that the program collects nothing, and it is true in the
code: the product has no call to the network at all.

## The submission

The package that goes to the Store is the one that is built without a
signature, and it is uploaded as it is: the Store signs it with a certificate
of Microsoft during the certification, so the visitor never sees the warning of
Windows. The assets of the listing are uploaded in the portal, beside the
package.

The certification takes up to three business days. The declaration of the
`runFullTrust` capability needs a reason, and the reason is written in the
two listings.

## The publication

MediaPilot is published in the Microsoft Store since the 4th of December of
2026. The identifier of the product is `9N4DHJ3DF859` and the listing is at:

| Listing | Address |
| --- | --- |
| Spanish of Mexico | `https://apps.microsoft.com/detail/9N4DHJ3DF859?hl=es-MX&gl=MX` |
| American English | `https://apps.microsoft.com/detail/9N4DHJ3DF859?hl=en-US&gl=US` |

The identifier never changes: every version of the package arrives under the
same listing, and the Store delivers it to the machines that have it
installed.

The listing links back to the public site of the project, and the public site
offers the Store as the first way to install the product and the installer as
the second one.

A new version does not need a new listing: the texts and the images stay, and
only the package is uploaded again. The version of the package is the one of
the `VersionPrefix` property, and **it has to be higher than the version that
the Store already has**, because the Store rejects a package that does not
move forward.
