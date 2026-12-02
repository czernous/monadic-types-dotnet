# MonadicTypes.NET.Effects

Explicit exception-to-error boundaries and throwing-operation helpers for
MonadicTypes.NET. This package includes `MonadicTypes.NET` transitively.

## Requirements

- .NET 10 or later; the package ships `net10.0` and `net11.0` assemblies
- Compatible with trimming and NativeAOT

## Install

```bash
dotnet add package MonadicTypes.NET.Effects --prerelease
```

## Quick Start

```csharp
using MonadicTypes;
using MonadicTypes.Effects;

Result<string, string> text = Effect.Try(
    static () => File.ReadAllText("settings.json"),
    static exception => $"Read failed: {exception.Message}");

Result<int, string> length = text.TryMap(
    static value => value.Length,
    static exception => $"Mapping failed: {exception.Message}");
```

## Boundary Rules

- `Effect.Try`, `TryAsync`, and `TryTaskAsync` start a Result pipeline around
  throwing code.
- `TryMap`, `TryBind`, and `TryTap` protect one stage in an existing pipeline.
- Broad overloads exclude cancellation and process-corrupting/runtime failures.
- Typed overloads convert only the selected exception type; other exceptions
  propagate normally.
- The caller owns exception-to-domain-error mapping.

Catch exceptions at narrow dependency boundaries, then return to ordinary
Result composition. Do not wrap an entire application or hide programmer bugs
inside a generic unexpected error.

`Effect.TryTaskAsync` has caller-state overloads that avoid closure allocation;
the other entry points take ordinary delegates. Completed async paths avoid an
adapter Task allocation, but this package cannot remove allocations made by the
underlying dependency.

## Related Packages

| Package | Add it for |
| --- | --- |
| `MonadicTypes.NET.Errors` | Structured errors that retain exception causes |
| `MonadicTypes.NET.Async` | Continuing the resulting async pipeline |

## Documentation

See [exception boundaries](https://github.com/czernous/monadic-types-dotnet#exception-boundaries).

Apache-2.0. Developed with AI assistance.

<!-- BEGIN GENERATED API INDEX -->

[Complete API reference](https://github.com/czernous/monadic-types-dotnet/blob/HEAD/docs/api-reference.md#package-monadictypesneteffects)

Documented public members: 15

<!-- END GENERATED API INDEX -->
