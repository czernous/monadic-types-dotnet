# 0010. Workflows build repository tools from source

- Status: Accepted
- Date: 2026-12-02

## Context

Repository automation (affected-project resolution, lockfile verification,
packing, package-consumption tests, documentation generation) was rewritten
from scripts as five NativeAOT C# tools, and their Windows and Linux
executables are committed under `eng/tools` so a local run needs no SDK
startup or script compilation. But a committed binary cannot be reviewed in a
diff, and NativeAOT output is not byte-reproducible across hosts, so nothing
can prove a committed executable matches its source. Two of these tools carry
trust: the affected-project resolver decides what a pull request builds, and
the packer produces what a release attests. A workflow running whatever binary
a branch carries would let an unreviewable file decide both.

## Decision

The tools stay NativeAOT C# with committed executables for local use. Workflows
never run those executables: CI and the release build each tool they need from
the source in the same commit with `eng/build-tools.sh <tool>` and run
`dotnet artifacts/tools/<tool>/<tool>.dll`. CI separately compiles every
affected tool with NativeAOT for Windows and Linux and runs the tooling unit
tests.

## Consequences

- What a pull request builds and what a release attests come only from
  reviewed source.
- Workflows pay a tool build per job; local runs keep the fast native start.
- Nothing checks that a committed executable was regenerated after its source
  changed; a stale local binary can disagree with CI. The policy is to
  regenerate both binaries in the same change.
- macOS binaries and validation are deferred until there is a macOS
  maintainer.

## Evidence

- `eng/build-tools.sh` (its header states the reasoning) and
  [development policy](../development.md) → Toolchain.
- `.github/workflows/ci.yml` and `release.yml` call `eng/build-tools.sh`.
- PR #42 (commit e47430f, "ci: run tools built from source").
- [Tooling performance](../tooling-performance.md), recorded 2026-08-17: for
  example affected-project resolution 80.88 ms against a 345.94 ms Bash
  pipeline, and packing ten packages 12.95 s against 40.10 s. The SDK, runtime
  patch and operating system of those runs were not recorded.
- Committed executables first added in commit 22d034e (2026-08-17).

## Revisit when

NativeAOT output becomes reproducible enough to verify a committed binary
against its source, or the build-from-source step becomes a material share of
CI time.
