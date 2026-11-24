using System.Security.Claims;
using FinanveManager.Data.Persistence;
using FinanveManager.Data.Services;
using FinanveManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanveManager.Web.Controllers;

[Authorize(Roles = "CEO,FinancialManager")]
public class CalendarController : Controller
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;

    public CalendarController(AppDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> Index(Guid? projectId = null, int horizonDays = 90, string? q = null, CancellationToken ct = default)
    {
        int clamped = Math.Clamp(horizonDays, 5, 180);
        ViewBag.HorizonDays = clamped;
        var vm = await WebPortfolioHelper.BuildCalendarAsync(_db, projectId, clamped, ct);

        var term = q?.Trim();
        vm.Query = term;
        vm.TotalScheduleItems = vm.ScheduleItems.Count;
        if (!string.IsNullOrEmpty(term))
        {
            vm.ScheduleItems = vm.ScheduleItems
                .Where(s => (s.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
                    || s.PlannedDate.ToString("dd.MM.yyyy").Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = "FinancialManager,CEO")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(Guid scheduleItemId, DateTime newDate, Guid? projectId, int horizonDays = 90, CancellationToken ct = default)
    {
        if (!ModelState.IsValid || newDate == default)
        {
            TempData["Error"] = "Укажите корректную дату платежа.";
            return RedirectToAction(nameof(Index), new { projectId, horizonDays });
        }

        var item = await _db.ContractScheduleItems.FirstOrDefaultAsync(s => s.Id == scheduleItemId && !s.IsDeleted, ct);
        if (item == null)
        {
            TempData["Error"] = "Позиция графика платежей не найдена.";
            return RedirectToAction(nameof(Index), new { projectId, horizonDays });
        }

        string oldDate = item.PlannedDate.ToString("yyyy-MM-dd");
        item.PlannedDate = newDate.Date;
        item.UpdatedAt = DateTime.UtcNow;

        var uid = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : Guid.Empty;
        await _audit.LogAsync(uid, User.Identity?.Name ?? "", nameof(item), item.Id.ToString(),
            "RESCHEDULE_PAYMENT", oldDate, newDate.ToString("yyyy-MM-dd"), item.Description, ct);
        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"Платёж «{item.Description}» перенесён на {newDate:dd.MM.yyyy}.";
        return RedirectToAction(nameof(Index), new { projectId, horizonDays });
    }
}
