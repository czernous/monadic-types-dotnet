#!/usr/bin/env bash
# The public-repository rules for commits, in one place for the git hooks, CI and agent hooks.
#
# This repository is public. Two kinds of leak have reached master before and had to be rewritten out of
# history: a work email address in commit metadata (once from a local git identity, once from merge commits
# GitHub created with the merging account's email) and AI co-author trailers. Written rules did not prevent
# either, so these checks do:
#
#   1. Every commit's author email is a GitHub noreply address (<id>+<login>@users.noreply.github.com). The
#      committer may also be GitHub itself (noreply@github.com). Requiring noreply catches a leaked address
#      without this public file having to name the domain it guards against.
#   2. No commit message carries an AI co-author trailer or a tool-generated footer.
#   3. Optionally, no commit message, identity or staged addition contains a term from the clone's private
#      list in .git/info/sensitive-terms (one case-insensitive fixed string per line, # for comments). That
#      file is never committed, so the public repository does not disclose what it protects.
#
# Usage:
#   eng/commit-hygiene.sh message <file>    commit-msg hook: the message plus the current identity
#   eng/commit-hygiene.sh staged            pre-commit hook: private terms in staged additions
#   eng/commit-hygiene.sh range <a>..<b>    CI: every commit in the range
set -euo pipefail

noreply_author='@users\.noreply\.github\.com$'
noreply_committer='(@users\.noreply\.github\.com|^noreply@github\.com)$'
ai_trailer='^co-authored-by:.*(claude|anthropic|openai|codex|chatgpt|copilot|gemini|cursor|\bgpt)'
ai_footer='generated (with|by) \[?(claude|codex|chatgpt|copilot|gemini|cursor)|🤖 generated'

failures=0
fail() {
    echo "commit-hygiene: $*" >&2
    failures=$((failures + 1))
}

terms_file() {
    local common
    common="$(git rev-parse --git-common-dir 2>/dev/null)" || return 1
    [[ -f "$common/info/sensitive-terms" ]] && printf '%s' "$common/info/sensitive-terms"
}

# Prints each private term found in stdin. Never prints the text around it, so a CI log or terminal does not
# repeat what it found.
private_terms_in() {
    local file text term
    file="$(terms_file)" || return 0
    text="$(cat)"
    while IFS= read -r term || [[ -n "$term" ]]; do
        term="${term%$'\r'}"
        [[ -z "$term" || "$term" == \#* ]] && continue
        if grep -qiF -- "$term" <<<"$text"; then
            printf '%s\n' "$term"
        fi
    done <"$file"
}

check_identity() {
    local label="$1" author="$2" committer="$3"
    [[ "$author" =~ $noreply_author ]] ||
        fail "$label: author email is not a GitHub noreply address; set git config user.email to <id>+<login>@users.noreply.github.com"
    [[ "$committer" =~ $noreply_committer ]] ||
        fail "$label: committer email is not a GitHub noreply address"
    local found
    found="$(printf '%s\n%s\n' "$author" "$committer" | private_terms_in)"
    [[ -z "$found" ]] || fail "$label: identity contains a private term"
}

check_message() {
    local label="$1" message="$2"
    if grep -qiE -- "$ai_trailer" <<<"$message"; then
        fail "$label: message carries an AI co-author trailer"
    fi
    if grep -qiE -- "$ai_footer" <<<"$message"; then
        fail "$label: message carries a tool-generated footer"
    fi
    local found
    found="$(private_terms_in <<<"$message")"
    [[ -z "$found" ]] || fail "$label: message contains a private term"
}

email_of() { sed -E 's/^.*<([^>]*)>.*$/\1/' <<<"$1"; }

case "${1:-}" in
    message)
        [[ -f "${2:-}" ]] || { echo "usage: eng/commit-hygiene.sh message <file>" >&2; exit 2; }
        # Git strips comment lines from the final message; check what will be recorded.
        message="$(grep -v '^#' "$2" || true)"
        check_message "commit" "$message"
        check_identity "commit" \
            "$(email_of "$(git var GIT_AUTHOR_IDENT)")" \
            "$(email_of "$(git var GIT_COMMITTER_IDENT)")"
        ;;
    staged)
        added="$(git diff --cached --no-color -U0 | grep -E '^\+' | grep -vE '^\+\+\+ ' || true)"
        if [[ -n "$added" ]]; then
            found="$(private_terms_in <<<"$added")"
            [[ -z "$found" ]] || fail "staged changes add a private term; remove it before committing"
        fi
        ;;
    range)
        [[ "${2:-}" == *..* ]] || { echo "usage: eng/commit-hygiene.sh range <a>..<b>" >&2; exit 2; }
        count=0
        while IFS= read -r sha; do
            [[ -n "$sha" ]] || continue
            count=$((count + 1))
            short="${sha:0:7}"
            check_identity "$short" "$(git log -1 --format=%ae "$sha")" "$(git log -1 --format=%ce "$sha")"
            check_message "$short" "$(git log -1 --format=%B "$sha")"
        done < <(git rev-list "$2")
        echo "commit-hygiene: checked $count commit(s) in $2"
        ;;
    *)
        echo "usage: eng/commit-hygiene.sh message <file> | staged | range <a>..<b>" >&2
        exit 2
        ;;
esac

if ((failures > 0)); then
    echo "commit-hygiene: $failures problem(s); see AGENTS.md, \"Public repository\"" >&2
    exit 1
fi
