#!/usr/bin/env bash
# Headless screenshot: renders one frame of the game to a PNG off-screen (no visible window,
# no focus stealing). The way to eyeball a change without disrupting your desktop.
#
# Usage: tools/shot.sh <out.png> [warmupFrames]
#
# Env hooks (see src/App/Dev.cs):
#   GAME_SEED=<int|random>   pick a world; defaults to a fixed seed so shots are reproducible
#   GAME_TIME=<seconds>      start the world clock ahead
#   GAME_ZOOM=<fraction>     open zoomed out; 1 is the normal view
#   GAME_DEBUG=1             open with the debug overlay on
#   GAME_AT=<tileX>,<tileY>  start somewhere other than spawn
#
# Examples:
#   tools/shot.sh /tmp/spawn.png
#   GAME_DEBUG=1 tools/shot.sh /tmp/debug.png
#   GAME_ZOOM=0.25 GAME_AT=40,-12 tools/shot.sh /tmp/wide.png
set -e
cd "$(dirname "$0")/.."
OUT="${1:?usage: tools/shot.sh out.png [warmupFrames]}"
GAME_SCREENSHOT="$OUT" GAME_WARMUP="${2:-30}" dotnet run -nologo
