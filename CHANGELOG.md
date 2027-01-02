# Changelog

## 2.1.1 (2027-01-02)

- **iPhone and iPad app**: an unsigned `.ipa` on each release, for sideloading apps such as AltStore or Sideloadly. It carries the whole site, so it works with no connection. Installing from the website (Share, Add to Home Screen) still needs nothing.
- **Android**: the app is now a proper release build, signed with one kept key when the repository has an `ANDROID_KEY_PASSWORD` secret, so each release installs over the last and keeps what it saved. It is installed and used on an emulator before every release. (2.1.0 and earlier were signed with a different key each time: remove those once before installing this one.)
- **Android, fixed:** the page was drawn underneath the clock and the icons at the top of the screen. It now starts below them, and stays clear of the keyboard.
- The website is now tested in a real browser on every change: using it, installing it, no connection, three phone sizes, and with newer browser features removed.
- **Fixed:** the games crashed in browsers without `crypto.getRandomValues`; they now fall back to `Math.random` there.
- *Get the app* is also in the footer, so phones can reach it.

## 2.1.0 (2027-01-01)

EDX Terminal Arcade as an app, on more systems.

- **Installs from the website.** arcade.etworks.xyz is now a full web app: install it from the browser on iPhone, iPad, Android, Windows, macOS, Linux, FreeBSD and ChromeOS, with its own icon and window. It opens with no connection.
- **Android app**: an `.apk` on each release.
- **FreeBSD app**: a `.pkg` and a plain archive, built and started inside FreeBSD.
- **Linux on ARM** (Raspberry Pi and the like): `.AppImage`, `.deb`, `.rpm` and a plain archive for aarch64.
- **A terminal edition that runs anywhere**: one `.pyz` file for any system with Python 3.8 or newer. The Python package now needs 3.8, not 3.10.
- **Older browsers**: small stand-ins for newer browser features, and plainer styling where newer CSS is missing, so the website works on older phones and computers.
- The macOS app now asks for macOS 10.13 instead of 10.15.

## 2.0.0 (2026-12-14)

EDX Terminal Arcade, rebuilt from edx-s-number-game.

- Number games in a retro terminal: guess the number, higher-or-lower and codebreaker.
- A website at arcade.etworks.xyz, the `arcade` command and a Python library.
- **EDX Arcade for VRChat**: the terminal cabinet and the Game Cabinet, with Tetris, Pong, Minesweeper and Mahjong Solitaire, synced high-score tables, ready-made prefabs and the Cartridge Maker for writing your own games.
