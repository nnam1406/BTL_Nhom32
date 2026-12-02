#!/usr/bin/env bash
# Chỉ build + test Core/Data (WinForms App cần Windows).
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet restore tests/PianoTiles.Core.Tests
dotnet test tests/PianoTiles.Core.Tests -c Release
