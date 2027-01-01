#!/bin/sh
# Builds EDX Terminal Arcade for FreeBSD inside a FreeBSD machine (the Apps workflow runs this in a FreeBSD VM).
# Usage: sh app/freebsd/build.sh VERSION     (run from the repository's top folder, after app/prepare.py)
# Makes, in out/:
#   EDX-Terminal-Arcade-VERSION-freebsd-amd64.pkg      install with: pkg add ./EDX-Terminal-Arcade-VERSION-freebsd-amd64.pkg
#   EDX-Terminal-Arcade-VERSION-freebsd-amd64.tar.gz   the program alone, to run from any folder
set -eu
version="$1"
name="EDX-Terminal-Arcade"
top="$(pwd)"

echo "== FreeBSD $(freebsd-version), $(uname -m)"
python3 -m unittest discover -s tests -q

echo "== Building"
(cd app/src-tauri && cargo build --release --features tauri/custom-protocol)
bin="app/src-tauri/target/release/edx-arcade"
test -x "$bin"
ls -l "$bin"

echo "== Does it start? (on a screen nobody sees, for 25 seconds)"
log="$top/start.log"
set +e
Xvfb :99 -screen 0 1280x800x24 > "$top/xvfb.log" 2>&1 &
xvfb=$!
sleep 3
DISPLAY=:99 WEBKIT_DISABLE_COMPOSITING_MODE=1 WEBKIT_DISABLE_DMABUF_RENDERER=1 timeout 25 "$bin" > "$log" 2>&1
code=$?
kill "$xvfb" 2>/dev/null
set -e
sed -n 1,40p "$log"
# timeout ends it with 124 when it was still running, which is what a healthy window does
if [ "$code" != 124 ]; then echo "EDX Terminal Arcade stopped by itself with code $code instead of staying open."; exit 1; fi
echo "It stayed open."

echo "== Packaging"
mkdir -p out
# the plain archive
mkdir -p "any/$name"
cp "$bin" LICENSE app/icon-512.png "any/$name/"
printf '%s\n' "EDX Terminal Arcade $version for FreeBSD: run ./edx-arcade" "Needs WebKitGTK 4.1: pkg install webkit2-gtk_41" > "any/$name/README.txt"
tar -C any -czf "out/$name-$version-freebsd-amd64.tar.gz" "$name"

# the package
stage="$top/stage"
mkdir -p "$stage/usr/local/bin" "$stage/usr/local/share/applications" "$stage/usr/local/share/icons/hicolor/512x512/apps" "$stage/usr/local/share/licenses/edx-arcade"
cp "$bin" "$stage/usr/local/bin/edx-arcade"
cp app/linux/xyz.etworks.arcade.desktop "$stage/usr/local/share/applications/"
cp app/icon-512.png "$stage/usr/local/share/icons/hicolor/512x512/apps/xyz.etworks.arcade.png"
cp LICENSE "$stage/usr/local/share/licenses/edx-arcade/LICENSE"
cat > plist <<'P'
bin/edx-arcade
share/applications/xyz.etworks.arcade.desktop
share/icons/hicolor/512x512/apps/xyz.etworks.arcade.png
share/licenses/edx-arcade/LICENSE
P
webkit="$(pkg query '%n' webkit2-gtk_41 2>/dev/null || pkg query -x '%n' '^webkit2-gtk.*41' | head -1)"
webkit_origin="$(pkg query '%o' "$webkit")"
webkit_version="$(pkg query '%v' "$webkit")"
cat > manifest <<M
name: edx-arcade
version: "$version"
origin: games/edx-arcade
comment: "Retro number games in a terminal: guess the number, higher or lower, a"
desc: "EDX Terminal Arcade: Retro number games in a terminal: guess the number, higher or lower, and codebreaker."
maintainer: "Edx-X11@users.noreply.github.com"
www: "https://arcade.etworks.xyz/"
abi: "$(pkg config abi)"
arch: "$(pkg config altabi 2>/dev/null || pkg config abi)"
prefix: /usr/local
licenselogic: single
licenses: [MIT]
categories: [games]
deps: {
  $webkit: { origin: "$webkit_origin", version: "$webkit_version" }
}
M
sed -i '' '/^arch:/d' manifest
cat manifest
pkg create -M manifest -p plist -r "$stage" -o pkgout
ls -l pkgout
cp pkgout/edx-arcade-*.pkg "out/$name-$version-freebsd-amd64.pkg"

echo "== Installing the package and checking what it put where"
pkg add "out/$name-$version-freebsd-amd64.pkg"
pkg info -l edx-arcade
test -x /usr/local/bin/edx-arcade
ls -l out
