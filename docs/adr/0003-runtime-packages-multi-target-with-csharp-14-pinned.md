# 0003. Runtime packages multi-target with C# 14 pinned

- Status: Accepted
- Date: 2026-11-30

## Context

Consumers build on both .NET 10 and .NET 11. Shipping separate source trees
per framework would double the maintenance of a deliberately small API. A
single source compiled for both frameworks must use a language version both
accept: C# 15 is not supported on `net10.0`. Left implicit, the language
version follows each target framework's default (reasoned from the SDK's
defaults, not probed here), so the two builds would compile different
languages from one source. A redesign around C# 15 union types is planned for a
later .NET 11 release, which would change the representation of the core
types.

## Decision

Runtime packages target `net10.0` and `net11.0` from the same sources
(`MonadicTypesTargetFrameworks`), and every test suite except the tooling
tests runs on both. `LangVersion` is set explicitly to 14.0 rather than
inherited from the installed SDK. Tooling, benchmarks and the NativeAOT smoke
applications stay on `net10.0`. The union-type redesign is deferred; until it
happens, existing implementation is changed only as far as a task requires.

## Consequences

- One source tree serves both frameworks; a failure on either framework is a
  failure.
- C# 15 features, including union types, are unavailable until the redesign.
- Running the `net10.0` tests needs the .NET 10 shared runtimes beside the
  pinned 11.0.100 SDK, and CI installs them.
- Package consumption is validated on both frameworks.
- No performance figure has been measured on .NET 11; every recorded
  benchmark is on .NET 10, because benchmarks build for `net10.0` only.

## Evidence

- `Directory.Build.props` (`MonadicTypesTargetFrameworks`, `LangVersion`, the
  test-suite `TargetFrameworks` condition).
- [Development policy](../development.md) → Toolchain states the C# 15
  constraint (commit 4b30d41).
- Multi-targeting introduced in commit 3e53b30 (PR #41); `LangVersion` 14.0
  has been explicit since commit 0f20969 (2026-08-12), and the C# 15 reason was
  recorded with the .NET 11 work.
- `CHANGELOG.md` 0.4.0-preview.1: "C# stays at 14."
- The planned redesign: `AGENTS.md` → Direction.
- No .NET 11 measurements: [benchmarks](../benchmarks.md),
  [compatibility](../compatibility.md).
- Not verified here: that C# 15 is refused on `net10.0` is taken from the
  development policy; it was not re-run for this record.

## Revisit when

The union-type redesign starts (it needs C# 15 and therefore a decision about
`net10.0`), or .NET 10 leaves support.

## Update, 2026-12-04

The deferred union-type redesign happened without changing the representation: `net11.0` now compiles as
C# 15 so `Result<T, E>` and `Option<T>` can be unions, and `net10.0` stays on C# 14. See
[0016](0016-union-cases-are-opt-in.md).
