#!/usr/bin/env python3
"""Запуск BarberBooking из исходников.

Скрипт проверяет Python, .NET и PostgreSQL, при необходимости собирает
приложение и запускает его. Никаких .app/.exe в репозитории не требуется.

Примеры:
    python3 run.py              # собрать (если нужно) и запустить
    python3 run.py --check      # только проверить окружение
    python3 run.py --no-build   # запустить уже собранную DLL
    python3 run.py --build      # принудительно пересобрать
"""

from __future__ import annotations

import argparse
import os
import platform
import shutil
import socket
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
APP_PROJECT = ROOT / "app" / "BarberBooking.csproj"
APP_DIR = ROOT / "app"
IS_WINDOWS = os.name == "nt"
IS_MAC = sys.platform == "darwin"


def _dotnet_candidates():
    env_root = os.environ.get("DOTNET_ROOT")
    if env_root:
        yield Path(env_root) / ("dotnet.exe" if IS_WINDOWS else "dotnet")

    home = Path.home()
    yield home / ".dotnet" / ("dotnet.exe" if IS_WINDOWS else "dotnet")

    found = shutil.which("dotnet")
    if found:
        yield Path(found)

    if IS_WINDOWS:
        yield Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "dotnet" / "dotnet.exe"
        yield Path(os.environ.get("ProgramFiles(x86)", r"C:\Program Files (x86)")) / "dotnet" / "dotnet.exe"
    else:
        yield Path("/usr/local/share/dotnet/dotnet")
        yield Path("/opt/homebrew/bin/dotnet")


def find_dotnet() -> Path | None:
    seen = set()
    for candidate in _dotnet_candidates():
        try:
            resolved = candidate.resolve()
        except OSError:
            continue
        if resolved in seen:
            continue
        seen.add(resolved)
        if resolved.is_file() and os.access(resolved, os.X_OK):
            return resolved
    return None


def run_dotnet(dotnet: Path, args, capture=False, env=None):
    return subprocess.run(
        [str(dotnet), *args],
        cwd=str(ROOT),
        env=env,
        text=True,
        capture_output=capture,
        check=False,
    )


def tcp_available(host: str, port: int, timeout: float = 1.5) -> bool:
    try:
        with socket.create_connection((host, port), timeout=timeout):
            return True
    except OSError:
        return False


def find_built_dll(debug: bool) -> Path | None:
    configs = ["Debug"] if debug else ["Release", "Debug"]
    for config in configs:
        candidate = APP_DIR / "bin" / config / "net8.0" / "BarberBooking.dll"
        if candidate.is_file():
            return candidate
    return None


def source_is_newer(dll: Path) -> bool:
    newest = dll.stat().st_mtime
    patterns = ("*.cs", "*.axaml", "*.csproj", "*.json", "*.sql")
    for pattern in patterns:
        for path in APP_DIR.rglob(pattern):
            if "bin" in path.parts or "obj" in path.parts:
                continue
            if path.stat().st_mtime > newest:
                return True

    # SQL-файлы 01/02/07 встраиваются в сборку как EmbeddedResource.
    for path in (ROOT / "database").glob("*.sql"):
        if path.stat().st_mtime > newest:
            return True

    return False


def print_header():
    print("BarberBooking — запуск из исходников")
    print(f"  проект: {ROOT}")
    print(f"  платформа: {platform.system()} {platform.release()} ({platform.machine()})")
    print(f"  Python: {sys.version.split()[0]}")


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description="Запуск BarberBooking")
    parser.add_argument("--check", action="store_true", help="только проверить окружение")
    parser.add_argument("--build", action="store_true", help="принудительно собрать")
    parser.add_argument("--no-build", action="store_true", help="не собирать, использовать готовую DLL")
    parser.add_argument("--debug", action="store_true", help="использовать Debug-сборку")
    parser.add_argument("--host", default="localhost", help="хост PostgreSQL")
    parser.add_argument("--port", type=int, default=5432, help="порт PostgreSQL")
    args = parser.parse_args(argv)

    print_header()
    if sys.version_info < (3, 9):
        print("ОШИБКА: нужен Python 3.9 или новее.")
        return 1

    dotnet = find_dotnet()
    if dotnet is None:
        print("ОШИБКА: не найден .NET SDK 8.")
        print("Установите .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0")
        return 1

    env = os.environ.copy()
    env.setdefault("DOTNET_ROOT", str(dotnet.parent))
    env["PATH"] = str(dotnet.parent) + os.pathsep + env.get("PATH", "")
    print(f"  .NET: {dotnet}")

    info = run_dotnet(dotnet, ["--version"], capture=True, env=env)
    version = (info.stdout or "").strip() if info.returncode == 0 else "неизвестно"
    print(f"  версия SDK: {version}")

    sdks = run_dotnet(dotnet, ["--list-sdks"], capture=True, env=env)
    sdk_lines = (sdks.stdout or "").splitlines() if sdks.returncode == 0 else []
    has_net8 = any(line.startswith("8.") for line in sdk_lines)
    print(f"  .NET 8 SDK: {'да' if has_net8 else 'нет'}")

    db_ok = tcp_available(args.host, args.port)
    print(f"  PostgreSQL {args.host}:{args.port}: {'отвечает' if db_ok else 'не отвечает'}")
    if not db_ok:
        print()
        if IS_MAC:
            print("  Запустите Postgres.app (или `brew services start postgresql@18`).")
        elif IS_WINDOWS:
            print("  Запустите службу: Start-Service postgresql-x64-18")
        else:
            print("  Запустите службу PostgreSQL.")
        print("  Приложение всё равно откроется и покажет настройки подключения.")

    dll = find_built_dll(args.debug)
    if dll:
        print(f"  сборка: {dll.relative_to(ROOT)}")
    elif not args.check:
        print("  сборка: ещё не выполнялась")

    if args.check:
        if dll is None:
            print("  итог: DLL пока нет, при запуске будет выполнена сборка.")
        if not db_ok:
            return 1
        return 0

    needs_build = args.build or dll is None or source_is_newer(dll)
    if args.no_build:
        needs_build = False

    if needs_build:
        if not has_net8:
            print("ОШИБКА: для сборки нужен .NET 8 SDK.")
            print("Установите его: https://dotnet.microsoft.com/download/dotnet/8.0")
            return 1
        print()
        print("Сборка Release…")
        result = run_dotnet(
            dotnet,
            ["build", str(APP_PROJECT), "-c", "Debug" if args.debug else "Release", "--nologo"],
            env=env,
        )
        if result.returncode != 0:
            print("ОШИБКА: сборка завершилась с ошибкой.")
            return result.returncode
        dll = find_built_dll(args.debug)

    if dll is None:
        print("ОШИБКА: DLL не найдена. Запустите с --build.")
        return 1

    print()
    print("Запуск BarberBooking…")
    command = [str(dotnet), str(dll)]
    try:
        process = subprocess.Popen(command, cwd=str(ROOT), env=env)
    except OSError as exc:
        print(f"ОШИБКА запуска: {exc}")
        return 1

    # Для запуска из терминала достаточно дождаться завершения приложения.
    try:
        return process.wait()
    except KeyboardInterrupt:
        process.terminate()
        return 130


if __name__ == "__main__":
    raise SystemExit(main())
