---
name: guarded-simplify
description: Use when asked to simplify, refactor for clarity, clean up, deduplicate or reduce complexity in MonadicTypes.NET code (src/, eng/, tests/ or benchmarks/) - removes incidental complexity while keeping behaviour identical and without trading away measured performance, an allocation contract, NativeAOT safety, the public API, or a guardrail, and proves it with tests, Architecture.Tests and, on hot paths, benchmarks.
---

# Guarded simplify

Simplify what is incidental; keep what is load-bearing. Much of the code in `src/` looks more complicated
than it needs to be *because* it was measured to be faster or to allocate nothing. Read
`docs/coding-style.md` (sections 4 to 10 and 16) before deciding something is accidental.

## The redesign caveat first
The core types will be redesigned around C# 15 union types. **Do not refactor working core code toward a
shape the redesign will replace** (`AGENTS.md` -> Direction). Simplify where the task needs it, in tests,
tooling and documentation freely, and say in the pull request when a simplification was declined for this
reason.

## Never trade away
| Guard | Looks simplifiable | Why it stays |
| --- | --- | --- |
| Caller-state and callable-struct overloads | "duplicate" overloads | each serves a call site; removing one is a public API break and may re-allocate (ADR 0004) |
| `static` lambdas, explicit loops, exact-size arrays | LINQ one-liners | closures, enumerators and resizing allocate on success paths (ADR 0006) |
| `IsCompletedSuccessfully` fast path + separate `async` helper | one `async` method | the split keeps completed paths free of state-machine cost |
| `NoInlining` throw helpers, `[DoesNotReturn]` generics | inline `throw new` | keeps throw code out of inlined hot bodies |
| `_ => throw UninitializedResult()` arms | "unreachable" default arms | `default(Result)` reaches them |
| `stackalloc`/`ArrayPool` ternaries | `new T[n]` | measured or bounded allocation contracts |
| `[MethodImpl(AggressiveInlining)]` | attribute noise | wrappers rely on inlining to cost only a branch |
| Packed fields (`Error._detail`) | "clearer" separate fields | every field widens a copied or allocated object |
| `.editorconfig` exceptions, allowlist entries in Architecture.Tests | stale-looking config | each states a constraint; remove one only by proving the constraint gone |
| Public members, overload sets, XML wording | rename for taste | published contract; a rename is a breaking change with a changelog entry |

Measured evidence for several of these is in `benchmarks/baseline.md` (for example the rich-error
representation check and the callable-struct decision).

## What is fair game
Dead private code, duplicated private helpers, conditionals a switch expression states more directly,
comments that say *what* instead of *why*, test setup repeated across a file, and cold-path code that is
complicated without a measurement behind it. Cold-path clarity beats micro-optimization.

## Prove behaviour is identical
1. Before changing anything, note the public surface: build Release and keep `docs/api-manifest.json` as
   generated; after the change, regenerate with `mt-docs` and confirm the manifest and reference did not
   change (unless the task was to change them).
2. Run the affected test projects on both frameworks (`dotnet test --project tests/<Project> -c Release`), plus
   `tests/MonadicTypes.Architecture.Tests` for anything in a runtime package: its allocation and
   compiled-code rules catch a new closure, allocation or reflection call that functional tests miss.
3. If a success or composition path changed shape at all, run the matching benchmark family and compare
   allocations (must stay 0 B) and timings against the accepted baseline (`performance` skill). No
   benchmark tool available: say the performance claim is unverified, and do not land the change on a hot
   path.
4. `dotnet build MonadicTypes.slnx -c Release --no-incremental`: 0 warnings, 0 errors. Never suppress a
   diagnostic the simplification raised.
5. Mutate the simplified crux (`writing-tests`, negative testing): if no test fails, the simplification
   is unguarded; add the test before landing.

Report what was removed, what was kept and why, and which gates ran with their results.
