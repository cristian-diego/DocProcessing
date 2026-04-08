#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

echo "Running unit and integration tests..."
dotnet test "$REPO_ROOT/tests/DocProcessor.Tests/" --verbosity normal
echo "Tests completed."
