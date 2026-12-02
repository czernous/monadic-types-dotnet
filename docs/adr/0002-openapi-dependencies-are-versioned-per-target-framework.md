# 0002. OpenAPI dependencies are versioned per target framework

- Status: Accepted
- Date: 2026-11-30

## Context

`MonadicTypes.AspNetCore.OpenApi` transforms the OpenAPI document ASP.NET Core
builds. ASP.NET Core 10 uses Microsoft.OpenApi 2.x; ASP.NET Core 11 requires
Microsoft.OpenApi in the range [3.11.0, 4.0.0). The two major versions differ
in shape: 3.x types response content as `IOpenApiMediaType` because a media
type can be a component reference, where 2.x stores the concrete
`OpenApiMediaType`. The 0.3.0-preview.2 package, compiled once against 2.x,
failed on .NET 11 with `MissingMethodException` on
`IOpenApiResponse.get_Content()`. One version set cannot serve both frameworks.

## Decision

Microsoft.AspNetCore.OpenApi, Microsoft.AspNetCore.TestHost and
Microsoft.OpenApi are versioned per target framework in
`Directory.Packages.props`: the 10.x / OpenApi 2.x set for `net10.0`, the 11.x
/ OpenApi 3.x set for `net11.0`. Central package management evaluates these
per inner build, so each framework's assembly is compiled against the
generation its shared framework uses. The transformer compiles against both
from one source by reading content through a per-framework alias and editing
only a concrete media type. These dependencies stay in the explicit OpenAPI
package and never flow into core or the base ASP.NET Core package.

## Consequences

- Each framework's consumers get a package that binds to the OpenAPI library
  their ASP.NET Core actually loads.
- Two version sets to update, and a per-framework alias in the transformer.
- Raising the `net10.0` floor (10.0.10 / 2.7.5 to 10.0.15 / 2.13.1) turns a
  direct application reference to an older Microsoft.AspNetCore.OpenApi into a
  NuGet downgrade error; `MTAPI001` names the minimum per framework.
- The generated catalog output is held identical on both frameworks, so the
  split is invisible in the document apart from what ASP.NET Core writes
  itself (specification version, server URL slash, tag order).

## Evidence

- `Directory.Packages.props` (the two conditional `ItemGroup`s and their
  comment).
- `CHANGELOG.md` 0.4.0-preview.1 (the `MissingMethodException`, the raised
  floors, `MTAPI001`).
- [Compatibility](../compatibility.md): tested versions and the
  `IOpenApiMediaType` difference.
- `tests/MonadicTypes.AspNetCore.Tests/OpenApiDocumentSnapshotTests.cs` pins
  the document on both frameworks (commit aa9f89b).
- PR #41 (commit 3e53b30).

## Revisit when

.NET 10 leaves support and `net10.0` is dropped (the split collapses to one
set), or a later ASP.NET Core requires a Microsoft.OpenApi major the current
alias cannot bridge.
