<p align="center">
  <img src="logo.png" width="112" alt="Basictrap logo">
</p>

<h1 align="center">Basictrap</h1>

<p align="center">A small, clean Roblox launcher for Windows. Three buttons and nothing in your way.</p>

<p align="center">
  <a href="../../releases/latest"><strong>Download the latest release</strong></a>
</p>

---

## About

Basictrap is built around one idea: a launcher should open the game and stay out of the way. There is no settings maze, no setup wizard and no list of options you will never touch. You open it, pick what you want and play.

The whole program is a single file of less than 1 MB.

## Features

**Open Roblox or Roblox Studio.** Both are one click away from the main window.

**Uses the Roblox you already have.** If your installed copy is up to date, Basictrap opens it directly. It only downloads Roblox when it is missing or when a new version has been released.

**FastFlags editor.** Add, change or remove flags in a plain text window, and restore the defaults with one button.

**Discord Rich Presence.** Turn on **Enable RPC** to show the game you are playing and its creator on your Discord profile.

**Your account at a glance.** The bottom corner shows the name and avatar of the account signed in to Roblox on your PC. Basictrap never asks for your password.

**Works with the website.** After the first run, pressing Play on roblox.com opens the game through Basictrap.

## Requirements

- Windows 10 or Windows 11, 64-bit
- [.NET 6 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/6.0) (x64)
- An internet connection

## Installation

1. Download `Basictrap.exe` from the [Releases](../../releases/latest) page.
2. Open it.
3. If Windows asks you to install .NET, install the runtime linked above and open Basictrap again.

There is no installer to click through. On first run, Basictrap copies itself to `%LOCALAPPDATA%\Basictrap` and creates shortcuts on your desktop and Start menu.

The program is not signed, so Windows SmartScreen may show a warning. Click **More info**, then **Run anyway**.

## Included FastFlags

Basictrap starts with four flags aimed at performance:

| Flag | Value | What it does |
| --- | --- | --- |
| `DFFlagTextureQualityOverrideEnabled` | `True` | Lets the texture quality be set manually |
| `DFIntTextureQualityOverride` | `1` | Lowers texture quality |
| `FIntDebugForceMSAASamples` | `1` | Turns off antialiasing |
| `FIntFRMMaxGrassDistance` | `0` | Hides grass |

The game will look a little softer and simpler in exchange for less work for your computer. How much performance you gain depends on your hardware and on the game.

To change them, open **FastFlags**, edit the list and press **Save**. To play with no flags at all, replace the text with `{}`. Press **Reset** and then **Save** to get the four defaults back.

The Roblox player only applies flags that are on Roblox's official allowlist. Anything else is ignored.

## Discord Rich Presence

1. Open the Discord desktop app.
2. Check **Enable RPC** in Basictrap.
3. Start Roblox from Basictrap or from the website and join a game.

While RPC is on, Basictrap stays hidden in the background and closes shortly after Roblox does. If you enable it while Roblox is already running, it takes effect the next time you launch.

## Troubleshooting

**It shows "Not logged in".** Sign in to Roblox once, then open Basictrap again.

**Roblox is downloading again.** Roblox released a new version. Old versions cannot join games, so the update is required.

**The game does not appear on Discord.** Check that activity sharing is enabled in your Discord privacy settings, then restart Roblox.

## Uninstall

Open **Installed apps** in Windows, find Basictrap and choose **Uninstall**. This removes Basictrap and any copy of Roblox it downloaded. A Roblox you installed yourself is not removed.

## Build from source

Install the .NET 8 SDK and run `build.bat`. The program is created in the `ready` folder.

## Disclaimer

Basictrap is an independent project and is not affiliated with, endorsed by or sponsored by Roblox Corporation or Discord Inc. Use it at your own risk.
