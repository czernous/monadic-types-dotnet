---
name: working-a-change
description: Use at the start of any non-trivial change in MonadicTypes.NET to run it through the repository's flow and quality gates end to end - understand the contract, pick the right sub-skill, work test-first, verify every affected gate on both target frameworks, review, and open the pull request. The orchestrator that ties the other skills together.
---

# Working a change

The canonical path from task to pull request. It composes the focused skills rather than repeating them.
`AGENTS.md` holds the rules; this skill holds the order.

**Requires:** the SDK pinned in `global.json` (11.0.100, no roll-forward) and the .NET 10 shared runtimes,
including ASP.NET Core, for the `net10.0` tests. Check with `dotnet --list-sdks` and `dotnet --list-runtimes`.
If either is missing, say so and give the install command; a suite you could not run did not pass.

## 1. Understand before changing
- Read the issue, the relevant source, its XML documentation and its tests. A reported behaviour is a defect
  only once it contradicts a documented contract; otherwise it is a design question (`docs/agents/domain.md`).
- Read the nearest existing member and mirror its shape: overload set, caller-state form, XML layout, tests.
  `docs/coding-style.md` states the conventions with their reasons; run its checklist before opening the
  pull request.
- The library is heading for a union-type redesign. Change existing implementation only as far as the task
  needs.
- Pick the sub-skill: `modern-dotnet` (any C#), `public-api-design` (new or changed public surface),
  `analyzers-and-generators`, `performance` (anything on a success or composition path),
  `guarded-simplify` (refactoring for clarity), `dependency-change`, `native-tooling`.

## 2. Build it test-first
- Write the failing test first and watch it fail for the right reason (`writing-tests`). Overload and inference
  behaviour is tested with natural consumer syntax.
- Smallest change that fits the conventions. Never suppress a diagnostic to get a build through.

## 3. Gates (run every one the change touches, and report each with its result)

| Change touches | Gate |
| --- | --- |
| anything | `dotnet build MonadicTypes.slnx -c Release --no-incremental`: 0 warnings, 0 errors |
| anything | tests for each affected project; both `net10.0` and `net11.0` run by default |
| C# files | `dotnet format whitespace MonadicTypes.slnx --verify-no-changes --no-restore` |
| public API or XML docs | regenerate, then verify, the generated documentation (`writing-docs`) |
| success or composition paths | the relevant benchmark family against its accepted baseline (`performance`) |
| packaging, analyzers, generators, dependencies | package build and package consumption (`docs/releases.md`) |
| NativeAOT surface | publish and run the AOT smoke applications (`docs/development.md`) |
| `eng/` tool source | tooling tests, and regenerate the committed executables (`native-tooling`) |

Memory and time are finite: run test projects one at a time rather than the whole solution in parallel when
the host is constrained.

## 4. Review
- Review your own diff with `deep-review` before opening the pull request. For a larger change, ask a fresh
  reviewer that has not seen your reasoning, give it the diff rather than your conclusions, and reconcile every
  finding: fix it, or accept it with a stated reason.

## 5. Land it
- Once per clone, before the first commit: `eng/install-hooks.sh` (git hooks, noreply identity check, private
  term list). Never bypass a hook; fix what it reports.
- Branch from current `master`; name it `<type>/<short-topic>` (`fix/`, `feat/`, `docs/`, `ci/`, `build/`).
- Conventional commit subjects (`fix:`, `feat:`, `docs:`, `test:`, `ci:`, `build:`), a body that says why.
  No AI co-author trailers. Stage files explicitly; never `git add -A`.
- Documentation ships in the same pull request. The `CHANGELOG.md` Unreleased section records any change a
  consumer can observe.
- Never merge a pull request: the owner merges with GitHub's button from an account whose email is private,
  because GitHub stamps the merging account's email on the commit it creates. `gh pr merge` stays blocked.
- The pull request body states what changed, which gates ran with their results, and what remains. ASCII
  text, generic examples, nothing private (`AGENTS.md`, "Public repository").
