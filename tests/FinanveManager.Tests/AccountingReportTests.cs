using FinanveManager.Data.Models;
using FinanveManager.Data.Services;
using Xunit;

namespace FinanveManager.Tests;

public class AccountingReportTests
{
    private static AccountingReportContext CreateContext()
    {
        var periodStart = new DateTime(2026, 1, 1);
        var periodEnd = new DateTime(2026, 12, 31);
        var customerId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();
        var requestId = Guid.NewGuid();

        var customer = new Contract
        {
            Id = customerId,
            Number = "ГП-2026/01",
            Counterparty = "УКС Мингорисполкома",
            Direction = ContractDirection.CustomerIncoming,
            TotalAmount = 14_500m,
            StartDate = new DateTime(2026, 1, 10),
            EndDate = new DateTime(2026, 12, 31)
        };
        var supplier = new Contract
        {
            Id = supplierId,
            Number = "П-2026/14",
            Counterparty = "ОАО «Белорусский цементный завод»",
            Direction = ContractDirection.SupplierSubcontractorOutgoing,
            TotalAmount = 9_500m,
            StartDate = new DateTime(2026, 1, 20),
            EndDate = new DateTime(2026, 12, 31)
        };

        var documents = new List<Document>
        {
            new()
            {
                Type = DocumentType.ActS2, Number = "С2-1", Date = new DateTime(2026, 11, 7),
                ContractId = customerId, GrossAmount = 1_200m, NetAmount = 1_000m, VatIncluded = true
            },
            // Намеренно противоречивый реквизит: 282,50 вместо 291,67.
            // Отчёт должен пересчитать базу от суммы с НДС: 350 / 1,2 = 291,67.
            new()
            {
                Type = DocumentType.ActS2, Number = "С2-2", Date = new DateTime(2026, 11, 8),
                ContractId = customerId, GrossAmount = 350m, NetAmount = 282.50m, VatIncluded = true
            },
            new()
            {
                Type = DocumentType.Invoice, Number = "ТТН-412", Date = new DateTime(2026, 11, 9),
                ContractId = supplierId, GrossAmount = 1_000m, NetAmount = 833.33m, VatIncluded = true
            }
        };

        var requests = new List<PaymentRequest>
        {
            new()
            {
                Id = requestId,
                ContractId = supplierId,
                Number = "ЗП-1",
                PayableAmount = 2_020m,
                AmountInByn = 2_020m,
                Status = RequestStatus.Executed,
                Purpose = "Оплата поставщику",
                CostItem = new CostItem { Code = "ST-01", Name = "Строительные материалы" }
            }
        };

        var payments = new List<Payment>
        {
            new()
            {
                PaymentRequestId = requestId,
                BankOperationId = "ПП-1",
                PaymentDate = new DateTime(2026, 11, 10),
                Amount = 2_020m,
                AmountInByn = 2_020m
            }
        };

        return new AccountingReportContext
        {
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            Projects = [new Project { Code = "PRJ-1", Name = "Тестовый проект", InitialCash = 3_200m }],
            Contracts = [customer, supplier],
            Requests = requests,
            Payments = payments,
            Documents = documents,
            MaterialRequests =
            [
                new MaterialRequest
                {
                    Number = "МЗ-1",
                    MaterialName = "Плиты",
                    Status = MaterialRequestStatus.Ordered,
                    AgreedTotal = 500m
                }
            ]
        };
    }

    [Fact]
    public void Summary_AllReportsReconcile()
    {
        var summary = AccountingReports.BuildSummary(CreateContext());

        Assert.Empty(summary.ReconciliationErrors);
        Assert.Equal(summary.OpeningAssets, summary.OpeningLiabilities);
        Assert.Equal(summary.Assets, summary.Liabilities);
        Assert.Equal(summary.NetProfit, summary.RetainedEarnings - summary.OpeningRetainedEarnings);
        Assert.Equal(0m, summary.CashInflow);
        Assert.Equal(2_020m, summary.CashOutflow);
        Assert.Equal(1_180m, summary.ClosingCashBalance);
        Assert.Equal(0m, summary.Payables);
        Assert.Equal(1_020m, summary.AdvancesToSuppliers);
    }

    [Fact]
    public void Summary_IncludesFixedAssetsAndSplitTaxAccounts()
    {
        var summary = AccountingReports.BuildSummary(CreateContext());

        Assert.Contains(summary.Accounts, a => a.Account == "01");
        Assert.Contains(summary.Accounts, a => a.Account == "02");
        Assert.Contains(summary.Accounts, a => a.Account == "68/1");
        Assert.Contains(summary.Accounts, a => a.Account == "68/2");

        Assert.Equal(summary.Accounts.Sum(a => a.OpeningDebit), summary.Accounts.Sum(a => a.OpeningCredit));
        Assert.Equal(summary.Accounts.Sum(a => a.TurnoverDebit), summary.Accounts.Sum(a => a.TurnoverCredit));
        Assert.Equal(summary.Accounts.Sum(a => a.ClosingDebit), summary.Accounts.Sum(a => a.ClosingCredit));
    }

    [Fact]
    public void Summary_VatIsCalculatedFromGrossAmount()
    {
        var summary = AccountingReports.BuildSummary(CreateContext());

        // 1 200 / 1,2 = 1 000,00; 350 / 1,2 = 291,67 (а не 282,50).
        Assert.Equal(1_291.67m, summary.Revenue);
        Assert.Equal(258.33m, summary.RevenueVat);
        Assert.Equal(1_550m, summary.RevenueGross);

        // Себестоимость — сумма без НДС по счёту/ТТН, а не 1 000 с НДС.
        Assert.Equal(833.33m, summary.CostOfSales);
        Assert.Equal(166.67m, summary.CostVat);
    }

    [Fact]
    public void Summary_ReceivablesAreBackedByActsNotContractTotals()
    {
        var summary = AccountingReports.BuildSummary(CreateContext());

        // Договор с заказчиком на 14 500 не должен превращаться в дебиторку:
        // подтверждено только 1 550 актами С-2.
        Assert.Equal(1_550m, summary.Receivables);
        Assert.NotEqual(14_500m, summary.Receivables);
    }

    [Fact]
    public void ClaimsScenario_ReportsMatchChecklistNumbers()
    {
        var ctx = CreateContext();
        var customerId = ctx.Contracts.First(c => c.Direction == ContractDirection.CustomerIncoming).Id;
        decimal[] actAmounts = [1_500m, 1_200m, 320m, 320m, 320m, 350m];
        var documents = actAmounts
            .Select((amount, i) => new Document
            {
                Type = DocumentType.ActS2,
                Number = $"С2-{i + 1}",
                Date = new DateTime(2026, 11, 7 + i),
                ContractId = customerId,
                GrossAmount = amount,
                VatIncluded = true
            })
            .Concat(ctx.Documents.Where(d => d.Type == DocumentType.Invoice))
            .ToList();

        var scenario = new AccountingReportContext
        {
            PeriodStart = ctx.PeriodStart,
            PeriodEnd = ctx.PeriodEnd,
            Projects = ctx.Projects,
            Contracts = ctx.Contracts,
            Requests = ctx.Requests,
            Payments = ctx.Payments,
            Documents = documents,
            MaterialRequests = []
        };

        var summary = AccountingReports.BuildSummary(scenario);

        Assert.Empty(summary.ReconciliationErrors);
        Assert.Equal(4_010m, summary.RevenueGross);
        Assert.Equal(3_341.68m, summary.Revenue);
        Assert.Equal(668.32m, summary.RevenueVat);
        Assert.Equal(833.33m, summary.CostOfSales);
        Assert.Equal(2_508.35m, summary.ProfitBeforeTax);
        Assert.Equal(501.67m, summary.ProfitTax);
        Assert.Equal(2_006.68m, summary.NetProfit);
        Assert.Equal(4_010m, summary.Receivables);
        Assert.Equal(1_003.32m, summary.TaxesPayable);
        Assert.Equal(1_180m, summary.ClosingCashBalance);
        Assert.Equal(2_006.68m, summary.RetainedEarnings - summary.OpeningRetainedEarnings);
    }

    [Fact]
    public void Summary_Account90TurnoverEqualsRevenueNotRevenuePlusCost()
    {
        var summary = AccountingReports.BuildSummary(CreateContext());
        var account90 = summary.Accounts.Single(a => a.Account == "90");

        // Оборот 90 не должен складываться из выручки и себестоимости:
        // закрытие счёта выполняется одной суммой финансового результата.
        Assert.Equal(summary.Revenue, account90.TurnoverDebit);
        Assert.Equal(summary.Revenue, account90.TurnoverCredit);
        Assert.Equal(0m, account90.ClosingDebit);
        Assert.Equal(0m, account90.ClosingCredit);

        // Поступление материалов проходит через счёт 10, а не напрямую 90/60.
        var account10 = summary.Accounts.Single(a => a.Account == "10");
        Assert.Equal(summary.CostOfSales, account10.TurnoverDebit);
        Assert.Equal(summary.CostOfSales, account10.TurnoverCredit);
        Assert.Equal(summary.OpeningInventory, account10.ClosingDebit);
    }

    [Fact]
    public void AllReportBuilders_ProduceNonEmptyXlsx()
    {
        var ctx = CreateContext();

        Assert.NotEmpty(AccountingReports.BuildBalanceSheet(ctx));
        Assert.NotEmpty(AccountingReports.BuildProfitAndLoss(ctx));
        Assert.NotEmpty(AccountingReports.BuildVatRegister(ctx));
        Assert.NotEmpty(AccountingReports.BuildPrimaryDocumentsRegister(ctx));
        Assert.NotEmpty(AccountingReports.BuildReceivablesPayables(ctx));
        Assert.NotEmpty(AccountingReports.BuildPaymentsRegister(ctx));
        Assert.NotEmpty(AccountingReports.Build1CClientBankExchange(ctx));
    }
}
