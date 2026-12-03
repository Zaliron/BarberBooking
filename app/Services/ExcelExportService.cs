using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BarberBooking.Models;
using ClosedXML.Excel;

namespace BarberBooking.Services;

/// <summary>Экспорт журнала записей в Excel (ClosedXML).</summary>
public static class ExcelExportService
{
    private static readonly XLColor Gold = XLColor.FromHtml("#C8A45C");
    private static readonly XLColor GoldLight = XLColor.FromHtml("#F3E8D2");
    private static readonly XLColor Ink = XLColor.FromHtml("#1A1A1A");
    private static readonly XLColor Muted = XLColor.FromHtml("#6E6A63");
    private static readonly XLColor Line = XLColor.FromHtml("#E2DBCB");
    private static readonly XLColor Zebra = XLColor.FromHtml("#FAF7F1");

    public static void ExportAppointments(IReadOnlyCollection<Appointment> appointments,
        string filePath, string subtitle)
    {
        var rows = appointments.OrderBy(a => a.StartsAt).ToList();

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Записи");
        sheet.ShowGridLines = false;

        // Заголовок
        sheet.Range(1, 1, 1, 10).Merge();
        var titleCell = sheet.Cell(1, 1);
        titleCell.Value = "BARBERBOOKING — ЖУРНАЛ ЗАПИСЕЙ";
        titleCell.Style.Font.Bold = true;
        titleCell.Style.Font.FontSize = 16;
        titleCell.Style.Font.FontColor = Ink;
        titleCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Row(1).Height = 28;

        sheet.Range(2, 1, 2, 10).Merge();
        var subtitleCell = sheet.Cell(2, 1);
        subtitleCell.Value = $"{subtitle} · сформировано {DateTime.Now:dd.MM.yyyy HH:mm} · записей: {rows.Count}";
        subtitleCell.Style.Font.FontSize = 10;
        subtitleCell.Style.Font.FontColor = Muted;
        sheet.Row(2).Height = 18;

        // Шапка таблицы
        var headers = new[]
        {
            "№", "Дата", "Время", "Клиент", "Телефон", "Барбер", "Услуга", "Стоимость, ₽", "Статус", "Комментарий"
        };

        const int headerRow = 4;
        for (var i = 0; i < headers.Length; i++)
        {
            var cell = sheet.Cell(headerRow, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = Gold;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.Horizontal = i is 0 or 7 ? XLAlignmentHorizontalValues.Center
                : XLAlignmentHorizontalValues.Left;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.BottomBorderColor = Gold;
        }
        sheet.Row(headerRow).Height = 22;

        // Данные
        var rowIndex = headerRow + 1;
        foreach (var appointment in rows)
        {
            var r = rowIndex;
            sheet.Cell(r, 1).Value = appointment.Id;
            sheet.Cell(r, 2).Value = appointment.StartsAt;
            sheet.Cell(r, 2).Style.DateFormat.Format = "dd.MM.yyyy";
            sheet.Cell(r, 3).Value = appointment.TimeText;
            sheet.Cell(r, 4).Value = appointment.ClientName;
            sheet.Cell(r, 5).Value = appointment.ClientPhone ?? string.Empty;
            sheet.Cell(r, 6).Value = appointment.BarberName;
            sheet.Cell(r, 7).Value = appointment.ServiceName;
            sheet.Cell(r, 8).Value = appointment.Price;
            sheet.Cell(r, 8).Style.NumberFormat.Format = "#,##0";
            sheet.Cell(r, 9).Value = appointment.Status;
            sheet.Cell(r, 10).Value = appointment.Comment ?? string.Empty;

            sheet.Range(r, 1, r, 10).Style.Border.BottomBorder = XLBorderStyleValues.Hair;
            sheet.Range(r, 1, r, 10).Style.Border.BottomBorderColor = Line;

            if ((r - headerRow) % 2 == 0)
            {
                sheet.Range(r, 1, r, 10).Style.Fill.BackgroundColor = Zebra;
            }

            if (appointment.IsCancelled)
            {
                sheet.Range(r, 1, r, 10).Style.Font.FontColor = Muted;
            }

            sheet.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            sheet.Cell(r, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            rowIndex++;
        }

        // Итоги
        var totalRow = rowIndex;
        var total = rows.Where(a => !a.IsCancelled).Sum(a => a.Price);
        sheet.Range(totalRow, 1, totalRow, 7).Merge();
        var totalLabel = sheet.Cell(totalRow, 1);
        totalLabel.Value = $"ИТОГО (без отменённых записей) · {rows.Count} записей";
        totalLabel.Style.Font.Bold = true;
        totalLabel.Style.Font.FontColor = Ink;
        totalLabel.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

        sheet.Cell(totalRow, 8).Value = total;
        sheet.Cell(totalRow, 8).Style.NumberFormat.Format = "#,##0";
        sheet.Cell(totalRow, 8).Style.Font.Bold = true;
        sheet.Range(totalRow, 1, totalRow, 10).Style.Fill.BackgroundColor = GoldLight;
        sheet.Range(totalRow, 1, totalRow, 10).Style.Border.TopBorder = XLBorderStyleValues.Thin;
        sheet.Range(totalRow, 1, totalRow, 10).Style.Border.TopBorderColor = Gold;
        sheet.Row(totalRow).Height = 22;

        if (rows.Count > 0)
        {
            sheet.Range(headerRow, 1, totalRow - 1, 10).SetAutoFilter();
        }

        sheet.SheetView.FreezeRows(headerRow);
        sheet.Column(1).Width = 6;
        sheet.Column(2).Width = 12;
        sheet.Column(3).Width = 13;
        sheet.Column(4).Width = 26;
        sheet.Column(5).Width = 18;
        sheet.Column(6).Width = 22;
        sheet.Column(7).Width = 30;
        sheet.Column(8).Width = 14;
        sheet.Column(9).Width = 15;
        sheet.Column(10).Width = 32;

        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.FitToPages(1, 0);
        sheet.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);

        BuildSummarySheet(workbook, rows);

        workbook.SaveAs(filePath);
    }

    private static void BuildSummarySheet(XLWorkbook workbook, IReadOnlyCollection<Appointment> rows)
    {
        var sheet = workbook.Worksheets.Add("Сводка");
        sheet.ShowGridLines = false;

        sheet.Cell(1, 1).Value = "СВОДКА ПО ЗАПИСЯМ";
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 14;
        sheet.Cell(1, 1).Style.Font.FontColor = Ink;

        sheet.Cell(2, 1).Value = $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}";
        sheet.Cell(2, 1).Style.Font.FontColor = Muted;

        var byStatus = rows.GroupBy(a => a.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count(),
                Sum = g.Where(a => a.Status != AppointmentStatus.Cancelled).Sum(a => a.Price)
            })
            .OrderByDescending(x => x.Count)
            .ToList();

        sheet.Cell(4, 1).Value = "Статус";
        sheet.Cell(4, 2).Value = "Записей";
        sheet.Cell(4, 3).Value = "Сумма, ₽";
        sheet.Range(4, 1, 4, 3).Style.Font.Bold = true;
        sheet.Range(4, 1, 4, 3).Style.Fill.BackgroundColor = Gold;
        sheet.Range(4, 1, 4, 3).Style.Font.FontColor = XLColor.White;

        var row = 5;
        foreach (var item in byStatus)
        {
            sheet.Cell(row, 1).Value = item.Status;
            sheet.Cell(row, 2).Value = item.Count;
            sheet.Cell(row, 3).Value = item.Sum;
            sheet.Cell(row, 3).Style.NumberFormat.Format = "#,##0";
            row++;
        }

        sheet.Cell(row, 1).Value = "Всего";
        sheet.Cell(row, 2).Value = rows.Count;
        sheet.Cell(row, 3).Value = rows.Where(a => a.Status != AppointmentStatus.Cancelled).Sum(a => a.Price);
        sheet.Cell(row, 3).Style.NumberFormat.Format = "#,##0";
        sheet.Range(row, 1, row, 3).Style.Font.Bold = true;
        sheet.Range(row, 1, row, 3).Style.Fill.BackgroundColor = GoldLight;

        var barberRow = row + 3;
        sheet.Cell(barberRow, 1).Value = "Барбер";
        sheet.Cell(barberRow, 2).Value = "Записей";
        sheet.Cell(barberRow, 3).Value = "Сумма, ₽";
        sheet.Range(barberRow, 1, barberRow, 3).Style.Font.Bold = true;
        sheet.Range(barberRow, 1, barberRow, 3).Style.Fill.BackgroundColor = Gold;
        sheet.Range(barberRow, 1, barberRow, 3).Style.Font.FontColor = XLColor.White;

        var bRow = barberRow + 1;
        foreach (var group in rows.GroupBy(a => a.BarberName).OrderByDescending(g => g.Count()))
        {
            sheet.Cell(bRow, 1).Value = group.Key;
            sheet.Cell(bRow, 2).Value = group.Count();
            sheet.Cell(bRow, 3).Value = group.Where(a => a.Status != AppointmentStatus.Cancelled).Sum(a => a.Price);
            sheet.Cell(bRow, 3).Style.NumberFormat.Format = "#,##0";
            bRow++;
        }

        sheet.Column(1).Width = 34;
        sheet.Column(2).Width = 12;
        sheet.Column(3).Width = 16;
    }
}
