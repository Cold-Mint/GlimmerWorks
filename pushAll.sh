#!/usr/bin/env bash
# Enable strict mode for bash.
# 启用 bash 的严格模式：
# -e Any command failure will immediately terminate the program.
# -e 任一命令失败立即退出。
# -u Errors will occur if variables are not defined.
# -u 使用未定义变量报错。
# -o pipefail The entire pipeline will fail if any command within it fails.
# -o pipefail 管道中任一命令失败则整个管道失败。
set -euo pipefail

# Obtain the absolute path of the directory where the script is located (after normalization), and switch to it.
# 取得脚本所在目录的绝对路径（规范化后），并切换进去。
# This way, no matter from which directory the script is called, all subsequent git operations will be based on the directory where the script is located.
# 这样无论从哪个目录调用脚本，后续 git 操作都基于脚本所在目录。
ROOT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" >/dev/null 2>&1 && pwd)"
cd "$ROOT_DIR"

# Obtaining submission information: Prefer to use command-line parameters (all parameters combined into one message), otherwise read interactively.
# 获取提交信息：优先使用命令行参数（所有参数拼成一条消息），否则交互式读取。
if [[ $# -gt 0 ]]; then
    MESSAGE="$*"
else
    read -r -p "Commit message: " MESSAGE
fi

# The submitted information must not be empty and cannot consist solely of blank characters.
# ${MESSAGE//[[:space:]]/} will remove all blank characters before the judgment is made.
# 校验提交信息不能为空，也不能是纯空白字符。
# ${MESSAGE//[[:space:]]/} 会删除所有空白字符后再判断。
if [[ -z "${MESSAGE//[[:space:]]/}" ]]; then
    echo "error: a commit message is required." >&2
    exit 1
fi

# Confirm that the current directory is within the Git working tree; otherwise, report an error and exit.
# 确认当前目录位于 Git 工作树中，否则报错退出。
if ! git rev-parse --is-inside-work-tree >/dev/null 2>&1; then
    echo "error: $ROOT_DIR is not a git repository" >&2
    exit 1
fi

# Automatically rewrite the HTTPS URL of origin to an SSH URL,
# avoiding the need to enter a username/password or token when pushing over HTTPS.
# 把 origin 的 HTTPS 地址自动改写为 SSH 地址，
# 避免推送时走 HTTPS 需要输入账号密码/令牌。
ensure_ssh_origin() {
    local url
    # Read the URL of origin; return an empty string if there is no origin (no error).
    # 读取 origin 的 URL；没有 origin 时返回空字符串（不报错）。
    url="$(git remote get-url origin 2>/dev/null || true)"
    if [[ -z "$url" ]]; then
        return 0
    fi

    # Match https://github.com/... or https://user@github.com/...
    # Capture the part after github.com/ and build git@github.com:...
    # 匹配 https://github.com/... 或 https://user@github.com/...
    # 捕获 github.com/ 之后的部分，拼接成 git@github.com:...
    if [[ "$url" =~ ^https?://([^@/]+@)?github\.com/(.+)$ ]]; then
        local ssh_url="git@github.com:${BASH_REMATCH[2]}"
        echo "    switching origin to SSH: $ssh_url"
        git remote set-url origin "$ssh_url"
    fi
}

# For a single repository: commit local changes, handle detached HEAD,
# switch origin to SSH, and push.
# 对单个仓库执行：提交本地改动、处理 detached HEAD、切换 origin 为 SSH、推送。
# Parameters:
#   $1 directory The repository directory
#   $2 label     Display name (submodule path or "main repository")
# 参数：
#   $1 directory 仓库目录
#   $2 label     显示用名称（子模块路径或 main repository）
commit_and_push_repo() {
    local directory="$1"
    local label="$2"

    # An uninitialized submodule has no .git, so skip it directly.
    # 子模块未初始化时没有 .git，直接跳过。
    if [[ ! -e "$directory/.git" ]]; then
        echo "==> skip $label (submodule is not initialized)"
        return 0
    fi

    echo "==> $label"
    # Use a subshell to isolate cd, so it does not affect the outer loop.
    # 用子 shell 隔离 cd，避免影响外层循环。
    (
        cd "$directory"

        # Record the current branch name; symbolic-ref fails in detached HEAD state,
        # so use || true to make branch an empty string and handle it separately later.
        # 记录当前分支名；detached HEAD 状态下 symbolic-ref 会失败，
        # 用 || true 让 branch 为空字符串，后续单独处理。
        local branch
        branch="$(git symbolic-ref --quiet --short HEAD || true)"

        # If there are uncommitted changes (including untracked files), stage and commit them.
        # 有未提交改动（含未跟踪文件）就暂存并提交。
        if [[ -n "$(git status --porcelain)" ]]; then
            git add -A
            git commit -m "$MESSAGE"
        else
            echo "    no local changes"
        fi

        # Handle the detached HEAD state: decide whether it can be safely attached to main and pushed.
        # 处理 detached HEAD 状态：决定能否安全地挂到 main 并推送。
        if [[ -z "$branch" ]]; then
            local head_sha
            head_sha="$(git rev-parse HEAD)"

            # Without origin/main, it is impossible to judge; report an error and exit.
            # 没有 origin/main 就无法判断，报错退出。
            if ! git rev-parse --verify --quiet origin/main >/dev/null; then
                echo "error: $label is in detached HEAD state and origin/main does not exist." >&2
                exit 1
            fi

            # HEAD is an ancestor of origin/main, i.e. not ahead; there is nothing new to push.
            # HEAD 是 origin/main 的祖先，即不领先，没有新提交可推。
            if git merge-base --is-ancestor "$head_sha" origin/main; then
                echo "    detached HEAD is not ahead of origin/main; nothing to push"
                exit 0
            fi

            # origin/main is an ancestor of HEAD, i.e. HEAD is ahead; main can safely be moved to that commit.
            # origin/main 是 HEAD 的祖先，即 HEAD 领先，可安全把 main 指到该提交。
            if git merge-base --is-ancestor origin/main "$head_sha"; then
                echo "    attaching main to detached commit $head_sha"
                if git rev-parse --verify --quiet main >/dev/null; then
                    # Local main exists: check it out and fast-forward merge.
                    # 本地已有 main：切过去后快进合并。
                    git checkout main
                    git merge --ff-only "$head_sha"
                else
                    # Local main does not exist: create and switch to main based on that commit.
                    # 本地没有 main：基于该提交创建并切换到 main。
                    git checkout -b main "$head_sha"
                fi
                branch="main"
            else
                # Neither is an ancestor of the other (diverged); refuse to push to prevent mistakes.
                # 两者互不为祖先（分叉），拒绝推送，防止误推。
                echo "error: $label is detached and has diverged from origin/main; refusing to push." >&2
                exit 1
            fi
        fi

        # Ensure origin uses SSH before pushing.
        # 推送前确保 origin 走 SSH。
        ensure_ssh_origin

        echo "    pushing $branch"
        git push origin "$branch"
    )
}

# Commit and push every submodule first, so the parent repository can then
# record the new submodule commit pointers.
# 先提交并推送每个子模块，这样主仓库之后才能记录到新的子模块提交指针。
# git config --file .gitmodules --get-regexp outputs lines like:
#   submodule.foo.path libs/foo
# ${line#* } removes the first space and everything before it, yielding the path.
# git config --file .gitmodules --get-regexp 输出形如：
#   submodule.foo.path libs/foo
# ${line#* } 删除第一个空格及之前的内容，得到路径。
while IFS= read -r line; do
    commit_and_push_repo "${line#* }" "${line#* }"
done < <(git config --file .gitmodules --get-regexp '^submodule\..*\.path$')

# Finally, commit the updated submodule pointers in the main repository and push it.
# 最后提交主仓库中更新后的子模块指针，并推送主仓库。
commit_and_push_repo "." "main repository"