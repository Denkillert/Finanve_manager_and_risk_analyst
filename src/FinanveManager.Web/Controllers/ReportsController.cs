using System.Security.Claims;
using System.Text;
using FinanveManager.Data.Persistence;
using FinanveManager.Data.Services;
using FinanveManager.Web.Models;
using FinanveManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanveManager.Web.Controllers;

[Authorize(Roles = "CEO,FinancialManager,RiskSpecialist")]
public class ReportsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IBudgetService _budgetService;

    public ReportsController(AppDbContext db, IBudgetService budgetService)
    {
        _db = db;
        _budgetService = budgetService;
    }

    private string NormalizeReportForRole(string? reportType)
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "";
        if (role == "RiskSpecialist")
            return "risks-reserve-p80";

        if (role == "FinancialManager")
        {
            return reportType switch
            {
                "contracts-advances" => "contracts-advances",
                "payment-requests-violations" => "payment-requests-violations",
                "cash-flow-forecast" => "cash-flow-forecast",
                "budget-plan-fact" => "budget-plan-fact",
                _ => "cash-flow-forecast"
            };
        }

        return reportType switch
        {
            "budget-plan-fact" => "budget-plan-fact",
            "project-evm-forecast" => "project-evm-forecast",
            "ceo-portfolio-dashboard" => "ceo-portfolio-dashboard",
            "ceo-liquidity" => "ceo-liquidity",
            "ceo-critical-risks" => "ceo-critical-risks",
            "cash-flow-forecast" => "cash-flow-forecast",
            "contracts-advances" => "contracts-advances",
            "payment-requests-violations" => "payment-requests-violations",
            _ => "ceo-portfolio-dashboard"
        };
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? reportType = null, string? q = null, int page = 1, CancellationToken ct = default)
    {
        var model = await WebPortfolioHelper.BuildReportAsync(_db, _budgetService, NormalizeReportForRole(reportType), ct);
        model.Query = q?.Trim();
        model.TotalRows = model.Rows.Count;

        var term = model.Query;
        if (!string.IsNullOrEmpty(term))
        {
            model.Rows = model.Rows
                .Where(row => row.Any(cell => !string.IsNullOrEmpty(cell)
                    && cell.Contains(term, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        // На экране показываем страницу из 10 строк; печать и выгрузки CSV/XLSX используют полный набор строк.
        model.FilteredRows = model.Rows.Count;
        model.PageSize = Paging.DefaultPageSize;
        model.Rows = Paging.Slice(model.Rows, ref page, model.PageSize);
        model.Page = page;

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Print(string? reportType = null, CancellationToken ct = default)
    {
        var model = await WebPortfolioHelper.BuildReportAsync(_db, _budgetService, NormalizeReportForRole(reportType), ct);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(string? reportType = null, CancellationToken ct = default)
    {
        // Руководитель организации получает только оформленную книгу Excel.
        if (User.IsInRole("CEO"))
            return await ExportXlsx(reportType, ct);

        var model = await WebPortfolioHelper.BuildReportAsync(_db, _budgetService, NormalizeReportForRole(reportType), ct);
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(';', model.Headers.Select(EscapeCsv)));
        foreach (var row in model.Rows)
            sb.AppendLine(string.Join(';', row.Select(EscapeCsv)));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"{model.ReportType}-report.csv");
    }

    /// <summary>
    /// Экспорт отчёта в Excel с оформлением: фирменная шапка, полосы строк,
    /// денежные форматы, итоги, автофильтр и подготовка к печати.
    /// Для руководителя организации и риск-менеджера это основной формат вместо CSV.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ExportXlsx(string? reportType = null, CancellationToken ct = default)
    {
        var model = await WebPortfolioHelper.BuildReportAsync(_db, _budgetService, NormalizeReportForRole(reportType), ct);

        var wb = new XlsxWorkbook();
        var sheet = wb.AddSheet("Отчёт");
        sheet.SetWidths(BuildColumnWidths(model));
        sheet.FreezeRows(4).EnableAutoFilter();

        sheet.AddTitle(model.Title, model.Headers.Count);
        sheet.AddSubtitle(model.Subtitle, model.Headers.Count);

        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var roleLabel = role switch
        {
            "CEO" => "Руководитель организации (CEO)",
            "FinancialManager" => "Финансовый менеджер",
            "RiskSpecialist" => "Риск-менеджер",
            _ => role
        };
        sheet.AddSubtitle($"Сформировано: {DateTime.Now:dd.MM.yyyy HH:mm}. Роль: {roleLabel}.", model.Headers.Count);
        sheet.AddHeader(model.Headers.Cast<object?>().ToArray());

        foreach (var row in model.Rows)
        {
            bool isTotal = row.Count > 0 && row[0].Contains("ИТОГО", StringComparison.OrdinalIgnoreCase);
            var cells = row.Select(cell => ParseCell(cell)).ToArray();
            if (isTotal)
                sheet.AddTotalRow(cells);
            else
                sheet.AddRow(cells);
        }

        var bytes = wb.Build();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{model.ReportType}-{DateTime.Now:yyyyMMdd}.xlsx");
    }

    private static double[] BuildColumnWidths(ReportGridModel model)
    {
        int count = model.Headers.Count;
        var widths = new double[count];
        for (int col = 0; col < count; col++)
        {
            int maxLength = model.Headers[col]?.Length ?? 0;
            foreach (var row in model.Rows)
            {
                if (col < row.Count && !string.IsNullOrEmpty(row[col]))
                    maxLength = Math.Max(maxLength, row[col].Length);
            }

            double min = col == 0 ? 12d : 15d;
            double max = col == 0 ? 16d : col == 1 ? 46d : 28d;
            widths[col] = Math.Clamp(maxLength + 2, min, max);
        }
        return widths;
    }

    private static object? ParseCell(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;
        string trimmed = value.Trim();
        // «12.2026» — это месяц и год, а не дробное число: оставляем подпись текстом.
        if (System.Text.RegularExpressions.Regex.IsMatch(trimmed, @"^\d{1,2}\.\d{4}$|^\d{4}\.\d{1,2}$"))
            return trimmed;
        string normalized = trimmed.Replace(" ", string.Empty).Replace("\u00A0", string.Empty);
        if (normalized.Contains(',') && !normalized.Contains('.'))
            normalized = normalized.Replace(',', '.');
        if (decimal.TryParse(normalized, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var number))
            return number;
        return trimmed;
    }

    private static string EscapeCsv(string? v) => $"\"{(v ?? string.Empty).Replace("\"", "\"\"")}\"";
}
