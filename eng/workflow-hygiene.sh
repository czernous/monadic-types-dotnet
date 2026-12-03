#!/usr/bin/env bash
# The supply-chain rules for GitHub Actions workflows, checked by eng/guardrails.test.sh in CI.
#
#   1. Every `uses:` names a 40-character commit SHA followed by a `# vX.Y.Z` comment. A tag or branch can be
#      moved to different code after review; a commit SHA cannot. The comment records which release the SHA
#      is, and Dependabot rewrites both together. Local actions (`./...`) are this repository's own code and
#      are exempt.
#   2. A workflow's top-level `permissions:` grants read scopes only. Write access is granted on the job that
#      needs it, so a step in any other job never holds a token that can change the repository.
#
# Usage:
#   eng/workflow-hygiene.sh [workflow.yml ...]   defaults to .github/workflows/*.yml
set -euo pipefail

if (($# == 0)); then
    root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
    set -- "$root"/.github/workflows/*.yml
fi

failures=0
for file in "$@"; do
    [[ -f "$file" ]] || { echo "workflow-hygiene: no such file: $file" >&2; failures=$((failures + 1)); continue; }
    while IFS= read -r finding; do
        echo "workflow-hygiene: $file: $finding" >&2
        failures=$((failures + 1))
    done < <(awk '
        { sub(/\r$/, "") }

        # Rule 1: pinned actions.
        /^[[:space:]]*(-[[:space:]]+)?uses:[[:space:]]*/ {
            line = $0
            sub(/^[[:space:]]*(-[[:space:]]+)?uses:[[:space:]]*/, "", line)
            ref = line
            sub(/[[:space:]].*$/, "", ref)
            rest = substr(line, length(ref) + 1)
            gsub(/["\047]/, "", ref)
            if (ref ~ /^\.\//) next
            # No {40} interval: mawk, the default awk on Ubuntu runners, may not support one.
            sha = ref
            sub(/^[^@]*@/, "", sha)
            if (ref !~ /^[^@]+@[0-9a-f]+$/ || length(sha) != 40) {
                printf "line %d: %s is not pinned to a commit SHA\n", NR, ref
            } else if (rest !~ /^[[:space:]]+#[[:space:]]*v[0-9]+\.[0-9]+\.[0-9]+([^0-9.]|$)/) {
                printf "line %d: %s has no # vX.Y.Z comment naming its release\n", NR, ref
            }
        }

        # Rule 2: top-level permissions are read-only.
        /^[^[:space:]#]/ { in_permissions = 0 }
        /^permissions:/ {
            value = $0
            sub(/^permissions:[[:space:]]*/, "", value)
            sub(/[[:space:]]*#.*$/, "", value)
            if (value ~ /write/) printf "line %d: workflow-level permissions grant write: %s\n", NR, value
            else if (value == "") in_permissions = 1
            next
        }
        in_permissions && /^[[:space:]]+[^[:space:]#]/ {
            entry = $0
            sub(/[[:space:]]*#.*$/, "", entry)
            if (entry ~ /:[[:space:]]*write([[:space:]]|$)/) {
                gsub(/^[[:space:]]+/, "", entry)
                printf "line %d: workflow-level permissions grant write: %s\n", NR, entry
            }
        }
    ' "$file")
done

((failures == 0))
