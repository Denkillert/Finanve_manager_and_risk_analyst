using FinanveManager.Data.Models;
using FinanveManager.Data.Services;

namespace FinanveManager.Web.Models;

/// <summary>Общие настройки постраничного вывода реестров веб-клиента.</summary>
public static class Paging
{
    public const int DefaultPageSize = 10;

    public static int TotalPages(int totalCount, int pageSize = DefaultPageSize) =>
        pageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));

    public static int ClampPage(int page, int totalCount, int pageSize = DefaultPageSize) =>
        Math.Clamp(page, 1, TotalPages(totalCount, pageSize));

    public static List<T> Slice<T>(IReadOnlyList<T> items, ref int page, int pageSize = DefaultPageSize)
    {
        if (pageSize <= 0) pageSize = DefaultPageSize;
        page = ClampPage(page, items.Count, pageSize);
        return items.Skip((page - 1) * pageSize).Take(pageSize).ToList();
    }

    public static Dictionary<string, string?> Route(params (string Key, object? Value)[] values)
    {
        var route = new Dictionary<string, string?>();
        foreach (var (key, value) in values)
        {
            if (value is null) continue;
            string? text = value switch
            {
                DateTime date => date.ToString("yyyy-MM-dd"),
                IFormattable formattable => formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
                _ => value.ToString()
            };
            if (!string.IsNullOrWhiteSpace(text))
                route[key] = text;
        }
        return route;
    }
}

/// <summary>Модель универсальной панели постраничной навигации (_Pagination.cshtml).</summary>
public sealed class PaginationModel
{
    public string Controller { get; init; } = string.Empty;
    public string Action { get; init; } = "Index";
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;
    public int TotalCount { get; init; }
    public string PageParam { get; init; } = "page";
    public string? Fragment { get; init; }
    public string AriaLabel { get; init; } = "Страницы";
    public Dictionary<string, string?> RouteValues { get; init; } = new();
    public int TotalPages => Paging.TotalPages(TotalCount, PageSize);
    public int SafePage => Math.Clamp(Page, 1, TotalPages);
    public int WindowFrom => Math.Max(1, Math.Min(Math.Max(1, SafePage - 2), Math.Max(1, TotalPages - 4)));
    public int WindowTo => Math.Min(TotalPages, WindowFrom + 4);

    public Dictionary<string, string> LinkRoute(int page)
    {
        var route = new Dictionary<string, string>();
        foreach (var pair in RouteValues)
        {
            if (!string.IsNullOrWhiteSpace(pair.Value))
                route[pair.Key] = pair.Value!;
        }
        route[PageParam] = page.ToString();
        return route;
    }
}

public record DemoAccountOption(string Login, string FullName, string RoleCode, string RoleName, bool Requires2Fa);

public class LoginViewModel
{
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? TwoFactorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string? InfoMessage { get; set; }
    public bool RequiresTwoFactor { get; set; }
    public bool HasUsers { get; set; } = true;
    public string DatabaseName { get; set; } = string.Empty;
    public List<DemoAccountOption> DemoUsers { get; set; } = new();
}

public class ProjectForecastItem
{
    public Project Project { get; set; } = null!;
    public EarnedValueForecastResult Forecast { get; set; } = null!;
    public RiskPortfolioSummary RiskSummary { get; set; } = null!;
}

public class FreeLimitRowItem
{
    public string ProjectCode { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public Guid ConstructionObjectId { get; set; }
    public string ObjectName { get; set; } = string.Empty;
    public Guid CostItemId { get; set; }
    public string CostItemCode { get; set; } = string.Empty;
    public string CostItemName { get; set; } = string.Empty;
    public FreeLimitResult Result { get; set; } = null!;
}

public class DashboardViewModel
{
    public int ProjectCount { get; set; }
    public decimal TotalContractValue { get; set; }
    public decimal TotalApprovedBudget { get; set; }
    public decimal TotalGrossObligations { get; set; }
    public decimal TotalFreeLimit { get; set; }
    public decimal TotalReserveP80 { get; set; }
    public int GapDaysCount90d { get; set; }
    public decimal MaxCashGap90d { get; set; }
    public string DatabaseProvider { get; set; } = "MS SQL Server";

    public List<ProjectForecastItem> Forecasts { get; set; } = new();
    /// <summary>Текущая страница витрины EVM (KPI считаются по полному списку Forecasts).</summary>
    public List<ProjectForecastItem> ForecastRows { get; set; } = new();
    public int ForecastPage { get; set; } = 1;
    public int ForecastPageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalPendingRequests { get; set; }
    public int PendingPage { get; set; } = 1;
    public int PendingPageSize { get; set; } = Paging.DefaultPageSize;
    public List<PaymentRequest> PendingRequests { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
}

public class ProjectsBudgetsViewModel
{
    /// <summary>Поисковый запрос по портфелю: шифр, проект, руководитель, объект, статья.</summary>
    public string? Query { get; set; }
    public int PageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalProjects { get; set; }
    public int ProjectsPage { get; set; } = 1;
    /// <summary>Отфильтрованный портфель (используется для поиска команды и таблицы проектов).</summary>
    public List<ProjectForecastItem> Projects { get; set; } = new();
    /// <summary>Полный доступный портфель для выпадающих списков форм и подписей строк.</summary>
    public List<ProjectForecastItem> AllProjects { get; set; } = new();
    /// <summary>Текущая страница таблицы портфеля.</summary>
    public List<ProjectForecastItem> ProjectRows { get; set; } = new();
    public List<ConstructionObject> Objects { get; set; } = new();
    public int TotalStages { get; set; }
    public int FilteredStages { get; set; }
    public int StagesPage { get; set; } = 1;
    public List<WorkStage> Stages { get; set; } = new();
    public List<CostItem> CostItems { get; set; } = new();
    public int TotalFreeLimits { get; set; }
    public int FilteredFreeLimits { get; set; }
    public int FreeLimitsPage { get; set; } = 1;
    public List<FreeLimitRowItem> FreeLimits { get; set; } = new();
    public int TotalVersions { get; set; }
    public int FilteredVersions { get; set; }
    public int VersionsPage { get; set; } = 1;
    public List<BudgetVersion> BudgetVersions { get; set; } = new();
    /// <summary>Полный список доступных версий для выпадающих списков и подписей лимитов.</summary>
    public List<BudgetVersion> AllVersions { get; set; } = new();
    public List<BudgetVersion> VersionRows { get; set; } = new();
    public int TotalBudgetLimits { get; set; }
    public int FilteredBudgetLimits { get; set; }
    public int BudgetLimitsPage { get; set; } = 1;
    public List<BudgetLimit> BudgetLimits { get; set; } = new();
    public List<ProjectAssignment> Assignments { get; set; } = new();
}

public class PaymentRequestsViewModel
{
    public string? StatusFilter { get; set; }
    public string? Query { get; set; }
    public Guid? ProjectId { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    /// <summary>Всего заявок в доступном портфеле до применения фильтров.</summary>
    public int TotalCount { get; set; }
    /// <summary>Количество заявок после применения фильтров (для постраничного вывода).</summary>
    public int FilteredCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalPages => Paging.TotalPages(FilteredCount, PageSize);
    public int TotalMaterialRequests { get; set; }
    public int MaterialPage { get; set; } = 1;
    public int MaterialPageSize { get; set; } = Paging.DefaultPageSize;
    public int MaterialTotalPages => Paging.TotalPages(TotalMaterialRequests, MaterialPageSize);
    public int TotalActs { get; set; }
    public int ActsPage { get; set; } = 1;
    public int ActsPageSize { get; set; } = Paging.DefaultPageSize;
    public int ActsTotalPages => Paging.TotalPages(TotalActs, ActsPageSize);
    public List<PaymentRequest> Requests { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    public List<ConstructionObject> Objects { get; set; } = new();
    public List<Contract> Contracts { get; set; } = new();
    public List<CostItem> CostItems { get; set; } = new();
    public List<Document> Acts { get; set; } = new();
    public List<MaterialRequest> MaterialRequests { get; set; } = new();
    public MaterialRequest? EditingMaterial { get; set; }
}

public class SiteActsViewModel
{
    public string? Query { get; set; }
    public Guid? ProjectId { get; set; }
    public int TotalActs { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalPages => Paging.TotalPages(TotalActs, PageSize);
    public int TotalStages { get; set; }
    public int StagePage { get; set; } = 1;
    public int StagePageSize { get; set; } = Paging.DefaultPageSize;
    public int StageTotalPages => Paging.TotalPages(TotalStages, StagePageSize);
    public List<ConstructionObject> Objects { get; set; } = new();
    public List<WorkStage> Stages { get; set; } = new();
    public List<Contract> Contracts { get; set; } = new();
    public List<Document> Acts { get; set; } = new();
}

public class CalendarViewModel
{
    public Guid? SelectedProjectId { get; set; }
    public string? Query { get; set; }
    public int TotalScheduleItems { get; set; }
    public int FilteredScheduleItems { get; set; }
    public int SchedulePage { get; set; } = 1;
    public int SchedulePageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalDayRows { get; set; }
    public int DaysPage { get; set; } = 1;
    public int DaysPageSize { get; set; } = Paging.DefaultPageSize;
    public List<Project> Projects { get; set; } = new();
    public decimal InitialCash { get; set; }
    public decimal MinCashBalance { get; set; }
    public int GapDaysCount { get; set; }
    public decimal MaxCashGap { get; set; }
    public List<CashDayForecast> Days { get; set; } = new();
    /// <summary>Текущая страница поденного графика (график на SVG строится по полному списку Days).</summary>
    public List<CashDayForecast> DayRows { get; set; } = new();
    public List<ContractScheduleItem> ScheduleItems { get; set; } = new();
    public List<ContractScheduleItem> OverdueCustomerItems { get; set; } = new();
}

public class RequestEditViewModel
{
    public PaymentRequest Request { get; set; } = null!;
    public List<ConstructionObject> Objects { get; set; } = new();
    public List<Contract> Contracts { get; set; } = new();
    public List<CostItem> CostItems { get; set; } = new();
    public bool CanEdit { get; set; }
}

public class ContractsViewModel
{
    public string? Query { get; set; }
    public Guid? ProjectId { get; set; }
    public ContractDirection? Direction { get; set; }
    public int TotalContracts { get; set; }
    public int FilteredContracts { get; set; }
    public int ContractPage { get; set; } = 1;
    public int ContractPageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalMaterialRequests { get; set; }
    public int MaterialPage { get; set; } = 1;
    public int MaterialPageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalAdvances { get; set; }
    public int AdvancePage { get; set; } = 1;
    public int AdvancePageSize { get; set; } = Paging.DefaultPageSize;
    public int SupplierPage { get; set; } = 1;
    public int SupplierPageSize { get; set; } = Paging.DefaultPageSize;

    public List<Project> Projects { get; set; } = new();
    /// <summary>Текущая страница реестра договоров.</summary>
    public List<Contract> Contracts { get; set; } = new();
    /// <summary>Полный справочник договоров для выпадающих списков форм.</summary>
    public List<Contract> ContractOptions { get; set; } = new();
    /// <summary>Текущая страница реестра авансов.</summary>
    public List<Advance> Advances { get; set; } = new();
    /// <summary>Текущая страница материальных заявок (для снабженца).</summary>
    public List<MaterialRequest> MaterialRequests { get; set; } = new();
    /// <summary>Текущая страница реестра поставщиков.</summary>
    public List<Supplier> Suppliers { get; set; } = new();
    /// <summary>Полный справочник поставщиков с предложениями для подбора и форм.</summary>
    public List<Supplier> AllSuppliers { get; set; } = new();
    public string? ImportReportSummary { get; set; }
}

public class RisksViewModel
{
    public Guid SelectedProjectId { get; set; }
    public string? Query { get; set; }
    /// <summary>low | moderate | high | critical.</summary>
    public string? ZoneFilter { get; set; }
    public int TotalRisks { get; set; }
    public int FilteredRisks { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = Paging.DefaultPageSize;
    public List<Project> Projects { get; set; } = new();
    public List<Risk> Risks { get; set; } = new();
    public List<RiskMatrixCell> Matrix { get; set; } = new();
    public RiskPortfolioSummary Summary { get; set; } = null!;
    public List<SensitivityFactorResult> Sensitivity { get; set; } = new();
}

public class ReportGridModel
{
    public string ReportType { get; set; } = "budget-plan-fact";
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string? Query { get; set; }
    public int TotalRows { get; set; }
    public int FilteredRows { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = Paging.DefaultPageSize;
    public List<string> Headers { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}

public class AdminViewModel
{
    public string? Query { get; set; }
    public Guid? RoleId { get; set; }
    /// <summary>all | active | disabled.</summary>
    public string? ActiveFilter { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public int TotalUsers { get; set; }
    public int FilteredUsers { get; set; }
    public int UserPage { get; set; } = 1;
    public int UserPageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalAuditLogs { get; set; }
    public int FilteredAuditLogs { get; set; }
    public int AuditPage { get; set; } = 1;
    public int AuditPageSize { get; set; } = Paging.DefaultPageSize;
    public List<Role> Roles { get; set; } = new();
    public List<User> Users { get; set; } = new();
    public List<NormRule> NormRules { get; set; } = new();
    public List<CurrencyRate> CurrencyRates { get; set; } = new();
    public List<AuditLog> AuditLogs { get; set; } = new();
}

/// <summary>Плитка главного меню: один раздел, доступный роли.</summary>
public sealed class HubTileViewModel
{
    public AppSection Section { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Controller { get; init; } = string.Empty;
    public string Action { get; init; } = "Index";
    public string Accent { get; init; } = "green";
    public string? CountText { get; init; }
    public string CountTone { get; init; } = "soft";
    public string? AttentionText { get; init; }
}

/// <summary>Модель главного меню (хаба): плитки разделов, сводка и предупреждения.</summary>
public sealed class HubViewModel
{
    public string Greeting { get; init; } = string.Empty;
    public string Scope { get; init; } = string.Empty;
    public int UnreadNotifications { get; init; }
    public List<HubTileViewModel> Tiles { get; init; } = new();
    public List<HubTileViewModel> Attention { get; init; } = new();
}
