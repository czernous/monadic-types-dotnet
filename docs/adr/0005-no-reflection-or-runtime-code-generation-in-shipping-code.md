# 0005. No reflection or runtime code generation in shipping code

- Status: Accepted
- Date: 2026-08-12

## Context

The library is meant for NativeAOT applications. NativeAOT trims what it
cannot see statically and has no JIT, so reflection, runtime assembly loading,
expression compilation and `dynamic` either fail at run time or force the
consumer to keep code alive by hand. A library that uses them passes the cost
to every consumer, and a trim warning in a dependency surfaces in the
consumer's build. Comments and review alone do not keep such calls out.

## Decision

Shipping code uses no reflection, runtime code generation or dynamic dispatch.
It is enforced by the build, not by review:

- every project sets `IsAotCompatible` and `EnableTrimAnalyzer`, and warnings
  are errors, so trim and AOT diagnostics fail the build;
- shipping projects under `src` reference the banned API analyzer with
  `BannedSymbols.txt`, which bans `Activator`, `DynamicObject`, `Expression`,
  the reflection `*Info` types and `Assembly`, `AssemblyBuilder` and
  `AssemblyLoadContext`. The trim and AOT analyzers catch members of `Type`
  that the list does not name.

Where a framework contract needs metadata (ASP.NET Core's JSON schema
metadata), the package supplies source-generated metadata and fails on
missing application metadata instead of falling back to reflection. Tests may
use reflection to build a harness; it never enters a runtime package.

## Consequences

- Consumers can publish with NativeAOT and trimming without suppressions on
  this library's account; a composed NativeAOT smoke executable proves it.
- Some conveniences are closed: no reflection-based discovery, no expression
  compilation. Code generation happens at compile time (source generators,
  callable structs) instead.
- Analyzer and generator projects are exempt by necessity
  (`IsAotCompatible=false`), because they run in the compiler, not the
  consumer's process.

## Evidence

- `BannedSymbols.txt`; `Directory.Build.props` (`IsAotCompatible`,
  `EnableTrimAnalyzer`, `TreatWarningsAsErrors`).
- [Development policy](../development.md) → Analysis Layers;
  [compatibility](../compatibility.md) (NativeAOT smoke, JSON metadata).
- `BannedSymbols.txt` added in commit 0f20969; `IsAotCompatible` present from
  the first commit, 360ad44 (2026-08-10).
- Not verified here: that each banned type actually fails the build was not
  re-probed for this record.

## Revisit when

A .NET release makes a reflection API trim- and AOT-safe by contract and a
demonstrated need for it appears, or a package is proposed whose purpose
cannot be met by source generation.
