# MonadicTypes.NET.Analyzers

Opt-in Roslyn diagnostics for precise `MonadicTypes.NET` usage hazards. The
package is a build-time analyzer and adds no runtime dependency.

The package carries two builds of the same component, under
`analyzers/dotnet/roslyn5.0` and `analyzers/dotnet/roslyn5.12`. The compiler
loads the newest one it supports, so a .NET 10 SDK (Roslyn 5.0 or later) and a
.NET 11 SDK both run it without configuration.

## Install

```bash
dotnet add package MonadicTypes.NET.Analyzers --prerelease
```

The package has two rules. `MT0001` warns when `Option<T>` is compared directly
with `null`. That comparison is not a consistent absence test: for a reference
`T` the null literal converts to `None`, while for a value `T` the comparison is
lifted to `Nullable<Option<T>>` and a present option never equals null. Use
`IsNone`, `IsSome`, or compare with `Option<T>.None`. Nullable reference and
nullable value comparisons remain unaffected.

`MT0002` warns when an instance or multi-input `Map` produces the same railway -
a `Result` from a `Result`, an `Option` from an `Option` - or when `MapError`
produces a `Result` in the error slot. These create nesting that `Bind` or
`BindError` would flatten. A `Result` holding an `Option`, or an `Option`
holding a `Result`, is a composition model rather than a missing `Bind`, and is
not reported. Same-railway nesting can be legitimate data; suppress `MT0002` at
those explicit boundaries.

Both rules are warnings once the package is referenced; installing the package
is the opt-in. Consumers can configure their severity in `.editorconfig` or
suppress them at a documented boundary.

Apache-2.0. Developed with AI assistance.

<!-- BEGIN GENERATED API INDEX -->

[Repository API reference](https://github.com/czernous/monadic-types-dotnet/blob/HEAD/docs/api-reference.md)

Documented public members: 0

<!-- END GENERATED API INDEX -->
