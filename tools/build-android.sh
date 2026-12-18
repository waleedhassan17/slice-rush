#!/usr/bin/env bash
# Builds the Android APK in batch mode into Builds/Android. The Editor must be closed.
#
#   tools/build-android.sh                 release build, signed with the keystore from the environment
#   tools/build-android.sh --development   development build, may use the debug key
#   tools/build-android.sh --output DIR    build into DIR instead of Builds/Android
#
# A release build needs these environment variables (see README.md, "Creating a keystore"):
#   SLICERUSH_KEYSTORE_PATH  SLICERUSH_KEYSTORE_PASS  SLICERUSH_KEY_ALIAS  SLICERUSH_KEY_PASS
# They are never written to a file or a log.
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

extra=()
while [[ $# -gt 0 ]]; do
  case "$1" in
    --development) extra+=(-sliceDevelopment); shift ;;
    --output) [[ -n "${2:-}" ]] || fail "--output needs a folder"; extra+=(-sliceOutput "$2"); shift 2 ;;
    *) fail "unknown option '$1'. Usage: tools/build-android.sh [--development] [--output DIR]" ;;
  esac
done

# -nographics is fine here: nothing is drawn while building.
run_unity Logs/build.log -buildTarget Android -executeMethod SliceRush.EditorTools.BuildScript.BuildAndroid "${extra[@]}" -quit
check_compiler_output Logs/build.log || fail "the build did not start: the code does not compile. See Logs/build.log"
grep -E '^\[Build\]' Logs/build.log || true
[[ $UNITY_EXIT -eq 0 ]] || fail "the Android build failed (Unity exit code $UNITY_EXIT). See Logs/build.log"
echo "PASS: Android build"
