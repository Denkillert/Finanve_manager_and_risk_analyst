using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows.Data;
using FinanveManager.Data.Localization;
using FinanveManager.Data.Models;
using FinanveManager.Data.Persistence;
using FinanveManager.Data.Services;
using FinanveManager.WpfClient.Localization;
using Microsoft.EntityFrameworkCore;

namespace FinanveManager.WpfClient.ViewModels;

public sealed class NavItemViewModel : ViewModelBase
{
    private bool _isSelected;
    private string? _badgeText;
    public AppSection Section { get; }
    public string Title { get; }
    public string Description { get; }
    public string Accent { get; }
    public string AccentSoft { get; }
    public string Glyph { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }

    /// <summary>Счётчик на плитке главного меню («4 · ждёт»), null — счётчик не показывается.</summary>
    public string? BadgeText
    {
        get => _badgeText;
        set
        {
            if (SetField(ref _badgeText, value))
                OnPropertyChanged(nameof(HasBadge));
        }
    }

    public bool HasBadge => !string.IsNullOrWhiteSpace(BadgeText);

    public NavItemViewModel(AppSection section, string title)
    {
        Section = section;
        Title = title;
        (Description, Accent, AccentSoft, Glyph) = section switch
        {
            AppSection.Dashboard => ("Портфель, ликвидность, EVM и кассовые разрывы", "#0A5F4F", "#E6F5F1", "\uE80A"),
            AppSection.ProjectsAndBudgets => ("Проекты, объекты, этапы, версии бюджета и лимиты", "#0A5F4F", "#E6F5F1", "\uE80F"),
            AppSection.PaymentRequests => ("Согласование, ЭЦП, исполнение и контроль лимита", "#C97F14", "#FDF3E2", "\uE8A5"),
            AppSection.PaymentCalendar => ("Платежи по дням, баланс и кассовые разрывы", "#C97F14", "#FDF3E2", "\uE787"),
            AppSection.ContractsAndStatements => ("Договоры, авансы, выписки CSV/MT940, экспорт 1С", "#5B62B8", "#EEF0FA", "\uE8AC"),
            AppSection.RisksAndP80 => ("Матрица 5×5, EMV, σ и портфельный резерв P80", "#C97F14", "#FDF3E2", "\uEA18"),
            AppSection.Reports => ("Финансовые отчёты, реестр рисков, печатные формы", "#5B62B8", "#EEF0FA", "\uE9D2"),
            AppSection.SiteActs => ("Акты выполненных работ, удержания, фотофиксация", "#0A5F4F", "#E6F5F1", "\uE9D5"),
            AppSection.Administration => ("Пользователи, роли, НСИ, курсы валют", "#5B62B8", "#EEF0FA", "\uE716"),
            AppSection.AuditLog => ("Неизменяемый журнал действий и попыток входа", "#5B62B8", "#EEF0FA", "\uE823"),
            _ => ("Раздел системы", "#0A5F4F", "#E6F5F1", "\uE80A")
        };
    }

    public override string ToString() => Loc.TranslateText(Title);
}

public sealed record LookupItem(Guid Id, string Display, bool CanBePrimaryManager = false)
{
    public override string ToString() => Display;
}

public sealed record ReportChoice(string Key, string Title)
{
    public override string ToString() => Title;
}

public sealed record StatusFilterChoice(string? Key, string Title)
{
    public override string ToString() => Title;
}

public sealed record RequestTypeChoice(RequestType Type, string Title)
{
    public override string ToString() => Title;
}

public sealed record ForecastGridRow(
    string Code,
    string Name,
    decimal ContractValue,
    decimal Bac,
    decimal Pv,
    decimal Ev,
    decimal Ac,
    string CpiText,
    string SpiText,
    decimal Eac,
    decimal ReserveP80,
    decimal FinancialResult);

public sealed record NotificationGridRow(
    string SeverityText,
    string Title,
    string Message);

public sealed record CashDayGridRow(
    DateTime Date,
    int DayIndex,
    decimal OpeningBalance,
    decimal Inflows,
    decimal Outflows,
    decimal ClosingBalance,
    decimal CashGap)
{
    public bool HasCashGap => CashGap > 0m;
}

public sealed record FreeLimitGridRow(
    string ProjectCode,
    string ObjectName,
    string CostItemCode,
    string CostItemName,
    decimal ApprovedBudget,
    decimal GrossObligations,
    decimal PaidFact,
    decimal SubmittedRequests,
    decimal FreeLimit,
    decimal ObligationRemainder);

public sealed record BudgetVersionGridRow(
    Guid Id,
    string ProjectCode,
    int VersionNumber,
    BudgetVersionStatus Status,
    string StatusText,
    string Comment,
    byte[] RowVersion);

public sealed record BudgetLimitGridRow(
    Guid Id,
    int VersionNumber,
    BudgetVersionStatus VersionStatus,
    string VersionStatusText,
    string ObjectName,
    string CostItemCode,
    decimal Amount,
    byte[] RowVersion);

public sealed record StageGridRow(
    string ObjectName,
    string StageName,
    string PeriodText,
    decimal Pv,
    decimal Ev,
    decimal Ac);

public sealed record PaymentRequestGridRow(
    Guid Id,
    string Number,
    string TypeText,
    string ContractNumber,
    string CostItemCode,
    decimal PayableAmount,
    string Currency,
    DateTime PlannedDate,
    RequestStatus Status,
    string StatusText,
    string NoteText,
    byte[] RowVersion);

public sealed record ContractGridRow(
    string Number,
    string Counterparty,
    string Unp,
    string DirectionText,
    decimal EffectiveAmount,
    string Currency,
    decimal RetentionPercent,
    decimal GrossObligations,
    decimal PaidAmount,
    decimal RemainderAmount);

public sealed record MaterialRequestGridRow(
    Guid Id,
    string Number,
    string MaterialName,
    string ObjectName,
    string CostItemCode,
    decimal Quantity,
    string Unit,
    decimal EstimatedUnitPrice,
    decimal EstimatedTotal,
    decimal? AgreedUnitPrice,
    decimal? AgreedTotal,
    DateTime RequiredDate,
    MaterialRequestStatus Status,
    string StatusText,
    string SupplierName,
    string SupplyComment,
    string Purpose,
    string SpecificationNotes,
    Guid? SupplierOfferId,
    string PaymentRequestNumber,
    bool HasPaymentRequest);

public sealed record SupplierGridRow(
    Guid Id,
    string Name,
    string Unp,
    string Contacts,
    string Notes);

public sealed record SupplierOfferGridRow(
    Guid Id,
    Guid SupplierId,
    string SupplierName,
    string MaterialName,
    string Unit,
    decimal UnitPrice,
    int DeliveryDays,
    string ValidUntil);

public sealed record AdvanceGridRow(
    Guid Id,
    string ContractNumber,
    string FundingSource,
    decimal Amount,
    decimal UsedAmount,
    decimal Remainder,
    decimal UtilizationPercent,
    DateTime DueDate,
    string StatusText);

public sealed record RiskGridRow(
    Guid Id,
    string Code,
    string Event,
    string OwnerRole,
    decimal Probability,
    decimal MonetaryImpact,
    int IntegralScore,
    string Zone,
    decimal Emv,
    decimal ResidualEmv,
    string StatusText,
    int Version,
    string EarlyIndicator,
    string Mitigation,
    byte[] RowVersion);

public sealed record RiskMatrixCellView(
    string HeaderText,
    string CodesText,
    string BackgroundHex,
    string ForegroundHex);

public sealed record ReportRowView(string Col1, string Col2, string Col3, string Col4, string Col5, string Col6);

public sealed record ProjectAssignmentGridRow(
    Guid Id,
    Guid ProjectId,
    string ProjectCode,
    string UserFullName,
    string UserLogin,
    string SystemRoleName,
    string ProjectRole,
    string PrimaryMarkText);

public sealed class MainViewModel : ViewModelBase
{
    private readonly AppDatabaseFactory _dbFactory;
    private readonly AuthenticatedSession _session;
    private readonly HashSet<AppSection> _allowedSections;

    public MainViewModel(AppDatabaseFactory dbFactory, AuthenticatedSession session)
    {
        _dbFactory = dbFactory;
        _session = session;

        var definitions = RolePermissions.GetSectionsForRole(session.RoleCode);
        _allowedSections = definitions.Select(d => d.Section).ToHashSet();
        foreach (var def in definitions)
            NavigationItems.Add(new NavItemViewModel(def.Section, def.Title));

        ReportChoices = session.RoleCode switch
        {
            "RiskSpecialist" => new List<ReportChoice>
            {
                new("risks-reserve-p80", "1. Реестр рисков и резерв P80")
            },
            "CEO" => new List<ReportChoice>
            {
                new("ceo-portfolio-dashboard", "1. Сводный отчёт по портфелю проектов"),
                new("ceo-liquidity", "2. Ликвидность и покрытие обязательств"),
                new("ceo-critical-risks", "3. Критические риски портфеля"),
                new("cash-flow-forecast", "4. Прогноз движения денежных средств"),
                new("budget-plan-fact", "5. План-факт исполнения бюджета"),
                new("project-evm-forecast", "6. Прогноз стоимости проектов (EVM + P80)"),
                new("contracts-advances", "7. Договоры и контроль авансов"),
                new("payment-requests-violations", "8. Реестр платёжных заявок и нарушений")
            },
            "FinancialManager" => new List<ReportChoice>
            {
                new("cash-flow-forecast", "1. Прогноз движения денежных средств"),
                new("budget-plan-fact", "2. План-факт исполнения бюджета"),
                new("contracts-advances", "3. Договоры и контроль авансов"),
                new("payment-requests-violations", "4. Реестр платёжных заявок и нарушений")
            },
            _ => new List<ReportChoice>
            {
                new("budget-plan-fact", "1. План-факт исполнения бюджета"),
                new("project-evm-forecast", "2. Прогноз стоимости проектов (EVM + P80)"),
                new("contracts-advances", "3. Договоры и контроль авансов"),
                new("payment-requests-violations", "4. Реестр платёжных заявок и нарушений")
            }
        };
        _selectedReportChoice = ReportChoices.FirstOrDefault();
        ResetLocalizedDefaults();
        LocalizationManager.LanguageChanged += OnLanguageChanged;

        SelectSectionCommand = new RelayCommand<NavItemViewModel>(async item =>
        {
            if (item != null) await SelectSectionAsync(item.Section);
        });
        RefreshCommand = new RelayCommand(async () => await LoadAllAsync());
        GoHomeCommand = new RelayCommand(() =>
        {
            SectionSearch = string.Empty;
            IsHubVisible = true;
        });
        ClearSectionSearchCommand = new RelayCommand(() => SectionSearch = string.Empty);

        // Budgets & CEO Project Management
        CreateProjectCommand = new RelayCommand(async () => await CreateProjectAsync());
        AddObjectStageCommand = new RelayCommand(async () => await AddObjectAndStageAsync());
        AssignMemberCommand = new RelayCommand(async () => await AssignProjectMemberAsync());
        RemoveMemberCommand = new RelayCommand(async () => await RemoveProjectMemberAsync());
        AddDraftLimitCommand = new RelayCommand(async () => await AddDraftLimitAsync());
        CreateBudgetVersionCommand = new RelayCommand(async () => await CreateBudgetVersionAsync());
        UpdateLimitCommand = new RelayCommand(async () => await UpdateSelectedLimitAsync());
        ApproveVersionCommand = new RelayCommand(async () => await ApproveSelectedVersionAsync());

        // Requests & Acts
        CreateRequestCommand = new RelayCommand(async () => await CreatePaymentRequestAsync());
        ApproveOverrunCommand = new RelayCommand(async () => await ApproveOverrunAsync(true));
        RejectOverrunCommand = new RelayCommand(async () => await ApproveOverrunAsync(false));
        ApproveRequestCommand = new RelayCommand(async () => await ApproveSelectedRequestAsync());
        ReturnRequestCommand = new RelayCommand(async () => await ReturnSelectedRequestAsync());
        ExecutePaymentCommand = new RelayCommand(async () => await ExecuteSelectedPaymentAsync());
        CreateActCommand = new RelayCommand(async () => await CreateActAsync());

        // Calendar
        RefreshCalendarCommand = new RelayCommand(async () => await RefreshCalendarAsync());
        RescheduleScheduleItemCommand = new RelayCommand(async () => await RescheduleSelectedItemAsync());

        // Contracts & Integrations
        CreateContractCommand = new RelayCommand(async () => await CreateContractAsync());
        OffsetAdvanceCommand = new RelayCommand(async () => await OffsetSelectedAdvanceAsync());
        ImportStatementCommand = new RelayCommand(async () => await ImportStatementAsync());

        // Material requests (прораб создаёт, снабженец обрабатывает)
        CreateMaterialRequestCommand = new RelayCommand(async () => await CreateMaterialRequestAsync());
        SubmitMaterialRequestCommand = new RelayCommand(async () => await SubmitMaterialRequestAsync());
        UpdateMaterialRequestCommand = new RelayCommand(async () => await UpdateMaterialRequestAsync());
        ApproveMaterialCommand = new RelayCommand(async () => await ApproveMaterialAsync());
        RejectMaterialCommand = new RelayCommand(async () => await RejectMaterialAsync());
        OrderMaterialCommand = new RelayCommand(async () => await OrderMaterialAsync());
        DeliverMaterialCommand = new RelayCommand(async () => await DeliverMaterialAsync());
        EditMaterialCommand = new RelayCommand(() => LoadMaterialForEdit());
        CreateMaterialPaymentCommand = new RelayCommand(async () => await CreateMaterialPaymentAsync());
        CreateSupplierCommand = new RelayCommand(async () => await CreateSupplierAsync());
        CreateSupplierOfferCommand = new RelayCommand(async () => await CreateSupplierOfferAsync());

        // Risks
        RefreshRisksCommand = new RelayCommand(async () => await RefreshRisksAsync());
        UpdateRiskCommand = new RelayCommand(async () => await UpdateSelectedRiskAsync());
        CreateRiskCommand = new RelayCommand(async () => await CreateRiskAsync());

        // Reports
        LoadReportCommand = new RelayCommand(async () => await LoadReportAsync());

        // Admin
        CreateUserCommand = new RelayCommand(async () => await CreateUserAsync());
        ToggleUserActiveCommand = new RelayCommand(async () => await ToggleSelectedUserAsync());
        AddNormRuleCommand = new RelayCommand(async () => await AddNormRuleAsync());

        // Default landing section for role (данные грузятся, но окно открывается в главном меню)
        var first = NavigationItems.FirstOrDefault();
        if (first != null)
        {
            _selectedSection = first.Section;
            first.IsSelected = true;
            _selectedSectionTitle = first.Title;
        }
        _isHubVisible = true;
    }

    // Session & Role Info
    public string UserFullName => _session.FullName;
    public string UserLogin => _session.Login;
    public string RoleName => _session.RoleName;
    public string RoleCode => _session.RoleCode;

    public string UserInitials
    {
        get
        {
            var parts = UserFullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "СФ";
            return parts.Length == 1
                ? parts[0][..1].ToUpperInvariant()
                : (parts[0][..1] + parts[1][..1]).ToUpperInvariant();
        }
    }

    public string DatabaseModeLabel => _dbFactory.ProviderLabel;

    // Role Permissions (UI Control Visibility)
    public bool IsCeoDashboard => RoleCode == "CEO";
    public bool CanManageProjectsAndTeam => RoleCode == "CEO";
    public bool CanManageBudgets => RoleCode is "FinancialManager" or "CEO";
    public bool CanApproveVersion => RoleCode == "CEO";
    public bool CanCreateRequest => RoleCode is "ProcurementSpecialist" or "FinancialManager" or "CEO";
    public bool CanApproveOverrun => RoleCode == "CEO";
    public bool CanApproveRequest => RoleCode is "FinancialManager" or "CEO";
    public bool CanExecutePayment => RoleCode == "Accountant";
    public bool CanCreateAct => RoleCode is "ProjectManager" or "Accountant" or "ProcurementSpecialist";
    public bool CanRescheduleCalendar => RoleCode is "FinancialManager" or "CEO";
    public bool CanCreateContract => RoleCode == "ProcurementSpecialist";
    public bool CanOffsetAdvance => RoleCode is "Accountant" or "FinancialManager";
    public bool CanImportStatement => RoleCode == "Accountant";
    public bool CanCreateMaterialRequest => RoleCode == "ProjectManager";
    public bool CanSupplyMaterial => RoleCode == "ProcurementSpecialist";
    public bool CanSeeMaterialRequests => RoleCode is "ProjectManager" or "ProcurementSpecialist" or "Accountant" or "CEO";
    public bool CanSeeAccountingReports => RoleCode == "Accountant";
    public bool CanEditRisks => RoleCode is "RiskSpecialist" or "ProjectManager" or "CEO";
    public bool IsAdminRole => RoleCode == "Admin";

    // Navigation State
    public ObservableCollection<NavItemViewModel> NavigationItems { get; } = new();
    public ObservableCollection<NavItemViewModel> HubAttention { get; } = new();

    private bool _isHubVisible = true;
    public bool IsHubVisible
    {
        get => _isHubVisible;
        set
        {
            if (!SetField(ref _isHubVisible, value)) return;
            NotifySectionVisibility();
        }
    }

    public string HubGreeting => (DateTime.Now.Hour switch
    {
        < 6 => "Доброй ночи",
        < 12 => "Доброе утро",
        < 18 => "Добрый день",
        _ => "Добрый вечер"
    }) + ", " + UserFullName;

    public string HubScope => RoleCode switch
    {
        "CEO" => "Портфель всей организации · утверждение бюджетов и перерасхода",
        "FinancialManager" => "Оперативный контур · планирование бюджетов и акцепт (ЭЦП)",
        "Accountant" => "Фактическое исполнение платежей, выписки и экспорт в 1С",
        "ProcurementSpecialist" => "Закупки: реестр поставщиков, цены, договоры, заявки на материал",
        "ProjectManager" => "Строго назначенные проекты · заявки на материал и акты С-2",
        "RiskSpecialist" => "Реестр рисков, матрица 5×5 и расчёт резерва P80",
        "Admin" => "Учётные записи, НСИ, курсы валют и журнал аудита · 2FA обязательна",
        _ => "Финансовый контур строительной компании"
    };

    public string HubSectionCountText => $"Доступно разделов: {NavigationItems.Count}";

    private void NotifySectionVisibility()
    {
        OnPropertyChanged(nameof(IsDashboardSection));
        OnPropertyChanged(nameof(IsProjectsSection));
        OnPropertyChanged(nameof(IsRequestsSection));
        OnPropertyChanged(nameof(IsSiteActsSection));
        OnPropertyChanged(nameof(IsCalendarSection));
        OnPropertyChanged(nameof(IsContractsSection));
        OnPropertyChanged(nameof(IsRisksSection));
        OnPropertyChanged(nameof(IsReportsSection));
        OnPropertyChanged(nameof(IsAdminSection));
        OnPropertyChanged(nameof(IsAuditSection));
    }

    private AppSection _selectedSection;
    public AppSection SelectedSection
    {
        get => _selectedSection;
        private set
        {
            if (SetField(ref _selectedSection, value))
            {
                OnPropertyChanged(nameof(IsDashboardSection));
                OnPropertyChanged(nameof(IsProjectsSection));
                OnPropertyChanged(nameof(IsRequestsSection));
                OnPropertyChanged(nameof(IsSiteActsSection));
                OnPropertyChanged(nameof(IsCalendarSection));
                OnPropertyChanged(nameof(IsContractsSection));
                OnPropertyChanged(nameof(IsRisksSection));
                OnPropertyChanged(nameof(IsReportsSection));
                OnPropertyChanged(nameof(IsAdminSection));
                OnPropertyChanged(nameof(IsAuditSection));
            }
        }
    }

    private string _selectedSectionTitle = string.Empty;
    public string SelectedSectionTitle
    {
        get => _selectedSectionTitle;
        private set => SetField(ref _selectedSectionTitle, value);
    }

    public bool IsDashboardSection => !IsHubVisible && SelectedSection == AppSection.Dashboard && _allowedSections.Contains(AppSection.Dashboard);
    public bool IsProjectsSection => !IsHubVisible && SelectedSection == AppSection.ProjectsAndBudgets && _allowedSections.Contains(AppSection.ProjectsAndBudgets);
    public bool IsRequestsSection => !IsHubVisible && SelectedSection == AppSection.PaymentRequests && _allowedSections.Contains(AppSection.PaymentRequests);
    public bool IsSiteActsSection => !IsHubVisible && SelectedSection == AppSection.SiteActs && _allowedSections.Contains(AppSection.SiteActs);
    public bool IsCalendarSection => !IsHubVisible && SelectedSection == AppSection.PaymentCalendar && _allowedSections.Contains(AppSection.PaymentCalendar);
    public bool IsContractsSection => !IsHubVisible && SelectedSection == AppSection.ContractsAndStatements && _allowedSections.Contains(AppSection.ContractsAndStatements);
    public bool IsRisksSection => !IsHubVisible && SelectedSection == AppSection.RisksAndP80 && _allowedSections.Contains(AppSection.RisksAndP80);
    public bool IsReportsSection => !IsHubVisible && SelectedSection == AppSection.Reports && _allowedSections.Contains(AppSection.Reports);
    public bool IsAdminSection => !IsHubVisible && SelectedSection == AppSection.Administration && _allowedSections.Contains(AppSection.Administration);
    public bool IsAuditSection => !IsHubVisible && SelectedSection == AppSection.AuditLog && _allowedSections.Contains(AppSection.AuditLog);

    private string _statusMessage = "Готово";
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    private bool _isStatusError;
    public bool IsStatusError
    {
        get => _isStatusError;
        set => SetField(ref _isStatusError, value);
    }

    // Единый поиск по текущему разделу: фильтрует все таблицы раздела, не меняя данные.
    private string _sectionSearch = string.Empty;
    public string SectionSearch
    {
        get => _sectionSearch;
        set
        {
            if (!SetField(ref _sectionSearch, value)) return;
            ApplySectionSearch();
        }
    }

    public bool HasSectionSearch => !string.IsNullOrWhiteSpace(_sectionSearch);

    public string SectionSearchSummary
    {
        get
        {
            if (!HasSectionSearch || IsHubVisible) return string.Empty;
            int shown = GetSectionViews().Sum(view => view.Cast<object>().Count());
            return shown == 0 ? "Ничего не найдено" : $"Найдено: {shown}";
        }
    }

    /// <summary>Подсказка в строке поиска зависит от открытого раздела.</summary>
    public string SectionSearchPlaceholder => SelectedSection switch
    {
        AppSection.Dashboard => "Код или проект…",
        AppSection.ProjectsAndBudgets => "Проект, объект, статья…",
        AppSection.PaymentRequests => "Номер, договор, статья, статус…",
        AppSection.SiteActs => "Акт, этап, объект…",
        AppSection.PaymentCalendar => "Позиция графика, дата…",
        AppSection.ContractsAndStatements => "Договор, контрагент, УНП…",
        AppSection.RisksAndP80 => "Код, событие, владелец…",
        AppSection.Reports => "Любая ячейка отчёта…",
        AppSection.Administration => "Логин, ФИО, правило…",
        AppSection.AuditLog => "Пользователь, действие, объект…",
        _ => "Поиск по разделу…"
    };

    private IEnumerable<ICollectionView> GetSectionViews()
    {
        if (IsHubVisible) return Enumerable.Empty<ICollectionView>();

        IEnumerable<IEnumerable> collections = SelectedSection switch
        {
            AppSection.Dashboard => new IEnumerable[]
                { Forecasts, DashboardPendingRequests, DashboardCashDays, Notifications },
            AppSection.ProjectsAndBudgets => new IEnumerable[]
                { ProjectAssignments, FreeLimits, BudgetVersions, BudgetLimits },
            AppSection.PaymentRequests => new IEnumerable[]
                { MaterialRequests, PaymentRequests },
            AppSection.SiteActs => new IEnumerable[]
                { WorkStages, Acts },
            AppSection.PaymentCalendar => new IEnumerable[]
                { CalendarDays, ScheduleItems },
            AppSection.ContractsAndStatements => new IEnumerable[]
                { Contracts, MaterialRequests, Suppliers, SupplierOffers, Advances },
            AppSection.RisksAndP80 => new IEnumerable[]
                { Risks, Sensitivity },
            AppSection.Reports => new IEnumerable[] { ReportRows },
            AppSection.Administration => new IEnumerable[]
                { Users, NormRules, CurrencyRates },
            AppSection.AuditLog => new IEnumerable[] { AuditLogs },
            _ => Array.Empty<IEnumerable>()
        };

        return collections.Select(CollectionViewSource.GetDefaultView);
    }

    private void ApplySectionSearch()
    {
        var term = _sectionSearch.Trim();
        foreach (var view in GetSectionViews())
        {
            view.Filter = term.Length == 0 ? null : item => MatchesSearch(item, term);
            view.Refresh();
        }

        OnPropertyChanged(nameof(HasSectionSearch));
        OnPropertyChanged(nameof(SectionSearchSummary));
        OnPropertyChanged(nameof(SectionSearchPlaceholder));
    }

    /// <summary>Совпадение по любому простому полю строки — достаточно для быстрого поиска в таблицах.</summary>
    private static bool MatchesSearch(object? item, string term)
    {
        if (item == null) return false;

        foreach (var property in item.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0 || !IsSearchableType(property.PropertyType))
                continue;

            object? value;
            try { value = property.GetValue(item); }
            catch { continue; }

            if (value == null) continue;
            var text = value is DateTime date
                ? date.ToString("dd.MM.yyyy")
                : value.ToString();

            if (!string.IsNullOrEmpty(text) && text.Contains(term, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static bool IsSearchableType(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        return underlying == typeof(string)
            || underlying == typeof(decimal)
            || underlying == typeof(Guid)
            || underlying == typeof(DateTime)
            || underlying.IsPrimitive
            || underlying.IsEnum;
    }

    // Dashboard KPIs
    private string _kpiContractTotal = "0 тыс. BYN";
    public string KpiContractTotal { get => _kpiContractTotal; set => SetField(ref _kpiContractTotal, value); }
    private string _kpiApprovedBudget = "0 тыс. BYN";
    public string KpiApprovedBudget { get => _kpiApprovedBudget; set => SetField(ref _kpiApprovedBudget, value); }
    private string _kpiFreeLimit = "0 тыс. BYN";
    public string KpiFreeLimit { get => _kpiFreeLimit; set => SetField(ref _kpiFreeLimit, value); }
    private string _kpiReserveP80 = "0 тыс. BYN";
    public string KpiReserveP80 { get => _kpiReserveP80; set => SetField(ref _kpiReserveP80, value); }
    private string _kpiCashGap = "Нет";
    public string KpiCashGap { get => _kpiCashGap; set => SetField(ref _kpiCashGap, value); }

    // Lookups & Collections
    public ObservableCollection<LookupItem> ProjectLookups { get; } = new();
    public ObservableCollection<LookupItem> CalendarProjectLookups { get; } = new();
    public ObservableCollection<LookupItem> ObjectLookups { get; } = new();
    public ObservableCollection<LookupItem> OutgoingContractLookups { get; } = new();
    public ObservableCollection<LookupItem> CostItemLookups { get; } = new();
    public ObservableCollection<LookupItem> RoleLookups { get; } = new();
    public ObservableCollection<LookupItem> ProjectManagerUserLookups { get; } = new();
    public ObservableCollection<LookupItem> AssignableUserLookups { get; } = new();
    public ObservableCollection<LookupItem> DraftVersionLookups { get; } = new();
    public ObservableCollection<ProjectAssignmentGridRow> ProjectAssignments { get; } = new();

    public ObservableCollection<ForecastGridRow> Forecasts { get; } = new();
    public ObservableCollection<PaymentRequestGridRow> DashboardPendingRequests { get; } = new();
    public ObservableCollection<CashDayGridRow> DashboardCashDays { get; } = new();
    public ObservableCollection<NotificationGridRow> Notifications { get; } = new();
    public ObservableCollection<FreeLimitGridRow> FreeLimits { get; } = new();
    public ObservableCollection<BudgetVersionGridRow> BudgetVersions { get; } = new();
    public ObservableCollection<BudgetLimitGridRow> BudgetLimits { get; } = new();
    public ObservableCollection<StageGridRow> WorkStages { get; } = new();
    public ObservableCollection<PaymentRequestGridRow> PaymentRequests { get; } = new();
    public ObservableCollection<Document> Acts { get; } = new();
    public ObservableCollection<CashDayGridRow> CalendarDays { get; } = new();
    public ObservableCollection<ContractScheduleItem> ScheduleItems { get; } = new();
    public ObservableCollection<ContractGridRow> Contracts { get; } = new();
    public ObservableCollection<AdvanceGridRow> Advances { get; } = new();
    public ObservableCollection<MaterialRequestGridRow> MaterialRequests { get; } = new();
    public ObservableCollection<SupplierGridRow> Suppliers { get; } = new();
    public ObservableCollection<SupplierOfferGridRow> SupplierOffers { get; } = new();
    public ObservableCollection<LookupItem> SupplierOfferLookups { get; } = new();
    public ObservableCollection<LookupItem> SupplierLookups { get; } = new();
    public ObservableCollection<RiskGridRow> Risks { get; } = new();
    public ObservableCollection<RiskMatrixCellView> RiskMatrix { get; } = new();
    public ObservableCollection<SensitivityFactorResult> Sensitivity { get; } = new();
    public ObservableCollection<User> Users { get; } = new();
    public ObservableCollection<NormRule> NormRules { get; } = new();
    public ObservableCollection<CurrencyRate> CurrencyRates { get; } = new();
    public ObservableCollection<AuditLog> AuditLogs { get; } = new();
    public ObservableCollection<ReportRowView> ReportRows { get; } = new();

    // Budgets Form Inputs
    private LookupItem? _budgetProject;
    public LookupItem? BudgetProject { get => _budgetProject; set => SetField(ref _budgetProject, value); }
    private string _budgetComment = "Плановая корректировка лимитов";
    public string BudgetComment { get => _budgetComment; set => SetField(ref _budgetComment, value); }
    private BudgetVersionGridRow? _selectedBudgetVersion;
    public BudgetVersionGridRow? SelectedBudgetVersion { get => _selectedBudgetVersion; set => SetField(ref _selectedBudgetVersion, value); }
    private BudgetLimitGridRow? _selectedBudgetLimit;
    public BudgetLimitGridRow? SelectedBudgetLimit
    {
        get => _selectedBudgetLimit;
        set
        {
            if (SetField(ref _selectedBudgetLimit, value) && value != null)
                LimitAmountInput = value.Amount.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
    private string _limitAmountInput = "0.00";
    public string LimitAmountInput { get => _limitAmountInput; set => SetField(ref _limitAmountInput, value); }

    // Requests & Acts Form Inputs
    public List<StatusFilterChoice> RequestStatusFilters { get; } = new()
    {
        new(null, "Все заявки"),
        new("Blocked", "Заблокирована"),
        new("PendingApproval", "На согласовании"),
        new("Approved", "Согласована"),
        new("Executed", "Исполнена"),
        new("Returned", "Возвращена"),
        new("Rejected", "Отклонена")
    };
    private StatusFilterChoice _selectedRequestStatusFilter = new(null, "Все заявки");
    public StatusFilterChoice SelectedRequestStatusFilter
    {
        get => _selectedRequestStatusFilter;
        set
        {
            if (SetField(ref _selectedRequestStatusFilter, value))
                _ = LoadRequestsAsync();
        }
    }

    private PaymentRequestGridRow? _selectedRequest;
    public PaymentRequestGridRow? SelectedRequest
    {
        get => _selectedRequest;
        set
        {
            if (SetField(ref _selectedRequest, value))
                _ = LoadSelectedRequestCardAsync(value);
        }
    }
    private string _selectedRequestCardSummary = "Выберите заявку в таблице выше для просмотра расчёта Lдост, Oост, документов-оснований и истории переходов.";
    public string SelectedRequestCardSummary { get => _selectedRequestCardSummary; set => SetField(ref _selectedRequestCardSummary, value); }
    private string _selectedRequestHistoryText = string.Empty;
    public string SelectedRequestHistoryText { get => _selectedRequestHistoryText; set => SetField(ref _selectedRequestHistoryText, value); }

    private string _actionReasonInput = "Согласовано";
    public string ActionReasonInput { get => _actionReasonInput; set => SetField(ref _actionReasonInput, value); }
    private string _paymentOrderInput = string.Empty;
    public string PaymentOrderInput { get => _paymentOrderInput; set => SetField(ref _paymentOrderInput, value); }

    public List<RequestTypeChoice> RequestTypes { get; } = new()
    {
        new(RequestType.CurrentPayment, "Текущий платёж"),
        new(RequestType.Advance, "Новый аванс")
    };
    private RequestTypeChoice _newReqType = new(RequestType.CurrentPayment, "Текущий платёж");
    public RequestTypeChoice NewReqType { get => _newReqType; set => SetField(ref _newReqType, value); }
    private LookupItem? _newReqObject;
    public LookupItem? NewReqObject { get => _newReqObject; set => SetField(ref _newReqObject, value); }
    private LookupItem? _newReqContract;
    public LookupItem? NewReqContract { get => _newReqContract; set => SetField(ref _newReqContract, value); }
    private LookupItem? _newReqCostItem;
    public LookupItem? NewReqCostItem { get => _newReqCostItem; set => SetField(ref _newReqCostItem, value); }
    public List<string> Currencies { get; } = new() { "BYN", "USD", "EUR", "RUB" };
    private string _newReqCurrency = "BYN";
    public string NewReqCurrency { get => _newReqCurrency; set => SetField(ref _newReqCurrency, value); }
    private string _newReqAmount = "320.00";
    public string NewReqAmount { get => _newReqAmount; set => SetField(ref _newReqAmount, value); }
    private string _newReqDate = DateTime.Today.ToString("yyyy-MM-dd");
    public string NewReqDate { get => _newReqDate; set => SetField(ref _newReqDate, value); }
    private string _newReqDocNo = "С-2/341";
    public string NewReqDocNo { get => _newReqDocNo; set => SetField(ref _newReqDocNo, value); }
    private string _newReqPurpose = "Оплата монолитных работ";
    public string NewReqPurpose { get => _newReqPurpose; set => SetField(ref _newReqPurpose, value); }

    // Site Act Inputs
    private LookupItem? _newActObject;
    public LookupItem? NewActObject { get => _newActObject; set => SetField(ref _newActObject, value); }
    private LookupItem? _newActContract;
    public LookupItem? NewActContract { get => _newActContract; set => SetField(ref _newActContract, value); }
    private string _newActNumber = "С-2/204";
    public string NewActNumber { get => _newActNumber; set => SetField(ref _newActNumber, value); }
    private string _newActGross = "350.00";
    public string NewActGross { get => _newActGross; set => SetField(ref _newActGross, value); }
    private string _newActOffset = "50.00";
    public string NewActOffset { get => _newActOffset; set => SetField(ref _newActOffset, value); }
    private string _newActRetention = "17.50";
    public string NewActRetention { get => _newActRetention; set => SetField(ref _newActRetention, value); }
    private string _newActDesc = "Монтаж ограждающих конструкций и устройство стяжки";
    public string NewActDesc { get => _newActDesc; set => SetField(ref _newActDesc, value); }

    // Calendar Inputs
    private LookupItem? _calendarProject;
    public LookupItem? CalendarProject { get => _calendarProject; set => SetField(ref _calendarProject, value); }
    public List<int> HorizonOptions { get; } = new() { 5, 30, 90 };
    private int _calendarHorizonDays = 90;
    public int CalendarHorizonDays { get => _calendarHorizonDays; set => SetField(ref _calendarHorizonDays, value); }
    private string _calendarSummaryText = string.Empty;
    public string CalendarSummaryText { get => _calendarSummaryText; set => SetField(ref _calendarSummaryText, value); }
    private ContractScheduleItem? _selectedScheduleItem;
    public ContractScheduleItem? SelectedScheduleItem
    {
        get => _selectedScheduleItem;
        set
        {
            if (SetField(ref _selectedScheduleItem, value) && value != null)
                RescheduleDateInput = value.PlannedDate.ToString("yyyy-MM-dd");
        }
    }
    private string _rescheduleDateInput = DateTime.Today.ToString("yyyy-MM-dd");
    public string RescheduleDateInput { get => _rescheduleDateInput; set => SetField(ref _rescheduleDateInput, value); }

    // Contracts & Statements Inputs
    private string _newContractNumber = "ПД-2026/19";
    public string NewContractNumber { get => _newContractNumber; set => SetField(ref _newContractNumber, value); }
    private string _newContractCounterparty = "ООО БелСтройПоставка";
    public string NewContractCounterparty { get => _newContractCounterparty; set => SetField(ref _newContractCounterparty, value); }
    private string _newContractUnp = "192345678";
    public string NewContractUnp { get => _newContractUnp; set => SetField(ref _newContractUnp, value); }
    private string _newContractAmount = "1500.00";
    public string NewContractAmount { get => _newContractAmount; set => SetField(ref _newContractAmount, value); }
    private string _newContractSpec = "Поставка арматуры и ЖБИ по графику";
    public string NewContractSpec { get => _newContractSpec; set => SetField(ref _newContractSpec, value); }

    private AdvanceGridRow? _selectedAdvance;
    public AdvanceGridRow? SelectedAdvance { get => _selectedAdvance; set => SetField(ref _selectedAdvance, value); }
    private string _advanceOffsetInput = "50.00";
    public string AdvanceOffsetInput { get => _advanceOffsetInput; set => SetField(ref _advanceOffsetInput, value); }
    private string _statementContent =
        "BankOperationId;Date;Amount;Currency;Counterparty;RequestNumber;Purpose;OrderNo\n" +
        "OP-2026-9001;2026-11-10;850.00;BYN;ОАО Белорусский цементный завод;ЗП-20261110-0003;Оплата по акту С-2 № 18;ПП-103";
    public string StatementContent { get => _statementContent; set => SetField(ref _statementContent, value); }

    // Material requests: прораб описывает потребность, снабженец подбирает поставщика
    private MaterialRequestGridRow? _selectedMaterialRequest;
    public MaterialRequestGridRow? SelectedMaterialRequest
    {
        get => _selectedMaterialRequest;
        set
        {
            if (SetField(ref _selectedMaterialRequest, value) && value != null)
            {
                SupplySupplierName = value.SupplierName;
                SupplyAgreedUnitPrice = (value.AgreedUnitPrice ?? 0m).ToString("0.00", CultureInfo.InvariantCulture);
                SupplyComment = value.SupplyComment;
                SupplyOffer = value.SupplierOfferId.HasValue
                    ? SupplierOfferLookups.FirstOrDefault(o => o.Id == value.SupplierOfferId.Value)
                    : null;
            }
        }
    }

    private Guid? _editingMaterialId;
    public Guid? EditingMaterialId
    {
        get => _editingMaterialId;
        set
        {
            if (SetField(ref _editingMaterialId, value))
                OnPropertyChanged(nameof(IsEditingMaterial));
        }
    }
    public bool IsEditingMaterial => EditingMaterialId.HasValue;

    private string _editingMaterialNumber = string.Empty;
    public string EditingMaterialNumber { get => _editingMaterialNumber; set => SetField(ref _editingMaterialNumber, value); }

    private LookupItem? _newMaterialObject;
    public LookupItem? NewMaterialObject { get => _newMaterialObject; set => SetField(ref _newMaterialObject, value); }
    private LookupItem? _newMaterialCostItem;
    public LookupItem? NewMaterialCostItem { get => _newMaterialCostItem; set => SetField(ref _newMaterialCostItem, value); }
    private string _newMaterialName = string.Empty;
    public string NewMaterialName { get => _newMaterialName; set => SetField(ref _newMaterialName, value); }
    private string _newMaterialUnit = "шт.";
    public string NewMaterialUnit { get => _newMaterialUnit; set => SetField(ref _newMaterialUnit, value); }
    private string _newMaterialQty = "10";
    public string NewMaterialQty { get => _newMaterialQty; set => SetField(ref _newMaterialQty, value); }
    private string _newMaterialDate = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd");
    public string NewMaterialDate { get => _newMaterialDate; set => SetField(ref _newMaterialDate, value); }
    private string _newMaterialPurpose = string.Empty;
    public string NewMaterialPurpose { get => _newMaterialPurpose; set => SetField(ref _newMaterialPurpose, value); }
    private string _newMaterialNotes = string.Empty;
    public string NewMaterialNotes { get => _newMaterialNotes; set => SetField(ref _newMaterialNotes, value); }
    private bool _newMaterialSubmitImmediately = true;
    public bool NewMaterialSubmitImmediately { get => _newMaterialSubmitImmediately; set => SetField(ref _newMaterialSubmitImmediately, value); }

    private LookupItem? _supplyContract;
    public LookupItem? SupplyContract { get => _supplyContract; set => SetField(ref _supplyContract, value); }
    private string _supplySupplierName = string.Empty;
    public string SupplySupplierName { get => _supplySupplierName; set => SetField(ref _supplySupplierName, value); }
    private string _supplyAgreedUnitPrice = "0.00";
    public string SupplyAgreedUnitPrice { get => _supplyAgreedUnitPrice; set => SetField(ref _supplyAgreedUnitPrice, value); }
    private string _supplyComment = string.Empty;
    public string SupplyComment { get => _supplyComment; set => SetField(ref _supplyComment, value); }
    private string _supplyRejectReason = "Уточните марку и объём материала";
    public string SupplyRejectReason { get => _supplyRejectReason; set => SetField(ref _supplyRejectReason, value); }

    private LookupItem? _supplyOffer;
    public LookupItem? SupplyOffer
    {
        get => _supplyOffer;
        set
        {
            if (!SetField(ref _supplyOffer, value)) return;

            if (value != null && value.Id != Guid.Empty)
            {
                var offer = SupplierOffers.FirstOrDefault(o => o.Id == value.Id);
                if (offer != null)
                {
                    SupplySupplierName = offer.SupplierName;
                    SupplyAgreedUnitPrice = offer.UnitPrice.ToString("0.00", CultureInfo.InvariantCulture);
                    // Договор подбирается по контрагенту; при отсутствии — оставляем пустым для автоподбора.
                    SupplyContract = OutgoingContractLookups.FirstOrDefault(
                        c => c.Display.Contains(offer.SupplierName, StringComparison.OrdinalIgnoreCase));
                }
            }

            OnPropertyChanged(nameof(SupplyOfferSummary));
        }
    }

    public string SupplyOfferSummary
    {
        get
        {
            var offer = SupplyOffer == null ? null : SupplierOffers.FirstOrDefault(o => o.Id == SupplyOffer.Id);
            if (offer == null)
                return "Выберите предложение поставщика из реестра — цена и срок подставятся автоматически.";

            return $"{offer.SupplierName} · {offer.UnitPrice:N2} BYN / {offer.Unit} · срок {offer.DeliveryDays} дн.";
        }
    }

    // Реестр поставщиков и предложений (ведёт снабженец)
    private string _newSupplierName = string.Empty;
    public string NewSupplierName { get => _newSupplierName; set => SetField(ref _newSupplierName, value); }
    private string _newSupplierUnp = string.Empty;
    public string NewSupplierUnp { get => _newSupplierUnp; set => SetField(ref _newSupplierUnp, value); }
    private string _newSupplierContact = string.Empty;
    public string NewSupplierContact { get => _newSupplierContact; set => SetField(ref _newSupplierContact, value); }
    private string _newSupplierPhone = string.Empty;
    public string NewSupplierPhone { get => _newSupplierPhone; set => SetField(ref _newSupplierPhone, value); }
    private string _newSupplierNotes = string.Empty;
    public string NewSupplierNotes { get => _newSupplierNotes; set => SetField(ref _newSupplierNotes, value); }

    private LookupItem? _newOfferSupplier;
    public LookupItem? NewOfferSupplier { get => _newOfferSupplier; set => SetField(ref _newOfferSupplier, value); }
    private string _newOfferMaterial = string.Empty;
    public string NewOfferMaterial { get => _newOfferMaterial; set => SetField(ref _newOfferMaterial, value); }
    private string _newOfferUnit = "шт.";
    public string NewOfferUnit { get => _newOfferUnit; set => SetField(ref _newOfferUnit, value); }
    private string _newOfferPrice = "100.00";
    public string NewOfferPrice { get => _newOfferPrice; set => SetField(ref _newOfferPrice, value); }
    private string _newOfferDays = "5";
    public string NewOfferDays { get => _newOfferDays; set => SetField(ref _newOfferDays, value); }
    private string _newOfferNotes = string.Empty;
    public string NewOfferNotes { get => _newOfferNotes; set => SetField(ref _newOfferNotes, value); }

    // Risks Inputs
    private LookupItem? _riskProject;
    public LookupItem? RiskProject { get => _riskProject; set => SetField(ref _riskProject, value); }
    private string _riskSummaryEmv = "0.00";
    public string RiskSummaryEmv { get => _riskSummaryEmv; set => SetField(ref _riskSummaryEmv, value); }
    private string _riskSummarySigma = "0.00";
    public string RiskSummarySigma { get => _riskSummarySigma; set => SetField(ref _riskSummarySigma, value); }
    private string _riskSummaryP80 = "0.00";
    public string RiskSummaryP80 { get => _riskSummaryP80; set => SetField(ref _riskSummaryP80, value); }
    private string _riskSummaryResidual = "0.00";
    public string RiskSummaryResidual { get => _riskSummaryResidual; set => SetField(ref _riskSummaryResidual, value); }

    private RiskGridRow? _selectedRisk;
    public RiskGridRow? SelectedRisk
    {
        get => _selectedRisk;
        set
        {
            if (SetField(ref _selectedRisk, value) && value != null)
            {
                EditRiskProb = value.Probability.ToString("0.00", CultureInfo.InvariantCulture);
                EditRiskImpact = value.MonetaryImpact.ToString("0", CultureInfo.InvariantCulture);
            }
        }
    }
    private string _editRiskProb = "0.35";
    public string EditRiskProb { get => _editRiskProb; set => SetField(ref _editRiskProb, value); }
    private string _editRiskImpact = "400";
    public string EditRiskImpact { get => _editRiskImpact; set => SetField(ref _editRiskImpact, value); }
    private string _newRiskCode = "R-13";
    public string NewRiskCode { get => _newRiskCode; set => SetField(ref _newRiskCode, value); }
    private string _newRiskEvent = "Задержка поставки электрощитового оборудования";
    public string NewRiskEvent { get => _newRiskEvent; set => SetField(ref _newRiskEvent, value); }
    private string _newRiskProb = "0.25";
    public string NewRiskProb { get => _newRiskProb; set => SetField(ref _newRiskProb, value); }
    private string _newRiskImpact = "280";
    public string NewRiskImpact { get => _newRiskImpact; set => SetField(ref _newRiskImpact, value); }

    // Reports
    public List<ReportChoice> ReportChoices { get; }
    private ReportChoice? _selectedReportChoice;
    public ReportChoice? SelectedReportChoice
    {
        get => _selectedReportChoice;
        set
        {
            if (SetField(ref _selectedReportChoice, value))
                _ = LoadReportAsync();
        }
    }
    private string _reportSubtitle = string.Empty;
    public string ReportSubtitle { get => _reportSubtitle; set => SetField(ref _reportSubtitle, value); }
    private string _rCol1 = "Колонка 1"; public string RCol1 { get => _rCol1; set => SetField(ref _rCol1, value); }
    private string _rCol2 = "Колонка 2"; public string RCol2 { get => _rCol2; set => SetField(ref _rCol2, value); }
    private string _rCol3 = "Колонка 3"; public string RCol3 { get => _rCol3; set => SetField(ref _rCol3, value); }
    private string _rCol4 = "Колонка 4"; public string RCol4 { get => _rCol4; set => SetField(ref _rCol4, value); }
    private string _rCol5 = "Колонка 5"; public string RCol5 { get => _rCol5; set => SetField(ref _rCol5, value); }
    private string _rCol6 = "Колонка 6"; public string RCol6 { get => _rCol6; set => SetField(ref _rCol6, value); }

    // Admin Inputs
    private User? _selectedUser;
    public User? SelectedUser { get => _selectedUser; set => SetField(ref _selectedUser, value); }
    private string _newUserLogin = "economist1";
    public string NewUserLogin { get => _newUserLogin; set => SetField(ref _newUserLogin, value); }
    private string _newUserFullName = "Иванов И.И.";
    public string NewUserFullName { get => _newUserFullName; set => SetField(ref _newUserFullName, value); }
    private string _newUserPassword = "StroyFin2026!";
    public string NewUserPassword { get => _newUserPassword; set => SetField(ref _newUserPassword, value); }
    private LookupItem? _newUserRole;
    public LookupItem? NewUserRole { get => _newUserRole; set => SetField(ref _newUserRole, value); }
    private string _newRuleCode = "NORM-05";
    public string NewRuleCode { get => _newRuleCode; set => SetField(ref _newRuleCode, value); }
    private string _newRuleName = "Макс. аванс субподрядчику";
    public string NewRuleName { get => _newRuleName; set => SetField(ref _newRuleName, value); }
    private string _newRuleValue = "До 50 % стоимости этапа";
    public string NewRuleValue { get => _newRuleValue; set => SetField(ref _newRuleValue, value); }

    // CEO Project Creation, Object/Stage & Team Assignment Inputs
    private string _newProjectCode = "PRJ-2026-03";
    public string NewProjectCode { get => _newProjectCode; set => SetField(ref _newProjectCode, value); }
    private string _newProjectName = string.Empty;
    public string NewProjectName { get => _newProjectName; set => SetField(ref _newProjectName, value); }
    private string _newProjectContractValue = "10000.00";
    public string NewProjectContractValue { get => _newProjectContractValue; set => SetField(ref _newProjectContractValue, value); }
    private string _newProjectCurrency = "BYN";
    public string NewProjectCurrency { get => _newProjectCurrency; set => SetField(ref _newProjectCurrency, value); }
    private string _newProjectInitialCash = "1500.00";
    public string NewProjectInitialCash { get => _newProjectInitialCash; set => SetField(ref _newProjectInitialCash, value); }
    private string _newProjectMinCash = "500.00";
    public string NewProjectMinCash { get => _newProjectMinCash; set => SetField(ref _newProjectMinCash, value); }
    private string _newProjectStartDate = DateTime.Today.ToString("yyyy-MM-dd");
    public string NewProjectStartDate { get => _newProjectStartDate; set => SetField(ref _newProjectStartDate, value); }
    private string _newProjectEndDate = DateTime.Today.AddYears(1).ToString("yyyy-MM-dd");
    public string NewProjectEndDate { get => _newProjectEndDate; set => SetField(ref _newProjectEndDate, value); }
    private string _newProjectObjectName = string.Empty;
    public string NewProjectObjectName { get => _newProjectObjectName; set => SetField(ref _newProjectObjectName, value); }
    private string _newProjectObjectAddress = string.Empty;
    public string NewProjectObjectAddress { get => _newProjectObjectAddress; set => SetField(ref _newProjectObjectAddress, value); }
    private LookupItem? _selectedNewProjectManager;
    public LookupItem? SelectedNewProjectManager { get => _selectedNewProjectManager; set => SetField(ref _selectedNewProjectManager, value); }

    private LookupItem? _objectStageProject;
    public LookupItem? ObjectStageProject { get => _objectStageProject; set => SetField(ref _objectStageProject, value); }
    private string _newObjectName = string.Empty;
    public string NewObjectName { get => _newObjectName; set => SetField(ref _newObjectName, value); }
    private string _newObjectAddress = string.Empty;
    public string NewObjectAddress { get => _newObjectAddress; set => SetField(ref _newObjectAddress, value); }
    private string _newStageName = string.Empty;
    public string NewStageName { get => _newStageName; set => SetField(ref _newStageName, value); }
    private string _newStagePvInput = "1200.00";
    public string NewStagePvInput { get => _newStagePvInput; set => SetField(ref _newStagePvInput, value); }

    private LookupItem? _assignProject;
    public LookupItem? AssignProject { get => _assignProject; set => SetField(ref _assignProject, value); }
    private LookupItem? _assignUser;
    public LookupItem? AssignUser
    {
        get => _assignUser;
        set
        {
            if (!SetField(ref _assignUser, value)) return;
            if (value == null) return;
            // Руководителем проекта (primary manager) может быть только прораб.
            if (!value.CanBePrimaryManager)
                AssignIsPrimaryManager = false;
            AssignRoleInput = value.CanBePrimaryManager
                ? "Руководитель проекта (прораб)"
                : "Участник проекта";
        }
    }
    private string _assignRoleInput = "Руководитель проекта (прораб)";
    public string AssignRoleInput
    {
        get => _assignRoleInput;
        set
        {
            if (SetField(ref _assignRoleInput, value))
                OnPropertyChanged(nameof(AssignRoleDisplay));
        }
    }

    /// <summary>Отображаемое название проектной роли; значение модели остаётся русским.</summary>
    public string AssignRoleDisplay => Loc.TranslateText(AssignRoleInput);
    private bool _assignIsPrimaryManager = true;
    public bool AssignIsPrimaryManager { get => _assignIsPrimaryManager; set => SetField(ref _assignIsPrimaryManager, value); }
    private ProjectAssignmentGridRow? _selectedAssignment;
    public ProjectAssignmentGridRow? SelectedAssignment { get => _selectedAssignment; set => SetField(ref _selectedAssignment, value); }

    private LookupItem? _selectedDraftVersionLookup;
    public LookupItem? SelectedDraftVersionLookup { get => _selectedDraftVersionLookup; set => SetField(ref _selectedDraftVersionLookup, value); }
    private LookupItem? _newLimitObject;
    public LookupItem? NewLimitObject { get => _newLimitObject; set => SetField(ref _newLimitObject, value); }
    private LookupItem? _newLimitCostItem;
    public LookupItem? NewLimitCostItem { get => _newLimitCostItem; set => SetField(ref _newLimitCostItem, value); }
    private string _newLimitAmountInput = "5000.00";
    public string NewLimitAmountInput { get => _newLimitAmountInput; set => SetField(ref _newLimitAmountInput, value); }

    // Commands
    public RelayCommand<NavItemViewModel> SelectSectionCommand { get; }
    public RelayCommand RefreshCommand { get; }
    public RelayCommand GoHomeCommand { get; }
    public RelayCommand ClearSectionSearchCommand { get; }
    public RelayCommand CreateProjectCommand { get; }
    public RelayCommand AddObjectStageCommand { get; }
    public RelayCommand AssignMemberCommand { get; }
    public RelayCommand RemoveMemberCommand { get; }
    public RelayCommand AddDraftLimitCommand { get; }
    public RelayCommand CreateBudgetVersionCommand { get; }
    public RelayCommand UpdateLimitCommand { get; }
    public RelayCommand ApproveVersionCommand { get; }
    public RelayCommand CreateRequestCommand { get; }
    public RelayCommand ApproveOverrunCommand { get; }
    public RelayCommand RejectOverrunCommand { get; }
    public RelayCommand ApproveRequestCommand { get; }
    public RelayCommand ReturnRequestCommand { get; }
    public RelayCommand ExecutePaymentCommand { get; }
    public RelayCommand CreateActCommand { get; }
    public RelayCommand RefreshCalendarCommand { get; }
    public RelayCommand RescheduleScheduleItemCommand { get; }
    public RelayCommand CreateContractCommand { get; }
    public RelayCommand OffsetAdvanceCommand { get; }
    public RelayCommand ImportStatementCommand { get; }
    public RelayCommand CreateMaterialRequestCommand { get; }
    public RelayCommand SubmitMaterialRequestCommand { get; }
    public RelayCommand UpdateMaterialRequestCommand { get; }
    public RelayCommand ApproveMaterialCommand { get; }
    public RelayCommand RejectMaterialCommand { get; }
    public RelayCommand OrderMaterialCommand { get; }
    public RelayCommand DeliverMaterialCommand { get; }
    public RelayCommand EditMaterialCommand { get; }
    public RelayCommand CreateMaterialPaymentCommand { get; }
    public RelayCommand CreateSupplierCommand { get; }
    public RelayCommand CreateSupplierOfferCommand { get; }
    public RelayCommand RefreshRisksCommand { get; }
    public RelayCommand UpdateRiskCommand { get; }
    public RelayCommand CreateRiskCommand { get; }
    public RelayCommand LoadReportCommand { get; }
    public RelayCommand CreateUserCommand { get; }
    public RelayCommand ToggleUserActiveCommand { get; }
    public RelayCommand AddNormRuleCommand { get; }

    public async Task SelectSectionAsync(AppSection section)
    {
        if (!_allowedSections.Contains(section)) return;
        if (SelectedSection != section) SectionSearch = string.Empty;
        IsHubVisible = false;
        foreach (var item in NavigationItems)
            item.IsSelected = item.Section == section;

        SelectedSectionTitle = NavigationItems.FirstOrDefault(i => i.Section == section)?.Title ?? string.Empty;
        SelectedSection = section;
        await LoadCurrentSectionAsync();
    }

    public async Task LoadAllAsync()
    {
        await RunSafeAsync(async () =>
        {
            await LoadLookupsAsync();
            await LoadCurrentSectionAsync();
            await RefreshHubBadgesAsync();
            SetStatus($"Данные обновлены ({DatabaseModeLabel}).", false);
        });
    }

    /// <summary>Счётчики на плитках главного меню — те же контрольные точки, что в веб-клиенте.</summary>
    private async Task RefreshHubBadgesAsync()
    {
        try
        {
            using var scope = _dbFactory.CreateScope();
            var db = scope.Db;
            var pendingRequests = await db.PaymentRequests.CountAsync(r => !r.IsDeleted
                && (r.Status == RequestStatus.PendingApproval || r.Status == RequestStatus.Blocked));
            var pendingMaterials = await db.MaterialRequests.CountAsync(m => !m.IsDeleted
                && (m.Status == MaterialRequestStatus.Submitted || m.Status == MaterialRequestStatus.Draft));
            var unread = await db.Notifications.CountAsync(n => !n.IsRead);
            var highRisks = await db.Risks.CountAsync(r => !r.IsDeleted && r.IntegralScore >= 15
                && r.Status != RiskStatus.Closed && r.Status != RiskStatus.Realized);
            var contracts = await db.Contracts.CountAsync(c => !c.IsDeleted && c.StartDate <= DateTime.Now && c.EndDate >= DateTime.Now);
            var projects = await db.Projects.CountAsync(p => !p.IsDeleted);

            foreach (var item in NavigationItems)
            {
                item.BadgeText = item.Section switch
                {
                    AppSection.Dashboard when unread > 0 => $"{unread} уведомл.",
                    AppSection.ProjectsAndBudgets when projects > 0 => $"{projects} {Plural(projects, "проект", "проекта", "проектов")}",
                    AppSection.PaymentRequests when pendingRequests + pendingMaterials > 0 => $"{pendingRequests + pendingMaterials} · ждёт",
                    AppSection.ContractsAndStatements when contracts > 0 => $"{contracts} действ.",
                    AppSection.RisksAndP80 when highRisks > 0 => $"{highRisks} · высокий",
                    _ => null
                };
            }

            HubAttention.Clear();
            if (pendingRequests > 0)
            {
                var requestTile = NavigationItems.FirstOrDefault(i => i.Section == AppSection.PaymentRequests);
                if (requestTile != null) HubAttention.Add(requestTile);
            }
            if (highRisks > 0)
            {
                var riskTile = NavigationItems.FirstOrDefault(i => i.Section == AppSection.RisksAndP80);
                if (riskTile != null && !HubAttention.Contains(riskTile)) HubAttention.Add(riskTile);
            }
            if (pendingMaterials > 0)
            {
                var materialTile = NavigationItems.FirstOrDefault(i => i.Section == AppSection.SiteActs)
                    ?? NavigationItems.FirstOrDefault(i => i.Section == AppSection.PaymentRequests);
                if (materialTile != null && !HubAttention.Contains(materialTile)) HubAttention.Add(materialTile);
            }
            OnPropertyChanged(nameof(HubAttentionCountText));
            OnPropertyChanged(nameof(HasHubAttention));
        }
        catch
        {
            // Счётчики не должны ломать загрузку раздела.
        }
    }

    public bool HasHubAttention => HubAttention.Count > 0;

    private void OnLanguageChanged()
    {
        ResetLocalizedDefaults();
        OnPropertyChanged(nameof(AssignRoleDisplay));
    }

    /// <summary>Отписывает модель от глобального события языка при закрытии окна.</summary>
    public void DetachLocalization() => LocalizationManager.LanguageChanged -= OnLanguageChanged;

    /// <summary>Заполняет демонстрационные значения формы на выбранном языке.</summary>
    private void ResetLocalizedDefaults()
    {
        SetLocalizedDefault(ref _newProjectName, nameof(NewProjectName), "Новый строительный проект");
        SetLocalizedDefault(ref _newProjectObjectName, nameof(NewProjectObjectName), "Основной корпус (1-я очередь)");
        SetLocalizedDefault(ref _newProjectObjectAddress, nameof(NewProjectObjectAddress), "г. Минск");
        SetLocalizedDefault(ref _newObjectName, nameof(NewObjectName), "Второй корпус");
        SetLocalizedDefault(ref _newObjectAddress, nameof(NewObjectAddress), "г. Минск");
        SetLocalizedDefault(ref _newStageName, nameof(NewStageName), "Нулевой цикл и фундамент");
    }

    private void SetLocalizedDefault(ref string field, string propertyName, string russian)
    {
        Loc.TryGet(russian, out var belarusian);
        if (string.IsNullOrEmpty(field) || field == russian || field == belarusian)
        {
            field = Loc.IsBy ? belarusian : russian;
            OnPropertyChanged(propertyName);
        }
    }

    private static string Plural(int count, string one, string few, string many)
    {
        int mod100 = Math.Abs(count) % 100;
        int mod10 = mod100 % 10;
        if (mod100 is >= 11 and <= 14) return many;
        return mod10 switch
        {
            1 => one,
            >= 2 and <= 4 => few,
            _ => many
        };
    }

    public string HubAttentionCountText => HubAttention.Count == 0
        ? "Все контрольные точки в норме"
        : $"Требует внимания: {HubAttention.Count}";

    private async Task LoadCurrentSectionAsync()
    {
        switch (SelectedSection)
        {
            case AppSection.Dashboard: await LoadDashboardAsync(); break;
            case AppSection.ProjectsAndBudgets: await LoadBudgetsAsync(); break;
            case AppSection.PaymentRequests: await LoadRequestsAsync(); break;
            case AppSection.SiteActs: await LoadSiteActsAsync(); break;
            case AppSection.PaymentCalendar: await RefreshCalendarAsync(); break;
            case AppSection.ContractsAndStatements: await LoadContractsAsync(); break;
            case AppSection.RisksAndP80: await RefreshRisksAsync(); break;
            case AppSection.Reports: await LoadReportAsync(); break;
            case AppSection.Administration: await LoadAdminAsync(); break;
            case AppSection.AuditLog: await LoadAuditLogsAsync(); break;
        }

        ApplySectionSearch();
    }

    private async Task LoadLookupsAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var projects = await scope.Db.Projects.AsNoTracking().Where(p => !p.IsDeleted).OrderBy(p => p.Code).ToListAsync();
        var objects = await scope.Db.ConstructionObjects.AsNoTracking().Where(o => !o.IsDeleted).OrderBy(o => o.Name).ToListAsync();
        var contracts = await scope.Db.Contracts.AsNoTracking().Where(c => !c.IsDeleted && c.Direction == ContractDirection.SupplierSubcontractorOutgoing).OrderBy(c => c.Number).ToListAsync();
        var costItems = await scope.Db.CostItems.AsNoTracking().Where(c => !c.IsDeleted).OrderBy(c => c.Code).ToListAsync();

        var prevBudgetPrj = BudgetProject?.Id;
        var prevRiskPrj = RiskProject?.Id;
        var prevCalPrj = CalendarProject?.Id;

        ProjectLookups.Clear();
        CalendarProjectLookups.Clear();
        CalendarProjectLookups.Add(new LookupItem(Guid.Empty, "Все проекты (портфель)"));
        foreach (var p in projects)
        {
            var item = new LookupItem(p.Id, $"{p.Code} — {p.Name}");
            ProjectLookups.Add(item);
            CalendarProjectLookups.Add(item);
        }
        BudgetProject = ProjectLookups.FirstOrDefault(x => x.Id == prevBudgetPrj) ?? ProjectLookups.FirstOrDefault();
        RiskProject = ProjectLookups.FirstOrDefault(x => x.Id == prevRiskPrj) ?? ProjectLookups.FirstOrDefault();
        CalendarProject = CalendarProjectLookups.FirstOrDefault(x => x.Id == prevCalPrj) ?? CalendarProjectLookups.FirstOrDefault();
        ObjectStageProject ??= ProjectLookups.FirstOrDefault();
        AssignProject ??= ProjectLookups.FirstOrDefault();

        ObjectLookups.Clear();
        foreach (var o in objects) ObjectLookups.Add(new LookupItem(o.Id, o.Name));
        NewReqObject ??= ObjectLookups.FirstOrDefault();
        NewActObject ??= ObjectLookups.FirstOrDefault();
        NewLimitObject ??= ObjectLookups.FirstOrDefault();
        NewMaterialObject ??= ObjectLookups.FirstOrDefault();

        OutgoingContractLookups.Clear();
        foreach (var c in contracts) OutgoingContractLookups.Add(new LookupItem(c.Id, $"{c.Number} — {c.Counterparty}"));
        NewReqContract ??= OutgoingContractLookups.FirstOrDefault();
        NewActContract ??= OutgoingContractLookups.FirstOrDefault();
        SupplyContract ??= OutgoingContractLookups.FirstOrDefault();

        CostItemLookups.Clear();
        foreach (var ci in costItems) CostItemLookups.Add(new LookupItem(ci.Id, $"{ci.Code} — {ci.Name}"));
        NewReqCostItem ??= CostItemLookups.FirstOrDefault();
        NewLimitCostItem ??= CostItemLookups.FirstOrDefault();
        NewMaterialCostItem ??= CostItemLookups.FirstOrDefault();

        if (CanManageProjectsAndTeam)
        {
            var activeUsers = await scope.Db.Users.AsNoTracking().Include(u => u.Role)
                .Where(u => !u.IsDeleted && u.IsActive)
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var prevPm = SelectedNewProjectManager?.Id;
            var prevAssign = AssignUser?.Id;

            ProjectManagerUserLookups.Clear();
            ProjectManagerUserLookups.Add(new LookupItem(Guid.Empty, "— Без назначения прораба —"));
            AssignableUserLookups.Clear();

            // Руководителем проекта может быть только прораб (роль ProjectManager).
            foreach (var u in activeUsers.Where(x => x.Role?.Code == "ProjectManager"))
                ProjectManagerUserLookups.Add(new LookupItem(u.Id, $"{u.FullName} ({u.Login}) — Прораб / РП", true));

            // На проект назначаются только прорабы (роль ProjectManager).
            foreach (var u in activeUsers.Where(x => x.Role?.Code == "ProjectManager"))
                AssignableUserLookups.Add(new LookupItem(u.Id, $"{u.FullName} ({u.Login}) — Руководитель проекта (прораб)", true));

            SelectedNewProjectManager = ProjectManagerUserLookups.FirstOrDefault(x => x.Id == prevPm)
                ?? ProjectManagerUserLookups.Skip(1).FirstOrDefault()
                ?? ProjectManagerUserLookups.FirstOrDefault();
            AssignUser = AssignableUserLookups.FirstOrDefault(x => x.Id == prevAssign)
                ?? AssignableUserLookups.FirstOrDefault();
        }

        if (IsAdminRole)
        {
            var roles = await scope.Db.Roles.AsNoTracking().Where(r => !r.IsDeleted).OrderBy(r => r.Code).ToListAsync();
            RoleLookups.Clear();
            foreach (var r in roles) RoleLookups.Add(new LookupItem(r.Id, $"{r.Name} ({r.Code})"));
            NewUserRole ??= RoleLookups.FirstOrDefault();
        }
    }

    private async Task LoadDashboardAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var forecasts = await BuildForecastRowsAsync(scope);
        var limits = await BuildFreeLimitRowsAsync(scope);
        var calDays = await ComputeCalendarAsync(scope, null, 90);
        var notes = await scope.Db.Notifications.AsNoTracking().OrderBy(n => n.IsRead).ThenByDescending(n => n.CreatedAt).Take(12).ToListAsync();
        var pendingReqs = await scope.Db.PaymentRequests.AsNoTracking()
            .Include(r => r.Contract)
            .Include(r => r.CostItem)
            .Where(r => !r.IsDeleted && (r.Status == RequestStatus.Blocked
                                         || r.Status == RequestStatus.PendingApproval
                                         || r.Status == RequestStatus.ApprovedByManagement
                                         || r.Status == RequestStatus.Approved))
            .OrderByDescending(r => r.CreatedAt)
            .Take(8)
            .ToListAsync();

        Forecasts.Clear();
        foreach (var f in forecasts) Forecasts.Add(f);

        DashboardPendingRequests.Clear();
        foreach (var r in pendingReqs)
        {
            DashboardPendingRequests.Add(new PaymentRequestGridRow(
                r.Id, r.Number, RussianLabels.RequestTypeName(r.Type),
                r.Contract?.Number ?? "—", r.CostItem?.Code ?? "—",
                r.PayableAmount, r.Currency, r.PlannedPaymentDate, r.Status,
                RussianLabels.RequestStatusName(r.Status),
                r.BlockReason ?? r.Purpose ?? "—", r.RowVersion));
        }

        DashboardCashDays.Clear();
        foreach (var d in calDays.Where(x => x.DayIndex <= 5 || x.Inflows > 0 || x.Outflows > 0 || x.CashGap > 0).Take(12))
        {
            DashboardCashDays.Add(new CashDayGridRow(d.Date, d.DayIndex, d.OpeningBalance, d.Inflows, d.Outflows, d.ClosingBalance, d.CashGap));
        }

        Notifications.Clear();
        foreach (var n in notes)
            Notifications.Add(new NotificationGridRow(RussianLabels.SeverityName(n.Severity), n.Title, n.Message));

        KpiContractTotal = $"{forecasts.Sum(f => f.ContractValue):N0} тыс. BYN";
        KpiApprovedBudget = $"{limits.Sum(l => l.ApprovedBudget):N0} тыс. BYN";
        KpiFreeLimit = $"{limits.Sum(l => l.FreeLimit):N2} тыс. BYN";
        KpiReserveP80 = $"{forecasts.Sum(f => f.ReserveP80):N2} тыс. BYN";
        int gaps = calDays.Count(d => d.CashGap > 0);
        decimal maxGap = calDays.Count == 0 ? 0m : calDays.Max(d => d.CashGap);
        KpiCashGap = gaps > 0 ? $"{maxGap:N0} тыс. BYN ({gaps} дн.)" : "Нет";
    }

    private async Task LoadBudgetsAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var limits = await BuildFreeLimitRowsAsync(scope);
        FreeLimits.Clear();
        foreach (var l in limits) FreeLimits.Add(l);

        var projects = await scope.Db.Projects.AsNoTracking().Where(p => !p.IsDeleted).ToDictionaryAsync(p => p.Id);
        var objects = await scope.Db.ConstructionObjects.AsNoTracking().Where(o => !o.IsDeleted).ToDictionaryAsync(o => o.Id);
        var items = await scope.Db.CostItems.AsNoTracking().Where(c => !c.IsDeleted).ToDictionaryAsync(c => c.Id);

        var versions = await scope.Db.BudgetVersions.AsNoTracking().Where(v => !v.IsDeleted)
            .OrderBy(v => v.ProjectId).ThenByDescending(v => v.VersionNumber).ToListAsync();
        BudgetVersions.Clear();
        var vMap = new Dictionary<Guid, BudgetVersion>();
        foreach (var v in versions)
        {
            vMap[v.Id] = v;
            projects.TryGetValue(v.ProjectId, out var p);
            BudgetVersions.Add(new BudgetVersionGridRow(
                v.Id, p?.Code ?? "—", v.VersionNumber, v.Status,
                RussianLabels.BudgetVersionStatusName(v.Status), v.Comment ?? "—", v.RowVersion));
        }

        var bLimits = await scope.Db.BudgetLimits.AsNoTracking().Where(l => !l.IsDeleted).ToListAsync();
        BudgetLimits.Clear();
        foreach (var l in bLimits)
        {
            vMap.TryGetValue(l.BudgetVersionId, out var bv);
            objects.TryGetValue(l.ConstructionObjectId, out var obj);
            items.TryGetValue(l.CostItemId, out var ci);
            var vs = bv?.Status ?? BudgetVersionStatus.Draft;
            BudgetLimits.Add(new BudgetLimitGridRow(
                l.Id, bv?.VersionNumber ?? 0, vs, RussianLabels.BudgetVersionStatusName(vs),
                obj?.Name ?? "—", ci?.Code ?? "—", l.Amount, l.RowVersion));
        }

        var prevDraftId = SelectedDraftVersionLookup?.Id;
        DraftVersionLookups.Clear();
        foreach (var v in versions.Where(v => v.Status == BudgetVersionStatus.Draft))
        {
            projects.TryGetValue(v.ProjectId, out var p);
            DraftVersionLookups.Add(new LookupItem(v.Id, $"{p?.Code ?? "—"} — v{v.VersionNumber} (Черновик)"));
        }
        SelectedDraftVersionLookup = DraftVersionLookups.FirstOrDefault(x => x.Id == prevDraftId)
            ?? DraftVersionLookups.FirstOrDefault();

        var assignments = await scope.Db.ProjectAssignments.AsNoTracking()
            .Include(a => a.User)
            .ThenInclude(u => u!.Role)
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.IsPrimaryManager)
            .ThenBy(a => a.ProjectRole)
            .ToListAsync();

        ProjectAssignments.Clear();
        foreach (var a in assignments)
        {
            projects.TryGetValue(a.ProjectId, out var p);
            ProjectAssignments.Add(new ProjectAssignmentGridRow(
                a.Id,
                a.ProjectId,
                p?.Code ?? "—",
                a.User?.FullName ?? "—",
                a.User?.Login ?? "—",
                a.User?.Role?.Name ?? "—",
                a.ProjectRole,
                a.IsPrimaryManager ? "Да (Прораб / РП)" : "Участник"));
        }
    }

    private async Task LoadRequestsAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var query = scope.Db.PaymentRequests.AsNoTracking().Include(r => r.Contract).Include(r => r.CostItem).Where(r => !r.IsDeleted);
        if (!string.IsNullOrEmpty(SelectedRequestStatusFilter.Key) && Enum.TryParse<RequestStatus>(SelectedRequestStatusFilter.Key, out var st))
            query = query.Where(r => r.Status == st);

        var reqs = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        PaymentRequests.Clear();
        foreach (var r in reqs)
        {
            PaymentRequests.Add(new PaymentRequestGridRow(
                r.Id, r.Number, RussianLabels.RequestTypeName(r.Type), r.Contract?.Number ?? "—", r.CostItem?.Code ?? "—",
                r.PayableAmount, r.Currency, r.PlannedPaymentDate, r.Status, RussianLabels.RequestStatusName(r.Status),
                r.BlockReason ?? r.ReturnOrRejectReason ?? r.EdsSignatureThumbprint ?? r.Purpose ?? "—",
                r.RowVersion));
        }

        if (SelectedRequest == null && PaymentRequests.Count > 0)
            SelectedRequest = PaymentRequests[0];

        await LoadMaterialRequestsAsync();
        OnPropertyChanged(nameof(SectionSearchSummary));
    }

    private async Task LoadMaterialRequestsAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var list = await scope.Db.MaterialRequests.AsNoTracking()
            .Include(m => m.ConstructionObject)
            .Include(m => m.CostItem)
            .Include(m => m.Supplier)
            .Include(m => m.PaymentRequest)
            .Where(m => !m.IsDeleted)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

        var prevId = SelectedMaterialRequest?.Id;
        MaterialRequests.Clear();
        foreach (var m in list)
        {
            MaterialRequests.Add(new MaterialRequestGridRow(
                m.Id,
                m.Number,
                m.MaterialName,
                m.ConstructionObject?.Name ?? "—",
                m.CostItem?.Code ?? "—",
                m.Quantity,
                m.Unit,
                m.EstimatedUnitPrice,
                m.EstimatedTotal,
                m.AgreedUnitPrice,
                m.AgreedTotal,
                m.RequiredDate,
                m.Status,
                RussianLabels.MaterialRequestStatusName(m.Status),
                m.SupplierName ?? m.Supplier?.Name ?? string.Empty,
                m.SupplyComment ?? string.Empty,
                m.Purpose ?? string.Empty,
                m.SpecificationNotes ?? string.Empty,
                m.SupplierOfferId,
                m.PaymentRequest?.Number ?? string.Empty,
                m.PaymentRequestId.HasValue));
        }

        SelectedMaterialRequest = MaterialRequests.FirstOrDefault(x => x.Id == prevId)
            ?? MaterialRequests.FirstOrDefault();
    }

    private async Task LoadSelectedRequestCardAsync(PaymentRequestGridRow? row)
    {
        if (row == null)
        {
            SelectedRequestCardSummary = "Выберите заявку в таблице выше для просмотра расчёта Lдост, Oост, документов-оснований и истории переходов.";
            SelectedRequestHistoryText = string.Empty;
            return;
        }

        try
        {
            using var scope = _dbFactory.CreateScope();
            var req = await scope.Db.PaymentRequests.AsNoTracking()
                .Include(r => r.Contract)
                .Include(r => r.CostItem)
                .FirstOrDefaultAsync(r => r.Id == row.Id && !r.IsDeleted);
            if (req == null) return;

            var docs = await scope.Db.Documents.AsNoTracking().Where(d => !d.IsDeleted && d.PaymentRequestId == req.Id).ToListAsync();
            var free = await scope.Budget.CalculateFreeLimitAsync(req.ConstructionObjectId, req.CostItemId);
            string docDesc = docs.Count > 0
                ? string.Join(", ", docs.Select(d => $"{d.Type} №{d.Number} от {d.Date:dd.MM.yyyy}"))
                : "Нет прикреплённого документа";

            SelectedRequestCardSummary =
                $"Заявка {req.Number} ({RussianLabels.RequestStatusName(req.Status)}) · Договор: {req.Contract?.Number ?? "—"} ({req.Contract?.Counterparty ?? "—"})\n" +
                $"Документ-основание: {docDesc} | Статья: {req.CostItem?.Code} — {req.CostItem?.Name}\n" +
                $"К оплате: {req.PayableAmount:N2} тыс. {req.Currency} (в BYN: {req.AmountInByn:N2} тыс., НДС: {req.VatAmount:N2} тыс.) | Акт: {req.ActAmount:N2} тыс., зачёт аванса: {req.AdvanceOffset:N2} тыс., удержание: {req.RetentionAmount:N2} тыс.\n" +
                $"Бюджетный контроль по объекту и статье: B = {free.ApprovedBudget:N2} тыс., O = {free.GrossObligations:N2} тыс., F = {free.PaidFact:N2} тыс. → Lдост = {free.FreeLimit:N2} тыс. BYN, Oост = {free.ObligationRemainder:N2} тыс. BYN" +
                (req.HasOverdueAdvanceWarning ? " | ВНИМАНИЕ: по договору имеется просроченный аванс!" : string.Empty);

            var stages = new List<string> { $"Создана: {req.CreatedAt:dd.MM HH:mm}" };
            if (req.SubmittedAt.HasValue) stages.Add($"На проверке/согласовании: {req.SubmittedAt.Value:dd.MM HH:mm}");
            if (req.BlockedAt.HasValue) stages.Add($"Заблокирована: {req.BlockedAt.Value:dd.MM HH:mm}");
            if (req.IsOverrunApproved) stages.Add($"Перерасход одобрен (UC04): {req.OverrunJustification}");
            if (req.ApprovedAt.HasValue) stages.Add($"Согласована{(req.EdsSignatureThumbprint != null ? $" (ЭЦП {req.EdsSignatureThumbprint})" : "")}: {req.ApprovedAt.Value:dd.MM HH:mm}");
            if (req.ExecutedAt.HasValue) stages.Add($"Исполнена: {req.ExecutedAt.Value:dd.MM HH:mm}");
            if (req.ClosedAt.HasValue) stages.Add($"Закрыта по выписке: {req.ClosedAt.Value:dd.MM HH:mm}");
            SelectedRequestHistoryText = "История переходов: " + string.Join("  →  ", stages);
        }
        catch
        {
            SelectedRequestCardSummary = $"Заявка {row.Number} ({row.StatusText})";
        }
    }

    private async Task LoadSiteActsAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var objects = await scope.Db.ConstructionObjects.AsNoTracking().Where(o => !o.IsDeleted).ToDictionaryAsync(o => o.Id);
        var stages = await scope.Db.WorkStages.AsNoTracking().Where(s => !s.IsDeleted).OrderBy(s => s.PlannedStartDate).ToListAsync();
        WorkStages.Clear();
        foreach (var s in stages)
        {
            objects.TryGetValue(s.ConstructionObjectId, out var o);
            WorkStages.Add(new StageGridRow(
                o?.Name ?? "—", s.Name, $"{s.PlannedStartDate:dd.MM.yyyy} — {s.PlannedEndDate:dd.MM.yyyy}",
                s.PlannedValuePV, s.EarnedValueEV, s.ActualCostAC));
        }

        var acts = await scope.Db.Documents.AsNoTracking()
            .Where(d => !d.IsDeleted && (d.Type == DocumentType.ActS2 || d.Type == DocumentType.CertificateS3))
            .OrderByDescending(d => d.Date)
            .ToListAsync();
        Acts.Clear();
        foreach (var a in acts) Acts.Add(a);
    }

    private async Task RefreshCalendarAsync()
    {
        using var scope = _dbFactory.CreateScope();
        Guid? filterId = CalendarProject.HasValueFilter() ? CalendarProject!.Id : null;
        var days = await ComputeCalendarAsync(scope, filterId, CalendarHorizonDays);
        CalendarDays.Clear();
        foreach (var d in days.Where(x => x.DayIndex <= 10 || x.Inflows > 0 || x.Outflows > 0 || x.CashGap > 0))
            CalendarDays.Add(new CashDayGridRow(d.Date, d.DayIndex, d.OpeningBalance, d.Inflows, d.Outflows, d.ClosingBalance, d.CashGap));

        var contracts = await scope.Db.Contracts.AsNoTracking()
            .Where(c => !c.IsDeleted && (!filterId.HasValue || c.ProjectId == filterId.Value))
            .Select(c => c.Id).ToHashSetAsync();

        var items = await scope.Db.ContractScheduleItems.AsNoTracking()
            .Where(s => !s.IsDeleted && !s.IsPaid && contracts.Contains(s.ContractId))
            .OrderBy(s => s.PlannedDate).ToListAsync();
        ScheduleItems.Clear();
        foreach (var s in items) ScheduleItems.Add(s);

        int gapDays = days.Count(d => d.CashGap > 0);
        decimal maxGap = days.Count == 0 ? 0m : days.Max(d => d.CashGap);
        CalendarSummaryText = $"Горизонт: {CalendarHorizonDays} дн. | Дней с дефицитом: {gapDays} | Макс. кассовый разрыв: {maxGap:N2} тыс. BYN";
    }

    private async Task LoadContractsAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var contracts = await scope.Db.Contracts.AsNoTracking().Include(c => c.Obligations).Where(c => !c.IsDeleted).OrderBy(c => c.Number).ToListAsync();
        Contracts.Clear();
        foreach (var c in contracts)
        {
            decimal gross = c.Obligations.Where(o => !o.IsDeleted).Sum(o => o.GrossAmount);
            decimal paid = c.Obligations.Where(o => !o.IsDeleted).Sum(o => o.PaidAmount);
            Contracts.Add(new ContractGridRow(
                c.Number, c.Counterparty, c.CounterpartyUnp, RussianLabels.ContractDirectionName(c.Direction),
                c.EffectiveTotalAmount, c.Currency, c.RetentionPercent,
                gross, paid, c.EffectiveTotalAmount - gross));
        }

        var advs = await scope.Db.Advances.AsNoTracking().Include(a => a.Contract).Where(a => !a.IsDeleted).OrderBy(a => a.DueDate).ToListAsync();
        var refDate = DateTime.Today;
        Advances.Clear();
        foreach (var a in advs)
        {
            Advances.Add(new AdvanceGridRow(
                a.Id, a.Contract?.Number ?? "—", a.FundingSource, a.Amount, a.UsedAmount, a.Remainder,
                a.UtilizationPercent ?? 0m, a.DueDate, RussianLabels.AdvanceStatusName(a.Status, a.IsOverdueAt(refDate))));
        }

        await LoadSuppliersAsync();
        await LoadMaterialRequestsAsync();
    }

    private async Task LoadSuppliersAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var suppliers = await scope.Db.Suppliers.AsNoTracking()
            .Include(s => s.Offers)
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.Name)
            .ToListAsync();

        var prevOffer = SupplyOffer?.Id;
        var prevSupplier = NewOfferSupplier?.Id;

        Suppliers.Clear();
        SupplierOffers.Clear();
        SupplierLookups.Clear();
        SupplierOfferLookups.Clear();

        foreach (var s in suppliers)
        {
            var offers = s.Offers
                .Where(o => !o.IsDeleted && o.IsActive)
                .OrderBy(o => o.MaterialName)
                .ThenBy(o => o.UnitPrice)
                .ToList();

            string contacts = string.Join(" · ", new[] { s.ContactPerson, s.Phone }
                .Where(x => !string.IsNullOrWhiteSpace(x)));
            Suppliers.Add(new SupplierGridRow(s.Id, s.Name, s.Unp, contacts, s.Notes ?? string.Empty));
            SupplierLookups.Add(new LookupItem(s.Id, s.Name));

            foreach (var o in offers)
            {
                SupplierOffers.Add(new SupplierOfferGridRow(o.Id, s.Id, s.Name, o.MaterialName, o.Unit,
                    o.UnitPrice, o.DeliveryDays, o.ValidUntil?.ToString("dd.MM.yyyy") ?? "бессрочно"));
            }
        }

        // Предложения сортируются по цене: самое выгодное — первым.
        foreach (var o in SupplierOffers.OrderBy(x => x.UnitPrice))
            SupplierOfferLookups.Add(new LookupItem(o.Id,
                $"{o.SupplierName} — {o.MaterialName} — {o.UnitPrice:N2} BYN / {o.Unit} ({o.DeliveryDays} дн.)"));

        NewOfferSupplier = SupplierLookups.FirstOrDefault(x => x.Id == prevSupplier) ?? SupplierLookups.FirstOrDefault();
        if (prevOffer.HasValue)
            SupplyOffer = SupplierOfferLookups.FirstOrDefault(x => x.Id == prevOffer.Value);
    }

    private async Task RefreshRisksAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var prjId = RiskProject?.Id ?? SeedIds.Project1;
        var risks = await scope.Db.Risks.AsNoTracking().Where(r => !r.IsDeleted && r.ProjectId == prjId)
            .OrderByDescending(r => r.Emv).ThenByDescending(r => r.IntegralScore).ToListAsync();

        Risks.Clear();
        foreach (var r in risks)
        {
            Risks.Add(new RiskGridRow(
                r.Id, r.Code, r.Event, r.OwnerRole, r.Probability, r.MonetaryImpact,
                r.IntegralScore, RiskCalculator.GetRiskZone(r.IntegralScore), r.Emv, r.ResidualEmv ?? r.Emv,
                RussianLabels.RiskStatusName(r.Status), r.CurrentAssessmentVersion, r.EarlyIndicator, r.Mitigation, r.RowVersion));
        }

        RiskMatrix.Clear();
        foreach (var cell in RiskCalculator.BuildRiskMatrix(risks))
        {
            var (bg, fg) = cell.IntegralScore >= 17 ? ("#FEE2E2", "#991B1B")
                : cell.IntegralScore >= 10 ? ("#FFEDD5", "#9A3412")
                : cell.IntegralScore >= 5 ? ("#FEF9C3", "#854D0E")
                : ("#ECFDF5", "#065F46");
            RiskMatrix.Add(new RiskMatrixCellView($"p={cell.ProbabilityScore}, I={cell.ImpactScore} (R={cell.IntegralScore})", cell.RiskCodes, bg, fg));
        }

        var summary = await scope.Risks.CalculateReserveP80Async(prjId);
        RiskSummaryEmv = $"{summary.TotalEmv:N2} тыс. BYN";
        RiskSummarySigma = $"{summary.Sigma:N2} тыс. BYN";
        RiskSummaryP80 = $"{summary.ReserveP80:N2} тыс. BYN";
        RiskSummaryResidual = $"{summary.TotalResidualEmv:N2} тыс. BYN (−{summary.EmvReduction:N2})";

        Sensitivity.Clear();
        foreach (var s in RiskCalculator.CalculateEacSensitivity()) Sensitivity.Add(s);
    }

    private async Task LoadReportAsync()
    {
        if (SelectedReportChoice == null) return;
        using var scope = _dbFactory.CreateScope();
        ReportRows.Clear();

        switch (SelectedReportChoice.Key)
        {
            case "cash-flow-forecast":
                RCol1 = "Дата"; RCol2 = "День"; RCol3 = "Остаток на начало, тыс. BYN"; RCol4 = "Поступления, тыс. BYN"; RCol5 = "Выплаты, тыс. BYN"; RCol6 = "Остаток / разрыв, тыс. BYN";
                var forecastDays = await ComputeCalendarAsync(scope, null, 90);
                var meaningful = forecastDays
                    .Where(d => d.DayIndex <= 10 || d.Inflows > 0 || d.Outflows > 0 || d.CashGap > 0)
                    .ToList();
                ReportSubtitle = $"Прогноз движения денежных средств на 90 дней. Дней с дефицитом: {forecastDays.Count(d => d.CashGap > 0)}, максимальный разрыв: {(forecastDays.Count == 0 ? 0m : forecastDays.Max(d => d.CashGap)):N2} тыс. BYN";
                foreach (var d in meaningful)
                    ReportRows.Add(new ReportRowView(
                        d.Date.ToString("dd.MM.yyyy"),
                        d.DayIndex.ToString(),
                        d.OpeningBalance.ToString("N2"),
                        d.Inflows.ToString("N2"),
                        d.Outflows.ToString("N2"),
                        d.CashGap > 0 ? $"−{d.CashGap:N2} (разрыв)" : d.ClosingBalance.ToString("N2")));
                break;

            case "ceo-portfolio-dashboard":
                RCol1 = "Код"; RCol2 = "Проект"; RCol3 = "Договор / BAC, тыс. BYN"; RCol4 = "EAC / P80, тыс. BYN"; RCol5 = "Фин. результат, тыс. BYN"; RCol6 = "CPI / SPI";
                var portfolio = await BuildForecastRowsAsync(scope);
                ReportSubtitle = $"Сводный отчёт по портфелю (проектов: {portfolio.Count}), договорная цена {portfolio.Sum(p => p.ContractValue):N0} тыс. BYN, EAC {portfolio.Sum(p => p.Eac):N0} тыс. BYN";
                foreach (var f in portfolio)
                    ReportRows.Add(new ReportRowView(
                        f.Code,
                        f.Name,
                        $"{f.ContractValue:N0} / {f.Bac:N0}",
                        $"{f.Eac:N2} / {f.ReserveP80:N2}",
                        f.FinancialResult.ToString("N2"),
                        $"{f.CpiText} / {f.SpiText}"));
                break;

            case "ceo-liquidity":
                RCol1 = "Проект"; RCol2 = "Утверждённый бюджет B, тыс. BYN"; RCol3 = "Обязательства O, тыс. BYN"; RCol4 = "Оплачено F, тыс. BYN"; RCol5 = "Свободный лимит, тыс. BYN"; RCol6 = "Покрытие, %";
                var liquidity = await BuildFreeLimitRowsAsync(scope);
                var liquidityByProject = liquidity
                    .GroupBy(l => l.ProjectCode)
                    .Select(g => new
                    {
                        ProjectCode = g.Key,
                        Contract = g.Sum(x => x.ApprovedBudget),
                        Obligations = g.Sum(x => x.GrossObligations),
                        Paid = g.Sum(x => x.PaidFact),
                        Free = g.Sum(x => x.FreeLimit)
                    })
                    .ToList();
                ReportSubtitle = "Ликвидность и покрытие обязательств по проектам (B — утверждённый бюджет, O — обязательства, F — оплачено)";
                foreach (var p in liquidityByProject)
                {
                    decimal coverage = p.Obligations <= 0 ? 100m : Math.Round(p.Contract / p.Obligations * 100m, 1);
                    ReportRows.Add(new ReportRowView(
                        p.ProjectCode,
                        p.Contract.ToString("N2"),
                        p.Obligations.ToString("N2"),
                        p.Paid.ToString("N2"),
                        p.Free.ToString("N2"),
                        $"{coverage:N1} %"));
                }
                break;

            case "ceo-critical-risks":
                RCol1 = "Код"; RCol2 = "Проект"; RCol3 = "Событие"; RCol4 = "R / зона"; RCol5 = "EMV / остаточный, тыс. BYN"; RCol6 = "Владелец / статус";
                var allProjects = await scope.Db.Projects.AsNoTracking().Where(p => !p.IsDeleted).ToDictionaryAsync(p => p.Id);
                var criticalRisks = await scope.Db.Risks.AsNoTracking().Where(r => !r.IsDeleted).OrderByDescending(r => r.IntegralScore).ToListAsync();
                ReportSubtitle = "Критические и высокие риски портфеля (R ≥ 10)";
                foreach (var r in criticalRisks.Where(r => r.IntegralScore >= 10))
                {
                    allProjects.TryGetValue(r.ProjectId, out var prj);
                    ReportRows.Add(new ReportRowView(
                        r.Code,
                        prj?.Code ?? "—",
                        r.Event,
                        $"{r.IntegralScore} ({RiskCalculator.GetRiskZone(r.IntegralScore)})",
                        $"{r.Emv:N2} / {(r.ResidualEmv ?? r.Emv):N2}",
                        $"{r.OwnerRole} ({RussianLabels.RiskStatusName(r.Status)})"));
                }
                break;

            case "project-evm-forecast":
                RCol1 = "Код"; RCol2 = "Проект"; RCol3 = "V / BAC, тыс. BYN"; RCol4 = "PV / EV / AC, тыс. BYN"; RCol5 = "CPI / SPI"; RCol6 = "EAC / Фин. рез., тыс. BYN";
                var forecasts = await BuildForecastRowsAsync(scope);
                ReportSubtitle = "Прогноз стоимости по EVM и резерву P80";
                foreach (var f in forecasts)
                    ReportRows.Add(new ReportRowView(f.Code, f.Name, $"{f.ContractValue:N0} / {f.Bac:N0}", $"{f.Pv:N0} / {f.Ev:N0} / {f.Ac:N0}", $"{f.CpiText} / {f.SpiText}", $"{f.Eac:N2} / {f.FinancialResult:N2}"));
                break;

            case "risks-reserve-p80":
                RCol1 = "Код"; RCol2 = "Событие"; RCol3 = "p / Ущерб C, тыс. BYN"; RCol4 = "Интеграл R"; RCol5 = "EMV / Остат., тыс. BYN"; RCol6 = "Владелец / Статус";
                var risks = await scope.Db.Risks.AsNoTracking().Where(r => !r.IsDeleted).OrderByDescending(r => r.Emv).ToListAsync();
                var summary = RiskCalculator.CalculatePortfolioSummary(risks);
                ReportSubtitle = $"ΣEMV = {summary.TotalEmv:N2}, σ = {summary.Sigma:N2}, P80 = {summary.ReserveP80:N2} тыс. BYN";
                foreach (var r in risks)
                    ReportRows.Add(new ReportRowView(r.Code, r.Event, $"{r.Probability:P0} / {r.MonetaryImpact:N0}", $"{r.IntegralScore} ({RiskCalculator.GetRiskZone(r.IntegralScore)})", $"{r.Emv:N2} / {(r.ResidualEmv ?? r.Emv):N2}", $"{r.OwnerRole} ({RussianLabels.RiskStatusName(r.Status)})"));
                break;

            case "contracts-advances":
                RCol1 = "Договор"; RCol2 = "Контрагент"; RCol3 = "Аванс A, тыс. BYN"; RCol4 = "Зачтено Aисп, тыс. BYN"; RCol5 = "Aост, тыс. BYN (Kисп %)"; RCol6 = "Срок / Статус";
                var contracts = await scope.Db.Contracts.AsNoTracking().Where(c => !c.IsDeleted).ToDictionaryAsync(c => c.Id);
                var advs = await scope.Db.Advances.AsNoTracking().Where(a => !a.IsDeleted).OrderBy(a => a.DueDate).ToListAsync();
                ReportSubtitle = "Контроль авансов Aост = A − Aисп";
                foreach (var a in advs)
                {
                    contracts.TryGetValue(a.ContractId, out var c);
                    ReportRows.Add(new ReportRowView(c?.Number ?? "—", c?.Counterparty ?? "—", a.Amount.ToString("N2"), a.UsedAmount.ToString("N2"), $"{a.Remainder:N2} ({(a.UtilizationPercent ?? 0m):N1}%)", $"{a.DueDate:dd.MM.yyyy} / {RussianLabels.AdvanceStatusName(a.Status)}"));
                }
                break;

            case "payment-requests-violations":
                RCol1 = "Номер"; RCol2 = "Тип"; RCol3 = "К оплате, тыс. BYN"; RCol4 = "Дата"; RCol5 = "Статус"; RCol6 = "Контроль / ЭЦП";
                var reqs = await scope.Db.PaymentRequests.AsNoTracking().Where(r => !r.IsDeleted).OrderByDescending(r => r.CreatedAt).ToListAsync();
                ReportSubtitle = "Реестр платёжных заявок и блокировок";
                foreach (var r in reqs)
                    ReportRows.Add(new ReportRowView(r.Number, RussianLabels.RequestTypeName(r.Type), r.PayableAmount.ToString("N2"), r.PlannedPaymentDate.ToString("dd.MM.yyyy"), RussianLabels.RequestStatusName(r.Status), r.BlockReason ?? r.EdsSignatureThumbprint ?? r.Purpose ?? "—"));
                break;

            default:
                RCol1 = "Проект"; RCol2 = "Объект / Статья"; RCol3 = "Бюджет B, тыс. BYN"; RCol4 = "Обязат. O, тыс. BYN"; RCol5 = "Оплач. F / Q, тыс. BYN"; RCol6 = "Lдост / Oост, тыс. BYN";
                var limits = await BuildFreeLimitRowsAsync(scope);
                ReportSubtitle = "План-факт исполнения бюджета (vFreeLimit)";
                foreach (var l in limits)
                    ReportRows.Add(new ReportRowView(l.ProjectCode, $"{l.ObjectName} ({l.CostItemCode})", l.ApprovedBudget.ToString("N2"), l.GrossObligations.ToString("N2"), $"{l.PaidFact:N2} / {l.SubmittedRequests:N2}", $"{l.FreeLimit:N2} / {l.ObligationRemainder:N2}"));
                break;
        }
    }

    private async Task LoadAdminAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var users = await scope.Db.Users.AsNoTracking().Include(u => u.Role).Where(u => !u.IsDeleted).OrderBy(u => u.Login).ToListAsync();
        Users.Clear();
        foreach (var u in users) Users.Add(u);

        var rules = await scope.Db.NormRules.AsNoTracking().Where(n => !n.IsDeleted).OrderBy(n => n.Code).ToListAsync();
        NormRules.Clear();
        foreach (var n in rules) NormRules.Add(n);

        var rates = await scope.Db.CurrencyRates.AsNoTracking().Where(c => !c.IsDeleted).OrderBy(c => c.Currency).ToListAsync();
        CurrencyRates.Clear();
        foreach (var c in rates) CurrencyRates.Add(c);
    }

    private async Task LoadAuditLogsAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var logs = await scope.Db.AuditLogs.OrderByDescending(a => a.Timestamp).Take(200).ToListAsync();
        AuditLogs.Clear();
        foreach (var a in logs) AuditLogs.Add(a);
    }

    // Write Operations (Role-Gated)
    private async Task CreateProjectAsync()
    {
        if (!CanManageProjectsAndTeam) return;
        await RunSafeAsync(async () =>
        {
            decimal contractVal = ParseDecimal(NewProjectContractValue, "контрактная цена");
            decimal initCash = ParseDecimal(NewProjectInitialCash, "начальный остаток");
            decimal minCash = ParseDecimal(NewProjectMinCash, "неснижаемый остаток");
            var startDate = ParseDate(NewProjectStartDate, DateTime.Today);
            var endDate = ParseDate(NewProjectEndDate, DateTime.Today.AddYears(1));
            Guid? pmId = SelectedNewProjectManager != null && SelectedNewProjectManager.Id != Guid.Empty
                ? SelectedNewProjectManager.Id
                : null;

            using var scope = _dbFactory.CreateScope();
            var dto = new CreateProjectDto(
                NewProjectCode,
                NewProjectName,
                contractVal,
                NewProjectCurrency,
                initCash,
                minCash,
                startDate,
                endDate,
                NewProjectObjectName,
                NewProjectObjectAddress,
                "1-я очередь",
                pmId);

            var res = await scope.ProjectMgmt.CreateProjectAsync(dto, _session.UserId, _session.Login);
            await LoadLookupsAsync();
            await LoadBudgetsAsync();

            var newPrjItem = ProjectLookups.FirstOrDefault(x => x.Id == res.Project.Id);
            if (newPrjItem != null)
            {
                BudgetProject = newPrjItem;
                ObjectStageProject = newPrjItem;
                AssignProject = newPrjItem;
            }
            NewLimitObject = ObjectLookups.FirstOrDefault(x => x.Id == res.InitialObject.Id) ?? NewLimitObject;
            SelectedDraftVersionLookup = DraftVersionLookups.FirstOrDefault(x => x.Id == res.InitialBudgetVersion.Id) ?? SelectedDraftVersionLookup;

            SetStatus(res.ManagerAssignment != null
                ? $"Создан проект {res.Project.Code} (Draft v1) и назначен прораб/РП."
                : $"Создан проект {res.Project.Code} (Draft v1).", false);
        });
    }

    private async Task AddObjectAndStageAsync()
    {
        if (!CanManageProjectsAndTeam || ObjectStageProject == null) return;
        await RunSafeAsync(async () =>
        {
            decimal pv = string.IsNullOrWhiteSpace(NewStagePvInput) ? 0m : ParseDecimal(NewStagePvInput, "PV этапа");
            using var scope = _dbFactory.CreateScope();
            var dto = new AddObjectAndStageDto(
                ObjectStageProject.Id,
                null,
                "1-я очередь",
                NewObjectName,
                NewObjectAddress,
                NewStageName,
                pv);
            var (obj, stage) = await scope.ProjectMgmt.AddObjectAndStageAsync(dto, _session.UserId, _session.Login);
            await LoadLookupsAsync();
            await LoadBudgetsAsync();
            SetStatus(stage != null
                ? $"Добавлен объект «{obj.Name}» и этап «{stage.Name}» (PV={stage.PlannedValuePV:N2} тыс. BYN)."
                : $"Добавлен объект «{obj.Name}».", false);
        });
    }

    private async Task AssignProjectMemberAsync()
    {
        if (!CanManageProjectsAndTeam || AssignProject == null || AssignUser == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var dto = new AssignProjectMemberDto(AssignProject.Id, AssignUser.Id, AssignRoleInput, AssignIsPrimaryManager);
            var assigned = await scope.ProjectMgmt.AssignMemberAsync(dto, _session.UserId, _session.Login);
            await LoadBudgetsAsync();
            SetStatus($"Сотрудник назначен в проект {AssignProject.Display} ({assigned.ProjectRole}).", false);
        });
    }

    private async Task RemoveProjectMemberAsync()
    {
        if (!CanManageProjectsAndTeam || SelectedAssignment == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            await scope.ProjectMgmt.RemoveMemberAsync(SelectedAssignment.Id, _session.UserId, _session.Login);
            await LoadBudgetsAsync();
            SetStatus($"Назначение {SelectedAssignment.UserFullName} в проекте {SelectedAssignment.ProjectCode} снято.", false);
        });
    }

    private async Task AddDraftLimitAsync()
    {
        if (!CanManageBudgets || SelectedDraftVersionLookup == null || NewLimitObject == null || NewLimitCostItem == null) return;
        await RunSafeAsync(async () =>
        {
            decimal amount = ParseDecimal(NewLimitAmountInput, "лимит бюджета");
            using var scope = _dbFactory.CreateScope();
            await scope.ProjectMgmt.UpsertDraftBudgetLimitAsync(
                SelectedDraftVersionLookup.Id,
                NewLimitObject.Id,
                NewLimitCostItem.Id,
                amount,
                _session.UserId,
                _session.Login);
            await LoadBudgetsAsync();
            SetStatus($"Лимит {amount:N2} тыс. BYN сохранён в черновую версию бюджета.", false);
        });
    }

    private async Task CreateBudgetVersionAsync()
    {
        if (!CanManageBudgets || BudgetProject == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var bv = await scope.Budget.CreateNewVersionAsync(BudgetProject.Id, BudgetComment, _session.UserId, _session.Login);
            await LoadBudgetsAsync();
            SetStatus($"Создана черновая версия v{bv.VersionNumber}.", false);
        });
    }

    private async Task UpdateSelectedLimitAsync()
    {
        if (!CanManageBudgets || SelectedBudgetLimit == null) return;
        await RunSafeAsync(async () =>
        {
            decimal amount = ParseDecimal(LimitAmountInput, "лимит бюджета");
            using var scope = _dbFactory.CreateScope();
            var limit = await scope.Db.BudgetLimits.FirstOrDefaultAsync(l => l.Id == SelectedBudgetLimit.Id && !l.IsDeleted)
                ?? throw new DomainException("Лимит не найден.");
            var bv = await scope.Db.BudgetVersions.FirstOrDefaultAsync(v => v.Id == limit.BudgetVersionId)
                ?? throw new DomainException("Версия не найдена.");

            decimal old = limit.Amount;
            limit.UpdateAmount(amount, bv.Status);
            await scope.Audit.LogAsync(_session.UserId, _session.Login, "BudgetLimit", limit.Id.ToString(), "UPDATE_LIMIT", old.ToString("N2"), amount.ToString("N2"));
            await scope.Db.SaveChangesAsync();
            await LoadBudgetsAsync();
            SetStatus($"Лимит обновлён: {amount:N2} тыс. BYN", false);
        });
    }

    private async Task ApproveSelectedVersionAsync()
    {
        if (!CanApproveVersion || SelectedBudgetVersion == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var bv = await scope.Budget.ApproveVersionAsync(SelectedBudgetVersion.Id, SelectedBudgetVersion.RowVersion, _session.UserId, _session.Login);
            await LoadBudgetsAsync();
            SetStatus($"Версия v{bv.VersionNumber} утверждена.", false);
        });
    }

    private async Task CreatePaymentRequestAsync()
    {
        if (!CanCreateRequest || NewReqObject == null || NewReqContract == null || NewReqCostItem == null) return;
        await RunSafeAsync(async () =>
        {
            decimal amt = ParseDecimal(NewReqAmount, "сумма заявки");
            var dt = ParseDate(NewReqDate, DateTime.Today);
            using var scope = _dbFactory.CreateScope();
            var obj = await scope.Db.ConstructionObjects.FirstAsync(o => o.Id == NewReqObject.Id);
            var contract = await scope.Db.Contracts.FirstAsync(c => c.Id == NewReqContract.Id);
            // Реализация заказчику оформляется актом С-2, закупка у поставщика — счётом/ТТН.
            DocumentType basisType = NewReqType.Type == RequestType.Advance
                ? DocumentType.Contract
                : contract.Direction == ContractDirection.CustomerIncoming
                    ? DocumentType.ActS2
                    : DocumentType.Invoice;
            var dto = new CreatePaymentRequestDto(
                obj.ProjectId, obj.Id, NewReqContract.Id, NewReqCostItem.Id,
                amt, amt, 0m, 0m, true, NewReqCurrency, NewReqType.Type, dt,
                NewReqPurpose, basisType,
                NewReqDocNo, DateTime.Today, null, $"WPF-{Guid.NewGuid():N}", true);
            var (req, checks) = await scope.Requests.CreateAsync(dto, _session.UserId, _session.Login);
            await LoadRequestsAsync();
            SetStatus($"Заявка {req.Number} ({RussianLabels.RequestStatusName(req.Status)}): " + string.Join(" | ", checks.Messages), req.Status == RequestStatus.Blocked);
        });
    }

    private async Task ApproveOverrunAsync(bool approve)
    {
        if (!CanApproveOverrun || SelectedRequest == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var req = await scope.Requests.ApproveOverrunAsync(SelectedRequest.Id, approve, ActionReasonInput, SelectedRequest.RowVersion, _session.UserId, _session.Login);
            await LoadRequestsAsync();
            SetStatus($"По заявке {req.Number} установлено решение: {RussianLabels.RequestStatusName(req.Status)}.", false);
        });
    }

    private async Task ApproveSelectedRequestAsync()
    {
        if (!CanApproveRequest || SelectedRequest == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var req = await scope.Requests.ApproveAsync(SelectedRequest.Id, "EDS-2026-WPF", SelectedRequest.RowVersion, _session.UserId, _session.Login);
            await LoadRequestsAsync();
            SetStatus($"Заявка {req.Number} согласована (ЭЦП: {req.EdsSignatureThumbprint}).", false);
        });
    }

    private async Task ReturnSelectedRequestAsync()
    {
        if (!CanApproveRequest || SelectedRequest == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var req = await scope.Requests.ReturnOrRejectAsync(SelectedRequest.Id, false, ActionReasonInput, SelectedRequest.RowVersion, _session.UserId, _session.Login);
            await LoadRequestsAsync();
            SetStatus($"Заявка {req.Number} возвращена на доработку.", false);
        });
    }

    private async Task ExecuteSelectedPaymentAsync()
    {
        if (!CanExecutePayment || SelectedRequest == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var pay = await scope.Requests.ExecuteAsync(SelectedRequest.Id, PaymentOrderInput, SelectedRequest.RowVersion, _session.UserId, _session.Login);
            await LoadRequestsAsync();
            SetStatus($"Платёж проведён: №{pay.PaymentOrderNumber}, {pay.Amount:N2} {pay.Currency}.", false);
        });
    }

    private async Task CreateActAsync()
    {
        if (!CanCreateAct || NewActContract == null || NewActObject == null) return;
        await RunSafeAsync(async () =>
        {
            decimal gross = ParseDecimal(NewActGross, "сумма акта");
            decimal offset = ParseDecimal(NewActOffset, "зачёт аванса");
            decimal retention = ParseDecimal(NewActRetention, "удержание");
            decimal payable = FinancialCalculator.CalculateActPayable(gross, offset, retention).PayableAmount;

            using var scope = _dbFactory.CreateScope();
            var doc = new Document
            {
                ContractId = NewActContract.Id,
                ConstructionObjectId = NewActObject.Id,
                Type = DocumentType.ActS2,
                Number = string.IsNullOrWhiteSpace(NewActNumber) ? $"С-2/{DateTime.UtcNow:HHmm}" : NewActNumber.Trim(),
                Date = DateTime.Today,
                GrossAmount = gross,
                AdvanceOffset = offset,
                RetentionAmount = retention,
                NetAmount = payable,
                VatIncluded = true,
                Currency = "BYN",
                ActWorkDescription = NewActDesc,
                IsVerifiedByInstruction53 = true
            };
            await scope.Db.Documents.AddAsync(doc);
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(Document), doc.Number, "CREATE_ACT_S2", null, $"Payable={payable:N2} тыс. BYN", NewActDesc);
            await scope.Db.SaveChangesAsync();
            await LoadSiteActsAsync();
            SetStatus($"Акт {doc.Number} оформлен: к оплате = {payable:N2} тыс. BYN", false);
        });
    }

    private async Task RescheduleSelectedItemAsync()
    {
        if (!CanRescheduleCalendar || SelectedScheduleItem == null) return;
        await RunSafeAsync(async () =>
        {
            var newDate = ParseDate(RescheduleDateInput, SelectedScheduleItem.PlannedDate);
            using var scope = _dbFactory.CreateScope();
            var item = await scope.Db.ContractScheduleItems.FirstOrDefaultAsync(s => s.Id == SelectedScheduleItem.Id && !s.IsDeleted)
                ?? throw new DomainException("Позиция графика не найдена.");
            string oldDate = item.PlannedDate.ToString("yyyy-MM-dd");
            item.PlannedDate = newDate.Date;
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(ContractScheduleItem), item.Id.ToString(), "RESCHEDULE_PAYMENT", oldDate, newDate.ToString("yyyy-MM-dd"));
            await scope.Db.SaveChangesAsync();
            await RefreshCalendarAsync();
            SetStatus($"Платёж «{item.Description}» перенесён на {newDate:dd.MM.yyyy}.", false);
        });
    }

    private async Task CreateContractAsync()
    {
        if (!CanCreateContract) return;
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(NewContractNumber) || string.IsNullOrWhiteSpace(NewContractCounterparty))
                throw new DomainException("Укажите номер договора и контрагента.");
            decimal amt = ParseDecimal(NewContractAmount, "сумма договора");
            if (amt <= 0)
                throw new DomainException("Сумма договора должна быть положительной.");

            using var scope = _dbFactory.CreateScope();
            string normNumber = NewContractNumber.Trim();
            if (await scope.Db.Contracts.AnyAsync(c => !c.IsDeleted && c.Number == normNumber))
                throw new DomainException($"Договор № {normNumber} уже зарегистрирован.");

            var contract = new Contract
            {
                // Договор заключается с организацией-контрагентом и не привязывается к проекту/объекту.
                Number = normNumber,
                Counterparty = NewContractCounterparty.Trim(),
                CounterpartyUnp = string.IsNullOrWhiteSpace(NewContractUnp) ? "190000001" : NewContractUnp.Trim(),
                Direction = ContractDirection.SupplierSubcontractorOutgoing,
                TotalAmount = amt,
                Currency = "BYN",
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddYears(1),
                SpecificationNotes = NewContractSpec.Trim()
            };
            await scope.Db.Contracts.AddAsync(contract);
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(Contract), contract.Number, "CREATE_CONTRACT", null, $"{amt:N2} BYN", contract.Counterparty);
            await scope.Db.SaveChangesAsync();
            await LoadLookupsAsync();
            await LoadContractsAsync();
            SetStatus($"Договор {contract.Number} зарегистрирован.", false);
        });
    }

    private async Task OffsetSelectedAdvanceAsync()
    {
        if (!CanOffsetAdvance || SelectedAdvance == null) return;
        await RunSafeAsync(async () =>
        {
            decimal offset = ParseDecimal(AdvanceOffsetInput, "сумма зачёта");
            using var scope = _dbFactory.CreateScope();
            var adv = await scope.Db.Advances.FirstOrDefaultAsync(a => a.Id == SelectedAdvance.Id && !a.IsDeleted)
                ?? throw new DomainException("Аванс не найден.");
            decimal prev = adv.UsedAmount;
            adv.ApplyOffset(offset);
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(Advance), adv.Id.ToString(), "OFFSET_ADVANCE", prev.ToString("N2"), adv.UsedAmount.ToString("N2"));
            await scope.Db.SaveChangesAsync();
            await LoadContractsAsync();
            SetStatus($"Аванс зачтён. Остаток Aост = {adv.Remainder:N2} тыс. BYN", false);
        });
    }

    private async Task ImportStatementAsync()
    {
        if (!CanImportStatement) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var report = await scope.StatementImport.ImportAsync(StatementContent, "statement.csv", _session.UserId, _session.Login);
            SetStatus($"Выписка: обработано {report.TotalOperations}, сопоставлено {report.MatchedCount}, дублей {report.DuplicateSkippedCount}.", false);
        });
    }

    // ---------------------- Заявки на материал ----------------------

    private async Task CreateMaterialRequestAsync()
    {
        if (!CanCreateMaterialRequest || NewMaterialObject == null) return;
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(NewMaterialName))
                throw new DomainException("Укажите наименование материала.");
            decimal qty = ParseDecimal(NewMaterialQty, "количество");
            var requiredDate = ParseDate(NewMaterialDate, DateTime.Today.AddDays(7));

            using var scope = _dbFactory.CreateScope();
            var obj = await scope.Db.ConstructionObjects.FirstAsync(o => o.Id == NewMaterialObject.Id && !o.IsDeleted);
            var dto = new CreateMaterialRequestDto(
                obj.ProjectId,
                obj.Id,
                NewMaterialCostItem?.Id,
                NewMaterialName.Trim(),
                string.IsNullOrWhiteSpace(NewMaterialUnit) ? "шт." : NewMaterialUnit.Trim(),
                qty,
                requiredDate,
                string.IsNullOrWhiteSpace(NewMaterialPurpose) ? null : NewMaterialPurpose.Trim(),
                string.IsNullOrWhiteSpace(NewMaterialNotes) ? null : NewMaterialNotes.Trim(),
                NewMaterialSubmitImmediately);

            var m = await scope.MaterialRequests.CreateAsync(dto, _session.UserId, _session.Login);
            await LoadMaterialRequestsAsync();
            ResetMaterialForm();
            SetStatus($"Заявка на материал {m.Number} создана ({RussianLabels.MaterialRequestStatusName(m.Status)}).", false);
        });
    }

    private async Task UpdateMaterialRequestAsync()
    {
        if (!CanCreateMaterialRequest || EditingMaterialId == null || NewMaterialObject == null) return;
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(NewMaterialName))
                throw new DomainException("Укажите наименование материала.");
            decimal qty = ParseDecimal(NewMaterialQty, "количество");
            var requiredDate = ParseDate(NewMaterialDate, DateTime.Today.AddDays(7));

            using var scope = _dbFactory.CreateScope();
            var obj = await scope.Db.ConstructionObjects.FirstAsync(o => o.Id == NewMaterialObject.Id && !o.IsDeleted);
            var dto = new CreateMaterialRequestDto(
                obj.ProjectId, obj.Id, NewMaterialCostItem?.Id, NewMaterialName.Trim(),
                string.IsNullOrWhiteSpace(NewMaterialUnit) ? "шт." : NewMaterialUnit.Trim(),
                qty, requiredDate,
                string.IsNullOrWhiteSpace(NewMaterialPurpose) ? null : NewMaterialPurpose.Trim(),
                string.IsNullOrWhiteSpace(NewMaterialNotes) ? null : NewMaterialNotes.Trim(),
                NewMaterialSubmitImmediately);

            var m = await scope.MaterialRequests.UpdateAsync(EditingMaterialId.Value, dto, _session.UserId, _session.Login);
            await LoadMaterialRequestsAsync();
            ResetMaterialForm();
            SetStatus($"Заявка {m.Number} доработана ({RussianLabels.MaterialRequestStatusName(m.Status)}).", false);
        });
    }

    private async Task SubmitMaterialRequestAsync()
    {
        if (!CanCreateMaterialRequest || SelectedMaterialRequest == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var m = await scope.MaterialRequests.SubmitAsync(SelectedMaterialRequest.Id, _session.UserId, _session.Login);
            await LoadMaterialRequestsAsync();
            SetStatus($"Заявка {m.Number} передана снабженцу.", false);
        });
    }

    private async Task ApproveMaterialAsync()
    {
        if (!CanSupplyMaterial || SelectedMaterialRequest == null) return;
        await RunSafeAsync(async () =>
        {
            var dto = BuildSupplyDto();
            using var scope = _dbFactory.CreateScope();
            var m = await scope.MaterialRequests.ApproveAsync(SelectedMaterialRequest.Id, dto, _session.UserId, _session.Login);
            await LoadMaterialRequestsAsync();
            SetStatus($"Заявка {m.Number} согласована снабженцем.", false);
        });
    }

    private async Task RejectMaterialAsync()
    {
        if (!CanSupplyMaterial || SelectedMaterialRequest == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var m = await scope.MaterialRequests.RejectAsync(SelectedMaterialRequest.Id, SupplyRejectReason, _session.UserId, _session.Login);
            await LoadMaterialRequestsAsync();
            SetStatus($"Заявка {m.Number} возвращена прорабу: {m.SupplyComment}", false);
        });
    }

    private async Task OrderMaterialAsync()
    {
        if (!CanSupplyMaterial || SelectedMaterialRequest == null) return;
        await RunSafeAsync(async () =>
        {
            var dto = BuildSupplyDto();
            using var scope = _dbFactory.CreateScope();
            var m = await scope.MaterialRequests.MarkOrderedAsync(SelectedMaterialRequest.Id, dto, _session.UserId, _session.Login);
            await LoadMaterialRequestsAsync();
            SetStatus($"Заявка {m.Number} заказана у поставщика {m.SupplierName}.", false);
        });
    }

    private async Task DeliverMaterialAsync()
    {
        if (!CanSupplyMaterial || SelectedMaterialRequest == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var m = await scope.MaterialRequests.MarkDeliveredAsync(SelectedMaterialRequest.Id, _session.UserId, _session.Login);
            await LoadMaterialRequestsAsync();
            SetStatus($"Поставка по заявке {m.Number} подтверждена.", false);
        });
    }

    private async Task CreateMaterialPaymentAsync()
    {
        if (!CanSupplyMaterial || SelectedMaterialRequest == null) return;
        await RunSafeAsync(async () =>
        {
            using var scope = _dbFactory.CreateScope();
            var m = await scope.MaterialRequests.CreatePaymentRequestAsync(
                SelectedMaterialRequest.Id, _session.UserId, _session.Login);
            await LoadMaterialRequestsAsync();
            SetStatus($"По заявке {m.Number} сформирована платёжная заявка и передана финансовому менеджеру.", false);
        });
    }

    private async Task CreateSupplierAsync()
    {
        if (!CanSupplyMaterial) return;
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(NewSupplierName))
                throw new DomainException("Укажите наименование поставщика.");

            using var scope = _dbFactory.CreateScope();
            string name = NewSupplierName.Trim();
            if (await scope.Db.Suppliers.AnyAsync(s => !s.IsDeleted && s.Name == name))
                throw new DomainException($"Поставщик «{name}» уже зарегистрирован.");

            var supplier = new Supplier
            {
                Name = name,
                Unp = string.IsNullOrWhiteSpace(NewSupplierUnp) ? "190000001" : NewSupplierUnp.Trim(),
                ContactPerson = string.IsNullOrWhiteSpace(NewSupplierContact) ? null : NewSupplierContact.Trim(),
                Phone = string.IsNullOrWhiteSpace(NewSupplierPhone) ? null : NewSupplierPhone.Trim(),
                Notes = string.IsNullOrWhiteSpace(NewSupplierNotes) ? null : NewSupplierNotes.Trim(),
                IsActive = true
            };
            await scope.Db.Suppliers.AddAsync(supplier);
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(Supplier), supplier.Name,
                "CREATE_SUPPLIER", null, supplier.Unp, supplier.Notes);
            await scope.Db.SaveChangesAsync();

            NewSupplierName = string.Empty;
            NewSupplierUnp = string.Empty;
            NewSupplierContact = string.Empty;
            NewSupplierPhone = string.Empty;
            NewSupplierNotes = string.Empty;

            await LoadSuppliersAsync();
            SetStatus($"Поставщик «{supplier.Name}» добавлен в реестр.", false);
        });
    }

    private async Task CreateSupplierOfferAsync()
    {
        if (!CanSupplyMaterial || NewOfferSupplier == null) return;
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(NewOfferMaterial))
                throw new DomainException("Укажите материал, который поставляет выбранный поставщик.");
            decimal price = ParseDecimal(NewOfferPrice, "цена предложения");
            if (price <= 0)
                throw new DomainException("Цена предложения должна быть положительной.");
            int days = int.TryParse(NewOfferDays, out var parsedDays) && parsedDays > 0 ? parsedDays : 5;

            using var scope = _dbFactory.CreateScope();
            string material = NewOfferMaterial.Trim();
            string unit = string.IsNullOrWhiteSpace(NewOfferUnit) ? "шт." : NewOfferUnit.Trim();
            if (await scope.Db.SupplierOffers.AnyAsync(o => !o.IsDeleted && o.SupplierId == NewOfferSupplier.Id
                                                           && o.MaterialName == material && o.Unit == unit))
                throw new DomainException("У этого поставщика уже есть предложение по такому материалу и единице измерения.");

            var offer = new SupplierOffer
            {
                SupplierId = NewOfferSupplier.Id,
                MaterialName = material,
                Unit = unit,
                UnitPrice = price,
                DeliveryDays = days,
                Notes = string.IsNullOrWhiteSpace(NewOfferNotes) ? null : NewOfferNotes.Trim(),
                IsActive = true
            };
            await scope.Db.SupplierOffers.AddAsync(offer);
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(SupplierOffer), offer.MaterialName,
                "CREATE_SUPPLIER_OFFER", null, $"{offer.UnitPrice:N2} BYN/{offer.Unit}", null);
            await scope.Db.SaveChangesAsync();

            NewOfferMaterial = string.Empty;
            NewOfferNotes = string.Empty;

            await LoadSuppliersAsync();
            SetStatus($"Предложение по «{offer.MaterialName}» добавлено: {offer.UnitPrice:N2} BYN / {offer.Unit}.", false);
        });
    }

    private SupplyMaterialRequestDto BuildSupplyDto()
    {
        decimal? agreed = null;
        if (!string.IsNullOrWhiteSpace(SupplyAgreedUnitPrice)
            && decimal.TryParse(SupplyAgreedUnitPrice.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
        {
            agreed = parsed;
        }

        Guid? offerId = SupplyOffer != null && SupplyOffer.Id != Guid.Empty ? SupplyOffer.Id : null;

        return new SupplyMaterialRequestDto(
            SupplyContract?.Id,
            string.IsNullOrWhiteSpace(SupplySupplierName) ? null : SupplySupplierName.Trim(),
            agreed,
            string.IsNullOrWhiteSpace(SupplyComment) ? null : SupplyComment.Trim(),
            offerId);
    }

    private void ResetMaterialForm()
    {
        EditingMaterialId = null;
        EditingMaterialNumber = string.Empty;
        NewMaterialName = string.Empty;
        NewMaterialQty = "10";
        NewMaterialPurpose = string.Empty;
        NewMaterialNotes = string.Empty;
        NewMaterialSubmitImmediately = true;
    }

    private async Task UpdateSelectedRiskAsync()
    {
        if (!CanEditRisks || SelectedRisk == null) return;
        await RunSafeAsync(async () =>
        {
            decimal prob = ParseDecimal(EditRiskProb, "вероятность");
            decimal impact = ParseDecimal(EditRiskImpact, "ущерб");
            using var scope = _dbFactory.CreateScope();
            var risk = await scope.Risks.UpdateAssessmentAsync(
                SelectedRisk.Id, prob, impact, null, "Переоценка в WPF", SelectedRisk.RowVersion, _session.UserId, _session.Login);
            await RefreshRisksAsync();
            SetStatus($"Риск {risk.Code} переоценён: R={risk.IntegralScore}, EMV={risk.Emv:N2} тыс. BYN", false);
        });
    }

    private async Task CreateRiskAsync()
    {
        if (!CanEditRisks || RiskProject == null) return;
        await RunSafeAsync(async () =>
        {
            decimal prob = Math.Clamp(ParseDecimal(NewRiskProb, "вероятность"), 0.01m, 0.99m);
            decimal impact = Math.Max(0m, ParseDecimal(NewRiskImpact, "ущерб"));
            using var scope = _dbFactory.CreateScope();
            var risk = new Risk
            {
                ProjectId = RiskProject.Id,
                Code = string.IsNullOrWhiteSpace(NewRiskCode) ? $"R-{DateTime.UtcNow:HHmm}" : NewRiskCode.Trim().ToUpperInvariant(),
                Event = NewRiskEvent.Trim(),
                Cause = "Мониторинг проекта",
                Consequence = "Отклонение стоимости",
                Probability = prob,
                MonetaryImpact = impact,
                ResidualProbability = Math.Round(prob * 0.45m, 2),
                OwnerRole = "PM",
                Status = RiskStatus.Analyzed
            };
            RiskCalculator.RecalculateScores(risk);
            await scope.Db.Risks.AddAsync(risk);
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(Risk), risk.Code, "CREATE_RISK", null, $"EMV={risk.Emv:N2} тыс. BYN");
            await scope.Db.SaveChangesAsync();
            await RefreshRisksAsync();
            SetStatus($"Добавлен риск {risk.Code} (EMV={risk.Emv:N2} тыс. BYN).", false);
        });
    }

    private async Task CreateUserAsync()
    {
        if (!IsAdminRole || NewUserRole == null) return;
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(NewUserLogin) || NewUserPassword.Length < 12)
                throw new DomainException("Логин обязателен, пароль — минимум 12 символов (НФТ-7).");

            string login = NewUserLogin.Trim().ToLowerInvariant();
            using var scope = _dbFactory.CreateScope();
            if (await scope.Db.Users.AnyAsync(u => u.Login == login))
                throw new DomainException($"Пользователь «{login}» уже существует.");

            var user = new User
            {
                RoleId = NewUserRole.Id,
                Login = login,
                FullName = string.IsNullOrWhiteSpace(NewUserFullName) ? login : NewUserFullName.Trim(),
                Email = $"{login}@stroyfinrisk.by",
                PasswordHash = PasswordHasher.HashPassword(NewUserPassword),
                IsActive = true,
                PersonalDataConsentGiven = true,
                ConsentDate = DateTime.UtcNow
            };
            await scope.Db.Users.AddAsync(user);
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(User), login, "CREATE_USER", null, user.FullName);
            await scope.Db.SaveChangesAsync();
            await LoadAdminAsync();
            SetStatus($"Создан пользователь {login}.", false);
        });
    }

    private async Task ToggleSelectedUserAsync()
    {
        if (!IsAdminRole || SelectedUser == null) return;
        await RunSafeAsync(async () =>
        {
            if (SelectedUser.Login == "admin")
                throw new DomainException("Учётную запись admin нельзя отключить.");
            using var scope = _dbFactory.CreateScope();
            var u = await scope.Db.Users.FirstAsync(x => x.Id == SelectedUser.Id);
            u.IsActive = !u.IsActive;
            u.LockedUntil = null;
            u.FailedLoginCount = 0;
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(User), u.Login, "TOGGLE_USER_ACTIVE", null, u.IsActive.ToString());
            await scope.Db.SaveChangesAsync();
            await LoadAdminAsync();
            SetStatus($"Пользователь {u.Login}: IsActive = {u.IsActive}.", false);
        });
    }

    private async Task AddNormRuleAsync()
    {
        if (!IsAdminRole) return;
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(NewRuleCode) || string.IsNullOrWhiteSpace(NewRuleName))
                throw new DomainException("Укажите код и наименование правила.");
            using var scope = _dbFactory.CreateScope();
            var rule = new NormRule
            {
                Code = NewRuleCode.Trim().ToUpperInvariant(),
                Name = NewRuleName.Trim(),
                DocumentSource = "Внутренний стандарт",
                ValueText = NewRuleValue.Trim(),
                ValidFrom = DateTime.Today,
                ResponsibleRole = "Финансовый менеджер",
                Revision = 1
            };
            await scope.Db.NormRules.AddAsync(rule);
            await scope.Audit.LogAsync(_session.UserId, _session.Login, nameof(NormRule), rule.Code, "ADD_NORM_RULE", null, rule.ValueText);
            await scope.Db.SaveChangesAsync();
            await LoadAdminAsync();
            SetStatus($"Правило {rule.Code} добавлено.", false);
        });
    }

    public byte[] BuildCurrentReportCsvBytes()
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(';', new[] { RCol1, RCol2, RCol3, RCol4, RCol5, RCol6 }.Select(Esc)));
        foreach (var r in ReportRows)
            sb.AppendLine(string.Join(';', new[] { r.Col1, r.Col2, r.Col3, r.Col4, r.Col5, r.Col6 }.Select(Esc)));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();

        static string Esc(string? s) => $"\"{(s ?? string.Empty).Replace("\"", "\"\"")}\"";
    }

    /// <summary>
    /// Оформленная книга Excel для отчётов руководителя организации:
    /// фирменный заголовок, полосы строк, числовые форматы, автофильтр и подготовка к печати.
    /// </summary>
    public byte[] BuildCurrentReportXlsxBytes()
    {
        string[] headers = [RCol1, RCol2, RCol3, RCol4, RCol5, RCol6];
        var rows = ReportRows
            .Select(r => new[] { r.Col1, r.Col2, r.Col3, r.Col4, r.Col5, r.Col6 })
            .ToList();

        var wb = new XlsxWorkbook();
        var sheet = wb.AddSheet("Отчёт");
        sheet.SetWidths(BuildReportColumnWidths(headers, rows));
        sheet.FreezeRows(4).EnableAutoFilter();

        string title = SelectedReportChoice?.Title ?? "Отчёт";
        sheet.AddTitle(title, headers.Length);
        sheet.AddSubtitle(ReportSubtitle, headers.Length);
        sheet.AddSubtitle($"Сформировано: {DateTime.Now:dd.MM.yyyy HH:mm}. Роль: {RoleName}.", headers.Length);
        sheet.AddHeader(headers.Cast<object?>().ToArray());

        foreach (var row in rows)
        {
            bool isTotal = !string.IsNullOrEmpty(row[0])
                && row[0].Contains("ИТОГО", StringComparison.OrdinalIgnoreCase);
            var cells = row.Select(ParseReportCell).ToArray();
            if (isTotal)
                sheet.AddTotalRow(cells);
            else
                sheet.AddRow(cells);
        }

        return wb.Build();
    }

    private static double[] BuildReportColumnWidths(IReadOnlyList<string> headers, IReadOnlyList<string[]> rows)
    {
        var widths = new double[headers.Count];
        for (int col = 0; col < headers.Count; col++)
        {
            int maxLength = headers[col]?.Length ?? 0;
            foreach (var row in rows)
            {
                if (col < row.Length && !string.IsNullOrEmpty(row[col]))
                    maxLength = Math.Max(maxLength, row[col].Length);
            }

            double min = col == 0 ? 12d : 15d;
            double max = col == 0 ? 16d : col == 1 ? 46d : 28d;
            widths[col] = Math.Clamp(maxLength + 2, min, max);
        }
        return widths;
    }

    private static object? ParseReportCell(string? value)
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
        if (decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var number))
            return number;
        return trimmed;
    }

    private void LoadMaterialForEdit()
    {
        var m = SelectedMaterialRequest;
        if (!CanCreateMaterialRequest || m == null) return;

        if (m.Status is not (MaterialRequestStatus.Draft or MaterialRequestStatus.Rejected))
        {
            SetStatus("Доработка доступна только для черновика или возвращённой заявки.", true);
            return;
        }

        EditingMaterialId = m.Id;
        EditingMaterialNumber = m.Number;
        NewMaterialObject = ObjectLookups.FirstOrDefault(o => o.Display == m.ObjectName) ?? NewMaterialObject;
        NewMaterialCostItem = CostItemLookups.FirstOrDefault(c => c.Display.StartsWith(m.CostItemCode, StringComparison.Ordinal))
            ?? NewMaterialCostItem;
        NewMaterialName = m.MaterialName;
        NewMaterialUnit = m.Unit;
        NewMaterialQty = m.Quantity.ToString("0.###", CultureInfo.InvariantCulture);
        NewMaterialDate = m.RequiredDate.ToString("yyyy-MM-dd");
        NewMaterialPurpose = m.Purpose;
        NewMaterialNotes = m.SpecificationNotes;
        NewMaterialSubmitImmediately = true;

        SetStatus($"Заявка {m.Number} загружена в форму доработки.", false);
    }

    public async Task<byte[]> Build1CClientBankExchangeBytesAsync()
    {
        var ctx = await BuildAccountingContextAsync();
        return AccountingReports.Build1CClientBankExchange(ctx);
    }

    public async Task<byte[]> BuildAccountingReportBytesAsync(string report)
    {
        var ctx = await BuildAccountingContextAsync();
        return report switch
        {
            "pnl" => AccountingReports.BuildProfitAndLoss(ctx),
            "vat" => AccountingReports.BuildVatRegister(ctx),
            "documents" => AccountingReports.BuildPrimaryDocumentsRegister(ctx),
            "debts" => AccountingReports.BuildReceivablesPayables(ctx),
            "payments" => AccountingReports.BuildPaymentsRegister(ctx),
            _ => AccountingReports.BuildBalanceSheet(ctx)
        };
    }

    private async Task<AccountingReportContext> BuildAccountingContextAsync()
    {
        using var scope = _dbFactory.CreateScope();
        var org = await scope.Db.Organizations.FirstOrDefaultAsync(o => !o.IsDeleted);
        var requests = await scope.Db.PaymentRequests
            .Include(r => r.Contract)
            .Include(r => r.CostItem)
            .Where(r => !r.IsDeleted)
            .ToListAsync();
        var payments = await scope.Db.Payments
            .Include(p => p.PaymentRequest)
            .Where(p => !p.IsDeleted)
            .ToListAsync();
        var contracts = await scope.Db.Contracts
            .Include(c => c.Obligations)
            .Include(c => c.Advances)
            .Where(c => !c.IsDeleted)
            .ToListAsync();

        return new AccountingReportContext
        {
            OrganizationName = org?.Name ?? "ОАО «МАПИД»",
            OrganizationUnp = org?.Unp ?? "100582333",
            ResponsiblePerson = "Громов А.Н., директор",
            ChiefAccountant = "Ковалёва И.П., главный бухгалтер",
            PeriodStart = new DateTime(DateTime.UtcNow.Year, 1, 1),
            PeriodEnd = DateTime.UtcNow.Date,
            Projects = await scope.Db.Projects.Where(p => !p.IsDeleted).ToListAsync(),
            Contracts = contracts,
            Requests = requests,
            Payments = payments,
            Documents = await scope.Db.Documents.Where(d => !d.IsDeleted).ToListAsync(),
            MaterialRequests = await scope.Db.MaterialRequests.Where(m => !m.IsDeleted).ToListAsync()
        };
    }

    // Internal Builders
    private static async Task<List<ForecastGridRow>> BuildForecastRowsAsync(DataScope scope)
    {
        var projects = await scope.Db.Projects.AsNoTracking().Where(p => !p.IsDeleted).OrderBy(p => p.Code).ToListAsync();
        var objects = await scope.Db.ConstructionObjects.AsNoTracking().Where(o => !o.IsDeleted).ToListAsync();
        var stages = await scope.Db.WorkStages.AsNoTracking().Where(s => !s.IsDeleted).ToListAsync();
        var versions = await scope.Db.BudgetVersions.AsNoTracking().Where(v => !v.IsDeleted && v.Status == BudgetVersionStatus.Approved).ToListAsync();
        var limits = await scope.Db.BudgetLimits.AsNoTracking().Where(l => !l.IsDeleted).ToListAsync();
        var risks = await scope.Db.Risks.AsNoTracking().Where(r => !r.IsDeleted).ToListAsync();

        var list = new List<ForecastGridRow>();
        foreach (var p in projects)
        {
            var objIds = objects.Where(o => o.ProjectId == p.Id).Select(o => o.Id).ToHashSet();
            var prjStages = stages.Where(s => objIds.Contains(s.ConstructionObjectId)).ToList();
            decimal pv = prjStages.Sum(s => s.PlannedValuePV);
            decimal ev = prjStages.Sum(s => s.EarnedValueEV);
            decimal ac = prjStages.Sum(s => s.ActualCostAC);

            var bv = versions.Where(v => v.ProjectId == p.Id).OrderByDescending(v => v.VersionNumber).FirstOrDefault();
            decimal bac = bv == null ? 0m : limits.Where(l => l.BudgetVersionId == bv.Id).Sum(l => l.Amount);
            var riskSummary = RiskCalculator.CalculatePortfolioSummary(risks.Where(r => r.ProjectId == p.Id));
            var fc = EarnedValueCalculator.Calculate(bac, pv, ev, ac, p.ContractValue, Math.Round(riskSummary.ReserveP80, 0, MidpointRounding.AwayFromZero));

            list.Add(new ForecastGridRow(
                p.Code, p.Name, fc.ContractValue, fc.Bac, fc.Pv, fc.Ev, fc.Ac,
                fc.Cpi?.ToString("N3") ?? "—", fc.Spi?.ToString("N3") ?? "—",
                fc.Eac, riskSummary.ReserveP80, fc.FinancialResultWithReserve));
        }
        return list;
    }

    private static async Task<List<FreeLimitGridRow>> BuildFreeLimitRowsAsync(DataScope scope)
    {
        var projects = await scope.Db.Projects.AsNoTracking().Where(p => !p.IsDeleted).ToDictionaryAsync(p => p.Id);
        var objects = await scope.Db.ConstructionObjects.AsNoTracking().Where(o => !o.IsDeleted).ToListAsync();
        var costItems = await scope.Db.CostItems.AsNoTracking().Where(c => !c.IsDeleted).OrderBy(c => c.Code).ToListAsync();
        var limits = await scope.Db.BudgetLimits.AsNoTracking().Where(l => !l.IsDeleted)
            .Select(l => new { l.ConstructionObjectId, l.CostItemId }).ToListAsync();
        var obligations = await scope.Db.Obligations.AsNoTracking().Where(o => !o.IsDeleted)
            .Select(o => new { o.ConstructionObjectId, o.CostItemId }).ToListAsync();

        var visibleObjectIds = objects.Where(o => projects.ContainsKey(o.ProjectId)).Select(o => o.Id).ToHashSet();
        var activeCostItemIds = costItems.Select(c => c.Id).ToHashSet();
        var pairs = limits
            .Select(l => (l.ConstructionObjectId, l.CostItemId))
            .Concat(obligations.Select(o => (o.ConstructionObjectId, o.CostItemId)))
            .Where(p => visibleObjectIds.Contains(p.ConstructionObjectId) && activeCostItemIds.Contains(p.CostItemId))
            .ToHashSet();

        var results = await scope.Budget.CalculateFreeLimitsAsync(pairs);

        var rows = new List<FreeLimitGridRow>();
        foreach (var obj in objects)
        {
            if (!projects.TryGetValue(obj.ProjectId, out var prj)) continue;
            foreach (var ci in costItems)
            {
                if (!results.TryGetValue((obj.Id, ci.Id), out var r))
                    continue;

                rows.Add(new FreeLimitGridRow(prj.Code, obj.Name, ci.Code, ci.Name, r.ApprovedBudget, r.GrossObligations, r.PaidFact, r.SubmittedRequests, r.FreeLimit, r.ObligationRemainder));
            }
        }
        return rows;
    }

    private static async Task<List<CashDayForecast>> ComputeCalendarAsync(DataScope scope, Guid? projectId, int horizonDays)
    {
        var startDate = DateTime.Today;
        var projects = await scope.Db.Projects.AsNoTracking().Where(p => !p.IsDeleted).ToListAsync();
        var sel = projectId.HasValue ? projects.Where(p => p.Id == projectId.Value).ToList() : projects;
        var selIds = sel.Select(p => p.Id).ToHashSet();

        var contractIds = await scope.Db.Contracts.AsNoTracking()
            .Where(c => !c.IsDeleted && c.ProjectId.HasValue && selIds.Contains(c.ProjectId.Value))
            .Select(c => c.Id).ToHashSetAsync();

        var schedule = await scope.Db.ContractScheduleItems.AsNoTracking()
            .Where(s => !s.IsDeleted && !s.IsPaid && contractIds.Contains(s.ContractId)).ToListAsync();
        var reqs = await scope.Db.PaymentRequests.AsNoTracking()
            .Where(r => !r.IsDeleted && selIds.Contains(r.ProjectId)
                        && (r.Status == RequestStatus.PendingApproval || r.Status == RequestStatus.ApprovedByManagement || r.Status == RequestStatus.Approved))
            .ToListAsync();

        var flows = FinancialCalculator.BuildCashFlows(startDate, schedule, reqs);

        return FinancialCalculator.CalculateCashCalendar(
            sel.Sum(p => p.InitialCash), sel.Sum(p => p.MinCashBalance), startDate, Math.Clamp(horizonDays, 5, 180), flows);
    }

    private async Task RunSafeAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, true);
        }
    }

    private void SetStatus(string msg, bool error)
    {
        StatusMessage = msg;
        IsStatusError = error;
    }

    private static decimal ParseDecimal(string text, string fieldName)
    {
        var norm = (text ?? string.Empty).Trim().Replace(',', '.');
        if (!decimal.TryParse(norm, NumberStyles.Number, CultureInfo.InvariantCulture, out var val))
            throw new DomainException($"Некорректное числовое значение в поле «{fieldName}».");
        return val;
    }

    private static DateTime ParseDate(string text, DateTime fallback) =>
        DateTime.TryParse((text ?? string.Empty).Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d : fallback;
}

internal static class LookupItemExtensions
{
    public static bool HasValueFilter(this LookupItem? item) => item != null && item.Id != Guid.Empty;
}
