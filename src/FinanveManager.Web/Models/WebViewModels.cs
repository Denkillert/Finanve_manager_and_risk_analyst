using FinanveManager.Data.Models;
using FinanveManager.Data.Services;

namespace FinanveManager.Web.Models;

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
    public List<PaymentRequest> PendingRequests { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
}

public class ProjectsBudgetsViewModel
{
    /// <summary>Поисковый запрос по портфелю: шифр, проект, руководитель, объект, статья.</summary>
    public string? Query { get; set; }
    public int TotalProjects { get; set; }
    public List<ProjectForecastItem> Projects { get; set; } = new();
    public List<ConstructionObject> Objects { get; set; } = new();
    public List<WorkStage> Stages { get; set; } = new();
    public List<CostItem> CostItems { get; set; } = new();
    public List<FreeLimitRowItem> FreeLimits { get; set; } = new();
    public List<BudgetVersion> BudgetVersions { get; set; } = new();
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
    public int PageSize { get; set; } = 50;
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(FilteredCount / (double)PageSize));
    public int TotalActs { get; set; }
    public int ActsPage { get; set; } = 1;
    public int ActsPageSize { get; set; } = 50;
    public int ActsTotalPages => ActsPageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalActs / (double)ActsPageSize));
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
    public int PageSize { get; set; } = 50;
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalActs / (double)PageSize));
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
    public List<Project> Projects { get; set; } = new();
    public decimal InitialCash { get; set; }
    public decimal MinCashBalance { get; set; }
    public int GapDaysCount { get; set; }
    public decimal MaxCashGap { get; set; }
    public List<CashDayForecast> Days { get; set; } = new();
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

    public List<Project> Projects { get; set; } = new();
    public List<Contract> Contracts { get; set; } = new();
    public List<Advance> Advances { get; set; } = new();
    public List<MaterialRequest> MaterialRequests { get; set; } = new();
    public List<Supplier> Suppliers { get; set; } = new();
    public string? ImportReportSummary { get; set; }
}

public class RisksViewModel
{
    public Guid SelectedProjectId { get; set; }
    public string? Query { get; set; }
    /// <summary>low | moderate | high | critical.</summary>
    public string? ZoneFilter { get; set; }
    public int TotalRisks { get; set; }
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
    public int TotalAuditLogs { get; set; }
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
