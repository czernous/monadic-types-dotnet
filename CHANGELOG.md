# Changelog

Notable user-visible changes are recorded here. The project follows Semantic
Versioning as described in [the release policy](docs/releases.md).

## Unreleased

## [0.5.0-preview.1] - 2026-12-31

New members and one source break on .NET 11 are a minor change under the
pre-1.0 policy. Every public member of 0.4.0-preview.1 is still present.

When updating:

- On .NET 11, replace a pattern that matches a result or option against its own
  type (see Breaking).
- An HTTP client that validates problem responses strictly must accept the
  `severities` member, sent only when a validation issue is not an error.
- Do not pass a default `ValidationIssue` to `ValidationErrors`; it now throws.
- Alerts that counted custom 400-499 errors as failed spans no longer see them
  under `ErrorActivityStatusPolicy.Automatic`.

### Breaking

- On .NET 11 only, because `Result<T, E>` and `Option<T>` are now C# unions,
  a type pattern over one is checked against its cases: `r is Result<T, E> x`
  (matching a value against its own type) no longer compiles (CS8121), and
  `default(Result<T, E>) is null` compiles and is `true`. Property patterns,
  positional patterns and `Deconstruct` are unchanged, and nothing changes on
  .NET 10 (docs/adr/0016-union-cases-are-opt-in.md).

### Added

- `Error.IsFault` says whether an error is a serving-side fault (`Failure`,
  `Unexpected`, `Unavailable`, `Timeout`, `BadGateway`, `NotImplemented`, or a
  `Custom` error outside 400-499) rather than an outcome the caller can resolve,
  so a log level or alert can follow the same rule as the automatic span status,
  which now uses it.
- On .NET 11, `Result<T, E>` and `Option<T>` are C# unions of the case types
  `Ok<T>`/`Fail<E>` and `Some<T>`/`None`, in the opt-in namespace
  `MonadicTypes.Cases`. A `switch` over the cases is checked for exhaustiveness
  and allocates nothing; `default(Option<T>)` is `None`. No existing member
  changes meaning, and nothing changes on .NET 10; on .NET 11 the one source
  change is the self-type pattern described under Breaking
  (docs/adr/0016-union-cases-are-opt-in.md).
- An error and its catalog entry build each other: `error.ToCatalogEntry()`
  (refusing a private message, which a catalog would publish; pass a description
  instead) and `entry.ToError()`, so a code, its category and its description
  are written once; an entry whose status override differs from its
  category's own status is refused rather than turned into an error that
  renders with a different status. `ErrorCatalogMetadata.Merge` combines catalogs that overlap,
  keeping identical entries once and refusing two different entries for one
  code.
- Every delegate-taking operation has a caller-state overload, so a callback
  that needs an ambient value can stay `static` and allocate nothing: the whole
  of `MonadicTypes.Async` on every receiver, the `Effects` `Try*` family,
  `ToHttpResult`, `Result.Switch`, `Result.BiMap`, `Result.TapAsync`,
  `Option.Switch`, `Option.MapNullable`, `Option.MapNullableValue`,
  `Option.ToResult` and `BindWidened`. No existing call binds differently: each
  new overload takes one argument more than its delegate form.

### Fixed

- MT0002 no longer reports a projection whose payload is the other railway -
  `Result<Option<T>, E>` or `Option<Result<T, E>>` - and so no longer
  recommends a `Bind` that cannot flatten it, nor a `Result` nested in a
  `Result` with a different error type (or, for `MapError`, a different value
  type); nesting that `Bind` or `BindError` can flatten is reported as before
  (#25).
- `AddErrorCatalogOpenApi` describes the problem payload with hand-written JSON
  metadata instead of a source-generated context, whose output reflected over
  `ProblemDetails` (`Type.GetProperty`, `Type.GetConstructor`) and captured its
  options in a closure. The published OpenAPI document is unchanged.
- `ErrorActivityStatusPolicy.Automatic` no longer marks a span as an error for a
  custom error whose numeric type is an HTTP client status (400-499); the HTTP
  boundary answers those as the caller's outcome. Every other custom value is
  still marked.
- `ValidationErrors` refuses a default `ValidationIssue`, from its constructors
  and from a `Create` mapper, instead of failing later when the problem
  response reads its missing path or code.
- A validation problem now carries a `severities` member (per path, in order)
  whenever an issue is a warning or information, so non-blocking issues are no
  longer indistinguishable from errors. An all-error response is unchanged.
- `Option.Tap` no longer null-checks its callback, matching every other
  composition operator: `None.Tap(null)` returns `None`.
- `ProducesErrors` de-duplicates categories with a set over every possible
  `ErrorType` value. Its 32-bit mask would have treated a category numbered 32
  or above as a duplicate of the one 32 below it once the enum grew that far.
- `MT0002` also reports a nested railway built through the library's own
  extension operators: `Map` on a pending result, `MapAsync`, `MapTaskAsync`,
  and LINQ `Select`, looking through a `ValueTask` or `Task`. It suggests the
  matching bind (`Bind`, `BindAsync`, `BindTaskAsync`, `SelectMany`).
- The value-function generator documents the `Functions` class it emits, so a
  consumer that treats missing XML documentation as an error compiles clean.
- The value-function generator's pipeline compares values instead of symbols,
  so an edit that touches no attributed method reuses its previous output
  instead of regenerating every callable, and no longer keeps old compilations
  alive.
- The value-function generator reports `MTGEN003` for a requested name that is a
  C# keyword, such as `[GenerateValueFunction("class")]`. It previously emitted
  generated source that did not compile.

## [0.4.0-preview.1] - 2026-11-30

A new target framework and raised dependency floors are a minor change under
the pre-1.0 policy. No public member was added or removed: the generated API
reference lists the same 398 documented members as 0.3.0-preview.2.

### Added

- Every runtime package ships `net11.0` assemblies beside `net10.0`. On .NET 11,
  `MonadicTypes.NET.AspNetCore.OpenApi` depends on Microsoft.AspNetCore.OpenApi
  11.0.0 and Microsoft.OpenApi 3.11.1; 0.3.0-preview.2 failed there with
  `MissingMethodException` on `IOpenApiResponse.get_Content()`.
- Analyzer and generator packages carry builds for Roslyn 5.0 and Roslyn 5.12
  under `analyzers/dotnet/roslyn<version>/cs`. A .NET 10 SDK loads the Roslyn
  5.0 build and a .NET 11 SDK the Roslyn 5.12 build.

### Changed

- `net10.0` consumers of `MonadicTypes.NET.AspNetCore.OpenApi` now depend on
  Microsoft.AspNetCore.OpenApi 10.0.15 and Microsoft.OpenApi 2.13.1 (previously
  10.0.10 and 2.7.5). A direct application reference to an older
  Microsoft.AspNetCore.OpenApi becomes a NuGet downgrade error; `MTAPI001`
  now names the minimum version for each framework.
- The generated error-catalog responses, schemas and examples are identical on
  both frameworks and to 0.3.0-preview.2. ASP.NET Core 11 itself writes
  OpenAPI 3.2.0 by default, drops the server URL's trailing slash and orders
  tags differently.
- The repository builds with SDK 11.0.100 and the `11-recommended` analysis
  level, which reported no new findings. C# stays at 14.

## [0.3.0-preview.2] - 2026-09-12

### Added

- `ErrorTelemetryMessagePolicy` (`PublicOnly`, `Include`, `Omit`) and an
  `ErrorTelemetry.Record` overload that accepts it. The existing overload is
  unchanged in signature.

### Changed

- `ErrorTelemetry.Record` now writes the `error.message` activity tag only when
  `Error.IsMessagePublic` is true (`PublicOnly`, the default). Earlier versions
  wrote every diagnostic message, including private ones. Pass
  `ErrorTelemetryMessagePolicy.Include` to keep the previous behavior.
  Retained exception causes are still recorded as exception events.

## [0.3.0-preview.1] - 2026-09-12

These notes were curated before the 0.3 previews were tagged and cover
0.3.0-preview.1.

### Added

- Generated `ValueFunction` wrapper overloads for Option, list, and span traversal
  with natural consumer type inference (#19).
- Eager and caller-state `RequireSome` overloads that preserve existing failures
  and evaluate the stateful factory only for successful absence (#21).
- Caller-state `Result.Recover` and `Result.ValueOrElse` overloads complete the
  same measured failure-path closure escape identified during the #21 sweep.
- Explicit HTTP error-status overrides in problem responses, endpoint/controller
  metadata, and OpenAPI error catalogs. Core error categories and custom numeric
  identifiers retain their application meaning (#20, #22).
- Isolated NativeAOT consumer benchmarks and repository agent/workflow guidance.
- Framework-neutral `MonadicTypes.NET.Testing` assertions that do not pull in a
  test framework, plus allocation-free `Option.Tap` and binary `Option.Zip`.
- An opt-in `MonadicTypes.NET.Analyzers` rule that diagnoses ambiguous
  `Option<T> == null` and `!= null` comparisons (#24).
- The analyzer package also reports direct `Map`/`MapError` projections that
  create nested `Result` or `Option` values; intentional nesting can be
  suppressed.

### Fixed

- Invalid error categories cannot bypass endpoint validation through a
  deduplication-bit collision. Catalog responses deduplicate by HTTP status.
- CI includes deleted and moved inputs, manual dispatch runs full validation,
  and the required PR check includes all applicable validation jobs.
- CI and local builds use the same exact SDK, preventing floating SDK selection
  from invalidating implicit linker-package locks.
- Nullable Option projections can fold reference or value nulls into `None`
  through `MapNullable` and `MapNullableValue`; null-comparison guidance points
  to explicit presence APIs (#23, #24).
- Error categories listed in issue #22 are available as additive enum members;
  existing numeric values remain stable and exhaustive consumer switches should
  include a default branch for forward compatibility.
- Explicit HTTP identities are cached per status instead of eagerly materializing
  the entire 400-through-599 range; a NativeAOT smoke gate now bounds cold
  allocation while retaining allocation-equivalent steady responses.

### Compatibility

- Explicit generic traversal calls passing an untyped `default` may now be
  ambiguous; pass `default(MyCallable)` instead. Existing callable types remain
  supported. No implicit Option conversion or default error mapping was removed.

## [0.2.0-preview.2] - 2026-08-30

### Added

- Caller-state `ResultCombination.Map` and `Bind` overloads for two through six
  inputs, avoiding captured projection delegates.
- Caller-state and struct-callable `Option.Match` overloads.
- `ReadOnlySpan<T>.TraverseToArray` delegate, caller-state, and struct-callable
  overloads with the same one-array ownership contract as list traversal.
- Stateful `ValueAction<T,TAction>` wrappers and custom-code/cause overloads for
  `Error.IO` and `Error.System`.
- Test-only compatibility coverage for Vogen-generated value objects.
- A reflection-free documentation tool that derives the complete public API
  inventory from PE metadata and compiler XML, emits a canonical navigable
  reference and search manifest, and synchronizes package README inventories.
- Canonical compiler XML examples for core, optional-package, and
  generated-callable contracts, rendered as highlighted C# blocks in the
  generated API reference.
- Package and release gates that reject stale generated API reference and NuGet
  README output before publication.

### Fixed

- `Option<T>` and `Result<T,E>` equality and hashing now inspect only the active
  case. Empty Options and inactive Result fields no longer invoke generated
  value-object equality or hashing.
- OpenAPI error-catalog collision validation now uses direct packed metadata
  locations instead of repeatedly enumerating preceding entries.
- Larger error catalogs now validate with a bounded stack-backed hash table,
  retaining linear validation for small and collision-heavy catalogs.
- Repeated error categories in endpoint metadata are now emitted once, using a
  bounded bit mask instead of an O(n^2) scan.
- Generated documentation excludes compiler implementation types emitted for
  C# extension blocks, accessor stubs, enum backing fields, and generated record
  machinery, as well as nested types hidden by inaccessible containers, while
  retaining every authored public member.
- Generic XML references, inline-code punctuation, top-level nullable
  annotations, and repository-local Markdown fragments now render and validate
  correctly.
- XML examples use the standard `<example><code>` shape; generated Markdown
  independently emits `csharp` fences while IDE presentation remains controlled
  by each editor.
- Generated references now read and display exact NuGet package IDs, resolve
  assembly/XML pairs exclusively from each project's Release output, use one
  package-anchor policy across Markdown and manifests, and reject empty link
  targets.

### Changed

- `ValueFunction<TIn,TOut,TFunction>` is deeply readonly.
- Diagnostics pass nullable `Error` references by value rather than managed
  by-reference indirection.
- GitHub workflows use checkout v7, upload-artifact v7, and download-artifact v8.

### Performance

- Optimized two-result `Combine` to return the validated operand directly and
  prioritize the dominant success path, reducing the full NativeAOT benchmark
  from 4.0494 ns on the current toolchain to 1.6077 ns with 0 B allocated.

### Not Included

- Matchable case-wrapper hierarchies were rejected because positional
  deconstruction already supports allocation-free pattern matching with less
  API surface, generated code, and NativeAOT size.
- A library-owned XML-comment OpenAPI implementation was rejected. Complete
  projection remains an explicit third-party opt-in because silently adding
  reflection or maintaining a partial compatibility clone would weaken the
  reflection-free default.
- Built-in logging providers, severity mapping, and stack-specific telemetry
  adapters were rejected because disclosure and severity are application
  policies. The retained BCL diagnostics surface and public extension points do
  not require a logging or observability vendor dependency.
- Runtime dependencies on FluentValidation, Vogen, or other domain libraries
  were rejected. Generic conversion APIs and pinned compatibility tests retain
  interoperability without coupling shipping packages to their release cycles.
- Mutable pointer-backed Result state and cached widened errors were rejected
  because mutation, lifetime, retained-exception identity, and concurrency
  semantics conflict with immutable value composition. Widening remains lazy
  and occurs only on the active failure path.
- Eager validation of Result operands after the first failure was rejected
  because it would replace documented fail-fast semantics with a full scan and
  add branches to every successful composition. An uninitialized operand still
  throws when evaluation reaches it.
- Blanket `AggressiveInlining` annotations were rejected because they can
  increase NativeAOT code size or duplicate cold exception paths. Attributes
  are retained or added only where same-layout benchmarks and generated-code
  inspection demonstrate a benefit.
- A general-purpose usage-analyzer package was rejected because policy-driven
  diagnostics add build cost and false-positive risk. Only diagnostics that
  enforce precise package behavior are retained.
- Additional Option convenience operators, composition above arity six, and a
  broad Task/ValueTask side-effect overload matrix were deferred. They add API
  and NativeAOT code-size cost without a recurring measured use case; focused
  caller-state overloads can be added later when profiling proves a gap.
- Accumulating validation and framework-agnostic test helpers were deferred
  until real application use defines stable ownership and assertion semantics.
- Byte-for-byte comparison of rebuilt NativeAOT repository tools was rejected
  because compiler version, absolute paths, and platform linkers do not promise
  reproducible executables. CI instead compiles every changed tool from source
  and executes the relevant behavioral gates.

## [0.2.0-preview.1] - 2026-08-17

### Added

- `MonadicTypes.NET.Collections` with count-known list traversal and span
  sequencing, including delegate, caller-state, and struct-callable selectors.
- `MonadicTypes.NET.Linq` with opt-in `Select`, `SelectMany`, and Option `Where`
  extension members for fluent and query composition.
- Result combination and mapping overloads for two through six independent
  results.
- Result and Option positional deconstruction for allocation-free pattern
  matching.
- Reference- and value-nullable Option factories and boundary conversions.
- Fallible Option traversal, Result/Option transpose, flattening, and
  `RequireSome` composition.
- `MonadicTypes.NET.AspNetCore.OpenApi` with reflection-free error catalogs,
  status-scoped OpenAPI transformation, deterministic problem examples, and
  the `MTAPI001` XML-comment projection diagnostic.
- Minimal API and controller error-catalog metadata with immutable owned
  entries, defined-category validation, endpoint-wide duplicate-code rejection,
  and explicit domain error codes/descriptions.
- NativeAOT smoke applications for optional extensions and reflection-free
  OpenAPI package consumption.
- Isolated NativeAOT benchmarks for collections, LINQ, positional patterns,
  ASP.NET Core metadata, and structured-error equality/hashing.

### Changed

- Defined Error equality and hashing by category, numeric category, ordinal
  code/message, disclosure policy, and retained-cause identity instead of
  relying on private record storage.
- Documented the complete public API, pipeline composition, nullable and
  validation boundaries, telemetry/logging ownership, OpenAPI compatibility,
  package selection, and performance tradeoffs.
- Kept Microsoft's complete XML-comment projection as an explicit third-party
  opt-in; the default OpenAPI package remains reflection-free.
- Expanded package verification and package-consumer smoke tests to all ten
  packages, including the default NativeAOT and explicit XML-comment profiles.
- Expanded release-time Windows, Linux, and macOS NativeAOT validation to every
  smoke application and made every gate execute its published binary. The
  OpenAPI smoke additionally starts the trimmed app and generates a catalog
  document.

### Performance

- Retained `0 B` allocation for accepted Result, Option, composition, pattern,
  LINQ, metadata-read, equality, and hashing paths.
- Struct-callable collection traversal measured faster than an
  allocation-equivalent manual loop while owning only the required output
  array.
- Revalidated type-changing `Result.Map` at 2.737 ns and `0 B` against an
  unchanged 2.650 ns same-type control.
- Replaced incremental Error hash construction with fixed-arity scalar mixing,
  reducing the measured NativeAOT path from 58.70 ns to 44.90 ns with `0 B`.

### Tooling And Release Safety

- Enforced strict .NET 10/C# 14 style, analyzers, warnings-as-errors, trimming,
  and NativeAOT compatibility across the solution.
- Removed host-RID contamination from committed package lock files.
- Added a cross-platform C# lock verifier and isolated explicit RID and
  BenchmarkDotNet restores from portable shipping locks without an extra runner.
- Strengthened NativeAOT smoke execution to generate a real OpenAPI document and
  documented the application-owned source-generated JSON metadata requirement.
- Added `AddErrorCatalogOpenApi()` to register package-owned, source-generated
  `ProblemHttpResult` payload metadata without `AddProblemDetails()` services.
- Corrected Git-for-Windows package-smoke HTTPS argument handling.
- Made release tags precede registry publication and allowed safe retries of an
  incomplete release from the same immutable tagged revision.
- Replaced Bash repository helpers with separate checked-in NativeAOT commands
  for affected-project resolution, lock verification, package creation, and
  package consumption.
- Kept Git paths and lock/Nuspec data in pooled span-based parsers, bounded JSON
  nesting, and removed intermediate path and argument strings.
- Collapsed package creation and dual-profile package consumption into parallel
  single-host MSBuild traversals while requiring a unique package version rather
  than mutating the shared NuGet cache.
- Reduced the measured pack-plus-consume workflow from about 65.26 seconds to
  38.04 seconds for a changed package identity.

[Unreleased]: https://github.com/czernous/monadic-types-dotnet/compare/v0.5.0-preview.1...HEAD
[0.5.0-preview.1]: https://github.com/czernous/monadic-types-dotnet/compare/v0.4.0-preview.1...v0.5.0-preview.1
[0.4.0-preview.1]: https://github.com/czernous/monadic-types-dotnet/compare/v0.3.0-preview.2...v0.4.0-preview.1
[0.3.0-preview.2]: https://github.com/czernous/monadic-types-dotnet/compare/v0.3.0-preview.1...v0.3.0-preview.2
[0.3.0-preview.1]: https://github.com/czernous/monadic-types-dotnet/compare/v0.2.0-preview.2...v0.3.0-preview.1
[0.2.0-preview.2]: https://github.com/czernous/monadic-types-dotnet/compare/v0.2.0-preview.1...v0.2.0-preview.2
[0.2.0-preview.1]: https://github.com/czernous/monadic-types-dotnet/compare/v0.1.0-preview.1...v0.2.0-preview.1
