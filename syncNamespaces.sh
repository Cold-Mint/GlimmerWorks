#!/usr/bin/env bash
set -euo pipefail

# Sync C# file-scoped namespace declarations with their directory layout.
# Usage:
#   ./syncNamespaces.sh [--dry-run] [source-dir:root-namespace ...]
# Example:
#   ./syncNamespaces.sh Core/src:GlimmerWorks.Core Visual:GlimmerWorks.Visual

DRY_RUN=0
ROOTS=()

for arg in "$@"; do
    case "$arg" in
        -n|--dry-run)
            DRY_RUN=1
            ;;
        -h|--help)
            sed -n '2,8p' "$0" | sed 's/^# \{0,1\}//'
            exit 0
            ;;
        *:*)
            ROOTS+=("$arg")
            ;;
        *)
            echo "Invalid argument: $arg" >&2
            exit 1
            ;;
    esac
done

if [ "${#ROOTS[@]}" -eq 0 ]; then
    ROOTS=("Core/src:GlimmerWorks.Core" "Visual:GlimmerWorks.Visual")
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR"

to_pascal_case() {
    local segment="$1"
    local result=""
    local part
    local rest
    # Split on '-' or '_' and capitalize each part while preserving inner capitals.
    IFS='-_' read -ra parts <<< "$segment"
    for part in "${parts[@]}"; do
        if [ -z "$part" ]; then
            continue
        fi
        rest="${part:1}"
        result+="$(printf '%s' "${part:0:1}" | tr '[:lower:]' '[:upper:]')${rest}"
    done
    printf '%s' "$result"
}

total_changed=0

for root_entry in "${ROOTS[@]}"; do
    source_dir="${root_entry%%:*}"
    base_namespace="${root_entry#*:}"
    source_dir="${source_dir%/}"

    if [ ! -d "$source_dir" ]; then
        echo "Skip missing directory: $source_dir" >&2
        continue
    fi

    while IFS= read -r -d '' file; do
        relative_path="${file#"$source_dir"/}"
        relative_dir="$(dirname "$relative_path")"

        expected_namespace="$base_namespace"
        if [ "$relative_dir" != "." ]; then
            IFS='/' read -ra dir_parts <<< "$relative_dir"
            for part in "${dir_parts[@]}"; do
                expected_namespace+=".$(to_pascal_case "$part")"
            done
        fi

        # Read the current file-scoped namespace, stripping a UTF-8 BOM on the first line.
        current_namespace="$(
            sed -n '1s/^\xEF\xBB\xBF//; /^[[:space:]]*namespace[[:space:]]/ {
                s/^[[:space:]]*namespace[[:space:]]*//;
                s/;.*//;
                p;
                q;
            }' "$file"
        )"

        if [ -z "$current_namespace" ]; then
            echo "No file-scoped namespace found: $file" >&2
            continue
        fi

        if [ "$current_namespace" = "$expected_namespace" ]; then
            continue
        fi

        echo "$file"
        echo "  $current_namespace -> $expected_namespace"

        if [ "$DRY_RUN" -eq 0 ]; then
            sed -i -E "1s/^\xEF\xBB\xBF//; 0,/^[[:space:]]*namespace[[:space:]]+[^;]+;/s//namespace ${expected_namespace};/" "$file"
        fi

        total_changed=$((total_changed + 1))
    done < <(find "$source_dir" -type f -name '*.cs' \
        -not -path '*/obj/*' -not -path '*/bin/*' -print0 | sort -z)
done

if [ "$DRY_RUN" -eq 1 ]; then
    echo "Dry run complete: $total_changed file(s) would change."
else
    echo "Namespace sync complete: $total_changed file(s) changed."
fi
