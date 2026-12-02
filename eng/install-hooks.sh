#!/usr/bin/env bash
# Enables the repository's git hooks for this clone and prepares the private term list.
#
# Run once per clone, and by every agent before its first commit. The hooks enforce locally what CI enforces
# on every pull request and push (eng/commit-hygiene.sh): a GitHub noreply identity, no AI co-author trailers,
# and no private terms. Finding a problem before it is committed avoids rewriting public history afterwards.
set -euo pipefail

root="$(git rev-parse --show-toplevel)"
cd "$root"

git config core.hooksPath .githooks
chmod +x .githooks/* eng/*.sh 2>/dev/null || true

terms="$(git rev-parse --git-common-dir)/info/sensitive-terms"
if [[ ! -f "$terms" ]]; then
    mkdir -p "$(dirname "$terms")"
    cat >"$terms" <<'TERMS'
# Private terms that must never appear in this public repository: one case-insensitive fixed string per
# line, for example an employer's name or email domain, colleagues' names, internal product names.
# This file lives in .git/info and is never committed. Lines starting with # are ignored.
TERMS
    echo "Created $terms: add your private terms to it."
fi

email="$(git config user.email || true)"
if [[ ! "$email" =~ @users\.noreply\.github\.com$ ]]; then
    echo "git user.email is '${email:-unset}'. Commits must use a GitHub noreply address:" >&2
    echo "  git config user.email <id>+<login>@users.noreply.github.com" >&2
    exit 1
fi

echo "Hooks enabled (core.hooksPath=.githooks); identity $email."
