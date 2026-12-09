#!/usr/bin/env bash
# Те саме для Linux/macOS.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$ROOT/deploy/lab1/publish"; ZIP="$ROOT/deploy/lab1/slotbook-api.zip"
rm -rf "$OUT" "$ZIP"
dotnet publish "$ROOT/backend/src/Hosts/SlotBook.Monolith/SlotBook.Monolith.csproj" -c Release -r linux-x64 --self-contained false -o "$OUT"
(cd "$OUT" && zip -qr "$ZIP" .)
echo "Готово: $ZIP"
