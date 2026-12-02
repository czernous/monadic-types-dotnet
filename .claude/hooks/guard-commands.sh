#!/usr/bin/env bash
# Claude Code PreToolUse hook: refuses shell commands that defeat this repository's public-repository
# guardrails. Exit code 2 blocks the command and shows the reason to the agent. Agents without hooks are held
# to the same rules by AGENTS.md, the git hooks and CI.
#
# Each pattern matches the command only where a command can start (beginning of the command, after a
# separator, or a new line), so text that merely mentions one, such as documentation written by a command,
# is not blocked.
set -uo pipefail

payload="$(cat)"
start='(^|"command"[[:space:]]*:[[:space:]]*"|;|&&|\|\||\\n|\()[[:space:]]*'

block() {
    echo "Blocked by .claude/hooks/guard-commands.sh: $1" >&2
    exit 2
}

if grep -qE "${start}gh[[:space:]]+pr[[:space:]]+merge\b" <<<"$payload"; then
    block "merge pull requests locally (git merge --no-ff under the noreply identity) and push. GitHub's merge stamps the merging account's email on the merge commit (AGENTS.md, Public repository)."
fi

if grep -qE "${start}git[[:space:]]+add[[:space:]]+(-A|--all|\.)([[:space:]]|\"|$|\\\\n)" <<<"$payload"; then
    block "stage files explicitly by path; a blanket add sweeps in files nobody reviewed."
fi

if grep -qE -- "--no-verify\b" <<<"$payload" ||
    grep -qE "${start}git[[:space:]]+commit\b[^\"]*[[:space:]]-n\b" <<<"$payload"; then
    block "never skip the git hooks; fix what they report (AGENTS.md, Public repository)."
fi

exit 0
