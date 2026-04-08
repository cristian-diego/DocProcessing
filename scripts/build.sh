#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

echo "Building DocProcessing solution..."
dotnet build "$REPO_ROOT/DocProcessing.sln" -c Debug
echo "Build completed successfully."
