# ADR 0020 - The MSIX package and the identity of the program

- **Status:** Accepted
- **Date:** 2026-12-02
- **Decides:** How the program behaves when it runs with a package identity, the
  one that the Microsoft Store gives it.
- **Extends:** [ADR 0017](0017-startup-entry-ownership.md), which decides who
  writes the entry of the automatic start for the program installed with the
  installer.

## Context

The program is published in two channels: the Microsoft Store, which installs
an MSIX package, and the release of the repository, which installs an MSI.
Both carry the same program, and the program has to work in both.

A package gives the program an identity, and that identity comes with a
container. Windows does not trust a packaged program with the real registry:
it copies the writes under `HKEY_CURRENT_USER` to a private hive of the
package, and it removes them when the package is uninstalled. The writes to
the file system pass through, so the program has to choose the folder of its
data on purpose.

Two behaviors of the product depend on the identity:

- **The entry of the automatic start.** The installer writes the value
  `MediaPilot` of the `Run` key of the user. Inside a package, the write is
  copied to a private hive and Windows never runs a `Run` entry that lives
  there: the program would write the key, report that it did, and never start
  with Windows.
- **The folder of the settings.** `AppPaths.Root` is
  `%LOCALAPPDATA%\MediaPilot`. A package that runs with an identity would
  write in the same folder as the installer, and the data of one channel
  would change the data of the other. The program uses the private folder of
  the package instead.

The program has to tell the two situations apart, and the API of Windows for
it is the one of the package itself:
`Windows.ApplicationModel.Package.Current`.

## Considered alternatives

| Option | Pros | Cons |
| --- | --- | --- |
| **The startup task of the package and the private folder of the package** | The system owns the entry and shows it in the settings of Windows and in the Task Manager, where the user can turn it on and off; Windows removes the data with the package | The program needs to know the identity of the package, and the manifest of the package has to declare the task |
| The `Run` key of the user with the virtualization of the registry turned off (`desktop6:RegistryWriteVirtualization="disabled"`) | The code of the automatic start does not change at all | The program writes in the real registry of the user and nothing removes the entry when the package is uninstalled; the entry of the installer and the entry of the package fight over the same value |
| The `Run` key of the user with the virtualization left on | Nothing changes | The entry never runs: the setting of the user would be a lie |
| The data in the default folder, trusting the redirection of the system | The code does not change | The reads fall back to the real folder, so the package reads the data of the installer, and the two write to different places |

## Decision

**The program asks the system for the identity of the package, and it uses the
startup task and the private folder of the package when it has one.**

### The detection

`PackageContext` asks the API of the package and keeps three things:

| Property | Meaning |
| --- | --- |
| `IsPackaged` | Whether the process runs with a package identity |
| `FamilyName` | The name of the family of the package, which names the private folder |
| `LocalCacheRoot` | The folder of the private data of the package |

The function of the system that returns the name of the package
(`GetCurrentPackageFullName`) **cannot be used**: measured inside the package,
it answers with `ERROR_INSUFFICIENT_BUFFER` for a desktop program of full
trust even when the buffer is large enough, so it does not tell a packaged
program from an unpacked one. The API of the package throws when the process
has no identity, and that exception is the answer that the program needs.

### The automatic start

- The manifest of the package declares a `startupTask` extension with the
  identifier `MediaPilotStartup`, and it starts disabled: nobody gets a
  program in the start-up of the machine without having asked for it.
- The program uses the startup task of the package when it has an identity, and
  the `Run` key of the user otherwise. `StartupServiceFactory` builds the
  service that fits the situation.
- A packaged desktop program does not show the dialog of the consent: the
  task is enabled at once. The decision of the user in the Task Manager still
  wins, and the program never overrides it.
- The user can turn the task on and off in the settings of Windows at any
  moment, so the setting of the application **follows the system** instead of
  fighting it: when the two disagree at the start, the state of the system is
  the one that is stored.

### The folder of the settings

- The program sets the root of the data to the private folder of the package
  when it has an identity: `%LOCALAPPDATA%\Packages\<family>\LocalCache\Local`.
- The data of the package and the data of the installer never share a file,
  and Windows removes the data of the package with the package.

## Consequences

- **Positive:** the setting *Start with Windows* works in the Store, and the
  entry appears in the Task Manager, where the user can see it.
- **Positive:** the data of the package is removed when the package is
  uninstalled, and the data of the installer survives the uninstaller.
- **Positive:** the program does not write in the real registry of the user
  when it runs with a package identity.
- **Negative:** the program carries a branch that only runs inside a package.
  It is small, and it is covered by tests: the tests run in a process without
  an identity, which is the situation of the program installed with the
  installer.
- **Negative:** the identifier of the startup task is a contract between the
  manifest and the code, like the argument of the installer in ADR 0017. A
  change in one of the two without the other leaves the program without the
  automatic start, and the setting of the user would be a lie.
- **Accepted:** the program cannot start with Windows when the user turns the
  task off in the Task Manager. The program reports it and the switch of the
  settings returns to the state that is really active.

## Measurements

- `PackageContext.IsPackaged` is false in a process without an identity, and
  `StartupServiceFactory` builds the service of the `Run` key. Both are
  covered by tests.
- The service of the startup task fails without breaking anything when the
  package does not declare the task: it is covered by a test too.
- The manifest of the package declares the task with the identifier
  `MediaPilotStartup`, the same one that the code uses.
- The package was installed in the machine of the developer and the behavior
  was measured with a probe that runs inside the package
  (`Invoke-CommandInDesktopPackage`):

| Measurement | Result |
| --- | --- |
| `Package.Current.Id.FamilyName` inside the package | `CKRATTOZ.MediaPilot_d1cp7msq74kte` |
| `GetCurrentPackageFullName` inside the package | `ERROR_INSUFFICIENT_BUFFER`, with a buffer of 512 characters |
| `StartupTask.GetAsync("MediaPilotStartup")` | The task exists and its state is `Disabled` |
| `StartupTask.RequestEnableAsync()` | The state becomes `Enabled` |
| The folder of the data of the program | `%LOCALAPPDATA%\Packages\CKRATTOZ.MediaPilot_d1cp7msq74kte\LocalCache\Local\MediaPilot` |
| The folder of the data of the installer | Unchanged, with the files of the installer |
| The setting after the task was enabled and the program started again | `StartWithWindows: true`, the state of the system |

- The log of the packaged program records that the shortcuts were registered
  and that the media session monitor connected, so the package has the same
  permissions that the program needs.
- The private hive of the package exists in
  `SystemAppData\Helium\User.dat`, which is where the writes of the registry
  of a packaged program go.
