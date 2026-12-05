# 0014. Public-repository rules are enforced mechanically

- Status: Accepted
- Date: 2026-12-02

## Context

The repository is public, and its commits are written by the maintainer and by coding agents. `AGENTS.md`
already stated the rules: no private information, no AI co-author trailers, the maintainer's own identity.
On 2 December 2026 they were broken twice, with the rules in place:

- Seven commits reached `master` carrying a work email address, because the clone had no repository-local
  identity and fell back to a global one.
- After that history was rewritten, three merge commits carried the same address again. They had been
  created by GitHub's merge (`gh pr merge`), which stamps the merging account's email on the merge commit;
  the commits being merged were clean.

Both times the history of a public default branch had to be rewritten and force-pushed, which moves the
published commits behind a release, and GitHub keeps the original commits reachable from pull-request refs
until GitHub Support purges them. A written rule did not stop either leak; the second came from a tool's
behaviour that no rule had anticipated.

## Decision

The rules are checked by code, in one script (`eng/commit-hygiene.sh`) that every layer calls:

- Author email must be a GitHub noreply address; the committer may also be GitHub itself. Requiring noreply
  catches any leaked address without this public repository naming the domain it guards against.
- No AI co-author trailer and no tool-generated footer in a commit message.
- No term from the clone's private list, `.git/info/sensitive-terms`, in a message, an identity or a staged
  addition. The list is never committed.

The layers:

1. **Git hooks** (`.githooks/`, enabled by `eng/install-hooks.sh`): `commit-msg` and `pre-commit` stop a
   problem before it becomes a commit. They work for any agent or person, since every one commits through git.
2. **CI** (the Commit hygiene job): checks every commit a pull request or push adds, merge commits included,
   and is part of the required pull request check. It is the gate; the hooks are opt-in per clone.
3. **Claude Code hook** (`.claude/hooks/guard-commands.sh`): blocks the commands that defeat the other
   layers (`gh pr merge`, `git add -A`, `--no-verify`) before they run.
4. Pull requests are merged with GitHub's merge button from an account whose email is private (amended
   5 December 2026, below). Agents never merge.

## Consequences

- A leak is caught before it is pushed (hooks) or before it is merged (CI), instead of after it is public.
- Commits under a personal non-noreply address are refused too. Earlier history is unaffected: CI checks only
  the commits a change adds.
- On a push to `master` the CI check reports after the fact; it cannot prevent a direct push. The branch
  ruleset, which refuses force pushes and requires the pull request check, is what prevents that.
- The private term list exists per clone. A fresh clone without it still has the noreply and trailer checks.
- Agents other than Claude Code have no pre-execution hook here; they rely on the git hooks and CI.

## Evidence

- `eng/commit-hygiene.sh`, `.githooks/commit-msg`, `.githooks/pre-commit`, `eng/install-hooks.sh`,
  `.claude/hooks/guard-commands.sh`, `.github/workflows/ci.yml` (Commit hygiene job).
- `eng/guardrails.test.sh` (run by CI before the check): each rule fails on the input it exists to stop and
  passes on the nearest acceptable one, including a merge commit stamped with a non-noreply email.
- Run over the original, pre-rewrite commits of the .NET 11 change (`fdb175e~1..fdb175e`, still in a local
  object store), the check reports 14 problems; over `ab2a037..master` after the rewrites it reports none.

## Revisit when

- GitHub changes how it attributes merge commits, or the maintainer wants a non-noreply identity.
- Another agent tool used here gains pre-execution hooks; give it the same command guard.

## Amendment, 5 December 2026: the merge layer could not be followed

Layer 4 said to merge locally and push. The `master` ruleset requires a pull request, so that push is refused,
and the merge button was the only way to merge. Sixteen pull requests (#56 to #75) were squash-merged with it
from an account whose email was not private, and each squash commit carries that address as its author. The
Commit hygiene job reported every one, but only on the push to `master`: GitHub creates the squash commit at
merge time, after every pull request check has run, so no check can refuse it.

Those commits remain in history; replacing them needs a force push the ruleset exists to refuse. What changes
is the rule. A pull request is merged with the button, from an account with "Keep my email addresses private"
on, so GitHub stamps the account's noreply address instead. That setting lives on the account, not in this
repository, so it is a stated rule rather than a gate; the Commit hygiene job on `master` remains the signal
that it was broken.
