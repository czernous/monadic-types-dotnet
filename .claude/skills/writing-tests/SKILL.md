---
name: writing-tests
description: Use when adding or changing tests in MonadicTypes.NET, or when a feature or fix needs them - where a test belongs, testing public behaviour on both target frameworks, natural-syntax inference tests, analyzer and generator tests in both directions, and negative-testing every guard.
---

# Writing tests

Tests prove the public contract. A test that mirrors the implementation passes for the wrong reasons and fails
on every harmless refactor.

## Where a test goes
One test project per package (`tests/<Package>.Tests`), plus:

| Project | Owns |
| --- | --- |
| `MonadicTypes.Analyzers.Tests`, `MonadicTypes.AspNetCore.OpenApi.Analyzers.Tests` | diagnostics: which code reports, where, how often |
| `MonadicTypes.Generators.Tests` | generator output and its diagnostics |
| `MonadicTypes.Tooling.Tests` | the `eng/` tools (`net10.0` only) |
| `MonadicTypes.FluentValidation.CompatibilityTests` | the validation compatibility boundary |
| `*AotSmoke`, `MonadicTypes.PackageSmoke` | executables that exit non-zero on a wrong result under NativeAOT or from packed packages |

Test each behaviour once, at the lowest level that fully exercises it.

## Rules
- **Behaviour change means a test in the same change.** A bug fix lands with a test that fails without the fix:
  run it before the fix and see it fail for the stated reason.
- **Both branches.** Assert the success and failure (or presence and absence) outcomes, and that the callback
  for the branch not taken is never invoked.
- **Natural consumer syntax for overloads.** Write calls the way a consumer would: no explicit type arguments,
  `static` lambdas, method groups, target-typed results. An inference test written with explicit type
  arguments proves nothing about inference.
- **Both frameworks.** Test projects target `net10.0` and `net11.0`; `dotnet test --project tests/<Project> -c Release`
  runs both. Use `-f net11.0` only to iterate, never to report.
- **Observable outcomes.** Assert values, errors and diagnostics, not internal fields.
- **Names say the behaviour**: `Method_Condition_Expectation` or a sentence (`MapSkipsTheCallbackOnFailure`).
- **Do not over-assert.** `Assert.Contains` on a diagnostic list hides a duplicate report; assert the exact
  count, id, location and severity.

## Analyzers and generators
- Every diagnostic has a test that reports it (exact count and location) and a test of the nearest code that
  must not report.
- Generator tests cover output for each supported shape and each diagnostic the generator can raise.
- See `analyzers-and-generators` for the Roslyn-version constraints.

## Negative-test every guard
A guard you never saw fail is not known to work: a broken guard reports the same green as a passing one.
Applies to analyzers, generator diagnostics, the documentation verifier, lockfile verification, package
inspection, and any new check.
1. Break the guarded thing on purpose (delete a member's XML, add a stray lockfile target, introduce the banned
   pattern).
2. Run the guard and watch it fail with the expected message.
3. Restore it and watch it pass.

Confirm the probe actually compiled: if the probe breaks the build, `--no-build` runs the previous assembly and
reports a pass. Confirm the restore recompiled too (touch the file or rebuild).

## Mutation testing
When you add or change tests for a package, run Stryker over the file you changed and confirm the new cases
kill their mutants: `eng/run-mutation-tests.sh MonadicTypes -m "**/Option.cs"`. Use the script, never a bare
`dotnet stryker` from the repository root, which switches to solution mode and ignores the scope. Read that
file's statuses in the JSON report, not the headline score. A survivor means the test executes the code
without asserting its behaviour: tighten the assertion. Manual and on demand; never a gate
(`docs/development.md`).

## Running
- One project: `dotnet test --project tests/MonadicTypes.Tests -c Release`.
- One test: `dotnet test --project tests/MonadicTypes.Tests -c Release -- --filter-method "*MapSkips*"`.
- The suites use xunit v3 on Microsoft.Testing.Platform, which `global.json` selects: pass
  `--project` or `--solution`, never a bare path, and runner options after `--`. A run that
  reports zero tests is a failure, not a pass. Pass `TestContext.Current.CancellationToken` to
  every call that accepts one (`xUnit1051` is an error), and declare a built host with
  `await using` (`MTT0001`, from `tests/MonadicTypes.TestAnalyzers`).
- On a constrained host, run projects one at a time.
