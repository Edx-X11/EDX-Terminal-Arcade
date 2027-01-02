#!/bin/bash
# Uses EDX Terminal Arcade on a running Android emulator, as a person would: app/android/try.sh APP.apk
# It reads what is on the screen (the same way a screen reader does), taps, and looks again.
set -euxo pipefail
apk=$1 id=xyz.etworks.arcade; mkdir -p screens
shot() {
  adb exec-out screencap -p > "screens/$1.png"
  if command -v convert >/dev/null; then convert "screens/$1.png" -resize 360x "screens/$1-small.png"; set +x; echo "PICTURE $1"; base64 -w 4000 "screens/$1-small.png"; echo ENDPICTURE; set -x; fi
}
words() { adb shell rm -f /sdcard/ui.xml; adb shell uiautomator dump /sdcard/ui.xml >/dev/null 2>&1 || true; adb shell cat /sdcard/ui.xml 2>/dev/null || true; }
trouble() { set +x; echo "== what the screen says"; words | grep -oE '(text|content-desc)="[^"]+"' | head -60; echo "== the phone's log"; adb logcat -d | grep -iE "$id|AndroidRuntime|chromium|Tauri" | tail -50; shot trouble; exit 1; }
# true once the screen shows text matching $1 (tries for a while: the screen reader is slow to start)
sees() { local i w; for i in 1 2 3 4 5 6 7 8; do w=$(words); if grep -qE "$1" <<< "$w"; then return 0; fi; sleep 3; done; return 1; }
tap() {
  local b= i x y X Y
  for i in 1 2 3 4 5 6; do
    b=$(words | grep -oE "(text|content-desc)=\"$1\"[^>]*bounds=\"[^\"]*\"" | grep -v 'bounds="\[0,0\]\[0,0\]"' | grep -oE '[0-9]+,[0-9]+\]\[[0-9]+,[0-9]+' | head -1 || true)
    [ -z "$b" ] || break; sleep 3
  done
  [ -n "$b" ] || { echo "nothing called '$1' to tap"; trouble; }
  IFS=',][' read -r x y _ X Y <<< "$b"; adb shell input tap $(( (x + X) / 2 )) $(( (y + Y) / 2 )); sleep 2
}
# how far down the screen (in pixels) the thing called $1 starts
top_of() { words | grep -oE "(text|content-desc)=\"$1\"[^>]*bounds=\"\[[0-9]+,[0-9]+\]" | grep -oE '[0-9]+\]$' | tr -d ']' | head -1 || true; }
clear_of_the_clock() {
  local y; y=$(top_of "$1"); echo "'$1' starts $y pixels down"
  [ -n "$y" ] && [ "$y" -ge 50 ] || { echo "the page is drawn under the clock at the top of the screen"; trouble; }
}
start() { adb shell am start -W -n "$id/.MainActivity"; sleep 6; }

adb shell settings put global hide_error_dialogs 1
adb install -r "$apk"; adb logcat -c
start

sees 'Welcome to the EDX Terminal Arcade' || trouble
clear_of_the_clock 'EDX Terminal Arcade home'
shot opened
tap 'guest@arcade:~\$'
adb shell input text help; adb shell input keyevent 66; sleep 2
sees 'codebreaker' || trouble
shot typed

# a newer version installs over it (same key), and the app still opens
adb shell am force-stop "$id"
adb install -r "$apk"
start
sees 'Welcome to the EDX Terminal Arcade' || trouble
shot updated
