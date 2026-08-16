#!/usr/bin/env bash
# Regenerate every image asset from code (see tools/ArtGen/).
#
#   tools/art.sh                    # write Assets/atlas.png
#   tools/art.sh --preview <dir>    # inspection sheets instead (magnified sprites, tiling)
#
# NOTE: no `-v quiet` here — it makes `dotnet run` swallow everything after `--`.
set -e
cd "$(dirname "$0")/.."
if [ $# -gt 0 ]; then
  exec dotnet run --project tools/ArtGen -- "$@"
fi
exec dotnet run --project tools/ArtGen -- "$(pwd)"
