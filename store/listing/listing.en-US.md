# Microsoft Store listing · en-US

Everything that is written in Partner Center, in American English. The texts
that have to be copied are marked as **ready to copy**.

The texts of this listing were revised and approved by the author on December 4,
2026, for the version 0.7.0.

## Identity

| Field | Value |
| --- | --- |
| Application name | `MediaPilot` |
| Package identity name | `CKRATTOZ.MediaPilot` |
| Publisher (`Identity/@Publisher` of the manifest) | `CN=97D58431-B88A-4655-B671-3B17D62D59B1` |
| Publisher display name | `CKRATTOZ` |
| Category | Utilities |
| Age rating | 3+ |
| Price | Free |
| Support email | `ckrattoz@hotmai.com` |
| Website | `https://ckrattoz.github.io/MediaPilot/` |
| Privacy policy | `https://ckrattoz.github.io/MediaPilot/privacy.html` |

## Listing text

### Short description

> Global multimedia control for Windows 11. Play, skip tracks and adjust the volume from any application with a single key. No telemetry and no administrator rights.

### Full description

> MediaPilot puts the multimedia control of Windows within reach of a single
> key, from any application.
>
> **Seven shortcuts, always in the same place**
>
> Previous track. Play or pause. Next track. Volume down. Mute. Volume up.
> Information.
>
> Every shortcut is reassigned in a second: press the field and press the new
> combination, and MediaPilot saves it right away.
>
> **What it does**
>
> - Plays, pauses and skips tracks with the media key of your keyboard or with
>   the shortcuts you choose.
> - Turns the volume up and down, and mutes, without touching the mixer of the
>   system.
> - Shows the title of the track that is playing in the volume notification.
> - Stays in the notification area, out of the way, until you close it.
>
> **What it does not do**
>
> - It does not ask for administrator rights: it installs for your user and
>   runs with your permissions.
> - It sends no telemetry, no analytics and no advertising. The code of the
>   program contains no call to the internet at all, and the whole of it is in
>   the repository for you to check.
> - It installs nothing else and changes nothing in the system except the
>   shortcut that you configure.
> - It does not update itself. The program never looks for updates and never
>   downloads anything: it opens no network connection. If you install it from
>   the Microsoft Store, the Store may deliver a new version of the package on
>   its own, the way it does with any Store app.
>
> **Native, for real**
>
> MediaPilot is written in C# on top of WPF, with the Windows APIs for the
> registration of global hotkeys, the media session of the system and the
> control of the output volume. There are no scripts to maintain and no engine
> in between.
>
> **Transparent**
>
> The whole code is on GitHub under the MIT license, with the history of every
> change and the tests that the continuous integration runs on every release.
> You can read it, build it and do with it whatever you want.

### What's new in this version

> Automatic start fixed. This version asks the package itself for the identity,
> so the automatic start uses the startup task of the package, which you can see
> and turn off in the Task Manager of Windows, instead of a registry entry that
> Windows never runs inside a package. The settings and the logs are saved now
> in the private folder of the package, which Windows removes when you
> uninstall it. And when you turn the startup task off from the system, the
> switch of the settings window goes back to the state that is really active.

## App content

| Declaration | Answer |
| --- | --- |
| Collects user data | No |
| Shares user data with third parties | No |
| Allows user data to be collected on demand | No |
| User data that is collected | None |

Justification of the restricted capability `runFullTrust`:

> MediaPilot is a desktop application that registers global system hotkeys
> (`RegisterHotKey`), reads the media session of the system (SMTC) and
> controls the volume of the output device. All three need full trust: the
> application is not an isolated Store application and cannot do its job inside
> a container.

## Graphics

| Resource | File | Size |
| --- | --- | --- |
| Listing icon | `store/listing/icon-512.png` | 512 × 512 |
| App icon (no text) | `store/listing/icon-300.png` | 300 × 300 |
| App icon, small | `store/listing/icon-150.png` | 150 × 150 |
| App icon, tiny | `store/listing/icon-71.png` | 71 × 71 |
| Poster art 9:16 | `store/listing/poster-1440x2160.png` | 1440 × 2160 |
| Poster art 9:16, small | `store/listing/poster-720x1080.png` | 720 × 1080 |
| Box art 1:1 | `store/listing/box-2160x2160.png` | 2160 × 2160 |
| Box art 1:1, small | `store/listing/box-1080x1080.png` | 1080 × 1080 |
| Screenshots | `store/listing/screenshot-0*.png` | 1280 × 720 |

The poster and the box keep their content in the upper two thirds: the Store
writes its own text over the bottom third of them. The app icon carries no
text at all.

## What is missing before the submission

1. Upload the package `artifacts/packages/MediaPilot-0.7.0-win-x64.msix`,
   **unsigned**. It is an update of the Store: the version of the package
   (`0.7.0.0`) is greater than the published one (`0.6.3.0`).
2. Upload the graphics of the table above. The two captures of the "About"
   window are the only ones that change, because they show the version 0.7.0.
   The poster, the box and the icons carry no version and do not change.
3. Declare the reason of `runFullTrust` (it is above, in the text of the
   listing).
4. The two listings are submitted separately: this one with these texts and the
   `es-MX` one with the texts of `listing.es-MX.md`.
