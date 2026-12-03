#!/usr/bin/env bash
# Runs Stryker.NET mutation testing over one runtime package, scoped to its own test project.
#
# Mutation testing measures whether tests assert behaviour or merely execute it: Stryker changes the library
# (a > becomes >=, a branch is removed) and expects some test to fail. A surviving mutant is a missing
# assertion; a NoCoverage mutant is code no test reaches. It is a manual, on-demand check and never a pull
# request gate, because its cost grows with the code under test and its score is a prompt, not a threshold.
#
#   eng/run-mutation-tests.sh MonadicTypes                    whole core package
#   eng/run-mutation-tests.sh MonadicTypes -m "**/Option.cs"  one file (preferred when hardening a change)
#   eng/run-mutation-tests.sh MonadicTypes.Collections
#
# Extra arguments go to dotnet stryker. Reports land in tests/<package>.Tests/StrykerOutput/<run>/reports/
# (git-ignored); read the statuses of the file you changed in the JSON report, not the headline score.
#
# It runs from the test project's directory on purpose. Started from the repository root, Stryker finds
# MonadicTypes.slnx, switches to solution mode, and then picks test projects by scanning the whole solution,
# ignoring the scope given here: the run is slower and its score is not about the package you asked for.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

(($# > 0)) || { echo "usage: eng/run-mutation-tests.sh <package project, e.g. MonadicTypes> [stryker args]" >&2; exit 2; }
package="$1"
shift

source_project="$root/src/$package/$package.csproj"
test_dir="$root/tests/$package.Tests"
[[ -f "$source_project" ]] || { echo "no runtime package project: src/$package/$package.csproj" >&2; exit 2; }
[[ -d "$test_dir" ]] || { echo "no test project for $package: tests/$package.Tests" >&2; exit 2; }

# A solution file beside the test project would put Stryker back into solution mode.
if compgen -G "$test_dir/*.sln" >/dev/null || compgen -G "$test_dir/*.slnx" >/dev/null; then
    echo "a solution file sits in $test_dir; Stryker would ignore the requested scope there" >&2
    exit 1
fi

cd "$root"
dotnet tool restore >/dev/null

cd "$test_dir"
# The test projects target net10.0 and net11.0; one framework is enough to judge the assertions and halves
# the run. The library's mutants are the same source on both.
# The suites run on Microsoft.Testing.Platform (xunit v3), so Stryker drives them through it; its default
# VSTest runner finds no adapter and would report every mutant as surviving.
dotnet stryker \
    --project "$package.csproj" \
    --test-runner mtp \
    --target-framework net11.0 \
    --configuration Release \
    --reporter html --reporter json --reporter progress \
    "$@"
