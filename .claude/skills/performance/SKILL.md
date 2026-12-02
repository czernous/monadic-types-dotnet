---
name: performance
description: Use when writing or reviewing code on a success or composition path in MonadicTypes.NET, adding a benchmark, or making or checking any performance or allocation claim. Encodes the 0 B success-path contract, architectural targets, the benchmark families, and the evidence every claim must carry.
---

# Performance

Performance is part of the contract, and it is measured, not asserted. Policy: `docs/benchmarks.md`. Accepted
numbers: `benchmarks/baseline.md`.

## The contract
- **Accepted success and composition paths allocate 0 B.** Any managed allocation there is a failure, and
  allocation gates are absolute.
- **A new operation gets an architectural target** derived from an analogous accepted primitive *before* its
  first measurement can become a baseline. Passing a baseline you just set proves nothing.
- **Targets are acceptance constraints.** A candidate that misses one is recorded with its numbers and
  investigated. Never relax a target, and never replace a baseline with a slower run to make a change pass.
- **Disclose separately**: cold initialization, owned-output allocations (a returned array is not a per-element
  callback allocation), failure-path allocations, and platforms not measured.

## Writing for it
- `static` lambdas; caller-state overloads instead of closures; spans over intermediate arrays; exact-size
  outputs; no LINQ, boxing or interface dispatch on a hot path.
- Keep the wrappers small. Every operator copies its value, so a field added to `Result` or `Option` costs
  every call.
- No work on the branch not taken: a failure callback never runs on success, and the reverse.
- Do not micro-optimize cold paths (endpoint registration, document generation). Measure before deciding a path
  is hot.

## Measuring
- Benchmarks run under NativeAOT with the memory diagnoser, in **separate executables per family** (primitive,
  composition, switch, extensions, patterns, errors, ASP.NET Core, consumer) so one family's references cannot
  change another's code layout. Commands: `docs/benchmarks.md`. Never add a new benchmark to the primitive
  project.
- Setup (inputs, delegates, tasks, errors) happens in `GlobalSetup`, never inside the measured method.
- Report allocations first: counts are stable, timings are noisy. A timing difference is actionable only when
  confidence intervals do not overlap the target or an unchanged control. Rerunning to get a better mean is not
  evidence.
- No benchmark tool or runtime available: say the claim is unverified. Do not substitute a stopwatch and
  report it as a result.

## Evidence on every claim
Every number written anywhere (README, package README, XML remarks, pull request) is labelled:
- **measured**: runtime and version, OS, CPU if known, date, and where the run is recorded
  (`benchmarks/baseline.md` section or `docs/consumer-performance.md`);
- **cited**: a source someone else can open;
- **reasoned**: the argument, marked as such.

A figure measured on one runtime is not a claim about another. Say which framework it was measured on.
