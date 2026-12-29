#!/bin/sh
set -eu
here=$(CDPATH='' cd -- "$(dirname -- "$0")/.." && pwd)
apk=${1:-$here/Build/span-pico-input.apk}
if [ ! -f "$apk" ]; then printf '%s\n' "APK not found: $apk. Run scripts/build.sh or pass the path to an existing APK." >&2; exit 1; fi
command -v adb >/dev/null || { printf '%s\n' 'Install Android SDK Platform-Tools and make sure adb is on PATH.' >&2; exit 1; }
# ANDROID_SERIAL can select a single headset when several Android devices are plugged in.
adb get-state >/dev/null
adb install -r "$apk"
adb shell monkey -p com.x2robot.be101.vrinput -c android.intent.category.LAUNCHER 1
