# Coding Style And Engineering Ethos

This guide is for people and agents changing MonadicTypes.NET. It says how the
code here is written and why, so a change matches what is already in `src/`
without each author rediscovering it. [`AGENTS.md`](../AGENTS.md) holds the
non-negotiable rules and wins any disagreement with this document; the
[decision records](adr/README.md) say why each settled design was chosen;
[`.editorconfig`](../.editorconfig) is authoritative for style and is enforced
at build. Where the code and this guide disagree, the code is authoritative and
this guide is wrong: fix it in the same change.

Every rule below states its reason. Where a rule describes what the code should
do rather than what it does today, it is marked **aspirational**. Performance
statements are labelled **measured** (with a link to the recorded run in
[`benchmarks/baseline.md`](../benchmarks/baseline.md) or
[consumer API performance](consumer-performance.md)), **cited**, or
**reasoned**.

## Contents

- [Ethos](#ethos)
- [The checklist](#the-checklist)
- [1. File and project layout](#1-file-and-project-layout)
- [2. Naming](#2-naming)
- [3. Formatting and what the build enforces](#3-formatting-and-what-the-build-enforces)
- [4. Modern C# used here](#4-modern-c-used-here)
- [5. Value types, classes and the wrappers](#5-value-types-classes-and-the-wrappers)
- [6. Overload families](#6-overload-families)
- [7. Nullability, Option and default values](#7-nullability-option-and-default-values)
- [8. Exceptions](#8-exceptions)
- [9. Async](#9-async)
- [10. Collections, spans and pooling](#10-collections-spans-and-pooling)
- [11. Efficient APIs on .NET 10 and .NET 11](#11-efficient-apis-on-net-10-and-net-11)
- [12. Equality and hashing](#12-equality-and-hashing)
- [13. Comments and XML documentation](#13-comments-and-xml-documentation)
- [14. Analyzers and generators](#14-analyzers-and-generators)
- [15. Tests](#15-tests)
- [16. Performance idioms, and what not to micro-optimize](#16-performance-idioms-and-what-not-to-micro-optimize)
- [17. Enforcement summary](#17-enforcement-summary)

## Ethos

These principles decide the cases the numbered rules do not cover. Each comes
from a settled document; the link says which.

- **A small API driven by demonstrated need.** The library serves the
  maintainer's applications, and every public member is a permanent cost in
  documentation, overload resolution and inference for every consumer. A member
  exists because a real call site was awkward without it, never by symmetry
  ("Option has it, so Result should"). Source: README → Project Intent,
  `public-api-design` skill.
- **Measured, never asserted.** A performance or allocation statement without
  evidence reads as measured to the next person, who then optimizes against it.
  Allocation counts are stable across machines and gate absolutely; timings are
  noisy and are compared against same-run controls. Source:
  [0006](adr/0006-success-paths-allocate-zero-bytes.md),
  [benchmark policy](benchmarks.md).
- **NativeAOT first, reflection never.** Consumers publish with trimming and
  NativeAOT; anything this library does at run time through metadata becomes
  their trim warning or their runtime failure. Write as if every line must
  survive the trimmer, because it must. Source:
  [0005](adr/0005-no-reflection-or-runtime-code-generation-in-shipping-code.md).
- **Success paths allocate 0 B.** A result type sits on every call of an
  application that adopts it, so a few bytes per `Map` become collector pressure
  across a whole request. An allocation on an accepted success or composition
  path is a failure, not a trade-off. Source:
  [0006](adr/0006-success-paths-allocate-zero-bytes.md).
- **Errors are values; exceptions are programming errors.** An expected outcome
  is a `Result` failure or an `Option` absence. An exception means the caller
  broke a documented precondition (`Some(null)`, reading `Value` of a failure,
  using a `default` result). Source: [`docs/agents/domain.md`](agents/domain.md).
- **One contract source.** The compiler XML on each member is the API contract;
  the reference, manifest and README indexes are generated from it and never
  edited. Writing a fact twice guarantees the copies disagree. Source:
  [0008](adr/0008-compiler-xml-is-the-api-contract.md).
- **Honest claims with evidence.** A behaviour claim comes with the input or
  test that shows it; a claim about a dependency is probed, not read from a
  member listing; a guard is seen to fail before it is trusted. Source:
  `AGENTS.md` → Evidence.
- **Fix the class, not the instance.** When a defect slips through, the fix
  includes whatever would have caught it: the Architecture.Tests allocation and
  compiled-code rules exist because an allocation once reached `master` with
  every test green (the remarks on
  `tests/MonadicTypes.Architecture.Tests/Allocation/Allocations.cs` say so).
- **A redesign is coming; do not pre-empt it.** The core types will be redesigned
  around C# 15 union types in a later .NET 11 release. Change existing
  implementation only as far as the task requires, and do not refactor working
  code toward a shape the redesign will replace. Guardrails, tests,
  documentation and tooling are always in scope. Source: `AGENTS.md` →
  Direction, [0003](adr/0003-runtime-packages-multi-target-with-csharp-14-pinned.md).

## The checklist

Run these before opening a pull request. Each links to the section that
explains it.

1. The member exists because a real call site needed it, in the narrowest
   package that can carry it ([6](#6-overload-families)).
2. Every lambda that captures nothing is `static`
   ([4](#4-modern-c-used-here)).
3. A new delegate-taking operation also has a caller-state overload, state
   before the callback ([6](#6-overload-families)).
4. A callable-struct overload is added only where a benchmark shows delegate
   dispatch is material ([6](#6-overload-families)).
5. New overloads are tested with natural consumer syntax: no explicit type
   arguments ([15](#15-tests)).
6. No closure, boxing, LINQ or `params` array on a success or composition path
   ([16](#16-performance-idioms-and-what-not-to-micro-optimize)).
7. The branch not taken runs nothing and allocates nothing
   ([16](#16-performance-idioms-and-what-not-to-micro-optimize)).
8. No reflection, `dynamic`, expression compilation or runtime code generation
   ([10](#10-collections-spans-and-pooling), [17](#17-enforcement-summary)).
9. No `null` in flow: absence is `Option`, failure is `Result`
   ([7](#7-nullability-option-and-default-values)).
10. Every path that reads a `Result` rejects the uninitialized `default`
    ([7](#7-nullability-option-and-default-values)).
11. Exceptions are thrown only for broken preconditions, through the existing
    throw helpers, and each is listed in `<exception>`
    ([8](#8-exceptions)).
12. Async helpers return `ValueTask`, take a completed-task fast path, and use
    `ConfigureAwait(false)` on every await ([9](#9-async)).
13. Outputs are allocated at their exact size; temporary buffers use
    `stackalloc` or `ArrayPool` within the thresholds in
    [10](#10-collections-spans-and-pooling).
14. An API that exists only on `net11.0` has an equivalent `net10.0` path behind
    `#if NET11_0_OR_GREATER`, and both are tested
    ([11](#11-efficient-apis-on-net-10-and-net-11)).
15. A wrapper's equality and hash read only the active case's payload
    ([12](#12-equality-and-hashing)).
16. Comments say why; none points at something a reader cannot open
    ([13](#13-comments-and-xml-documentation)).
17. Every public member has XML documentation, and new members have
    `<param>`, `<returns>` and an `<example><code>`
    ([13](#13-comments-and-xml-documentation)).
18. No new `NoWarn`, `#pragma` or repository-wide `.editorconfig` relaxation
    ([3](#3-formatting-and-what-the-build-enforces)).
19. A new diagnostic id is permanent, documented and tested in both directions
    ([14](#14-analyzers-and-generators)).
20. Tests assert both branches and pass on `net10.0` and `net11.0`
    ([15](#15-tests)).
21. A new public operation gets a row in `AllocationBudgets` with its measured
    figure, and a change that removes an allocation lowers that row
    ([15](#15-tests)).
22. Every performance figure you write is labelled measured, cited or reasoned
    ([16](#16-performance-idioms-and-what-not-to-micro-optimize)).
23. The change does not refactor working core code toward a shape the union
    redesign will replace ([Ethos](#ethos)).

## 1. File and project layout

**One package per project under `src/`, one test project per package under
`tests/`.** A feature belongs in the narrowest package that can carry it:
`MonadicTypes` depends on nothing; `Errors`, `Async`, `Effects`, `Collections`,
`Linq` and `Testing` depend only on core; `Diagnostics` and `AspNetCore` on
`Errors`; `AspNetCore.OpenApi` on `AspNetCore`. Why: a consumer installs the
smallest package that does the job, and a type moving inward drags its
dependencies into every consumer of the inner package (`AGENTS.md` → Package
boundaries).

**File-scoped namespaces matching the package**, and one public type per file
named after it. Why: `csharp_style_namespace_declarations = file_scoped:warning`
and Meziantou's `MA0048` (file name must match type name) are enforced at build.
The exceptions are narrow and documented in `.editorconfig`: a non-generic
factory that shares its generic type's name lives in a differently named file
(`src/MonadicTypes/ResultFactory.cs` holds `public static class Result`), and
`ValidationIssue.cs` also owns `ValidationSeverity`.

**Large overload families split with `partial`**, by kind rather than by arity:
`src/MonadicTypes/ResultCombination.cs` holds the delegate forms and
`ResultCombination.State.cs` the caller-state forms. Why: a reader looking for
the caller-state variant of a combinator finds all of them together.

**Extension members live in a `static class` named `<Receiver><Purpose>Extensions`**
(`AsyncResultExtensions`, `ResultCollectionExtensions`, `OptionNullableExtensions`).

**Analyzer and generator sources live in the main project; the `.Roslyn5.0`
sibling compiles the same files** and is packed by the main project, never on
its own. Why: one source, two Roslyn builds
([0001](adr/0001-analyzers-and-generators-are-built-per-roslyn-version.md)).

**`using` directives go outside the namespace, `System` first, in one group**
(`csharp_using_directive_placement = outside_namespace:warning`,
`dotnet_sort_system_directives_first = true`). Implicit usings are on, so
`System`, `System.Collections.Generic`, `System.Threading.Tasks` and the rest of
the SDK's default set are never written out.

## 2. Naming

| Element | Convention | Example | Enforced by |
| --- | --- | --- | --- |
| Types, members, constants, static readonly fields | PascalCase | `MaxStackBuckets` | `.editorconfig` naming rules |
| Private instance fields | `_camelCase` | `_state`, `_value` | `.editorconfig` naming rules |
| Interfaces | `I` prefix | `IValueFunction<TIn, TOut>` | `.editorconfig` naming rules |
| Type parameters | `T` prefix | `TState`, `TError`, `TFunction` | `.editorconfig` naming rules |
| The core error parameter | `E` | `Result<T, E>` | exempted in `.editorconfig` for `Result.cs` and `ResultFactory.cs` only |
| Test methods | `Member_Condition_Expectation` or a sentence | `Map_WithCallerState_DoesNotAllocate` | `CA1707` relaxed for `tests/**` |

Type-parameter names carry meaning, and the same name means the same role
everywhere:

- `T` is the success or contained value; `E` the error of the core
  `Result<T, E>`; `TError` the error everywhere else; `TNextError` the error
  after a `MapError` or `BindError`.
- `TResult` (or `TR` inside `Result<T, E>`) is a projected value.
- `TState` is caller-owned state passed through unchanged.
- `TFunction` and `TAction` are callable-struct types constrained to
  `IValueFunction<,>` or `IValueAction<>`; `TOk` and `TError` name the two
  branches of a callable `Match`.
- `T1` … `T6` are positional inputs of the combination arities.

Why `E` and not `TE`: `Result<T, E>` is the conventional functional spelling
and the most-read signature in the library; the rule exception is scoped to the
two files that declare it, so new code still gets the `T` prefix
(`docs/development.md` → Rule Exceptions).

Method names follow the operation, not the implementation: `Map`, `Bind`,
`MapError`, `BindError`, `Ensure`, `Tap`, `TapError`, `Match`, `Switch`. Async
forms add `Async` when the callback returns `ValueTask` and `TaskAsync` when it
returns `Task` (`MapAsync`, `MapTaskAsync`). Why: the callback's awaitable type
is what decides the overload, so it is in the name rather than left to
inference.

Diagnostic ids use a package prefix and are never reused: `MT0001` (core
analyzers), `MTGEN001` (generator), `MTAPI001` (OpenAPI analyzer).

## 3. Formatting and what the build enforces

`.editorconfig` is the single source of style, and `dotnet build` enforces it
(`EnforceCodeStyleInBuild`, `TreatWarningsAsErrors`). The formatting gate is the
whitespace pass only, `dotnet format whitespace MonadicTypes.slnx
--verify-no-changes --no-restore`, because a full `dotnet format` pass runs in a
design-time workspace that does not see source-generated members
([0012](adr/0012-only-whitespace-formatting-is-verified-by-dotnet-format.md)).

What the build rejects, from `.editorconfig`:

- block-scoped namespaces, `using` inside a namespace, missing braces;
- a `switch` statement where a switch expression fits (`csharp_style_prefer_switch_expression = true:error`);
- `as` plus null check, `is` plus cast, and other non-pattern forms;
- a non-`readonly` field that is never reassigned, and a struct or struct member
  that could be `readonly`;
- a lambda or local function that captures nothing but is not `static`;
- a constructor whose body only assigns parameters where a primary constructor
  fits, and `new T()` where the type is apparent;
- collection initializers where a collection expression has exactly the target
  type;
- LF line endings, four-space indentation (two for MSBuild files), a final
  newline.

What it only suggests: explicit types instead of `var` (`false:suggestion`),
predefined type names, method-group conversion. In `src/` explicit types are the
practice outside analyzer and generator code, where `var` appears for casts of
Roslyn symbols and syntax nodes; tests use `var` freely.

**Never** relax a rule to make code compile: no `NoWarn`, no `#pragma`, no
repository-wide severity change. A genuine exception goes in the narrowest
`.editorconfig` path with a comment stating the constraint, as every existing
one does:

```ini
# Result<T, E> is the conventional FP spelling: its static Ok/Fail factories live on the generic type,
# and the error type parameter is named E rather than a T-prefixed name.
[src/MonadicTypes/Result.cs]
dotnet_diagnostic.CA1000.severity = none
```

## 4. Modern C# used here

C# 14 is pinned (`LangVersion` 14.0) because the same source compiles for
`net10.0`, where C# 15 is not supported
([0003](adr/0003-runtime-packages-multi-target-with-csharp-14-pinned.md)). What
the code actually uses:

**C# 14 extension blocks** for every runtime extension written since they became
available, with the receiver passed `in` when it is a struct, so the wrapper is
not copied for every call:

```csharp
// src/MonadicTypes/OptionNullableExtensions.cs
extension<T>(in Option<T> option) where T : class
{
    public T? ToNullable() => option.TryGetValue(out T? value) ? value : null;
}
```

`src/MonadicTypes.Testing/MonadicAssertions.cs` still uses classic `this`
extension methods. Do not convert it as a drive-by; write new extensions as
blocks.

**`readonly record struct` for the wrappers** (`Result<T, E>`, `Option<T>`,
`Unit`, `ValidationIssue`, `ErrorCatalogEntry`) and plain `readonly struct` for
callables and stateless adapters (`ValueFunction<,,>`, `ErrorMetrics`,
`DefaultErrorHttpResultMapper`). Why: value semantics, no heap allocation, and
the compiler refuses a write that would force a defensive copy.

**Primary constructors** where a type only stores its parameters
(`ValueFunction<TIn, TOut, TFunction>(TFunction function)`,
`MonadicAssertionException(string message) : Exception(message)`); enforced as
a warning.

**Switch expressions and patterns over `if` chains**, enforced as an error for
`switch`. The wrappers dispatch on their state with a switch expression whose
last arm rejects the uninitialized case:

```csharp
// src/MonadicTypes/Result.cs
public Result<T, E> Map(Func<T, T> map) => _state switch
{
    Success => Ok(map(_value!)),
    Failure => this,
    _ => throw UninitializedResult()
};
```

Positional and property patterns are preferred to repeated property reads
(`allOf[1] is OpenApiSchema { Properties: var properties }`). Measured: positional
patterns on `Result` and `Option` beat delegate `Match` in all four cases, all at
0 B ([Positional Patterns](../benchmarks/baseline.md#positional-patterns)).

**Union sources are .NET 11 only.** Anything that needs C# 15 - the union
declarations and the case types - lives in a `*.Union.cs` file (or the `Cases`
folder), which the `net10.0` build excludes; everything else compiles as both
C# 14 and C# 15, so write shared code in a form both accept. A test of a case
`switch` goes in a `*.Union.cs` test file, and suppresses IDE0072 on that member
with the reason that the IDE analyzer does not yet understand unions
([0016](adr/0016-union-cases-are-opt-in.md)).

**Collection expressions** (`[]`, `[.. source]`) where the target type is
exact. For an array target, `[]` reuses the cached empty array; a test asserts
that `TraverseToArray` over empty input returns the same instance as
`Array.Empty<long>()` (`tests/MonadicTypes.Collections.Tests/ResultCollectionTests.cs`).

**`static` lambdas** everywhere a lambda captures nothing, and
`[MethodImpl(MethodImplOptions.AggressiveInlining)]` on the small forwarding and
dispatch members of the wrappers (about 150 uses in `src/`). Why: an operator
over a small struct should inline into the caller so the wrapper costs nothing
beyond the branch; a throw helper is the opposite case and is
`NoInlining` ([8](#8-exceptions)).

**`in` and `ref readonly`** for struct inputs that are only read:
`ResultCombination` takes `in Result<T1, TError> first`, and span loops use
`foreach (ref readonly Result<Unit, TError> result in results)`. Do not add `in`
to a reference-type parameter: it changes nothing for a class (reasoned). Some
`MonadicTypes.AspNetCore` signatures take `in Error` although `Error` is a
class; changing them is a binary-breaking signature change, so leave them and
do not copy the shape.

Features **not** used, and why: `params ReadOnlySpan<T>` (C# 13) has no public
use yet, and `ValidationErrors` still takes `params ValidationIssue[]`;
the C# 14 `field` keyword and extension properties have no use either. They
compile on both target frameworks (verified against SDK 11.0.100 on 2026-12-02),
so they are available when a change needs them, not a reason to rewrite working
members.

## 5. Value types, classes and the wrappers

**Wrappers are small `readonly` structs and stay small.** Every operator copies
its receiver, so a field added to `Result` or `Option` costs every call on every
path. `Result<T, E>` holds a value, an error and an `int` state; `Option<T>` a
value and a `bool`. Adding a field needs benchmark evidence first
([0006](adr/0006-success-paths-allocate-zero-bytes.md)).

**`Result` has three states, not two.** `_state` is `Uninitialized`, `Success`
or `Failure`, so a `default(Result<T, E>)` is detectable and rejected instead
of masquerading as a success carrying `default(T)`.

**The rich `Error` is a `sealed record` class**, not a struct. Measured: a
32-byte struct candidate removed the 40 B failure allocation but made the
dominant success-path `Map` 3.93x slower, because every copy moved 32 bytes
([Rich Error Representation Check](../benchmarks/baseline.md#rich-error-representation-check)).
Allocation-sensitive callers carry a compact struct error and convert at a
boundary through `IErrorConvertible<T>`.

**Pack rarely used fields.** `Error` keeps message and cause in one `_detail`
field holding a `string`, an `Exception` or a private `MessageAndCause`, so the
common error with no cause does not pay for an empty slot
(`src/MonadicTypes.Errors/Error.cs`). `ErrorCatalogEntry` encodes "no override"
as zero so an override fits without widening the array stride (its comment says
so).

**Classes are `sealed`** unless designed for inheritance; nothing in `src/` is
designed for it. **Enums that cross a boundary are `byte`-backed**
(`ErrorType`, `ValidationSeverity`, `ErrorTelemetryMessagePolicy`) so they keep
structs that hold them small.

## 6. Overload families

A delegate-taking operation comes in up to four forms. Each serves a different
call site; none replaces another
([0004](adr/0004-delegate-taking-operations-offer-caller-state-overloads.md)).

| Form | Shape | Added when |
| --- | --- | --- |
| Delegate | `Map(Func<T, TR> map)` | Always. The ergonomic default. |
| Caller state | `Map<TState, TR>(TState state, Func<T, TState, TR> map)` | Always, for every delegate-taking operation, so a callback needing an ambient value can stay `static`. |
| Callable struct | `Map<TFunction>(TFunction map) where TFunction : struct, IValueFunction<T, T>` | Only where a benchmark shows delegate dispatch is material. |
| Generated wrapper | `Map<TR, TFunction>(ValueFunction<T, TR, TFunction> map)` | With the callable form, so `[GenerateValueFunction]` tokens infer every type argument. |

The state argument comes **before** the callback and the callback receives it
**after** the value: `result.Map(prefix, static (value, state) => ...)`. Keep
that order in every new overload, because consumers learn it once.

Why the callable form is not the default: measured under NativeAOT on .NET
10.0.10 (Windows 11 x64, 2026-08-09), callable `Result.Map` is 3.95x and
`Result.Bind` 12.38x faster than the delegate forms, all at 0 B
([Decision](../benchmarks/baseline.md#decision)); but callables are verbose and
each distinct callable type is another generic instantiation in the consumer's
native binary (README → Generated Callables). So they are offered where
measured, never by symmetry.

Why the generated-wrapper form exists alongside the raw callable: C# cannot infer
`TR` from a bare struct implementing `IValueFunction<T, TR>`, so a type-changing
callable `Map` would need explicit type arguments.
`ValueFunction<TIn, TOut, TFunction>` carries all three types in its signature,
which is what lets `source.Map(Operations.Functions.Widen)` infer
(`src/MonadicTypes/ValueFunction.cs`; tested in
`tests/MonadicTypes.Tests/GeneratedValueFunctionTests.cs`).

**A new overload must not change which existing overload a natural call binds
to.** Adding one can silently rebind a consumer's call. Prove it with a test
written as a consumer writes it ([15](#15-tests)).

**Async forms converge on `ValueTask`.** Every operator in
`MonadicTypes.Async` returns `ValueTask<Result<...>>` whatever its callback
returns, so a pipeline keeps composing in one awaitable type
(`AsyncResultExtensions` class summary).

## 7. Nullability, Option and default values

**No `null` in flow.** Nullable reference types are on everywhere. Absence is
`Option<T>`, failure is `Result<T, E>`; `null` appears only at a boundary and is
converted at once (`Option.FromNullable`, `ToNullable`, `ToNullableValue`).

**`Some(null)` throws `ArgumentNullException`**, and so does
`Result.Fail(null)`. Why: an option that is present but holds nothing is a
third state nobody asked for, and a failure with no error cannot be reported.
Both are documented with `<exception>`.

**`default(Option<T>)` is `None`; `default(Result<T, E>)` is invalid.** Every
member that reads a result rejects the uninitialized state: `IsInitialized` is
the only safe probe, and `Value`, `Error`, `Match`, `Map`, `TryGetValue`,
`Deconstruct` and the rest throw `InvalidOperationException` through
`UninitializedResult()`. Why: a `default` result in an uninitialized array or
field would otherwise look like success. New members that read `_state` must
keep the `_ => throw UninitializedResult()` arm.

**`Option<T> == null` depends on `T`**: for a reference `T` the literal converts
to `None`; for a value `T` the comparison lifts and a present option never
equals null. Write `IsNone` or `IsSome`. Analyzer `MT0001` reports the
comparison.

**`!` only where the state proves it.** The wrappers write `_value!` inside the
`Success` arm, where the state guarantees the field was set. Do not use `!` to
silence a warning the state does not justify.

## 8. Exceptions

**What throws, and only this:**

| Condition | Exception | Example |
| --- | --- | --- |
| A null argument where null is a contract violation | `ArgumentNullException` | `Option<T>.Some(null)`, `Result.Fail(null)`, a null `IReadOnlyList` passed to `TraverseToArray` |
| An argument outside its documented range | `ArgumentException` / `ArgumentOutOfRangeException` | `new Error(ErrorType.Custom, ...)`, an empty `ValidationErrors`, a duplicate catalog code |
| Reading the case that is not active | `InvalidOperationException` | `Value` of a failed `Result`, `Value` of `None` |
| Using an uninitialized `Result` or `Error` | `InvalidOperationException` | any read of `default(Result<T, E>)` |

Everything a caller can expect is a `Result` failure instead. A new member does
not add a fifth row without a design decision.

**Throw through a cold helper.** The wrappers build their exception in a
`NoInlining` factory and throw at the call site, so the throw stays out of the
inlined hot body; a `[DoesNotReturn]` generic helper covers positions that need
a value:

```csharp
// src/MonadicTypes/Result.cs
[MethodImpl(MethodImplOptions.NoInlining)]
private static InvalidOperationException UninitializedResult() =>
    new("A default Result is uninitialized. Construct it with Ok or Fail before use.");
```

Use the BCL guard helpers (`ArgumentNullException.ThrowIfNull`,
`ArgumentException.ThrowIfNullOrWhiteSpace`) for argument checks.

**Where arguments are validated.** Boundary and construction members validate
(`Error`, `ValidationErrors`, collection traversal, ASP.NET Core and
diagnostics entry points). The per-call composition operators on `Result` and
`Option` do not null-check their callbacks: a null delegate surfaces as a
`NullReferenceException` when invoked, and only on the branch that would invoke
it. No decision record covers this; it is current practice. Keep new
composition operators consistent with their neighbours rather than adding a
check to one of them.

**Converting exceptions is `MonadicTypes.Effects`' job, and it does not catch
everything.** `Effect.Try` and its async forms catch through an exception filter
that lets fatal and control-flow exceptions propagate
(`src/MonadicTypes.Effects/ExceptionFilter.cs`):

```csharp
public static bool IsRecoverable(Exception exception) => exception is not (
    OperationCanceledException or
    OutOfMemoryException or
    AccessViolationException or
    AppDomainUnloadedException or
    BadImageFormatException);
```

Why a filter (`catch (Exception e) when (...)`) rather than catch and rethrow:
the stack is not unwound for an exception the filter rejects, so cancellation and
fatal faults reach the caller untouched. The typed overloads catch exactly one
`TException`. `Error.ThrowCause` rethrows a retained cause with its original
stack trace (`ExceptionDispatchInfo`).

## 9. Async

**`ValueTask` is the return type of every async helper.** Why: a completed
operation then costs no `Task` allocation, and completed paths are measured at
0 B under NativeAOT on .NET 10 (2026-08-11,
[Async, Composition, And Effects](../benchmarks/baseline.md#async-composition-and-effects)).
`Task`-returning callbacks are accepted (`...TaskAsync`), never returned.

**Take the completed fast path before awaiting.** Check
`IsCompletedSuccessfully`, read the result synchronously, and fall back to an
`async` helper only when the work is still pending:

```csharp
// src/MonadicTypes.Async/AsyncResultExtensions.cs
private static ValueTask<Result<TResult, TError>> CompleteMap<TResult, TError>(
    in ValueTask<TResult> pending)
    where TError : notnull => pending.IsCompletedSuccessfully
        ? ValueTask.FromResult(Result<TResult, TError>.Ok(pending.Result))
        : AwaitMap<TResult, TError>(pending);
```

Why: an `async` method always pays for its state machine setup; splitting the
synchronous check from the `async` continuation keeps the common completed case
on a plain call.

**Never block on a task.** `Task.Wait`, `Task<T>.Result`, `ValueTask<T>.Result`
and an awaiter's `GetResult` are read only on the completed fast path above,
behind `IsCompletedSuccessfully`. `BannedSymbols.txt` bans `Task.Wait` and
`Task<T>.Result` in `src/`; `ShippingAssemblyTests.RuntimePackagesNeverBlock`
reads the compiled packages for every such call outside an async state machine,
and each fast-path read is listed by name in `CompletedFastPaths` with the
check that guards it.

**`ConfigureAwait(false)` on every `await` in `src/`.** A library must not
capture the caller's synchronization context; Meziantou's `MA0004` enforces it
in shipping code and is relaxed only for `tests/**`.

**Consume a `ValueTask` once.** `CA2012` enforces it; the only relaxations are
tests and benchmarks that deliberately read a known-completed value, each named
in `.editorconfig`.

**Failure short-circuits without awaiting the callback.** A failed source returns
`ValueTask.FromResult(Fail(...))` and never invokes the callback.

**Cancellation is not a failure.** `OperationCanceledException` propagates
through `Effects` (see [8](#8-exceptions)); the library does not turn it into a
`Result`.

## 10. Collections, spans and pooling

**No LINQ in runtime packages.** Nothing under the runtime projects of `src/`
calls `System.Linq.Enumerable`; loops are explicit. Why: LINQ allocates an
enumerator and usually a delegate per call, and hides the count the caller
already knows. Analyzer and generator code may use LINQ, because it runs in the
compiler, not on the consumer's request path.
`ShippingAssemblyTests.RuntimePackagesUseNoLinq` reads the compiled runtime
packages and fails on any call into a `System.Linq` type, including one the
compiler emits for a collection expression spread over an `IEnumerable<T>`.

**Allocate outputs at their exact size.** `TraverseToArray` reads `Count` once,
allocates one array of that length, fills it by index and returns it; empty input
returns the cached empty array:

```csharp
// src/MonadicTypes.Collections/ResultCollectionExtensions.cs
int count = source.Count;
if (count is 0)
{
    return Result<TResult[], TError>.Ok([]);
}

TResult[] output = new TResult[count];
```

Owning that output array is a disclosed allocation, not a per-element one; say
so in `<remarks>` as the existing members do.

**Accept the narrowest shape that carries the count.** Traversal takes
`IReadOnlyList<T>` or `ReadOnlySpan<T>`, not `IEnumerable<T>`, so the size is
known before the loop.

**Temporary buffers: `stackalloc` up to a small fixed size, otherwise rent.**
The pattern in `src/` and `eng/` is a ternary that stack-allocates under a
threshold and rents from `ArrayPool<T>.Shared` above it, returning in `finally`:

```csharp
// src/MonadicTypes.AspNetCore/ErrorCatalogMetadata.cs
Span<int> buckets = bucketCount <= MaxStackBuckets
    ? stackalloc int[bucketCount]
    : (rented = ArrayPool<int>.Shared.Rent(bucketCount)).AsSpan(0, bucketCount);
buckets.Clear();
```

The thresholds in use keep the stack buffer between 128 bytes and 2 KiB: 512
`int` (`ErrorCatalogMetadata`), 256 `ulong`
(`ErrorCatalogOpenApiTransformer`), 512 `char`
(`eng/MonadicTypes.Docs.Tool/DocumentationOutput.cs`), 16 `ulong`
(`eng/MonadicTypes.Tooling/AffectedProjects.cs`). Stay in that range (reasoned:
the thread stack is shared with the caller's frames). Clear a rented or
stack-allocated buffer before reading it, because neither is zeroed for you;
return a rented array that held references with `clearArray: true`, as
`PooledArrayBuilder` does.

**Pooling belongs to cold or tooling code.** Runtime packages pool only in
endpoint-registration and document-generation paths; success paths allocate
nothing to pool.

## 11. Efficient APIs on .NET 10 and .NET 11

Reach for the span-based, allocation-free API before the convenient one. This
section lists the ones that fit this library, what each replaces, and where it
is available.

**Checked against:** SDK 11.0.100, reference packs `Microsoft.NETCore.App.Ref`
10.0.11 (`net10.0`) and 11.0.0 (`net11.0`), on 2026-12-02. Availability was
established by listing every public member of each reference pack through
`System.Reflection.Metadata` and diffing the lists, and every `net11.0`-only
entry below was compiled against both target frameworks in a scratch project.
**Re-check this section when the SDK pin in `global.json` moves.** Trap: the XML
documentation files in the 11.0.0 reference pack are byte-identical to
10.0.11's, so diffing the XML member ids reports no new APIs; diff the
assemblies.

Unless a row says otherwise, speed and allocation statements here are
**reasoned** from the API's shape (spans instead of strings, no delegate, no
enumerator) or **cited** from Microsoft's API documentation, not measured in
this repository.

### Multi-targeting rule

The runtime packages compile one source for `net10.0` and `net11.0`. An API that
exists only on `net11.0` therefore needs either an equivalent `net10.0` path:

```csharp
#if NET11_0_OR_GREATER
    // net11.0-only API
#else
    // equivalent net10.0 code
#endif
```

or it waits until `net10.0` support is dropped. Decide by measured benefit: use
the conditional only on a hot path where a benchmark shows the `net11.0` API is
materially better, because each conditional doubles the code a reader and a
reviewer must hold, and both branches need tests (the suites run on both
frameworks, so both are exercised). The one conditional in `src/` today is a
type alias in `ErrorCatalogOpenApiTransformer.cs`, forced by a dependency whose
shape differs per framework, not by performance. Note that every recorded
benchmark ran on .NET 10 ([benchmark policy](benchmarks.md)): a `net11.0`
benefit has to be measured before it is claimed.

### Prefer X over Y (both frameworks)

| Prefer | Over | When it applies | Here |
| --- | --- | --- | --- |
| `SearchValues<T>` (`SearchValues.Create`) in a `static readonly` field, with `IndexOfAny`/`ContainsAny` | a `char[]` or string of candidates, a loop of `IndexOf` | searching text or bytes for any of a fixed set | `XmlDocumentationReader.Whitespace`, `AffectedProjects.XmlWhitespace` in `eng/` |
| `MemoryExtensions` on spans: `Split` (to `Range`s), `IndexOfAny`, `ContainsAny`, `Count` | `string.Split`, `Substring` | parsing where pieces are inspected, not kept | `content.Split('\n')` over `ReadOnlySpan<char>` in the docs tool |
| `"..."u8` literals, `Ascii`, `Utf8` | `Encoding.UTF8.GetBytes` of a constant | matching or writing fixed UTF-8 | `"<Project Path=\""u8` in `AffectedProjects.cs` |
| `ISpanFormattable.TryFormat` / `IUtf8SpanFormattable`, and `string.Create` with a length computed first | concatenation, `StringBuilder` | building a string whose length is cheap to compute | `Error` implements `ISpanFormattable` and builds `ToString` with `string.Create` |
| `CompositeFormat.Parse` once, then `string.Format(provider, format, ...)` | `string.Format` with a literal on a repeated path | a format string reused many times | not used; the library formats little |
| `FrozenDictionary` / `FrozenSet` | `Dictionary` / `HashSet` | a table built once and read many times | not used; runtime tables here are small bounded arrays (`HttpStatusIdentity`) |
| `GetAlternateLookup<ReadOnlySpan<char>>()` on `Dictionary`/`HashSet` with string keys | `span.ToString()` before a lookup | looking up a slice without allocating a key | `DocumentationOutput.cs`, `MarkdownLinkValidator.cs` in `eng/MonadicTypes.Docs.Tool` |
| `CollectionsMarshal.AsSpan`, `GetValueRefOrAddDefault`, `SetCount` | indexer loops, a lookup then a store | a hot loop over a `List<T>` or a dictionary update | not used. `AsSpan` is invalidated by any `Add`; a ref from `GetValueRefOrAddDefault` is invalid after the next mutation; `SetCount` exposes uninitialized slots. Use only with a measurement. |
| `stackalloc` within the thresholds, else `ArrayPool<T>.Shared` | `new T[n]` for a temporary | a scratch buffer whose size is known | [10](#10-collections-spans-and-pooling) |
| `params ReadOnlySpan<T>` (C# 13) | `params T[]` | a variadic member on a hot path | not used yet; `ValidationErrors` keeps `params ValidationIssue[]` on its failure-only path |
| `System.Threading.Lock` with `lock` | `lock (object)` | mutual exclusion | not used; runtime packages hold no locks |
| `TimeProvider` | `DateTime.UtcNow`, `Stopwatch` statics | anything a test must control | not used in `src/` |
| `ValueTask` with the completed fast path | `Task` | an async helper | [9](#9-async) |
| `Task.WhenEach` | a `Task.WhenAny` loop | consuming tasks as they finish | not used |
| `Base64Url` | Base64 then `Replace('+', '-')`... | URL-safe encoding | not used |
| `[]` and `[.. span]` collection expressions | `new List<T>()` then `Add`, `Array.Empty<T>()` | the target type is exact | `[]` for an empty array reuses the cached instance (tested); a spread into an array allocates exactly once (reasoned) |
| C# 14 extension blocks | `this` extension methods | new extensions | [4](#4-modern-c-used-here) |

### New in .NET 11 (`net11.0` only)

Every row is in the 11.0.0 reference assemblies and absent from 10.0.11's
(metadata diff). Rows marked **compiled** were also built against both target
frameworks in a scratch project: they compiled on `net11.0` and failed on
`net10.0`. None is used in `src/`; how each would be used here, if a measured
need appears:

| API | Replaces | Use here |
| --- | --- | --- |
| `MemoryExtensions.Min` / `Max` on `ReadOnlySpan<T>` (**compiled**) | a manual loop (LINQ does not accept spans) | none today |
| (**compiled**) `MemoryExtensions.ContainsAnyWhiteSpace`, `IndexOfAnyWhiteSpace`, `IndexOfAnyExceptWhiteSpace` and the `LastIndexOf` forms | a `SearchValues<char>` of whitespace | the docs tool's `Whitespace` search values, behind `#if`, if `eng/` ever multi-targets |
| `MemoryExtensions.ToLowerOrdinal` / `ToUpperOrdinal` (span to span), `string.ToLowerOrdinal` / `ToUpperOrdinal` (**compiled**) | `ToLowerInvariant` | ordinal case folding of codes; none today |
| (**compiled**) `System.Text.Unicode.Utf16.IsValid`, `Utf16.IndexOfInvalidSubsequence`, `Utf8.IndexOfInvalidSubsequence` | a manual surrogate check | validating text crossing a boundary; none today |
| (**compiled**) `Base64.EncodeToString`, `EncodeToChars`, `DecodeFromChars` and their `Try` forms | `Convert.ToBase64String` | none today |
| `EqualityComparer<T>.Create(keySelector, ...)` (**compiled**) | a hand-written comparer class | a comparer by key, if a public API ever needs one |
| `Interlocked.And<T>` / `Or<T>` (generic) | casts to `int` | atomic flag enums; none today |
| `BitArray(ReadOnlySpan<...>)`, `BitArray.PopCount` | building from an array | none today |
| `RunePosition.EnumerateUtf16` / `EnumerateUtf8` | `EnumerateRunes` with manual index tracking | none today |
| `TryParsePartial` on the numeric types (for example `byte.TryParsePartial`) | parse then slice | none today |

The .NET 11 reference pack also carries the `Microsoft.Extensions.*`
abstractions (dependency injection, configuration, caching, options) that .NET
10's does not. That shows up as thousands of "new" members in a diff; it is not
a reason to depend on them from a package that does not already.

### Language and runtime features gated on .NET 11

Verified in a scratch project outside this repository with SDK 11.0.100 on
2026-12-02:

- **Union types (C# 15).** `public union Pet(Cat, Dog);` with an exhaustive
  switch compiles on `net11.0` with `LangVersion` 15 or `preview`. On `net10.0`
  it fails (`CS0518`: `System.Runtime.CompilerServices.IUnion` is not defined;
  `CS0656`: `UnionAttribute` missing), because the runtime types exist only in
  the 11.0 reference pack. With `LangVersion` 14 it does not parse. This repository
  pins C# 14 ([0003](adr/0003-runtime-packages-multi-target-with-csharp-14-pinned.md)),
  so unions wait for the redesign; do not emulate them in the meantime.
- **Runtime async** (`<Features>runtime-async=on</Features>`). On `net11.0` an
  `async` method compiles with no compiler-generated state machine type (checked
  by its absence from the output assembly). On `net10.0` the same switch fails the
  build with `CA2252` (preview feature) and `SYSLIB5007` (`AsyncHelpers` is for
  evaluation only). It is not enabled here. Before proposing it, measure the
  async benchmark family on both frameworks and check the compiled-code rules in
  `tests/MonadicTypes.Architecture.Tests`, which read compiled output and could
  see a different shape (reasoned).
- **C# 14 features on both frameworks.** Extension blocks with properties, the
  `field` keyword, `params ReadOnlySpan<T>` and `System.Threading.Lock` all
  compile for `net10.0` and `net11.0` with `LangVersion` 14.

## 12. Equality and hashing

**A wrapper compares and hashes only the active case.** `Result.Equals` compares
the state first and then only the payload belonging to that state, so a stale
field from another case can never make two results unequal:

```csharp
// src/MonadicTypes/Result.cs
public bool Equals(Result<T, E> other) => _state == other._state && _state switch
{
    Success => EqualityComparer<T>.Default.Equals(_value!, other._value!),
    Failure => EqualityComparer<E>.Default.Equals(_error!, other._error!),
    _ => true
};
```

`Option` compares presence first and reads the value only when both are
present, so two `None` values are equal whatever `T` is, and `Some(default)`
still differs from `None`.

**Use `EqualityComparer<T>.Default`** for generic payloads, never `object.Equals`,
which boxes a value type (reasoned; the allocation tests hold
`Option<string>.None == Option<string>.None` at 0 B).

**Hash the same fields equality compares.** `Error` compares type, numeric type,
ordinal code and message, visibility and the identity of the retained cause, and
`GetHashCode` mixes exactly those with `HashCode.Combine` and
`RuntimeHelpers.GetHashCode` for the cause. Measured: equality 19.85 ns and
hashing 44.90 ns, both 0 B; SIMD was considered and rejected for six scalar
inputs ([Structured Error Equality And Hashing](../benchmarks/baseline.md#structured-error-equality-and-hashing)).

**Strings compare ordinally** (`StringComparison.Ordinal`,
`StringComparer.Ordinal`). Codes are machine identifiers, and culture-aware
comparison is slower and can differ by host (reasoned).

## 13. Comments and XML documentation

**Comments say why, never what.** A comment that restates the code goes stale
the first time the code changes; one that records the constraint tells the next
author what not to break:

```csharp
// src/MonadicTypes.AspNetCore/HttpStatusIdentity.cs
// Prevent beforefieldinit from moving cache initialization onto the
// category-only path. HTTP-specific responses own this cold cost.
```

**A comment never points at something a reader cannot open**: no private
tickets, internal documents or another repository's internals. This repository
is public. State the reason instead. A repository-relative path is fine.

**XML documentation is the API contract** and is published verbatim to the
generated reference ([0008](adr/0008-compiler-xml-is-the-api-contract.md)).
`CS1591` (missing documentation on a public member) is an error in every
shipping project. Write:

- `<summary>`: what the member does, for a consumer. No maintainer rationale;
  that goes in a code comment or a policy document.
- `<typeparam>` and `<param>` for each, `<returns>`.
- `<exception cref>` for every exception the member can throw.
- `<remarks>` for disclosed costs (an owned output array, a cold first call).
- `<example><code>` that a consumer could paste, with `&lt;` and `&gt;`
  escaped, written the way the library advises (static lambdas, explicit types).

**Machine-enforced:** `mt-docs verify` fails on a public member without a
`<summary>`, a `<param>` for each parameter, a `<typeparam>` for each type
parameter, `<returns>` on a method that returns a value, or an `<example>`
holding `<code>`. Every member carries all of them; there is no exemption list.
An extension member's receiver and its block's type parameters are documented
once, above the `extension(...)` block, which is where the compiler looks for
them. `<exception cref>` and the example's style stay a review matter.

**A cited decision record opens.** A `docs/adr/NNNN-*.md` path written under
`src/`, `tests/` or `eng/` must name an existing record, and no two records
share a number; `mt-docs verify` checks both.

**Generated output is never edited.** After changing public API or XML, build in
Release and run `mt-docs generate`, then `verify`
([documentation architecture](documentation-architecture.md)).

## 14. Analyzers and generators

**`netstandard2.0`, built twice.** Each component targets `netstandard2.0` so any
supported compiler can load it, and compiles against Roslyn 5.0 and 5.12 from one
source, so its code is limited to the API Roslyn 5.0 has
([0001](adr/0001-analyzers-and-generators-are-built-per-roslyn-version.md)). If
the `.Roslyn5.0` build compiles, the call is available to both.

**Not runtime code.** These projects set `IsAotCompatible` and
`EnableTrimAnalyzer` false, because they run inside the compiler rather than the
consumer's process. `BannedSymbols.txt` still applies to them (it is wired for
every project under `src/`), but LINQ and `var` are acceptable here: compiler
throughput, not the consumer's request path, is what they cost.

**Diagnostic descriptors** name the offending construct and what to write
instead, and their ids are permanent and recorded in
`AnalyzerReleases.Shipped.md` / `Unshipped.md`. An error severity means the code
is certainly wrong; otherwise warn.

**Incremental generators carry equatable models.** Values flowing through an
incremental pipeline must be strings, primitives, records or equatable arrays,
never `ISymbol`, `SyntaxNode`, `Location` or `Compilation`, which defeat caching
and keep compilations alive. **Aspirational for the existing generator:**
`ValueFunctionGenerator` predates the rule and passes an `IMethodSymbol` and a
`Location` through its pipeline (`MethodCandidate`). Do not copy that shape; a
rewrite is in scope only when the generator is changed for another reason.

**Generated code** starts with `// <auto-generated/>`, enables nullable, is
deterministic, and compiles under the consumer's warnings-as-errors.

**Diagnostics fail the build when skipping would hide a symbol.** `MTGEN001` to
`MTGEN004` are errors because a silently skipped wrapper would make a referenced
generated member disappear (README → Generated Callables).

## 15. Tests

**One test project per package**, plus analyzer, generator, tooling,
compatibility, architecture and smoke projects (`writing-tests` skill has the
table). Every suite except the tooling tests targets `net10.0` and `net11.0`; a
failure on either is a failure.

**Names say the behaviour**: `Member_Condition_Expectation`
(`Map_WithCallerState_DoesNotAllocate`) or a sentence
(`ReportsMapThatCreatesNestedResult`). Both styles are present; match the file.

**Both branches.** Assert the success and failure (or presence and absence)
outcomes, and that the callback for the branch not taken never runs.

**Natural consumer syntax for inference.** An overload test is written as a
consumer writes the call, with no explicit type arguments, so it fails if
inference breaks:

```csharp
// tests/MonadicTypes.Tests/GeneratedValueFunctionTests.cs
Result<int, string> source = Result<int, string>.Ok(42);

Result<long, string> result = source.Map(GeneratedOperations.Functions.Widen);
```

**Architecture.Tests holds the contracts as tests.**
`Allocation/AllocationBudgets.cs` gives every public operation in
`docs/api-manifest.json` (analyzers and generators aside) a budget: bytes per
call on the success path and on the failure or `None` path, 0 by default, any
other figure with its reason. `AllocationBudgetCoverageTests` fails on an
operation without a row and a row without an operation; `AllocationBudgetTests`
measures each probe with `GC.GetAllocatedBytesForCurrentThread` and fails both
over the budget (a regression) and under it (an improvement not yet recorded),
so a budget only ever moves down, edited in the change that earns it. A path
whose whole cost is throwing an exception is held to a 1 KiB ceiling instead,
because the stack trace it captures varies with call depth. The suite runs with
tiered compilation off so a figure does not move between runs. It runs under
the JIT, so it catches per-call allocations but does not replace the NativeAOT
benchmarks for timing.
`CompiledCode/ShippingAssemblyTests.cs` reads each runtime assembly through
metadata and fails on any heap closure or reflection member call, with no
allowlist: generated code is held to the same rule. Each rule is also run against a
planted violation in the test assembly, so a rule that stops finding anything
fails instead of reporting a clean library.

**Negative-test every guard** you add or rely on: break the guarded thing, watch
the guard fail, restore it, and confirm both the probe and the restore
recompiled.

**Mutation testing** is manual: `eng/run-mutation-tests.sh <package> -m
"**/File.cs"`, never a bare `dotnet stryker` from the root
([development policy](development.md)).

## 16. Performance idioms, and what not to micro-optimize

What the hot paths do, each held by a test or a benchmark:

- **`static` callbacks, caller state instead of capture.** A capturing lambda
  allocates a closure and a delegate per call (reasoned; the closure rule in
  Architecture.Tests exists to catch it).
- **No work on the branch not taken.** A failed `Map` returns `this`; a failed
  async `Map` returns `ValueTask.FromResult` without invoking the callback.
- **Return `this` when nothing changes** rather than reconstructing the same
  value (`Failure => this` in same-type `Map`).
- **Read state once.** Dispatch on `_state` in one switch rather than calling
  `IsSuccess` then `Value`, which checks again (reasoned; the positional-pattern
  measurements show the cost of repeated state reads, see
  [Positional Patterns](../benchmarks/baseline.md#positional-patterns)).
- **Keep cold work off the hot type.** `HttpStatusIdentity` holds its URI cache
  in a nested class with an explicit static constructor so it initializes only
  when an HTTP identity is first requested; the cold first identity is measured
  separately and budgeted at 4 KiB
  ([0006](adr/0006-success-paths-allocate-zero-bytes.md)).

What not to do:

- **Do not micro-optimize cold paths** such as endpoint registration, OpenAPI
  document generation, or error construction rates nobody measured. Measure
  before calling a path hot.
- **Do not split trivial arithmetic into pipeline stages**, or build a `Result`
  per character in a parser. Tight loops stay ordinary C# and return one
  `Result` for the whole operation (README → Efficient Use).
- **Do not trust a sub-nanosecond ratio.** Figures near harness resolution are
  kept as allocation and code-generation evidence only
  ([Positional Patterns](../benchmarks/baseline.md#positional-patterns)).
- **Do not rerun for a better mean.** A timing is actionable when its confidence
  interval clears the target or an unchanged same-run control
  ([benchmark policy](benchmarks.md)).
- **Do not add a benchmark to the primitive project.** A new family gets its own
  executable so it cannot move the accepted baseline's NativeAOT layout
  ([0007](adr/0007-benchmark-families-are-separate-executables.md)).

Every number you write is labelled: **measured** (runtime and version, OS, CPU
if known, date, and the section of `benchmarks/baseline.md` or
`docs/consumer-performance.md` that records it), **cited** (a source someone
else can open), or **reasoned** (the argument, marked as such). A figure
measured on .NET 10 is not a claim about .NET 11.

## 17. Enforcement summary

| Rule | What enforces it |
| --- | --- |
| 0 warnings, 0 errors | `TreatWarningsAsErrors`, analyzers during build (`Directory.Build.props`) |
| File-scoped namespaces, `using` placement, braces | `.editorconfig` (`IDE` rules, build) |
| Switch expressions, pattern matching | `.editorconfig` (`IDE0066` as error, others as warnings) |
| `static` lambdas, `readonly` fields and structs | `.editorconfig` (build) |
| Naming: PascalCase, `_field`, `I`, `T` prefixes | `.editorconfig` naming rules (`IDE1006`) |
| One type per file | Meziantou `MA0048` |
| `ConfigureAwait(false)` in `src/` | Meziantou `MA0004` |
| `ValueTask` consumed once | `CA2012` |
| Whitespace and line endings | `dotnet format whitespace --verify-no-changes` (CI `pull-request` and `master-quality` jobs); `.gitattributes` |
| No reflection types, `Activator`, `Expression`, `AssemblyLoadContext` | `BannedSymbols.txt` (banned API analyzer, `src/` only) |
| No reflection members (`Type.GetMethod` and others) | trim and AOT analyzers; `ShippingAssemblyTests.RuntimePackagesCallNoReflectionMembers` |
| No closures in runtime packages | `ShippingAssemblyTests.RuntimePackagesAllocateNoClosures` |
| No lambda capturing `this` in runtime packages | `ShippingAssemblyTests.RuntimePackagesCaptureNoThis` |
| No LINQ in runtime packages | `ShippingAssemblyTests.RuntimePackagesUseNoLinq` |
| No blocking wait on a task (completed fast paths listed by name) | `BannedSymbols.txt` (`Task.Wait`, `Task<T>.Result`); `ShippingAssemblyTests.RuntimePackagesNeverBlock` |
| No ambient time or randomness (`DateTime.Now`, `Guid.NewGuid`, `Random`) | `BannedSymbols.txt` (banned API analyzer, `src/` only) |
| An allocation budget for every public operation; 0 B success paths | `AllocationBudgetTests`, `AllocationBudgetCoverageTests` (JIT); NativeAOT benchmarks (manual) |
| Timing targets | NativeAOT benchmarks (manual, local or dispatched); [0013](adr/0013-timing-results-are-advisory-for-a-release.md) is proposed |
| NativeAOT compatibility | `IsAotCompatible`, `EnableTrimAnalyzer` (build); AOT smoke publish (CI `native-aot` job) |
| Public members documented | `CS1591` as error (each shipping `.csproj`) |
| `<param>`, `<typeparam>`, `<returns>`, `<example>` with `<code>` on every member | `mt-docs verify` (`DocumentationModel.Validate`; CI `documentation` and `packages` jobs) |
| Generated docs current; links and anchors resolve | `mt-docs verify` (CI `documentation` and `packages` jobs) |
| Cited ADR paths resolve; ADR numbers unique | `mt-docs verify` (`SourceReferenceValidator`) |
| `Option<T> == null` | analyzer `MT0001` |
| A `Map` that nests the same railway, or a `MapError` that returns `Result` | analyzer `MT0002` |
| Both Roslyn builds packed | `mt-pack` package inspection (`eng/Pack.cs`) |
| Package boundaries (references and dependencies) | `PackageBoundaryTests`; `mt-pack` nuspec dependency check |
| Portable lockfiles, pinned SDK | `mt-verify-locks`, `--locked-mode` restore (CI) |
| Skill mirror in sync | `eng/sync-agent-skills.sh --check` (CI) |
| Caller-state overload for each delegate operation | `CallerStateOverloadTests` |
| Natural-syntax inference tests | review only |
| Comments explain why; no unopenable references | review only |
| Equatable incremental-generator models | `ValueFunctionGeneratorIncrementalTests.AnUnrelatedEditReusesEveryStep` |
| Redesign caveat | review only |
