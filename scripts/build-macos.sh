#!/bin/bash
# =====================================================================
#  BarberBooking — сборка самостоятельного приложения BarberBooking.app
#  Публикует self-contained сборку под Apple Silicon (osx-arm64),
#  собирает .app-бандл и подписывает его ad-hoc подписью.
#  Запуск: bash scripts/build-macos.sh
# =====================================================================
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DOTNET="${DOTNET:-$HOME/.dotnet/dotnet}"
PUBLISH_DIR="$ROOT/dist/publish"
APP="$ROOT/BarberBooking.app"

if [ ! -x "$DOTNET" ]; then
    DOTNET="$(command -v dotnet || true)"
fi
if [ -z "${DOTNET:-}" ] || [ ! -x "$DOTNET" ]; then
    echo "ОШИБКА: не найден dotnet. Установите .NET 8 SDK." >&2
    exit 1
fi

echo "→ Публикация self-contained сборки (osx-arm64)…"
rm -rf "$PUBLISH_DIR" "$APP"
"$DOTNET" publish "$ROOT/app/BarberBooking.csproj" \
    -c Release -r osx-arm64 --self-contained true \
    -p:PublishSingleFile=false \
    -o "$PUBLISH_DIR"

echo "→ Сборка бандла BarberBooking.app…"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$PUBLISH_DIR/." "$APP/Contents/MacOS/"
cp "$ROOT/packaging/Info.plist" "$APP/Contents/Info.plist"
cp "$ROOT/packaging/AppIcon.icns" "$APP/Contents/Resources/AppIcon.icns"
printf 'APPL????' > "$APP/Contents/PkgInfo"

echo "→ Подпись ad-hoc…"
codesign --force --deep --sign - "$APP" >/dev/null 2>&1 || \
    echo "  (подпись пропущена — приложение всё равно запускается локально)"

chmod +x "$APP/Contents/MacOS/BarberBooking" || true
echo
echo "Готово: $APP"
echo "Запуск: open \"$APP\""
