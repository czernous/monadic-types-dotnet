# Compatibility Contract

Runtime projects are reflection-free and are built with the trimming and
NativeAOT analyzers enabled. A composed NativeAOT smoke executable exercises
core results, structured errors, diagnostics, and typed ASP.NET Core results.

## Pinned Compatibility

| Surface | Tested version | Runtime dependency |
| --- | --- | --- |
| .NET and ASP.NET Core | 10.0 and 11.0 (`net10.0` and `net11.0` assets) | Framework only in `MonadicTypes.AspNetCore` |
| FluentValidation | 12.2.0 | None; compatibility-test only |
| Vogen-generated value objects | Vogen 8.0.7 | None; compatibility-test only |
| OpenAPI endpoint metadata | ASP.NET Core 10.0 and 11.0 | Framework only in `MonadicTypes.AspNetCore` |
| OpenAPI error-catalog transformation, `net10.0` | Microsoft.AspNetCore.OpenApi 10.0.15; Microsoft.OpenApi 2.13.1 | Explicit `MonadicTypes.AspNetCore.OpenApi` package only |
| OpenAPI error-catalog transformation, `net11.0` | Microsoft.AspNetCore.OpenApi 11.0.0; Microsoft.OpenApi 3.11.1 | Explicit `MonadicTypes.AspNetCore.OpenApi` package only |
| Analyzers and generators | Roslyn 5.0 (.NET 10.0.1xx SDK) and Roslyn 5.12 (.NET 11.0.100 SDK) | None; packed under `analyzers/dotnet/roslyn<version>/cs` |

Compatibility tests pin `Microsoft.AspNetCore.TestHost` 10.0.15 on `net10.0`
and 11.0.0 on `net11.0`. The optional OpenAPI package depends on the
Microsoft.AspNetCore.OpenApi and Microsoft.OpenApi versions above for each
target framework; ASP.NET Core 11 requires Microsoft.OpenApi in the range
[3.11.0, 4.0.0), and a single set cannot serve both. Those dependencies do not
flow into core or the base ASP.NET Core package.

Microsoft.OpenApi 3 types response content as `IOpenApiMediaType`, because a
media type can be a component reference; 2.x stores only the concrete
`OpenApiMediaType`. The transformer reads content through a per-framework alias
and edits only a concrete media type, so it compiles against both from one
source. `OpenApiDocumentSnapshotTests` holds both frameworks to the document
0.3.0-preview.2 produced: every path, response, schema, example and error-code
enumeration must match. Only the members ASP.NET Core writes itself differ on
ASP.NET Core 11: the specification version (3.2.0 rather than 3.1.1), the
server URL's trailing slash, and tag order.

Analyzers and generators load into the consumer's compiler, which refuses a
component referencing a newer Roslyn than itself. Each is therefore compiled
twice from the same sources, the baseline build through a `.Roslyn5.0` sibling
project, and the compiler selects the newest folder not newer than itself.
Raising the baseline raises the oldest SDK a consumer can build with, so move
it only together with the oldest supported .NET SDK band.

The OpenAPI package excludes Microsoft's XML-comment analyzer/build assets in
its dependency metadata and ships a build target that removes the generator if
NuGet resolves it transitively. A direct application reference to
`Microsoft.AspNetCore.OpenApi` is an intentional opt-in; the target detects the
direct reference and preserves Microsoft's generator. The generator's document
transformers use reflection. Our runtime transformer and metadata path do not.

NativeAOT applications must satisfy ASP.NET Core's existing JSON schema
metadata contract by registering every endpoint request, response, and bound
parameter type in an application-owned source-generated `JsonSerializerContext`.
`AddErrorCatalogOpenApi()` supplies source-generated metadata for the
`ProblemHttpResult` payload exposed by this package without registering
problem-details services. The OpenAPI adapter deliberately fails on missing
application metadata instead of silently introducing reflection.

Version changes are deliberate maintenance work. They require compatibility
tests, trim analysis, NativeAOT publication, and benchmark review before the
tested matrix changes.

The `net11.0` assets are covered by the test suites and package-consumption
smoke tests, but no performance or allocation figure has yet been measured on
.NET 11: every benchmark result was recorded on .NET 10.

## Custom Integrations

`Error`, `ValidationErrors`, and `Result<T, E>` are ordinary public values.
Applications may define extension methods that project them directly into a
logging, telemetry, validation, HTTP, or documentation stack. No adapter
interface is required.

`MonadicTypes.Diagnostics` is an optional convenience layer over the BCL
`Activity` and `Meter` APIs. It is not activated automatically and core result
creation or propagation emits no diagnostics. Applications that need different
events or tags should omit that package and implement a local extension.

`MonadicTypes.AspNetCore` provides common RFC problem responses and typed-result
metadata. Generic mapper overloads allow callers to return custom typed results
without converting domain errors or adopting the built-in problem shape.
