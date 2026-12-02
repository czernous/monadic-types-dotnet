# 0009. Portable lockfiles and a pinned SDK

- Status: Accepted
- Date: 2026-09-12

## Context

A library that ships to other people's builds must be able to say exactly
which dependencies produced a release. NuGet resolves floating and transitive
versions at restore time, so two restores of the same commit can differ.
Lockfiles fix that, but two traps make them unreliable: an SDK patch can change
implicit linker package versions and so the lock content, and a restore for a
specific runtime identifier (needed for NativeAOT publication) writes
host-specific targets into a lock that is committed for every platform.

## Decision

- Every project restores with a committed `packages.lock.json`
  (`RestorePackagesWithLockFile`), and CI restores in locked mode
  (`RestoreLockedMode` when `CI` is true, and `dotnet restore --locked-mode` in
  the workflows). Validation never regenerates locks.
- `global.json` pins SDK 11.0.100 with `rollForward: disable` and no
  prerelease, and workflows install that version from `global.json`. The SDK
  and the affected lockfiles are updated together.
- Locks stay portable: an explicit runtime-identifier restore disables lock
  writing through global MSBuild properties, so every project in the graph
  inherits it. `mt-verify-locks` parses every shipping lock and rejects
  runtime-specific targets before CI and release restores.

## Consequences

- A release is restored from exactly the dependency graph that was reviewed.
- A machine without the exact pinned SDK cannot build; contributors install it.
- Any dependency or SDK change touches many lockfiles in one change, and the
  diff must be inspected.
- AOT restores need extra properties and a temporary lock path, documented in
  the development policy.

## Evidence

- `global.json`; `Directory.Build.props` (`RestorePackagesWithLockFile`,
  `RestoreLockedMode`).
- [Development policy](../development.md) → Toolchain;
  [release policy](../releases.md) (locked, audited restore).
- `eng/VerifyLockfiles.cs` and `eng/MonadicTypes.VerifyLockfiles.Tool`
  (`mt-verify-locks`), added in commit 22d034e (2026-08-17).
- `.github/workflows/ci.yml`, `release.yml`, `codeql.yml`
  (`dotnet restore MonadicTypes.slnx --locked-mode`).
- Lockfiles and the SDK pin date from commit 0f20969 (2026-08-12);
  `rollForward: disable` was added in df63e4c (2026-09-12), the date used here.
- [Consumer API performance](../consumer-performance.md#toolchain-servicing-finding)
  records why the serviced SDK and its locks move together.

## Revisit when

NuGet produces runtime-independent locks for RID-specific restores, or the
pinned SDK falls behind a security servicing release (update the pin and the
locks together; do not keep an old SDK to keep locks unchanged).
