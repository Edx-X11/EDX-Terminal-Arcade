#!/bin/bash
# Signs the Android app: app/android/sign.sh UNSIGNED.apk SIGNED.apk
# Android only accepts an update signed with the same key as the app it replaces. With the repository secret
# ANDROID_KEY_PASSWORD and the key the Apps workflow keeps (app/android-key.enc, encrypted with that password) every
# release is signed with the same key. Without them it is signed with a throwaway key, and people have to remove the
# app before installing a newer one.
set -euo pipefail
in=$1 out=$2
tools=$(ls -d "${ANDROID_SDK_ROOT:-$ANDROID_HOME}"/build-tools/* | sort -V | tail -1)
work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
here=$(cd "$(dirname "$0")/.." && pwd)
if [ -n "${ANDROID_KEY_PASSWORD:-}" ] && [ -f "$here/android-key.enc" ]; then
  openssl enc -d -aes-256-cbc -pbkdf2 -iter 600000 -pass env:ANDROID_KEY_PASSWORD -in "$here/android-key.enc" -out "$work/key.p12"
  export KEYPASS=$ANDROID_KEY_PASSWORD
  echo "Signing with the kept key: this release can update the one before it."
else
  export KEYPASS=throwaway-key
  keytool -genkeypair -storetype PKCS12 -keystore "$work/key.p12" -alias edx -storepass:env KEYPASS -keyalg RSA -keysize 3072 -validity 10000 -dname "CN=EDX Terminal Arcade (throwaway key)" 2>/dev/null
  echo "::warning::Signed with a throwaway key (no ANDROID_KEY_PASSWORD secret, or no kept key yet): phones will want the old app removed before this one installs. The wiki's Apps page shows how to fix that."
fi
"$tools/zipalign" -f -p 4 "$in" "$work/aligned.apk"
"$tools/apksigner" sign --ks "$work/key.p12" --ks-key-alias edx --ks-pass env:KEYPASS --key-pass env:KEYPASS --out "$out" "$work/aligned.apk"
"$tools/apksigner" verify --print-certs "$out" | head -4
ls -l "$out"
