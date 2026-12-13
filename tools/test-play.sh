#!/usr/bin/env bash
# Runs the PlayMode tests and prints a summary.
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"
run_tests PlayMode play
