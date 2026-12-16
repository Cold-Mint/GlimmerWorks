#!/usr/bin/env bash
set -euo pipefail

clean_dir() {
    local dir="$1"
    rm -rf "$dir/bin" "$dir/obj"
}

clean_dir ./Game
clean_dir ./Engine
echo Clear Success.
