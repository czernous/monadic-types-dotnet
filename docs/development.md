# Development Policy

## Toolchain

`global.json` pins .NET SDK 11.0.100 without roll-forward. All workflows install
that version from `global.json`. SDK patches can change implicit linker package
versions, so floating SDK selection can invalidate otherwise unchanged lockfiles.
C# 14 is explicit rather than inherited from whichever SDK is installed: runtime
packages target `net10.0` and `net11.0` from the same sources, and C# 15 is not
supported on `net10.0`.

Runtime packages and every test suite except the tooling tests build for both
target frameworks (`MonadicTypesTargetFrameworks` in `Directory.Build.props`).
Tooling, benchmarks and the NativeAOT smoke applications stay on `net10.0`.
Running the `net10.0` tests needs the .NET 10 shared runtimes, including
ASP.NET Core, beside the pinned SDK; CI installs the latest .NET 10 SDK for
them. Package consumption is validated on both frameworks: `mt-test-packages`
runs the `net10.0` executable and `eng/TestPackages.proj` runs the `net11.0`
one.

Analyzers and generators are `netstandard2.0` and are built against two Roslyn
versions; see [compatibility](compatibility.md). The `.Roslyn5.0` projects
under `src` compile their sibling's sources and are packed by that sibling;
they are not packages and the documentation tool skips them.

Update the SDK and its affected portable lockfiles together. After changing
`global.json`, restore with `--force-evaluate -p:RestoreLockedMode=false`, inspect
the dependency changes, and verify a fresh `--locked-mode` restore. Keep CI
locked restores enabled; do not regenerate locks during validation.

Pull requests validate affected projects, including deletions and both sides of
renames. The required `Pull request validation` check aggregates build/test,
dependency review, and applicable native-tooling, NativeAOT, package, and
documentation jobs. The NativeAOT smoke applications publish and run on Windows
and Linux for a pull request whenever one of them is in the affected closure, so
an AOT or trimming regression fails before merge rather than on `master`. Manual
CI dispatch validates all tracked inputs and runs package consumption and
NativeAOT checks, providing a full-validation path.

Every `uses:` in `.github/workflows` names a full commit SHA followed by the
release it is (`# v7.0.1`); Dependabot updates both together. A workflow's
top-level `permissions:` holds read scopes only, and each job that writes grants
that scope itself. `eng/workflow-hygiene.sh` checks both, and
`eng/guardrails.test.sh` proves it rejects a tag, a branch, an abbreviated SHA, a
missing or major-only comment, and a workflow-level write grant.

Restore, compile, and test from the repository root:

```powershell
eng\tools\win-x64\mt-verify-locks.exe
dotnet restore MonadicTypes.slnx
dotnet build MonadicTypes.slnx -c Release --no-restore
eng\tools\win-x64\mt-docs.exe verify .
dotnet test --solution MonadicTypes.slnx -c Release --no-build --no-restore
```

Verify the NativeAOT integration boundary on Windows:

```powershell
dotnet restore tests\MonadicTypes.AotSmoke\MonadicTypes.AotSmoke.csproj `
  -r win-x64 --force-evaluate `
  -p:RestorePackagesWithLockFile=false `
  -p:RestoreLockedMode=false `
  -p:NuGetLockFilePath="$env:TEMP\monadic-types-win-x64.lock.json"
dotnet publish tests\MonadicTypes.AotSmoke\MonadicTypes.AotSmoke.csproj `
  -c Release -r win-x64 --no-restore
```

Explicit RID restores disable lock-file writing with global MSBuild properties,
so every project in the restore graph receives the policy and cannot add
host-specific targets to committed portable locks. The
`mt-verify-locks` tool parses every shipping lock before CI and release restores.
Use the appropriate runtime identifier and temporary path for AOT restores.

Ordinary development executes the checked-in NativeAOT tools without SDK
startup or script compilation. Workflows never run them: CI and the release build
each tool they need from source with `eng/build-tools.sh <tool>` and run
`dotnet artifacts/tools/<tool>/<tool>.dll`. A committed binary cannot be reviewed
in a diff, and the affected-project resolver decides what a pull request builds
while the packer produces what a release attests, so neither may come from an
opaque file the branch carries. A tooling-source change incrementally rebuilds
only its affected command on `win-x64` and `linux-x64`; changing
`eng/NativeTool.props` rebuilds all five commands for both supported tooling
hosts. NativeAOT requires each binary to be linked on its target operating
system, so Windows and Docker produce the committed Windows and Linux artifacts.
The source remains portable, but macOS tooling binaries and CI validation are
deferred until the project has a macOS maintainer.

NativeAOT output is not byte-reproducible across build hosts. CI therefore does
not compare locally produced executables byte for byte. It compiles every
affected command with NativeAOT for Windows and Linux, runs the tooling unit
tests, and runs the source-built commands in the affected-project, lock, package,
and package-consumption jobs. Regenerate the committed executable whenever its
source changes so local runs match CI; nothing checks that it was regenerated.

The five commands have deliberately separate binaries:

- `mt-affected` consumes NUL-delimited Git paths, resolves the reverse project
  graph, and writes optional CI outputs without materializing changed paths as
  managed strings.
- `mt-docs` reads public PE metadata and compiler XML without loading package
  assemblies, then verifies deterministic API reference and navigation output.
- `mt-verify-locks` validates shipping lockfiles discovered from the solution
  with pooled UTF-8 parsing and a bounded JSON reader.
- `mt-pack` performs one parallel MSBuild traversal and validates package
  contents with span-based SemVer and Nuspec parsing.
- `mt-test-packages` uses one MSBuild host for parallel default NativeAOT and
  XML-comment opt-in configurations. It requires a unique SemVer that is absent
  from the NuGet global package cache, preventing stale package validation
  without mutating shared cache state or discarding third-party dependencies.

Changes to `eng/Pack.proj` or `eng/TestPackages.proj` rerun package validation
but do not relink an unchanged native executable. See
[tooling performance](tooling-performance.md) for the accepted measurements and
comparison limits.

Build one command for the current host with:

```powershell
dotnet publish eng\MonadicTypes.AffectedProjects.Tool\MonadicTypes.AffectedProjects.Tool.csproj `
  -c Release -r win-x64 -o eng\tools\win-x64
```

The same project accepts `linux-x64` when run on Linux. Replace the project path
to rebuild `mt-docs`, `mt-pack`, `mt-test-packages`, or `mt-verify-locks`.

## Mutation Testing

Mutation testing checks whether tests assert behaviour rather than merely execute
it. Stryker.NET, pinned in `.config/dotnet-tools.json`, changes the library (an
operator, a condition, a removed statement) and expects a test to fail. A
surviving mutant is a missing assertion; a `NoCoverage` mutant is code no test
reaches.

It is manual and on demand, never a pull request gate. Run it when adding or
changing tests for a package, scoped to the file you changed:

```bash
eng/run-mutation-tests.sh MonadicTypes -m "**/Option.cs"
```

Always use the script. It runs Stryker from the package's test project, because
started from the repository root Stryker finds `MonadicTypes.slnx`, switches to
solution mode and ignores the requested scope. Reports land in
`tests/<package>.Tests/StrykerOutput/` (git-ignored). Read the statuses of the
mutants in the file you changed in the JSON report, not the headline score, and
kill a survivor with a real assertion; never by excluding the mutation.

## Formatting

EditorConfig is authoritative for Rider, Visual Studio, the .NET CLI, and other
compatible editors. Files use LF endings on every platform; `.gitattributes`
prevents local Git settings from rewriting them.

Apply and verify deterministic whitespace formatting with:

```powershell
dotnet format whitespace MonadicTypes.slnx --no-restore
dotnet format whitespace MonadicTypes.slnx --verify-no-changes --no-restore
```

Semantic and style diagnostics are enforced by `dotnet build`. A complete
`dotnet format` analyzer pass is not the gate because design-time formatting does
not execute the source-generator attribute injection used by consumer tests.

## Analysis Layers

Every project enables:

- nullable reference analysis;
- the .NET SDK's pinned `11-recommended` analyzer profile;
- build-time IDE style diagnostics;
- MIT-licensed Meziantou correctness, security, and usage diagnostics;
- deterministic builds and NuGet vulnerability auditing; and
- warnings as errors.

Shipping projects under `src` additionally use Microsoft's MIT-licensed banned
API analyzer. `BannedSymbols.txt` rejects reflection, runtime assembly loading,
dynamic dispatch, expression-tree compilation, and runtime code generation.
Tests may use those facilities when they are necessary to construct a test
harness; they do not enter runtime packages.

Analyzer packages are private build assets. They do not flow to consumers or
increase runtime or NativeAOT binary size. SonarAnalyzer.CSharp is intentionally
not referenced because its current source-available license does not fit this
repository's commercial and AI-assisted use requirements.

## Rule Exceptions

Exceptions belong in the narrowest applicable EditorConfig path and require a
comment explaining the semantic, test, generator, or benchmark constraint. The
current exceptions preserve:

- conventional C# FP names such as `Option`, `Error`, and `Result<T, E>`,
  including the unprefixed `E` type parameter;
- static generic construction APIs such as `Option<T>.Some` and
  `Result<T, E>.Ok`, and non-generic factories that share their generic type's
  name in a differently named file;
- underscore-separated behavioral test names, co-located test fixtures, and no
  `ConfigureAwait(false)` requirement in tests;
- tests that deliberately exercise a public interface or a framework fallback;
- fluent consumption of each `ValueTask` once in async tests and the NativeAOT
  smoke program, and synchronous consumption of known-completed `ValueTask`
  instances in isolated benchmarks;
- BenchmarkDotNet-owned benchmark lifecycles and legacy control factories; and
- the global-namespace generated-callable host required by top-level statements
  in the NativeAOT smoke program.

Do not suppress a diagnostic repository-wide merely to make a build pass. Fix
the finding unless the rule conflicts with a documented public contract,
correctness property, generated-code boundary, or measured hot-path requirement.
