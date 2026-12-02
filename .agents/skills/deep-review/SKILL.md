---
name: deep-review
description: Use when reviewing a diff, branch or pull request in MonadicTypes.NET, including your own changes or another agent's. Enumerate mechanically, then judge; review first-hand rather than trusting the author's summary; every finding carries evidence before it is reported.
---

# Code review

Review the actual diff against the merge base, first-hand. The author's description, including your own, is a
claim to check, not evidence.

Two rules:
1. **Enumerate before you judge.** Reading finds what you thought to look for. Each pass below produces a list
   or a count, because a list cannot be skimmed past.
2. **A finding is a claim, and claims carry evidence**: the rule quoted, the input that fails, or the number
   measured. A suggested fix is also a claim, and it needs the same.

## Enumerate

```bash
git fetch origin
git diff --stat origin/master...HEAD
git diff origin/master...HEAD -- 'src/*.cs' > /tmp/review.diff
```

For each, produce the list and read it:
- **Public surface**: every added, removed or changed public member or overload. For each: XML complete? an
  inference test with natural syntax? changelog entry? generated docs regenerated?
- **Overload resolution**: for each new overload, which existing calls could now bind differently?
- **Allocations on success paths**: closures (lambdas that capture), boxing, LINQ, `params` arrays, interface
  dispatch on a generic struct, new fields on `Result` or `Option`.
- **Branch discipline**: does any code run, or allocate, on the branch not taken?
- **Suppressions**: every new `NoWarn`, `#pragma`, `[SuppressMessage]` and `.editorconfig` severity change.
  Each needs a stated constraint at the narrowest scope.
- **Reflection and AOT**: anything under `System.Reflection`, `Type` member lookup, `dynamic`,
  `MakeGenericType`, runtime code generation.
- **Package boundaries**: new `ProjectReference` or `PackageReference` items, and any type moving between
  packages.
- **Tests**: for each behaviour change, the test that would fail without it.
- **Docs**: every statement in README, package READMEs and `docs/` that the diff makes false.
- **Public-repository hygiene**: private names, internal links or tickets, personal data, AI co-author
  trailers.

## Judge
- **Test adequacy: mutate the crux.** Where a line is the point of the change, break it, rebuild, and run the
  affected tests. A surviving mutant is a finding with evidence. Confirm the mutant compiled.
- **Performance**: a "faster" or "0 B" claim needs the benchmark row. Do not ask for micro-optimization of cold
  paths.
- **Correctness edges**: `default` values, `Some(null)`, cancellation, exceptions inside callbacks, empty and
  single-element collections, both target frameworks.
- **Collateral**: callers of the touched member elsewhere in the repository, analyzers that reason about it,
  documentation samples that call it.

## Before reporting
- Quote the rule (`AGENTS.md`, `docs/*.md`) and read its surrounding paragraph: rules carry exemptions.
- Check that a suggested API exists and behaves as you think, by reading the source or probing it.
- Report once, most severe first, each finding with a concrete failure scenario. Say what you verified and what
  you only reasoned. A clean review says which enumerations it ran.
