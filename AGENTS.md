# MonadicTypes.NET — agent instructions

MonadicTypes.NET is an experimental .NET library for the maintainer's applications.
Keep its API small and driven by demonstrated application needs. Preserve explicit
package boundaries, NativeAOT compatibility, and measured performance contracts.

**Every agent working in this repository must follow these rules.** They encode
settled decisions; do not re-argue them in a change that is about something else.
Detail lives in the documents linked below and in the repo-local skills under
`.agents/skills/`, which load automatically when their task comes up.

**Precedence.** When this file and a document disagree, this file wins and the
document is wrong: fix the document. When a document and the code disagree, the
code is authoritative: fix the document in the same change.

**Decision records.** Read the relevant record in [`docs/adr`](docs/adr/README.md)
before proposing to change a settled design; a new consequential decision gets
a record.

**Direction.** A redesign around C# 15 union types is planned for a later .NET 11
release. Until then, change existing implementation only as far as the task
requires; do not refactor working code toward a shape the redesign will replace.
Guardrails, tests, documentation, and tooling are always in scope.

## Public repository

This repository, its issues, and its pull requests are public.

- Never write private, employer, client, or personal information into code,
  comments, examples, commit messages, issues, or pull requests. Examples use
  generic domains (orders, receipts, users) and invented values.
- A comment never points at something a reader cannot open: no private tickets,
  internal documents, or other repositories' internals. State the reason instead.
- Commits use a GitHub noreply identity
  (`<id>+<login>@users.noreply.github.com`). Commits carry no AI co-author
  trailers, and pull request descriptions carry no tool-generated footers.
- **Pull requests are merged with GitHub's merge button, and only from an account
  whose email is private.** The `master` ruleset requires a pull request, so a
  local merge cannot be pushed. GitHub stamps the merging account's commit email
  on the squash or merge commit it creates, and no pull request check can see that
  commit before it exists, so the merging account must have "Keep my email
  addresses private" on. Agents never merge (`gh pr merge` stays blocked); the
  owner does.

These rules are enforced, not only stated ([decision 0014](docs/adr/0014-public-repository-rules-are-enforced-mechanically.md)):

- **Run `eng/install-hooks.sh` before your first commit in a clone.** It enables
  the git hooks and creates `.git/info/sensitive-terms`, the clone's private list
  of terms that must never appear here; it is never committed.
- The `commit-msg` hook rejects a non-noreply identity, AI co-author trailers,
  tool-generated footers and private terms. The `pre-commit` hook rejects private
  terms in staged additions, a stale skill mirror, and unformatted C#.
- CI's **Commit hygiene** job runs the same rules over every commit a pull request
  or push adds, merge commits included, and is part of the required check.
- Workflows pin every action to a full commit SHA with a `# vX.Y.Z` comment and
  grant only read scopes at workflow level; a job that writes grants that scope
  itself. `eng/workflow-hygiene.sh`, run by `eng/guardrails.test.sh`, enforces both.
- Claude Code's hook (`.claude/hooks/guard-commands.sh`) blocks `gh pr merge`,
  `git add -A`/`.` and `--no-verify`. Other agents follow the same rules here.
- **Never bypass a hook** (`--no-verify`, `-n`, unsetting `core.hooksPath`). Fix
  what it reports. If a leak reaches a pushed branch anyway, stop and tell the
  maintainer: removing it means rewriting history, which is their decision.

## Build and verify (non-negotiable)

Commands: [development policy](docs/development.md). The gates, all of which must
pass before a change is called done:

- `dotnet build MonadicTypes.slnx -c Release` with **0 warnings and 0 errors**.
  Warnings are errors; analyzers run during build. Confirm a clean build with
  `--no-incremental`, because incremental builds hide warnings.
- Tests for every affected project, on **both** target frameworks (`net10.0` and
  `net11.0`). Running `net10.0` tests needs the .NET 10 shared runtimes beside the
  pinned 11.0.100 SDK.
- `dotnet format whitespace MonadicTypes.slnx --verify-no-changes --no-restore`.
- Public API or XML documentation changed: regenerate and verify the generated
  documentation ([documentation architecture](docs/documentation-architecture.md)).
- Packaging, analyzer, generator, or dependency changes: the package build and
  package-consumption checks ([release policy](docs/releases.md)).
- NativeAOT-relevant changes: publish and run the AOT smoke applications.

A gate you could not run is a gate that did not pass. Say which ones you ran,
with their output, and which you did not.

**Never** relax an analyzer rule, add `NoWarn`, or `#pragma`-suppress to make code
compile. Fix the code. A genuine exception goes in the narrowest `.editorconfig`
path with a comment stating the constraint that forces it.

## Package boundaries

The core package `MonadicTypes` depends on nothing. `Errors`, `Async`, `Effects`,
`Collections`, `Linq`, and `Testing` depend only on core. `Diagnostics` and
`AspNetCore` depend on `Errors`, and `AspNetCore.OpenApi` on `AspNetCore`.
Analyzers and generators depend on no runtime package. Two checks enforce it:
`PackageBoundaryTests` reads each runtime assembly's compiled references against
`PackageBoundaries`, and `mt-pack` refuses a package whose nuspec names a
dependency its boundary does not allow. A new dependency changes both lists.

- A feature belongs in the narrowest package that can carry it. Moving a
  dependency inward (for example, ASP.NET Core types into `Errors`) is a design
  decision, not a refactor.
- Shipping projects use BCL and framework APIs only; a third-party runtime
  dependency needs a measured, documented reason
  ([dependency policy](docs/dependency-policy.md)).
- No reflection, runtime code generation, or dynamic dispatch in shipping code.
  `BannedSymbols.txt` bans the types; the trim and AOT analyzers catch members
  of `Type` that it does not list. Write as if every line must survive NativeAOT
  trimming, because it must.

## Code conventions

The full guide, with the reason and an example for each rule, the efficient
.NET 10 and .NET 11 APIs to prefer, and what enforces each rule, is the
[coding style and engineering ethos](docs/coding-style.md). The rules below are
the load-bearing ones.

- Match the nearest existing member before inventing a shape. `.editorconfig` is
  authoritative for style and is enforced at build.
- Lambdas that capture nothing are `static`. Where a callback needs ambient
  values, the API offers a caller-state overload
  (`Map(state, static (value, state) => ...)`) so no closure is allocated; a new
  delegate-taking operation gets one too.
- Value wrappers are small `readonly` structs. `default(Result<T, E>)` is an
  invalid state; `default(Option<T>)` is `None`; `Some(null)` throws.
- Accepted success and composition paths allocate 0 B. An allocation on such a
  path is a failure, not a trade-off.
- Comments explain why, never what.
- Every public member has XML documentation; `CS1591` makes a missing summary a
  build error, and `mt-docs verify` fails on a member missing a `<param>`, a
  `<typeparam>`, `<returns>` or an `<example><code>` block. Document an extension
  member's receiver above its `extension(...)` block. Exceptions are documented
  too, by review
  ([coding style](docs/coding-style.md#13-comments-and-xml-documentation)).
  Compiler XML is the canonical API contract; generated reference output is
  never edited by hand.

## Evidence

- **Every performance or allocation claim carries its evidence**: measured (with
  runtime, OS, CPU where known, date, and where the run is recorded), cited, or
  reasoned. An unlabelled claim reads as measured to the next person. Allocation
  and timing targets are acceptance constraints: record a failed candidate and
  investigate it; never relax a target or replace a baseline to accept a change.
- **A claim about behaviour is executable.** "This overload is chosen", "this
  path does not allocate", "callers cannot reach this" each come with the input
  or test that shows it. Overload inference is proved with natural consumer
  syntax, not explicit type arguments.
- **A claim about a dependency's behaviour is probed**, not read from a member
  listing: a signature shows that a member exists, never what it does.
- **Negative-test every guard you write or rely on**: break the guarded thing,
  watch it fail, restore it. Confirm the probe compiled (a broken build makes a
  later `--no-build` run the previous assembly and report a pass) and that the
  restore recompiled.

## Testing

- A behaviour change ships with its tests in the same change. A bug fix lands
  with a test that fails without it.
- Test the public behaviour, at the lowest level that exercises it fully. Avoid
  tests that mirror the implementation.
- Tests target both frameworks; a failure on either is a failure.
- Analyzer and generator rules are tested in both directions: the code that must
  report, with its exact count and location, and the code that must not.

## Documentation ships with the change

Documentation describes the branch it sits on. Update the README, package
README, changelog, and policy documents in the same change as the behaviour,
and regenerate generated output rather than editing it. Do not document
unmerged work as if it exists.

## Missing tooling

If a step needs a tool, SDK, runtime, or service that is not available, stop and
say what is missing and the command that installs it. Do not skip the step,
substitute a weaker check, or report the work as done without it.

## Repo-local skills

Load the matching skill before starting the task. Each one is short and points at
the authoritative documents. The skills use the shared `SKILL.md` format:

- `.agents/skills/` is canonical. Codex reads it directly (`$skill-name` or
  `/skills`); any other agent can read `.agents/skills/<name>/SKILL.md` as a file.
- `.claude/skills/` is a generated mirror for Claude Code, because a symbolic link
  checks out as a plain file on Windows. Edit only `.agents/skills/`, then run
  `eng/sync-agent-skills.sh`; CI fails when the mirror differs.

| Task | Skill |
| --- | --- |
| Any non-trivial change: flow and gates end to end | `working-a-change` |
| Writing or reviewing C#: idioms, efficient .NET 10/11 APIs | `modern-dotnet` |
| Simplifying or refactoring for clarity without losing a guarantee | `guarded-simplify` |
| Adding or changing a public member, overload, or package | `public-api-design` |
| Adding or changing tests | `writing-tests` |
| Analyzer or source-generator work, Roslyn versions | `analyzers-and-generators` |
| Hot paths, allocations, benchmarks, performance claims | `performance` |
| README, package READMEs, changelog, policy documents, generated docs | `writing-docs` |
| Reviewing a diff or pull request | `deep-review` |
| Investigating a bug, failing test, or CI failure | `diagnosing-bugs` |
| Package, SDK, or lockfile changes | `dependency-change` |
| Changes under `eng/`: native tools, packing, package tests | `native-tooling` |
| Cutting a release | `cutting-a-release` |
| Writing or editing a skill | `skill-creator` |

General-purpose skills installed in a session (triage, planning, and so on) may
be used alongside these; where they conflict with this file, this file wins.

### Issue tracker

Use GitHub issues and pull requests for `czernous/monadic-types-dotnet`. See
[issue-tracker conventions](docs/agents/issue-tracker.md). Reading an issue
authorizes reading, not commenting, relabelling, closing, merging, or publishing.

### Domain

One shared domain context covers every package. See
[domain documentation rules](docs/agents/domain.md) for the distinctions that
must be preserved.

## Known gotchas

These were learned the hard way. Do not rediscover them.

- **Analyzers and generators are built twice.** A component compiled against a
  newer Roslyn than the consumer's compiler is refused (`CS9057`), so each is
  built against the Roslyn the oldest supported SDK band ships (5.0) and the
  latest (5.12), and packed under `analyzers/dotnet/roslyn<version>/cs`. Never
  raise the baseline `Microsoft.CodeAnalysis.CSharp` without moving the oldest
  supported SDK. See [compatibility](docs/compatibility.md).
- **Microsoft.OpenApi differs per target framework.** ASP.NET Core 10 uses
  Microsoft.OpenApi 2.x and ASP.NET Core 11 requires 3.x. An assembly compiled
  against 2.x throws `MissingMethodException` on .NET 11, so these packages are
  versioned per framework in `Directory.Packages.props`. Never collapse them.
- **`Option<T> == null` depends on `T`.** For a reference `T`, `null` converts to
  `None` and the comparison tests absence. For a value `T`, the operator lifts and
  a present option never equals null. Write `IsNone` or `IsSome`; analyzer
  `MT0001` reports the comparison.
- **Lockfiles are portable.** A runtime-identifier restore must disable lockfile
  writing, or host-specific targets leak into committed locks. Update the SDK
  and lockfiles together; CI restores in locked mode.
- **A full `dotnet format` pass is not the gate.** Design-time formatting does not
  run the source-generator attribute injection the consumer tests rely on, so
  only the whitespace pass is verified; the build enforces style.
- **Benchmark families live in separate executables** so a new reference cannot
  change the NativeAOT code layout of an accepted baseline. Do not add references
  to the primitive benchmark project to host a new benchmark.
- **The committed tool executables under `eng/tools` are generated.** Change the
  source and regenerate both the Windows and Linux binaries as
  [development policy](docs/development.md) describes; never edit or hand-copy
  them.
- **Files use LF line endings.** Scripts written on Windows (Python in
  particular) produce CRLF; `.gitattributes` normalizes tracked files, but a
  generated script fed to a shell is not.

Codex and most agents read this file directly. Claude Code reads `CLAUDE.md`,
which only imports this file. Keep this file as the single canonical instruction
entry point; do not add instructions to `CLAUDE.md`.
