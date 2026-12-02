# 0013. Timing results are advisory for a release

- Status: Proposed (awaiting the maintainer's decision)
- Date: 2026-12-02

## Context

Three documents disagree about whether benchmark timings block a release:

- `AGENTS.md` → Evidence: "Allocation and timing targets are acceptance
  constraints: record a failed candidate and investigate it; never relax a
  target or replace a baseline to accept a change."
- [Release policy](../releases.md): "Timing benchmarks remain a deliberate
  stable-machine check and do not run as a hosted release gate."
- [Consumer API performance](../consumer-performance.md#primitive-regression-verification):
  the unchanged primitive job kept every accepted 0 B path at 0 B, but twelve
  of the nineteen historically timed primitive controls had lower confidence
  bounds above their accepted means, including the unchanged `LegacyMap`
  control. It concludes "These results do not establish release readiness",
  and no later record resolves it. That finding was committed with the
  0.3.0-preview.1 release preparation (df63e4c), and `v0.3.0-preview.1`,
  `v0.3.0-preview.2` and `v0.4.0-preview.1` have been tagged since.

The forces: allocation counts are deterministic and reproducible on any
machine, while timings depend on hardware, thermal state, runtime patch and
NativeAOT layout ([0007](0007-benchmark-families-are-separate-executables.md)).
The accepted primitive timings were measured once, on one machine, on .NET
10.0.10; every figure so far is on .NET 10, none on .NET 11. Hosted CI has no
stable hardware, and the [benchmark policy](../benchmarks.md) already says
timings should only be gated on stable self-hosted hardware or a deliberately
budgeted job. Treating timings as blocking while no stable machine exists
means either never releasing or silently ignoring the rule, which is what the
unresolved regression shows.

## Proposed decision

- Allocation targets block a release, as now
  ([0006](0006-success-paths-allocate-zero-bytes.md)).
- Timing results are advisory for a release. A timing regression with
  non-overlapping confidence intervals against its target or same-run control
  is recorded and investigated, and it blocks the change that caused it when
  that change is identified, but it does not by itself block publishing.
- Timing targets stay acceptance constraints for a change under review: a
  target is never relaxed and a baseline never replaced to accept a change.

If accepted, `AGENTS.md` and the release policy are amended in the same change
to say this; this record does not edit them.

## Consequences

- If accepted: the documents agree with how releases are actually made, and
  allocation remains a hard gate.
- Cost: a real timing regression can reach a release, caught only by
  investigation rather than by a gate.
- If rejected: a stable benchmark machine, or a scheduled budgeted job, must
  exist before the next release, and the twelve regressed controls must be
  resolved or explained first.

## Evidence

- The three quotations above, from the files as they stand on this branch.
- Accepted primitive timings: [benchmark baseline](../../benchmarks/baseline.md#run-metadata)
  (recorded 2026-08-09, Windows 11 x64, .NET 10.0.10 NativeAOT).
- Regression run: [consumer API performance](../consumer-performance.md),
  measured 2026-09-11, Windows 11 x64, AMD Ryzen 7 4800H, NativeAOT runtime
  .NET 10.0.11.
- Reasoned, not verified: that the regressions are layout or environment
  variance rather than code; no run has separated the two.

## Revisit when

The maintainer decides (Accept or reject this record), or a stable benchmark
host or scheduled benchmark job becomes available, which would make a timing
gate enforceable.
