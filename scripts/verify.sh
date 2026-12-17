#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo_root"

command -v dotnet >/dev/null 2>&1 || {
  echo "ERROR: .NET SDK 10.x is required." >&2
  exit 127
}

dotnet restore HilTorqueLimiter.sln --ignore-failed-sources
dotnet build HilTorqueLimiter.sln -c Release --no-restore
dotnet run --project tests/HilTorqueLimiter.Tests -c Release --no-build
output_file="$(mktemp)"
trap 'rm -f "$output_file"' EXIT
dotnet run --project src/HilTorqueLimiter.Console -c Release --no-build -- \
  --scenario full --samples 170 --realtime false >"$output_file"
grep '^Summary:' "$output_file"
grep -q 'Limiting' "$output_file"
grep -q 'Fault' "$output_file"
dotnet run --project src/HilTorqueLimiter.Console -c Release --no-build -- \
  --animate --scenario full --samples 170 --realtime false >"$output_file"
grep -q 'ASCII LIVE VIEW' "$output_file"
grep -q '^Summary: samples=170' "$output_file"
echo "Verification completed."
