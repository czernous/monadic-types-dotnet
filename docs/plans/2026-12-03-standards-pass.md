# Standards Pass Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Raise the repository's guardrails to the strictest practical level and fix every defect the 2026-12-03 audit found, before the union-type work begins.

**Architecture:** Each task is one pull request into `master`, cut from a fresh `master`. Guards are tests (architecture suite, tooling suite) or build configuration, each proven by a planted violation. Fixes are test-first. A guard that lands before its fixes carries a named shrink-only list.

**Tech Stack:** .NET SDK 11.0.100 (pinned), C# 14, `net10.0;net11.0`, xunit v3 on Microsoft.Testing.Platform, System.Reflection.Metadata for compiled-code rules, the repository's own `mt-docs`, `mt-pack` and `mt-verify-locks` tools.

**Spec:** `docs/design/2026-12-03-standards-pass.md`

**Status:** Complete, 2026-12-04. Delivered in #50-#59 and #61-#66 and the pull request that adds this line; the step checkboxes below were tracked in the working notes rather than ticked here. Measured outcome: `benchmarks/baseline.md`, "2026-12-04 Standards Pass Re-Measurement".

## Global Constraints

- Public repository: no employer, client or private terms in code, comments, commits, PRs or issues; examples use generic domains. The commit hooks and `.git/info/sensitive-terms` enforce it; never bypass a hook (`--no-verify` is forbidden).
- Commits use the noreply identity `61465945+czernous@users.noreply.github.com`; no AI co-author trailer and no generated-by footer.
- Never merge with `gh pr merge` or the GitHub UI. After owner approval: `git checkout master && git merge --no-ff <branch> && git push origin master`. If the push is refused by a ruleset, stop and tell the owner.
- Stage files by name; never `git add -A` or `git add .`.
- Every guard ships with a planted violation and a test proving the guard reports it; confirm the planted run compiled (a broken build makes `--no-build` run the previous assembly).
- Analyzer policy (owner, 2026-12-03): every rule on at error severity in every project; fix in code unless that erodes the developer surface; otherwise suppress at the narrowest scope with a reason citing the library rule it protects; nothing turned off repo-wide.
- Package or SDK changes follow `.agents/skills/dependency-change`: portable lockfiles regenerated per `docs/development.md`, `mt-verify-locks` green.
- Gate before each PR: `dotnet build MonadicTypes.slnx -c Release --no-incremental` (0 warnings) and the full test run on both frameworks; `mt-docs verify` when public API or docs change.
- Shrink-only lists are named `Known*` and each entry carries the fix-row id (`B5`, `B7`, ...) that removes it.

## Review Focus

1. A new overload (B5) rebinding an existing natural call: `result.Map(x => x + 1)` must still bind to the delegate form; covered by a consumer-syntax test in Task 11.
2. A guard that passes because its scan found nothing to scan (empty assembly list, wrong path): every rule test also asserts its input set is non-empty; added to Tasks 3, 4, 5, 6.
3. Package validation run against a baseline that is not the last published version: Task 7 asserts the baseline equals the highest `v*` tag.
4. The hand-written `JsonTypeInfo<ProblemDetails>` (B10) publishing a different schema: Task 13 compares the generated OpenAPI document before and after, on both frameworks.
5. A strict analyzer finding "fixed" by a change of behaviour (for example adding a null check to a composition operator to satisfy CA1062): Task 2's reviewer checklist and the suppression policy forbid it; the allocation budgets (Task 6) catch a fix that adds an allocation.

---

### Task 0: Land the design and this plan

**Files:** `docs/design/2026-12-03-standards-pass.md`, `docs/plans/2026-12-03-standards-pass.md`, `docs/README.md` (map entry if the doc map lists folders).

- [ ] **Step 1:** `mt-docs verify` (links resolve). Expected: success.
- [ ] **Step 2:** Commit on `docs/standards-pass-design`, push, open the PR, wait for owner approval, merge locally `--no-ff`.

### Task 1: Tests on xunit v3 and Microsoft.Testing.Platform (A7)

**Files:**
- Modify: `global.json` (add `"test": { "runner": "Microsoft.Testing.Platform" }`), `Directory.Packages.props` (remove `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`; add `xunit.v3` 4.0.3), every `tests/*Tests*/*.csproj` package references, `.github/workflows/ci.yml` test steps (`--report-trx`, never `--logger trx`), `eng/run-mutation-tests.sh` (Stryker `--test-runner mtp`), `docs/development.md`, all `packages.lock.json` under `tests/`.
- Create: `tests/Directory.Build.targets` (sets `OutputType` `Exe` for test projects only; helper libraries opt out with `IsTestProject=false`), `tests/MonadicTypes.TestAnalyzers/` (netstandard2.0 analyzer, rule `MTT0001`: a local of type `WebApplication`, `IHost` or `TestServer` must be declared with `await using`), `tests/MonadicTypes.TestAnalyzers.Tests/`.
- `.editorconfig`: `dotnet_diagnostic.xUnit1051.severity = error`.

**Interfaces:** Produces `MTT0001` loaded into every test project through `tests/Directory.Build.targets`.

- [ ] **Step 1:** Write `TestAnalyzerTests.ReportsHostDisposedSynchronously` (in-memory compilation of `using var app = builder.Build();` reports `MTT0001`) and `AcceptsAwaitUsing`. Run; expected FAIL (analyzer missing).
- [ ] **Step 2:** Implement `MTT0001`. Run; expected PASS.
- [ ] **Step 3:** Write `TestAnalyzerWiringTests.EveryTestProjectLoadsTheAnalyzer` (reads each test assembly's build output for the analyzer reference, or compiles a planted file through the project's analyzer set). Run; expected FAIL until wired.
- [ ] **Step 4:** Swap packages, add the targets file, wire the analyzer, regenerate locks. Fix `ProducesErrorMetadataTests.cs:47` (`await using`) and every `xUnit1051` finding by passing `TestContext.Current.CancellationToken`.
- [ ] **Step 5:** `dotnet test MonadicTypes.slnx -c Release` from the root. Expected: the same test count as `master` (record both numbers in the PR), all passing, on both frameworks. A run reporting zero tests is a failure.
- [ ] **Step 6:** Stryker smoke: `eng/run-mutation-tests.sh MonadicTypes -m "Option.cs"`; expected a non-zero killed count (a near-zero score means the runner is wrong).
- [ ] **Step 7:** Commit `test: move the suites to xunit v3 on Microsoft.Testing.Platform`; PR; merge after approval.

### Task 2: Strictest analyzers everywhere (A1)

**Files:**
- Modify: `Directory.Build.props` (`AnalysisLevel` `latest-all`; `AnalysisMode` `All`; `EnforceCodeStyleInBuild` stays; remove the `SkipRepositoryAnalyzers` condition), `eng/NativeTool.props:5`, `tests/MonadicTypes.PackageSmoke/MonadicTypes.PackageSmoke.csproj` (remove `NoWarn` CA2012; move to a file-scoped `.editorconfig` entry with its reason), `Directory.Packages.props` (add `Roslynator.Analyzers` 5.0.1, `SonarAnalyzer.CSharp` 10.37.0.15768, `IDisposableAnalyzers` 4.0.8, all `PrivateAssets=all`), `.editorconfig` (Roslynator `roslynator_analyzers.enabled_by_default = true`, every `dotnet_analyzer_diagnostic.severity = error`), lockfiles.

- [ ] **Step 1:** Add the packages and severities; build `--no-incremental`; save the finding list (rule id, count, files) to the PR description.
- [ ] **Step 2:** For each rule id, decide: fix in code, or suppress at the narrowest scope because the fix would erode the developer surface (the PR lists each suppressed rule with the library rule it protects; candidates the design names: CA1062 vs coding-style §8, CA1000 vs `Result<T, E>.Ok`). A behaviour change to satisfy a rule is not allowed.
- [ ] **Step 3:** Negative test: add `tests/MonadicTypes.Architecture.Tests/Analyzers/AnalyzerSeverityTests.cs` with `EveryRuleIsAnError` (reads `.editorconfig` and asserts no `severity = none|silent|suggestion|warning` line exists outside a section header narrower than a folder, except entries carrying a `# reason:` comment). Plant a repo-wide `none`; expected FAIL; remove; expected PASS.
- [ ] **Step 4:** Full gate on both frameworks; allocation tests still green (a fix must not add allocation).
- [ ] **Step 5:** Commit `build: run every analyzer at error severity in every project`; PR; merge.

### Task 3: Package boundaries over compiled metadata (A3)

**Files:**
- Create: `tests/MonadicTypes.Architecture.Tests/CompiledCode/PackageBoundaryTests.cs`, `tests/MonadicTypes.Architecture.Tests/CompiledCode/PackageBoundaries.cs` (the allowlist: package assembly name to allowed reference prefixes: `System.*`, `Microsoft.AspNetCore.*` and `Microsoft.Extensions.*` for the AspNetCore packages, `Microsoft.OpenApi` for the OpenApi package, named sibling `MonadicTypes*` assemblies).
- Modify: `eng/Pack.cs` (assert each nuspec dependency group lists only the allowed sibling packages), `tests/MonadicTypes.Tooling.Tests/PackageVerificationTests.cs`.

**Interfaces:** `PackageBoundaries.Allowed: ImmutableDictionary<string, ImmutableArray<string>>`.

- [ ] **Step 1:** Write `EveryShippingAssemblyReferencesOnlyItsAllowedSet` (Theory over `ShippingAssemblyTests.RuntimeAssemblies()`; asserts the input set has 11 assemblies) and `ReportsAPlantedReference` (a fixture assembly referencing a disallowed assembly is reported). Run; expected FAIL (types missing).
- [ ] **Step 2:** Implement with `System.Reflection.Metadata` (`MetadataReader.AssemblyReferences`). Run; expected PASS, or a real finding to fix in this PR.
- [ ] **Step 3:** Nuspec check in `Pack.cs` plus `PackageVerificationTests.RejectsAnUnlistedDependency`. Fail first, then pass.
- [ ] **Step 4:** Commit `test: enforce package boundaries over compiled references`; PR; merge.

### Task 4: Compiled-code rules (A4)

**Files:**
- Modify: `tests/MonadicTypes.Architecture.Tests/CompiledCode/CompiledCodeScanner.cs`, `ShippingAssemblyTests.cs`, `PlantedViolations` (same file).
- `BannedSymbols.txt`: add `P:System.DateTime.Now`, `P:System.DateTime.UtcNow`, `P:System.DateTimeOffset.Now`, `P:System.DateTimeOffset.UtcNow`, `M:System.Guid.NewGuid`, `T:System.Random`, `M:System.Threading.Tasks.Task.Wait` (all overloads), `P:System.Threading.Tasks.Task`1.Result`, each with a reason.

**Interfaces:** new scanner methods `FindThisCapturingLambdas(string)`, `FindBlockingWaits(string)`, `FindLinqCalls(string)`, each `ImmutableArray<string>`; shrink-only `KnownBlockingFastPaths` (method plus reason; `ValueTask.Result` read after `IsCompletedSuccessfully`).

- [ ] **Step 1:** For each rule, plant a violation in `PlantedViolations` and write `<Rule>ReportsAPlanted<Thing>`. Run; expected FAIL.
- [ ] **Step 2:** Implement each scanner method. This-capture: a compiler-generated lambda method (`<Name>b__N_M`) declared on a non-`<>c` type and loaded via `ldftn` with `ldarg.0`. Blocking: calls to `Task.Wait`, `Task<T>.get_Result`, `TaskAwaiter.GetResult`, `ValueTaskAwaiter.GetResult`, `ValueTask<T>.get_Result`. LINQ: any member reference whose declaring type is in `System.Linq`.
- [ ] **Step 3:** Add `RuntimePackagesCaptureNoThis`, `RuntimePackagesNeverBlock`, `RuntimePackagesUseNoLinq` over shipping assemblies. Fix real findings; a `.Result` read behind `IsCompletedSuccessfully` goes in `KnownBlockingFastPaths` with its reason (the sites at `AsyncResultExtensions.cs:437, 538-802` and `Effect.cs:76-163` are each read and classified in the PR).
- [ ] **Step 4:** `docs/coding-style.md` §17: "No LINQ in runtime packages" moves from review-only to `RuntimePackagesUseNoLinq`.
- [ ] **Step 5:** Commit `test: ban this-captures, blocking waits, LINQ and ambient time in shipping code`; PR; merge.

### Task 5: API-shape rules (A5) and ADR references (A9)

**Files:**
- Create: `tests/MonadicTypes.Architecture.Tests/ApiShape/CallerStateOverloadTests.cs` (reflection is allowed in tests), `tests/MonadicTypes.Generators.Tests/IncrementalCachingTests.cs`.
- Modify: `eng/MonadicTypes.Docs.Tool/XmlDocumentationReader.cs` and `DocumentationTool.cs` (`verify` fails on a public member lacking `<summary>`, a `<param>` per parameter, `<returns>` for non-void, or `<example>`), `eng/MonadicTypes.Docs.Tool/MarkdownLinkValidator.cs` or a new `SourceReferenceValidator.cs` (every `docs/adr/NNNN-*.md` path in `src/`, `tests/`, `eng/` comments resolves; ADR numbers unique), `tests/MonadicTypes.Tooling.Tests/DocumentationVerifyTests.cs`.
- Create: `docs/documentation-debt.txt` (shrink-only list of manifest ids lacking an example; the verifier fails if an id is listed but now documented, so the list cannot go stale).

**Interfaces:** `KnownMissingCallerState` (shrink-only, entries tagged `B5`); LINQ query operators `Select`, `SelectMany`, `Where` exempt by name with the reason "query syntax cannot pass state".

- [ ] **Step 1:** `EveryDelegateOperationHasACallerStateSibling`: for each public method with a delegate parameter, a same-named overload exists whose first generic parameter is `TState`, whose parameter list has a `TState state` immediately before the delegate, and whose delegate takes the state last. Plant a fixture type missing one; expected FAIL on the fixture; real gaps go in `KnownMissingCallerState` tagged `B5`.
- [ ] **Step 2:** Docs verifier rules with `DocumentationVerifyTests.Rejects<MissingParam|MissingReturns|MissingExample>` and `RejectsAStaleDebtEntry`; fail first, then pass. Seed `docs/documentation-debt.txt` from the first run (about 180 ids).
- [ ] **Step 3:** `IncrementalCachingTests.UnrelatedEditIsCached`: run `ValueFunctionGenerator` through a `GeneratorDriver` with step tracking, edit an unrelated file, assert every tracked step reports `Cached` or `Unchanged`. Expected FAIL today (B7); mark it `Skip = "B7"` only until Task 12, which removes the skip.
- [ ] **Step 4:** ADR reference validator with a planted dangling path test; fail, then pass.
- [ ] **Step 5:** §17 rows updated; commit `test: enforce caller-state overloads, complete XML docs and resolvable ADR references`; PR; merge.
- [ ] **Step 6:** Burn down `docs/documentation-debt.txt` in follow-up PRs of about 40 members each (one package at a time), `mt-docs verify` green on each. The list is empty before Task 14 starts.

### Task 6: Allocation budget for every public operation (A6)

**Files:**
- Create: `tests/MonadicTypes.Architecture.Tests/Allocation/AllocationBudgets.cs` (one row per manifest `member` id, excluding analyzer and generator packages: `(string Id, long SuccessBytes, long FailureBytes, string Reason)`), `AllocationBudgetTests.cs`, `AllocationBudgetCoverageTests.cs`.
- Modify: `SuccessPathAllocationTests.cs` (its ten facts become rows, then the file is deleted).

- [ ] **Step 1:** `EveryManifestOperationHasABudget` reads `docs/api-manifest.json` and fails on a member id with no row, and on a row with no member. Expected FAIL.
- [ ] **Step 2:** `BudgetIsMet` (Theory over rows; measures with `Allocations.Measure` on success and on failure or `None`; asserts `measured <= budget`) and `BudgetIsTight` (fails when `measured < budget`, so a budget can only be lowered by editing it down). Plant an operator over budget; expected FAIL.
- [ ] **Step 3:** Fill the table from measurements. Success rows 0 B; failure rows 0 B beyond the caller's error; cold members carry their measured figure and reason. Every non-zero success row is listed in the PR as a finding for the performance work.
- [ ] **Step 4:** Commit `test: give every public operation an allocation budget`; PR; merge.

### Task 7: Package validation against the last release (A2)

**Files:** `src/Directory.Build.props` (`PackageValidationBaselineVersion` from an MSBuild property `MonadicTypesBaselineVersion`, set in one place), `src/*/PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`, `Directory.Packages.props` (`Microsoft.CodeAnalysis.PublicApiAnalyzers`, version matching `BannedApiAnalyzers`), `.agents/skills/cutting-a-release` (move Unshipped to Shipped; bump the baseline; update `AnalyzerReleases.Shipped.md`), `tests/MonadicTypes.Tooling.Tests/PackageVerificationTests.cs`.

- [ ] **Step 1:** `BaselineIsTheLatestReleaseTag` (reads `git tag --list "v*"`, compares to `MonadicTypesBaselineVersion`). Expected FAIL until set.
- [ ] **Step 2:** Generate `PublicAPI.*` files (RS0016/RS0017 at error). Plant a removed member; `mt-pack` expected FAIL; restore.
- [ ] **Step 3:** ADR `0015-a-breaking-change-is-recorded-before-it-merges.md`. Commit `build: validate packages against the last published release`; PR; merge.

### Task 8: CI and supply chain (A8)

**Files:** `.github/workflows/ci.yml` (`native-aot` runs on `pull_request` when the affected set includes AOT; added to `required`), `.github/workflows/*.yml` (every `uses:` pinned to a 40-character SHA with `# vX.Y` comment), `.github/workflows/release.yml` (workflow-level `permissions: contents: read`; `id-token`/`attestations` granted on the publishing job only), `Directory.Build.props` (`NuGetAuditLevel` `low`), `eng/guardrails.test.sh`.

- [ ] **Step 1:** Add to `eng/guardrails.test.sh`: `every action is pinned to a SHA` and `no workflow-level write permission` checks, each with a planted failing fixture. Expected FAIL on today's workflows.
- [ ] **Step 2:** Pin and narrow. Expected PASS. Dependabot keeps SHAs current (`.github/dependabot.yml` already covers actions).
- [ ] **Step 3:** Commit `ci: pin actions, narrow release permissions, run NativeAOT smoke on pull requests`; PR; merge (CI on the PR itself proves the workflow).

### Task 9: Fixes B1, B2, B4 (behavioural defects)

**Files:** `src/MonadicTypes.Diagnostics/ErrorTelemetry.cs:117-124`, `src/MonadicTypes.Errors/ValidationErrors.cs`, `src/MonadicTypes.AspNetCore/ValidationErrorProblemDetails.cs`, `src/MonadicTypes/Option.cs:229,278`, matching test files, `CHANGELOG.md`.

- [ ] **Step 1 (B1):** `Automatic_DoesNotMarkACustomClientError` (`Error.Custom(409, ...)` leaves the activity status unset) and `Automatic_MarksACustomServerError` (`Error.Custom(503, ...)` marks it). First FAILs. Fix: classify a custom error by its numeric status class.
- [ ] **Step 2 (B2):** `RejectsADefaultIssue` (constructing `ValidationErrors` from `[default(ValidationIssue)]` is refused the way an empty list is refused today) and `OnlyErrorSeverityIssuesArePublishedAsErrors`. Decide the severity rule in the PR from the README's documented intent; if the README is silent, publish all severities and carry `severity` as an extension member rather than dropping data. Fail first, then fix.
- [ ] **Step 3 (B4):** `Tap_WithNullCallbackOnNone_DoesNotThrow`, matching `Result`. Fail, then remove the two `ThrowIfNull` calls.
- [ ] **Step 4:** Commit; PR; merge.

### Task 10: Fix B3 (one `ErrorType` range, width-safe set)

**Files:** `src/MonadicTypes.Errors/Error.cs`, `ErrorCatalogEntry.cs`, `src/MonadicTypes.AspNetCore/ErrorEndpointConventionExtensions.cs`, `ProducesErrorAttribute.cs`.

**Interfaces:** `ErrorType` gains an `extension` member `bool IsDefined` (internal if the public surface does not need it); the de-duplication set is a `ulong` bitmask with a static assertion test that `ErrorType`'s maximum is below 64.

- [ ] **Step 1:** `ErrorTypeFitsTheDeduplicationMask` (max value < 64) and `DuplicateCategoriesAreDeduplicatedForEveryValue` (Theory over every `ErrorType`). The second FAILs only with a planted value above 31 on the old code; record that run in the PR.
- [ ] **Step 2:** Replace the five range copies with the helper. Commit; PR; merge.

### Task 11: Fix B5 (every caller-state overload)

**Files:** `src/MonadicTypes/Result.cs`, `Option.cs`, `ResultCompositionExtensions.cs`, `src/MonadicTypes.Errors/ResultErrorExtensions.cs`, `src/MonadicTypes.Async/AsyncResultExtensions.cs`, `src/MonadicTypes.Effects/Effect.cs`, `src/MonadicTypes.AspNetCore/ResultHttpExtensions.cs`, `docs/adr/0004-...md` (record the query-syntax exemption), `docs/extension-roadmap.md:30` (remove the contradicting line), `CHANGELOG.md`.

**Interfaces:** each new overload is `Name<TState, ...>(TState state, <delegate taking (..., TState)>)`, state before callback, state last in the callback (coding-style §6).

- [ ] **Step 1:** Delete one `KnownMissingCallerState` entry per operation family; the Task 5 test FAILs for exactly those.
- [ ] **Step 2:** Add the overloads; each gets an allocation-budget row at 0 B (Task 6 fails until it does) and an `<example>`.
- [ ] **Step 3:** `NaturalCallsStillBindToTheDelegateForm` in `tests/MonadicTypes.Tests/OverloadResolutionTests.cs`: for every touched family, a lambda-only call compiles and binds to the delegate overload (assert via a call through a method group of the expected signature, or a compile-time `Roslyn` check over a snippet).
- [ ] **Step 4:** `KnownMissingCallerState` is empty and deleted. Commit per package; PR; merge.

### Task 12: Fixes B6, B7 (analyzer and generator)

**Files:** `src/MonadicTypes.Analyzers/NestedRailwayAnalyzer.cs:70-79` (and its Roslyn 5.0 twin), `src/MonadicTypes.Generators/ValueFunctionGenerator.cs:357-365`, tests in `tests/MonadicTypes.Analyzers.Tests` and `tests/MonadicTypes.Generators.Tests`, `AnalyzerReleases.Unshipped.md` if a rule's behaviour changes.

- [ ] **Step 1 (B6):** `ReportsNestedRailwayThroughAsyncMap` and `ReportsNestedRailwayThroughLinqSelect`. FAIL, then extend the receiver check to the library's own extension types.
- [ ] **Step 2 (B7):** Remove the `Skip` from `IncrementalCachingTests.UnrelatedEditIsCached`; FAIL; replace symbol and location payloads with an equatable record of strings and line spans; PASS.
- [ ] **Step 3:** Commit; PR; merge.

### Task 13: Fix B10 (no reflection, no closure in the OpenAPI package)

**Files:** delete `src/MonadicTypes.AspNetCore.OpenApi/ErrorCatalogJsonSerializerContext.cs`; create `ProblemDetailsJsonTypeInfo.cs` (an `IJsonTypeInfoResolver` returning a `JsonTypeInfo<ProblemDetails>` built with `JsonMetadataServices.CreateObjectInfo` and `CreatePropertyInfo`, no attribute-provider factories, static lambdas only); modify `OpenApiServiceCollectionExtensions.cs:19-22`; `ShippingAssemblyTests.cs` (delete `AllowedClosures` and `AllowedReflection`).

- [ ] **Step 1:** Snapshot test `ProblemDetailsSchemaIsUnchanged` in `tests/MonadicTypes.AspNetCore.OpenApi.Tests` (or the existing OpenApi compatibility tests): generate the document on `master` for a fixture endpoint, commit the expected JSON per framework, assert equality. PASS on the old code.
- [ ] **Step 2:** Delete both allowlists; the closure and reflection rules FAIL on the generated context.
- [ ] **Step 3:** Implement the resolver; both rules and the snapshot PASS on both frameworks; the OpenAPI AOT smoke publishes with no trim warning.
- [ ] **Step 4:** Commit `fix: build the problem-details JSON metadata without reflection`; PR; merge.

### Task 14: Fixes B8, B9 (simplification and doc hygiene)

**Files:** `src/MonadicTypes/ResultCompositionExtensions.cs` (`RequireSome`, `Traverse`), `src/MonadicTypes.Collections/ResultCollectionExtensions.cs` (`TraverseToArray`), `src/MonadicTypes.Errors/ValidationErrors.cs` (`Create` loop), `ErrorCatalogMetadata.cs:30` with `ErrorCatalogOpenApiTransformer.cs:64`, `src/MonadicTypes.Errors/Error.cs:77,85,349`, XML examples using `var`, README.

- [ ] **Step 1:** Before collapsing any body, run the owning benchmark family and record it; collapse; re-run; keep the change only when allocations are identical and timings overlap (benchmarks policy). Allocation budgets stay green.
- [ ] **Step 2:** Delete the unreachable `Error` guards; `UnreferencedCode`-style proof: no test constructs an uninitialised `Error` without `GetUninitializedObject`.
- [ ] **Step 3:** Examples to explicit types. Commit; PR; merge.

### Task 15: Close the pass

- [ ] **Step 1:** Every `Known*` list is empty and removed; `docs/documentation-debt.txt` is empty and removed; `grep -rn "Known[A-Z]" tests` returns nothing.
- [ ] **Step 2:** `docs/coding-style.md` §17 shows only the rules no machine can decide as review-only.
- [ ] **Step 3:** Re-run every benchmark family; compare with the 2026-12-03 baseline; record in `benchmarks/baseline.md` with machine, runtime and date.
- [ ] **Step 4:** `CHANGELOG.md` Unreleased lists the fixes and new overloads.
