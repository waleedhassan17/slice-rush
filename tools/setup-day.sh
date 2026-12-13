#!/usr/bin/env bash
# Runs one day's Editor setup in batch mode.  Usage: tools/setup-day.sh 1
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"
[[ "${1:-}" =~ ^[0-9]+$ ]] || fail "usage: tools/setup-day.sh <day number>"
run_unity Logs/setup.log -executeMethod "SliceRush.EditorTools.DaySetup.RunDay$1" -quit
check_compiler_output Logs/setup.log || fail "compile problems listed above. See Logs/setup.log"
[[ $UNITY_EXIT -eq 0 ]] || fail "Day $1 setup failed (Unity exit code $UNITY_EXIT). See Logs/setup.log"
grep -E '^\[Setup\]' Logs/setup.log || true
echo "PASS: Day $1 setup"
