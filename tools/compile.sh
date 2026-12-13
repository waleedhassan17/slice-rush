#!/usr/bin/env bash
# Compiles the project in batch mode. Fails on any error, or any warning from our code.
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"
run_unity Logs/compile.log -quit
check_compiler_output Logs/compile.log || fail "compile problems listed above. See Logs/compile.log"
[[ $UNITY_EXIT -eq 0 ]] || fail "Unity exited with code $UNITY_EXIT. See Logs/compile.log"
echo "PASS: compile"
