# 0016. Union cases are opt-in, in `MonadicTypes.Cases`

- Status: Accepted
- Date: 2026-12-04

## Context

C# 15 lets a type declare itself a union of case types; the compiler then checks a `switch` over the cases for
exhaustiveness and reports the case a switch forgets (CS8509). `Result<T, E>` and `Option<T>` are the library's
closed sums, so they should be unions. Three constraints shaped how:

- **The case types need names a consumer can write in a pattern.** `Ok<T>`, `Fail<E>`, `Some<T>` and `None` match
  the factories the library already has (`Result<T, E>.Ok`, `.Fail`, `Option<T>.Some`, `.None`).
- **A root-namespace `Ok<T>` breaks consumers.** Measured on 2026-12-04: a file importing a namespace that holds
  `Ok<T>` beside `Microsoft.AspNetCore.Http.HttpResults` fails with CS0104 on `Ok<int>`, and
  `Results<Ok<T>, ...>` is the standard minimal-API return type. Every consumer imports `MonadicTypes`, so adding
  the case types there would break code that never touched them.
- **The compiler's union protocol collides with the public surface.** It needs `object? Value`, `HasValue`,
  `TryGetValue(out Case)` and static `Create(Case)` members. `Result<T, E>.Value` is the success value and
  `Option<T>.HasValue` means "is Some". Measured on 2026-12-03: the compiler reads the protocol from a nested
  interface named `IUnionMembers`, implemented explicitly, so the public members keep their meaning.

Alternatives were case types in the root namespace under other names (`Success<T>`, `Failure<E>`: common names
other libraries also use, and a drift from the factories) and case types nested in each union
(`Result<Order, Error>.Ok`: no collision, but every pattern spells the full generic type). The owner chose the
opt-in namespace on 2026-12-04.

## Decision

- The case types live in **`MonadicTypes.Cases`**, which a consumer imports only where it matches on cases.
- `Result<T, E>` is a union of `Ok<T>` and `Fail<E>`; `Option<T>` of `Some<T>` and `None`. The protocol is on a
  nested `IUnionMembers` interface, implemented explicitly; no existing member changes meaning.
- **`None` is a real case** and `default(Option<T>)` is it, so a switch that forgets it is reported. An
  uninitialized `Result<T, E>` is the union's empty state: a case switch over it throws
  `SwitchExpressionException`, where the other operations on it throw `InvalidOperationException`.
- The union surface exists **on `net11.0` only**, in `*.Union.cs` files and the `Cases` folder, which the
  `net10.0` build excludes. `LangVersion` is 15.0 for `net11.0` and stays 14.0 for `net10.0`.

## Consequences

- **One source break on `net11.0`, for code that never imports `MonadicTypes.Cases`.** A union's type patterns
  are checked against its cases, so matching a result or option against its own type - `r is Result<T, E> same`,
  a `case Result<T, E> x:` arm, or a type pattern for an unrelated type - no longer compiles (CS8121); and
  `default(Result<T, E>) is null` now compiles and is `true`, because the empty union holds no case. Property
  patterns, positional patterns, `Deconstruct`, `is { }` and a boxed `object is Result<T, E>` behave exactly as
  before. Found by the 2026-12-04 review and accepted rather than avoided, since the union is the point and the
  affected patterns restate a type the compiler already knows; recorded under "Breaking" in the changelog
  ([0015](0015-a-breaking-change-is-recorded-before-it-merges.md)) and pinned by a test that compiles each shape.
  Nothing changes on `net10.0`.
- **A case that is itself a payload converts as the payload.** The existing conversions from `T` and `E` win over
  the union's case conversions, so `Result<Fail<string>, string> r = new Fail<string>("a")` is a *success* holding
  that value, and `Option<None> o = new None()` is `Some`. Construct with the factories when the payload type is a
  case type.
- A guard in the ASP.NET Core suite imports `MonadicTypes` beside `HttpResults` and names `Ok<T>`, so the root namespace can
  never gain a colliding name without that suite failing to compile.
- A file that imports both `MonadicTypes.Cases` and `HttpResults` still meets the ambiguity; an alias
  (`using HttpOk = Microsoft.AspNetCore.Http.HttpResults.Ok<int>;`) or a qualified name resolves it.
- A case switch allocates nothing: it lowers to the explicit `TryGetValue(out Case)` calls. `IUnion.Value` boxes
  the case and is documented as allocating; a switch never reads it.
- **IDE0072 ("populate switch") in SDK 11.0.100 does not understand unions** and asks for arms that cannot
  exist; the compiler, which does, reports no CS8509. Consumers who enable IDE0072 will meet that false positive
  until the IDE analyzer catches up; this repository suppresses it on the affected switches with that reason.
- Moving `net11.0` to C# 15 makes the IDE suggest C# 15-only syntax (such as collection expressions with
  `with(...)` arguments) in source that `net10.0` also compiles as C# 14; such code is written in a form both
  accept.
