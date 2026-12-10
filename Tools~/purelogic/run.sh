#!/bin/bash
# Build and run Saecula Core's pure-logic suite with plain dotnet (no Unity). Optional: one area name.
HERE="$(cd "$(dirname "$0")" && pwd)"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
WORK=$(mktemp -d "${TMPDIR:-/tmp}/subura-pure.XXXXXX") || exit 2
trap 'rm -rf "$WORK"' EXIT
"${DOTNET:-dotnet}" build "$HERE/PureLogic.csproj" -c Release -o "$WORK/out" -p:BaseIntermediateOutputPath="$WORK/obj/" 2>&1 | grep -E " error |Warn|rror\(s\)" | sort -u | head -40
SAECULA_ROOT="$(cd "$HERE/../.." && pwd)" "${DOTNET:-dotnet}" "$WORK/out/PureLogic.dll" "$@"
