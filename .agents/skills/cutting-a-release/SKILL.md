---
name: cutting-a-release
description: Use when preparing or publishing a MonadicTypes.NET release - choosing the version, cutting the changelog, dispatching the Release workflow, retrying a partial release, or verifying what was published. Publishing is a deliberate maintainer decision, never a side effect of merging.
---

# Cutting a release

Procedure: `docs/releases.md`. This skill is the checklist around it.

**A release publishes to NuGet.org, which cannot be undone: a version is never deleted or reused.** Dispatch
the workflow only when the maintainer has asked for this specific version.

## Before
1. `master` is green: the latest CI and CodeQL runs on the commit to release both succeeded
   (`gh run list --branch master --limit 5`).
2. The version is not already tagged or published (`git tag -l`, the NuGet package page).
3. Choose the version under the semantic-versioning section of `docs/releases.md`. A behaviour change,
   including a changed default, is a breaking change for this purpose even with no signature change.
4. **Complete the notes** in a pull request merged before the release, still under `## Unreleased` and
   starting "Intended as <version>". List what consumers must change. Do not add the version's heading yet:
   `VersionPolicyTests` takes the newest heading for a published release, and the workflow would stop there.
5. Any accepted performance target that a change missed is recorded and resolved per `docs/benchmarks.md`, not
   left open.

## Release
```bash
gh workflow run release.yml --ref master -f version=<version>
gh run list --workflow release.yml --limit 1
gh run watch <run-id> --exit-status
```
The workflow validates the version, runs the gates, packs, consumes the packages under NativeAOT, tags,
publishes to NuGet.org and GitHub Packages, then creates the GitHub Release.

## After
Cut the changelog and move the compatibility baseline in one pull request. Rename Unreleased to
`## [<version>] - <date>`, add a fresh empty Unreleased section, and update the compare links.
`MonadicTypesBaselineVersion` in `Directory.Build.props`
becomes the version just released and `VersionPrefix` the next one; `VersionPolicyTests` fails until both are
right (`docs/adr/0015-a-breaking-change-is-recorded-before-it-merges.md`). Then verify the tag, the GitHub Release, each `MonadicTypes.NET*` package on NuGet.org once indexing finishes,
and a clean restore from a sample project. A new package shown as unlisted for the first few minutes is
NuGet.org still validating it, not a failure.

## Retry
If publication failed with no code or artifact change, rerun the same version from the same tagged revision;
pushes are duplicate-safe. If code or package contents must change, use a new version.
