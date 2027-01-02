# Apps

EDX Terminal Arcade runs as an app as well as on the website: the same games, in its own window, working offline. There are two ways to get it.

## 1. Install it from the website

Open **[arcade.etworks.xyz](https://arcade.etworks.xyz/)** and install it from your browser. Nothing to download, and it updates itself.

| Where | How |
|---|---|
| iPhone and iPad | In Safari: tap **Share**, then **Add to Home Screen**. Chrome, Edge and Firefox can do the same from iOS 16.4. |
| Android | Chrome, Edge, Brave, Samsung Internet or Firefox: the menu's **Install app** or **Add to Home screen** |
| Windows, Linux, FreeBSD, ChromeOS | Chrome, Edge, Brave or Vivaldi: the install button at the end of the address bar, or **Install EDX Terminal Arcade** on the page |
| Mac | Safari on macOS 14 or newer: **File**, then **Add to Dock**. Chrome, Edge, Brave or Vivaldi: the install button in the address bar. |

Firefox on a computer can't install websites as apps; use one of the downloads below or another browser.

Once installed it opens with no connection. What it saves on your device is kept by the app, separately from the browser's.

## 2. Download it

Every release has a build for each system: download from the **[latest release](https://github.com/Edx-X11/EDX-Terminal-Arcade/releases/latest)**.

| System | Download |
|---|---|
| Windows 10 and 11 | `EDX-Terminal-Arcade-<version>-windows-x64-setup.exe` (installer), `.msi`, or `-portable.zip` (no install) |
| Windows 7 and 8 | `EDX-Terminal-Arcade-<version>-terminal-windows-7-x64.exe` (or `-x86` for 32-bit): the terminal edition |
| macOS 10.13 or newer (Intel and Apple Silicon) | `EDX-Terminal-Arcade-<version>-macos-universal.dmg` |
| Older Macs | the terminal edition: `-terminal-any.pyz` with Python 3.8 or newer |
| Linux, any distro | `-linux-x86_64.AppImage` (make it executable and run it) or `-linux-x86_64.tar.gz` |
| Debian, Ubuntu, Mint | `-linux-amd64.deb` |
| Fedora, openSUSE | `-linux-x86_64.rpm` |
| Linux on ARM (Raspberry Pi 4 and 5, ARM laptops) | `-linux-aarch64.AppImage`, `-linux-arm64.deb`, `-linux-aarch64.rpm` or `-linux-aarch64.tar.gz` |
| Flatpak | `.flatpak`: `flatpak install --user <file>` |
| Snap | `.snap`: `sudo snap install --dangerous <file>` |
| FreeBSD 15 (amd64) | `-freebsd-amd64.pkg`: `pkg add ./EDX-Terminal-Arcade-<version>-freebsd-amd64.pkg`, or the plain `-freebsd-amd64.tar.gz`. Other FreeBSD versions: the `.pyz` below, or install from the website. |
| Terminal | `-terminal-linux-x86_64`, `-terminal-macos-arm64`, `-terminal-macos-intel`, or `pip install` the wheel |
| Terminal, any system with Python 3.8 or newer | `-terminal-any.pyz`: `python3 EDX-Terminal-Arcade-<version>-terminal-any.pyz` (FreeBSD, OpenBSD, NetBSD, older Macs, any processor) |
| Android | `EDX-Terminal-Arcade-<version>-android.apk`: open it on your phone and allow installing from your browser |
| iPhone and iPad | install it from the website, as above; or `EDX-Terminal-Arcade-<version>-ios-unsigned.ipa` with [AltStore](https://altstore.io/) or [Sideloadly](https://sideloadly.io/) (iOS 15 or newer) |

**First run**

- **Windows**: SmartScreen may say "Windows protected your PC" because the app isn't code-signed. Click **More info**, then **Run anyway**.
- **macOS**: the app isn't notarised by Apple. The first time, right-click it, choose **Open**, then **Open** again.
- **Linux**: the app needs WebKitGTK 4.1, which most desktops already have. The Flatpak and Snap bring their own.
- **FreeBSD**: the package depends on `webkit2-gtk_41`; install that first with `pkg install webkit2-gtk_41`, since `pkg add` of a file doesn't fetch it for you unless your package repository is set up.

Every file's SHA-256 is listed in `SHA256SUMS-apps.txt` on the release.

## For whoever makes the releases

Android only accepts an update signed with the same key as the app it replaces. Add a repository secret called `ANDROID_KEY_PASSWORD` with at least 20 random characters (**Settings → Secrets and variables → Actions → New repository secret**). The next release then makes a key and keeps it in the repository as `app/android-key.enc`, encrypted with that password, and every release after it is signed with the same key. Without the secret each release has a throwaway key, and people have to remove the app (and what it saved) before installing a newer one.

## What has and hasn't been tried

The builds are made and checked by the **Apps** workflow, not by hand on each kind of computer:

- The FreeBSD app is built inside FreeBSD 15, started there on a screen nobody sees to check it stays open, and its package is installed there.
- The `.pyz` is run on Python 3.8 and a current Python.
- The website loads small stand-ins for newer browser features, and a stylesheet gives older browsers plainer colours and fixed sizes. That has been checked by test, not on real old phones or Macs, so if something looks wrong on yours, [open an issue](https://github.com/Edx-X11/EDX-Terminal-Arcade/issues).
- The Android app is installed on an emulated phone, used there, then installed again over itself as an update would be.
- The iPhone and iPad app is built unsigned, then started and used on a simulated iPhone. It is not in the App Store (that needs a paid Apple developer account), so installing the `.ipa` needs a sideloading app, which signs it with your own Apple ID; installing from the website needs nothing.
- The website itself is opened in Chrome on every change: used, installed, run with no connection, at three phone sizes, and with newer browser features removed.

## How they're made

The desktop apps wrap the website with [Tauri](https://tauri.app/), using the system's own web view, so each one is only a few MB. The terminal editions are the Python program packed into one file. The Windows 7 build uses Python 3.8, the last version that runs there. The website is an installable web app: a manifest names it and its icons, and a service worker keeps the site's files on your device. When a new version reaches `main`, the **Apps** workflow builds them all and attaches them to the release, so nothing is done by hand.
