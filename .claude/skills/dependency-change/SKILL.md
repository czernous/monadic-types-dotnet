---
name: dependency-change
description: Use when adding, updating or removing a NuGet package, changing the pinned .NET SDK in global.json, changing per-framework package versions, or touching packages.lock.json files in MonadicTypes.NET - including reviewing a Dependabot pull request.
---

# Dependency changes

Policy: `docs/dependency-policy.md` (what may be depended on and the licences). Mechanics: the toolchain and
lockfile sections of `docs/development.md`.

## Rules
- **Shipping projects depend on the BCL and framework only.** A runtime third-party dependency needs a measured,
  documented benefit that cannot be implemented soundly in the library, and the maintainer's agreement.
- **Versions are central** in `Directory.Packages.props`. A project never states a version.
- **Per-framework and per-Roslyn pins are deliberate.** ASP.NET Core and Microsoft.OpenApi are versioned per
  target framework; `Microsoft.CodeAnalysis.CSharp` per Roslyn build. Never collapse them into one version.
- **Analyzer packages are private** (`PrivateAssets="all"`) so they never flow to consumers.
- **Licence review for every new or updated package.** Read the licence the package declares in its nuspec,
  not from memory. The licence must permit commercial and AI-assisted use, and it is recorded in
  `docs/dependency-policy.md`.
- **Vulnerability audit** runs on restore (`NuGetAuditMode=all`, level moderate). Never silence it.

## Lockfiles
- Lockfiles are committed and portable. CI restores with `--locked-mode`; never regenerate locks inside
  validation.
- After changing a package or `global.json`: restore with `--force-evaluate -p:RestoreLockedMode=false`,
  inspect the lockfile diff (new transitive packages are a review item), then prove a fresh `--locked-mode`
  restore and run the lockfile verifier.
- A runtime-identifier restore (NativeAOT) must disable lockfile writing, or host-specific targets leak into
  the committed locks. `docs/development.md` has the exact properties.

## SDK changes
`global.json` pins the SDK with no roll-forward, because an SDK patch can change implicit package versions and
invalidate unchanged lockfiles. Update the SDK, the lockfiles and the CI runtime installs together, and update
`docs/development.md` and `docs/compatibility.md` in the same change.

## Dependabot pull requests
Treat them like any other change: read the release notes for behaviour changes, check the licence did not
change, run the affected gates on both frameworks, and confirm the lockfile diff matches the stated update.
