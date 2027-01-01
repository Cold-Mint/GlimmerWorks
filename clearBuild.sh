#!/usr/bin/env bash
set -euo pipefail

clean_dir() {
    local dir="$1"
    rm -rf "$dir/bin" "$dir/obj"
}

clean_dir ./Core
clean_dir ./Visual
clean_dir ./Core.Tests
clean_dir ./Shared
echo Clear Success.
