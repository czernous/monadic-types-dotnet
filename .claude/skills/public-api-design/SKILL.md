---
name: public-api-design
description: Use when adding, changing or removing a public member, overload, type or package in MonadicTypes.NET - deciding whether the member should exist, which package owns it, its overload set (delegate, caller-state, callable struct), how type inference behaves at the call site, and what its XML contract, tests, documentation and changelog entry must say.
---

# Public API design

The API is deliberately small. Every public member is a permanent cost in documentation, overload resolution
and inference ambiguity for every consumer. Read `docs/agents/domain.md` first: it lists the distinctions a
new member must not blur.

## Should it exist?
- **A demonstrated application need, not symmetry.** "Option has it, so Result should" is not a reason. State
  the call site that is awkward today and show it.
- **Check the existing surface first.** Search `docs/api-reference.md` and the source for an existing
  composition that already expresses it (`Bind` then `Map`, a caller-state overload, `Traverse`). A new member
  that duplicates a two-call composition needs a measured or readability reason.
- **The narrowest package.** Core takes nothing a smaller package can carry. ASP.NET Core, OpenAPI and
  diagnostics types never move inward. A new package is a design decision for the maintainer.
- **Settled decisions.** Read the relevant record in `docs/adr/` before proposing to change a design it covers
  (overload shape, allocation targets, package boundaries); a new consequential decision gets a record.
- **Union-type redesign.** Ask whether the member survives the planned redesign. If it only exists to work
  around the current representation, say so in the pull request.

## Shape
- **Delegate-taking members get a caller-state overload**: `Map<TState>(TState state, Func<T, TState, TOut>)`,
  state argument before the callback, so a call with ambient values stays `static` and allocates nothing.
- **Hot operations may get a callable-struct form** (`IValueFunction`/`IValueAction`) only where a benchmark
  shows delegate dispatch is material (`performance`).
- **Async forms** follow the existing `...Async` / `...TaskAsync` split in `MonadicTypes.Async`: match the
  nearest member's `ValueTask` vs `Task` choice and naming.
- **No new overload that changes which existing overload a natural call binds to.** Adding an overload can
  silently rebind an existing consumer's call. Prove it cannot with a test written the way a consumer writes it:
  no explicit type arguments, lambdas with and without `static`, method groups.
- **Errors are values.** No exception for an expected outcome. A thrown exception is reserved for programming
  errors (for example `Some(null)`), and the XML says so.
- **Value semantics.** Wrappers stay small `readonly` structs; do not add a field to `Result` or `Option`
  without the benchmark evidence the `performance` skill asks for.

## Contract and documentation
- XML documentation on every public member: `<summary>`, every `<param>` and `<typeparam>`, `<returns>`,
  `<exception>` for each thrown exception, and an `<example><code>` that a consumer could paste. The XML is the
  canonical contract; it is published verbatim to the generated reference.
- Regenerate and verify the generated documentation (`writing-docs`). Add the member to the README guide only
  if it is one of the common members; the guide is deliberately not exhaustive.
- Changelog: an Added, Changed or Removed entry under Unreleased. A behaviour change to an existing member is
  called out as such even when no signature changed.

## Tests
- Behaviour on both branches (success and failure, presence and absence), including that the callback for the
  branch not taken never runs.
- Natural-syntax inference tests for every new overload.
- An allocation assertion or benchmark row when the member claims 0 B (`performance`).

## Breaking changes
Preview versions may break, but never silently: a removed or changed member is listed under Changed or Removed
with the replacement, and the version is chosen under `docs/releases.md`. Compare the generated manifest
(`docs/api-manifest.json`) against the previous release tag to list what moved.
