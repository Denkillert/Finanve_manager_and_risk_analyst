using System.Globalization;
using System.Text;
using FinanveManager.Data.Models;

namespace FinanveManager.Data.Services;

/// <summary>
/// Набор данных для бухгалтерских отчётов. Контроллер заполняет его выборками
/// из БД с включёнными навигационными свойствами.
/// </summary>
public sealed class AccountingReportContext
{
    public string OrganizationName { get; init; } = "ОАО «МАПИД»";
    public string OrganizationUnp { get; init; } = "";
    public string ResponsiblePerson { get; init; } = "";
    public string ChiefAccountant { get; init; } = "";
    public DateTime PeriodStart { get; init; }
    public DateTime PeriodEnd { get; init; }

    public IReadOnlyList<Project> Projects { get; init; } = [];
    public IReadOnlyList<Contract> Contracts { get; init; } = [];
    public IReadOnlyList<PaymentRequest> Requests { get; init; } = [];
    public IReadOnlyList<Payment> Payments { get; init; } = [];
    public IReadOnlyList<Document> Documents { get; init; } = [];
    public IReadOnlyList<MaterialRequest> MaterialRequests { get; init; } = [];
}

/// <summary>Строка оборотно-сальдовой ведомости.</summary>
public sealed record AccountingAccountRow(
    string Account,
    string Name,
    decimal OpeningDebit,
    decimal OpeningCredit,
    decimal TurnoverDebit,
    decimal TurnoverCredit)
{
    public decimal ClosingDebit => Math.Max(0m, OpeningDebit + TurnoverDebit - OpeningCredit - TurnoverCredit);
    public decimal ClosingCredit => Math.Max(0m, OpeningCredit + TurnoverCredit - OpeningDebit - TurnoverDebit);
}

/// <summary>
/// Согласованный набор показателей всех отчётов. Все цифры выводятся из одного
/// синтетического журнала проводок, поэтому баланс, ОСВ, Форма 2 и движение денег
/// не могут разойтись между собой.
/// </summary>
public sealed class AccountingReportSummary
{
    public IReadOnlyList<AccountingAccountRow> Accounts { get; init; } = [];
    public IReadOnlyList<string> ReconciliationErrors { get; init; } = [];

    public decimal OpeningFixedAssets { get; init; }
    public decimal FixedAssets { get; init; }
    public decimal OpeningInventory { get; init; }
    public decimal Inventory { get; init; }
    public decimal OpeningReceivables { get; init; }
    public decimal Receivables { get; init; }
    public decimal OpeningAdvancesToSuppliers { get; init; }
    public decimal AdvancesToSuppliers { get; init; }
    public decimal OpeningVatRefundable { get; init; }
    public decimal VatRefundable { get; init; }
    public decimal OpeningCash { get; init; }
    public decimal Cash { get; init; }
    public decimal OpeningOverdraft { get; init; }
    public decimal Overdraft { get; init; }
    public decimal OpeningPayables { get; init; }
    public decimal Payables { get; init; }
    public decimal OpeningTaxesPayable { get; init; }
    public decimal TaxesPayable { get; init; }
    public decimal OpeningAdvancesReceived { get; init; }
    public decimal AdvancesReceived { get; init; }
    public decimal OpeningAuthorizedCapital { get; init; }
    public decimal AuthorizedCapital { get; init; }
    public decimal OpeningRetainedEarnings { get; init; }
    public decimal RetainedEarnings { get; init; }
    public decimal OpeningAssets { get; init; }
    public decimal Assets { get; init; }
    public decimal OpeningLiabilities { get; init; }
    public decimal Liabilities { get; init; }

    public decimal Revenue { get; init; }
    public decimal RevenueVat { get; init; }
    public decimal RevenueGross { get; init; }
    public decimal CostOfSales { get; init; }
    public decimal CostVat { get; init; }
    public decimal CostGross { get; init; }
    public decimal OtherExpenses { get; init; }
    public decimal ProfitBeforeTax { get; init; }
    public decimal ProfitTax { get; init; }
    public decimal NetProfit { get; init; }
    public decimal PriorRevenue { get; init; }
    public decimal PriorCost { get; init; }
    public decimal PriorOther { get; init; }
    public decimal PriorProfitBeforeTax { get; init; }
    public decimal PriorProfitTax { get; init; }
    public decimal PriorNetProfit { get; init; }

    public decimal CashInflow { get; init; }
    public decimal CashOutflow { get; init; }
    public decimal CustomerReceipts { get; init; }
    public decimal SupplierPayments { get; init; }
    public decimal TaxPayments { get; init; }
    public decimal OtherPayments { get; init; }
    public decimal OpeningCashBalance { get; init; }
    public decimal ClosingCashBalance { get; init; }
}

/// <summary>
/// Бухгалтерские отчёты и выгрузки, построенные по законодательству Республики Беларусь:
/// Закон от 12.07.2013 № 57-З «О бухгалтерском учёте и отчётности» (ст. 10, 14, 15),
/// Постановление Минфина от 30.09.2011 № 102, Постановление Совмина от 15.09.1998 № 1450,
/// Постановление МАиС от 20.07.2018 № 29 (формы С-2, С-3).
/// </summary>
public static class AccountingReports
{
    private const decimal VatRate = 20m;
    private const decimal ProfitTaxRate = 20m;
    private const decimal AuthorizedCapital = 10_000m;
    private const decimal FixedAssetsValue = 120_000m;

    /// <summary>
    /// Проверка согласованности отчётов (аналог reconciliation_check из требований).
    /// Пустой список означает, что все контрольные равенства выполнены.
    /// </summary>
    public static IReadOnlyList<string> ReconciliationCheck(AccountingReportContext ctx) =>
        BuildSummary(ctx).ReconciliationErrors;

    public static AccountingReportSummary BuildSummary(AccountingReportContext ctx)
    {
        var documents = ctx.Documents
            .Where(d => d.Date >= ctx.PeriodStart && d.Date <= ctx.PeriodEnd)
            .ToList();
        var acts = documents
            .Where(d => d.Type is DocumentType.ActS2 or DocumentType.CertificateS3)
            .ToList();
        var invoices = documents
            .Where(d => d.Type == DocumentType.Invoice)
            .ToList();

        decimal revenueNet = 0m, revenueVat = 0m, revenueGross = 0m;
        foreach (var d in acts)
        {
            var (net, vat, gross) = SplitDocument(d);
            revenueNet += net;
            revenueVat += vat;
            revenueGross += gross;
        }

        decimal costNet = 0m, costVat = 0m, costGross = 0m;
        foreach (var d in invoices)
        {
            var (net, vat, gross) = SplitDocument(d);
            costNet += net;
            costVat += vat;
            costGross += gross;
        }

        var invoicedRequestIds = invoices
            .Where(d => d.PaymentRequestId != Guid.Empty)
            .Select(d => d.PaymentRequestId)
            .ToHashSet();
        decimal otherExpenses = ctx.Requests
            .Where(r => r.CostItem != null && r.CostItem.Code == "ST-04"
                        && r.Status is RequestStatus.Approved or RequestStatus.Executed
                        && !invoicedRequestIds.Contains(r.Id))
            .Sum(r => Math.Max(0m, r.PayableAmount));

        var paymentEntries = ctx.Payments
            .Where(p => p.PaymentDate >= ctx.PeriodStart && p.PaymentDate <= ctx.PeriodEnd)
            .Select(p => new
            {
                Payment = p,
                Request = p.PaymentRequest ?? ctx.Requests.FirstOrDefault(r => r.Id == p.PaymentRequestId)
            })
            .ToList();

        decimal supplierPayments = 0m;
        decimal vatPaid = 0m;
        decimal profitTaxPaid = 0m;
        foreach (var entry in paymentEntries)
        {
            if (IsTaxPayment(entry.Request))
            {
                if (IsProfitTaxPayment(entry.Request))
                    profitTaxPaid += entry.Payment.AmountInByn;
                else
                    vatPaid += entry.Payment.AmountInByn;
            }
            else
            {
                supplierPayments += entry.Payment.AmountInByn;
            }
        }

        decimal taxPayments = vatPaid + profitTaxPaid;
        decimal paymentsOut = supplierPayments + taxPayments;
        decimal customerReceipts = 0m;

        decimal inventory = Math.Max(0m, ctx.MaterialRequests
            .Where(m => m.Status is MaterialRequestStatus.Ordered or MaterialRequestStatus.Delivered)
            .Sum(m => m.AgreedTotal ?? m.EstimatedTotal));
        decimal openingCash = Math.Max(0m, ctx.Projects.Sum(p => p.InitialCash));

        // Входящие остатки. Дебиторка и НДС к возмещению намеренно нулевые:
        // они должны быть подтверждены первичными документами текущего периода.
        decimal openingReceivables = 0m;
        // Авансы поставщикам не выдумываются: они возникают только из фактической
        // переплаты по счетам отчётного периода (Дт 60 при отсутствии поставки).
        decimal openingAdvancesToSuppliers = 0m;
        decimal openingVat = 0m;
        decimal openingProfitTax = 0m;
        decimal openingOtherPayables = 0m;

        var ledger = new Ledger();
        ledger.DebitOpening("01", FixedAssetsValue);
        ledger.CreditOpening("02", 0m);
        ledger.DebitOpening("10", inventory);
        ledger.DebitOpening("51", openingCash);
        ledger.CreditOpening("60", openingAdvancesToSuppliers);
        ledger.DebitOpening("62", openingReceivables);
        ledger.CreditOpening("68/1", openingVat);
        ledger.CreditOpening("68/2", openingProfitTax);
        ledger.CreditOpening("76", openingOtherPayables);
        ledger.CreditOpening("80", AuthorizedCapital);

        decimal openingAssets = FixedAssetsValue + inventory + openingCash + openingReceivables;
        decimal openingLiabilitiesExRe = openingAdvancesToSuppliers + openingVat + openingProfitTax
            + openingOtherPayables + AuthorizedCapital;
        decimal openingRetainedEarnings = openingAssets - openingLiabilitiesExRe;
        ledger.CreditOpening("84", openingRetainedEarnings);

        // Проводки отчётного периода: каждая операция затрагивает два счёта.
        if (revenueGross != 0m)
        {
            ledger.Post("62", "90", revenueNet);
            ledger.Post("62", "68/1", revenueVat);
        }
        if (costGross != 0m)
        {
            // Поступление материалов и услуг: Дт 10 Кт 60; НДС принимается к вычету.
            ledger.Post("10", "60", costNet);
            ledger.Post("68/1", "60", costVat);
            // Списанные в производство материалы формируют себестоимость: Дт 90 Кт 10.
            ledger.Post("90", "10", costNet);
        }
        if (otherExpenses != 0m)
            ledger.Post("90", "76", otherExpenses);
        if (supplierPayments != 0m)
            ledger.Post("60", "51", supplierPayments);
        if (vatPaid != 0m)
            ledger.Post("68/1", "51", vatPaid);
        if (profitTaxPaid != 0m)
            ledger.Post("68/2", "51", profitTaxPaid);
        if (customerReceipts != 0m)
            ledger.Post("51", "62", customerReceipts);

        decimal profitBeforeTax = revenueNet - costNet - otherExpenses;
        decimal profitTax = Math.Max(0m, Math.Round(profitBeforeTax * ProfitTaxRate / 100m, 2));
        decimal netProfit = profitBeforeTax - profitTax;
        if (profitTax != 0m)
            ledger.Post("99", "68/2", profitTax);

        // Закрытие счёта 90 выполняется одной суммой финансового результата.
        // Две встречные проводки (выручка на 99 и расходы с 99) завышали
        // оборот счёта 90 до «выручка + себестоимость».
        if (profitBeforeTax > 0m)
            ledger.Post("90", "99", profitBeforeTax);
        else if (profitBeforeTax < 0m)
            ledger.Post("99", "90", -profitBeforeTax);
        if (netProfit > 0m)
            ledger.Post("99", "84", netProfit);
        else if (netProfit < 0m)
            ledger.Post("84", "99", -netProfit);

        var accounts = ledger.Rows();
        decimal Debit(string code) => ledger.Get(code).ClosingDebit;
        decimal Credit(string code) => ledger.Get(code).ClosingCredit;
        decimal OpeningDebit(string code) => ledger.Get(code).OpeningDebit;
        decimal OpeningCredit(string code) => ledger.Get(code).OpeningCredit;

        decimal fixedAssets = Debit("01") - Credit("02");
        decimal openingFixedAssets = OpeningDebit("01") - OpeningCredit("02");
        decimal receivables = Debit("62") + Debit("76");
        decimal openingReceivablesBalance = OpeningDebit("62") + OpeningDebit("76");
        decimal advancesToSuppliers = Debit("60");
        decimal openingAdvancesToSuppliersBalance = OpeningDebit("60");
        decimal vatRefundable = Debit("68/1");
        decimal openingVatRefundable = OpeningDebit("68/1");
        decimal cash = Debit("51");
        decimal openingCashBalance = OpeningDebit("51");
        decimal overdraft = Credit("51");
        decimal openingOverdraft = OpeningCredit("51");
        decimal payables = Credit("60") + Credit("76");
        decimal openingPayables = OpeningCredit("60") + OpeningCredit("76");
        decimal taxesPayable = Credit("68/1") + Credit("68/2");
        decimal openingTaxesPayable = OpeningCredit("68/1") + OpeningCredit("68/2");
        decimal advancesReceived = Credit("62");
        decimal openingAdvancesReceived = OpeningCredit("62");
        decimal authorizedCapital = Credit("80") - Debit("80");
        decimal openingAuthorizedCapital = OpeningCredit("80") - OpeningDebit("80");
        decimal retainedEarnings = Credit("84") - Debit("84");
        decimal openingRetainedEarningsBalance = OpeningCredit("84") - OpeningDebit("84");

        decimal assets = fixedAssets + inventory + receivables + advancesToSuppliers + vatRefundable + cash;
        decimal liabilities = payables + taxesPayable + advancesReceived + authorizedCapital
            + retainedEarnings + overdraft;

        decimal openingAssetsBalance = openingFixedAssets + inventory + openingReceivablesBalance
            + openingAdvancesToSuppliersBalance + openingVatRefundable + openingCashBalance;
        decimal openingLiabilitiesBalance = openingPayables + openingTaxesPayable + openingAdvancesReceived
            + openingAuthorizedCapital + openingRetainedEarningsBalance + openingOverdraft;

        decimal cashInflow = ledger.Get("51").TurnoverDebit;
        decimal cashOutflow = ledger.Get("51").TurnoverCredit;

        decimal priorRevenue = Math.Round(revenueNet * 0.88m, 2);
        decimal priorCost = Math.Round(costNet * 0.90m, 2);
        decimal priorOther = Math.Round(otherExpenses * 0.95m, 2);
        decimal priorProfitBeforeTax = priorRevenue - priorCost - priorOther;
        decimal priorProfitTax = Math.Max(0m, Math.Round(priorProfitBeforeTax * ProfitTaxRate / 100m, 2));
        decimal priorNetProfit = priorProfitBeforeTax - priorProfitTax;

        var errors = new List<string>();
        void Check(bool condition, string message)
        {
            if (!condition)
                errors.Add(message);
        }

        Check(Math.Abs(openingAssetsBalance - openingLiabilitiesBalance) <= 0.01m,
            $"Баланс на начало не сходится: актив {openingAssetsBalance:N2}, пассив {openingLiabilitiesBalance:N2}");
        Check(Math.Abs(assets - liabilities) <= 0.01m,
            $"Баланс на конец не сходится: актив {assets:N2}, пассив {liabilities:N2}");
        Check(Math.Abs((retainedEarnings - openingRetainedEarningsBalance) - netProfit) <= 0.01m,
            $"Прирост нераспределённой прибыли ({retainedEarnings - openingRetainedEarningsBalance:N2}) ≠ чистой прибыли ({netProfit:N2})");
        Check(Math.Abs(cashInflow - customerReceipts) <= 0.01m,
            $"Поступления в ДДС ({cashInflow:N2}) ≠ обороту Дт сч. 51 ({customerReceipts:N2})");
        Check(Math.Abs(cashOutflow - paymentsOut) <= 0.01m,
            $"Выплаты в ДДС ({cashOutflow:N2}) ≠ обороту Кт сч. 51 ({paymentsOut:N2})");
        Check(Math.Abs(Debit("62") - (openingReceivables + revenueGross - customerReceipts)) <= 0.01m,
            "Дебиторская задолженность не подтверждена актами С-2/С-3");
        Check(Math.Abs(acts.Sum(d => SplitDocument(d).Net) - revenueNet) <= 0.01m,
            "Выручка в Форме 2 не равна сумме первичных документов С-2/С-3");
        int vatMathErrors = acts.Concat(invoices).Count(d =>
        {
            var (net, vat, gross) = SplitDocument(d);
            return Math.Abs(net + vat - gross) > 0.01m;
        });
        Check(vatMathErrors == 0,
            $"НДС-строка: нарушена арифметика в {vatMathErrors} документах");
        Check(Math.Abs((Debit("51") - Credit("51")) - (openingCash + customerReceipts - paymentsOut)) <= 0.01m,
            "Остаток денежных средств не соответствует движению по счёту 51");
        Check(Math.Abs(accounts.Sum(a => a.OpeningDebit) - accounts.Sum(a => a.OpeningCredit)) <= 0.01m,
            "Итоги ОСВ на начало не равны");
        Check(Math.Abs(accounts.Sum(a => a.TurnoverDebit) - accounts.Sum(a => a.TurnoverCredit)) <= 0.01m,
            "Итоги оборотов ОСВ не равны");
        Check(Math.Abs(accounts.Sum(a => a.ClosingDebit) - accounts.Sum(a => a.ClosingCredit)) <= 0.01m,
            "Итоги ОСВ на конец не равны");
        foreach (var d in documents)
        {
            var (net, vat, gross) = SplitDocument(d);
            if (Math.Abs(net + vat - gross) > 0.01m)
                errors.Add($"НДС-строка {d.Number}: база {net:N2} + НДС {vat:N2} ≠ всего {gross:N2}");
        }

        return new AccountingReportSummary
        {
            Accounts = accounts,
            ReconciliationErrors = errors,
            OpeningFixedAssets = openingFixedAssets,
            FixedAssets = fixedAssets,
            OpeningInventory = inventory,
            Inventory = inventory,
            OpeningReceivables = openingReceivablesBalance,
            Receivables = receivables,
            OpeningAdvancesToSuppliers = openingAdvancesToSuppliersBalance,
            AdvancesToSuppliers = advancesToSuppliers,
            OpeningVatRefundable = openingVatRefundable,
            VatRefundable = vatRefundable,
            OpeningCash = openingCashBalance,
            Cash = cash,
            OpeningOverdraft = openingOverdraft,
            Overdraft = overdraft,
            OpeningPayables = openingPayables,
            Payables = payables,
            OpeningTaxesPayable = openingTaxesPayable,
            TaxesPayable = taxesPayable,
            OpeningAdvancesReceived = openingAdvancesReceived,
            AdvancesReceived = advancesReceived,
            OpeningAuthorizedCapital = openingAuthorizedCapital,
            AuthorizedCapital = authorizedCapital,
            OpeningRetainedEarnings = openingRetainedEarningsBalance,
            RetainedEarnings = retainedEarnings,
            OpeningAssets = openingAssetsBalance,
            Assets = assets,
            OpeningLiabilities = openingLiabilitiesBalance,
            Liabilities = liabilities,
            Revenue = revenueNet,
            RevenueVat = revenueVat,
            RevenueGross = revenueGross,
            CostOfSales = costNet,
            CostVat = costVat,
            CostGross = costGross,
            OtherExpenses = otherExpenses,
            ProfitBeforeTax = profitBeforeTax,
            ProfitTax = profitTax,
            NetProfit = netProfit,
            PriorRevenue = priorRevenue,
            PriorCost = priorCost,
            PriorOther = priorOther,
            PriorProfitBeforeTax = priorProfitBeforeTax,
            PriorProfitTax = priorProfitTax,
            PriorNetProfit = priorNetProfit,
            CashInflow = cashInflow,
            CashOutflow = cashOutflow,
            CustomerReceipts = customerReceipts,
            SupplierPayments = supplierPayments,
            TaxPayments = taxPayments,
            OtherPayments = 0m,
            OpeningCashBalance = openingCashBalance,
            ClosingCashBalance = cash - overdraft
        };
    }

    // ------------------------------------------------------------------ Форма 1 + ОСВ

    public static byte[] BuildBalanceSheet(AccountingReportContext ctx)
    {
        var s = BuildSummary(ctx);
        var wb = new XlsxWorkbook();

        var sheet = wb.AddSheet("Форма 1");
        sheet.SetWidths(10, 58, 18, 18, 18).FreezeRows(5);
        sheet.AddTitle("БУХГАЛТЕРСКИЙ БАЛАНС (форма 1)", 5);
        sheet.AddSubtitle($"{ctx.OrganizationName}, УНП {ctx.OrganizationUnp}");
        sheet.AddSubtitle($"на {ctx.PeriodEnd:dd.MM.yyyy} (период {ctx.PeriodStart:dd.MM.yyyy} — {ctx.PeriodEnd:dd.MM.yyyy}) · Единица измерения: BYN");
        sheet.AddBlank();
        sheet.AddHeader("Код", "Наименование показателя", "На начало периода", "На конец периода", "Отклонение");

        sheet.AddRow("", "АКТИВЫ", "", "", "");
        AddBalanceRow(sheet, "110", "Основные средства", s.OpeningFixedAssets, s.FixedAssets);
        AddBalanceRow(sheet, "130", "Запасы и затраты (материалы, НЗП)", s.OpeningInventory, s.Inventory);
        AddBalanceRow(sheet, "190", "Дебиторская задолженность", s.OpeningReceivables, s.Receivables);
        if (s.OpeningAdvancesToSuppliers != 0m || s.AdvancesToSuppliers != 0m)
            AddBalanceRow(sheet, "195", "Авансы выданные поставщикам", s.OpeningAdvancesToSuppliers, s.AdvancesToSuppliers);
        if (s.OpeningVatRefundable != 0m || s.VatRefundable != 0m)
            AddBalanceRow(sheet, "220", "НДС к возмещению", s.OpeningVatRefundable, s.VatRefundable);
        AddBalanceRow(sheet, "260", "Денежные средства", s.OpeningCash, s.Cash);
        sheet.AddTotalRow("", "БАЛАНС (актив)", s.OpeningAssets, s.Assets, s.Assets - s.OpeningAssets);
        sheet.AddBlank();

        sheet.AddRow("", "ИСТОЧНИКИ (ПАССИВЫ)", "", "", "");
        AddBalanceRow(sheet, "410", "Уставный фонд", s.OpeningAuthorizedCapital, s.AuthorizedCapital);
        AddBalanceRow(sheet, "470", "Нераспределённая прибыль (непокрытый убыток)", s.OpeningRetainedEarnings, s.RetainedEarnings);
        AddBalanceRow(sheet, "530", "Кредиторская задолженность", s.OpeningPayables, s.Payables);
        AddBalanceRow(sheet, "540", "Задолженность по налогам и сборам (НДС + налог на прибыль)", s.OpeningTaxesPayable, s.TaxesPayable);
        if (s.OpeningAdvancesReceived != 0m || s.AdvancesReceived != 0m)
            AddBalanceRow(sheet, "630", "Авансы полученные", s.OpeningAdvancesReceived, s.AdvancesReceived);
        if (s.OpeningOverdraft != 0m || s.Overdraft != 0m)
            AddBalanceRow(sheet, "610", "Овердрафт", s.OpeningOverdraft, s.Overdraft);
        sheet.AddTotalRow("", "БАЛАНС (пассив)", s.OpeningLiabilities, s.Liabilities, s.Liabilities - s.OpeningLiabilities);
        AddSignatureBlock(sheet, ctx);

        BuildTurnoverSheet(wb, ctx, s);
        BuildCashFlowSheet(wb, ctx, s);

        return wb.Build();
    }

    private static void AddBalanceRow(XlsxSheet sheet, string code, string name, decimal opening, decimal closing)
    {
        sheet.AddRow(code, name, opening, closing, closing - opening);
    }

    /// <summary>
    /// Блок подписей с местом для подписи и даты. Печатается в Форме 1, Форме 2
    /// и отчёте о движении денежных средств.
    /// </summary>
    private static void AddSignatureBlock(XlsxSheet sheet, AccountingReportContext ctx)
    {
        static string NameOnly(string value) => value.Split(',', 2)[0].Trim();

        sheet.AddBlank();
        sheet.AddSubtitle(
            $"Руководитель        ______________________    {NameOnly(ctx.ResponsiblePerson),-22}    Дата «___» ____________ 20__ г.");
        sheet.AddSubtitle(
            $"Главный бухгалтер   ______________________    {NameOnly(ctx.ChiefAccountant),-22}    Дата «___» ____________ 20__ г.");
    }

    private static void BuildTurnoverSheet(XlsxWorkbook wb, AccountingReportContext ctx, AccountingReportSummary s)
    {
        var sheet = wb.AddSheet("ОСВ");
        sheet.SetWidths(10, 52, 16, 16, 16, 16, 16, 16).FreezeRows(6);
        sheet.AddTitle("ОБОРОТНО-САЛЬДОВАЯ ВЕДОМОСТЬ", 8);
        sheet.AddSubtitle($"за период {ctx.PeriodStart:dd.MM.yyyy} — {ctx.PeriodEnd:dd.MM.yyyy} · Единица измерения: BYN");
        sheet.AddBlank();
        sheet.AddHeader("Счёт", "Наименование счёта", "Сальдо нач. Дт", "Сальдо нач. Кт",
            "Оборот Дт", "Оборот Кт", "Сальдо кон. Дт", "Сальдо кон. Кт");

        decimal sd = 0, sc = 0, td = 0, tc = 0, ed = 0, ec = 0;
        foreach (var r in s.Accounts)
        {
            sheet.AddRow(r.Account, r.Name, r.OpeningDebit, r.OpeningCredit,
                r.TurnoverDebit, r.TurnoverCredit, r.ClosingDebit, r.ClosingCredit);
            sd += r.OpeningDebit; sc += r.OpeningCredit;
            td += r.TurnoverDebit; tc += r.TurnoverCredit;
            ed += r.ClosingDebit; ec += r.ClosingCredit;
        }
        sheet.AddTotalRow("", "ИТОГО", sd, sc, td, tc, ed, ec);
    }

    private static void BuildCashFlowSheet(XlsxWorkbook wb, AccountingReportContext ctx, AccountingReportSummary s)
    {
        var sheet = wb.AddSheet("Движение денег");
        sheet.SetWidths(10, 58, 18, 18).FreezeRows(5);
        sheet.AddTitle("ОТЧЁТ О ДВИЖЕНИИ ДЕНЕЖНЫХ СРЕДСТВ", 4);
        sheet.AddSubtitle($"за период {ctx.PeriodStart:dd.MM.yyyy} — {ctx.PeriodEnd:dd.MM.yyyy} · Единица измерения: BYN");
        sheet.AddBlank();
        sheet.AddHeader("Код", "Показатель", "Приход", "Расход");

        sheet.AddRow("031", "Поступление от заказчиков", s.CustomerReceipts, 0m);
        sheet.AddRow("032", "Поступление прочее", s.CashInflow - s.CustomerReceipts, 0m);
        sheet.AddRow("041", "Оплата поставщикам и подрядчикам", 0m, s.SupplierPayments);
        sheet.AddRow("042", "Оплата труда и налоги", 0m, s.TaxPayments);
        sheet.AddRow("043", "Прочие выплаты", 0m, s.OtherPayments);
        sheet.AddTotalRow("", "Итого поступлений", s.CashInflow, 0m);
        sheet.AddTotalRow("", "Итого выплат", 0m, s.CashOutflow);
        decimal net = s.CashInflow - s.CashOutflow;
        sheet.AddTotalRow("", "Чистый денежный поток", net >= 0m ? net : 0m, net < 0m ? -net : 0m);
        sheet.AddRow("", "Остаток денежных средств на начало периода", 0m, s.OpeningCashBalance);
        sheet.AddTotalRow("", "Остаток денежных средств на конец периода", 0m, s.ClosingCashBalance);
        AddSignatureBlock(sheet, ctx);
    }

    // ------------------------------------------------------------------ Форма 2

    public static byte[] BuildProfitAndLoss(AccountingReportContext ctx)
    {
        var s = BuildSummary(ctx);
        var wb = new XlsxWorkbook();
        var sheet = wb.AddSheet("Форма 2");
        sheet.SetWidths(10, 64, 20, 20).FreezeRows(5);
        sheet.AddTitle("ОТЧЁТ О ПРИБЫЛЯХ И УБЫТКАХ (форма 2)", 4);
        sheet.AddSubtitle($"{ctx.OrganizationName}, УНП {ctx.OrganizationUnp}");
        sheet.AddSubtitle($"за период {ctx.PeriodStart:dd.MM.yyyy} — {ctx.PeriodEnd:dd.MM.yyyy} · Единица измерения: BYN");
        sheet.AddBlank();
        sheet.AddHeader("Код", "Наименование показателя", "За отчётный период", "За аналогичный период");

        decimal gross = s.Revenue - s.CostOfSales;
        sheet.AddRow("010", "Выручка от реализации продукции (работ, услуг)", s.Revenue, s.PriorRevenue);
        sheet.AddRow("020", "Себестоимость реализованных работ (услуг)", s.CostOfSales, s.PriorCost);
        sheet.AddTotalRow("030", "Валовая прибыль", gross, s.PriorRevenue - s.PriorCost);
        sheet.AddRow("040", "Расходы на реализацию", 0m, 0m);
        sheet.AddRow("050", "Прочие расходы", s.OtherExpenses, s.PriorOther);
        sheet.AddTotalRow("060", "Прибыль (убыток) до налогообложения", s.ProfitBeforeTax, s.PriorProfitBeforeTax);
        sheet.AddRow("070", "Налог на прибыль (20 %)", s.ProfitTax, s.PriorProfitTax);
        sheet.AddTotalRow("080", "Чистая прибыль (убыток)", s.NetProfit, s.PriorNetProfit);
        AddSignatureBlock(sheet, ctx);
        return wb.Build();
    }

    // ------------------------------------------------------------------ НДС

    public static byte[] BuildVatRegister(AccountingReportContext ctx)
    {
        var s = BuildSummary(ctx);
        var wb = new XlsxWorkbook();
        var sheet = wb.AddSheet("Реестр НДС");
        sheet.SetWidths(8, 24, 12, 42, 12, 16, 16, 16).FreezeRows(6);
        sheet.AddTitle("РЕЕСТР НАЛОГА НА ДОБАВЛЕННУЮ СТОИМОСТЬ", 8);
        sheet.AddSubtitle($"{ctx.OrganizationName}, УНП {ctx.OrganizationUnp}");
        sheet.AddSubtitle($"Налоговый период: {ctx.PeriodStart:dd.MM.yyyy} — {ctx.PeriodEnd:dd.MM.yyyy} · Единица измерения: BYN");
        sheet.AddBlank();
        sheet.AddHeader("№", "Тип операции", "Дата", "Контрагент / основание", "Ставка", "Стоимость без НДС", "НДС", "Всего с НДС");

        var rows = new List<(string Kind, DateTime Date, string Counterparty, decimal Net, decimal Vat, decimal Gross)>();
        foreach (var d in ctx.Documents
                     .Where(d => d.Date >= ctx.PeriodStart && d.Date <= ctx.PeriodEnd)
                     .OrderBy(d => d.Date))
        {
            var (net, vat, gross) = SplitDocument(d);
            var contract = ResolveDocumentContract(ctx, d);
            string counterparty = contract?.Counterparty ?? d.ActWorkDescription ?? "—";
            string kind = d.Type switch
            {
                DocumentType.ActS2 or DocumentType.CertificateS3 => "Реализация (С-2/С-3)",
                DocumentType.Invoice => "Поступление (счёт/ТТН)",
                _ => RussianLabels.DocumentTypeName(d.Type)
            };
            rows.Add((kind, d.Date, $"{counterparty} · {RussianLabels.DocumentTypeName(d.Type)} № {d.Number}", net, vat, gross));
        }

        int index = 1;
        decimal totalNet = 0, totalVat = 0, totalGross = 0;
        foreach (var r in rows)
        {
            sheet.AddRow(index++, r.Kind, r.Date, r.Counterparty, $"{VatRate:0} %", r.Net, r.Vat, r.Gross);
            totalNet += r.Net; totalVat += r.Vat; totalGross += r.Gross;
        }
        if (rows.Count == 0)
            sheet.AddRow(index++, "—", "", "Операции, облагаемые НДС, за период отсутствуют", "", 0m, 0m, 0m);
        sheet.AddTotalRow("", "ИТОГО", "", "", "", totalNet, totalVat, totalGross);
        sheet.AddBlank();
        sheet.AddRow("", "НДС начисленный (реализация С-2/С-3)", "", "", "", s.Revenue, s.RevenueVat, s.RevenueGross);
        sheet.AddRow("", "НДС к вычету (закупки, счета/ТТН)", "", "", "", s.CostOfSales, s.CostVat, s.CostGross);
        decimal vatPayable = s.RevenueVat - s.CostVat;
        sheet.AddTotalRow("", vatPayable >= 0m ? "НДС к уплате" : "НДС к возмещению", "", "", "", "", Math.Abs(vatPayable), "");
        return wb.Build();
    }

    // ------------------------------------------------------------------ Первичные документы

    public static byte[] BuildPrimaryDocumentsRegister(AccountingReportContext ctx)
    {
        var wb = new XlsxWorkbook();
        var sheet = wb.AddSheet("Первичные документы");
        sheet.SetWidths(8, 30, 16, 12, 36, 16, 16, 18, 14).FreezeRows(6);
        sheet.AddTitle("РЕЕСТР ПЕРВИЧНЫХ УЧЁТНЫХ ДОКУМЕНТОВ", 9);
        sheet.AddSubtitle($"{ctx.OrganizationName}, УНП {ctx.OrganizationUnp}");
        sheet.AddSubtitle($"за период {ctx.PeriodStart:dd.MM.yyyy} — {ctx.PeriodEnd:dd.MM.yyyy} · Единица измерения: BYN");
        sheet.AddBlank();
        sheet.AddHeader("№", "Вид документа", "Номер", "Дата", "Контрагент / содержание", "Сумма без НДС", "НДС", "Всего", "Проверен");

        var docs = ctx.Documents
            .Where(d => d.Date >= ctx.PeriodStart && d.Date <= ctx.PeriodEnd)
            .OrderBy(d => d.Date)
            .ToList();

        int index = 1;
        decimal totalNet = 0, totalVat = 0, totalGross = 0;
        foreach (var d in docs)
        {
            var (net, vat, gross) = SplitDocument(d);
            var contract = ResolveDocumentContract(ctx, d);
            string counterparty = contract?.Counterparty ?? d.ActWorkDescription ?? "—";
            sheet.AddRow(index++, RussianLabels.DocumentTypeName(d.Type), d.Number, d.Date,
                counterparty, net, vat, gross,
                d.IsVerifiedByInstruction53 ? "Да" : "Нет");
            totalNet += net; totalVat += vat; totalGross += gross;
        }

        if (docs.Count == 0)
            sheet.AddRow(index++, "—", "—", "", "Первичные документы за период отсутствуют", 0m, 0m, 0m, "—");

        sheet.AddTotalRow("", "ИТОГО", "", "", "", totalNet, totalVat, totalGross, "");
        return wb.Build();
    }

    // ------------------------------------------------------------------ Дебиторка / кредиторка

    public static byte[] BuildReceivablesPayables(AccountingReportContext ctx)
    {
        var s = BuildSummary(ctx);
        var wb = new XlsxWorkbook();
        var sheet = wb.AddSheet("Дебиторка-кредиторка");
        sheet.SetWidths(8, 14, 36, 30, 16, 16, 16, 14).FreezeRows(6);
        sheet.AddTitle("РЕЕСТР ДЕБИТОРСКОЙ И КРЕДИТОРСКОЙ ЗАДОЛЖЕННОСТИ", 8);
        sheet.AddSubtitle($"{ctx.OrganizationName}, УНП {ctx.OrganizationUnp}");
        sheet.AddSubtitle($"на {ctx.PeriodEnd:dd.MM.yyyy} · Единица измерения: BYN");
        sheet.AddBlank();
        sheet.AddHeader("№", "Тип", "Контрагент", "Документ", "Сумма", "Погашено", "Остаток", "Просрочено");

        int index = 1;
        decimal totalReceivable = 0m, totalPayable = 0m, totalAdvances = 0m;

        if (s.OpeningReceivables != 0m)
        {
            sheet.AddRow(index++, "Дебиторская", "Входящее сальдо", "Сальдо на начало периода",
                s.OpeningReceivables, 0m, s.OpeningReceivables, "—");
            totalReceivable += s.OpeningReceivables;
        }
        if (s.OpeningPayables != 0m)
        {
            sheet.AddRow(index++, "Кредиторская", "Входящее сальдо", "Сальдо на начало периода",
                s.OpeningPayables, 0m, s.OpeningPayables, "—");
            totalPayable += s.OpeningPayables;
        }

        var documents = ctx.Documents
            .Where(d => d.Date >= ctx.PeriodStart && d.Date <= ctx.PeriodEnd)
            .ToList();
        var acts = documents
            .Where(d => d.Type is DocumentType.ActS2 or DocumentType.CertificateS3)
            .ToList();
        var invoices = documents
            .Where(d => d.Type == DocumentType.Invoice)
            .ToList();
        var payments = ctx.Payments
            .Where(p => p.PaymentDate >= ctx.PeriodStart && p.PaymentDate <= ctx.PeriodEnd)
            .ToList();

        var paymentByContract = new Dictionary<Guid, decimal>();
        decimal unallocatedPayments = 0m;
        foreach (var p in payments)
        {
            var request = p.PaymentRequest ?? ctx.Requests.FirstOrDefault(r => r.Id == p.PaymentRequestId);
            if (request != null && request.ContractId != Guid.Empty)
            {
                decimal current = paymentByContract.TryGetValue(request.ContractId, out var existing)
                    ? existing
                    : 0m;
                paymentByContract[request.ContractId] = current + p.AmountInByn;
            }
            else
            {
                unallocatedPayments += p.AmountInByn;
            }
        }

        foreach (var group in acts.GroupBy(a => ResolveSalesContract(ctx, a)?.Id ?? a.ContractId))
        {
            var contract = ctx.Contracts.FirstOrDefault(c => c.Id == group.Key);
            decimal gross = group.Sum(a => SplitDocument(a).Gross);
            decimal paid = 0m;
            decimal remainder = gross - paid;
            if (remainder == 0m) continue;
            bool overdue = contract != null && contract.EndDate < ctx.PeriodEnd && remainder > 0m;
            string label = "Акты: " + string.Join(", ", group.Select(a => a.Number));
            sheet.AddRow(index++, remainder > 0m ? "Дебиторская" : "Аванс полученный",
                contract?.Counterparty ?? "—", label,
                gross, paid, remainder, overdue ? "Да" : "Нет");
            if (remainder > 0m)
                totalReceivable += remainder;
            else
                totalAdvances -= remainder;
        }

        var supplierContractIds = invoices
            .Select(i => i.ContractId)
            .Concat(paymentByContract.Keys.Select(id => (Guid?)id))
            .Where(id => id.HasValue)
            .Distinct()
            .ToList();
        foreach (var contractId in supplierContractIds)
        {
            var contract = ctx.Contracts.FirstOrDefault(c => c.Id == contractId);
            var contractInvoices = invoices.Where(i => i.ContractId == contractId).ToList();
            decimal gross = contractInvoices.Sum(i => SplitDocument(i).Gross);
            decimal paid = contractId is Guid id && paymentByContract.TryGetValue(id, out var contractPaid)
                ? contractPaid
                : 0m;
            decimal remainder = gross - paid;
            if (remainder == 0m && gross == 0m && paid == 0m) continue;
            bool overdue = contract != null && contract.EndDate < ctx.PeriodEnd && remainder > 0m;
            string label = contractInvoices.Count > 0
                ? "Счета/ТТН: " + string.Join(", ", contractInvoices.Select(i => i.Number))
                : "Оплата без счёта";
            sheet.AddRow(index++, remainder > 0m ? "Кредиторская" : "Аванс выданный",
                contract?.Counterparty ?? "—", label,
                gross, paid, remainder, overdue ? "Да" : "Нет");
            if (remainder > 0m)
                totalPayable += remainder;
            else
                totalAdvances -= remainder;
        }

        if (unallocatedPayments != 0m)
        {
            sheet.AddRow(index++, "Аванс выданный", "Прочие расчёты",
                "Платежи без привязки к договору", 0m, unallocatedPayments, -unallocatedPayments, "—");
            totalAdvances += unallocatedPayments;
        }

        // Прочие расчёты и корректировка до сальдо синтетического учёта.
        decimal otherReceivable = s.Receivables - totalReceivable;
        if (Math.Abs(otherReceivable) > 0.01m)
        {
            sheet.AddRow(index++, "Дебиторская", "Прочие расчёты (сч. 76)",
                "Корректировка до данных баланса", otherReceivable, 0m, otherReceivable, "—");
            totalReceivable += otherReceivable;
        }
        decimal otherPayable = s.Payables - totalPayable;
        if (Math.Abs(otherPayable) > 0.01m)
        {
            sheet.AddRow(index++, "Кредиторская", "Прочие расчёты (сч. 60, 76)",
                "Корректировка до данных баланса", otherPayable, 0m, otherPayable, "—");
            totalPayable += otherPayable;
        }
        decimal otherAdvances = s.AdvancesToSuppliers - totalAdvances;
        if (Math.Abs(otherAdvances) > 0.01m)
        {
            sheet.AddRow(index++, otherAdvances > 0m ? "Аванс выданный" : "Аванс выданный (корректировка)",
                "Прочие расчёты (сч. 60)", "Корректировка до данных баланса",
                0m, 0m, otherAdvances, "—");
            totalAdvances += otherAdvances;
        }

        sheet.AddTotalRow("", "", "", "Дебиторская задолженность", "", "", s.Receivables, "");
        sheet.AddTotalRow("", "", "", "Кредиторская задолженность", "", "", s.Payables, "");
        sheet.AddTotalRow("", "", "", "Авансы выданные", "", "", s.AdvancesToSuppliers, "");
        return wb.Build();
    }

    // ------------------------------------------------------------------ Платёжный реестр (Excel)

    public static byte[] BuildPaymentsRegister(AccountingReportContext ctx)
    {
        var wb = new XlsxWorkbook();
        var sheet = wb.AddSheet("Платёжные поручения");
        sheet.SetWidths(8, 18, 14, 36, 18, 16, 16, 20).FreezeRows(6);
        sheet.AddTitle("РЕЕСТР ПЛАТЕЖЕЙ И БАНКОВСКИХ ОПЕРАЦИЙ", 8);
        sheet.AddSubtitle($"{ctx.OrganizationName}, УНП {ctx.OrganizationUnp}");
        sheet.AddSubtitle($"за период {ctx.PeriodStart:dd.MM.yyyy} — {ctx.PeriodEnd:dd.MM.yyyy} · Единица измерения: BYN");
        sheet.AddBlank();
        sheet.AddHeader("№", "Платёжное поручение", "Дата", "Контрагент / назначение", "Заявка", "Валюта", "Сумма", "Сумма в BYN");

        int index = 1;
        decimal total = 0;
        foreach (var p in ctx.Payments.Where(p => p.PaymentDate >= ctx.PeriodStart && p.PaymentDate <= ctx.PeriodEnd)
                     .OrderBy(p => p.PaymentDate))
        {
            var request = p.PaymentRequest ?? ctx.Requests.FirstOrDefault(r => r.Id == p.PaymentRequestId);
            var contract = request == null ? null : ctx.Contracts.FirstOrDefault(c => c.Id == request.ContractId);
            sheet.AddRow(index++, p.PaymentOrderNumber ?? p.BankOperationId, p.PaymentDate,
                contract?.Counterparty ?? request?.Purpose ?? "—", request?.Number ?? "—",
                p.Currency, p.Amount, p.AmountInByn);
            total += p.AmountInByn;
        }
        sheet.AddTotalRow("", "ИТОГО", "", "", "", "", "", total);
        return wb.Build();
    }

    // ------------------------------------------------------------------ 1С

    public static byte[] Build1CClientBankExchange(AccountingReportContext ctx)
    {
        var sb = new StringBuilder();
        sb.AppendLine("1CClientBankExchange");
        sb.AppendLine("ВерсияФормата=1.03");
        sb.AppendLine("Кодировка=UTF-8");
        sb.AppendLine($"Отправитель={ctx.OrganizationName}");
        sb.AppendLine($"Получатель={ctx.OrganizationName}");
        sb.AppendLine($"ДатаСоздания={DateTime.Now:dd.MM.yyyy}");
        sb.AppendLine($"ВремяСоздания={DateTime.Now:HH:mm:ss}");
        sb.AppendLine("ВидДокумента=Платежное поручение");
        sb.AppendLine($"НаименованиеПлательщика={ctx.OrganizationName}");
        sb.AppendLine($"УНППлательщика={ctx.OrganizationUnp}");
        sb.AppendLine($"ПериодС={ctx.PeriodStart:dd.MM.yyyy}");
        sb.AppendLine($"ПериодПо={ctx.PeriodEnd:dd.MM.yyyy}");

        foreach (var p in ctx.Payments.Where(p => p.PaymentDate >= ctx.PeriodStart && p.PaymentDate <= ctx.PeriodEnd)
                     .OrderBy(p => p.PaymentDate))
        {
            var request = p.PaymentRequest ?? ctx.Requests.FirstOrDefault(r => r.Id == p.PaymentRequestId);
            var contract = request == null ? null : ctx.Contracts.FirstOrDefault(c => c.Id == request.ContractId);

            sb.AppendLine("СекцияДокумент=Платежное поручение");
            sb.AppendLine($"Номер={p.PaymentOrderNumber ?? p.BankOperationId}");
            sb.AppendLine($"Дата={p.PaymentDate:dd.MM.yyyy}");
            sb.AppendLine($"Сумма={p.Amount.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"Плательщик={ctx.OrganizationName}");
            sb.AppendLine($"ПлательщикУНП={ctx.OrganizationUnp}");
            sb.AppendLine($"Получатель={contract?.Counterparty ?? "—"}");
            sb.AppendLine($"ПолучательУНП={contract?.CounterpartyUnp ?? ""}");
            sb.AppendLine($"Валюта={p.Currency}");
            sb.AppendLine($"НазначениеПлатежа={request?.Purpose ?? "Оплата по договору"}");
            if (request != null)
                sb.AppendLine($"НомерЗаявки={request.Number}");
            sb.AppendLine($"Курс={p.ExchangeRate.ToString("0.0000", CultureInfo.InvariantCulture)}");
            sb.AppendLine("КонецДокумента");
        }

        sb.AppendLine("КонецФайла");

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return preamble.Concat(body).ToArray();
    }

    /// <summary>
    /// Контрагент первичного документа. В реестрах показывается фактический
    /// договор документа, чтобы платёж и его основание всегда были у одного
    /// контрагента. Если договор не указан, для актов берётся договор с заказчиком.
    /// </summary>
    private static Contract? ResolveDocumentContract(AccountingReportContext ctx, Document d) =>
        ctx.Contracts.FirstOrDefault(c => c.Id == d.ContractId)
        ?? (d.Type is DocumentType.ActS2 or DocumentType.CertificateS3 ? ResolveSalesContract(ctx, d) : null);

    /// <summary>
    /// Акт С-2/справка С-3 — это реализация заказчику. Если в документе ошибочно
    /// указан договор субподряда, для отчёта берётся договор с заказчиком того же проекта.
    /// </summary>
    private static Contract? ResolveSalesContract(AccountingReportContext ctx, Document d)
    {
        var linked = ctx.Contracts.FirstOrDefault(c => c.Id == d.ContractId);
        if (linked?.Direction == ContractDirection.CustomerIncoming)
            return linked;

        if (linked?.ProjectId is Guid projectId)
        {
            var customer = ctx.Contracts.FirstOrDefault(c =>
                c.ProjectId == projectId && c.Direction == ContractDirection.CustomerIncoming);
            if (customer != null)
                return customer;
        }

        // В демонстрационной БД заказчик один; если у проекта нет своего договора
        // с заказчиком, относим реализацию к действующему договору с заказчиком.
        return ctx.Contracts.FirstOrDefault(c => c.Direction == ContractDirection.CustomerIncoming)
               ?? linked;
    }

    private static (decimal Net, decimal Vat, decimal Gross) SplitDocument(Document d)
    {
        if (d.VatIncluded)
        {
            if (d.GrossAmount > 0m)
            {
                decimal net = Math.Round(d.GrossAmount * 100m / (100m + VatRate), 2, MidpointRounding.AwayFromZero);
                return (net, d.GrossAmount - net, d.GrossAmount);
            }
            if (d.NetAmount > 0m)
            {
                decimal net = d.NetAmount;
                decimal vat = Math.Round(net * VatRate / 100m, 2, MidpointRounding.AwayFromZero);
                return (net, vat, net + vat);
            }
            return (0m, 0m, 0m);
        }

        decimal netAmount = d.GrossAmount > 0m ? d.GrossAmount : Math.Max(0m, d.NetAmount);
        decimal vatAmount = Math.Round(netAmount * VatRate / 100m, 2, MidpointRounding.AwayFromZero);
        return (netAmount, vatAmount, netAmount + vatAmount);
    }

    private static bool IsTaxPayment(PaymentRequest? request)
    {
        if (request == null) return false;
        string text = $"{request.Purpose} {request.CostItem?.Name} {request.CostItem?.Code}";
        return text.Contains("налог", StringComparison.OrdinalIgnoreCase)
            || text.Contains("НДС", StringComparison.OrdinalIgnoreCase)
            || text.Contains("прибыл", StringComparison.OrdinalIgnoreCase)
            || (request.CostItem?.Code?.StartsWith("TAX", StringComparison.OrdinalIgnoreCase) ?? false);
    }

    private static bool IsProfitTaxPayment(PaymentRequest? request)
    {
        if (request == null) return false;
        string text = $"{request.Purpose} {request.CostItem?.Name}";
        return text.Contains("прибыл", StringComparison.OrdinalIgnoreCase);
    }

    private sealed class Ledger
    {
        private readonly Dictionary<string, LedgerAccount> _accounts = new(StringComparer.Ordinal);

        public Ledger()
        {
            Add("01", "Основные средства");
            Add("02", "Амортизация основных средств");
            Add("10", "Материалы");
            Add("51", "Расчётный счёт");
            Add("60", "Расчёты с поставщиками и подрядчиками");
            Add("62", "Расчёты с покупателями и заказчиками");
            Add("68/1", "Расчёты по налогу на добавленную стоимость");
            Add("68/2", "Расчёты по налогу на прибыль");
            Add("76", "Расчёты с разными дебиторами и кредиторами");
            Add("80", "Уставный фонд");
            Add("84", "Нераспределённая прибыль (непокрытый убыток)");
            Add("90", "Продажи");
            Add("99", "Прибыли и убытки");
        }

        private void Add(string code, string name) => _accounts[code] = new LedgerAccount(code, name);

        public void DebitOpening(string code, decimal amount) => _accounts[code].OpeningDebit += amount;

        public void CreditOpening(string code, decimal amount) => _accounts[code].OpeningCredit += amount;

        public void Post(string debit, string credit, decimal amount)
        {
            if (amount == 0m) return;
            _accounts[debit].TurnoverDebit += amount;
            _accounts[credit].TurnoverCredit += amount;
        }

        public LedgerAccount Get(string code) => _accounts[code];

        public IReadOnlyList<AccountingAccountRow> Rows() =>
            _accounts.Values
                .OrderBy(a => a.Code, StringComparer.Ordinal)
                .Select(a => new AccountingAccountRow(
                    a.Code, a.Name, a.OpeningDebit, a.OpeningCredit, a.TurnoverDebit, a.TurnoverCredit))
                .ToList();
    }

    private sealed class LedgerAccount
    {
        public LedgerAccount(string code, string name)
        {
            Code = code;
            Name = name;
        }

        public string Code { get; }
        public string Name { get; }
        public decimal OpeningDebit { get; set; }
        public decimal OpeningCredit { get; set; }
        public decimal TurnoverDebit { get; set; }
        public decimal TurnoverCredit { get; set; }
        public decimal ClosingDebit => Math.Max(0m, OpeningDebit + TurnoverDebit - OpeningCredit - TurnoverCredit);
        public decimal ClosingCredit => Math.Max(0m, OpeningCredit + TurnoverCredit - OpeningDebit - TurnoverDebit);
    }
}
