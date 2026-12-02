# Documentation Architecture

Documentation has two different responsibilities and must not duplicate either
one by hand:

- Compiler XML is the canonical public API contract and supplies summaries,
  parameter guidance, remarks, and examples to documentation consumers. IDEs
  decide which elements their Quick Info surfaces; the library does not copy
  examples into summaries to compensate for editor limitations.
- Reviewed Markdown templates own concepts, usage guidance, trade-offs, and
  application examples.

Generated reference material must never become the source for XML comments, and
conceptual prose must not attempt to maintain a second exhaustive member list.
Source examples use the standard XML `<example><code>` structure without
renderer-specific attributes. Markdown generation owns language-qualified code
fences such as `csharp`.

## Generated Outputs

A repository-owned `MonadicTypes.Docs.Tool` consumes Release assemblies and
their compiler XML files without loading assemblies through runtime reflection.
It resolves each assembly/XML pair exclusively from that project's own Release
output tree. It never searches shared artifacts, where a copied dependency can
be mistaken for the package being documented. Project XML supplies the exact
NuGet package and assembly identities. The tool uses `System.Reflection.Metadata` for
signatures and streaming XML parsing for documentation, then deterministically
emits:

- one canonical API reference with package, type, member-family, and exact-overload sections;
- a machine-readable navigation and search manifest containing exact validated targets;
- an API index block, a link to the reference and the documented member count,
  embedded between generated markers in the root README;
- the same block, with that package's count, embedded in each NuGet package
  README;
- a report for undocumented, unresolved, or orphaned members and links.

Output must contain no timestamps, absolute paths, machine names, generated
temporary names, or environment-specific ordering. The tool (`mt-docs`) has
these modes:

- `generate`, which updates committed outputs;
- `verify`, which generates in memory and fails when committed output differs;
- `manifest`, which emits the static-site input without rewriting prose;
- `benchmark`, which times the documentation model, merge, and rendering (see
  [tooling performance](tooling-performance.md)).

`verify` runs in pull-request and package validation, and package creation
depends on it so NuGet cannot publish stale member lists. `verify` also checks
that relative links and heading anchors resolve in the root README, the
changelog, and `docs/`.

The hand-written API guide in the root README covers commonly used members only;
it is not an exhaustive list and must not claim to be one.

## Manual Outputs

These remain reviewed Markdown:

- project orientation and package selection;
- pipeline composition and application examples;
- behavioral explanations that span several members;
- performance policy and accepted benchmark evidence;
- compatibility, release, dependency, and contribution policy.

Templates may include generated regions, but generators must preserve all text
outside explicit markers. Examples should eventually become compilable example
projects or extracted compile-smoke snippets instead of unchecked code fences.

## Site Layer

The documentation site is deferred until generated reference output and manual
templates pass the same verification gate. Bun can then provide the static HTML,
TypeScript, CSS, development server, and production bundling layer. It must
consume generated Markdown and the navigation/search manifest rather than parse
.NET binaries itself.

The site build will be deterministic and deploy only static output to GitHub
Pages. It must add no runtime dependency to any NuGet package and must not be a
prerequisite for local library builds, tests, NativeAOT checks, or packaging.

## Delivery Order

Steps 1 to 4 are done; 5 and 6 remain.

1. Complete the current API and XML documentation audit.
2. Implement metadata/XML extraction and deterministic member identities.
3. Generate the canonical package-grouped reference and README index regions.
4. Add `verify` to CI and package validation.
5. Convert representative code fences to compile-smoke examples.
6. Build the Bun static site and GitHub Pages workflow.

The site is presentation. The generated API model and verification gate are the
durable documentation infrastructure.
