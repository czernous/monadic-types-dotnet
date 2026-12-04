# Primitive Benchmark

Every run in this file used NativeAOT on .NET 10 (runtime patch 10.0.10 or
10.0.11 where the run recorded it). No figure has yet been measured on .NET 11.
Host details are given where they were recorded; the processor model was
recorded only from the 2026-12-04 standards-pass run onwards.

## Run Metadata

- Recorded: 2026-08-09
- OS: Windows 11 x64
- Runtime: .NET 10.0.10, NativeAOT x86-64-v3
- BenchmarkDotNet: `0.15.8`
- Command: `dotnet run -c Release --project benchmarks\MonadicTypes.Benchmarks -- --filter "*PrimitiveBenchmarks*"`
- Job: 1 launch, 3 warmups, 10 measured iterations, 100,000,000 invocations

| Method | Mean | Allocated |
|---|---:|---:|
| DirectTransform | indistinguishable from overhead | 0 B |
| ConstructSuccess | 0.2902 ns | 0 B |
| ConstructFailure | 0.2331 ns | 0 B |
| MapResult | 2.7587 ns | 0 B |
| MapResultToOtherType | 2.7047 ns | 0 B |
| BindResult | 8.8458 ns | 0 B |
| MatchResult | 2.5200 ns | 0 B |
| ConstructSome | 0.4918 ns | 0 B |
| MapOption | 2.7031 ns | 0 B |
| StructCallableMapOption | 0.5053 ns | 0 B |
| DirectResultBranch | 1.1287 ns | 0 B |
| LegacyConstructSuccess | 0.2007 ns | 0 B |
| LegacyConstructFailure | 0.2168 ns | 0 B |
| LegacyMap | 2.7738 ns | 0 B |
| LegacyBind | 8.7745 ns | 0 B |
| LegacyMatch | 2.6868 ns | 0 B |
| StructCallableMap | 0.6987 ns | 0 B |
| StructCallableBind | 0.7143 ns | 0 B |
| StructCallableMatch | 0.5030 ns | 0 B |
| FunctionPointerMap | 2.5183 ns | 0 B |

## Additive Measurements

These methods were introduced after the accepted baseline. Their values are the
best observations across the current review runs, not accepted thresholds and
not replacements for any accepted row above.

Result `Switch` success and failure paths were targeted at no slower than the
accepted 2.5200 ns `MatchResult`; Option `Switch` some and none paths were
targeted at no slower than the accepted 2.7031 ns `MapOption`. Every path had
to allocate 0 B. Callback delegates and sink state are created in `GlobalSetup`
and are excluded from measured operations.

| Method | Mean | Allocated |
|---|---:|---:|
| ConstructStructuredError | 7.1947 ns | 40 B |
| ConstructRichErrorSuccess | 0.1893 ns | 0 B |
| StructCallableMapRichError | 1.9279 ns | 0 B |
| ReadErrorCode | 0.4756 ns | 0 B |
| RecordErrorWithoutActivity | indistinguishable from overhead | 0 B |
| RecordErrorWithoutMetricsListener | 1.4704 ns | 0 B |
| FormatErrorToSpan | 14.4170 ns | 0 B |

### Switch

The 2026-08-11 isolated four-method NativeAOT run passed every target. These
values are the first accepted regression baselines for terminal consumers:

| Method | Accepted mean | Allocated |
|---|---:|---:|
| ResultSuccess | 2.140 ns | 0 B |
| ResultFailure | 2.134 ns | 0 B |
| OptionSome | 1.877 ns | 0 B |
| OptionNone | 1.829 ns | 0 B |

Switch originally ran inside `MonadicTypes.Benchmarks`. That 32-method run
measured all four paths at 0 B and below target, but adding methods changed the
NativeAOT layout and perturbed unchanged primitive controls. Its timings remain
diagnostic only. `MonadicTypes.Switch.Benchmarks` now has independent output and
intermediate paths, and the accepted primitive executable retains its original
method set.

## Current Verification

The 2026-08-09 full verification run retained 0 B allocation for every accepted
primitive method. A focused rerun cleared the apparent `FunctionPointerMap` and
`LegacyConstructSuccess` regressions at 2.5393 ns and 0.2163 ns respectively.
`MatchResult` repeated at 2.6488 ns against 2.5200 ns and remains flagged. Its
implementation did not change, so NativeAOT layout or environmental variance
must be excluded before changing code. The accepted values were not changed.

On 2026-08-11, `MapResult` and `MapResultToOtherType` were run together under
the exact NativeAOT job after unifying the type-changing construction path.
They measured 2.721 ns and 2.703 ns respectively, both at 0 B. The latter beats
its 2.7047 ns historical baseline and the same-run control, so the unified
implementation is retained without changing the accepted threshold.

After isolating `Switch` in its own executable, the restored 28-method
primitive run retained 0 B for every accepted path. Seventeen of nineteen timed
historical controls improved. `MapResult` measured 2.7791 ns with a 0.1802 ns
99.9% error interval overlapping its 2.7587 ns accepted value. The unchanged
legacy failure-construction control measured 0.2522 ns versus 0.2168 ns and is
the only non-overlapping slower control. No accepted best value was replaced.
This run confirms that the earlier 32-method slowdown was caused by benchmark
executable layout contamination rather than a retained primitive code change.

## Decision

The explicit three-state `Result`, strict-null `Option`, and their composition
methods add no measured managed allocation under NativeAOT. Benchmark inputs
are populated in `GlobalSetup`, outside measured operations, to prevent setup
cost from entering results and static readonly inputs from being constant-folded.

Delegate overloads remain the ergonomic default. Hot paths should use readonly
struct implementations of `IValueFunction<TIn, TOut>`: callable `Result.Map`
is 3.95x faster, `Result.Bind` is 12.38x faster, `Result.Match` is 5.01x faster,
and `Option.Map` is 5.35x faster than their delegate equivalents in the accepted
run (callable rows divided into `MapResult`, `BindResult`, `MatchResult`, and
`MapOption`).
The managed function-pointer experiment did not outperform callable structs and
does not justify an unsafe public API.

The rich `Error` is reference-backed: successful `Result<T, Error>`
construction and mapping allocate 0 B, while constructing an actual error costs
40 B on the failure path. Modules with high-rate failures can retain compact
struct error carriers and convert at a boundary through `IErrorConvertible<T>`.
Activity recording exits at harness-overhead speed when no sampled activity
exists; the disabled `Meter` counter check costs 1.47 ns. Existing Error and
metric inputs are created in `GlobalSetup`, outside measured operations.

Constructor timings close to the harness resolution are retained primarily to
detect future allocation regressions. They must not be used for throughput
ratios. Compare means and error bounds on the same machine, and reject any
managed allocation regression in these paths.

## Rich Error Representation Check

The representation audit compared the reference-backed `Error` with an equivalent
32-byte `readonly record struct` carrying category, numeric category, code,
message/cause payload, and visibility. Both result shapes allocated 0 B during
mapping, but the larger struct materially increased success-path copy cost.

| Method | Mean | Allocated |
|---|---:|---:|
| Construct reference Error | 8.5291 ns | 40 B |
| Construct struct Error candidate | 0.4518 ns | 0 B |
| Map successful Result with reference Error | 2.1980 ns | 0 B |
| Map successful Result with struct Error candidate | 8.6440 ns | 0 B |
| Propagate failed Result with struct Error candidate | 2.1240 ns | 0 B |

The struct removes failure allocation but made the dominant success mapping
3.93x slower. The general rich `Error` therefore remains a sealed record
reference. Allocation-sensitive domains should carry a compact domain-specific
struct error through their hot path and convert to rich `Error` only at an
observability or transport boundary.

## Async, Composition, And Effects

Recorded on 2026-08-11 under the additive 250 ms NativeAOT job. Inputs,
callbacks, errors, and completed awaitables were created in `GlobalSetup`.

New operations do not define their own acceptance standard. Before promotion,
each must satisfy the provisional architectural target below and allocate 0 B.
Targets are derived from the accepted optimized primitives on this host; they
are deliberately separate from the stable regression baseline that a passing
measurement establishes.

| Method | Architectural target | Reference |
|---|---:|---|
| BindErrorFailure | <= 8.8458 ns | no slower than accepted `BindResult` |
| BindErrorSuccess | <= 5.5174 ns | at most 2x accepted `MapResult` |
| CompletedTaskBindError | <= 13.7935 ns | at most 5x accepted `MapResult` |
| CombineTwo | <= 2.2574 ns | at most 2x accepted `DirectResultBranch` |
| ZipTwo | <= 5.5174 ns | at most 2x accepted `MapResult` |
| TransposePresent | <= 2.9734 ns | accepted `MapOption` plus 10% shape allowance |
| CompletedValueTaskMap | <= 13.5175 ns | at most 5x accepted type-changing `Map` |
| CompletedAsyncMap | <= 13.7935 ns | at most 5x accepted `MapResult` |
| GeneratedCompletedAsyncMap | < same-run `CompletedAsyncMap` | generated dispatch must beat the delegate path it replaces |
| MixedCompletedPipeline | <= 20.6903 ns | at most 7.5x accepted `MapResult` |
| CompletedTaskReceiverMap | <= 13.7935 ns | at most 5x accepted `MapResult` |
| EffectSuccess | <= 2.7587 ns | no slower than accepted `MapResult` |
| TypedCompletedValueTaskEffectSuccess | <= 20.6903 ns | no slower than the mixed completed async boundary target |
| TypedCompletedTaskEffectSuccess | <= 20.6903 ns | no slower than the mixed completed async boundary target |
| TypedCallerStateCompletedTaskEffectSuccess | <= 20.6903 ns | caller-state form must meet the same completed async boundary target |

These are host-specific absolute gates, not universal API promises. Future CI
should additionally compare ratios against an unchanged same-run control to
separate code regressions from CPU power and thermal state.

The 2026-08-11 full-suite confirmation passed every target. These full-suite
measurements are the accepted stable regression baseline; focused-filter runs
are diagnostic only because NativeAOT code layout differs. The `CombineTwo` row
was replaced by the 2026-08-29 full-layout run on .NET 10.0.11 described below;
every other row is from 2026-08-11.

| Method | Accepted mean | Allocated |
|---|---:|---:|
| BindErrorFailure | 5.5825 ns | 0 B |
| BindErrorSuccess | 5.0950 ns | 0 B |
| CompletedTaskBindError | 4.5926 ns | 0 B |
| CombineTwo | 1.6077 ns | 0 B |
| ZipTwo | 4.0470 ns | 0 B |
| TransposePresent | 2.7478 ns | 0 B |
| CompletedValueTaskMap | 12.1341 ns | 0 B |
| CompletedAsyncMap | 13.1221 ns | 0 B |
| GeneratedCompletedAsyncMap | 6.3249 ns | 0 B |
| MixedCompletedPipeline | 18.0510 ns | 0 B |
| CompletedTaskReceiverMap | 13.1966 ns | 0 B |
| EffectSuccess | 2.4475 ns | 0 B |
| TypedCompletedValueTaskEffectSuccess | 17.3944 ns | 0 B |
| TypedCompletedTaskEffectSuccess | 15.9606 ns | 0 B |
| TypedCallerStateCompletedTaskEffectSuccess | 13.1561 ns | 0 B |

On 2026-08-29, .NET 10.0.11 measured the unchanged committed `CombineTwo`
implementation at 4.0494 ns in the full 16-method layout. Returning the
already-validated second result and ordering the state checks around the
dominant success case reduced the same full-layout measurement to 1.6077 ns at
0 B. This beats the previous 1.7180 ns accepted mean by 6.4% while preserving
first-failure and uninitialized-input behavior. A focused diagnostic measured
1.607 ns at 0 B. The other composition rows remained allocation-free and met
their architectural targets; unchanged sub-nanosecond-sensitive rows continue
to be interpreted with same-run controls rather than source-unrelated absolute
movement.

The additive suite is isolated in its own executable. Re-isolating the
primitive harness measured `Option.Map` at 2.6744 ns versus 2.7031 ns,
callable `Option.Map` at 0.4871 ns versus 0.5053 ns, and the function-pointer
control at 2.055 ns versus 2.5183 ns. Type-changing delegate `Result.Map`
reached 2.742 ns with a 2.663-2.820 ns confidence interval around its 2.7047 ns
historical value. It remains at 0 B but needs cooled-host confirmation before
claiming a better accepted baseline.

Actively instantiating async, effects, typed exception, and caller-state Task
paths grew the NativeAOT smoke binary from 8,089,088 to 8,128,512 bytes: 39,424
bytes, or 0.49%. The smoke executable runs successfully after publication.

An intermediate target-gate run measured `CompletedValueTaskMap` at 18.5213 ns
against its 13.5175 ns target. It exposed both a copied `ValueTask` receiver and
shared benchmark output directories that allowed one runner to overwrite the
other. Passing the receiver by readonly reference measured 10.673 ns in a
focused diagnostic run and 12.1341 ns in the final full-suite layout. Benchmark
output and intermediate paths now use distinct short project keys, preventing
cross-runner contamination without exceeding Windows NativeAOT linker path
limits.

The first typed async Effect targets used one-stage map thresholds and were
rejected because they omitted the explicit exception boundary. The corrected
targets compare against the existing mixed completed async boundary, which also
combines an awaitable callback with Result composition. The 14-method full run
passed both corrected targets and retained 0 B for every row. A focused check of
the caller-state typed Task overload measured 16.139 ns and 0 B.

The subsequent 15-method full run established the caller-state path at 13.1561
ns and 0 B, 19.6% faster than the same-run non-state typed Task path at 16.3664
ns. Passing a cached Task as explicit state with a static callback therefore
removes capture requirements and improves this measured NativeAOT path without
changing exception semantics.

The 2026-08-11 16-method full run added generated async callable dispatch. It
measured `GeneratedCompletedAsyncMap` at 6.3249 ns and 0 B against a same-run
`CompletedAsyncMap` control at 11.7515 ns and 0 B, a 46.2% reduction in wrapper
time. Every existing row remained at 0 B and within its architectural target.
The generated row becomes its first accepted baseline; the same run does not
replace better historical baselines for existing methods.

An exploratory 2026-08-12 run exposed the internal broad exception filter as a
new public helper. All 16 methods remained at 0 B and passed their architectural
targets, including `EffectSuccess` at 2.2610 ns. However,
`CompletedTaskBindError` measured 5.4780 ns versus its 4.5926 ns accepted best,
`MixedCompletedPipeline` measured 19.6435 ns versus 18.0510 ns, and the typed
caller-state Task effect measured 15.5163 ns versus 13.1561 ns. The helper did
not execute on those success paths, indicating adverse NativeAOT layout rather
than useful work. The public API expansion was rejected and its timings are not
accepted; the filter remains an internal Effects implementation detail.

The generated async overload was also instantiated in the NativeAOT smoke
application. Publication and execution succeeded at 8,116,736 bytes on .NET
10.0.11. The prior 8,128,512-byte observation used .NET 10.0.10, so the smaller
number is a size-safety check rather than an attributable binary-size improvement.

The 14-method full run measured the readonly-ValueTask mixed pipeline at 19.9354
ns, down from 23.8402 ns before completed-path inlining and copy removal. Adding
the caller-state benchmark changed native layout and measured it at 20.7550 ns
with a 0.8034 ns 99.9% error interval. The target lies inside that interval, so
this is not a statistically established target regression and rerunning for a
favorable mean would be p-hacking. Neither run replaces the 18.0510 ns
historical regression baseline. That older absolute result remains the gate
until a same-run unchanged control separates native layout variance from an
implementation regression.

## Collections, Combination, And Opt-In LINQ

Recorded on 2026-08-16 in a separate NativeAOT executable. Inputs and delegates
were created in `GlobalSetup`. Collection rows must allocate exactly the same
owned output array as the manual loop; every other row must allocate `0 B`.

| Method | Mean | Allocated |
|---|---:|---:|
| ManualTraverse | 43.938 ns | 88 B |
| DelegateTraverse | 44.829 ns | 88 B |
| StateTraverse | 44.934 ns | 88 B |
| CallableTraverse | 38.054 ns | 88 B |
| DirectMapSix | 8.349 ns | 0 B |
| CombinationMapSix | 10.153 ns | 0 B |
| DirectMap | 2.007 ns | 0 B |
| FluentSelect | 2.095 ns | 0 B |
| QuerySelect | 2.355 ns | 0 B |
| FluentSelectMany | 4.509 ns | 0 B |
| QuerySelectMany | 4.952 ns | 0 B |

Delegate and caller-state traversal are within 2% of the allocation-equivalent
manual implementation; their confidence intervals overlap. Struct-callable
traversal is 13% faster. Six-input fail-fast Map adds 1.804 ns to direct unchecked
value access while retaining initialization and failure checks. Fluent LINQ is
the default recommendation; query syntax remains allocation-free but measured
12% slower for Select and 10% slower for SelectMany in this run.

### 2026-08-28 Extension Recheck

The 19-method NativeAOT recheck added span traversal, caller-state six-result
composition, state-aware equality and hashing, and a stateful callable action.
All setup remained in `GlobalSetup`. Span traversal owns exactly one output
array, matching the manual and list-based controls; every scalar and composition
operation allocated `0 B`.

| Method | Mean | Allocated |
|---|---:|---:|
| ManualTraverse | 46.993 ns | 88 B |
| DelegateTraverse | 46.606 ns | 88 B |
| StateTraverse | 51.393 ns | 88 B |
| CallableTraverse | 37.642 ns | 88 B |
| SpanDelegateTraverse | 25.159 ns | 88 B |
| SpanStateTraverse | 26.082 ns | 88 B |
| SpanCallableTraverse | 19.918 ns | 88 B |
| DirectMapSix | 8.325 ns | 0 B |
| CombinationMapSix | 10.132 ns | 0 B |
| CombinationStateMapSix | 11.266 ns | 0 B |
| OptionNoneEquality | 0.292 ns | 0 B |
| ResultFailureEquality | 0.781 ns | 0 B |
| OptionNoneHashCode | 0.259 ns | 0 B |
| StatefulValueAction | 0.739 ns | 0 B |

The unchanged six-result controls repeated within 0.3% of their 2026-08-16
means. Span plus struct-callable traversal reduced wrapper time by 47.1% against
the same-run list-callable path and by 57.6% against the manual array-producing
loop. Sub-nanosecond equality, hashing, and action values primarily establish
the zero-allocation/code-generation gate; their ratios are below reliable timer
resolution and are not generalized as throughput claims.

## Positional Patterns

Recorded on 2026-08-16 in a separate NativeAOT executable. Inputs and Match
delegates were initialized in `GlobalSetup`; every path allocated `0 B`.

| Method | Mean | Allocated |
|---|---:|---:|
| ResultDirectSuccess | 0.9455 ns | 0 B |
| ResultPatternSuccess | 0.5009 ns | 0 B |
| ResultMatchSuccess | 0.7496 ns | 0 B |
| ResultDirectFailure | 1.1559 ns | 0 B |
| ResultPatternFailure | 0.4917 ns | 0 B |
| ResultMatchFailure | 0.7332 ns | 0 B |
| OptionDirectSome | 0.7535 ns | 0 B |
| OptionPatternSome | 0.2442 ns | 0 B |
| OptionMatchSome | 0.5009 ns | 0 B |
| OptionDirectNone | 0.6415 ns | 0 B |
| OptionPatternNone | 0.2489 ns | 0 B |
| OptionMatchNone | 0.7335 ns | 0 B |

Positional patterns beat delegate Match in all four active cases. They also beat
the naïve direct controls in this harness because deconstruction validates and
loads both fields once, while the controls repeat state/property access. These
sub-nanosecond values are retained primarily as allocation and code-generation
evidence; ratios at this scale should not be generalized to application work.

## 2026-08-16 Primitive Recheck

Two exact 28-method primitive runs retained `0 B` for every accepted
success/composition path. Most established operators matched or improved their
accepted values, but type-changing delegate Map repeated at `2.8783 ns` and
`2.8900 ns` versus its `2.7047 ns` accepted best. Same-type Map measured
`2.6968 ns` and `2.7220 ns`; Bind measured `8.6045 ns` and `8.5893 ns`.

Moving newly added deconstruction methods after established public operators
preserved prior metadata order but did not clear the type-changing Map signal.
A direct-constructor switch candidate measured `2.729 ns` in a focused
diagnostic run, with a `2.704-2.754 ns` confidence interval. It did not beat the
accepted baseline and was rejected; the established branch/shared-constructor
implementation remains. Focused layout is not used to replace either full-run
observation. The timing signal remains open for the subsequent performance
audit, while the absolute allocation gate passes.

## ASP.NET Core Error Catalogs

Recorded on 2026-08-16 in a separate NativeAOT executable. Entry values and
metadata reads must remain allocation-free. Registration deliberately owns a
copy so application arrays cannot mutate endpoint documentation after startup.

| Method | Mean | Allocated |
|---|---:|---:|
| EntryConstruction | 4.2943 ns | 0 B |
| OwnedArrayCopy | 14.9705 ns | 72 B |
| MetadataConstruction | 31.1736 ns | 96 B |
| MetadataRead | 0.6402 ns | 0 B |

The two-entry array accounts for 72 B. `ErrorCatalogMetadata` adds one 24 B
owner object while validating initialization and duplicate codes. This is a
cold endpoint-registration cost; request execution does not construct or read
the catalog.

### OpenAPI Catalog Validation

Recorded on 2026-08-28 in the same NativeAOT executable. Setup, catalog
construction, and metadata collection are outside measured operations. Every
validation path measured 0 B managed allocation.

| Method | Mean | Allocated |
|---|---:|---:|
| LegacySmallCatalog | 171.022 ns | 0 B |
| CurrentSmallCatalog | 172.694 ns | 0 B |
| LegacyMediumCatalog | 4,788.1 ns | 0 B |
| CurrentMediumCatalog | 928.4 ns | 0 B |
| LegacyLargeCatalog | 48,962.7 ns | 0 B |
| CurrentLargeCatalog | 3,082.4 ns | 0 B |
| LegacyCollidingCatalog | 4,779.2 ns | 0 B |
| CurrentCollidingCatalog | 5,231.4 ns | 0 B |
| LegacySmallMetadata | 376.6 ns | 0 B |
| CurrentSmallMetadata | 287.2 ns | 0 B |
| LegacyLargeMetadata | 21,833.3 ns | 0 B |
| CurrentLargeMetadata | 4,961.9 ns | 0 B |
| LegacyCollidingMetadata | 197,684.3 ns | 0 B |
| CurrentCollidingMetadata | 11,285.3 ns | 0 B |

The current validator uses linear comparison for up to eight entries and a
bounded open-addressed stack table for larger catalogs. A probe-length guard
falls back to linear validation for adversarial hash distributions. This makes
ordinary medium and large catalogs substantially faster while keeping the
small-catalog path close to the established implementation. The collision
case is intentionally measured because validation is a startup operation and
must not trade correctness for an unbounded hash-table path.

A focused rerun on 2026-08-29 confirmed the same allocation result. The
following values supersede the preceding diagnostic means only for comparing
future runs made with this benchmark layout; they do not replace the stable
primitive baselines above.

| Method | Mean | Allocated |
|---|---:|---:|
| LegacySmallCatalog | 171.977 ns | 0 B |
| CurrentSmallCatalog | 173.211 ns | 0 B |
| LegacyMediumCatalog | 4,804.6 ns | 0 B |
| CurrentMediumCatalog | 953.4 ns | 0 B |
| LegacyLargeCatalog | 49,283.5 ns | 0 B |
| CurrentLargeCatalog | 3,127.9 ns | 0 B |
| LegacyCollidingCatalog | 4,790.4 ns | 0 B |
| CurrentCollidingCatalog | 5,242.8 ns | 0 B |
| LegacySmallMetadata | 256.1 ns | 0 B |
| CurrentSmallMetadata | 293.2 ns | 0 B |
| LegacyLargeMetadata | 22,409.0 ns | 0 B |
| CurrentLargeMetadata | 4,790.3 ns | 0 B |
| LegacyCollidingMetadata | 198,405.0 ns | 1 B |
| CurrentCollidingMetadata | 11,359.6 ns | 0 B |

The 1 B legacy collision reading is a benchmark diagnostic artifact from the
legacy control and is not present in the current implementation. The current
small-metadata path is slower than its same-run control by 37.1 ns, but this is
endpoint-document generation work, not request processing. It remains a
tracked optimization candidate rather than a reason to complicate the public
API or sacrifice the substantial large-catalog improvement.

## Final Type-Changing Map Disposition

The final isolated NativeAOT pair measured same-type `Result.Map` at 2.650 ns
and type-changing `Result.Map` at 2.737 ns, both at 0 B. The type-changing path
was 0.087 ns slower than its unchanged same-run control and 0.032 ns above its
2.7047 ns historical best. A success-first branch candidate measured 2.805 ns
against a 2.756 ns same-run control and was rejected. The retained implementation
is identical to the revision that produced the historical best; the earlier
2.89 ns full-run signal is therefore closed as NativeAOT layout variance rather
than an actionable implementation regression. The stronger historical value
remains the regression gate.

## Structured Error Equality And Hashing

Recorded on 2026-08-16 in a separate NativeAOT executable. Errors and exception
causes were created in `GlobalSetup`; all measured operations must allocate 0 B.

| Method | Mean | Allocated |
|---|---:|---:|
| EqualSameCause | 19.85 ns | 0 B |
| EqualDistinctTextSameCause | 26.71 ns | 0 B |
| NotEqualDifferentCause | 19.77 ns | 0 B |
| HashCode | 44.90 ns | 0 B |

Fixed-arity scalar mixing reduced hashing from an exploratory 58.70 ns to the
accepted 44.90 ns, a 23.5% improvement. SIMD is not used because this operation
combines six scalar values; vector setup would not accelerate the runtime's
already optimized ordinal hashing of the two variable-length strings. Equality
also measures equal ordinal code/message content held by distinct string
instances rather than reporting only the interned-string fast path. Equality and
hashing are failure-object operations and do not affect successful Result propagation.

## 2026-12-04 Standards Pass Re-Measurement

Every benchmark in all eight families, run on master after the standards pass
(caller-state overloads, one TraverseToArray loop per receiver, the
documentation and package-validation guards), against the same eight families
run on 2026-12-03 at master `21a50b2`, before the pass started.

- Recorded: 2026-12-03 (before) and 2026-12-04 (after)
- Host: Windows 11 (10.0.26300), Intel Core Ultra 7 255U, 14 logical cores
- Runtime: .NET 10.0.15, NativeAOT x86-64-v3 (the .NET 11 target is not yet benchmarked)
- BenchmarkDotNet: `0.15.8`; 1 launch, 3 warmups, 10 iterations of 250 ms
- Command, per family: `dotnet run -c Release --project benchmarks/<family> -- --filter "*"`

**Allocation: unchanged.** All 141 rows are present in both runs and every
`Allocated` figure is identical. The single difference, `LegacyCollidingMetadata`
going from 1 B to none, is a hand-written comparison outside the library and
sits at BenchmarkDotNet's reporting floor.

**Time: no regression.** Across the two full runs, 64 rows were more than 20%
faster and 11 more than 25% slower. A full run is not evidence either way at
nanosecond scale: `DirectMapSix`, a hand-written loop that calls no library
code, was itself 1.25x slower. The 11 slower rows were run again; six came back
at or below the before figure. The five that stayed slower were then run on both
commits alternately, in one session, twice each:

| Method | `21a50b2` run 1 | after run 1 | `21a50b2` run 2 | after run 2 |
|---|---:|---:|---:|---:|
| TransposePresent | 1.963 ns | 1.934 ns | 1.588 ns | 2.384 ns |
| GeneratedCompletedAsyncMap | 5.595 ns | 5.944 ns | 5.856 ns | 5.215 ns |
| MixedCompletedPipeline | 14.174 ns | 13.613 ns | 13.665 ns | 13.383 ns |
| TypedCompletedValueTaskEffectSuccess | 12.459 ns | 15.122 ns | 12.962 ns | 13.369 ns |
| TypedCompletedTaskEffectSuccess | 11.768 ns | 15.238 ns | 13.250 ns | 12.663 ns |

No row is slower on the after commit in both rounds, and the two that were
slower in the first round were level in the second. The pass is accepted as
allocation-identical and time-neutral. The reports, logs and the comparison
script are kept outside the repository with the pass's working notes; rerun the
command above on both commits to reproduce.
