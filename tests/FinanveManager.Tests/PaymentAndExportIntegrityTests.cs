using System.IO.Compression;
using System.Text;
using FinanveManager.Data.Models;
using FinanveManager.Data.Persistence;
using FinanveManager.Data.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinanveManager.Tests;

public class PaymentAndExportIntegrityTests
{
    private static PaymentRequest ApprovedRequest(string number) => new()
    {
        ProjectId = SeedIds.Project1,
        ConstructionObjectId = SeedIds.Obj1,
        ContractId = SeedIds.ContractMat,
        CostItemId = SeedIds.ItemMat,
        AuthorUserId = SeedIds.UserPm,
        Number = number,
        Amount = 100m,
        ActAmount = 100m,
        PayableAmount = 100m,
        Currency = "BYN",
        ExchangeRate = 1m,
        AmountInByn = 100m,
        Type = RequestType.CurrentPayment,
        Status = RequestStatus.Approved,
        PlannedPaymentDate = DateTime.Today,
        Purpose = "Тестовая оплата"
    };

    [Fact]
    public async Task ExecutePayment_GeneratesUniqueNumberAndBasisDocument()
    {
        var factory = AppDatabaseFactory.CreateInMemoryForTests($"PaymentIntegrity_{Guid.NewGuid():N}");
        await factory.InitializeAsync();
        using var scope = factory.CreateScope();

        var first = ApprovedRequest("ЗП-TEST-0001");
        var second = ApprovedRequest("ЗП-TEST-0002");
        await scope.Db.PaymentRequests.AddRangeAsync(first, second);
        await scope.Db.SaveChangesAsync();

        var payment = await scope.Requests.ExecuteAsync(
            first.Id, null, Array.Empty<byte>(), SeedIds.UserAcc, "accountant");

        Assert.Matches(@"^ПП-\d{8}-\d{4}$", payment.PaymentOrderNumber);
        Assert.True(await scope.Db.Documents.AnyAsync(d => d.PaymentRequestId == first.Id && !d.IsDeleted));

        // Повтор номера платёжного поручения запрещён.
        await Assert.ThrowsAsync<DomainException>(() => scope.Requests.ExecuteAsync(
            second.Id, payment.PaymentOrderNumber, Array.Empty<byte>(), SeedIds.UserAcc, "accountant"));

        // Пустое поле — следующий свободный номер, отличный от уже выданного.
        var next = await scope.Requests.ExecuteAsync(
            second.Id, null, Array.Empty<byte>(), SeedIds.UserAcc, "accountant");
        Assert.NotEqual(payment.PaymentOrderNumber, next.PaymentOrderNumber);
        Assert.Matches(@"^ПП-\d{8}-\d{4}$", next.PaymentOrderNumber);
    }

    [Fact]
    public void Xlsx_FirstSheetIsHiddenCleanDataTable()
    {
        var wb = new XlsxWorkbook();
        var sheet = wb.AddSheet("Форма 1");
        sheet.SetWidths(10, 20).FreezeRows(3);
        sheet.AddTitle("ЗАГОЛОВОК ОТЧЁТА", 2);
        sheet.AddSubtitle("подзаголовок");
        sheet.AddBlank();
        sheet.AddHeader("Код", "Дата");
        sheet.AddRow(1, new DateTime(2026, 11, 10));
        sheet.AddTotalRow("", "ИТОГО");

        byte[] bytes = wb.Build();
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);

        string workbook = ReadEntry(zip, "xl/workbook.xml");
        string data = ReadEntry(zip, "xl/worksheets/sheet1.xml");
        string pretty = ReadEntry(zip, "xl/worksheets/sheet2.xml");

        Assert.Contains("activeTab=\"1\"", workbook);
        Assert.Contains("state=\"hidden\"", workbook);

        // Первый (скрытый) лист — чистая таблица: шапка в первой строке,
        // без заголовка отчёта, подписей и итоговых строк.
        Assert.DoesNotContain("ЗАГОЛОВОК", data);
        Assert.DoesNotContain("ИТОГО", data);
        Assert.Contains("Код", data);
        Assert.Contains("Дата", data);
        Assert.Contains("10.11.2026", data);
        Assert.DoesNotContain("00:00:00", data);

        // Оформленный лист сохраняет заголовок и итог.
        Assert.Contains("ЗАГОЛОВОК ОТЧЁТА", pretty);
        Assert.Contains("ИТОГО", pretty);
    }

    [Fact]
    public void Xlsx_PaymentsRegister_IsWritableForExternalCheck()
    {
        var supplier = new Contract
        {
            Id = Guid.NewGuid(),
            Number = "П-2026/14",
            Counterparty = "ОАО «Белорусский цементный завод»",
            Direction = ContractDirection.SupplierSubcontractorOutgoing
        };
        var request = new PaymentRequest
        {
            Id = Guid.NewGuid(),
            ContractId = supplier.Id,
            Number = "ЗП-1",
            Purpose = "Оплата поставки"
        };
        var payment = new Payment
        {
            PaymentRequestId = request.Id,
            PaymentOrderNumber = "ПП-20261110-0001",
            PaymentDate = new DateTime(2026, 11, 10),
            Amount = 833.33m,
            AmountInByn = 833.33m,
            Currency = "BYN"
        };

        var ctx = new AccountingReportContext
        {
            PeriodStart = new DateTime(2026, 1, 1),
            PeriodEnd = new DateTime(2026, 12, 31),
            Contracts = [supplier],
            Requests = [request],
            Payments = [payment]
        };

        string path = Path.Combine(Path.GetTempPath(), "finanve-payments-check.xlsx");
        File.WriteAllBytes(path, AccountingReports.BuildPaymentsRegister(ctx));
        Assert.True(File.Exists(path));
    }

    private static string ReadEntry(ZipArchive zip, string path)
    {
        using var reader = new StreamReader(zip.GetEntry(path)!.Open(), Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
