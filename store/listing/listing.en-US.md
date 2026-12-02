# Microsoft Store listing · en-US

Everything that is written in Partner Center, in American English. The texts
that have to be copied are marked as **ready to copy**.

The texts of this listing were approved by the author on December 2, 2026.

## Identity

| Field | Value |
| --- | --- |
| Application name | `MediaPilot` |
| Package identity name | `MediaPilot` |
| Publisher (`Identity/@Publisher` of the manifest) | **PENDING**: the exact value that Partner Center shows on the identity page of the application |
| Publisher display name | `Antonio Nuñez` |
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
> - It does not update itself.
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

> First version in the Microsoft Store. Global playback, track skipping and
> volume shortcuts, with a light and a dark theme and without telemetry.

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
| Screenshots | `store/listing/screenshots/` | 1280 × 720 |

## What is missing before the submission

1. The exact publisher value that Partner Center shows.
2. The screenshots at the size the listing asks for.
3. The two listings are submitted separately: this one with these texts and the
   `es-MX` one with the texts of `listing.es-MX.md`.
