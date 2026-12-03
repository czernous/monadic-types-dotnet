#!/usr/bin/env bash
# Tests for the public-repository guardrails: eng/commit-hygiene.sh, eng/workflow-hygiene.sh and
# .claude/hooks/guard-commands.sh. Each rule is shown to fail on the input it exists to stop and to pass on the
# nearest acceptable one; a guard that only ever passes is indistinguishable from one that checks nothing. CI
# runs this before the real check.
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
hygiene="$root/eng/commit-hygiene.sh"
guard="$root/.claude/hooks/guard-commands.sh"
noreply="12345+someone@users.noreply.github.com"
passed=0
failed=0

expect() {
    local want="$1" name="$2"
    shift 2
    "$@" >/dev/null 2>&1
    local got=$?
    if { [[ "$want" == pass ]] && ((got == 0)); } || { [[ "$want" == fail ]] && ((got != 0)); }; then
        passed=$((passed + 1))
    else
        failed=$((failed + 1))
        echo "FAILED: $name (expected $want, exit $got)" >&2
    fi
}

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
cd "$work"
git init -q -b main repo && cd repo
git config user.name Someone
git config user.email "$noreply"
git config commit.gpgsign false
git config core.autocrlf false

commit() { # commit <author email> <committer email> <message>
    echo "$RANDOM" >>file.txt
    git add file.txt
    GIT_AUTHOR_EMAIL="$1" GIT_COMMITTER_EMAIL="$2" git commit -q --no-verify -m "$3"
    git rev-parse HEAD
}
range_of() { echo "$1~1..$1"; }

base="$(commit "$noreply" "$noreply" "chore: base")"

good="$(commit "$noreply" "$noreply" "fix: a clean commit")"
expect pass "noreply author and committer" "$hygiene" range "$(range_of "$good")"

github="$(commit "$noreply" "noreply@github.com" "Merge pull request #1 from someone/branch")"
expect pass "GitHub as committer" "$hygiene" range "$(range_of "$github")"

bot="$(commit "49699333+dependabot[bot]@users.noreply.github.com" "noreply@github.com" \
    "build: bump a package

Co-authored-by: dependabot[bot] <49699333+dependabot[bot]@users.noreply.github.com>")"
expect pass "Dependabot co-author trailer" "$hygiene" range "$(range_of "$bot")"

work_email="$(commit "someone@example.com" "$noreply" "fix: leaked identity")"
expect fail "non-noreply author" "$hygiene" range "$(range_of "$work_email")"

merge_leak="$(commit "someone@example.com" "noreply@github.com" "Merge pull request #2 from someone/branch")"
expect fail "merge commit stamped with the merging account's email" "$hygiene" range "$(range_of "$merge_leak")"

committer_leak="$(commit "$noreply" "someone@example.com" "fix: committer leak")"
expect fail "non-noreply committer" "$hygiene" range "$(range_of "$committer_leak")"

trailer="$(commit "$noreply" "$noreply" "fix: something

Co-Authored-By: Claude Opus <noreply@anthropic.com>")"
expect fail "AI co-author trailer" "$hygiene" range "$(range_of "$trailer")"

footer="$(commit "$noreply" "$noreply" "docs: something

🤖 Generated with [Claude Code](https://claude.com/claude-code)")"
expect fail "tool-generated footer" "$hygiene" range "$(range_of "$footer")"

expect fail "a range containing one bad commit among good ones" "$hygiene" range "$base..$footer"

# Private terms come from the clone's own .git/info/sensitive-terms, never from a tracked file.
printf '# comment\nexample-corp\n' >.git/info/sensitive-terms
private="$(commit "$noreply" "$noreply" "fix: mention Example-Corp by accident")"
expect fail "private term in a message" "$hygiene" range "$(range_of "$private")"
expect pass "a message without the private term" "$hygiene" range "$(range_of "$good")"

echo "contact us at Example-Corp" >leak.txt && git add leak.txt
expect fail "private term in staged additions" "$hygiene" staged
git reset -q leak.txt && rm leak.txt
echo "nothing private" >clean.txt && git add clean.txt
expect pass "staged additions without private terms" "$hygiene" staged
git reset -q clean.txt && rm clean.txt
rm .git/info/sensitive-terms

printf 'fix: clean\n' >msg.txt
expect pass "message mode: clean message, noreply identity" "$hygiene" message msg.txt
printf 'fix: x\n\nCo-authored-by: Codex <codex@openai.com>\n' >msg.txt
expect fail "message mode: AI trailer" "$hygiene" message msg.txt
printf 'fix: clean\n' >msg.txt
expect fail "message mode: identity not noreply" env GIT_AUTHOR_EMAIL=someone@example.com "$hygiene" message msg.txt

# The agent hook reads the tool payload as JSON on stdin.
hook() { printf '{"tool_name":"Bash","tool_input":{"command":"%s"}}' "$1" | bash "$guard"; }
expect fail "hook: gh pr merge" hook "gh pr merge 45 --merge"
expect fail "hook: gh pr merge after a separator" hook "cd repo && gh pr merge 45"
expect fail "hook: git add -A" hook "git add -A"
expect fail "hook: git add ." hook "git add ."
expect fail "hook: --no-verify" hook "git commit --no-verify -m x"
expect fail "hook: git commit -n" hook "git commit -n -m x"
expect pass "hook: explicit git add" hook "git add eng/commit-hygiene.sh"
expect pass "hook: ordinary commit" hook "git commit -m \\\"fix: no -n here\\\""
expect pass "hook: documentation that mentions gh pr merge" hook "printf 'never use gh pr merge here' > notes.txt"
expect pass "hook: gh pr view" hook "gh pr view 45"

# Workflow supply-chain rules: every action pinned to a commit SHA, no write grant at workflow level.
workflows="$root/eng/workflow-hygiene.sh"
sha="0123456789abcdef0123456789abcdef01234567"
workflow() { # workflow <name> <body>: writes a fixture and prints its path
    printf '%s\n' "$2" >"$work/$1.yml"
    echo "$work/$1.yml"
}
pinned="$(workflow pinned "name: x
on: push
permissions:
  contents: read
jobs:
  build:
    runs-on: ubuntu-latest
    permissions:
      contents: write
      id-token: write
    steps:
      - uses: actions/checkout@$sha # v7.0.1
      - uses: './.github/actions/local'
      - name: Quoted
        uses: \"actions/setup-dotnet@$sha\"  # v6.1.0")"
expect pass "workflow: pinned actions, read-only top level, job-level write" "$workflows" "$pinned"
expect fail "workflow: action on a tag" "$workflows" "$(workflow tag "jobs:
  b:
    steps:
      - uses: actions/checkout@v7")"
expect fail "workflow: action on a branch" "$workflows" "$(workflow branch "jobs:
  b:
    steps:
      - uses: actions/checkout@main # v7.0.1")"
expect fail "workflow: SHA without a release comment" "$workflows" "$(workflow bare "jobs:
  b:
    steps:
      - uses: actions/checkout@$sha")"
expect fail "workflow: SHA with a major-only comment" "$workflows" "$(workflow major "jobs:
  b:
    steps:
      - uses: actions/checkout@$sha # v7")"
expect fail "workflow: abbreviated SHA" "$workflows" "$(workflow short "jobs:
  b:
    steps:
      - uses: actions/checkout@${sha:0:12} # v7.0.1")"
expect fail "workflow: write scope at top level" "$workflows" "$(workflow top-write "permissions:
  contents: read
  id-token: write
jobs: {}")"
expect fail "workflow: write-all at top level" "$workflows" "$(workflow write-all "permissions: write-all
jobs: {}")"
expect fail "workflow: inline write map at top level" "$workflows" "$(workflow inline "permissions: { contents: write }
jobs: {}")"
expect fail "workflow: one bad file among good ones" "$workflows" "$pinned" "$work/top-write.yml"
expect pass "workflow: the repository's own workflows" "$workflows"

echo "guardrails: $passed passed, $failed failed"
((failed == 0))
