---
name: skill-creator
description: Use when adding or editing a repo-local skill under .agents/skills/ (mirrored to .claude/skills/) in MonadicTypes.NET, so skills stay short, trigger at the right moment, point at the authoritative documents instead of copying them, and agree with AGENTS.md.
---

# Writing a skill

A skill tells an agent how to do one kind of task in this repository. Rules belong in `AGENTS.md`, facts in
`docs/`; a skill sequences them for a task and names the traps.

## Shape
- `.agents/skills/<kebab-name>/SKILL.md` with front matter `name` (matching the folder) and `description`.
  This is the shared format Codex and Claude Code both read; keep the front matter to those two fields so
  every agent accepts it.
- Edit only `.agents/skills/`. Run `eng/sync-agent-skills.sh` to refresh the Claude Code mirror in
  `.claude/skills/` and commit both; CI runs it with `--check`.
- Write for any agent: no tool names that only one agent has, and no instruction that assumes a particular
  agent's features. Say "a fresh reviewer" rather than naming a subagent tool.
- **The description decides when it loads.** Start with "Use when ...", and name the files, tools, symptoms
  and words that should trigger it. A vague description never fires; an over-broad one fires on everything.
- **Short.** Aim for one screen. Link `docs/` and `AGENTS.md` rather than restating them; a copied fact goes
  stale in two places.
- Concrete over abstract: exact commands, file paths, diagnostic ids, and the symptom-to-cause table a
  newcomer would need.
- Every rule states its reason in a clause. Agents follow a reason better than a bare instruction, and a
  reviewer can tell when the reason no longer holds.

## Keep the set consistent
- Add the skill to the table in `AGENTS.md`. Do not duplicate another skill's scope; extend it.
- When a document a skill links to moves or changes meaning, update the skill in the same change.
- A skill never contradicts `AGENTS.md`. If one must change, change `AGENTS.md` deliberately.
- Public repository: no private context, people or links (`AGENTS.md`).

## Test it
Read the skill as a fresh agent would, with only the task in hand: could you do the task from it and the
documents it links, without guessing? Check that every command runs and every path exists.
