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
container. Windows does not trust a packaged program with the real file system
and with the real registry: it copies the writes to a private place of the
package, and it removes them when the package is uninstalled.

Two behaviors of the product depend on it:

- **The entry of the automatic start.** The installer writes the value
  `MediaPilot` of the `Run` key of the user. Inside a package, the write is
  copied to a private hive and Windows never runs a `Run` entry that lives
  there: the program would write the key, report that it did, and never start
  with Windows.
- **The folder of the settings.** `AppPaths.Root` is
  `%LOCALAPPDATA%\MediaPilot`. Inside a package, the writes to that folder are
  copied to the private folder of the package, and the reads fall back to the
  real folder when the private one does not have the file yet. The data of the
  package and the data of the installer would end up sharing a file.

The program has to tell the two situations apart. The API of Windows for it is
`GetCurrentPackageFullName`, which answers with the name of the package of the
process, or with a failure when the process has no identity.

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

`PackageContext` reads the name of the package with `GetCurrentPackageFullName`
and keeps three things:

| Property | Meaning |
| --- | --- |
| `IsPackaged` | Whether the process runs with a package identity |
| `FamilyName` | The name of the family of the package, which names the private folder |
| `LocalCacheRoot` | The folder of the private data of the package |

The name of the family comes from the API of the package itself, and not from
the name that the function of the system returns, because the format of that
name is not a contract.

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
