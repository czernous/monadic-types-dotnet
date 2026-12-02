# 0001. Analyzers and generators are built per Roslyn version

- Status: Accepted
- Date: 2026-11-30

## Context

Analyzers and source generators do not run in the consumer's process; they
load into the consumer's compiler. A compiler refuses a component that
references a newer `Microsoft.CodeAnalysis` than itself (`CS9057`). Supporting
.NET 11 meant wanting the Roslyn that ships with the .NET 11 SDK, while .NET 10
consumers still build with the .NET 10.0.1xx SDK and its older compiler. A
single build against the latest Roslyn would lock them out; a single build
against the oldest would deny the newer compiler's APIs to every consumer.

## Decision

Each analyzer and generator is compiled twice from the same sources: against
the Roslyn the oldest supported SDK band ships (5.0, `MonadicTypesBaselineRoslyn`)
and against the latest (5.12, `MonadicTypesLatestRoslyn`). The baseline build
is a `.Roslyn5.0` sibling project that compiles its sibling's `*.cs` files and
is packed by that sibling; it is never a package of its own. Both builds are
packed under `analyzers/dotnet/roslyn<version>/cs`, and the compiler loads the
highest folder not newer than itself.

The baseline moves only together with the oldest supported .NET SDK band.

## Consequences

- A .NET 10 SDK and a .NET 11 SDK both load a component they accept, from one
  package.
- Every analyzer and generator project has a sibling to keep in step, and the
  build compiles each component twice.
- Code in a component is limited to the APIs Roslyn 5.0 has, because the same
  sources compile against both.
- Raising the baseline is a breaking change for consumers on the oldest SDK
  band, which is why it is tied to that band rather than to convenience.

## Evidence

- Versions and the per-version `Microsoft.CodeAnalysis.CSharp` pin:
  `Directory.Build.props`, `Directory.Packages.props` (its comment states the
  `CS9057` refusal).
- Baseline projects: `src/MonadicTypes.Analyzers.Roslyn5.0`,
  `src/MonadicTypes.Generators.Roslyn5.0`,
  `src/MonadicTypes.AspNetCore.OpenApi.Analyzers.Roslyn5.0`; packing in each
  sibling's `.csproj` (`_RoslynComponentPackFile`).
- Package inspection: `eng/Pack.cs` (`RoslynVersions`) fails a package that
  lacks either folder's assembly and portable PDB, or carries an analyzer
  outside a versioned folder.
- Introduced in commit 3e53b30 and checked in packages by 0e897bf (PR #41);
  recorded in `CHANGELOG.md` 0.4.0-preview.1 and
  [compatibility](../compatibility.md).
- Not reproduced for this record: the `CS9057` refusal itself is cited from
  the comment in `Directory.Packages.props`, not re-run here.

## Revisit when

The oldest supported .NET SDK band changes (move the baseline with it), or a
new SDK band ships a Roslyn whose APIs a component needs (add a version folder
rather than raising the baseline).
