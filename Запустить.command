#!/bin/bash
# =====================================================================
#  BarberBooking — запуск из исходников на macOS.
#  Двойной щелчок открывает этот файл в Терминале.
# =====================================================================
cd "$(dirname "$0")" || exit 1

if ! command -v python3 >/dev/null 2>&1; then
    echo "Не найден python3. Установите Python 3.9+ с https://www.python.org/downloads/"
    read -r -p "Нажмите Enter, чтобы закрыть…" _
    exit 1
fi

exec python3 run_macos.py "$@"
