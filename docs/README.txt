TV SCREEN 1.5.2
Use an Apple TV or a MacBook as a wireless second monitor.

FIRST TIME
1. Run TVScreen-Setup.exe. If Windows says "Windows protected your PC", choose More info, then Run anyway.
2. TV Screen is now in the Start menu. Open it.
3. Press "Set up" and choose Yes. This allows the program through the Windows firewall (your own
   network only) and installs Parsec's free second-monitor driver.
4. Wake the Apple TV with its remote. It is chosen by itself; press Connect.
5. Type the code that appears on the TV. This is needed only once.

A MACBOOK AS A MONITOR
1. MacBook Pro or Air from 2018 or later, with macOS Monterey (12) or newer, on the same network.
2. On it: System Settings > General > AirDrop & Handoff (macOS 12: System Preferences > Sharing).
   Turn on AirPlay Receiver and set "Allow AirPlay for" to Anyone on the Same Network.
3. In TV Screen click the screen's name, choose the MacBook, and press Connect.
   Accept, or type the code, if the Mac asks. The keyboard of the MacBook does not control the PC.

   The first time, TV Screen reads the shape of the Mac's display, asks to add that size to the
   second-monitor driver, and connects again, so that the picture fills the screen.

EVERY DAY
Best settings     What to set on the Apple TV, on the Mac, and here. "Use these" sets the ones here.
Second monitor    The TV is an extra screen. Drag windows onto it.
Copy my screen    The TV shows the same as your main screen.
Picture           Full HD, 2.5K or 4K, up to what the TV or Mac accepts. Choose it, then press Connect.
                  4K is best for films, photos and text. It needs an Apple TV 4K, about 35 Mbit/s of network,
                  and four times the work from the PC. Use the Steadier delay with it.
                  For fast movement at 60 fps, Full HD is the smoothest.
                  If 4K stops right after connecting, TV Screen sets itself back to Full HD.
                  Text too small? Windows Settings > System > Display > the second monitor > Scale, 150% or more.
Beside the clock  Minimising or closing the window tucks it away beside the clock; the TV stays connected.
                  Click the icon to open it. Right-click it and choose Exit to close the program.
Your screens      Every screen that is found is remembered and shows Online or Offline. Click the screen's name for the
                  list, "Search again" and "Forget the offline screens".
Updates           When a new version is out, a green bar appears. Press Update: the program downloads it, closes,
                  and opens again. It waits while a screen is connected.
Program settings  Start with Windows, connect by itself to the last screen, look for updates.
Live figures      Frame rate, network use, and the time your PC needs for one picture. A still screen needs
                  few pictures, so a low frame rate is normal then. 60 fps is the most AirPlay allows.

IF SOMETHING IS WRONG
- Apple TV not listed: same network for both? Is a VPN on? You can also type its address
  (Apple TV: Settings > Network).
- No code appears, or it refuses: Apple TV: Settings > AirPlay and HomeKit > AirPlay on, Allow access: Anyone on the Same Network.
- The TV has no sound: turn off "Mute the PC meanwhile" and connect again.
  Still silent: turn on "Other sound method" and connect again.
- Crackling sound: set Delay to Steadier and connect again.
- "At its limit" under PC work: choose 2.5K or Full HD.
- Not smooth: on the Apple TV choose a 60 Hz format (Settings > Video and Audio > Format).
  Then try the Steadier delay. A network cable to the PC helps most.
- Still stuck: "Last log" has the details.

LIMITS
Picture is up to 3840x2160 on an Apple TV 4K and up to the Mac's own maximum (such as 3420x2214), without HDR.
Copy my screen keeps the shape of the PC's screen, so a MacBook shows bars there. There is a short delay, so films are fine but fast games are not.
Netflix and other protected video shows black; use the Apple TV's own apps for those.

REMOVE IT
Windows Settings > Apps > TV Screen > Uninstall. It asks whether to delete your settings too.
The Parsec Virtual Display Driver stays, because other programs may use it; it is in the same list.

ABOUT
Project page and source code: https://github.com/skaurazvan/TVScreen
Free software under the GNU GPL version 3, without any warranty. Not made or supported by Apple.
To look for updates the program asks GitHub for the newest version number. It sends nothing else.
