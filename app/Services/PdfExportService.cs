using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BarberBooking.Models;
using SkiaSharp;

namespace BarberBooking.Services;

/// <summary>
/// Формирование PDF-отчёта по журналу записей средствами SkiaSharp
/// (SkiaSharp уже используется Avalonia, отдельная тяжёлая зависимость не нужна).
/// </summary>
public static class PdfExportService
{
    private const float PageWidth = 842f;   // A4 landscape, points
    private const float PageHeight = 595f;
    private const float Margin = 36f;
    private const float RowHeight = 20f;
    private const float HeaderRowHeight = 24f;
    private const float TableTop = 112f;
    private const float ContentBottom = PageHeight - 46f;

    private static readonly SKColor Gold = new(200, 164, 92);
    private static readonly SKColor Text = new(26, 26, 26);
    private static readonly SKColor Muted = new(110, 106, 99);
    private static readonly SKColor Line = new(225, 218, 205);
    private static readonly SKColor Zebra = new(250, 247, 241);
    private static readonly SKColor White = new(255, 255, 255);
    private static readonly SKColor Success = new(60, 130, 90);
    private static readonly SKColor Danger = new(170, 70, 70);
    private static readonly SKColor Info = new(70, 110, 150);

    private static readonly CultureInfo Ru = new("ru-RU");

    private static readonly (string Header, float Width, bool Right)[] Columns =
    {
        ("№", 30, true),
        ("Дата", 64, false),
        ("Время", 76, false),
        ("Клиент", 118, false),
        ("Телефон", 96, false),
        ("Барбер", 96, false),
        ("Услуга", 168, false),
        ("Цена, ₽", 54, true),
        ("Статус", 68, false)
    };

    public static void ExportAppointments(IReadOnlyCollection<Appointment> appointments,
        string filePath, string subtitle)
    {
        var rows = appointments.OrderBy(a => a.StartsAt).ToList();

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

        using var regular = LoadTypeface(false);
        using var bold = LoadTypeface(true);

        using var bodyPaint = Paint(regular, 8.5f, Text);
        using var smallPaint = Paint(regular, 7.5f, Muted);
        using var headerPaint = Paint(bold, 8f, White);
        using var titlePaint = Paint(bold, 17f, Text);
        using var subtitlePaint = Paint(bold, 10f, Text);
        using var footerPaint = Paint(regular, 7.5f, Muted);

        var metadata = new SKDocumentPdfMetadata
        {
            Title = "BarberBooking — журнал записей",
            Author = "BarberBooking",
            Subject = subtitle,
            Creator = "BarberBooking / SkiaSharp",
            Creation = DateTime.Now,
            Modified = DateTime.Now
        };

        using var document = SKDocument.CreatePdf(filePath, metadata);
        var pageNumber = 0;

        SKCanvas StartPage(string pageTitle, string pageSubtitle)
        {
            if (pageNumber > 0) document.EndPage();
            pageNumber++;
            var canvas = document.BeginPage(PageWidth, PageHeight);

            canvas.DrawText("BARBERBOOKING", Margin, 44, titlePaint);
            canvas.DrawText(pageTitle, Margin, 62, subtitlePaint);
            canvas.DrawText(pageSubtitle, Margin, 78, smallPaint);

            var stamp = $"сформировано {DateTime.Now:dd.MM.yyyy HH:mm}";
            canvas.DrawText(stamp, PageWidth - Margin - smallPaint.MeasureText(stamp), 44, smallPaint);

            canvas.DrawLine(Margin, 88, PageWidth - Margin, 88, new SKPaint { Color = Line, StrokeWidth = 1 });
            return canvas;
        }

        void DrawFooter(SKCanvas canvas)
        {
            canvas.DrawLine(Margin, PageHeight - 34, PageWidth - Margin, PageHeight - 34,
                new SKPaint { Color = Line, StrokeWidth = 1 });
            canvas.DrawText($"BarberBooking · {DateTime.Now:dd.MM.yyyy}", Margin, PageHeight - 18, footerPaint);
            var page = $"Страница {pageNumber}";
            canvas.DrawText(page, PageWidth - Margin - footerPaint.MeasureText(page),
                PageHeight - 18, footerPaint);
        }

        void DrawTableHeader(SKCanvas canvas, float y)
        {
            canvas.DrawRect(Margin, y, Columns.Sum(c => c.Width), HeaderRowHeight,
                new SKPaint { Color = Gold });

            var x = Margin;
            foreach (var column in Columns)
            {
                var text = Fit(column.Header, headerPaint, column.Width - 8);
                var tx = column.Right
                    ? x + column.Width - 4 - headerPaint.MeasureText(text)
                    : x + 4;
                canvas.DrawText(text, tx, y + 16, headerPaint);
                x += column.Width;
            }
        }

        void DrawRow(SKCanvas canvas, Appointment appointment, float y, bool zebra)
        {
            if (zebra)
                canvas.DrawRect(Margin, y, Columns.Sum(c => c.Width), RowHeight,
                    new SKPaint { Color = Zebra });

            var values = new[]
            {
                appointment.Id.ToString(),
                appointment.StartsAt.ToString("dd.MM.yyyy"),
                appointment.TimeText,
                appointment.ClientName,
                appointment.ClientPhone ?? "—",
                appointment.BarberName,
                appointment.ServiceName,
                appointment.Price.ToString("N0", Ru),
                appointment.Status
            };

            var x = Margin;
            for (var i = 0; i < Columns.Length; i++)
            {
                var column = Columns[i];
                var paint = i == 8 ? StatusPaint(regular, appointment.Status) : bodyPaint;
                var text = Fit(values[i], paint, column.Width - 8);
                var tx = column.Right
                    ? x + column.Width - 4 - paint.MeasureText(text)
                    : x + 4;
                canvas.DrawText(text, tx, y + 14, paint);
                x += column.Width;
            }

            canvas.DrawLine(Margin, y + RowHeight, Margin + Columns.Sum(c => c.Width), y + RowHeight,
                new SKPaint { Color = Line, StrokeWidth = 0.6f });
        }

        // ------------------------- страницы с данными -------------------------
        var rowsPerPage = (int)((ContentBottom - (TableTop + HeaderRowHeight)) / RowHeight);
        var chunks = rows.Count == 0
            ? new List<List<Appointment>> { new() }
            : rows.Chunk(rowsPerPage).Select(c => c.ToList()).ToList();

        foreach (var chunk in chunks)
        {
            var canvas = StartPage("ЖУРНАЛ ЗАПИСЕЙ НА ПРИЁМ", subtitle);
            DrawTableHeader(canvas, TableTop);

            var y = TableTop + HeaderRowHeight;
            for (var i = 0; i < chunk.Count; i++)
            {
                DrawRow(canvas, chunk[i], y, i % 2 == 1);
                y += RowHeight;
            }

            if (chunk.Count == 0)
            {
                canvas.DrawText("Записи не найдены.", Margin + 4, y + 16, bodyPaint);
            }

            DrawFooter(canvas);
        }

        // ------------------------- сводка -------------------------
        var summary = StartPage("СВОДКА ПО ДАННЫМ",
            $"Всего записей: {rows.Count} · без отменённых: {rows.Count(a => !a.IsCancelled)}");

        var left = Margin;
        var top = 118f;
        var summaryPaint = Paint(bold, 10f, Text);
        summary.DrawText("По статусам", left, top, summaryPaint);

        var byStatus = rows.GroupBy(a => a.Status)
            .OrderByDescending(g => g.Count())
            .ToList();

        var statusY = top + 16;
        summary.DrawRect(left, statusY, 260, HeaderRowHeight, new SKPaint { Color = Gold });
        summary.DrawText("Статус", left + 6, statusY + 16, headerPaint);
        summary.DrawText("Записей", left + 150, statusY + 16, headerPaint);
        summary.DrawText("Сумма, ₽", left + 205, statusY + 16, headerPaint);
        statusY += HeaderRowHeight;

        foreach (var group in byStatus)
        {
            summary.DrawText(group.Key, left + 6, statusY + 14, bodyPaint);
            summary.DrawText(group.Count().ToString(), left + 150, statusY + 14, bodyPaint);
            summary.DrawText(group.Where(a => !a.IsCancelled).Sum(a => a.Price).ToString("N0", Ru),
                left + 205, statusY + 14, bodyPaint);
            summary.DrawLine(left, statusY + RowHeight, left + 260, statusY + RowHeight,
                new SKPaint { Color = Line, StrokeWidth = 0.6f });
            statusY += RowHeight;
        }

        summary.DrawRect(left, statusY, 260, RowHeight, new SKPaint { Color = new SKColor(243, 232, 210) });
        summary.DrawText("Всего", left + 6, statusY + 14, summaryPaint);
        summary.DrawText(rows.Count.ToString(), left + 150, statusY + 14, summaryPaint);
        summary.DrawText(rows.Where(a => !a.IsCancelled).Sum(a => a.Price).ToString("N0", Ru),
            left + 205, statusY + 14, summaryPaint);

        // нагрузка по барберам
        var right = Margin + 340;
        summary.DrawText("Нагрузка по барберам", right, top, summaryPaint);
        var barberY = top + 16;
        summary.DrawRect(right, barberY, 300, HeaderRowHeight, new SKPaint { Color = Gold });
        summary.DrawText("Барбер", right + 6, barberY + 16, headerPaint);
        summary.DrawText("Записей", right + 195, barberY + 16, headerPaint);
        summary.DrawText("Сумма, ₽", right + 250, barberY + 16, headerPaint);
        barberY += HeaderRowHeight;

        foreach (var group in rows.GroupBy(a => a.BarberName).OrderByDescending(g => g.Count()))
        {
            summary.DrawText(Fit(group.Key, bodyPaint, 180), right + 6, barberY + 14, bodyPaint);
            summary.DrawText(group.Count().ToString(), right + 195, barberY + 14, bodyPaint);
            summary.DrawText(group.Where(a => !a.IsCancelled).Sum(a => a.Price).ToString("N0", Ru),
                right + 250, barberY + 14, bodyPaint);
            summary.DrawLine(right, barberY + RowHeight, right + 300, barberY + RowHeight,
                new SKPaint { Color = Line, StrokeWidth = 0.6f });
            barberY += RowHeight;
        }

        var revenue = rows.Where(a => !a.IsCancelled).Sum(a => a.Price);
        summary.DrawText($"Итоговая стоимость без отменённых записей: {revenue:N0} ₽",
            left, PageHeight - 62, summaryPaint);

        DrawFooter(summary);
        document.EndPage();
        document.Close();
    }

    private static SKTypeface LoadTypeface(bool bold)
    {
        var file = bold
            ? "/System/Library/Fonts/Supplemental/Arial Bold.ttf"
            : "/System/Library/Fonts/Supplemental/Arial.ttf";

        try
        {
            if (File.Exists(file))
            {
                var typeface = SKTypeface.FromFile(file);
                if (typeface is not null) return typeface;
            }
        }
        catch
        {
            // ниже — системный fallback
        }

        return SKTypeface.FromFamilyName("Arial", bold ? SKFontStyle.Bold : SKFontStyle.Normal)
               ?? SKTypeface.Default;
    }

    private static SKPaint Paint(SKTypeface typeface, float size, SKColor color) => new()
    {
        Typeface = typeface,
        TextSize = size,
        Color = color,
        IsAntialias = true
    };

    private static SKPaint StatusPaint(SKTypeface typeface, string status) => Paint(typeface, 8.5f, status switch
    {
        AppointmentStatus.Pending => new SKColor(181, 132, 30),
        AppointmentStatus.Confirmed => Info,
        AppointmentStatus.Completed => Success,
        AppointmentStatus.Cancelled => Danger,
        _ => Text
    });

    private static string Fit(string text, SKPaint paint, float maxWidth)
    {
        if (paint.MeasureText(text) <= maxWidth) return text;

        const string ellipsis = "…";
        var cut = text;
        while (cut.Length > 1 && paint.MeasureText(cut + ellipsis) > maxWidth)
            cut = cut[..^1];

        return cut + ellipsis;
    }
}
