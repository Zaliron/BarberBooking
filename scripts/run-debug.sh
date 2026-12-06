#!/bin/bash
# Резервный запуск в Debug через общий Python-лаунчер.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
exec python3 run.py --debug "$@"
