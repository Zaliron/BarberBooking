"""Сборка отчёта по производственной практике BarberBooking (DOCX).

Запуск:
    python3 tools/build_report_docx.py
Требуется python-docx (входит в окружение DSH).
"""

from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Cm, Pt, RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

import os

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCS = os.path.join(BASE, "docs")
SHOTS = os.path.join(DOCS, "screenshots")

doc = Document()

style = doc.styles["Normal"]
style.font.name = "Times New Roman"
style.font.size = Pt(12)
style.element.rPr.rFonts.set(qn("w:eastAsia"), "Times New Roman")
for name in ("Heading 1", "Heading 2", "Heading 3"):
    st = doc.styles[name]
    st.font.name = "Times New Roman"
    st.font.color.rgb = RGBColor(0, 0, 0)

for section in doc.sections:
    section.top_margin = Cm(2)
    section.bottom_margin = Cm(2)
    section.left_margin = Cm(2.5)
    section.right_margin = Cm(1.5)


def p(text="", bold=False, italic=False, size=12, align=None, space_after=6):
    par = doc.add_paragraph()
    run = par.add_run(text)
    run.bold = bold
    run.italic = italic
    run.font.size = Pt(size)
    if align is not None:
        par.alignment = align
    par.paragraph_format.space_after = Pt(space_after)
    return par


def bullet(text):
    par = doc.add_paragraph(text, style="List Bullet")
    par.paragraph_format.space_after = Pt(2)
    return par


def image(name, width=16.5, caption=None):
    if name.startswith("images/"):
        path = os.path.join(DOCS, name)
    else:
        path = os.path.join(SHOTS, name)
    if not os.path.exists(path):
        print("missing", path)
        return
    doc.add_picture(path, width=Cm(width))
    doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER
    if caption:
        cp = doc.add_paragraph(caption)
        cp.alignment = WD_ALIGN_PARAGRAPH.CENTER
        cp.runs[0].font.size = Pt(10)
        cp.runs[0].italic = True


def table(headers, rows, widths=None):
    t = doc.add_table(rows=1, cols=len(headers))
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, h in enumerate(headers):
        cell = t.rows[0].cells[i]
        cell.text = ""
        run = cell.paragraphs[0].add_run(h)
        run.bold = True
        run.font.size = Pt(10.5)
    for row in rows:
        cells = t.add_row().cells
        for i, v in enumerate(row):
            cells[i].text = ""
            run = cells[i].paragraphs[0].add_run(str(v))
            run.font.size = Pt(10)
    if widths:
        for r in t.rows:
            for i, w in enumerate(widths):
                r.cells[i].width = Cm(w)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)


def h(text, level=1):
    doc.add_heading(text, level=level)


# ------------------------- титульный лист -------------------------
for _ in range(3):
    doc.add_paragraph()
p("ОТЧЁТ", bold=True, size=22, align=WD_ALIGN_PARAGRAPH.CENTER, space_after=2)
p("по производственной практике", size=16, align=WD_ALIGN_PARAGRAPH.CENTER, space_after=30)
p("Разработка информационной системы онлайн-записи", bold=True, size=16,
  align=WD_ALIGN_PARAGRAPH.CENTER, space_after=2)
p("в барбершоп (BarberBooking)", bold=True, size=16,
  align=WD_ALIGN_PARAGRAPH.CENTER, space_after=40)
p("Выполнил: ____________________________", align=WD_ALIGN_PARAGRAPH.RIGHT, space_after=2)
p("Группа: ______________________________", align=WD_ALIGN_PARAGRAPH.RIGHT, space_after=2)
p("Руководитель практики: ________________", align=WD_ALIGN_PARAGRAPH.RIGHT, space_after=40)
p("Продолжительность практики: 16 часов", align=WD_ALIGN_PARAGRAPH.CENTER, space_after=2)
p("2026 год", align=WD_ALIGN_PARAGRAPH.CENTER)
doc.add_page_break()

# ------------------------- содержание -------------------------
h("Содержание", 1)
for line in [
    "1. Введение",
    "2. Требования практики и их выполнение",
    "3. Проектирование базы данных",
    "4. Архитектура приложения",
    "5. Реализация основных функций",
    "6. Тестирование",
    "7. Организация работы и Git",
    "8. Заключение",
    "Приложение А. Учётные записи и запуск",
]:
    p(line, space_after=2)
doc.add_page_break()

# ------------------------- 1 -------------------------
h("1. Введение", 1)
p("Цель практики — разработать и проверить на macOS информационную систему онлайн-записи "
  "в барбершоп BarberBooking. Система автоматизирует расписание, ведёт клиентскую базу, "
  "разграничивает права администратора, менеджера и клиента, формирует отчёты и хранит "
  "данные в PostgreSQL.")
p("Задачи:")
for t in [
    "проанализировать предметную область и сформулировать требования;",
    "спроектировать концептуальную, логическую и физическую модели данных;",
    "создать базу с доменами, ключами, ограничениями и 100+ записями;",
    "реализовать приложение с тремя ролями и полным набором операций;",
    "обеспечить поиск, фильтрацию и сортировку по нескольким полям;",
    "реализовать отчёты Excel/PDF и резервное копирование;",
    "провести тестирование, собрать BarberBooking.app и подготовить документацию;",
    "вести Git-репозиторий с ежедневными коммитами.",
]:
    bullet(t)
p("Среда: macOS 27.0.1 (Apple Silicon), .NET 8, Avalonia UI 11.2.3, PostgreSQL 18.6, "
  "Npgsql 8.0.6, ClosedXML 0.104.2, SkiaSharp 2.88.9, xUnit.")

# ------------------------- 2 -------------------------
h("2. Требования практики и их выполнение", 1)
p("Все пункты «Требований к практике» выполнены; подробная матрица — в документе "
  "docs/10_Соответствие_требованиям.md.")
table(
    ["Требование", "Результат"],
    [
        ["Тема практики", "«Разработка информационной системы онлайн-записи в барбершоп BarberBooking»"],
        ["Git-репозиторий", "Ветка main, ежедневные коммиты 02–06.12.2026"],
        ["Модели данных", "Концептуальная, логическая, физическая; ER-диаграмма"],
        ["Таблицы", "roles, users, barbers, services, appointments + v_appointments"],
        ["Ключи, домены, ограничения", "PK/FK, 7 доменов, CHECK, UNIQUE, EXCLUDE"],
        ["100+ записей", "110 пользователей, 100 барберов, 100 услуг, 126 записей"],
        ["Запросы БД", "database/06_app_queries.sql, database/03_queries.sql"],
        ["Backup", "database/04_backup.sh, проверенный дамп"],
        ["Функционал", "Вход, регистрация, 3 роли, CRUD, поиск, фильтры, сортировка"],
        ["Отчёты", "Excel (ClosedXML) и PDF (SkiaSharp)"],
        ["Связанный процесс", "Клиент → менеджер → администратор → менеджер → клиент"],
        ["Защита", "Параметры SQL, проверка ролей, домены, ограничения БД"],
    ],
    [5.5, 11],
)

# ------------------------- 3 -------------------------
h("3. Проектирование базы данных", 1)
p("База данных приведена к третьей нормальной форме и включает пять таблиц. Связи: "
  "роль 1:N пользователи; пользователь 1:N записи; барбер 1:N записи; услуга 1:N записи.")
image("images/er-diagram.png", 16.5, "Рисунок 1 — ER-диаграмма базы данных")
p("Допустимые значения вынесены в домены PostgreSQL: login_domain, phone_domain, "
  "email_domain, appointment_status_domain, price_domain, duration_domain, "
  "experience_domain. Домены применяются к колонкам users, barbers, services и appointments.")
p("Целостность обеспечивают первичные и внешние ключи, CHECK-ограничения, индексы и два "
  "EXCLUDE-ограничения: они запрещают пересечение приёмов у барбера и у клиента даже при "
  "одновременных запросах. Для существующей базы предусмотрена идемпотентная миграция "
  "database/05_domains_migration.sql.")
table(
    ["Таблица", "Количество", "Назначение"],
    [
        ["users", "110", "учётные записи, роли, хеши паролей"],
        ["barbers", "100", "5 активных мастеров + архивные"],
        ["services", "100", "8 активных услуг + архивные"],
        ["appointments", "126", "журнал записи, статусы, стоимость"],
    ],
    [4, 3, 9],
)

# ------------------------- 4 -------------------------
h("4. Архитектура приложения", 1)
p("Приложение построено по трёхслойной архитектуре: Avalonia UI, прикладные сервисы и "
  "правила, доступ к данным через Npgsql.")
image("images/architecture.png", 16.5, "Рисунок 2 — Архитектура приложения")
p("Ключевые компоненты: AuthService, BookingRules, Validator, PasswordHasher, "
  "ExcelExportService, PdfExportService, репозитории, DatabaseBootstrapper. Пароли хранятся "
  "как PBKDF2-SHA256 с солью; SQL-запросы параметризованы; роли проверяются в интерфейсе, "
  "сервисах и БД.")

# ------------------------- 5 -------------------------
h("5. Реализация основных функций", 1)
p("Интерфейс — русскоязычный, тёмная тема с золотыми акцентами, навигация зависит от роли.")

h("5.1. Вход, регистрация, роли", 2)
p("Регистрация создаёт клиента; вход проверяет PBKDF2-хеш и активность учётной записи. "
  "Администратор управляет пользователями, менеджер — записями и справочниками, клиент "
  "видит только свои визиты.")
image("01-login.png", 15.5, "Рисунок 3 — Экран входа")

h("5.2. Панель и журнал записей", 2)
p("Панель показывает записи на сегодня, выручку, ожидающие подтверждения и клиентскую базу. "
  "Журнал поддерживает поиск по нескольким полям, фильтры по статусу/дате/барберу, "
  "сортировку и экспорт отчётов.")
image("02-admin-dashboard.png", 16.0, "Рисунок 4 — Панель администратора")
image("03-appointments-admin.png", 16.0, "Рисунок 5 — Журнал записей")
image("04-appointment-dialog.png", 12.0, "Рисунок 6 — Создание записи")

h("5.3. Справочники и пользователи", 2)
p("Справочники поддерживают поиск по нескольким полям, фильтры активности и сортировку; "
  "100+ записей доступны через фильтр «Все». ID не редактируются, значения выбираются "
  "из выпадающих списков.")
image("05-barbers.png", 15.5, "Рисунок 7 — Барберы")
image("07-users.png", 15.5, "Рисунок 8 — Пользователи")

h("5.4. Отчёты Excel и PDF", 2)
p("Текущая выборка выгружается в Excel (листы «Записи» и «Сводка») и PDF (журнал A4 "
  "landscape + сводка по статусам и барберам).")
p("Проверка: Excel — 5 записей, итог 9 800 ₽; PDF — 2 страницы, 826 КБ, кириллица "
  "отображается корректно.")
image("13-pdf-report.png", 12.5, "Рисунок 9 — PDF-отчёт в просмотрщике")

# ------------------------- 6 -------------------------
h("6. Тестирование", 1)
p("Интеграционные тесты xUnit выполняются на отдельной базе barberbooking_test. "
  "Результат: 24 теста, 24 пройдены, 0 ошибок.")
table(
    ["Группа", "Тестов", "Результат"],
    [
        ["Вход, пароли, блокировка", "5", "пройдено"],
        ["Регистрация и валидация", "2", "пройдено"],
        ["Записи, слоты, конфликты", "5", "пройдено"],
        ["Права ролей", "4", "пройдено"],
        ["Удаление и защита данных", "2", "пройдено"],
        ["Домены, 100+ записей, поиск", "3", "пройдено"],
        ["Excel, PDF, профиль", "3", "пройдено"],
    ],
    [8, 3, 4],
)
p("Вручную проверены три роли, полный цикл записи, справочники, фильтры и сортировка, "
  "вход заблокированного пользователя, экспорт Excel/PDF, ограничения БД и домены. "
  "Найдено и устранено 11 дефектов, включая несовместимое свойство DataGrid, миграцию "
  "доменов с зависимостями и повторный запуск seed.")
p("Примеры отчётов: docs/examples/BarberBooking_записи_2026-12-06.xlsx и "
  "docs/examples/BarberBooking_отчёт_2026-12-06.pdf.")

# ------------------------- 7 -------------------------
h("7. Организация работы и Git", 1)
p("Проект ведётся в локальном Git-репозитории (ветка main). Коммиты отражают этапы: "
  "анализ и БД, слой данных, интерфейс, тестирование, доработка под требования практики. "
  "Ежедневный журнал — docs/11_Дневник_разработки.md.")
p("Проверка: git log --oneline --date=short --pretty=format:\"%h %ad %s\".")
p("Резервное копирование базы: bash database/04_backup.sh; восстановление — pg_restore.")

# ------------------------- 8 -------------------------
h("8. Заключение", 1)
p("В результате практики разработано приложение BarberBooking, соответствующее требованиям: "
  "реализованы роли, CRUD, поиск/фильтры/сортировка, домены и 100+ записей, защита от "
  "конфликтов, отчёты Excel и PDF, резервное копирование, тесты и документация.")
p("Собрано самостоятельное приложение BarberBooking.app для macOS (Apple Silicon), которое "
  "запускается двойным щелчком, создаёт базу при первом запуске и не требует установленного "
  ".NET. Исходный код, SQL, тесты и документация ведутся в Git.")
p("Ограничения: один салон, фиксированная сетка времени, отсутствие онлайн-оплаты, "
  "уведомлений и серверной части; pgAdmin на тестовом Mac не установлен (проверка через psql).")

# ------------------------- приложение -------------------------
doc.add_page_break()
h("Приложение А. Учётные записи и запуск", 1)
table(
    ["Роль", "Логин", "Пароль"],
    [
        ["Администратор", "admin", "Admin123!"],
        ["Менеджер", "manager", "Manager123!"],
        ["Клиент", "client", "Client123!"],
    ],
    [6, 6, 6],
)
p("Запуск: открыть Postgres.app, затем BarberBooking.app (двойной щелчок) или "
  "Запустить.command. База barberbooking создаётся автоматически; при необходимости — "
  "bash database/00_init_database.sh.")
p("Сборка: bash scripts/build-macos.sh. Тесты: dotnet test "
  "tests/BarberBooking.Tests/BarberBooking.Tests.csproj. Документация: папка docs.")

# нумерация страниц
for section in doc.sections:
    footer = section.footer
    par = footer.paragraphs[0]
    par.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = par.add_run()
    fld1 = OxmlElement("w:fldChar")
    fld1.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = "PAGE"
    fld2 = OxmlElement("w:fldChar")
    fld2.set(qn("w:fldCharType"), "end")
    run._r.append(fld1)
    run._r.append(instr)
    run._r.append(fld2)

out = os.path.join(DOCS, "Отчёт_по_практике_BarberBooking.docx")
doc.save(out)
print("saved", out, os.path.getsize(out))
