# Dependency Policy

Shipping projects should use BCL/framework APIs and project references only.
Third-party packages belong in tests or benchmarks unless a runtime dependency
has a measured, documented benefit that cannot be implemented soundly in the
library.

Current development dependencies use licenses permitting commercial use:

- FluentValidation: Apache-2.0, compatibility tests only.
- Vogen: Apache-2.0, compatibility tests only.
- Microsoft.CodeAnalysis.CSharp: MIT, compile-time reference for the
  repository's analyzers and source generator; not a runtime dependency.
- Microsoft.NET.Test.Sdk: MIT, tests only.
- Microsoft ASP.NET Core, TestHost, and OpenAPI: MIT, framework/test boundary.
- OpenTelemetry-compatible diagnostics use BCL `Activity` and `Meter`; no
  OpenTelemetry runtime package is required.
- BenchmarkDotNet: MIT, benchmarks only.
- xUnit: Apache-2.0, tests only.
- Stryker.NET (`dotnet-stryker`): Apache-2.0, a local tool for manual mutation
  testing, pinned in `.config/dotnet-tools.json`; it never enters a build.
- Meziantou.Analyzer: MIT, private build-time analysis only.
- Microsoft.CodeAnalysis.BannedApiAnalyzers: MIT, private build-time architecture
  enforcement for shipping source projects only.
- `MonadicTypes.NET.Analyzers`: repository-owned opt-in build-time diagnostics;
  packaged under the NuGet analyzer path with no runtime dependency.
- `MonadicTypes.NET.Testing`: repository-owned framework-neutral test helpers;
  references only `MonadicTypes.NET` and no test runner.

The .NET SDK's built-in analyzers run at the pinned .NET 11 recommended level.

`Microsoft.AspNetCore.OpenApi`, `Microsoft.AspNetCore.TestHost` and
`Microsoft.OpenApi` are versioned per target framework in
`Directory.Packages.props`, because ASP.NET Core 10 and 11 require different
Microsoft.OpenApi major versions. `Microsoft.CodeAnalysis.CSharp` is versioned
per Roslyn build: the latest stable release for the main build, and the version
the oldest supported .NET SDK band ships for the baseline build.
Analyzer references use `PrivateAssets="all"` and do not flow into runtime or
consumer packages. SonarAnalyzer.CSharp is intentionally not referenced because
its current source-available license is not suitable for this repository's
commercial and AI-assisted usage requirements.

Every dependency update requires license and vulnerability review. MonadicTypes
itself is distributed under the repository's Apache License 2.0; dependency
licenses remain independent and must continue to be preserved.
