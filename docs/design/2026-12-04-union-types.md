# Union types: `Result` and `Option` as C# 15 unions on .NET 11

- Status: Draft, for owner approval
- Date: 2026-12-04
- Base: `master` after the standards pass (`docs/design/2026-12-03-standards-pass.md`)

## Intent

C# 15 lets a type declare itself a union of case types, and the compiler then
checks a `switch` over it for exhaustiveness: forget a case and the build warns
(CS8509), naming the case that is missing. `Result<T, E>` and `Option<T>` are
the library's two closed sums, and that check is exactly what their users want
from them. This project makes both types unions on .NET 11, **without changing
anything an existing caller can observe**, on either framework.

## Goals

- On `net11.0`, `Result<T, E>` is a union of `Ok<T>` and `Fail<E>`, and
  `Option<T>` is a union of `Some<T>` and `None`. A `switch` over either is
  checked for exhaustiveness by the compiler.
- A case-type `switch` allocates nothing, as every success path already does
  (`docs/adr/0006-success-paths-allocate-zero-bytes.md`).
- A case value converts implicitly to its union:
  `Result<int, Error> r = new Ok<int>(1);`.

## Non-goals

- Changing the representation, the public members or the behaviour of either
  type. `Value`, `Error`, `IsSuccess`, `HasValue`, `TryGetValue(out T)`,
  `Deconstruct`, the positional and property patterns, every factory and every
  operation behave exactly as today.
- Unions on `net10.0`. C# 15 does not compile there; the `net10.0` build is
  byte-for-byte the same source it is today.
- Union forms of other types (`Error`, `ValidationErrors`, the HTTP results).
  They can follow if this one earns its keep.
- An analyzer that recommends switching to case patterns. Both styles stay
  first-class.

## Anti-goals

- **A source break for an existing consumer.** Adding a public type to a
  namespace every consumer imports can make their code ambiguous without any
  member of ours changing. Measured on 2026-12-04: a case type named `Ok<T>`,
  imported alongside `Microsoft.AspNetCore.Http.HttpResults`, makes
  `Ok<int>` fail with CS0104 (ambiguous reference) - and
  `Results<Ok<T>, ...>` is the standard minimal-API return type.
- A longer call site. A pattern that has to spell the full generic type
  (`Result<Order, Error>.Ok o`) erodes the ergonomics this library exists for.

## Approaches considered

| | Case types | Cost | Decision |
|---|---|---|---|
| **A** | `Ok<T>`, `Fail<E>`, `Some<T>`, `None` in an opt-in namespace, `MonadicTypes.Cases` | A file that imports `MonadicTypes.Cases` *and* `HttpResults` still meets the ambiguity; an alias resolves it, and endpoint files map results rather than match cases | **Chosen by the owner, 2026-12-04** |
| B | `Success<T>`, `Failure<E>`, `Some<T>`, `None` in the root namespace | Adds common names to a namespace everyone imports, and `Success<T>` collides with other popular libraries; drifts from the `Ok`/`Fail` factories | Rejected |
| C | Nested: `Result<T, E>.Ok`, `Option<T>.None` | No collision anywhere, but every pattern spells the full generic type | Rejected (ergonomics) |

Under A nothing changes for a consumer who does not write
`using MonadicTypes.Cases;`. The names match the existing factories
(`Result<T, E>.Ok(...)`, `.Fail(...)`, `Option.Some(...)`), so the case vocabulary
is the one the library already speaks.

## Design

### The case types

In `MonadicTypes.Cases`, on `net11.0` only:

```csharp
public readonly record struct Ok<T>(T Value);
public readonly record struct Fail<E>(E Error) where E : notnull;
public readonly record struct Some<T>(T Value);
public readonly record struct None;
```

Value types, so constructing one and matching on one allocate nothing.

### The union protocol, without touching the public surface

The compiler requires a union to expose `object? Value`, `HasValue`, a
`TryGetValue(out Case)` per case and a static `Create(Case)` per case. Two of
those collide with members both types already have, with different meanings:
`Result<T, E>.Value` is the success value, and `Option<T>.HasValue` means
"is Some". Measured on 2026-12-03: the compiler accepts the protocol from a
**nested provider interface, `IUnionMembers`, implemented explicitly**, so the
public `T Value`, `HasValue` and `TryGetValue(out T)` stay exactly as they are
and positional patterns, property patterns and `.Value` bind as before.

`IUnionMembers` is public, because the compiler has to see it, and documented
as compiler plumbing.

### What `default` means

- **`Option<T>`:** `None` is a real case, and `default(Option<T>)` *is* `None`.
  Measured on 2026-12-04: with `None` as a case, a `switch` that handles only
  `Some<T>` warns CS8509 naming `None`. Modelling absence as the union's empty
  state instead would let that switch compile silently, which defeats the point.
- **`Result<T, E>`:** `default` is uninitialized today, and every operation on
  it throws. It stays that way: it is the union's empty state, a case-type
  `switch` over it throws `SwitchExpressionException`, consistent with every
  other operation.

### Allocation

A case-type `switch` lowers to the `TryGetValue(out Case)` calls, which
allocate nothing (measured on 2026-12-03: 0 B over 2,000 switches). The
`IUnion.Value` property necessarily boxes a case into `object?`. It exists for
the compiler and for code that handles unions generically, is never reached by
a `switch`, and is documented as allocating.

### Build

- The union declarations live in partial files (`*.Union.cs`) compiled only for
  `net11.0`. The `net10.0` compilation does not see them.
- `LangVersion` is 15.0 for `net11.0` and stays 14.0 for `net10.0`. That
  amends ADR 0003, which deferred this redesign. It means the existing
  sources compile as C# 15 on .NET 11; every suite already runs on both
  frameworks, so a meaning change there would fail a test, not ship.

## Evidence the build must carry

- **Exhaustiveness:** a compile-time test that a `switch` missing `Fail<E>`,
  and one missing `None`, produce CS8509, and that complete switches produce
  none.
- **No behaviour change:** the existing suites pass on both frameworks
  unchanged.
- **No allocation:** a budget row (0 B) for each new public operation, through
  the existing manifest-driven coverage test.
- **No source break:** package validation against 0.4.0-preview.1 stays clean
  on both frameworks; and a test compiles a file that imports `MonadicTypes`
  and `Microsoft.AspNetCore.Http.HttpResults` and uses `Ok<T>`, so the root
  namespace can never gain a colliding name.
- **Ergonomics:** the README gains a short section with both styles side by
  side.

## Documentation

- ADR 0016: union types are opt-in through `MonadicTypes.Cases`, with the
  measured collision as its reason. ADR 0003 gains a note that its deferral is
  resolved.
- README, `docs/coding-style.md` and the CHANGELOG describe the case types and
  when to use them.

## Left to the builder

- The order of the work and how it is split into pull requests.
- The XML documentation and examples for the new types, under the existing
  documentation guard.
