# 0012. Only whitespace formatting is verified by `dotnet format`

- Status: Accepted
- Date: 2026-08-12

## Context

`dotnet format` can apply and verify whitespace, code style and analyzer
fixes. Its style and analyzer passes run in a design-time workspace, which does
not execute the source-generator attribute injection the consumer tests rely
on. In that workspace generated attributes and members are missing, so
(reasoned, not re-measured) a full pass can report diagnostics the real
compilation does not have, or propose fixes against code it cannot see.
A gate that disagrees with the build is noise at best and wrong at worst.

## Decision

The formatting gate is the whitespace pass only:
`dotnet format whitespace MonadicTypes.slnx --verify-no-changes --no-restore`.
Semantic and style diagnostics are enforced by `dotnet build`, where
`EnforceCodeStyleInBuild` and analyzers run against the real compilation with
warnings as errors. `.editorconfig` is authoritative for both.

## Consequences

- One source of truth for style findings: the build, which sees generated
  code.
- `dotnet format` cannot be used to auto-fix style findings repository-wide;
  they are fixed by hand or with the IDE, guided by the build's diagnostics.
- Contributors must not take a clean full `dotnet format` run, or a failing
  one, as the gate.

## Evidence

- [Development policy](../development.md) → Formatting.
- `Directory.Build.props` (`EnforceCodeStyleInBuild`,
  `RunAnalyzersDuringBuild`, `TreatWarningsAsErrors`).
- `.github/workflows/ci.yml` and `release.yml` run the whitespace verify.
- Introduced in commit 0f20969 (2026-08-12).
- Not verified here: that a full `dotnet format` pass misreports on this
  repository was not re-run for this record; it is cited from the development
  policy.

## Revisit when

`dotnet format` runs source generators in its analysis workspace, or the
consumer tests stop depending on generator attribute injection.
