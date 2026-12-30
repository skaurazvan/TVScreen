# TV Screen

![TV Screen](docs/banner.png)

Use an Apple TV or a MacBook as a wireless second monitor for a Windows PC, or copy the PC's screen to it.

**[Download TV Screen](https://github.com/skaurazvan/TVScreen/raw/main/updates/TVScreen-Setup-1.5.1.exe)** (Windows 10 or 11, 64-bit)

- Finds the Apple TV or Mac on your network by itself
- Second monitor or copy of your screen, with sound
- Full HD, 2.5K or 4K, up to what the screen accepts
- Sits beside the clock, and tells you when a new version is out

## First time

1. Run the installer. It has no paid signing certificate, so Windows may say "Windows protected your PC". Choose **More info**, then **Run anyway**.
2. Open TV Screen from the Start menu and press **Set up**. This allows the program through the Windows firewall, for your own network only, and installs Parsec's free second-monitor driver.
3. Wake the Apple TV, press **Connect**, and type the code it shows.

On an Apple TV: Settings > AirPlay and HomeKit > Allow Access > Anyone on the Same Network.
On a Mac (2018 or later, macOS 12 or newer): System Settings > General > AirDrop & Handoff > AirPlay Receiver.

More help: [README.txt](docs/README.txt)

## Good to know

- Netflix and other protected video shows black. Use the Apple TV's own apps for those.
- There is a short delay, so films are fine but fast games are not.
- The program sends no data about you. To look for updates it asks GitHub for the newest version number; you can turn that off.

## Source and licence

`src` is the program (C#) and its installer, `engine` holds the changes to [doubletake](https://github.com/omarroth/doubletake), which does the AirPlay work. The complete engine source is [TVScreen-source.zip](engine/TVScreen-source.zip). `updates` holds the newest installer, which the program itself reads. See [BUILD.txt](engine/BUILD.txt).

Free software under the [GNU GPL version 3](LICENSE), without any warranty. This project is not made, supported or approved by Apple or Parsec. Apple TV, AirPlay and MacBook are trademarks of Apple Inc.
