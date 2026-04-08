#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

cleanup() {
    echo "Shutting down..."
    kill "$API_PID" "$WEB_PID" 2>/dev/null || true
    wait "$API_PID" "$WEB_PID" 2>/dev/null || true
    echo "Done."
}
trap cleanup EXIT INT TERM

echo "Starting API on port 5000..."
ASPNETCORE_URLS="http://localhost:5000" dotnet run --project "$REPO_ROOT/src/DocProcessor.Api/DocProcessor.Api.csproj" &
API_PID=$!

echo "Starting Web on port 5001..."
ASPNETCORE_URLS="http://localhost:5001" dotnet run --project "$REPO_ROOT/src/DocProcessor.Web/DocProcessor.Web.csproj" &
WEB_PID=$!

echo ""
echo "API running at http://localhost:5000"
echo "Web running at http://localhost:5001"
echo "Swagger at   http://localhost:5000/swagger"
echo ""
echo "Press Ctrl+C to stop."

wait
