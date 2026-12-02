# 0006. Success and composition paths allocate zero bytes

- Status: Accepted
- Date: 2026-08-10

## Context

A result type sits on every call in an application that adopts it. A few
bytes per `Map` or `Bind` become garbage-collection pressure across a whole
request path, and allocation regressions are easy to introduce silently (a
captured lambda, a boxed struct, a copied receiver). Timings are noisy across
machines; allocation counts are stable and reproducible. A target set after
seeing a result also tends to be fitted to it.

## Decision

- Accepted success and composition paths allocate 0 B. Any managed allocation
  on such a path is a failure, not a trade-off.
- A new operation receives an architectural target, derived from an analogous
  accepted primitive, before its first result can become a regression
  baseline. Targets and regression baselines are recorded separately; passing a
  baseline alone does not show an implementation is fast.
- Targets are acceptance constraints: a failed candidate is recorded and
  investigated; a target is never relaxed and a baseline never replaced to
  accept a change.
- Cold paths are named as such and measured separately (endpoint registration
  may allocate owned metadata; the first HTTP-specific identity may allocate at
  most 4 KiB).

## Consequences

- Allocation gates are absolute and can be checked on any machine.
- Some designs are closed, for example adding a field to `Result` or `Option`,
  or an API that needs a closure without a caller-state form
  ([0004](0004-delegate-taking-operations-offer-caller-state-overloads.md)).
- Every new operation costs a benchmark and a recorded target before it is
  accepted.
- Owning an output array (collection traversal) is a separate, disclosed
  allocation, not an exception to the rule.

## Evidence

- [Benchmark policy](../benchmarks.md) (allocation and target rules, cold
  identity limit).
- `AGENTS.md` → Code conventions and Evidence.
- [Primitive benchmark](../../benchmarks/baseline.md#primitive-benchmark):
  every accepted row 0 B, measured 2026-08-09 under NativeAOT on .NET 10.0.10.
  Construction is measured only by named construction benchmarks, and is not
  a composition path: `ConstructStructuredError` records 40 B.
- [Consumer API performance](../consumer-performance.md#cold-http-initialization):
  a status-table candidate that allocated 27,352 B on first use was rejected;
  the accepted adapter's one-time cost is 1,784 B.
- The allocation rule is present from commit 360ad44; the architectural target
  rule from 825fb38 (2026-08-11).

## Revisit when

A path is proposed whose purpose is to own an allocation (in which case it is
classified as cold or owning, not exempted), or the union-type redesign
([0003](0003-runtime-packages-multi-target-with-csharp-14-pinned.md)) changes
the representation the targets were derived from. Whether timing targets also
block a release is open: see [0013](0013-timing-results-are-advisory-for-a-release.md).
