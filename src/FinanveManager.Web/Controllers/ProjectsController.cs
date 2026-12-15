using System.Security.Claims;
using FinanveManager.Data.Models;
using FinanveManager.Data.Persistence;
using FinanveManager.Data.Services;
using FinanveManager.Web.Models;
using FinanveManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanveManager.Web.Controllers;

[Authorize(Roles = "CEO,FinancialManager,ProjectManager")]
public class ProjectsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IBudgetService _budgetService;
    private readonly IProjectManagementService _projectMgmt;
    private readonly IAuditService _audit;

    public ProjectsController(
        AppDbContext db,
        IBudgetService budgetService,
        IProjectManagementService projectMgmt,
        IAuditService audit)
    {
        _db = db;
        _budgetService = budgetService;
        _projectMgmt = projectMgmt;
        _audit = audit;
    }

    private (Guid UserId, string Login, string Role) CurrentUser() =>
        (Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty,
         User.Identity?.Name ?? "unknown",
         User.FindFirstValue(ClaimTypes.Role) ?? string.Empty);

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q = null,
        int projectsPage = 1,
        int freeLimitsPage = 1,
        int versionsPage = 1,
        int stagesPage = 1,
        int budgetLimitsPage = 1,
        CancellationToken ct = default)
    {
        var (uid, _, role) = CurrentUser();
        var allowedIds = await WebPortfolioHelper.GetVisibleProjectIdsAsync(_db, role, uid, ct);

        var objQuery = _db.ConstructionObjects.AsNoTracking().Where(o => !o.IsDeleted);
        var verQuery = _db.BudgetVersions.AsNoTracking().Where(v => !v.IsDeleted);
        var assignQuery = _db.ProjectAssignments.AsNoTracking().Include(a => a.User).Where(a => !a.IsDeleted);
        if (allowedIds != null)
        {
            objQuery = objQuery.Where(o => allowedIds.Contains(o.ProjectId));
            verQuery = verQuery.Where(v => allowedIds.Contains(v.ProjectId));
            assignQuery = assignQuery.Where(a => allowedIds.Contains(a.ProjectId));
        }

        var visibleObjects = await objQuery.ToListAsync(ct);
        var visibleObjIds = visibleObjects.Select(o => o.Id).ToHashSet();
        var visibleVersions = await verQuery.OrderBy(v => v.ProjectId).ThenByDescending(v => v.VersionNumber).ToListAsync(ct);
        var visibleVersionIds = visibleVersions.Select(v => v.Id).ToHashSet();

        var vm = new ProjectsBudgetsViewModel
        {
            Query = q?.Trim(),
            PageSize = Paging.DefaultPageSize,
            Projects = await WebPortfolioHelper.BuildForecastsAsync(_db, ct, allowedIds),
            Objects = visibleObjects,
            Stages = await _db.WorkStages.AsNoTracking().Where(s => !s.IsDeleted && visibleObjIds.Contains(s.ConstructionObjectId)).ToListAsync(ct),
            CostItems = await _db.CostItems.AsNoTracking().Where(c => !c.IsDeleted).OrderBy(c => c.Code).ToListAsync(ct),
            FreeLimits = await WebPortfolioHelper.BuildFreeLimitsAsync(_db, _budgetService, ct, allowedIds),
            BudgetVersions = visibleVersions,
            BudgetLimits = await _db.BudgetLimits.AsNoTracking().Where(l => !l.IsDeleted && visibleVersionIds.Contains(l.BudgetVersionId)).ToListAsync(ct),
            Assignments = await assignQuery.OrderByDescending(a => a.IsPrimaryManager).ThenBy(a => a.ProjectRole).ToListAsync(ct)
        };

        vm.TotalProjects = vm.Projects.Count;
        vm.TotalFreeLimits = vm.FreeLimits.Count;
        vm.TotalVersions = vm.BudgetVersions.Count;
        vm.TotalStages = vm.Stages.Count;
        vm.TotalBudgetLimits = vm.BudgetLimits.Count;

        // Справочники для форм и подписей строк не должны зависеть от поисковой строки.
        vm.AllProjects = vm.Projects.ToList();
        vm.AllVersions = vm.BudgetVersions.ToList();

        ApplyProjectFilters(vm, q?.Trim());

        var pageSize = vm.PageSize;
        vm.ProjectRows = Paging.Slice(vm.Projects, ref projectsPage, pageSize);
        vm.ProjectsPage = projectsPage;

        vm.FilteredFreeLimits = vm.FreeLimits.Count;
        vm.FreeLimits = Paging.Slice(vm.FreeLimits, ref freeLimitsPage, pageSize);
        vm.FreeLimitsPage = freeLimitsPage;

        vm.FilteredVersions = vm.BudgetVersions.Count;
        vm.VersionRows = Paging.Slice(vm.BudgetVersions, ref versionsPage, pageSize);
        vm.VersionsPage = versionsPage;

        vm.FilteredStages = vm.Stages.Count;
        vm.Stages = Paging.Slice(vm.Stages, ref stagesPage, pageSize);
        vm.StagesPage = stagesPage;

        vm.FilteredBudgetLimits = vm.BudgetLimits.Count;
        vm.BudgetLimits = Paging.Slice(vm.BudgetLimits, ref budgetLimitsPage, pageSize);
        vm.BudgetLimitsPage = budgetLimitsPage;

        return View(vm);
    }

    /// <summary>
    /// Единый поиск по странице проектов: фильтрует витрины, версии, этапы и лимиты,
    /// не затрагивая справочники, из которых строятся выпадающие списки форм.
    /// </summary>
    private static void ApplyProjectFilters(ProjectsBudgetsViewModel vm, string? term)
    {
        if (string.IsNullOrEmpty(term)) return;

        static bool Match(string? value, string term) =>
            !string.IsNullOrEmpty(value) && value.Contains(term, StringComparison.OrdinalIgnoreCase);

        var objects = vm.Objects.ToDictionary(o => o.Id);
        var costItems = vm.CostItems.ToDictionary(c => c.Id);
        var versions = vm.BudgetVersions.ToDictionary(v => v.Id);
        var projectCodes = vm.Projects.ToDictionary(p => p.Project.Id, p => p.Project.Code);

        vm.Projects = vm.Projects
            .Where(pf => Match(pf.Project.Code, term) || Match(pf.Project.Name, term)
                || vm.Assignments.Any(a => a.ProjectId == pf.Project.Id && (Match(a.User?.FullName, term) || Match(a.ProjectRole, term))))
            .ToList();

        vm.FreeLimits = vm.FreeLimits
            .Where(l => Match(l.ProjectCode, term) || Match(l.ProjectName, term)
                || Match(l.ObjectName, term) || Match(l.CostItemCode, term) || Match(l.CostItemName, term))
            .ToList();

        vm.BudgetVersions = vm.BudgetVersions
            .Where(v => Match(projectCodes.GetValueOrDefault(v.ProjectId), term)
                || Match(v.Comment, term) || Match(RussianLabels.BudgetVersionStatusName(v.Status), term))
            .ToList();

        vm.Stages = vm.Stages
            .Where(s => Match(objects.GetValueOrDefault(s.ConstructionObjectId)?.Name, term) || Match(s.Name, term))
            .ToList();

        vm.BudgetLimits = vm.BudgetLimits
            .Where(l => Match(objects.GetValueOrDefault(l.ConstructionObjectId)?.Name, term)
                || Match(costItems.GetValueOrDefault(l.CostItemId)?.Code, term)
                || Match(costItems.GetValueOrDefault(l.CostItemId)?.Name, term)
                || Match(versions.GetValueOrDefault(l.BudgetVersionId)?.Comment, term))
            .ToList();
    }

    [HttpPost]
    [Authorize(Roles = "FinancialManager,CEO")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateVersion(Guid projectId, string comment, CancellationToken ct)
    {
        try
        {
            if (projectId == Guid.Empty)
                throw new DomainException("Выберите проект (в базе данных нет активных проектов).");

            var (uid, login, _) = CurrentUser();
            var bv = await _budgetService.CreateNewVersionAsync(projectId, string.IsNullOrWhiteSpace(comment) ? "Корректировка бюджета" : comment, uid, login, ct);
            TempData["Success"] = $"Создана новая черновая версия бюджета v{bv.VersionNumber}.";
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "FinancialManager,CEO")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLimit(Guid budgetVersionId, Guid constructionObjectId, Guid costItemId, decimal amount, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var (uid, login, _) = CurrentUser();
            await _projectMgmt.UpsertDraftBudgetLimitAsync(budgetVersionId, constructionObjectId, costItemId, amount, uid, login, ct);
            TempData["Success"] = $"Лимит в черновик бюджета сохранён: {amount:N2} тыс. BYN";
        }
        catch (Exception ex) when (ex is DomainException || ex is InvalidOperationException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "FinancialManager,CEO")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateLimit(Guid limitId, decimal amount, string? rowVersionBase64, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var limit = await _db.BudgetLimits.FirstOrDefaultAsync(l => l.Id == limitId && !l.IsDeleted, ct)
                ?? throw new DomainException("Лимит бюджета не найден.");
            var bv = await _db.BudgetVersions.FirstOrDefaultAsync(v => v.Id == limit.BudgetVersionId && !v.IsDeleted, ct)
                ?? throw new DomainException("Версия бюджета не найдена.");

            byte[] rv = string.IsNullOrEmpty(rowVersionBase64) ? Array.Empty<byte>() : Convert.FromBase64String(rowVersionBase64);
            if (rv.Length > 0 && !limit.RowVersion.SequenceEqual(rv))
                throw new ConcurrencyConflictException();

            decimal oldAmount = limit.Amount;
            limit.UpdateAmount(amount, bv.Status);

            var (uid, login, _) = CurrentUser();
            await _audit.LogAsync(uid, login, "BudgetLimit", limit.Id.ToString(), "UPDATE_LIMIT", oldAmount.ToString("N2"), amount.ToString("N2"), null, ct);
            await _db.SaveChangesAsync(ct);
            TempData["Success"] = $"Лимит обновлён: {amount:N2} тыс. BYN";
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "CEO")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveVersion(Guid versionId, string? rowVersionBase64, CancellationToken ct)
    {
        try
        {
            var (uid, login, _) = CurrentUser();
            byte[] rv = string.IsNullOrEmpty(rowVersionBase64) ? Array.Empty<byte>() : Convert.FromBase64String(rowVersionBase64);
            var bv = await _budgetService.ApproveVersionAsync(versionId, rv, uid, login, ct);
            TempData["Success"] = $"Версия бюджета v{bv.VersionNumber} утверждена.";
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
