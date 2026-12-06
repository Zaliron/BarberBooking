using System;
using System.IO;
using System.Text;
using System.Linq;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Services;
using ClosedXML.Excel;
using Npgsql;
using Xunit;

namespace BarberBooking.Tests;

[Collection("Database")]
public sealed class BookingIntegrationTests
{
    private static UserAccount Actor(string login, string password)
        => UserRepository.Authenticate(login, password, out _)
           ?? throw new InvalidOperationException($"Не удалось войти как {login}");

    private static UserAccount Admin => Actor("admin", "Admin123!");
    private static UserAccount Manager => Actor("manager", "Manager123!");
    private static UserAccount DemoClient => Actor("client", "Client123!");

    private static string Unique(string prefix) => prefix + "." + Guid.NewGuid().ToString("N")[..8];

    private static UserAccount NewClient()
        => UserRepository.RegisterClient(Unique("client"), "Тестовый Клиент", "+7 900 000-00-00", null, "Test12345");

    private static Barber NewBarber()
    {
        var admin = Admin;
        var id = BarberRepository.Create(admin, Unique("Барбер"), "+7 900 000-00-01", "Тест", 1);
        return BarberRepository.GetById(id)!;
    }

    private static Service NewService()
    {
        var admin = Admin;
        var id = ServiceRepository.Create(admin, Unique("Услуга"), "Тестовая услуга", 1000m, 60);
        return ServiceRepository.GetById(id)!;
    }

    private static DateTime FutureSlot(int daysFromNow, int hour) =>
        DateTime.Today.AddDays(daysFromNow).AddHours(hour);

    // ---------------------------------------------------------------- вход

    [Fact]
    public void DemoAccounts_LoginWithDocumentedPasswords()
    {
        var admin = Actor("admin", "Admin123!");
        var manager = Actor("manager", "Manager123!");
        var client = Actor("client", "Client123!");

        Assert.Equal(RoleIds.Admin, admin.RoleId);
        Assert.Equal(RoleIds.Manager, manager.RoleId);
        Assert.Equal(RoleIds.Client, client.RoleId);
        Assert.True(admin.IsActive && manager.IsActive && client.IsActive);
    }

    [Fact]
    public void WrongPassword_IsRejectedWithMessage()
    {
        var user = UserRepository.Authenticate("admin", "WrongPass123", out var error);

        Assert.Null(user);
        Assert.Equal("Неверный логин или пароль.", error);
    }

    [Fact]
    public void BlockedAccount_CannotLogin()
    {
        var client = NewClient();
        try
        {
            Db.Execute("UPDATE users SET is_active = false WHERE id = @id", Db.BigInt("@id", client.Id));

            var user = UserRepository.Authenticate(client.Login, "Test12345", out var error);

            Assert.Null(user);
            Assert.Contains("заблокирована", error);
        }
        finally
        {
            Db.Execute("UPDATE users SET is_active = true WHERE id = @id", Db.BigInt("@id", client.Id));
        }
    }

    // ---------------------------------------------------------------- пароли

    [Fact]
    public void Passwords_AreStoredAsSaltedPbkdf2Hashes()
    {
        var first = NewClient();
        var second = NewClient();

        var hashes = Db.Query(
            "SELECT password_salt, password_hash FROM users WHERE id IN (@a, @b) ORDER BY id",
            reader => (Salt: reader.GetFieldValue<byte[]>(0), Hash: reader.GetFieldValue<byte[]>(1)),
            Db.BigInt("@a", first.Id), Db.BigInt("@b", second.Id));

        Assert.Equal(2, hashes.Count);
        Assert.All(hashes, item => Assert.Equal(32, item.Hash.Length));
        Assert.All(hashes, item => Assert.Equal(16, item.Salt.Length));
        Assert.NotEqual(hashes[0].Hash, hashes[1].Hash); // одинаковая соль не используется

        Assert.True(PasswordHasher.Verify("Test12345", hashes[0].Salt, hashes[0].Hash));
        Assert.False(PasswordHasher.Verify("WrongPass1", hashes[0].Salt, hashes[0].Hash));
    }

    [Fact]
    public void ChangeOwnPassword_RequiresCurrentPassword_AndWorks()
    {
        var client = NewClient();

        Assert.Throws<ValidationException>(() =>
            UserRepository.ChangeOwnPassword(client.Id, "NotMyPass1", "NewPass123"));

        UserRepository.ChangeOwnPassword(client.Id, "Test12345", "NewPass123");

        Assert.Null(UserRepository.Authenticate(client.Login, "Test12345", out _));
        Assert.NotNull(UserRepository.Authenticate(client.Login, "NewPass123", out _));
    }

    // ---------------------------------------------------------------- регистрация

    [Fact]
    public void Registration_CreatesClientAccount_AndRejectsDuplicateLogin()
    {
        var login = Unique("reg");
        var user = UserRepository.RegisterClient(login, "Новый Клиент", "+7 900 111-22-33", "new@example.com", "Pass12345");

        Assert.Equal(RoleIds.Client, user.RoleId);
        Assert.True(user.IsActive);

        Assert.Throws<ValidationException>(() =>
            UserRepository.RegisterClient(login, "Другой Клиент", null, null, "Pass12345"));
    }

    [Fact]
    public void Registration_ValidatesInput()
    {
        Assert.Throws<ValidationException>(() =>
            UserRepository.RegisterClient("ab", "Клиент", null, null, "Pass12345"));

        Assert.Throws<ValidationException>(() =>
            UserRepository.RegisterClient(Unique("weak"), "Клиент", null, null, "short"));

        Assert.Throws<ValidationException>(() =>
            UserRepository.RegisterClient(Unique("bad"), "Клиент", "не телефон", null, "Pass12345"));
    }

    // ---------------------------------------------------------------- записи и конфликты

    [Fact]
    public void CreateAppointment_Works_AndConflictIsRejected()
    {
        var barber = NewBarber();
        var service = NewService();
        var clientA = NewClient();
        var clientB = NewClient();
        var start = FutureSlot(40, 10);

        var id = AppointmentRepository.Create(Admin, clientA.Id, barber.Id, service.Id,
            start, AppointmentStatus.Pending, "Проверка конфликта");

        var created = AppointmentRepository.GetById(id);
        Assert.NotNull(created);
        Assert.Equal(1000m, created!.Price);
        Assert.Equal(60, created.DurationMinutes);
        Assert.Equal(start, created.StartsAt);

        var conflict = Assert.Throws<ValidationException>(() =>
            AppointmentRepository.Create(Admin, clientB.Id, barber.Id, service.Id,
                start.AddMinutes(30), AppointmentStatus.Pending, null));

        Assert.Contains("занято", conflict.Message);
    }

    [Fact]
    public void ClientDoubleBooking_IsRejected()
    {
        var barberA = NewBarber();
        var barberB = NewBarber();
        var service = NewService();
        var client = NewClient();
        var start = FutureSlot(41, 12);

        AppointmentRepository.Create(Admin, client.Id, barberA.Id, service.Id,
            start, AppointmentStatus.Pending, null);

        var conflict = Assert.Throws<ValidationException>(() =>
            AppointmentRepository.Create(Admin, client.Id, barberB.Id, service.Id,
                start, AppointmentStatus.Pending, null));

        Assert.Contains("У клиента уже есть запись", conflict.Message);
    }

    [Fact]
    public void DatabaseExclusionConstraint_BlocksOverlappingRows()
    {
        var barber = NewBarber();
        var service = NewService();
        var clientA = NewClient();
        var clientB = NewClient();
        var start = FutureSlot(42, 14);

        AppointmentRepository.Create(Admin, clientA.Id, barber.Id, service.Id,
            start, AppointmentStatus.Pending, null);

        var error = Assert.Throws<PostgresException>(() => Db.Execute(@"
INSERT INTO appointments (client_id, barber_id, service_id, starts_at, duration_minutes, price, status)
VALUES (@c, @b, @s, @t, 60, 1000, 'Ожидает')",
            Db.BigInt("@c", clientB.Id),
            Db.BigInt("@b", barber.Id),
            Db.BigInt("@s", service.Id),
            Db.Timestamp("@t", start.AddMinutes(30))));

        Assert.Equal("23P01", error.SqlState);
        Assert.Equal("ex_appointments_barber_slot", error.ConstraintName);
    }

    [Fact]
    public void AppointmentTime_IsValidated()
    {
        var barber = NewBarber();
        var service = NewService();
        var client = NewClient();

        Assert.Throws<ValidationException>(() =>
            AppointmentRepository.Create(Admin, client.Id, barber.Id, service.Id,
                FutureSlot(43, 10).AddMinutes(15), AppointmentStatus.Pending, null));

        Assert.Throws<ValidationException>(() =>
            AppointmentRepository.Create(Admin, client.Id, barber.Id, service.Id,
                FutureSlot(43, 21), AppointmentStatus.Pending, null));

        Assert.Throws<ValidationException>(() =>
            AppointmentRepository.Create(Admin, client.Id, barber.Id, service.Id,
                DateTime.Today.AddDays(-1).AddHours(10), AppointmentStatus.Pending, null));
    }

    [Fact]
    public void FreeSlots_ExcludeBookedTime()
    {
        var barber = NewBarber();
        var service = NewService();
        var client = NewClient();
        var day = DateTime.Today.AddDays(44);
        var start = day.AddHours(11);

        AppointmentRepository.Create(Admin, client.Id, barber.Id, service.Id,
            start, AppointmentStatus.Pending, null);

        var slots = AppointmentRepository.GetFreeSlots(barber.Id, day, service.DurationMinutes);

        Assert.DoesNotContain(start, slots);
        Assert.Contains(day.AddHours(12), slots);
        Assert.All(slots, slot => Assert.True(slot >= day.AddHours(9) && slot < day.AddHours(20)));
    }

    // ---------------------------------------------------------------- роли

    [Fact]
    public void Client_CannotBookForAnotherPerson_OrChangeStatus()
    {
        var barber = NewBarber();
        var service = NewService();
        var clientA = NewClient();
        var clientB = NewClient();

        Assert.Throws<ValidationException>(() =>
            AppointmentRepository.Create(clientA, clientB.Id, barber.Id, service.Id,
                FutureSlot(45, 9), AppointmentStatus.Pending, null));

        var id = AppointmentRepository.Create(clientA, clientA.Id, barber.Id, service.Id,
            FutureSlot(45, 10), AppointmentStatus.Pending, null);

        Assert.Throws<ValidationException>(() =>
            AppointmentRepository.ChangeStatus(clientA, id, AppointmentStatus.Confirmed));
    }

    [Fact]
    public void Manager_CanConfirmAppointment_ButCannotManageUsers()
    {
        var manager = Manager;
        var barber = NewBarber();
        var service = NewService();
        var client = NewClient();

        var id = AppointmentRepository.Create(manager, client.Id, barber.Id, service.Id,
            FutureSlot(46, 12), AppointmentStatus.Pending, null);

        AppointmentRepository.ChangeStatus(manager, id, AppointmentStatus.Confirmed);
        Assert.Equal(AppointmentStatus.Confirmed, AppointmentRepository.GetById(id)!.Status);

        AppointmentRepository.ChangeStatus(manager, id, AppointmentStatus.Completed);
        Assert.Equal(AppointmentStatus.Completed, AppointmentRepository.GetById(id)!.Status);

        Assert.Throws<ValidationException>(() =>
            UserRepository.Create(manager, Unique("hacker"), "Хакер", null, null, "Pass12345",
                RoleIds.Admin, true));
    }

    [Fact]
    public void Client_CanCancelOwnAppointment_ButNotOthers()
    {
        var barber = NewBarber();
        var service = NewService();
        var owner = NewClient();
        var stranger = NewClient();
        var id = AppointmentRepository.Create(owner, owner.Id, barber.Id, service.Id,
            FutureSlot(47, 13), AppointmentStatus.Pending, null);

        Assert.Throws<ValidationException>(() =>
            AppointmentRepository.Cancel(stranger, id));

        AppointmentRepository.Cancel(owner, id);
        Assert.Equal(AppointmentStatus.Cancelled, AppointmentRepository.GetById(id)!.Status);
    }

    [Fact]
    public void DeletedServiceOrBarberInUse_IsProtected()
    {
        var admin = Admin;
        var barber = NewBarber();
        var service = NewService();
        var client = NewClient();

        AppointmentRepository.Create(admin, client.Id, barber.Id, service.Id,
            FutureSlot(48, 15), AppointmentStatus.Pending, null);

        Assert.Throws<ValidationException>(() => ServiceRepository.Delete(admin, service.Id));
        Assert.Throws<ValidationException>(() => BarberRepository.Delete(admin, barber.Id));
    }

    [Fact]
    public void Admin_CannotDeleteSelf_AndBlockedDeleteIsReported()
    {
        var admin = Admin;

        Assert.Throws<ValidationException>(() => UserRepository.Delete(admin, admin.Id));
    }

    // ---------------------------------------------------------------- выборки и экспорт

    [Fact]
    public void Search_FiltersByStatusAndSortsByPrice()
    {
        var admin = Admin;
        var filter = new AppointmentFilter
        {
            IncludePast = true,
            Status = AppointmentStatus.Completed,
            Sort = "price_desc",
            Limit = 500
        };

        var rows = AppointmentRepository.Search(admin, filter);

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.Equal(AppointmentStatus.Completed, row.Status));
        Assert.Equal(rows.OrderByDescending(r => r.Price).Select(r => r.Price), rows.Select(r => r.Price));
    }

    [Fact]
    public void ExcelExport_CreatesWorkbookWithDataAndSummary()
    {
        var admin = Admin;
        var rows = AppointmentRepository.Search(admin, new AppointmentFilter { IncludePast = true, Limit = 50 });
        Assert.NotEmpty(rows);

        var path = Path.Combine(Path.GetTempPath(), $"barberbooking_test_{Guid.NewGuid():N}.xlsx");
        try
        {
            ExcelExportService.ExportAppointments(rows, path, "Тестовая выгрузка");

            Assert.True(File.Exists(path));

            using var workbook = new XLWorkbook(path);
            Assert.Contains("Записи", workbook.Worksheets.Select(s => s.Name));
            Assert.Contains("Сводка", workbook.Worksheets.Select(s => s.Name));
            Assert.Equal("№", workbook.Worksheet("Записи").Cell(4, 1).GetString());
            Assert.Equal(rows.Count, workbook.Worksheet("Записи").LastRowUsed()!.RowNumber() - 5);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Seed_ContainsAtLeast100RowsInCoreTables()
    {
        Assert.True(Convert.ToInt64(Db.Scalar("SELECT count(*) FROM users")) >= 100);
        Assert.True(Convert.ToInt64(Db.Scalar("SELECT count(*) FROM barbers")) >= 100);
        Assert.True(Convert.ToInt64(Db.Scalar("SELECT count(*) FROM services")) >= 100);
        Assert.True(Convert.ToInt64(Db.Scalar("SELECT count(*) FROM appointments")) >= 100);
    }

    [Fact]
    public void Schema_UsesPostgresDomains()
    {
        var columns = Db.Query(
            @"SELECT table_name || '.' || column_name || '=' || domain_name
              FROM information_schema.columns
              WHERE table_schema = 'public' AND domain_name IS NOT NULL",
            reader => reader.GetString(0));

        Assert.Contains("users.login=login_domain", columns);
        Assert.Contains("appointments.status=appointment_status_domain", columns);
        Assert.Contains("appointments.price=price_domain", columns);
        Assert.Contains("services.duration_minutes=duration_domain", columns);
    }

    [Fact]
    public void PdfExport_CreatesPdfDocument()
    {
        var rows = AppointmentRepository.Search(Admin, new AppointmentFilter
        {
            IncludePast = true,
            Limit = 10
        });
        Assert.NotEmpty(rows);

        var path = Path.Combine(Path.GetTempPath(), $"barberbooking_test_{Guid.NewGuid():N}.pdf");
        try
        {
            PdfExportService.ExportAppointments(rows, path, "Тестовая выгрузка PDF");

            Assert.True(File.Exists(path));
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 2000);
            Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void CatalogSearch_FindsBySecondaryFields()
    {
        var barber = NewBarber();
        var service = NewService();
        var client = NewClient();

        UserRepository.UpdateProfile(client.Id, "Клиент Поиск", "+7 900 123-45-67", "search@example.com");

        Assert.Contains(BarberRepository.Search("000-00-01", false), b => b.Id == barber.Id);
        Assert.Contains(ServiceRepository.Search("Тестовая услуга", false), s => s.Id == service.Id);
        Assert.Contains(UserRepository.Search("search@example.com", null), u => u.Id == client.Id);
    }

    [Fact]
    public void ProfileUpdate_ChangesPersonalData()
    {
        var client = NewClient();

        UserRepository.UpdateProfile(client.Id, "Обновлённое Имя", "+7 900 123-45-67", "updated@example.com");

        var updated = UserRepository.GetById(client.Id)!;
        Assert.Equal("Обновлённое Имя", updated.FullName);
        Assert.Equal("+7 900 123-45-67", updated.Phone);
        Assert.Equal("updated@example.com", updated.Email);
    }

    // ---------------------------------------------------------------- импорт, макросы, мониторинг

    [Fact]
    public void ImportClients_ParsesValidRows_SkipsDuplicatesAndInvalidData()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var path = Path.Combine(Path.GetTempPath(), $"barberbooking_import_{suffix}.xlsx");

        try
        {
            using (var workbook = new XLWorkbook())
            {
                var sheet = workbook.Worksheets.Add("Клиенты");
                var headers = new[] { "ФИО", "Телефон", "Email", "Логин", "Пароль" };
                for (var c = 0; c < headers.Length; c++) sheet.Cell(1, c + 1).Value = headers[c];

                sheet.Cell(2, 1).Value = "Импорт Клиент Один";
                sheet.Cell(2, 2).Value = "+7 900 111-22-33";
                sheet.Cell(2, 3).Value = $"import1.{suffix}@example.ru";
                sheet.Cell(2, 4).Value = $"import1.{suffix}";
                sheet.Cell(2, 5).Value = "Import123!";

                sheet.Cell(3, 1).Value = "Импорт Клиент Два";
                sheet.Cell(3, 2).Value = "+7 900 222-33-44";
                sheet.Cell(3, 3).Value = "";
                sheet.Cell(3, 4).Value = $"import2.{suffix}";
                sheet.Cell(3, 5).Value = "";

                sheet.Cell(4, 1).Value = "Плохой Телефон";
                sheet.Cell(4, 2).Value = "не телефон";
                sheet.Cell(4, 3).Value = "";
                sheet.Cell(4, 4).Value = $"import3.{suffix}";
                sheet.Cell(4, 5).Value = "Import123!";

                sheet.Cell(5, 1).Value = "Дубликат Логина";
                sheet.Cell(5, 2).Value = "+7 900 333-44-55";
                sheet.Cell(5, 3).Value = "";
                sheet.Cell(5, 4).Value = "admin";
                sheet.Cell(5, 5).Value = "Import123!";

                workbook.SaveAs(path);
            }

            var preview = ImportService.Preview(path);
            Assert.Equal(4, preview.Total);
            Assert.Equal(2, preview.Valid);
            Assert.Equal(2, preview.Invalid);

            var result = ImportService.Import(preview, Admin);
            Assert.Equal(2, result.Imported);
            Assert.Equal(2, result.Skipped);

            var first = preview.Rows.Single(r => r.Login == $"import1.{suffix}");
            var second = preview.Rows.Single(r => r.Login == $"import2.{suffix}");
            Assert.NotNull(UserRepository.Authenticate(first.Login, first.Password, out _));
            Assert.NotNull(UserRepository.Authenticate(second.Login, second.Password, out _));

            foreach (var row in new[] { first, second })
                Db.Execute("DELETE FROM users WHERE login = @login", Db.Text("@login", row.Login));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void ImportTemplate_HasRequiredHeaders()
    {
        var path = Path.Combine(Path.GetTempPath(), $"barberbooking_template_{Guid.NewGuid():N}.xlsx");
        try
        {
            ImportService.CreateTemplate(path);
            using var workbook = new XLWorkbook(path);
            var sheet = workbook.Worksheet(1);
            Assert.Equal("ФИО", sheet.Cell(1, 1).GetString());
            Assert.Equal("Телефон", sheet.Cell(1, 2).GetString());
            Assert.Equal("Email", sheet.Cell(1, 3).GetString());
            Assert.Equal("Логин", sheet.Cell(1, 4).GetString());
            Assert.Equal("Пароль", sheet.Cell(1, 5).GetString());
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Macros_ConfirmPending_ClosePast_AndWriteLog()
    {
        var admin = Admin;

        var affected = MacroRepository.Run(admin, "confirm_pending", null);
        Assert.True(affected >= 0);
        Assert.Equal(0, Convert.ToInt64(Db.Scalar(
            "SELECT count(*) FROM appointments WHERE status = 'Ожидает' AND starts_at >= localtimestamp(0)")));

        var closed = MacroRepository.Run(admin, "close_past", null);
        Assert.True(closed >= 0);

        var log = MacroRepository.GetLog(10);
        Assert.Contains(log, item => item.Code == "confirm_pending");
        Assert.Contains(log, item => item.Code == "close_past");
    }

    [Fact]
    public void Monitoring_ReportsServerSessionsAndTableSizes()
    {
        var info = MonitoringRepository.GetServerInfo();
        Assert.Contains("PostgreSQL", info.Version);
        Assert.Equal(DatabaseFixture.TestDatabase, info.Database);
        Assert.True(info.MaxConnections > 0);
        Assert.True(info.Connections > 0);

        var sessions = MonitoringRepository.GetSessions();
        Assert.NotEmpty(sessions);

        var tables = MonitoringRepository.GetTableStats();
        Assert.Contains(tables, t => t.TableName == "users");
        Assert.Contains(tables, t => t.TableName == "appointments");
    }
}
