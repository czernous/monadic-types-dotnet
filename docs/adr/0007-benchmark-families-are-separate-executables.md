# 0007. Benchmark families are separate NativeAOT executables

- Status: Accepted
- Date: 2026-08-12

## Context

Benchmarks run under NativeAOT, where the whole program is compiled ahead of
time and the methods in an executable share one native code layout. Adding a
benchmark method, or a reference that brings code with it, to an executable
can move unchanged code and shift its timing. That makes an accepted baseline
look regressed, or improved, without any change to the code it measures.
Separately, two runners sharing output and intermediate directories could
overwrite each other's build.

## Decision

Each benchmark family is its own NativeAOT executable under `benchmarks/`
(primitive, composition, switch, extensions, patterns, ASP.NET Core, errors,
consumer). The accepted primitive executable keeps its original method set;
a new family gets a new executable rather than references added to an existing
one. Each executable has distinct, short output and intermediate paths
(`artifacts\b\<key>` and `artifacts\o\<key>` in `Directory.Build.props`), short
enough for the Windows NativeAOT linker's path limit.

## Consequences

- An accepted baseline stays comparable across changes that add benchmarks.
- More projects, more build time, and one `Directory.Build.props` block per
  family; a new family must add its own key.
- A comparison across families is not like for like, because the layout
  differs; comparisons are made against same-run controls in the same
  executable.

## Evidence

- [Benchmark policy](../benchmarks.md): run commands per family and the layout
  rationale.
- [Switch](../../benchmarks/baseline.md#switch): `Switch` first ran inside
  `MonadicTypes.Benchmarks`; the 32-method run changed the layout and perturbed
  unchanged primitive controls, and a later run confirmed the slowdown was
  "benchmark executable layout contamination rather than a retained primitive
  code change" ([Current Verification](../../benchmarks/baseline.md#current-verification)).
- [Async, composition and effects](../../benchmarks/baseline.md#async-composition-and-effects):
  shared output directories let one runner overwrite another, which led to the
  distinct short project keys.
- Per-family paths from commit 825fb38 (2026-08-11); the separate-executable
  rule from ca37872 (2026-08-12).

## Revisit when

BenchmarkDotNet or NativeAOT can isolate the layout of each benchmark within
one executable, or the primitive baseline is deliberately re-established (for
example on .NET 11), at which point families could be consolidated and
re-baselined together.
