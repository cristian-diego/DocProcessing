#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

echo "Installing Playwright browsers..."
dotnet build "$REPO_ROOT/tests/DocProcessor.PlaywrightTests/"
pwsh "$REPO_ROOT/tests/DocProcessor.PlaywrightTests/bin/Debug/net9.0/playwright.ps1" install chromium

echo "Running Playwright E2E tests..."
dotnet test "$REPO_ROOT/tests/DocProcessor.PlaywrightTests/" --verbosity normal
echo "E2E tests completed."
