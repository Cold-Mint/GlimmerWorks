#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" >/dev/null 2>&1 && pwd)"
cd "$ROOT_DIR"

if [[ $# -gt 0 ]]; then
    MESSAGE="$*"
else
    read -r -p "Commit message: " MESSAGE
fi

if [[ -z "${MESSAGE//[[:space:]]/}" ]]; then
    echo "error: a commit message is required." >&2
    exit 1
fi

if ! git rev-parse --is-inside-work-tree >/dev/null 2>&1; then
    echo "error: $ROOT_DIR is not a git repository" >&2
    exit 1
fi

ensure_ssh_origin() {
    local url
    url="$(git remote get-url origin 2>/dev/null || true)"
    if [[ -z "$url" ]]; then
        return 0
    fi

    if [[ "$url" =~ ^https?://([^@/]+@)?github\.com/(.+)$ ]]; then
        local ssh_url="git@github.com:${BASH_REMATCH[2]}"
        echo "    switching origin to SSH: $ssh_url"
        git remote set-url origin "$ssh_url"
    fi
}

commit_and_push_repo() {
    local directory="$1"
    local label="$2"

    if [[ ! -e "$directory/.git" ]]; then
        echo "==> skip $label (submodule is not initialized)"
        return 0
    fi

    echo "==> $label"
    (
        cd "$directory"

        local branch
        branch="$(git symbolic-ref --quiet --short HEAD || true)"

        if [[ -n "$(git status --porcelain)" ]]; then
            git add -A
            git commit -m "$MESSAGE"
        else
            echo "    no local changes"
        fi

        if [[ -z "$branch" ]]; then
            local head_sha
            head_sha="$(git rev-parse HEAD)"

            if ! git rev-parse --verify --quiet origin/main >/dev/null; then
                echo "error: $label is in detached HEAD state and origin/main does not exist." >&2
                exit 1
            fi

            if git merge-base --is-ancestor "$head_sha" origin/main; then
                echo "    detached HEAD is not ahead of origin/main; nothing to push"
                exit 0
            fi

            if git merge-base --is-ancestor origin/main "$head_sha"; then
                echo "    attaching main to detached commit $head_sha"
                if git rev-parse --verify --quiet main >/dev/null; then
                    git checkout main
                    git merge --ff-only "$head_sha"
                else
                    git checkout -b main "$head_sha"
                fi
                branch="main"
            else
                echo "error: $label is detached and has diverged from origin/main; refusing to push." >&2
                exit 1
            fi
        fi

        ensure_ssh_origin

        echo "    pushing $branch"
        git push origin "$branch"
    )
}

# Commit and push every submodule first, so the parent repository can then
# record the new submodule commits.
while IFS= read -r line; do
    commit_and_push_repo "${line#* }" "${line#* }"
done < <(git config --file .gitmodules --get-regexp '^submodule\..*\.path$')

# Finally commit the updated submodule pointers and push the main repository.
commit_and_push_repo "." "main repository"
