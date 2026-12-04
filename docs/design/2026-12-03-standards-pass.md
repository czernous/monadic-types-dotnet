# Standards pass: guardrails and audit fixes

- Status: Implemented (approved 2026-12-03, complete 2026-12-04; see the plan in `docs/plans/2026-12-03-standards-pass.md`)
- Date: 2026-12-03
- Base: `master` at `21a50b2`

## Intent

This library sits on every call path of the applications that adopt it, so its
own bar has to be higher than any consumer's. This pass raises the bar
*before* the union-type work and the .NET 11 adoption land, so that new code is
written against the stricter rules rather than retrofitted to them. It has two
halves: **guardrails** (rules a machine enforces) and **fixes** (defects and
inconsistencies an audit of every file under `src/` found).

The owner's constraints, which every item below must respect:

- Do not erode ergonomics or the developer surface. A change that makes a
  natural call site longer, or rebinds an existing call, is out.
- Simplification and performance work are welcome; the goal includes removing
  every remaining allocation and every remaining reflection use that is not
  inherent to the operation.
- Keep the repository's ethos: small surface, measured claims, no speculative
  additions.

## Goals

1. The machine-decidable "review only" rules in `docs/coding-style.md` §17 become
   build or test failures: caller-state siblings, `<param>`/`<returns>`/`<example>`
   on every member, no LINQ in runtime packages, equatable generator models, and
   ADR references that resolve. Natural-syntax inference tests and "comments
   explain why" stay review-only: no check can decide them.
2. A public-API change that breaks the previous release cannot merge
   unrecorded.
3. Every public operation has a stated allocation budget, checked by a test, and
   budgets can only go down.
4. Shipping code contains no reflection and no closure at all, generated code
   included, so the reflection and closure rules carry no allowlist.
5. Every defect the audit found is fixed with a test that failed first.

## Non-goals

- Union types, .NET 11 API adoption and new features: those are the next three
  projects, each with its own design.
- Changing timing gates: [0013](../adr/0013-timing-results-are-advisory-for-a-release.md)
  stays Proposed.
- Refactoring working code toward a shape the union redesign will replace,
  beyond what a fix needs (`AGENTS.md` → Direction).

## Anti-goals

- A rule that cannot be seen to fail. Every new guard ships with a planted
  violation that turns it red (`AGENTS.md`, negative-testing rule).
- Silencing a new analyzer finding repo-wide for convenience. A suppression is
  file-scoped in `.editorconfig` with a reason, which is the existing
  convention. *Owner, 2026-12-03:* everything in the repository is as strict as
  possible. Every analyzer rule is on at error severity, in every project
  (shipping, tests, tooling, benchmarks, smoke applications). A finding is fixed in
  code unless the fix would erode the developer surface; only then is it
  suppressed, at the narrowest scope that covers it (one member before one file,
  one file before a folder) with a reason citing the library rule it protects.
  Nothing is turned off repo-wide.

## Approaches considered

- **Adopt everything the comparison found, in one change.** Rejected: a
  `latest-all` move alone will produce a large mechanical diff that would hide
  the behavioural fixes from review.
- **Fixes first, guardrails after.** Rejected: fixes written before the stricter
  analyzers would be reworked once they arrive.
- **Chosen: guardrails first, in small PRs, then the fixes, each with its own
  test.** Each PR is reviewable on its own and leaves `master` green.

## Part A: guardrails

Each item names what it enforces and how it is proven to fail.

| # | Guardrail | Enforces | Negative test |
| --- | --- | --- | --- |
| A1 | `AnalysisLevel` `latest-all` with every rule at error; add Roslynator (all rules), SonarAnalyzer and IDisposableAnalyzers centrally; IDE code-style rules enforced in build; analyzers on in every project, `eng/` tools and smoke applications included | Broader static checks | A planted finding in a scratch file fails the build |
| A2 | Package validation against the last published version (`PackageValidationBaselineVersion`), plus `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` per package | A breaking change needs a committed suppression and a changelog entry | Removing a public member fails pack |
| A3 | Assembly-reference allowlist per shipping package, checked over compiled metadata and the packed nuspec dependency groups | The package boundaries in `AGENTS.md` | A planted reference fails the test |
| A4 | Compiled-code rules: lambdas capturing `this`; blocking on `Task`/`ValueTask` (with a named list of completed-task fast paths); ambient time and randomness; LINQ in runtime packages | Closure-free, non-blocking, deterministic, LINQ-free shipping code | A planted fixture per rule in `PlantedViolations` |
| A5 | API-shape rules over the public surface: every delegate-taking operation has a caller-state sibling (the LINQ query-syntax operators exempt, by name and reason); every public member has `<example>`; incremental-generator models are equatable | Three rules that are review-only today | A planted member without a sibling or example fails |
| A6 | Allocation budget for every public member, derived from `docs/api-manifest.json`: 0 B by default, otherwise a stated budget and reason; a missing member fails; a budget may only be lowered | Goal 3; drives the removal of remaining allocations | A planted allocation over budget fails |
| A7 | Tests on xunit v3 and Microsoft.Testing.Platform, `xUnit1051` as an error; a built host is declared with `await using` | Cancellable tests; disposed hosts | Planted sync-disposed host fails |
| A8 | CI: NativeAOT smoke applications run on pull requests; actions pinned to commit SHAs; release permissions granted per job; `NuGetAuditLevel` `low` | Supply chain and AOT regressions caught before merge | Workflow lint and a deliberately unpinned action fail the check |
| A9 | Documentation: `docs/adr/...` paths in comments resolve and ADR numbers are unique; `AnalyzerReleases.Shipped.md` updated by the release skill | Docs that open; accurate analyzer release tracking | A dangling ADR path fails `mt-docs verify` |

A6 subsumes `SuccessPathAllocationTests`: its ten facts become rows of the
budget table. *Builder's call:* a row is one overload (a manifest member), with
the success path at 0 B and the failure or `None` path at 0 B beyond the error
value the caller already constructed, since `Error` is a class and an operator
must not add to it. Cold members (registration, document generation, catalog
construction) carry a stated budget and reason. Types, analyzers and generators
have no row. One figure covers both target frameworks unless they measure
differently, in which case the row states both. The budget is measured on the
JIT; NativeAOT benchmarks remain the timing evidence.

*Builder's call:* a guard that lands before the fixes it needs carries a named,
shrink-only list of today's violations (the existing `AllowedClosures` pattern),
each entry a defect with its fix row. Every list is empty by the end of part B,
and the guard then has no list. The missing `<example>` blocks (about 180 of
about 400 manifest members) are written in the A5 PR's follow-ups, not waived.

## Part B: fixes

Each fix lands with a test written first and seen to fail.

| # | Defect | Evidence | Fix |
| --- | --- | --- | --- |
| B1 | `ErrorActivityStatusPolicy.Automatic` marks every custom error as a span error, so a custom 4xx pollutes error rates | `src/MonadicTypes.Diagnostics/ErrorTelemetry.cs:117-124`; README says Automatic marks only server failures | Treat a custom status by its numeric class |
| B2 | A default `ValidationIssue` turns a 400 into an unhandled `ArgumentNullException`; `Severity` is ignored when publishing | `ValidationErrors.cs:15,26`; `ValidationErrorProblemDetails.cs:28` | Refuse a default issue at construction; decide severity handling in the design of the fix PR |
| B3 | `1u << (int)errorType` collides once `ErrorType` passes 31 members; the range check is copied five times | `ErrorEndpointConventionExtensions.cs:25`; `Error.cs:34` and four more | One range helper; a width-safe set |
| B4 | `Option.Tap` null-checks its callback; no other composition operator does | `Option.cs:229,278`; coding-style §8 | Align with the documented policy |
| B5 | About 45 delegate-taking operations lack a caller-state overload, contrary to [0004](../adr/0004-delegate-taking-operations-offer-caller-state-overloads.md); `docs/extension-roadmap.md` contradicts it | Async (all operators), Effects, `Switch`, `BiMap`, `TapAsync`, `MapNullable*`, `BindWidened`, `ToHttpResult` delegate forms | Fill every gap; record the LINQ query-syntax exemption in 0004; correct the roadmap |
| B6 | `MT0002` misses a `Map` declared in an extension class | `NestedRailwayAnalyzer.cs:70-79` | Recognise the library's own extension receivers |
| B7 | `ValueFunctionGenerator` passes symbols and locations through its pipeline, defeating incremental caching | `ValueFunctionGenerator.cs:357-365` | Equatable models (A5 enforces it) |
| B8 | Duplicated bodies and unreachable guards | `RequireSome` x3, `Traverse` x3, `TraverseToArray` x6, catalog de-duplication x2, `Error` uninitialised guards | Collapse where the benchmark shows no change; delete unreachable code |
| B9 | XML examples use `var`, contrary to §13 | `ResultCompositionExtensions.cs:22,40`, README | Explicit types |
| B10 | The OpenAPI package's source-generated `ProblemDetails` JSON context emits attribute-provider lambdas that call `Type.GetConstructor` and `Type.GetProperty` and capture the options, so the reflection and closure rules carry allowlist entries | `ErrorCatalogJsonSerializerContext.cs`; `ShippingAssemblyTests.cs:28-47` | Build `JsonTypeInfo<ProblemDetails>` by hand through the public `JsonMetadataServices` API without attribute providers, prove the published schema is unchanged, then delete both allowlists |

B5 is the one fix that grows the surface. It is the rule the library already
states, and it follows §6: the state comes before the callback, and a test
proves no existing natural call rebinds.

## Delivery

Small PRs into `master`, in this order, each green on both target frameworks:

1. A7 (test platform), since every later guard is a test.
2. A1, with its findings cleared in the same PR.
3. A3, A4, A5 (compiled-code and API-shape rules), A9.
4. A6 (allocation budgets), with the inventory of today's non-zero members as
   its first table.
5. A2 and A8 (packaging and CI).
6. B1 to B10, one PR per row or per small group. B5 and B7 land before the A5
   lists would otherwise outlive the pass.

An ADR records each new settled rule (A2, A4's ambient bans, A6) and the
correction to 0004 (B5). `docs/coding-style.md` §17 is updated in the PR that
moves a rule from "review only" to enforced.

## Left to the implementer

Exact analyzer severities for new findings, provided each relaxation is
file-scoped with a reason; the shape of the budget table; the order of fixes
inside part B.

## Evidence for this document

The audit was read-only on `21a50b2`: every file under `src/` (90 files, 50
`.cs` read in full) and a category-by-category comparison against a consuming
application's guardrails. No build, test or benchmark was run for it, so
allocation claims in part B are reasoned until their tests run.
