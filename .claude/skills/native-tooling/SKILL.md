---
name: native-tooling
description: Use when changing anything under eng/ in MonadicTypes.NET - the mt-affected, mt-docs, mt-pack, mt-test-packages and mt-verify-locks tools, their shared sources, the committed executables under eng/tools, or the Pack and TestPackages projects - and when a CI job that runs one of them fails.
---

# Native tooling

The repository's build tooling is C# compiled to NativeAOT executables. What each tool does and why they are
separate: `docs/development.md`. Accepted measurements: `docs/tooling-performance.md`.

## Rules
- **Source is the truth; the committed executables are generated.** After changing a tool's source (its
  project, a linked file such as `eng/Pack.cs`, or `eng/NativeTool.props`), regenerate the affected executables
  for **both** `win-x64` and `linux-x64` as `docs/development.md` describes. NativeAOT links on the target OS,
  so the Linux binary comes from Linux or a container. Never hand-copy or edit a binary.
- **Workflows never run the committed binaries.** CI and the release build each tool from the commit's source
  with `eng/build-tools.sh <tool>` and run `dotnet artifacts/tools/<tool>/<tool>.dll`, so a binary cannot
  decide what a pull request builds or what a release attests. The committed executables serve local use; keep
  them current so local runs match CI.
- If you cannot produce one of the platforms, say so in the pull request; do not ship a source change with a
  stale binary silently.
- **Windows**: NativeAOT links with MSVC and locates it through `vswhere.exe`. If publish fails with
  "'vswhere.exe' is not recognized", put `C:\Program Files (x86)\Microsoft Visual Studio\Installer` on `PATH`.
- **Linux from a Windows host**: publish inside `mcr.microsoft.com/dotnet/sdk:<global.json version>` with
  `clang` and `zlib1g-dev` installed. Copy only tracked files into the container (pass `git ls-files` output
  in from the host, since a worktree's `.git` pointer does not resolve inside it) so Windows `obj/` folders
  never reach the Linux build. Then run the new binary's own check against a Linux build, for example
  `mt-docs verify .`, before committing it.
- **Tools must fail closed.** A tool that finds nothing to check (zero projects, zero lockfiles, zero packages)
  is reporting a broken input, not a pass. A path it cannot classify is treated as affecting everything.
- **Write tools like the library**: span-based UTF-8 parsing, pooled buffers, no reflection, no regular
  expressions on hot loops. The tooling targets are recorded; a slower candidate is investigated like any other
  missed target.
- **Outputs are deterministic**: no timestamps, absolute paths, machine names or environment-dependent
  ordering.

## Tests
`tests/MonadicTypes.Tooling.Tests` compiles the tool sources directly. Every rule a tool enforces has a test
that feeds it bad input and asserts the failure, not only the parser helpers (`writing-tests`). For
path-classification changes, test nested paths and lookalike names as well as the obvious case.

## Package projects
`eng/Pack.proj` and `eng/TestPackages.proj` define what is packed and how packages are consumed. The package
set, target frameworks and Roslyn versions also appear in `eng/Pack.cs`. Change them together, and run the
package build and consumption checks (`docs/releases.md`).
