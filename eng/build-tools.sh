#!/usr/bin/env bash
# Builds the named repository tools from source into artifacts/tools/<tool>/ for CI and releases.
#
# The committed executables under eng/tools are a local convenience. They cannot be reviewed in a diff
# and their NativeAOT output is not reproducible, so a workflow that ran them would trust whatever binary
# the branch happens to carry: the affected-project resolver decides what a pull request builds, and the
# packer produces what the release attests. Workflows therefore run the tools compiled from the source in
# the same commit. Run each one as: dotnet artifacts/tools/<tool>/<tool>.dll <arguments>
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

(($# > 0)) || { echo "usage: eng/build-tools.sh <tool>..." >&2; exit 2; }

for tool in "$@"; do
    case "$tool" in
        mt-affected) project=MonadicTypes.AffectedProjects.Tool ;;
        mt-docs) project=MonadicTypes.Docs.Tool ;;
        mt-pack) project=MonadicTypes.Pack.Tool ;;
        mt-test-packages) project=MonadicTypes.TestPackages.Tool ;;
        mt-verify-locks) project=MonadicTypes.VerifyLockfiles.Tool ;;
        *) echo "unknown tool: $tool" >&2; exit 2 ;;
    esac

    dotnet build "$root/eng/$project/$project.csproj" -c Release -nologo -v quiet \
        -o "$root/artifacts/tools/$tool"
    [[ -f "$root/artifacts/tools/$tool/$tool.dll" ]] || {
        echo "build produced no $tool.dll" >&2
        exit 1
    }
done
