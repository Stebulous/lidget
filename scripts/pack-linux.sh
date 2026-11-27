#!/usr/bin/env bash
# Publishes the Lidget service for linux-x64 and makes a Velopack AppImage on the linux channel
# (Linux plan decisions L10 and L11). The AppImage has the service and the Plasma widget.
#
# Usage: scripts/pack-linux.sh <version> [output folder]
# Example: scripts/pack-linux.sh 0.3.1
set -euo pipefail

version=${1:?Usage: scripts/pack-linux.sh <version> [output folder]}
root=$(cd "$(dirname "$0")/.." && pwd)
output=${2:-$root/artifacts/linux}
publish=$output/publish
releases=$output/releases

rm -rf "$publish"

echo "==> Publish the Lidget service"
dotnet publish "$root/src/Lidget.Daemon" -c Release -r linux-x64 --self-contained -o "$publish" -p:Version="$version"

echo "==> Restore tools"
(cd "$root" && dotnet tool restore)

echo "==> Pack"
(cd "$root" && dotnet vpk pack --packId Lidget --packVersion "$version" --packDir "$publish" --mainExe lidget \
    --packTitle Lidget --packAuthors 'Lidget contributors' --channel linux --outputDir "$releases")

echo "Release files are in $releases"
