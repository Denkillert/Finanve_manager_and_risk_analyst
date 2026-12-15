using System.Security.Claims;
using FinanveManager.Data.Models;
using FinanveManager.Data.Persistence;
using FinanveManager.Data.Services;
using FinanveManager.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanveManager.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;

    public AdminController(AppDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    private (Guid UserId, string Login) CurrentUser() =>
        (Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty,
         User.Identity?.Name ?? "unknown");

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q = null,
        Guid? roleId = null,
        string? active = null,
        int userPage = 1,
        CancellationToken ct = default)
    {
        var pageSize = Paging.DefaultPageSize;
        var usersQuery = _db.Users.AsNoTracking().Include(u => u.Role).Where(u => !u.IsDeleted);
        var totalUsers = await usersQuery.CountAsync(ct);

        if (roleId.HasValue)
            usersQuery = usersQuery.Where(u => u.RoleId == roleId.Value);

        if (string.Equals(active, "active", StringComparison.OrdinalIgnoreCase))
            usersQuery = usersQuery.Where(u => u.IsActive);
        else if (string.Equals(active, "disabled", StringComparison.OrdinalIgnoreCase))
            usersQuery = usersQuery.Where(u => !u.IsActive);

        var term = q?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            usersQuery = usersQuery.Where(u =>
                u.Login.Contains(term) || u.FullName.Contains(term) || u.Email.Contains(term));
        }

        var filteredUsers = await usersQuery.CountAsync(ct);
        userPage = Paging.ClampPage(userPage, filteredUsers, pageSize);
        var pagedUsers = await usersQuery
            .OrderBy(u => u.Login)
            .Skip((userPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var vm = new AdminViewModel
        {
            Query = term,
            RoleId = roleId,
            ActiveFilter = active,
            TotalUsers = totalUsers,
            FilteredUsers = filteredUsers,
            UserPage = userPage,
            UserPageSize = pageSize,
            Roles = await _db.Roles.AsNoTracking().Where(r => !r.IsDeleted).OrderBy(r => r.Code).ToListAsync(ct),
            Users = pagedUsers,
            NormRules = await _db.NormRules.AsNoTracking().Where(n => !n.IsDeleted).OrderBy(n => n.Code).ToListAsync(ct),
            CurrencyRates = await _db.CurrencyRates.AsNoTracking().Where(c => !c.IsDeleted).OrderBy(c => c.Currency).ToListAsync(ct)
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Audit(
        string? q = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        int page = 1,
        CancellationToken ct = default)
    {
        var pageSize = Paging.DefaultPageSize;
        var logsQuery = _db.AuditLogs.AsNoTracking();
        var totalLogs = await logsQuery.CountAsync(ct);

        if (dateFrom.HasValue)
            logsQuery = logsQuery.Where(a => a.Timestamp >= dateFrom.Value.Date);

        if (dateTo.HasValue)
            logsQuery = logsQuery.Where(a => a.Timestamp < dateTo.Value.Date.AddDays(1));

        var term = q?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            logsQuery = logsQuery.Where(a =>
                a.UserLogin.Contains(term) || a.Action.Contains(term) || a.ObjectName.Contains(term)
                || a.ObjectId.Contains(term)
                || (a.Details != null && a.Details.Contains(term))
                || (a.OldValue != null && a.OldValue.Contains(term))
                || (a.NewValue != null && a.NewValue.Contains(term)));
        }

        var filteredLogs = await logsQuery.CountAsync(ct);
        page = Paging.ClampPage(page, filteredLogs, pageSize);
        var pagedLogs = await logsQuery
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var vm = new AdminViewModel
        {
            Query = term,
            DateFrom = dateFrom,
            DateTo = dateTo,
            TotalAuditLogs = totalLogs,
            FilteredAuditLogs = filteredLogs,
            AuditPage = page,
            AuditPageSize = pageSize,
            AuditLogs = pagedLogs
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(string login, string fullName, string email, Guid roleId, string password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password) || password.Length < 12)
        {
            TempData["Error"] = "Пароль должен содержать минимум 12 символов (НФТ-7), а логин не может быть пустым.";
            return RedirectToAction(nameof(Index));
        }

        string normLogin = login.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Login == normLogin, ct))
        {
            TempData["Error"] = $"Пользователь «{normLogin}» уже существует.";
            return RedirectToAction(nameof(Index));
        }

        var entity = new User
        {
            RoleId = roleId,
            Login = normLogin,
            FullName = string.IsNullOrWhiteSpace(fullName) ? normLogin : fullName.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? $"{normLogin}@stroyfinrisk.by" : email.Trim(),
            PasswordHash = PasswordHasher.HashPassword(password),
            IsActive = true,
            PersonalDataConsentGiven = true,
            ConsentDate = DateTime.UtcNow
        };
        await _db.Users.AddAsync(entity, ct);

        var (uid, actor) = CurrentUser();
        await _audit.LogAsync(uid, actor, nameof(User), normLogin, "CREATE_USER", null, entity.FullName, null, ct);
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = $"Создан пользователь {entity.Login}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserActive(Guid userId, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, ct);
        if (user == null)
        {
            TempData["Error"] = "Пользователь не найден.";
            return RedirectToAction(nameof(Index));
        }
        if (user.Login == "admin")
        {
            TempData["Error"] = "Учётную запись admin нельзя отключить.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = !user.IsActive;
        user.LockedUntil = null;
        user.FailedLoginCount = 0;

        var (uid, actor) = CurrentUser();
        await _audit.LogAsync(uid, actor, nameof(User), user.Login, "TOGGLE_USER_ACTIVE", null, user.IsActive.ToString(), null, ct);
        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"Пользователь {user.Login}: IsActive = {user.IsActive}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNormRule(string code, string name, string documentSource, string valueText, decimal? numericValue, string responsibleRole, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Укажите код и наименование правила.";
            return RedirectToAction(nameof(Index));
        }

        var rule = new NormRule
        {
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            DocumentSource = string.IsNullOrWhiteSpace(documentSource) ? "Внутренний стандарт" : documentSource.Trim(),
            ValueText = valueText?.Trim() ?? "",
            NumericValue = numericValue,
            ValidFrom = DateTime.Today,
            ResponsibleRole = string.IsNullOrWhiteSpace(responsibleRole) ? "Финансовый менеджер" : responsibleRole.Trim(),
            Revision = 1
        };
        await _db.NormRules.AddAsync(rule, ct);
        var (uid, actor) = CurrentUser();
        await _audit.LogAsync(uid, actor, nameof(NormRule), rule.Code, "ADD_NORM_RULE", null, rule.ValueText, rule.DocumentSource, ct);
        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"Правило {rule.Code} добавлено.";
        return RedirectToAction(nameof(Index));
    }
}
