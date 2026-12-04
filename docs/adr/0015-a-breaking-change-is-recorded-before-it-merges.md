# 0015. A breaking change is recorded before it merges

- Status: Accepted
- Date: 2026-12-04

## Context

Package validation was on, but it compared each package's target frameworks with each other, not with the
release consumers already have. A removed or changed public member therefore packed cleanly, and the only
sign was a line in the generated API manifest's diff, which nothing classifies as breaking. CI packed every
build as `0.1.0-ci.<run>` although the published line had reached 0.4, so a comparison with the last release
would have failed on the assembly version alone.

## Decision

- `Directory.Build.props` names the last published release once, as `MonadicTypesBaselineVersion`, and every
  package sets `PackageValidationBaselineVersion` from it. Packing refuses any binary or source break against
  that release unless a committed `CompatibilitySuppressions.xml` records it, and a recorded break is listed
  under "Breaking" in the changelog in the same change.
- `VersionPrefix` is the next release, above the baseline, and CI derives its pack version from it.
- `VersionPolicyTests` fails when the baseline is not the newest released version in `CHANGELOG.md` (CI
  checkouts carry no tags) or when the prefix is not above it.
- The release skill moves both after a release.

A `PublicAPI.Shipped.txt` / `Unshipped.txt` pair per package was considered and not added: the generated API
manifest already puts every public signature change in the pull request's diff
([0008](0008-compiler-xml-is-the-api-contract.md)), so the files would be a second record of the same fact.

## Consequences

- A breaking change cannot merge unnoticed: it fails packing until it is recorded.
- Local packs use a version at or above the prefix (`0.5.0-local.1`), because a `0.0.0` assembly version is
  itself reported as a break.
- Each release adds one step: move the baseline to the released version and the prefix to the next.

## Evidence

- 2026-12-04, SDK 11.0.100: with the baseline set and the old `0.0.0-local` version, packing reported CP0003
  (assembly version below the baseline) for every package and nothing else; at `0.5.0-local` all 12 packages
  verified; making `Option<T>.ValueOr(T)` internal failed packing with CP0002 naming it.
- `VersionPolicyTests` failed with the baseline set to `0.3.0-preview.2` and passes with `0.4.0-preview.1`.

## Revisit when

The API manifest stops listing signatures, or a release line needs to diverge (a maintenance branch whose
baseline differs from `master`'s).
