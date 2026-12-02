---
name: diagnosing-bugs
description: Use when investigating a reported defect, a failing test, an unexpected diagnostic, a package or NativeAOT failure, or a red CI job in MonadicTypes.NET. Reproduce first, establish the cause, then fix with a test that fails without the fix.
---

# Diagnosing bugs

Establish the cause before changing code. A fix for a cause you have not shown is a guess with a commit
message.

## 1. Is it a defect?
Compare the report with the documented contract: XML on the member, README, `docs/agents/domain.md`. A
behaviour the contract does not promise is a design question for the maintainer, not a bug fix. Check the
package version the reporter used; the behaviour may already have changed.

## 2. Reproduce
- Write the smallest failing test in the owning test project, using the reporter's natural call syntax. Many
  reports are really about overload inference, and explicit type arguments hide that.
- Run it on **both** target frameworks. A failure on only one points at a framework or dependency difference
  (Microsoft.OpenApi 2.x vs 3.x, runtime behaviour).
- Package-only or AOT-only failures: reproduce through `MonadicTypes.PackageSmoke` or an AOT smoke project,
  not a project reference. Packing and trimming change what runs.

## 3. Known failure shapes
| Symptom | Usual cause |
| --- | --- |
| `CS9057` in a consumer build | an analyzer or generator built against a newer Roslyn than the consumer's compiler; check which `roslyn<version>` folder loaded |
| `MissingMethodException` from the OpenAPI integration on .NET 11 | an assembly compiled against Microsoft.OpenApi 2.x running with 3.x |
| `option == null` answers differently for two types | the comparison depends on whether `T` is a reference or value type; use `IsNone` |
| `InvalidOperationException` reading a `Result` | a `default(Result<T, E>)` reached a consumer |
| locked restore fails in CI only | a lockfile written by a runtime-identifier restore, or an SDK change without regenerated locks |
| a generator re-runs on every keystroke | a non-equatable value (symbol, node, location) in the incremental pipeline |
| a test passes after a probe that should break it | the probe did not compile, and `--no-build` ran the previous assembly |
| warnings appear in CI but not locally | an incremental build; rebuild with `--no-incremental` |

## 4. Fix
- The reproduction test fails before the fix, for the stated reason, and passes after it.
- Fix the class of defect, not the one input: look for the same pattern in sibling overloads and packages.
- Changelog entry under Fixed. Regenerate docs if XML changed.

## CI failures
Read the failing step's log first (`gh run view <id> --log-failed`). Reproduce the exact command locally from
a clean checkout of the same commit before changing anything. "Works on my machine" usually means a different
SDK, a missing runtime, or an incremental build.
