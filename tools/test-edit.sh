#!/usr/bin/env bash
# Runs the EditMode tests and prints a summary.
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"
run_tests EditMode edit
