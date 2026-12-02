# Benchmark Policy

- Benchmarks run under NativeAOT with memory diagnostics.
- Inputs, delegates, meters, errors, and results are created in `GlobalSetup`.
- Construction is measured only by explicitly named construction benchmarks.
- Cold endpoint-registration APIs may allocate immutable owned metadata; their
  allocation-equivalent copy controls and request-path reads are measured
  separately.
- The accepted primitive regression job retains its original 100,000,000
  invocations, three warmups, and ten measurements so results remain directly
  comparable. Additive representation jobs target 250 ms and let
  BenchmarkDotNet adapt invocation counts to the host.
- Any managed allocation in an accepted success/composition path is a failure.
- A slower run does not replace the accepted baseline without repeat evidence.
- New methods receive an architectural target derived from an analogous accepted
  primitive before their first result can become a regression baseline.
- Architectural targets and stable regression baselines are recorded separately;
  passing a regression baseline alone does not prove that an implementation is fast.
- Allocation gates are absolute. A timing regression is statistically actionable
  when its confidence interval no longer overlaps the target or unchanged control;
  rerunning solely to obtain a favorable mean is not an acceptance strategy.
- NativeAOT size is verified separately by the smoke executable.
- Benchmark runners return a nonzero process exit code for critical validation,
  failed reports, or an empty report set; a generated restore/build failure must
  not be interpreted as a passing run.
- NativeAOT benchmarks are local or manually dispatched by default. Hosted CI
  should require tests and AOT smoke publication, and only gate timings on
  stable self-hosted hardware or a deliberately budgeted scheduled job.
- Benchmarks build for `net10.0` only. Every recorded figure was measured on
  .NET 10; none has yet been measured on .NET 11.

Results are recorded in [the benchmark baseline](../benchmarks/baseline.md) and,
for the consumer composition and HTTP families, in
[consumer API performance](consumer-performance.md).

Run the accepted primitive suite with:

```powershell
dotnet run -c Release --project benchmarks\MonadicTypes.Benchmarks -- --filter "*PrimitiveBenchmarks*"
```

Run additive composition benchmarks separately so new references cannot change
the NativeAOT code layout of the accepted primitive baseline:

```powershell
dotnet run -c Release --project benchmarks\MonadicTypes.Composition.Benchmarks
```

Run terminal `Switch` benchmarks in their isolated executable:

```powershell
dotnet run -c Release --project benchmarks\MonadicTypes.Switch.Benchmarks
```

Run collection, combination, and opt-in LINQ benchmarks separately:

```powershell
dotnet run -c Release --project benchmarks\MonadicTypes.Extensions.Benchmarks
```

Run positional-pattern benchmarks in their own executable:

```powershell
dotnet run -c Release --project benchmarks\MonadicTypes.Patterns.Benchmarks
```

Run ASP.NET Core error-catalog registration benchmarks separately:

```powershell
dotnet run -c Release --project benchmarks\MonadicTypes.AspNetCore.Benchmarks
```

Run structured-error equality and hashing benchmarks separately:

```powershell
dotnet run -c Release --project benchmarks\MonadicTypes.Errors.Benchmarks
```

Run consumer composition and explicit HTTP status benchmarks in their isolated
executable:

```powershell
dotnet run -c Release --project benchmarks\MonadicTypes.Consumer.Benchmarks
```

Cold HTTP identity allocation is enforced by a separate minimal NativeAOT smoke
executable so BenchmarkDotNet initialization cannot hide first-use cost:

```powershell
dotnet restore tests\MonadicTypes.AspNetCore.ColdAotSmoke -r win-x64 --force-evaluate -p:RestorePackagesWithLockFile=false -p:RestoreLockedMode=false -p:NuGetLockFilePath=$env:TEMP\monadic-types-cold.lock.json
dotnet publish tests\MonadicTypes.AspNetCore.ColdAotSmoke -c Release -r win-x64 --no-restore -o artifacts\aot\win-x64\MonadicTypes.AspNetCore.ColdAotSmoke
artifacts\aot\win-x64\MonadicTypes.AspNetCore.ColdAotSmoke\MonadicTypes.AspNetCore.ColdAotSmoke.exe
```

The first HTTP-specific identity may allocate at most 4 KiB beyond default
problem construction. Repeated explicit responses must allocate exactly the
same bytes as the default response.

Architectural targets for this family are established against controls in the
same executable: eager and caller-state `RequireSome` must allocate zero bytes
and are compared with caller-state `Bind` plus `ToResult` on both presence and
absence. Caller-state `Recover` and `ValueOrElse` must allocate zero bytes and
are compared with direct branch and captured-delegate controls on both Result
branches. Generated traversal is compared with the corresponding bare callable;
Option traversal must allocate zero bytes, while an eight-element `long` list or
span traversal may allocate only its owned output array. Explicit problem-detail
construction must allocate no more per response than the default response and
must not show a timing regression with non-overlapping confidence intervals
against that same-run control. Status metadata belongs in bounded reusable
storage; disclose its one-time initialization separately. Catalog construction
is a cold ownership operation and must retain allocation-equivalent copy/read
controls. New results do not replace the accepted primitive baseline.

New benchmark families use separate NativeAOT executables because adding methods
to an accepted executable can change native code layout and perturb unchanged
controls. Setup, delegates, and input construction remain in `GlobalSetup`.
Each BenchmarkDotNet host sets a restore-only MSBuild marker before creating its
toolchain. Generated and referenced projects then use project-local intermediate
locks, leaving shipping locks untouched without an additional runner process.
The marker is established before benchmark construction and is not part of any
measured operation.
