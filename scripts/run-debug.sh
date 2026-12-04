#!/bin/bash
# =====================================================================
#  BarberBooking — резервный запуск из исходников (Debug).
#  Используется, если готовое BarberBooking.app недоступно.
#  Запуск: bash scripts/run-debug.sh
# =====================================================================
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DOTNET="${DOTNET:-$HOME/.dotnet/dotnet}"
if [ ! -x "$DOTNET" ]; then
    DOTNET="$(command -v dotnet || true)"
fi
if [ -z "${DOTNET:-}" ] || [ ! -x "$DOTNET" ]; then
    echo "ОШИБКА: .NET SDK не найден. Установите .NET 8 SDK: https://dotnet.microsoft.com/download" >&2
    exit 1
fi

if ! pg_isready -h localhost -p 5432 >/dev/null 2>&1; then
    echo "ВНИМАНИЕ: PostgreSQL не отвечает на localhost:5432. Запустите Postgres.app." >&2
fi

echo "→ Сборка и запуск BarberBooking (Debug)…"
cd "$ROOT"
exec "$DOTNET" run --project app/BarberBooking.csproj
