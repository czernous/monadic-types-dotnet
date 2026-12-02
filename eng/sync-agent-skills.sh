#!/usr/bin/env bash
# Mirrors the canonical agent skills in .agents/skills into .claude/skills.
#
# Codex reads repository skills from .agents/skills and Claude Code from .claude/skills; both use the same
# SKILL.md format. A symbolic link would serve both from one directory, but Git for Windows clones with
# core.symlinks=false and checks a link out as a plain text file, leaving Claude Code with no skills. So the
# second directory is a byte-for-byte copy, and CI runs this script with --check so the two cannot drift.
#
#   eng/sync-agent-skills.sh          rewrite .claude/skills from .agents/skills
#   eng/sync-agent-skills.sh --check  fail if .claude/skills differs from .agents/skills
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source_dir="$root/.agents/skills"
mirror_dir="$root/.claude/skills"

[[ -d "$source_dir" ]] || { echo "missing canonical skills directory: .agents/skills" >&2; exit 1; }

case "${1:-}" in
    "")
        rm -rf "$mirror_dir"
        mkdir -p "$(dirname "$mirror_dir")"
        cp -R "$source_dir" "$mirror_dir"
        echo "Mirrored .agents/skills into .claude/skills."
        ;;
    --check)
        if ! diff -r "$source_dir" "$mirror_dir" >&2; then
            echo ".claude/skills differs from .agents/skills. Edit .agents/skills, then run eng/sync-agent-skills.sh." >&2
            exit 1
        fi
        echo "Agent skill mirror matches .agents/skills."
        ;;
    *)
        echo "usage: eng/sync-agent-skills.sh [--check]" >&2
        exit 2
        ;;
esac
