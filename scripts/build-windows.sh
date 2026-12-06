#!/bin/bash
# =====================================================================
#  BarberBooking — сборка Windows-версии (win-x64) с macOS/Linux.
#  Результат: dist/BarberBooking-win-x64.zip
#  Запуск: bash scripts/build-windows.sh
# =====================================================================
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DOTNET="${DOTNET:-$HOME/.dotnet/dotnet}"
OUT="$ROOT/dist/windows"
ZIP="$ROOT/dist/BarberBooking-win-x64.zip"

if [ ! -x "$DOTNET" ]; then
    DOTNET="$(command -v dotnet || true)"
fi
if [ -z "${DOTNET:-}" ] || [ ! -x "$DOTNET" ]; then
    echo "ОШИБКА: не найден dotnet. Установите .NET 8 SDK." >&2
    exit 1
fi

echo "→ Публикация self-contained сборки win-x64…"
rm -rf "$OUT" "$ZIP"
"$DOTNET" publish "$ROOT/app/BarberBooking.csproj" \
    -c Release -r win-x64 --self-contained true \
    -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false \
    -o "$OUT"

find "$OUT" -name '*.pdb' -delete
cp "$ROOT/docs/13_Установка_Windows.md" "$OUT/README-Windows.md" 2>/dev/null || true

echo "→ Упаковка ZIP…"
(cd "$OUT" && zip -qr "$ZIP" .)

echo
echo "Готово: $ZIP"
echo "На Windows: распакуйте архив и запустите BarberBooking.exe."
