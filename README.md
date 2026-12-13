<p align="center"><img src="logo.png" width="96" alt="Basictrap logo"></p>

# Basictrap

A small, clean Roblox launcher for Windows.

- Open Roblox or Roblox Studio
- Uses your installed Roblox when it is up to date, and downloads it when it is not
- Edit FastFlags (only the ones on Roblox's allowlist take effect)
- Shows the account signed in to Roblox on your PC
- Optional Discord Rich Presence that shows the game you are playing

## Download

1. Click `Basictrap.exe` in the file list above.
2. Click the **Download raw file** button.
3. Open the downloaded file.

If Windows asks you to install .NET, get the [.NET 6 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/6.0) (x64), then open Basictrap again.

The program is not signed. If Windows shows a warning, click **More info** and then **Run anyway**.

## Build

Install the .NET 8 SDK and run `build.bat`. The program is created in the `ready` folder.

## Default FastFlags

On first run Basictrap adds four flags that lower texture quality, turn off antialiasing and hide grass. You can change or remove them from the FastFlags window.

## Uninstall

Use Windows "Installed apps", or run `Basictrap.exe -uninstall` from the install folder (`%LOCALAPPDATA%\Basictrap`).

## Credits

The Roblox installation logic is based on Bloxstrap. Its MIT license is in `THIRD-PARTY-LICENSE.txt`.

Basictrap is not affiliated with Roblox Corporation.
