# Architecture decision records

An architecture decision record (ADR) states one consequential decision about
this library: the problem that forced it, what was chosen, what it costs, the
evidence it rests on, and the concrete trigger that should reopen it. The
records exist so a settled design is not re-argued from memory, and so a
proposal to change one starts from the reasons it was made.

Read the relevant record before proposing to change a design it covers. A
change that reverses a record supersedes it with a new one; it does not edit
the old record's decision.

## Statuses

| Status | Meaning |
| --- | --- |
| Proposed | Written down and awaiting the maintainer's decision. Not yet binding. |
| Accepted | In force. The code and the policy documents follow it. |
| Superseded | Replaced by a later record, which it names. Kept for its reasoning. |

## Adding a record

1. Copy the shape of an existing record: Title, Status, Date, Context,
   Decision, Consequences, Evidence, Revisit when. Keep it to roughly one
   screen; detail belongs in the policy document the record links to.
2. Number it with the next unused four-digit number and a kebab-case title:
   `NNNN-short-title.md`. Numbers are never reused.
3. Date it with the day the decision was made, taken from the commit or pull
   request that introduced it, not the day the record was written.
4. Cite only sources a reader can open: repository paths, commits, pull
   request numbers on this repository, and public documentation. Label any
   claim that was reasoned rather than measured or tested.
5. Add a row to the index below in the same change.

A record states a decision; it does not restate a policy document. Where a
policy document holds the rules, the record links to it, and the document
remains the place those rules are maintained (`AGENTS.md` → Precedence).

## Index

| Number | Decision | Status | Date |
| --- | --- | --- | --- |
| [0001](0001-analyzers-and-generators-are-built-per-roslyn-version.md) | Analyzers and generators are built per Roslyn version | Accepted | 2026-11-30 |
| [0002](0002-openapi-dependencies-are-versioned-per-target-framework.md) | OpenAPI dependencies are versioned per target framework | Accepted | 2026-11-30 |
| [0003](0003-runtime-packages-multi-target-with-csharp-14-pinned.md) | Runtime packages multi-target with C# 14 pinned | Accepted | 2026-11-30 |
| [0004](0004-delegate-taking-operations-offer-caller-state-overloads.md) | Delegate-taking operations offer caller-state overloads | Accepted | 2026-08-10 |
| [0005](0005-no-reflection-or-runtime-code-generation-in-shipping-code.md) | No reflection or runtime code generation in shipping code | Accepted | 2026-08-12 |
| [0006](0006-success-paths-allocate-zero-bytes.md) | Success and composition paths allocate zero bytes | Accepted | 2026-08-10 |
| [0007](0007-benchmark-families-are-separate-executables.md) | Benchmark families are separate NativeAOT executables | Accepted | 2026-08-12 |
| [0008](0008-compiler-xml-is-the-api-contract.md) | Compiler XML is the API contract | Accepted | 2026-08-30 |
| [0009](0009-portable-lockfiles-and-a-pinned-sdk.md) | Portable lockfiles and a pinned SDK | Accepted | 2026-09-12 |
| [0010](0010-workflows-build-repository-tools-from-source.md) | Workflows build repository tools from source | Accepted | 2026-12-02 |
| [0011](0011-agents-md-is-canonical-and-skills-are-mirrored.md) | AGENTS.md is canonical and skills are mirrored | Accepted | 2026-12-02 |
| [0012](0012-only-whitespace-formatting-is-verified-by-dotnet-format.md) | Only whitespace formatting is verified by `dotnet format` | Accepted | 2026-08-12 |
| [0013](0013-timing-results-are-advisory-for-a-release.md) | Timing results are advisory for a release | Proposed | 2026-12-02 |
| [0014](0014-public-repository-rules-are-enforced-mechanically.md) | Public-repository rules are enforced mechanically | Accepted | 2026-12-02 |
| [0015](0015-a-breaking-change-is-recorded-before-it-merges.md) | A breaking change is recorded before it merges | Accepted | 2026-12-04 |
| [0016](0016-union-cases-are-opt-in.md) | Union cases are opt-in, in `MonadicTypes.Cases` | Accepted | 2026-12-04 |
| [0017](0017-runtime-async-is-not-adopted.md) | Runtime async is not adopted | Accepted | 2026-12-04 |
