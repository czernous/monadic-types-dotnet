# 0004. Delegate-taking operations offer caller-state overloads

- Status: Accepted
- Date: 2026-08-10

## Context

Composition (`Map`, `Bind`, `Match` and the rest) takes delegates. A lambda
that reads a local captures it, and C# allocates a closure and a delegate for
it on every call. A pipeline that needs one ambient value would therefore
allocate on its success path, which [0006](0006-success-paths-allocate-zero-bytes.md)
forbids. Delegate dispatch also costs an indirect call that a hot path may not
afford. Asking consumers to avoid ambient values is not a usable answer.

## Decision

Every delegate-taking operation also offers a caller-state overload: the state
argument comes before the callback, and the callback receives it
(`Map(state, static (value, state) => ...)`), so a call that needs ambient
values can still be `static` and allocates nothing. A new delegate-taking
operation gets one too, and `CallerStateOverloadTests` in the architecture
suite fails a build that adds one without it.

Two shapes follow the existing precedent rather than "state last": an
operation whose callback takes no value (`Effect.Try`, `Effect.TryAsync`)
passes the state as the callback's only argument, and the exception mapper of
an effect takes none, because it receives the exception. The LINQ query
operators (`Select`, `SelectMany`, `Where`) are exempt by name: query syntax
has no way to pass state, so an overload would never be reached from the
syntax they exist for.

Where a benchmark shows delegate dispatch is material, an operation may also
accept a callable struct (`IValueFunction<TIn, TOut>`, `IValueAction<T>`) for
direct generic dispatch; `[GenerateValueFunction]` generates wrappers for an
existing static method. Ordinary delegate overloads remain the ergonomic
default.

## Consequences

- Success paths that need ambient values allocate 0 B without the consumer
  giving up lambdas.
- Each operation carries two or more overloads, which widens the surface and
  raises overload-inference risk. New overloads are proved with natural
  consumer syntax (`public-api-design` skill).
- Callable structs are faster but more verbose; they are offered only where
  measured, never by symmetry.

## Evidence

- README → [Efficient Use](../../README.md#efficient-use) and
  [Hot Paths](../../README.md#hot-paths).
- [Primitive benchmark](../../benchmarks/baseline.md#primitive-benchmark),
  measured 2026-08-09 under NativeAOT on .NET 10.0.10, Windows 11 x64: callable
  `Result.Map` 3.95x, `Result.Bind` 12.38x, `Result.Match` 5.01x and
  `Option.Map` 5.35x faster than their delegate equivalents, all 0 B
  ([Decision](../../benchmarks/baseline.md#decision)).
- [Async, composition and effects](../../benchmarks/baseline.md#async-composition-and-effects):
  the caller-state typed Task path measured 13.1561 ns and 0 B against 16.3664
  ns for the same-run non-state path.
- Caller-state and `IValueFunction` forms are present from the first commit,
  360ad44; the caller-state baseline was added in e0f6969 (2026-08-11).
- `AGENTS.md` → Code conventions.
- Enforcement: `tests/MonadicTypes.Architecture.Tests/ApiShape/CallerStateOverloadTests.cs`,
  which failed on 26 operation names across five packages (2026-12-03) and
  passes once every one has its overload; a planted operation without one
  proves the rule reports it.

## Revisit when

The union-type redesign ([0003](0003-runtime-packages-multi-target-with-csharp-14-pinned.md))
changes how composition is expressed, or a .NET release removes closure
allocation for these call shapes (re-measure before dropping an overload).
