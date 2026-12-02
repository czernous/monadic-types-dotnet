---
name: writing-docs
description: Use when adding or changing documentation in MonadicTypes.NET - XML documentation comments, README.md, package READMEs, CHANGELOG.md, policy documents under docs/, benchmark records, or the generated API reference - so each fact lives in one authoritative place, generated output is regenerated rather than edited, and every claim carries its evidence.
---

# Writing documentation

Architecture: `docs/documentation-architecture.md`. The short version: compiler XML owns the API contract,
reviewed Markdown owns concepts and guidance, and generated output is never edited by hand.

## Where a fact belongs

| Fact | Home |
| --- | --- |
| What a member does, its parameters, exceptions, example | its XML documentation comment |
| Every member, exhaustively | `docs/api-reference.md` and `docs/api-manifest.json` (generated) |
| Concepts, choosing between members, worked flows | `README.md` |
| What one package is for, install, quick start | `docs/package-readmes/<Package>.md` (shipped inside the package) |
| What changed in a version | `CHANGELOG.md` |
| How code is written here: ethos, conventions, efficient APIs, what enforces each rule | `docs/coding-style.md` |
| Toolchain, analyzers, formatting, exceptions | `docs/development.md` |
| Versions, publishing | `docs/releases.md` |
| Dependencies and licences | `docs/dependency-policy.md` |
| Integration boundaries and tested versions | `docs/compatibility.md` |
| Benchmark policy / accepted numbers | `docs/benchmarks.md` / `benchmarks/baseline.md` |
| Why a settled design was chosen, and what reopens it | `docs/adr/NNNN-title.md` (read the relevant record before proposing to change a settled design; a new consequential decision gets a record) |

Never maintain a second exhaustive member list in prose. The README guide covers the common members and links
the generated reference for the rest.

## Generated output
- Regions between `<!-- BEGIN GENERATED API INDEX -->` and `<!-- END GENERATED API INDEX -->`, and the
  reference files, are produced by
  `eng/MonadicTypes.Docs.Tool` from Release assemblies and their XML. After changing public API or XML, build
  in Release and run its `generate` mode, then `verify`. `verify` also checks Markdown links and anchors.
  Commands: `docs/development.md`.
- To change generated wording, change the tool or the XML, never the output.

## Rules
- **Docs describe the branch they sit on.** Do not document unmerged work, and do not leave a statement the
  change made false.
- **Ship with the change.** Behaviour and its documentation change in the same pull request.
- **Code samples compile against the real signatures**: names, argument order, `static` lambdas, caller-state
  overloads. README fences are not compiled, so check each sample you touch against the source. Samples follow
  the library's own advice (AOT-safe, no reflection-based serialization, explicit types where the README
  recommends them).
- **Evidence.** Every performance figure is labelled measured (runtime, OS, CPU if known, date, link to the
  recorded run), cited, or reasoned (`performance`). Version numbers, counts and sizes are facts that go stale:
  prefer a link to the source of truth over restating it.
- **Changelog** follows Keep a Changelog: Unreleased at the top, Added, Changed, Deprecated, Removed, Fixed and
  Security, a dated heading per release and compare links. Behaviour changes, including changed defaults, are
  listed even when no signature changed.
- **XML prose** is for consumers: no maintainer rationale in `<summary>`. Reasoning that only matters to
  maintainers goes in a code comment or the policy documents.
- **Public repository**: generic examples only; nothing private (`AGENTS.md`).
- **Line endings** are LF. Check generated files written from Windows tools.
