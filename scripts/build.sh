#!/bin/sh
set -eu
here=$(CDPATH='' cd -- "$(dirname -- "$0")/.." && pwd)
version=$(awk '/^m_EditorVersion:/{print $2}' "$here/ProjectSettings/ProjectVersion.txt")
case $(uname -s) in
  Linux)
    default_editor="$HOME/Unity/Hub/Editor/$version/Editor/Unity"
    set -- -nographics
    ;;
  *)
    default_editor="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
    set --
    ;;
esac
editor=${UNITY_EDITOR:-$default_editor}
if [ ! -x "$editor" ]; then
  printf '%s\n' "Install Unity $version with Android Build Support (SDK, NDK, and OpenJDK). Set UNITY_EDITOR to the editor executable if needed." >&2
  exit 1
fi
mkdir -p "$here/Build"
log="$here/Build/unity-build.log"
apk="$here/Build/span-pico-input.apk"
set -- "$editor" -batchmode "$@" -quit -projectPath "$here" -buildTarget Android \
  -executeMethod SpanInputBuild.BuildAndroid -logFile "$log"
if [ -n "${UNITY_BUILD_CPU:-}" ]; then
  case "$UNITY_BUILD_CPU" in
    *[!0-9]*) printf '%s\n' 'UNITY_BUILD_CPU must be a single logical CPU number.' >&2; exit 1 ;;
  esac
  command -v taskset >/dev/null || { printf '%s\n' 'CPU pinning requires taskset on Linux.' >&2; exit 1; }
  set -- taskset -c "$UNITY_BUILD_CPU" "$@"
fi
# Clear the previous run's log so an old APK cannot pass as a fresh build.
: > "$log"
"$@" || {
  tail -60 "$log" >&2
  exit 1
}
if [ ! -s "$apk" ] || ! grep -Fq "PICO input APK: $apk" "$log"; then
  tail -60 "$log" >&2
  printf '%s\n' "Could not verify the APK from this build. Check $log for details." >&2
  exit 1
fi
printf '%s\n' "$apk"
