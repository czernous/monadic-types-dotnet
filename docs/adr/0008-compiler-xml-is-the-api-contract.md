# 0008. Compiler XML is the API contract

- Status: Accepted
- Date: 2026-08-30

## Context

The library documents roughly four hundred public members across a dozen
packages. A hand-maintained member list in the README or a package README
drifts from the code the moment an overload is added or renamed, and nothing
fails when it does. Consumers read the contract in three places: IDE tooltips
(from compiler XML), the README, and the README shipped inside each NuGet
package. Writing the same facts three times guarantees disagreement.

## Decision

- The compiler XML documentation comment on each member is the canonical API
  contract (`CS1591` is an error, so every public member has one).
- `eng/MonadicTypes.Docs.Tool` (`mt-docs`) reads Release assemblies through
  `System.Reflection.Metadata` and their XML, without loading the assemblies,
  and deterministically generates `docs/api-reference.md`,
  `docs/api-manifest.json`, and the API index regions between
  `<!-- BEGIN GENERATED API INDEX -->` markers in the root README and each
  package README.
- Generated output is never edited by hand. `verify` regenerates in memory and
  fails when committed output differs, and it also checks Markdown links and
  anchors. CI and the release workflow run it, so a package cannot ship a stale
  member list.
- Reviewed Markdown owns concepts, choices between members and worked flows,
  and never keeps a second exhaustive member list.

## Consequences

- One edit to a member's XML updates every published view of it.
- A change to public API or XML is not done until the documentation is
  regenerated; forgetting fails CI.
- Wording in generated output can only be changed in the XML or the tool.
- README code fences are still not compiled; samples there are checked by
  hand until they become compile-smoke examples.

## Evidence

- [Documentation architecture](../documentation-architecture.md) (written in
  commit ab4f01b, 2026-08-28).
- `eng/MonadicTypes.Docs.Tool`, added in commit aa076f0 (0.2.0-preview.2,
  2026-08-30).
- `.github/workflows/ci.yml` and `.github/workflows/release.yml` run
  `MonadicTypes.Docs.Tool ... verify .` from source.
- `writing-docs` skill (`.agents/skills/writing-docs/SKILL.md`).
- Count: `CHANGELOG.md` 0.4.0-preview.1 records 398 documented members.

## Revisit when

The deferred static documentation site is built (it must consume the manifest,
not parse binaries), or the union-type redesign changes the member set enough
that the reference layout needs rethinking.
