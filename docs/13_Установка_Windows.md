# Установка и запуск на Windows 10/11

Проект **BarberBooking** написан на .NET 8 и Avalonia UI, поэтому работает и на macOS,
и на Windows. Интерфейс, база данных и функции одинаковы; отличаются только пути,
способ запуска и команды терминала.

## 1. Что нужно

| Компонент | Версия | Обязательно |
|---|---|---|
| Windows | 10/11, x64 | да |
| PostgreSQL | 18.x | да |
| .NET | 8 Desktop Runtime | нет для готовой self-contained сборки |
| pgAdmin | 4 (ставится вместе с PostgreSQL) | нет, удобно для проверки |
| DBeaver | любая свежая | нет, альтернатива pgAdmin |

> **pgAdmin не обязателен.** В требованиях практики указана СУБД, а не конкретный
> клиент. Подойдут pgAdmin, DBeaver или `psql`. В установщике PostgreSQL для Windows
> pgAdmin 4 обычно устанавливается сразу.

## 2. Быстрый запуск готовой сборки

> Если проект скачан с GitHub, папка `dist/` в репозиторий не входит (она в
> `.gitignore`). Готовый ZIP прикладывается отдельным релизом либо собирается
> командой `scripts\build-windows.ps1` (нужен .NET 8 SDK).

1. Распакуйте `BarberBooking-win-x64.zip` в папку без кириллицы в пути,
   например `C:\BarberBooking`.
2. Запустите `BarberBooking.exe`.
3. Windows SmartScreen может показать предупреждение (файл не подписан платным
   сертификатом): «Подробнее» → «Выполнить всё равно».
4. Откроется публичная витрина клуба. Нажмите «ЗАПИСАТЬСЯ» → «Войти в клуб».
5. Демонстрационные учётные записи:

| Роль | Логин | Пароль |
|---|---|---|
| Администратор | `admin` | `Admin123!` |
| Менеджер | `manager` | `Manager123!` |
| Клиент | `client` | `Client123!` |

При первом запуске приложение пытается подключиться к `localhost:5432`, базе
`barberbooking`, пользователю `postgres`. Пароль нужно указать в окне
«Настройки подключения к базе данных».

## 3. Установка PostgreSQL

1. Скачайте PostgreSQL 18 для Windows с <https://www.postgresql.org/download/windows/>
   (установщик EDB).
2. При установке запомните пароль пользователя `postgres` и порт `5432`.
3. Оставьте галочку pgAdmin 4, если нужен графический клиент.
4. После установки служба `postgresql-x64-18` должна быть запущена:

```powershell
Get-Service postgresql-x64-18
Start-Service postgresql-x64-18
```

5. Проверьте подключение:

```powershell
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -h localhost -c "SELECT version();"
```

## 4. Подключение приложения

При первом запуске откроется окно «Настройки подключения к базе данных»:

| Поле | Значение |
|---|---|
| Сервер | `localhost` |
| Порт | `5432` |
| База данных | `barberbooking` |
| Пользователь | `postgres` |
| Пароль | пароль, заданный при установке PostgreSQL |

Нажмите «Проверить связь», затем «Подключиться». Если базы `barberbooking` нет,
приложение создаст её, таблицы, домены, представления, макросы и демонстрационные
данные автоматически.

Настройки сохраняются в `%APPDATA%\BarberBooking\appsettings.json`; журнал —
в `%APPDATA%\BarberBooking\logs\app.log`. Не публикуйте файл с реальным паролем.

### Ручная инициализация

Если автоматическое создание недоступно, выполните в PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File database\00_init_database.ps1 `
  -Username postgres -Password "ваш_пароль"
```

Скрипт применяет `01_create.sql`, `05_domains_migration.sql`, `02_seed.sql`,
`07_macros.sql`, `08_roles.sql` и выводит количество строк.

Ожидаемо: **109 пользователей, 100 барберов, 100 услуг, 125 записей** на чистой базе.

## 5. Проверка в pgAdmin или DBeaver

### pgAdmin

1. Запустите pgAdmin 4.
2. «Add New Server» → имя `BarberBooking`, host `localhost`, port `5432`,
   пользователь `postgres`, пароль из установки.
3. Databases → `barberbooking` → Schemas → public → Tables:
   `roles`, `users`, `barbers`, `services`, `appointments`, `macro_log`.
4. Query Tool:

```sql
SELECT count(*) FROM users;
SELECT count(*) FROM appointments;
SELECT * FROM v_appointments ORDER BY starts_at LIMIT 10;
```

### DBeaver

1. «New Database Connection» → PostgreSQL → host `localhost`, port `5432`,
   database `barberbooking`, user `postgres`, пароль.
2. Проверьте таблицы и выполните те же запросы.

### psql

```powershell
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -d barberbooking -c "SELECT count(*) FROM users;"
```

## 6. Сборка из исходников

Установите .NET 8 SDK, затем в PowerShell из корня проекта:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-windows.ps1
```

Результат:

- `dist\windows\BarberBooking.exe` — приложение;
- `dist\BarberBooking-win-x64.zip` — архив для передачи преподавателю.

Либо вручную:

```powershell
dotnet publish app\BarberBooking.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=false -o dist\windows
```

Сборка self-contained: .NET на компьютере преподавателя не требуется.

## 7. Тесты

```powershell
$env:BARBER_DB_USER = "postgres"
$env:BARBER_DB_PASSWORD = "ваш_пароль"
dotnet test tests\BarberBooking.Tests\BarberBooking.Tests.csproj
```

Тесты создают отдельную базу `barberbooking_test` и не затрагивают рабочую
`barberbooking`. Ожидаемо: **28 из 28 пройдено**. Если пароль не задан,
используется `PGPASSWORD` или пустая строка (как в локальной конфигурации macOS).

## 8. Резервное копирование и восстановление

```powershell
# копия
powershell -ExecutionPolicy Bypass -File database\04_backup.ps1 `
  -Username postgres -Password "ваш_пароль"

# восстановление в отдельную базу
& "C:\Program Files\PostgreSQL\18\bin\createdb.exe" -U postgres barberbooking_restore
& "C:\Program Files\PostgreSQL\18\bin\pg_restore.exe" -U postgres `
  -d barberbooking_restore --no-owner database\barberbooking_ГГГГММДД_ЧЧММСС.dump

# проверка
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -d barberbooking_restore `
  -c "SELECT (SELECT count(*) FROM users) AS users, (SELECT count(*) FROM appointments) AS appointments;"
```

## 9. Возможные ошибки

| Сообщение | Причина | Решение |
|---|---|---|
| `28P01` | неверный пароль PostgreSQL | указать пароль в настройках подключения |
| `3D000` | базы нет | нажать «Подключиться» — приложение создаст её, либо запустить `00_init_database.ps1` |
| `08001` / `08006` | служба не запущена | `Start-Service postgresql-x64-18` |
| `42P01` | нет таблиц | выполнить `database\00_init_database.ps1` |
| Окно не открывается | SmartScreen | «Подробнее» → «Выполнить всё равно» |
| Кракозябры в консоли | кодировка | `chcp 65001` или запуск из PowerShell 7 |

## 10. Отличия от macOS

| macOS | Windows |
|---|---|
| `BarberBooking.app` | `BarberBooking.exe` |
| `Запустить.command` | `Запустить_Windows.bat` |
| `~/Library/Application Support/BarberBooking` | `%APPDATA%\BarberBooking` |
| `~/Documents/BarberBooking` | `%USERPROFILE%\Documents\BarberBooking` |
| `bash database/00_init_database.sh` | `database\00_init_database.ps1` |
| `bash database/04_backup.sh` | `database\04_backup.ps1` |
| Postgres.app | служба `postgresql-x64-18` |

Функциональность, схема базы, роли, отчёты, импорт, макросы и мониторинг идентичны.
