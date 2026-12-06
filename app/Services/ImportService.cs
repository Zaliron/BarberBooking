using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using ClosedXML.Excel;
using Npgsql;

namespace BarberBooking.Services;

/// <summary>
/// Импорт клиентов из Excel/CSV: разбор, проверка по доменам, предпросмотр
/// и параметризованная вставка в users с хешированием пароля.
/// </summary>
public static class ImportService
{
    private static readonly string[] NameAliases = { "фио", "фис", "fullname", "имя", "клиент" };
    private static readonly string[] PhoneAliases = { "телефон", "phone", "тел", "мобильный" };
    private static readonly string[] EmailAliases = { "email", "почта", "электроннаяпочта", "элпочта" };
    private static readonly string[] LoginAliases = { "логин", "login", "имяпользователя" };
    private static readonly string[] PasswordAliases = { "пароль", "password", "парольвременный" };

    public static ImportPreview Preview(string path)
    {
        if (!File.Exists(path))
            throw new ValidationException("Файл не найден. Выберите файл Excel или CSV.");

        var extension = Path.GetExtension(path).ToLowerInvariant();
        var raw = extension switch
        {
            ".xlsx" or ".xlsm" => ReadExcel(path),
            ".csv" or ".txt" => ReadCsv(path),
            _ => throw new ValidationException("Поддерживаются файлы .xlsx и .csv.")
        };

        if (raw.Count == 0)
            throw new ValidationException("В файле нет строк с данными.");

        var header = raw[0];
        var map = BuildMap(header);
        if (!map.ContainsKey("name") || !map.ContainsKey("login"))
            throw new ValidationException(
                "В первой строке нужны заголовки «ФИО» и «Логин». Остальные колонки: «Телефон», «Email», «Пароль».");

        var existing = new HashSet<string>(
            Db.Query("SELECT login FROM users", r => r.GetString(0)),
            StringComparer.OrdinalIgnoreCase);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var preview = new ImportPreview { FileName = Path.GetFileName(path) };

        for (var i = 1; i < raw.Count; i++)
        {
            var cells = raw[i];
            if (cells.All(string.IsNullOrWhiteSpace)) continue;

            var row = new ImportRow
            {
                RowNumber = i + 1,
                FullName = Cell(cells, map, "name"),
                Phone = Cell(cells, map, "phone"),
                Email = Cell(cells, map, "email"),
                Login = Cell(cells, map, "login"),
                Password = Cell(cells, map, "password")
            };

            try
            {
                row.FullName = Validator.FullName(row.FullName);
                row.Phone = Validator.Phone(row.Phone) ?? "";
                row.Email = Validator.Email(row.Email) ?? "";
                row.Login = Validator.Login(row.Login);

                if (string.IsNullOrWhiteSpace(row.Password))
                    row.Password = GeneratePassword();
                else
                    row.Password = Validator.Password(row.Password);

                if (existing.Contains(row.Login))
                    throw new ValidationException("Пользователь с таким логином уже существует.");
                if (!seen.Add(row.Login))
                    throw new ValidationException("Логин повторяется внутри файла.");

                row.IsValid = true;
            }
            catch (ValidationException ex)
            {
                row.IsValid = false;
                row.ErrorText = ex.Message;
            }

            preview.Rows.Add(row);
        }

        if (preview.Rows.Count == 0)
            throw new ValidationException("В файле нет заполненных строк.");

        return preview;
    }

    public static ImportResult Import(ImportPreview preview, UserAccount actor)
    {
        if (!actor.IsAdmin)
            throw new ValidationException("Недостаточно прав: импорт доступен только администратору.");

        var result = new ImportResult { Total = preview.Rows.Count };

        using var connection = Db.Open();
        foreach (var row in preview.Rows)
        {
            if (!row.IsValid)
            {
                result.Skipped++;
                result.Errors.Add($"Строка {row.RowNumber}: {row.ErrorText}");
                continue;
            }

            var (salt, hash) = PasswordHasher.Create(row.Password);
            try
            {
                using var command = new NpgsqlCommand(@"
INSERT INTO users (login, full_name, phone, email, password_hash, password_salt, role_id, is_active)
VALUES (@login, @name, @phone, @email, @hash, @salt, 3, true)", connection);

                command.Parameters.Add(Db.Text("@login", row.Login));
                command.Parameters.Add(Db.Text("@name", row.FullName));
                command.Parameters.Add(Db.Text("@phone", string.IsNullOrWhiteSpace(row.Phone) ? null : row.Phone));
                command.Parameters.Add(Db.Text("@email", string.IsNullOrWhiteSpace(row.Email) ? null : row.Email));
                command.Parameters.Add(Db.Bytes("@hash", hash));
                command.Parameters.Add(Db.Bytes("@salt", salt));
                command.ExecuteNonQuery();

                result.Imported++;
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                row.IsValid = false;
                row.ErrorText = "Логин уже существует (конфликт уникальности).";
                result.Skipped++;
                result.Errors.Add($"Строка {row.RowNumber}: {row.ErrorText}");
            }
            catch (PostgresException ex)
            {
                row.IsValid = false;
                row.ErrorText = ex.MessageText;
                result.Skipped++;
                result.Errors.Add($"Строка {row.RowNumber}: {ex.MessageText}");
            }
        }

        Logger.Info($"Импорт клиентов: файл {preview.FileName}, вставлено {result.Imported} из {result.Total}");
        return result;
    }

    /// <summary>Шаблон Excel с заголовками и тремя примерами строк.</summary>
    public static void CreateTemplate(string path)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Клиенты");

        var headers = new[] { "ФИО", "Телефон", "Email", "Логин", "Пароль" };
        for (var c = 0; c < headers.Length; c++)
        {
            var cell = sheet.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#C8A45C");
            cell.Style.Font.FontColor = XLColor.FromHtml("#141414");
        }

        var examples = new[]
        {
            new[] { "Иванов Иван Иванович", "+7 900 111-22-33", "ivanov@example.ru", "ivanov", "Client123!" },
            new[] { "Петрова Анна Сергеевна", "+7 900 222-33-44", "petrova@example.ru", "petrova", "Client123!" },
            new[] { "Сидоров Пётр Алексеевич", "+7 900 333-44-55", "", "sidorov", "" }
        };

        for (var r = 0; r < examples.Length; r++)
            for (var c = 0; c < examples[r].Length; c++)
                sheet.Cell(r + 2, c + 1).Value = examples[r][c];

        sheet.Column(1).Width = 32;
        sheet.Column(2).Width = 20;
        sheet.Column(3).Width = 26;
        sheet.Column(4).Width = 18;
        sheet.Column(5).Width = 18;
        sheet.Range("A1:E1").SetAutoFilter();

        workbook.SaveAs(path);
        Logger.Info($"Создан шаблон импорта: {path}");
    }

    private static List<string[]> ReadExcel(string path)
    {
        using var workbook = new XLWorkbook(path);
        var sheet = workbook.Worksheets.FirstOrDefault()
                    ?? throw new ValidationException("В книге Excel нет листов.");

        var range = sheet.RangeUsed();
        if (range is null) return new List<string[]>();

        var rows = new List<string[]>();
        var firstRow = range.FirstRow().RowNumber();
        var lastRow = range.LastRow().RowNumber();
        var firstCol = range.FirstColumn().ColumnNumber();
        var lastCol = range.LastColumn().ColumnNumber();

        for (var r = firstRow; r <= lastRow; r++)
        {
            var values = new List<string>();
            for (var c = firstCol; c <= lastCol; c++)
                values.Add(sheet.Cell(r, c).GetFormattedString().Trim());
            rows.Add(values.ToArray());
        }

        return rows;
    }

    private static List<string[]> ReadCsv(string path)
    {
        var lines = File.ReadAllLines(path, Encoding.UTF8)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        if (lines.Count == 0) return new List<string[]>();

        var delimiter = new[] { ';', ',', '\t' }
            .OrderByDescending(d => lines[0].Count(ch => ch == d))
            .First();

        return lines.Select(line => ParseCsvLine(line, delimiter)).ToList();
    }

    private static string[] ParseCsvLine(string line, char delimiter)
    {
        var values = new List<string>();
        var current = new StringBuilder();
        var quoted = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (ch == delimiter && !quoted)
            {
                values.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        values.Add(current.ToString().Trim());
        return values.ToArray();
    }

    private static Dictionary<string, int> BuildMap(string[] header)
    {
        var map = new Dictionary<string, int>();
        for (var i = 0; i < header.Length; i++)
        {
            var key = Normalize(header[i]);
            if (key.Length == 0) continue;

            if (NameAliases.Contains(key)) map.TryAdd("name", i);
            else if (PhoneAliases.Contains(key)) map.TryAdd("phone", i);
            else if (EmailAliases.Contains(key)) map.TryAdd("email", i);
            else if (LoginAliases.Contains(key)) map.TryAdd("login", i);
            else if (PasswordAliases.Contains(key)) map.TryAdd("password", i);
        }

        return map;
    }

    private static string Normalize(string value)
        => new(value.Trim().ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static string Cell(string[] cells, Dictionary<string, int> map, string key)
        => map.TryGetValue(key, out var index) && index < cells.Length ? cells[index].Trim() : "";

    private static string GeneratePassword()
    {
        var digits = RandomNumberGenerator.GetInt32(100000, 999999);
        return $"Bb{digits}!";
    }
}
