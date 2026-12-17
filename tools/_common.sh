#!/usr/bin/env bash
# Shared helpers for the tools/*.sh scripts. Source it; don't run it.
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT" || exit 1
mkdir -p Logs

fail() { echo "FAIL: $*" >&2; exit 1; }

load_unity() {
  [[ -f .claude/unity-path.txt ]] || fail ".claude/unity-path.txt is missing. Put the full path of your Unity executable in it."
  UNITY="$(head -n 1 .claude/unity-path.txt | tr -d '\r"')"
  [[ -x "$UNITY" ]] || fail "No Unity executable at '$UNITY' (read from .claude/unity-path.txt)."
}

# run_unity <log file> <unity arguments...>   sets UNITY_EXIT
run_unity() {
  local log="$1"; shift
  load_unity
  rm -f "$log"
  UNITY_EXIT=0
  "$UNITY" -batchmode -nographics -projectPath "$ROOT" "$@" -logFile "$log" >/dev/null 2>&1 || UNITY_EXIT=$?
  [[ -f "$log" ]] || fail "Unity wrote no log (exit code $UNITY_EXIT)."
  if grep -qi "another Unity instance is running" "$log"; then
    fail "This project is open in the Unity Editor. Close it and try again."
  fi
  if grep -qiE "No valid Unity Editor license|No ULF license found.*Access token is unavailable" "$log" && [[ $UNITY_EXIT -ne 0 ]]; then
    fail "Unity has no active licence. Open Unity Hub, sign in and activate one."
  fi
}

# Prints compiler errors from anywhere and warnings from our code. Returns 1 if there are any.
check_compiler_output() {
  local log="$1" issues
  issues="$( { grep -E '\): error [A-Z]+[0-9]+' "$log"; grep -E '\): warning [A-Z]+[0-9]+' "$log" | grep 'Assets/_Project/'; } | sort -u)"
  [[ -z "$issues" ]] && return 0
  echo "$issues" >&2
  return 1
}

# run_tests <EditMode|PlayMode> <short name>
run_tests() {
  local platform="$1" name="$2"
  local xml="Logs/$name.xml" log="Logs/$name.log"
  rm -f "$xml"
  # No -quit here: it would stop the Editor before the tests finish.
  # Set TEST_FILTER to a test name, a class or a semicolon-separated list to run just those.
  run_unity "$log" -runTests -testPlatform "$platform" -testResults "$ROOT/$xml" ${TEST_FILTER:+-testFilter "$TEST_FILTER"}
  check_compiler_output "$log" || fail "$platform tests did not run: the code does not compile. See $log"
  [[ -s "$xml" ]] || fail "$platform tests produced no results (Unity exit code $UNITY_EXIT). See $log"

  local header total passed failed skipped inconclusive
  header="$(grep -m 1 -o '<test-run [^>]*>' "$xml")"
  attr() { sed -n "s/.* $1=\"\([^\"]*\)\".*/\1/p" <<<"$header"; }
  total="$(attr total)"; passed="$(attr passed)"; failed="$(attr failed)"
  skipped="$(attr skipped)"; inconclusive="$(attr inconclusive)"

  echo "$platform: total ${total:-?}, passed ${passed:-?}, failed ${failed:-?}, skipped ${skipped:-?}, inconclusive ${inconclusive:-?}"
  grep -E '<test-case .*result="(Failed|Inconclusive)"' "$xml" | sed -n 's/.* fullname="\([^"]*\)".*/  FAILED  \1/p' >&2

  [[ "${total:-0}" -gt 0 ]]        || fail "no $platform tests ran."
  [[ "${failed:-1}" -eq 0 ]]       || fail "$failed $platform test(s) failed. See $xml"
  [[ "${inconclusive:-0}" -eq 0 ]] || fail "$inconclusive $platform test(s) were inconclusive. See $xml"
  [[ $UNITY_EXIT -eq 0 ]]          || fail "Unity exited with code $UNITY_EXIT. See $log"
  echo "PASS: $platform tests"
}
