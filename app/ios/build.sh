#!/bin/bash
# Builds EDX Terminal Arcade for iPhone and iPad on a Mac with Xcode. No Xcode project is needed.
#   app/ios/build.sh VERSION OUT.ipa          for devices: not signed, so a sideloading app (AltStore, Sideloadly) signs it
#   app/ios/build.sh VERSION OUT.app sim      for the simulator, with what try.sh needs
set -euo pipefail
cd "$(dirname "$0")"
version=${1:?version} out=${2:?output}
case $out in /*) ;; *) out=$OLDPWD/$out ;; esac
exe=EDXArcade
sdk=iphoneos target=arm64-apple-ios15.0
# the simulator runs on the Mac's own processor: Apple Silicon (arm64) or Intel (x86_64)
[ "${3:-}" = sim ] && sdk=iphonesimulator target=$(uname -m)-apple-ios15.0-simulator
sys=$(xcrun --sdk $sdk --show-sdk-path)
w=$(mktemp -d); trap 'rm -rf "$w"' EXIT
app="$w/Payload/$exe.app"; mkdir -p "$app"
xcrun --sdk $sdk swiftc -O -parse-as-library -target $target -sdk "$sys" App.swift -framework UIKit -framework WebKit -o "$app/$exe"
cp Info.plist "$app/"
# the icon: the full-square one the website uses (iPhones round the corners themselves)
for size in 120 152 167 180; do sips -z $size $size ../../site/static/img/maskable-512.png --out "$app/Icon-$size.png" >/dev/null; done
# the website itself, without the parts only a browser uses
mkdir "$app/web"
cp ../../site/index.html "$app/web/"
cp -R ../../site/static "$app/web/static"
[ "${3:-}" = sim ] && cp try.js "$app/"
printf 'APPL????' > "$app/PkgInfo"
plutil -replace CFBundleShortVersionString -string "${version%%-*}" "$app/Info.plist"
plutil -replace CFBundleVersion -string "${version%%-*}" "$app/Info.plist"
platform=iPhoneOS; [ $sdk = iphonesimulator ] && platform=iPhoneSimulator
plutil -insert CFBundleSupportedPlatforms -json "[\"$platform\"]" "$app/Info.plist"
plutil -convert binary1 "$app/Info.plist"
mkdir -p "$(dirname "$out")"
if [ "${3:-}" = sim ]; then
  codesign -s - "$app"; rm -rf "$out"; cp -R "$app" "$out"
else
  rm -f "$out"; (cd "$w" && zip -qry "$out" Payload)
fi
ls -ld "$out"
