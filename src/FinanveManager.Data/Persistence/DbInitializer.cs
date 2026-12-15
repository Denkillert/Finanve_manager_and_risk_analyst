using FinanveManager.Data.Models;
using FinanveManager.Data.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FinanveManager.Data.Persistence;

public static class SeedIds
{
    public static readonly Guid Org = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid Portfolio = Guid.Parse("20000000-0000-0000-0000-000000000001");
    public static readonly Guid Project1 = Guid.Parse("30000000-0000-0000-0000-000000000001");
    public static readonly Guid Project2 = Guid.Parse("30000000-0000-0000-0000-000000000002");

    public static readonly Guid Obj1 = Guid.Parse("40000000-0000-0000-0000-000000000001");
    public static readonly Guid Obj2 = Guid.Parse("40000000-0000-0000-0000-000000000002");
    public static readonly Guid Obj3 = Guid.Parse("40000000-0000-0000-0000-000000000003");

    public static readonly Guid ItemMat = Guid.Parse("50000000-0000-0000-0000-000000000001");
    public static readonly Guid ItemSub = Guid.Parse("50000000-0000-0000-0000-000000000002");
    public static readonly Guid ItemEq = Guid.Parse("50000000-0000-0000-0000-000000000003");
    public static readonly Guid ItemOvr = Guid.Parse("50000000-0000-0000-0000-000000000004");

    public static readonly Guid RoleCeo = Guid.Parse("60000000-0000-0000-0000-000000000001");
    public static readonly Guid RoleFin = Guid.Parse("60000000-0000-0000-0000-000000000002");
    public static readonly Guid RoleAcc = Guid.Parse("60000000-0000-0000-0000-000000000003");
    public static readonly Guid RoleProc = Guid.Parse("60000000-0000-0000-0000-000000000004");
    public static readonly Guid RolePm = Guid.Parse("60000000-0000-0000-0000-000000000005");
    public static readonly Guid RoleRisk = Guid.Parse("60000000-0000-0000-0000-000000000006");
    public static readonly Guid RoleAdmin = Guid.Parse("60000000-0000-0000-0000-000000000007");

    public static readonly Guid UserCeo = Guid.Parse("70000000-0000-0000-0000-000000000001");
    public static readonly Guid UserFin = Guid.Parse("70000000-0000-0000-0000-000000000002");
    public static readonly Guid UserAcc = Guid.Parse("70000000-0000-0000-0000-000000000003");
    public static readonly Guid UserProc = Guid.Parse("70000000-0000-0000-0000-000000000004");
    public static readonly Guid UserPm = Guid.Parse("70000000-0000-0000-0000-000000000005");
    public static readonly Guid UserRisk = Guid.Parse("70000000-0000-0000-0000-000000000006");
    public static readonly Guid UserAdmin = Guid.Parse("70000000-0000-0000-0000-000000000007");

    public static readonly Guid Bv1 = Guid.Parse("80000000-0000-0000-0000-000000000001");
    public static readonly Guid Bv2 = Guid.Parse("80000000-0000-0000-0000-000000000002");

    public static readonly Guid ContractCust = Guid.Parse("90000000-0000-0000-0000-000000000001");
    public static readonly Guid ContractMat = Guid.Parse("90000000-0000-0000-0000-000000000002");
    public static readonly Guid ContractSub = Guid.Parse("90000000-0000-0000-0000-000000000003");
    public static readonly Guid ContractDdu = Guid.Parse("90000000-0000-0000-0000-000000000004");

    public const string DefaultDemoPasswordHash = "U3Ryb3lGaW5TYWx0MjAyNg==.j9j+cxMYYr7AsTJ0SDooo1GJTTO4HPopAMoVN81VpFw=";
}

public record DatabaseEnsureResult(
    bool DatabaseCreatedEmpty,
    bool HasUsers,
    string ServerName,
    string DatabaseName);

public sealed class AppDatabaseFactory
{
    public bool UsesSqlServer { get; }
    public string ConnectionString { get; }
    public string ProviderLabel => UsesSqlServer ? "MS SQL Server" : "InMemory (Только модульные тесты)";
    public DatabaseEnsureResult? LastEnsureResult { get; private set; }
    private readonly DbContextOptions<AppDbContext> _options;

    /// <summary>
    /// Основной конструктор для работы с реальным MS SQL Server.
    /// Не выполняет тихого переключения на локальную InMemory-БД: при ошибке подключения выбрасывает исключение.
    /// </summary>
    public AppDatabaseFactory(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Строка подключения к MS SQL Server не задана (ConnectionStrings:DefaultConnection пуста).");

        UsesSqlServer = true;
        ConnectionString = connectionString;
        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;
    }

    private AppDatabaseFactory(DbContextOptions<AppDbContext> testOptions, string label)
    {
        UsesSqlServer = false;
        ConnectionString = label;
        _options = testOptions;
    }

    /// <summary>
    /// Изолированная фабрика InMemory исключительно для модульных тестов (xUnit).
    /// </summary>
    public static AppDatabaseFactory CreateInMemoryForTests(string inMemoryName)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(inMemoryName)
            .Options;
        return new AppDatabaseFactory(opts, inMemoryName);
    }

    public AppDbContext CreateContext() => new(_options);

    /// <summary>
    /// Проверяет подключение к MS SQL Server (выбрасывает ошибку при недоступности).
    /// Если база данных ещё не существует, создаёт её пустой (схемы, таблицы и представление без демо-данных).
    /// </summary>
    public async Task<DatabaseEnsureResult> InitializeAsync(CancellationToken ct = default)
    {
        if (!UsesSqlServer)
        {
            await using var memDb = CreateContext();
            await DbInitializer.SeedIfEmptyAsync(memDb, ct);
            LastEnsureResult = new DatabaseEnsureResult(false, await memDb.Users.AnyAsync(ct), "InMemory", ConnectionString);
            return LastEnsureResult;
        }

        LastEnsureResult = await DbInitializer.EnsureSqlServerDatabaseAsync(ConnectionString, ct);
        return LastEnsureResult;
    }
}

public static class DbInitializer
{
    /// <summary>
    /// Проверяет доступность сервера MS SQL Server и наличие целевой БД.
    /// 1) Если подключение к серверу невозможно — выбрасывает InvalidOperationException.
    /// 2) Если целевая БД отсутствует (или пуста без таблиц) — создаёт её пустой (без начальных данных).
    /// </summary>
    public static async Task<DatabaseEnsureResult> EnsureSqlServerDatabaseAsync(
        string? connectionString, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Строка подключения к MS SQL Server не задана (DefaultConnection пуста).");

        SqlConnectionStringBuilder targetBuilder;
        try
        {
            targetBuilder = new SqlConnectionStringBuilder(connectionString);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Некорректная строка подключения к MS SQL Server: {ex.Message}", ex);
        }

        string databaseName = targetBuilder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
            throw new InvalidOperationException(
                "В строке подключения к MS SQL Server не указано имя базы данных (Database / Initial Catalog).");

        var masterBuilder = new SqlConnectionStringBuilder(targetBuilder.ConnectionString)
        {
            InitialCatalog = "master",
            ConnectTimeout = targetBuilder.ConnectTimeout > 0 ? Math.Min(targetBuilder.ConnectTimeout, 10) : 5
        };

        bool databaseExists;
        try
        {
            await using var masterConn = new SqlConnection(masterBuilder.ConnectionString);
            await masterConn.OpenAsync(ct);

            await using var cmd = masterConn.CreateCommand();
            cmd.CommandText = "SELECT DB_ID(@dbName)";
            cmd.Parameters.AddWithValue("@dbName", databaseName);
            var dbId = await cmd.ExecuteScalarAsync(ct);
            databaseExists = dbId != null && dbId != DBNull.Value;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Нет подключения к серверу MS SQL Server ({targetBuilder.DataSource}, БД «{databaseName}»): {ex.Message}\n" +
                "Проверьте, что служба MS SQL Server запущена и строка DefaultConnection в appsettings.json указана верно.",
                ex);
        }

        var appOpts = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(targetBuilder.ConnectionString)
            .Options;

        bool createdEmpty;
        try
        {
            if (databaseExists)
            {
                await CleanupIncompleteEmptyDatabaseIfNeededAsync(masterBuilder.ConnectionString, targetBuilder.ConnectionString, databaseName, ct);
            }

            await using var db = new AppDbContext(appOpts);
            createdEmpty = await db.Database.EnsureCreatedAsync(ct);
            await EnsureSqlViewsAsync(db, ct);

            bool hasUsers = await db.Users.AnyAsync(ct);
            return new DatabaseEnsureResult(createdEmpty, hasUsers, targetBuilder.DataSource, databaseName);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Не удалось проверить или создать пустую базу данных «{databaseName}» на сервере {targetBuilder.DataSource}: {ex.Message}",
                ex);
        }
    }

    private static async Task CleanupIncompleteEmptyDatabaseIfNeededAsync(
        string masterConnStr, string targetConnStr, string databaseName, CancellationToken ct)
    {
        bool isIncomplete;
        bool hasRows;

        var inspectBuilder = new SqlConnectionStringBuilder(targetConnStr) { Pooling = false };
        await using (var targetConn = new SqlConnection(inspectBuilder.ConnectionString))
        {
            await targetConn.OpenAsync(ct);
            await using var inspectCmd = targetConn.CreateCommand();
            inspectCmd.CommandText = """
                SELECT
                    (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0) AS TableCount,
                    CASE WHEN OBJECT_ID(N'security.Users', N'U') IS NOT NULL
                          AND OBJECT_ID(N'finance.BudgetLimits', N'U') IS NOT NULL
                          AND OBJECT_ID(N'risk.Risks', N'U') IS NOT NULL
                         THEN 1 ELSE 0 END AS HasCoreTables,
                    CASE WHEN EXISTS (
                        SELECT 1
                        FROM sys.partitions p
                        JOIN sys.tables t ON p.object_id = t.object_id
                        WHERE t.is_ms_shipped = 0 AND p.index_id IN (0, 1) AND p.rows > 0
                    ) THEN 1 ELSE 0 END AS HasRows
                """;
            await using var reader = await inspectCmd.ExecuteReaderAsync(ct);
            await reader.ReadAsync(ct);
            int tableCount = reader.GetInt32(0);
            bool hasCoreTables = reader.GetInt32(1) == 1;
            hasRows = reader.GetInt32(2) == 1;
            isIncomplete = tableCount > 0 && !hasCoreTables;
        }

        if (!isIncomplete)
            return;

        if (hasRows)
            throw new InvalidOperationException(
                $"База данных «{databaseName}» содержит неполный набор таблиц и непустые данные. Проверьте схему в SSMS.");

        // Если предыдущая попытка создания пустой БД оборвалась на середине DDL, безопасно пересоздаём пустую БД
        string escapedName = databaseName.Replace("]", "]]");
        var cleanMasterBuilder = new SqlConnectionStringBuilder(masterConnStr) { Pooling = false };
        await using (var masterConn = new SqlConnection(cleanMasterBuilder.ConnectionString))
        {
            await masterConn.OpenAsync(ct);
            await using var dropCmd = masterConn.CreateCommand();
            dropCmd.CommandText = $"""
                IF DB_ID(@dbName) IS NOT NULL
                BEGIN
                    ALTER DATABASE [{escapedName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{escapedName}];
                END
                """;
            dropCmd.Parameters.AddWithValue("@dbName", databaseName);
            await dropCmd.ExecuteNonQueryAsync(ct);
        }
        SqlConnection.ClearAllPools();
    }

    private static List<Supplier> BuildDemoSuppliers() => new()
    {
        new()
        {
            Id = Guid.Parse("98000000-0000-0000-0000-000000000001"),
            Name = "ОАО «Белорусский цементный завод»",
            Unp = "700012345",
            ContactPerson = "Ковалёв Пётр Иванович",
            Phone = "+375 (17) 270-00-00",
            Email = "sales@bcz.by",
            Notes = "Отсрочка 30 дней, доставка на объект включена",
            Offers =
            {
                new() { Id = Guid.Parse("98100000-0000-0000-0000-000000000001"), SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000001"), MaterialName = "Плиты перекрытия ПК 60-15-8", Unit = "шт.", UnitPrice = 1820m, DeliveryDays = 5, Notes = "Серия 1.141-1, бетон B25" },
                new() { Id = Guid.Parse("98100000-0000-0000-0000-000000000002"), SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000001"), MaterialName = "Цемент ПЦ 500-Д0", Unit = "т", UnitPrice = 470m, DeliveryDays = 3, Notes = "Навал, самовывоз или доставка" },
                new() { Id = Guid.Parse("98100000-0000-0000-0000-000000000003"), SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000001"), MaterialName = "Бетон товарный B25", Unit = "м³", UnitPrice = 165m, DeliveryDays = 2, Notes = "Бетононасос по согласованию" }
            }
        },
        new()
        {
            Id = Guid.Parse("98000000-0000-0000-0000-000000000002"),
            Name = "ООО «БелСтройПоставка»",
            Unp = "192345678",
            ContactPerson = "Сидорова Анна Викторовна",
            Phone = "+375 (29) 555-12-34",
            Email = "zakaz@belstroy.by",
            Notes = "Гибкие сроки поставки, скидка от объёма",
            Offers =
            {
                new() { Id = Guid.Parse("98100000-0000-0000-0000-000000000004"), SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000002"), MaterialName = "Плиты перекрытия ПК 60-15-8", Unit = "шт.", UnitPrice = 1790m, DeliveryDays = 7, Notes = "Сертификат СТБ, доставка манипулятором" },
                new() { Id = Guid.Parse("98100000-0000-0000-0000-000000000005"), SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000002"), MaterialName = "Арматура А500С Ø12 мм", Unit = "т", UnitPrice = 2890m, DeliveryDays = 4, Notes = "ГОСТ 5781-82, сертификат" },
                new() { Id = Guid.Parse("98100000-0000-0000-0000-000000000006"), SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000002"), MaterialName = "Керамическая плитка 600×600", Unit = "м²", UnitPrice = 31.5m, DeliveryDays = 10, Notes = "PEI IV, морозостойкость F100" }
            }
        },
        new()
        {
            Id = Guid.Parse("98000000-0000-0000-0000-000000000003"),
            Name = "ООО «СтройМеталлТорг»",
            Unp = "191876543",
            ContactPerson = "Мельник Сергей Олегович",
            Phone = "+375 (33) 700-45-67",
            Email = "info@smt.by",
            Notes = "Металлопрокат и ЖБИ, отсрочка 14 дней",
            Offers =
            {
                new() { Id = Guid.Parse("98100000-0000-0000-0000-000000000007"), SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000003"), MaterialName = "Арматура А500С Ø12 мм", Unit = "т", UnitPrice = 2950m, DeliveryDays = 3, Notes = "Самовывоз со склада" },
                new() { Id = Guid.Parse("98100000-0000-0000-0000-000000000008"), SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000003"), MaterialName = "Цемент ПЦ 500-Д0", Unit = "т", UnitPrice = 495m, DeliveryDays = 6, Notes = "Мешки 50 кг" },
                new() { Id = Guid.Parse("98100000-0000-0000-0000-000000000009"), SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000003"), MaterialName = "Плиты перекрытия ПК 60-15-8", Unit = "шт.", UnitPrice = 1850m, DeliveryDays = 9, Notes = "Под заказ" }
            }
        }
    };

    private static async Task EnsureSupplierDemoDataAsync(AppDbContext db, CancellationToken ct)
    {
        if (!await db.Users.AnyAsync(ct))
            return;

        foreach (var seed in BuildDemoSuppliers())
        {
            var supplier = await db.Suppliers
                .Include(s => s.Offers)
                .FirstOrDefaultAsync(s => s.Name == seed.Name, ct);

            if (supplier == null)
            {
                await db.Suppliers.AddAsync(seed, ct);
                continue;
            }

            foreach (var offer in seed.Offers)
            {
                if (supplier.Offers.Any(o => !o.IsDeleted && o.MaterialName == offer.MaterialName && o.Unit == offer.Unit))
                    continue;

                offer.SupplierId = supplier.Id;
                await db.SupplierOffers.AddAsync(offer, ct);
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureMaterialRequestDemoDataAsync(AppDbContext db, CancellationToken ct)
    {
        // На чистой базе демо-данные загружает SeedIfEmptyAsync; здесь — только апгрейд существующей БД.
        if (!await db.Users.AnyAsync(ct))
            return;
        if (await db.MaterialRequests.AnyAsync(ct))
            return;
        if (!await db.Projects.AnyAsync(p => p.Id == SeedIds.Project1, ct))
            return;

        var baseDate = new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc);
        await db.MaterialRequests.AddRangeAsync(new List<MaterialRequest>
        {
            new()
            {
                Id = Guid.Parse("97000000-0000-0000-0000-000000000001"),
                ProjectId = SeedIds.Project1, ConstructionObjectId = SeedIds.Obj1, AuthorUserId = SeedIds.UserPm,
                CostItemId = SeedIds.ItemMat, ContractId = SeedIds.ContractMat,
                SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000001"),
                SupplierOfferId = Guid.Parse("98100000-0000-0000-0000-000000000001"),
                Number = "МЗ-20261105-0001", MaterialName = "Плиты перекрытия ПК 60-15-8",
                Unit = "шт.", Quantity = 24m, EstimatedUnitPrice = 0m, EstimatedTotal = 0m,
                RequiredDate = new DateTime(2026, 11, 14), Purpose = "Монтаж перекрытий 4–6 этажей",
                SpecificationNotes = "Серия 1.141-1, бетон B25, сертификат соответствия СТБ",
                Status = MaterialRequestStatus.Ordered, SupplierName = "ОАО «Белорусский цементный завод»",
                AgreedUnitPrice = 1820m, AgreedTotal = 43680m,
                SupplyComment = "Договор поставки П-2026/14, доставка на объект включена",
                SubmittedAt = baseDate, ApprovedAt = baseDate, OrderedAt = baseDate,
                CreatedAt = baseDate, UpdatedAt = baseDate
            },
            new()
            {
                Id = Guid.Parse("97000000-0000-0000-0000-000000000002"),
                ProjectId = SeedIds.Project1, ConstructionObjectId = SeedIds.Obj2, AuthorUserId = SeedIds.UserPm,
                CostItemId = SeedIds.ItemMat,
                Number = "МЗ-20261109-0002", MaterialName = "Арматура А500С Ø12 мм",
                Unit = "т", Quantity = 12.5m, EstimatedUnitPrice = 0m, EstimatedTotal = 0m,
                RequiredDate = new DateTime(2026, 11, 18), Purpose = "Армирование монолитных участков",
                Status = MaterialRequestStatus.Submitted, SubmittedAt = baseDate,
                CreatedAt = baseDate, UpdatedAt = baseDate
            },
            new()
            {
                Id = Guid.Parse("97000000-0000-0000-0000-000000000003"),
                ProjectId = SeedIds.Project1, ConstructionObjectId = SeedIds.Obj1, AuthorUserId = SeedIds.UserPm,
                CostItemId = SeedIds.ItemMat,
                Number = "МЗ-20261110-0003", MaterialName = "Цемент ПЦ 500-Д0",
                Unit = "т", Quantity = 8m, EstimatedUnitPrice = 0m, EstimatedTotal = 0m,
                RequiredDate = new DateTime(2026, 11, 21), Purpose = "Кладка внутренних перегородок",
                Status = MaterialRequestStatus.Rejected, SupplyComment = "Уточните марку цемента и условия хранения на объекте",
                SubmittedAt = baseDate, RejectedAt = baseDate,
                CreatedAt = baseDate, UpdatedAt = baseDate
            }
        }, ct);

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Исправляет исторические нарушения целостности платёжных данных:
    /// дубли номеров платёжных поручений и платежи без первичного документа.
    /// Выполняется при запуске на уже существующей базе.
    /// </summary>
    private static async Task EnsurePaymentIntegrityAsync(AppDbContext db, CancellationToken ct)
    {
        if (!await db.Payments.AnyAsync(ct))
            return;

        var payments = await db.Payments
            .Where(p => !p.IsDeleted)
            .OrderBy(p => p.PaymentDate)
            .ThenBy(p => p.CreatedAt)
            .ToListAsync(ct);
        var requests = await db.PaymentRequests.Where(r => !r.IsDeleted).ToListAsync(ct);
        var contracts = await db.Contracts.Where(c => !c.IsDeleted).ToListAsync(ct);
        var documents = await db.Documents.Where(d => !d.IsDeleted).ToListAsync(ct);

        var usedNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var counters = new Dictionary<DateTime, int>();
        bool changed = false;

        string NextNumber(DateTime date)
        {
            date = date.Date;
            counters.TryGetValue(date, out int counter);
            string prefix = $"ПП-{date:yyyyMMdd}-";
            string candidate;
            do
            {
                counter++;
                candidate = prefix + counter.ToString("D4");
            } while (usedNumbers.Contains(candidate));

            counters[date] = counter;
            return candidate;
        }

        void RememberNumber(string number, DateTime date)
        {
            date = date.Date;
            string prefix = $"ПП-{date:yyyyMMdd}-";
            if (number.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(number[prefix.Length..], out int sequence))
            {
                counters.TryGetValue(date, out int current);
                if (sequence > current)
                    counters[date] = sequence;
            }
        }

        foreach (var payment in payments)
        {
            string? number = string.IsNullOrWhiteSpace(payment.PaymentOrderNumber)
                ? null
                : payment.PaymentOrderNumber.Trim();

            if (number != null && usedNumbers.Add(number))
            {
                if (!string.Equals(payment.PaymentOrderNumber, number, StringComparison.Ordinal))
                {
                    payment.PaymentOrderNumber = number;
                    changed = true;
                }
                RememberNumber(number, payment.PaymentDate);
                continue;
            }

            string replacement = NextNumber(payment.PaymentDate);
            usedNumbers.Add(replacement);
            payment.PaymentOrderNumber = replacement;
            changed = true;
        }

        var documentedRequestIds = documents
            .Where(d => d.PaymentRequestId.HasValue)
            .Select(d => d.PaymentRequestId!.Value)
            .ToHashSet();

        foreach (var payment in payments)
        {
            var request = requests.FirstOrDefault(r => r.Id == payment.PaymentRequestId);
            if (request == null || documentedRequestIds.Contains(request.Id))
                continue;

            var contract = contracts.FirstOrDefault(c => c.Id == request.ContractId);
            var document = BasisDocumentFactory.Create(request, contract);
            document.Date = payment.PaymentDate.Date;
            await db.Documents.AddAsync(document, ct);
            documentedRequestIds.Add(request.Id);
            changed = true;
        }

        if (changed)
            await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureSqlViewsAsync(AppDbContext db, CancellationToken ct)
    {
        const string upgradeTablesSql = """
            IF OBJECT_ID(N'finance.Suppliers', N'U') IS NULL
            BEGIN
                CREATE TABLE finance.Suppliers (
                    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Suppliers PRIMARY KEY,
                    Name NVARCHAR(300) NOT NULL,
                    Unp NVARCHAR(20) NOT NULL DEFAULT N'',
                    ContactPerson NVARCHAR(200) NULL,
                    Phone NVARCHAR(50) NULL,
                    Email NVARCHAR(200) NULL,
                    Notes NVARCHAR(1000) NULL,
                    IsActive BIT NOT NULL DEFAULT 1,
                    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                    UpdatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                    IsDeleted BIT NOT NULL DEFAULT 0,
                    RowVersion ROWVERSION NOT NULL
                );
                CREATE UNIQUE INDEX IX_Suppliers_Name ON finance.Suppliers (Name);
            END

            IF OBJECT_ID(N'finance.SupplierOffers', N'U') IS NULL
            BEGIN
                CREATE TABLE finance.SupplierOffers (
                    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SupplierOffers PRIMARY KEY,
                    SupplierId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_SupplierOffers_Supplier FOREIGN KEY REFERENCES finance.Suppliers(Id),
                    MaterialName NVARCHAR(300) NOT NULL,
                    Unit NVARCHAR(30) NOT NULL DEFAULT N'шт.',
                    UnitPrice DECIMAL(18,4) NOT NULL DEFAULT 0,
                    DeliveryDays INT NOT NULL DEFAULT 5,
                    ValidUntil DATETIME2(3) NULL,
                    Notes NVARCHAR(1000) NULL,
                    IsActive BIT NOT NULL DEFAULT 1,
                    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                    UpdatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                    IsDeleted BIT NOT NULL DEFAULT 0,
                    RowVersion ROWVERSION NOT NULL
                );
                CREATE UNIQUE INDEX IX_SupplierOffers_SupplierId_MaterialName_Unit
                    ON finance.SupplierOffers (SupplierId, MaterialName, Unit);
            END

            -- Договор заключается с организацией-контрагентом, привязка к проекту необязательна.
            IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Contracts_Projects_ProjectId')
                ALTER TABLE finance.Contracts DROP CONSTRAINT FK_Contracts_Projects_ProjectId;
            IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Contracts_ProjectId_Number' AND object_id = OBJECT_ID(N'finance.Contracts'))
                DROP INDEX IX_Contracts_ProjectId_Number ON finance.Contracts;
            ALTER TABLE finance.Contracts ALTER COLUMN ProjectId UNIQUEIDENTIFIER NULL;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Contracts_Number' AND object_id = OBJECT_ID(N'finance.Contracts'))
                CREATE UNIQUE INDEX IX_Contracts_Number ON finance.Contracts (Number);

            IF OBJECT_ID(N'finance.ProjectAssignments', N'U') IS NULL
            BEGIN
                CREATE TABLE finance.ProjectAssignments (
                    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ProjectAssignments PRIMARY KEY,
                    ProjectId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_ProjectAssignments_Project FOREIGN KEY REFERENCES finance.Projects(Id),
                    UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_ProjectAssignments_User FOREIGN KEY REFERENCES security.Users(Id),
                    ProjectRole NVARCHAR(150) NOT NULL DEFAULT N'Руководитель проекта (прораб)',
                    IsPrimaryManager BIT NOT NULL DEFAULT 0,
                    AssignedByUserId UNIQUEIDENTIFIER NULL,
                    AssignedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                    UpdatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                    IsDeleted BIT NOT NULL DEFAULT 0,
                    RowVersion ROWVERSION NOT NULL
                );
                CREATE UNIQUE INDEX IX_ProjectAssignments_ProjectId_UserId ON finance.ProjectAssignments (ProjectId, UserId);
            END

            IF OBJECT_ID(N'finance.MaterialRequests', N'U') IS NULL
            BEGIN
                CREATE TABLE finance.MaterialRequests (
                    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_MaterialRequests PRIMARY KEY,
                    ProjectId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_MaterialRequests_Project FOREIGN KEY REFERENCES finance.Projects(Id),
                    ConstructionObjectId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_MaterialRequests_Object FOREIGN KEY REFERENCES finance.ConstructionObjects(Id),
                    AuthorUserId UNIQUEIDENTIFIER NOT NULL,
                    CostItemId UNIQUEIDENTIFIER NULL CONSTRAINT FK_MaterialRequests_CostItem FOREIGN KEY REFERENCES finance.CostItems(Id),
                    ContractId UNIQUEIDENTIFIER NULL CONSTRAINT FK_MaterialRequests_Contract FOREIGN KEY REFERENCES finance.Contracts(Id),
                    SupplierId UNIQUEIDENTIFIER NULL CONSTRAINT FK_MaterialRequests_Supplier FOREIGN KEY REFERENCES finance.Suppliers(Id),
                    SupplierOfferId UNIQUEIDENTIFIER NULL CONSTRAINT FK_MaterialRequests_SupplierOffer FOREIGN KEY REFERENCES finance.SupplierOffers(Id),
                    PaymentRequestId UNIQUEIDENTIFIER NULL CONSTRAINT FK_MaterialRequests_PaymentRequest FOREIGN KEY REFERENCES finance.PaymentRequests(Id),
                    Number NVARCHAR(40) NOT NULL,
                    MaterialName NVARCHAR(300) NOT NULL,
                    Unit NVARCHAR(30) NOT NULL DEFAULT N'шт.',
                    Quantity DECIMAL(18,3) NOT NULL DEFAULT 0,
                    EstimatedUnitPrice DECIMAL(18,2) NOT NULL DEFAULT 0,
                    EstimatedTotal DECIMAL(18,2) NOT NULL DEFAULT 0,
                    RequiredDate DATETIME2(3) NOT NULL,
                    Purpose NVARCHAR(1000) NULL,
                    SpecificationNotes NVARCHAR(2000) NULL,
                    Status NVARCHAR(30) NOT NULL DEFAULT N'Draft',
                    SupplierName NVARCHAR(300) NULL,
                    AgreedUnitPrice DECIMAL(18,2) NULL,
                    AgreedTotal DECIMAL(18,2) NULL,
                    SupplyComment NVARCHAR(1000) NULL,
                    SubmittedAt DATETIME2(3) NULL,
                    ApprovedAt DATETIME2(3) NULL,
                    OrderedAt DATETIME2(3) NULL,
                    DeliveredAt DATETIME2(3) NULL,
                    RejectedAt DATETIME2(3) NULL,
                    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                    UpdatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                    IsDeleted BIT NOT NULL DEFAULT 0,
                    RowVersion ROWVERSION NOT NULL
                );
                CREATE UNIQUE INDEX IX_MaterialRequests_Number ON finance.MaterialRequests (Number);
            END

            IF COL_LENGTH(N'finance.MaterialRequests', N'SupplierId') IS NULL
                ALTER TABLE finance.MaterialRequests ADD SupplierId UNIQUEIDENTIFIER NULL;
            IF COL_LENGTH(N'finance.MaterialRequests', N'SupplierOfferId') IS NULL
                ALTER TABLE finance.MaterialRequests ADD SupplierOfferId UNIQUEIDENTIFIER NULL;
            IF COL_LENGTH(N'finance.MaterialRequests', N'PaymentRequestId') IS NULL
                ALTER TABLE finance.MaterialRequests ADD PaymentRequestId UNIQUEIDENTIFIER NULL;
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MaterialRequests_Supplier')
                ALTER TABLE finance.MaterialRequests ADD CONSTRAINT FK_MaterialRequests_Supplier
                    FOREIGN KEY (SupplierId) REFERENCES finance.Suppliers(Id);
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MaterialRequests_SupplierOffer')
                ALTER TABLE finance.MaterialRequests ADD CONSTRAINT FK_MaterialRequests_SupplierOffer
                    FOREIGN KEY (SupplierOfferId) REFERENCES finance.SupplierOffers(Id);
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MaterialRequests_PaymentRequest')
                ALTER TABLE finance.MaterialRequests ADD CONSTRAINT FK_MaterialRequests_PaymentRequest
                    FOREIGN KEY (PaymentRequestId) REFERENCES finance.PaymentRequests(Id);
            """;

        await db.Database.ExecuteSqlRawAsync(upgradeTablesSql, ct);

        // Организация курсовой работы — ОАО «МАПИД»; в проектах остаются только прорабы.
        const string upgradeOrganizationSql = """
            UPDATE finance.Organizations
            SET Name = N'ОАО «МАПИД»', Unp = N'100582333'
            WHERE Name LIKE N'%МинскСтройКомплекс%' OR Name LIKE N'%СтройФинРиск%' OR Name LIKE N'%СтройФин%';

            UPDATE a
            SET a.IsDeleted = 1, a.UpdatedAt = SYSUTCDATETIME()
            FROM finance.ProjectAssignments a
            JOIN security.Users u ON u.Id = a.UserId
            JOIN security.Roles r ON r.Id = u.RoleId
            WHERE a.IsDeleted = 0 AND r.Code <> N'ProjectManager';

            -- Прораб больше не указывает ориентировочную цену: у необработанных заявок оценка обнуляется.
            UPDATE finance.MaterialRequests
            SET EstimatedUnitPrice = 0, EstimatedTotal = 0
            WHERE AgreedUnitPrice IS NULL
              AND (EstimatedUnitPrice <> 0 OR EstimatedTotal <> 0);

            -- Уже согласованные заявки связываются с предложением поставщика по совпадению цены.
            UPDATE r
            SET r.SupplierId = o.SupplierId,
                r.SupplierOfferId = o.Id,
                r.SupplierName = s.Name
            FROM finance.MaterialRequests r
            JOIN finance.SupplierOffers o
                ON o.MaterialName = r.MaterialName AND o.UnitPrice = r.AgreedUnitPrice AND o.IsDeleted = 0
            JOIN finance.Suppliers s ON s.Id = o.SupplierId AND s.IsDeleted = 0
            WHERE r.SupplierOfferId IS NULL AND r.AgreedUnitPrice IS NOT NULL;
            """;
        await db.Database.ExecuteSqlRawAsync(upgradeOrganizationSql, ct);

        await EnsureSupplierDemoDataAsync(db, ct);

        // В уже существующей базе (с данными) таблица создаётся впервые — наполняем её
        // демонстрационными заявками, чтобы интерфейс прораба и снабженца был не пустым.
        await EnsureMaterialRequestDemoDataAsync(db, ct);

        // Целостность платёжных данных: уникальные номера ПП и документ-основание
        // у каждого платежа (исправляет данные, созданные старыми версиями).
        await EnsurePaymentIntegrityAsync(db, ct);

        const string createViewSql = """
            IF OBJECT_ID('finance.vFreeLimit', 'V') IS NULL
            EXEC(N'
                CREATE VIEW finance.vFreeLimit
                AS
                SELECT
                    p.Id AS ProjectId,
                    p.Code AS ProjectCode,
                    p.Name AS ProjectName,
                    co.Id AS ConstructionObjectId,
                    co.Name AS ConstructionObjectName,
                    ci.Id AS CostItemId,
                    ci.Code AS CostItemCode,
                    ci.Name AS CostItemName,
                    bv.Id AS BudgetVersionId,
                    bv.VersionNumber,
                    ISNULL(lim.BudgetAmount, 0) AS ApprovedBudget,
                    ISNULL(obl.GrossObligations, 0) AS GrossObligations,
                    ISNULL(obl.PaidFact, 0) AS PaidFact,
                    ISNULL(req.SubmittedUnpaid, 0) AS SubmittedRequests,
                    ISNULL(lim.BudgetAmount, 0) - ISNULL(obl.GrossObligations, 0) AS FreeLimit,
                    ISNULL(obl.GrossObligations, 0) - ISNULL(obl.PaidFact, 0) AS ObligationRemainder,
                    ISNULL(obl.GrossObligations, 0) - ISNULL(lim.BudgetAmount, 0) AS Deviation,
                    CASE
                        WHEN ISNULL(lim.BudgetAmount, 0) = 0 THEN NULL
                        ELSE CAST(((ISNULL(obl.GrossObligations, 0) - lim.BudgetAmount) / lim.BudgetAmount) * 100.0 AS DECIMAL(10, 2))
                    END AS DeviationPercent
                FROM finance.Projects p
                JOIN finance.BudgetVersions bv ON bv.ProjectId = p.Id AND bv.Status = N''Approved'' AND bv.IsDeleted = 0
                JOIN finance.ConstructionObjects co ON co.ProjectId = p.Id AND co.IsDeleted = 0
                CROSS JOIN finance.CostItems ci
                LEFT JOIN (
                    SELECT BudgetVersionId, ConstructionObjectId, CostItemId, SUM(Amount) AS BudgetAmount
                    FROM finance.BudgetLimits
                    WHERE IsDeleted = 0
                    GROUP BY BudgetVersionId, ConstructionObjectId, CostItemId
                ) lim ON lim.BudgetVersionId = bv.Id AND lim.ConstructionObjectId = co.Id AND lim.CostItemId = ci.Id
                LEFT JOIN (
                    SELECT ConstructionObjectId, CostItemId, SUM(GrossAmount) AS GrossObligations, SUM(PaidAmount) AS PaidFact
                    FROM finance.Obligations
                    WHERE IsDeleted = 0
                    GROUP BY ConstructionObjectId, CostItemId
                ) obl ON obl.ConstructionObjectId = co.Id AND obl.CostItemId = ci.Id
                LEFT JOIN (
                    SELECT ConstructionObjectId, CostItemId, SUM(AmountInByn) AS SubmittedUnpaid
                    FROM finance.PaymentRequests
                    WHERE IsDeleted = 0 AND Status IN (N''UnderReview'', N''Blocked'', N''PendingApproval'', N''ApprovedByManagement'', N''Approved'')
                    GROUP BY ConstructionObjectId, CostItemId
                ) req ON req.ConstructionObjectId = co.Id AND req.CostItemId = ci.Id
                WHERE p.IsDeleted = 0 AND ci.IsDeleted = 0 AND (lim.BudgetAmount IS NOT NULL OR obl.GrossObligations IS NOT NULL)
            ');
            -- Номер платёжного поручения уникален в пределах базы: повтор невозможен
            -- даже при параллельном проведении двух заявок.
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Payments_PaymentOrderNumber' AND object_id = OBJECT_ID(N'finance.Payments'))
            BEGIN
                IF COL_LENGTH(N'finance.Payments', N'PaymentOrderNumber') IS NOT NULL
                    ALTER TABLE finance.Payments ALTER COLUMN PaymentOrderNumber NVARCHAR(50) NULL;
                CREATE UNIQUE INDEX IX_Payments_PaymentOrderNumber ON finance.Payments (PaymentOrderNumber)
                    WHERE PaymentOrderNumber IS NOT NULL AND IsDeleted = 0;
            END
            """;

        await db.Database.ExecuteSqlRawAsync(createViewSql, ct);
    }

    public static List<Role> BuildStandardRoles() =>
    [
        new() { Id = SeedIds.RoleCeo, Code = "CEO", Name = "Руководитель организации", ClientType = "WPF", Description = "Портфель, ликвидность, утверждение бюджетов и перерасхода (UC04), критические риски" },
        new() { Id = SeedIds.RoleFin, Code = "FinancialManager", Name = "Финансовый менеджер", ClientType = "Web", Description = "Бюджеты, платёжный календарь, согласование заявок с ЭЦП, контроль авансов и разрывов" },
        new() { Id = SeedIds.RoleAcc, Code = "Accountant", Name = "Бухгалтер", ClientType = "WPF", Description = "Исполнение платежей, загрузка банковских выписок MT940/CSV, учёт факта и 1С" },
        new() { Id = SeedIds.RoleProc, Code = "ProcurementSpecialist", Name = "Специалист по снабжению", ClientType = "WPF", Description = "Договоры, спецификации, заявки на закупки, контроль поставок" },
        new() { Id = SeedIds.RolePm, Code = "ProjectManager", Name = "Руководитель проекта", ClientType = "Web", Description = "Создание заявок, акты С-2/С-3 с фотофиксацией, прогноз EAC, регистрация рисков" },
        new() { Id = SeedIds.RoleRisk, Code = "RiskSpecialist", Name = "Специалист по рискам", ClientType = "Web", Description = "Реестр рисков 5×5, оценка EMV, σ и резерва P80, триггеры, чувствительность EAC" },
        new() { Id = SeedIds.RoleAdmin, Code = "Admin", Name = "Администратор системы", ClientType = "WPF", Description = "Пользователи, роли, справочники, нормативные правила, аудит (2FA; фин. операции запрещены)" }
    ];

    /// <summary>
    /// Минимальная инициализация пустой БД по явному действию пользователя:
    /// создаёт только 7 ролей (табл. 1.8) и учётную запись администратора без демонстрационных проектов.
    /// </summary>
    public static async Task SeedRolesAndAdminOnlyAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct))
            return;

        if (!await db.Roles.AnyAsync(ct))
            await db.Roles.AddRangeAsync(BuildStandardRoles(), ct);

        await db.Users.AddRangeAsync(new List<User>
        {
            new()
            {
                Id = SeedIds.UserCeo,
                RoleId = SeedIds.RoleCeo,
                Login = "director",
                PasswordHash = SeedIds.DefaultDemoPasswordHash,
                FullName = "Руководитель организации",
                Email = "director@stroyfin.by",
                IsActive = true,
                TwoFactorEnabled = false,
                PersonalDataConsentGiven = true,
                ConsentDate = DateTime.UtcNow
            },
            new()
            {
                Id = SeedIds.UserAdmin,
                RoleId = SeedIds.RoleAdmin,
                Login = "admin",
                PasswordHash = SeedIds.DefaultDemoPasswordHash,
                FullName = "Администратор системы",
                Email = "admin@stroyfin.by",
                IsActive = true,
                TwoFactorEnabled = true,
                TwoFactorSecret = "246810",
                PersonalDataConsentGiven = true,
                ConsentDate = DateTime.UtcNow
            }
        }, ct);

        if (!await db.CostItems.AnyAsync(ct))
        {
            await db.CostItems.AddRangeAsync(new List<CostItem>
            {
                new() { Id = SeedIds.ItemMat, Code = "ST-01", Name = "Строительные материалы и конструкции", Category = "Материалы" },
                new() { Id = SeedIds.ItemSub, Code = "ST-02", Name = "Субподрядные монтажные и специальные работы", Category = "Субподряд" },
                new() { Id = SeedIds.ItemEq, Code = "ST-03", Name = "Инженерное и технологическое оборудование", Category = "Оборудование" },
                new() { Id = SeedIds.ItemOvr, Code = "ST-04", Name = "Накладные расходы, транспорт и механизмы", Category = "Накладные" }
            }, ct);
        }

        await db.AuditLogs.AddAsync(new AuditLog
        {
            UserId = SeedIds.UserAdmin,
            UserLogin = "admin",
            Timestamp = DateTime.UtcNow,
            ObjectName = "System",
            ObjectId = "INIT_ADMIN",
            Action = "INIT_ROLES_AND_ADMIN",
            NewValue = "Completed",
            Details = "Созданы 7 ролей (табл. 1.8), admin и director (CEO) без демо-проектов"
        }, ct);

        await db.SaveChangesAsync(ct);
    }

    public static async Task SeedIfEmptyAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct))
            return;

        var baseDate = new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc);

        if (!await db.Roles.AnyAsync(ct))
            await db.Roles.AddRangeAsync(BuildStandardRoles(), ct);

        var users = new List<User>
        {
            new() { Id = SeedIds.UserCeo, RoleId = SeedIds.RoleCeo, Login = "director", PasswordHash = SeedIds.DefaultDemoPasswordHash, FullName = "Ковалёв Андрей Сергеевич", Email = "director@stroyfin.by", IsActive = true, TwoFactorEnabled = false, PersonalDataConsentGiven = true, ConsentDate = baseDate },
            new() { Id = SeedIds.UserFin, RoleId = SeedIds.RoleFin, Login = "finmanager", PasswordHash = SeedIds.DefaultDemoPasswordHash, FullName = "Петрова Елена Викторовна", Email = "finmanager@stroyfin.by", IsActive = true, TwoFactorEnabled = false, PersonalDataConsentGiven = true, ConsentDate = baseDate },
            new() { Id = SeedIds.UserAcc, RoleId = SeedIds.RoleAcc, Login = "accountant", PasswordHash = SeedIds.DefaultDemoPasswordHash, FullName = "Сидорова Наталья Ивановна", Email = "accountant@stroyfin.by", IsActive = true, TwoFactorEnabled = false, PersonalDataConsentGiven = true, ConsentDate = baseDate },
            new() { Id = SeedIds.UserProc, RoleId = SeedIds.RoleProc, Login = "supply", PasswordHash = SeedIds.DefaultDemoPasswordHash, FullName = "Новиков Дмитрий Олегович", Email = "supply@stroyfin.by", IsActive = true, TwoFactorEnabled = false, PersonalDataConsentGiven = true, ConsentDate = baseDate },
            new() { Id = SeedIds.UserPm, RoleId = SeedIds.RolePm, Login = "pm", PasswordHash = SeedIds.DefaultDemoPasswordHash, FullName = "Громов Алексей Николаевич", Email = "pm@stroyfin.by", IsActive = true, TwoFactorEnabled = false, PersonalDataConsentGiven = true, ConsentDate = baseDate },
            new() { Id = SeedIds.UserRisk, RoleId = SeedIds.RoleRisk, Login = "risk", PasswordHash = SeedIds.DefaultDemoPasswordHash, FullName = "Волкова Марина Петровна", Email = "risk@stroyfin.by", IsActive = true, TwoFactorEnabled = false, PersonalDataConsentGiven = true, ConsentDate = baseDate },
            new() { Id = SeedIds.UserAdmin, RoleId = SeedIds.RoleAdmin, Login = "admin", PasswordHash = SeedIds.DefaultDemoPasswordHash, FullName = "Титов Сергей Владимирович", Email = "admin@stroyfin.by", IsActive = true, TwoFactorEnabled = true, TwoFactorSecret = "246810", PersonalDataConsentGiven = true, ConsentDate = baseDate }
        };
        await db.Users.AddRangeAsync(users, ct);

        await db.Organizations.AddAsync(new Organization
        {
            Id = SeedIds.Org,
            Name = "ОАО «МАПИД»",
            Unp = "100582333"
        }, ct);

        await db.Suppliers.AddRangeAsync(BuildDemoSuppliers(), ct);

        await db.Portfolios.AddAsync(new Portfolio
        {
            Id = SeedIds.Portfolio,
            OrganizationId = SeedIds.Org,
            Name = "Жилищное и гражданское строительство 2026"
        }, ct);

        await db.Projects.AddRangeAsync(new List<Project>
        {
            new()
            {
                Id = SeedIds.Project1,
                PortfolioId = SeedIds.Portfolio,
                Code = "PRJ-2026-01",
                Name = "ЖК «Лошицкий квартал», жилые дома № 4 и № 5",
                ContractValue = 14500m,
                Currency = "BYN",
                InitialCash = 2000m,
                MinCashBalance = 1000m,
                PlannedStartDate = new DateTime(2026, 1, 15),
                PlannedEndDate = new DateTime(2026, 12, 30)
            },
            new()
            {
                Id = SeedIds.Project2,
                PortfolioId = SeedIds.Portfolio,
                Code = "PRJ-2026-02",
                Name = "Детский сад на 230 мест в м-не Каменная Горка",
                ContractValue = 8900m,
                Currency = "BYN",
                InitialCash = 1200m,
                MinCashBalance = 500m,
                PlannedStartDate = new DateTime(2026, 3, 1),
                PlannedEndDate = new DateTime(2027, 6, 30)
            }
        }, ct);

        await db.ProjectAssignments.AddRangeAsync(new List<ProjectAssignment>
        {
            new() { ProjectId = SeedIds.Project1, UserId = SeedIds.UserPm, ProjectRole = "Руководитель проекта (прораб)", IsPrimaryManager = true, AssignedByUserId = SeedIds.UserCeo, AssignedAt = baseDate },
            new() { ProjectId = SeedIds.Project2, UserId = SeedIds.UserPm, ProjectRole = "Руководитель проекта (прораб)", IsPrimaryManager = true, AssignedByUserId = SeedIds.UserCeo, AssignedAt = baseDate }
        }, ct);

        await db.ConstructionObjects.AddRangeAsync(new List<ConstructionObject>
        {
            new() { Id = SeedIds.Obj1, ProjectId = SeedIds.Project1, QueueName = "1-я очередь", Name = "Жилой дом № 4 (серия М464-У1)", Address = "г. Минск, ул. Игуменский тракт, 42" },
            new() { Id = SeedIds.Obj2, ProjectId = SeedIds.Project1, QueueName = "2-я очередь", Name = "Жилой дом № 5 и инженерные сети", Address = "г. Минск, ул. Игуменский тракт, 44" },
            new() { Id = SeedIds.Obj3, ProjectId = SeedIds.Project2, QueueName = "1-я очередь", Name = "Здание ДДУ с бассейном", Address = "г. Минск, ул. Налибокская, 18" }
        }, ct);

        await db.WorkStages.AddRangeAsync(new List<WorkStage>
        {
            new() { Id = Guid.Parse("41000000-0000-0000-0000-000000000001"), ConstructionObjectId = SeedIds.Obj1, Name = "Нулевой цикл и фундамент", PlannedStartDate = new DateTime(2026, 1, 15), PlannedEndDate = new DateTime(2026, 5, 30), PlannedValuePV = 1800m, EarnedValueEV = 1750m, ActualCostAC = 1850m },
            new() { Id = Guid.Parse("41000000-0000-0000-0000-000000000002"), ConstructionObjectId = SeedIds.Obj1, Name = "Монтаж железобетонных панелей", PlannedStartDate = new DateTime(2026, 6, 1), PlannedEndDate = new DateTime(2026, 10, 30), PlannedValuePV = 1600m, EarnedValueEV = 1250m, ActualCostAC = 1450m },
            new() { Id = Guid.Parse("41000000-0000-0000-0000-000000000003"), ConstructionObjectId = SeedIds.Obj2, Name = "Наружные инженерные сети", PlannedStartDate = new DateTime(2026, 7, 1), PlannedEndDate = new DateTime(2026, 12, 20), PlannedValuePV = 0m, EarnedValueEV = 0m, ActualCostAC = 0m },
            new() { Id = Guid.Parse("41000000-0000-0000-0000-000000000004"), ConstructionObjectId = SeedIds.Obj3, Name = "Земляные работы и фундамент ДДУ", PlannedStartDate = new DateTime(2026, 3, 1), PlannedEndDate = new DateTime(2026, 9, 30), PlannedValuePV = 2100m, EarnedValueEV = 2000m, ActualCostAC = 1950m }
        }, ct);

        await db.CostItems.AddRangeAsync(new List<CostItem>
        {
            new() { Id = SeedIds.ItemMat, Code = "ST-01", Name = "Строительные материалы и конструкции (ЖБИ, арматура, цемент)", Category = "Материалы" },
            new() { Id = SeedIds.ItemSub, Code = "ST-02", Name = "Субподрядные монтажные и специальные работы", Category = "Субподряд" },
            new() { Id = SeedIds.ItemEq, Code = "ST-03", Name = "Инженерное и технологическое оборудование", Category = "Оборудование" },
            new() { Id = SeedIds.ItemOvr, Code = "ST-04", Name = "Накладные расходы, транспорт и механизмы", Category = "Накладные" }
        }, ct);

        await db.BudgetVersions.AddRangeAsync(new List<BudgetVersion>
        {
            new() { Id = SeedIds.Bv1, ProjectId = SeedIds.Project1, VersionNumber = 1, Status = BudgetVersionStatus.Approved, ApprovedAt = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc), ApprovedByUserId = SeedIds.UserCeo, Comment = "Утверждённый бюджет проекта (BAC = 11 000 тыс. BYN)" },
            new() { Id = SeedIds.Bv2, ProjectId = SeedIds.Project2, VersionNumber = 1, Status = BudgetVersionStatus.Approved, ApprovedAt = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), ApprovedByUserId = SeedIds.UserCeo, Comment = "Утверждённый бюджет ДДУ (статья ST-02 = 10 000 тыс. BYN)" }
        }, ct);

        await db.BudgetLimits.AddRangeAsync(new List<BudgetLimit>
        {
            new() { Id = Guid.Parse("81000000-0000-0000-0000-000000000001"), BudgetVersionId = SeedIds.Bv1, ConstructionObjectId = SeedIds.Obj1, CostItemId = SeedIds.ItemMat, PeriodStart = new DateTime(2026, 1, 1), PeriodEnd = new DateTime(2026, 12, 31), Amount = 10000m },
            new() { Id = Guid.Parse("81000000-0000-0000-0000-000000000002"), BudgetVersionId = SeedIds.Bv1, ConstructionObjectId = SeedIds.Obj1, CostItemId = SeedIds.ItemOvr, PeriodStart = new DateTime(2026, 1, 1), PeriodEnd = new DateTime(2026, 12, 31), Amount = 1000m },
            new() { Id = Guid.Parse("81000000-0000-0000-0000-000000000003"), BudgetVersionId = SeedIds.Bv2, ConstructionObjectId = SeedIds.Obj3, CostItemId = SeedIds.ItemSub, PeriodStart = new DateTime(2026, 3, 1), PeriodEnd = new DateTime(2027, 6, 30), Amount = 10000m }
        }, ct);

        await db.Contracts.AddRangeAsync(new List<Contract>
        {
            new() { Id = SeedIds.ContractCust, ProjectId = SeedIds.Project1, Number = "ГП-2026/01", Counterparty = "УКС Мингорисполкома", CounterpartyUnp = "100234567", Direction = ContractDirection.CustomerIncoming, TotalAmount = 14500m, VatIncluded = true, VatRate = 20m, Currency = "BYN", StartDate = new DateTime(2026, 1, 10), EndDate = new DateTime(2026, 12, 31), RetentionPercent = 5m, SpecificationNotes = "Генподрядный договор ЖК «Лошицкий квартал»" },
            new() { Id = SeedIds.ContractMat, ProjectId = SeedIds.Project1, Number = "П-2026/14", Counterparty = "ОАО «Белорусский цементный завод»", CounterpartyUnp = "700012345", Direction = ContractDirection.SupplierSubcontractorOutgoing, TotalAmount = 9500m, VatIncluded = true, VatRate = 20m, Currency = "BYN", StartDate = new DateTime(2026, 1, 20), EndDate = new DateTime(2026, 12, 31), RetentionPercent = 0m, SpecificationNotes = "Поставка ЖБИ, цемента и товарного бетона" },
            new() { Id = SeedIds.ContractSub, ProjectId = SeedIds.Project1, Number = "СП-2026/09", Counterparty = "ООО «СпецМонтажСтрой»", CounterpartyUnp = "191234567", Direction = ContractDirection.SupplierSubcontractorOutgoing, TotalAmount = 3500m, VatIncluded = true, VatRate = 20m, Currency = "BYN", StartDate = new DateTime(2026, 2, 1), EndDate = new DateTime(2026, 12, 31), RetentionPercent = 5m, SpecificationNotes = "Монтаж сетей и спецработы" },
            new() { Id = SeedIds.ContractDdu, ProjectId = SeedIds.Project2, Number = "СП-2026/22", Counterparty = "ОАО «СтройТрест № 7»", CounterpartyUnp = "100998877", Direction = ContractDirection.SupplierSubcontractorOutgoing, TotalAmount = 12000m, VatIncluded = true, VatRate = 20m, Currency = "BYN", StartDate = new DateTime(2026, 3, 5), EndDate = new DateTime(2027, 6, 30), RetentionPercent = 5m, SpecificationNotes = "Субподряд по строительству ДДУ" }
        }, ct);

        await db.ContractSupplements.AddAsync(new ContractSupplement
        {
            Id = Guid.Parse("91000000-0000-0000-0000-000000000001"),
            ContractId = SeedIds.ContractMat,
            Number = "ДС-1",
            AmountDelta = 500m,
            SignedDate = new DateTime(2026, 6, 15),
            Reason = "Дополнительная поставка железобетонных плит перекрытия"
        }, ct);

        await db.Obligations.AddRangeAsync(new List<Obligation>
        {
            new() { Id = Guid.Parse("92000000-0000-0000-0000-000000000001"), ContractId = SeedIds.ContractMat, ConstructionObjectId = SeedIds.Obj1, CostItemId = SeedIds.ItemMat, GrossAmount = 6000m, PaidAmount = 3000m, Status = ObligationStatus.PartiallyPaid },
            new() { Id = Guid.Parse("92000000-0000-0000-0000-000000000002"), ContractId = SeedIds.ContractDdu, ConstructionObjectId = SeedIds.Obj3, CostItemId = SeedIds.ItemSub, GrossAmount = 10500m, PaidAmount = 7000m, Status = ObligationStatus.PartiallyPaid }
        }, ct);

        await db.Advances.AddRangeAsync(new List<Advance>
        {
            new() { Id = Guid.Parse("93000000-0000-0000-0000-000000000001"), ContractId = SeedIds.ContractMat, ConstructionObjectId = SeedIds.Obj1, CostItemId = SeedIds.ItemMat, Amount = 1200m, UsedAmount = 900m, IssuedDate = new DateTime(2026, 9, 1), DueDate = new DateTime(2026, 12, 20), Status = AdvanceStatus.Active, FundingSource = "Собственные средства" },
            new() { Id = Guid.Parse("93000000-0000-0000-0000-000000000002"), ContractId = SeedIds.ContractSub, ConstructionObjectId = SeedIds.Obj2, CostItemId = SeedIds.ItemSub, Amount = 1500m, UsedAmount = 1000m, IssuedDate = new DateTime(2026, 8, 1), DueDate = new DateTime(2026, 10, 15), Status = AdvanceStatus.Overdue, FundingSource = "Кредитная линия" }
        }, ct);

        await db.ContractScheduleItems.AddRangeAsync(new List<ContractScheduleItem>
        {
            new() { Id = Guid.Parse("94000000-0000-0000-0000-000000000000"), ContractId = SeedIds.ContractCust, PlannedDate = new DateTime(2026, 10, 25), Amount = 850m, IsIncoming = true, IsPaid = false, Description = "Оплата заказчиком акта С-2 № 08 (просрочено > 10 дн.)" },
            new() { Id = Guid.Parse("94000000-0000-0000-0000-000000000001"), ContractId = SeedIds.ContractMat, PlannedDate = new DateTime(2026, 11, 11), Amount = 300m, IsIncoming = false, IsPaid = false, Description = "Поставка цемента (партия № 12)" },
            new() { Id = Guid.Parse("94000000-0000-0000-0000-000000000002"), ContractId = SeedIds.ContractCust, PlannedDate = new DateTime(2026, 11, 12), Amount = 1000m, IsIncoming = true, IsPaid = false, Description = "Поступление от заказчика по С-3 № 10" },
            new() { Id = Guid.Parse("94000000-0000-0000-0000-000000000003"), ContractId = SeedIds.ContractMat, PlannedDate = new DateTime(2026, 11, 12), Amount = 400m, IsIncoming = false, IsPaid = false, Description = "Оплата арматуры и плит" },
            new() { Id = Guid.Parse("94000000-0000-0000-0000-000000000004"), ContractId = SeedIds.ContractSub, PlannedDate = new DateTime(2026, 11, 13), Amount = 1800m, IsIncoming = false, IsPaid = false, Description = "Расчёт с субподрядчиком по этапу монтажа" },
            new() { Id = Guid.Parse("94000000-0000-0000-0000-000000000005"), ContractId = SeedIds.ContractCust, PlannedDate = new DateTime(2026, 11, 14), Amount = 600m, IsIncoming = true, IsPaid = false, Description = "Целевой аванс заказчика на оборудование" },
            new() { Id = Guid.Parse("94000000-0000-0000-0000-000000000006"), ContractId = SeedIds.ContractMat, PlannedDate = new DateTime(2026, 11, 14), Amount = 200m, IsIncoming = false, IsPaid = false, Description = "Транспортные услуги и бетон" },
            new() { Id = Guid.Parse("94000000-0000-0000-0000-000000000007"), ContractId = SeedIds.ContractMat, PlannedDate = new DateTime(2026, 11, 15), Amount = 100m, IsIncoming = false, IsPaid = false, Description = "Прочие материалы" },
            new() { Id = Guid.Parse("94000000-0000-0000-0000-000000000008"), ContractId = SeedIds.ContractCust, PlannedDate = new DateTime(2026, 11, 20), Amount = 2200m, IsIncoming = true, IsPaid = false, Description = "Оплата заказчиком по акту С-2 № 11" }
        }, ct);

        await db.PaymentRequests.AddRangeAsync(new List<PaymentRequest>
        {
            new()
            {
                Id = Guid.Parse("95000000-0000-0000-0000-000000000001"),
                ProjectId = SeedIds.Project1, ConstructionObjectId = SeedIds.Obj1, ContractId = SeedIds.ContractMat, CostItemId = SeedIds.ItemMat,
                BudgetVersionId = SeedIds.Bv1, AuthorUserId = SeedIds.UserPm, Number = "ЗП-20261110-0001",
                Amount = 1000m, ActAmount = 1000m, AdvanceOffset = 0m, RetentionAmount = 0m, PayableAmount = 1000m,
                VatIncluded = true, VatRate = 20m, VatAmount = 166.67m, Currency = "BYN", ExchangeRate = 1m, AmountInByn = 1000m,
                Type = RequestType.CurrentPayment, Status = RequestStatus.PendingApproval,
                PlannedPaymentDate = new DateTime(2026, 11, 18), Purpose = "Оплата поставки плит перекрытия по накладной № 412",
                SubmittedAt = baseDate, CreatedAt = baseDate, UpdatedAt = baseDate
            },
            new()
            {
                Id = Guid.Parse("95000000-0000-0000-0000-000000000002"),
                ProjectId = SeedIds.Project2, ConstructionObjectId = SeedIds.Obj3, ContractId = SeedIds.ContractDdu, CostItemId = SeedIds.ItemSub,
                BudgetVersionId = SeedIds.Bv2, AuthorUserId = SeedIds.UserPm, Number = "ЗП-20261110-0002",
                Amount = 1500m, ActAmount = 1500m, AdvanceOffset = 0m, RetentionAmount = 0m, PayableAmount = 1500m,
                VatIncluded = true, VatRate = 20m, VatAmount = 250m, Currency = "BYN", ExchangeRate = 1m, AmountInByn = 1500m,
                Type = RequestType.CurrentPayment, Status = RequestStatus.Blocked,
                PlannedPaymentDate = new DateTime(2026, 11, 19), Purpose = "Оплата монтажа кровли ДДУ (превышение лимита ST-02)",
                BlockReason = "Недостаточно свободного лимита: Lдост = -500.00 тыс. BYN (Δ = +500.00)",
                SubmittedAt = baseDate, BlockedAt = baseDate, CreatedAt = baseDate, UpdatedAt = baseDate
            },
            new()
            {
                Id = Guid.Parse("95000000-0000-0000-0000-000000000003"),
                ProjectId = SeedIds.Project1, ConstructionObjectId = SeedIds.Obj1, ContractId = SeedIds.ContractMat, CostItemId = SeedIds.ItemOvr,
                BudgetVersionId = SeedIds.Bv1, AuthorUserId = SeedIds.UserProc, Number = "ЗП-20261110-0003",
                Amount = 1200m, ActAmount = 1200m, AdvanceOffset = 300m, RetentionAmount = 50m, PayableAmount = 850m,
                VatIncluded = true, VatRate = 20m, VatAmount = 200m, Currency = "BYN", ExchangeRate = 1m, AmountInByn = 850m,
                Type = RequestType.CurrentPayment, Status = RequestStatus.Approved,
                PlannedPaymentDate = new DateTime(2026, 11, 16), Purpose = "Оплата по акту С-2 № 18 за вычетом аванса 300 и удержания 50",
                SubmittedAt = baseDate, ApprovedAt = baseDate, CreatedAt = baseDate, UpdatedAt = baseDate
            }
        }, ct);

        await db.Documents.AddRangeAsync(new List<Document>
        {
            new() { Id = Guid.Parse("96000000-0000-0000-0000-000000000001"), PaymentRequestId = Guid.Parse("95000000-0000-0000-0000-000000000001"), ContractId = SeedIds.ContractMat, ConstructionObjectId = SeedIds.Obj1, Type = DocumentType.Invoice, Number = "ТТН-412", Date = new DateTime(2026, 11, 8), GrossAmount = 1000m, NetAmount = 833.33m, VatIncluded = true, Currency = "BYN", ActWorkDescription = "Поставка плит перекрытия", ContractorSigner = "Белорусский цементный завод", CustomerSigner = "Громов А.Н.", IsVerifiedByInstruction53 = true },
            new() { Id = Guid.Parse("96000000-0000-0000-0000-000000000002"), PaymentRequestId = Guid.Parse("95000000-0000-0000-0000-000000000002"), ContractId = SeedIds.ContractDdu, ConstructionObjectId = SeedIds.Obj3, Type = DocumentType.ActS2, Number = "С2-09/26", Date = new DateTime(2026, 11, 9), GrossAmount = 1500m, NetAmount = 1250m, VatIncluded = true, Currency = "BYN", ActWorkDescription = "Монтажные работы по кровле", ContractorSigner = "СтройТрест № 7", CustomerSigner = "Громов А.Н.", IsVerifiedByInstruction53 = true },
            new() { Id = Guid.Parse("96000000-0000-0000-0000-000000000003"), PaymentRequestId = Guid.Parse("95000000-0000-0000-0000-000000000003"), ContractId = SeedIds.ContractMat, ConstructionObjectId = SeedIds.Obj1, Type = DocumentType.ActS2, Number = "С2-18/26", Date = new DateTime(2026, 11, 7), GrossAmount = 1200m, NetAmount = 1000m, VatIncluded = true, Currency = "BYN", AdvanceOffset = 300m, RetentionAmount = 50m, ActWorkDescription = "Сдача-приёмка монтажа панелей 4–6 эт.", ContractorSigner = "СпецМонтажСтрой", CustomerSigner = "Громов А.Н.", IsVerifiedByInstruction53 = true }
        }, ct);

        await db.CurrencyRates.AddRangeAsync(new List<CurrencyRate>
        {
            new() { Currency = "BYN", RateDate = new DateTime(2026, 11, 10), RateToByn = 1.0m },
            new() { Currency = "USD", RateDate = new DateTime(2026, 11, 10), RateToByn = 3.25m },
            new() { Currency = "EUR", RateDate = new DateTime(2026, 11, 10), RateToByn = 3.52m },
            new() { Currency = "RUB", RateDate = new DateTime(2026, 11, 10), RateToByn = 0.0345m },
            new() { Currency = "CNY", RateDate = new DateTime(2026, 11, 10), RateToByn = 0.45m }
        }, ct);

        await db.NormRules.AddRangeAsync(new List<NormRule>
        {
            new() { Code = "VAT_RATE", Name = "Базовая ставка НДС", DocumentSource = "Налоговый кодекс РБ", ValueText = "20 %", NumericValue = 20m, ValidFrom = new DateTime(2024, 1, 1), ResponsibleRole = "Бухгалтер", Revision = 1 },
            new() { Code = "RETENTION_DEFAULT", Name = "Гарантийное удержание по акту", DocumentSource = "Кодекс № 289-З / договор подряда", ValueText = "5 % суммы акта", NumericValue = 5m, ValidFrom = new DateTime(2024, 7, 23), ResponsibleRole = "Финансовый менеджер", Revision = 1 },
            new() { Code = "PENALTY_DAILY", Name = "Пеня за просрочку обязательства", DocumentSource = "Условия договора (п. 1.3.4)", ValueText = "0,1 %/день, макс. 10 %", NumericValue = 0.1m, ValidFrom = new DateTime(2024, 7, 23), ResponsibleRole = "Финансовый менеджер", Revision = 1 },
            new() { Code = "RESERVE_Z_P80", Name = "Обеспеченность резерва на риски P80", DocumentSource = "СТБ ISO 31000-2020 (п. 1.9)", ValueText = "z = 0,84 (80 %)", NumericValue = 0.84m, ValidFrom = new DateTime(2024, 1, 1), ResponsibleRole = "Специалист по рискам", Revision = 1 },
            new() { Code = "COST_RULE_53", Name = "Привязка затрат к объекту и статье", DocumentSource = "Постановление МАиС РБ № 53 от 30.05.2024", ValueText = "Обязательна на каждой операции", NumericValue = 1m, ValidFrom = new DateTime(2024, 5, 30), ResponsibleRole = "Бухгалтер", Revision = 1 },
            new() { Code = "ACT_FORMS_29", Name = "Формы С-2 и справки С-3", DocumentSource = "Постановление МАиС РБ № 29", ValueText = "Хранение 5 лет, фотофиксация", NumericValue = 1m, ValidFrom = new DateTime(2018, 7, 20), ResponsibleRole = "Руководитель проекта", Revision = 1 }
        }, ct);

        var riskSpecs = new (string Code, string Event, string Cause, string Consequence, decimal P, decimal C, string Owner, string Mitigation, string Indicator, bool Trigger, decimal ResP, RiskStatus Status)[]
        {
            ("R-01", "Задержка финансирования", "Сезонность поступлений", "Кассовый разрыв", 0.30m, 600m, "Финансовый менеджер", "Резервный кредитный лимит, приоритизация платежей", "Остаток ниже минимального", false, 0.15m, RiskStatus.Treating),
            ("R-02", "Рост цен на материалы", "Инфляция", "Превышение бюджета", 0.46m, 450m, "Специалист по снабжению", "Фиксация цены, закупка партии", "Рост цены более 5 %", false, 0.21m, RiskStatus.Treating),
            ("R-03", "Срыв поставки", "Отсутствие товара", "Простой, удорожание", 0.25m, 400m, "Специалист по снабжению", "Альтернативный поставщик, страховой запас", "Просрочка поставки > 3 дн.", false, 0.15m, RiskStatus.Treating),
            ("R-04", "Просроченный аванс", "Непредставление актов", "Иммобилизация средств", 0.35m, 380m, "Финансовый менеджер", "Удержание, претензионная работа", "Kисп < 100 % при истёкшем сроке", true, 0.20m, RiskStatus.Monitoring),
            ("R-05", "Отставание от графика", "Недостаток ресурсов", "Рост накладных расходов", 0.30m, 400m, "Руководитель проекта", "Перепланирование, дополнительные ресурсы", "Отставание > 5 %", false, 0.20m, RiskStatus.Treating),
            ("R-06", "Ошибка проектного решения", "Неполные исходные данные", "Переделки, доп. затраты", 0.15m, 600m, "Руководитель проекта", "Экспертиза решений до закупки", "Замечания к проектной документации", false, 0.08m, RiskStatus.Treating),
            ("R-07", "Изменение требований заказчика", "Уточнение объёмов", "Доп. затраты, сдвиг сроков", 0.25m, 320m, "Руководитель проекта", "Фиксация объёма, доп. соглашение", "Изменение задания заказчиком", false, 0.15m, RiskStatus.Monitoring),
            ("R-08", "Неплатёж заказчика", "Финансовые трудности заказчика", "Нехватка финансирования", 0.20m, 700m, "Финансовый менеджер", "График авансирования, банковская гарантия", "Просрочка поступления > 10 дн.", true, 0.10m, RiskStatus.Treating),
            ("R-09", "Авария, форс-мажор", "Природные условия, отказ оборудования", "Перенос сроков", 0.10m, 800m, "Руководитель организации", "Страхование, резерв времени", "Страховое событие", false, 0.05m, RiskStatus.Monitoring),
            ("R-10", "Ошибка классификации затрат", "Расхождение справочников", "Искажение себестоимости", 0.30m, 150m, "Бухгалтер", "Справочник статей, проверка классификации", "Расхождение с Инструкцией № 53", false, 0.15m, RiskStatus.Monitoring),
            ("R-11", "Утечка данных, компрометация учётной записи", "Слабая аутентификация", "Ущерб, блокировка платежей", 0.15m, 700m, "Администратор системы", "2FA, аудит доступа", "Неудачные входы", false, 0.08m, RiskStatus.Treating),
            ("R-12", "Отказ ИТ-инфраструктуры, потеря данных", "Сбой сервера", "Простой, потеря платежей", 0.10m, 600m, "Администратор системы", "Резервное копирование, контроль восстановления", "Ошибка backup", false, 0.05m, RiskStatus.Monitoring)
        };

        var risks = new List<Risk>();
        var assessments = new List<RiskAssessment>();
        for (int i = 0; i < riskSpecs.Length; i++)
        {
            var s = riskSpecs[i];
            var risk = new Risk
            {
                Id = Guid.Parse($"99000000-0000-0000-0000-{i + 1:D12}"),
                ProjectId = SeedIds.Project1,
                Code = s.Code,
                Event = s.Event,
                Cause = s.Cause,
                Consequence = s.Consequence,
                Probability = s.P,
                MonetaryImpact = s.C,
                OwnerRole = s.Owner,
                Mitigation = s.Mitigation,
                EarlyIndicator = s.Indicator,
                TriggerFired = s.Trigger,
                ResidualProbability = s.ResP,
                Status = s.Status
            };
            RiskCalculator.RecalculateScores(risk);
            risks.Add(risk);
            assessments.Add(new RiskAssessment
            {
                Id = Guid.Parse($"99100000-0000-0000-0000-{i + 1:D12}"),
                RiskId = risk.Id,
                Version = 1,
                Probability = risk.Probability,
                MonetaryImpact = risk.MonetaryImpact,
                Emv = risk.Emv,
                ResidualProbability = risk.ResidualProbability,
                ResidualEmv = risk.ResidualEmv,
                ProjectReserveP80Snapshot = 1947.51m,
                AssessedAt = baseDate,
                AssessedByUserId = SeedIds.UserRisk,
                Comment = "Первичная оценка реестра рисков (табл. 1.15)"
            });
        }
        await db.Risks.AddRangeAsync(risks, ct);
        await db.RiskAssessments.AddRangeAsync(assessments, ct);

        await db.Notifications.AddRangeAsync(new List<Notification>
        {
            new() { TargetRoleCode = "CEO", Title = "Перерасход по заявке ЗП-20261110-0002", Message = "Свободный лимит по статье ST-02 исчерпан (Lдост = -500 тыс. BYN). Требуется решение руководителя.", Severity = NotificationSeverity.Critical, Category = NotificationCategory.ApprovalDue, CreatedAt = baseDate, EntityLink = "/Requests" },
            new() { TargetRoleCode = "FinancialManager", Title = "Прогноз кассового разрыва (день 3–5)", Message = "На 13.11.2026 прогнозируется кассовый разрыв 500 тыс. BYN по проекту ЖК «Лошицкий квартал».", Severity = NotificationSeverity.Critical, Category = NotificationCategory.CashGap, CreatedAt = baseDate, EntityLink = "/Calendar" },
            new() { TargetRoleCode = "FinancialManager", Title = "Сработали триггеры рисков R-04 и R-08", Message = "Просрочен аванс по договору СП-2026/09 и просрочка поступления заказчика > 10 дней.", Severity = NotificationSeverity.Warning, Category = NotificationCategory.RiskTrigger, CreatedAt = baseDate, EntityLink = "/Risks" }
        }, ct);

        await db.AuditLogs.AddAsync(new AuditLog
        {
            UserId = SeedIds.UserAdmin,
            UserLogin = "admin",
            Timestamp = baseDate,
            ObjectName = "System",
            ObjectId = "INIT",
            Action = "SEED_DATABASE",
            NewValue = "Completed",
            Details = "Загружены контрольные примеры главы 1 и реестр 12 рисков"
        }, ct);

        await db.MaterialRequests.AddRangeAsync(new List<MaterialRequest>
        {
            new()
            {
                Id = Guid.Parse("97000000-0000-0000-0000-000000000001"),
                ProjectId = SeedIds.Project1, ConstructionObjectId = SeedIds.Obj1, AuthorUserId = SeedIds.UserPm,
                CostItemId = SeedIds.ItemMat, ContractId = SeedIds.ContractMat,
                SupplierId = Guid.Parse("98000000-0000-0000-0000-000000000001"),
                SupplierOfferId = Guid.Parse("98100000-0000-0000-0000-000000000001"),
                Number = "МЗ-20261105-0001", MaterialName = "Плиты перекрытия ПК 60-15-8",
                Unit = "шт.", Quantity = 24m, EstimatedUnitPrice = 0m, EstimatedTotal = 0m,
                RequiredDate = new DateTime(2026, 11, 14), Purpose = "Монтаж перекрытий 4–6 этажей",
                SpecificationNotes = "Серия 1.141-1, бетон B25, сертификат соответствия СТБ",
                Status = MaterialRequestStatus.Ordered, SupplierName = "ОАО «Белорусский цементный завод»",
                AgreedUnitPrice = 1820m, AgreedTotal = 43680m,
                SupplyComment = "Договор поставки П-2026/14, доставка на объект включена",
                SubmittedAt = baseDate, ApprovedAt = baseDate, OrderedAt = baseDate,
                CreatedAt = baseDate, UpdatedAt = baseDate
            },
            new()
            {
                Id = Guid.Parse("97000000-0000-0000-0000-000000000002"),
                ProjectId = SeedIds.Project1, ConstructionObjectId = SeedIds.Obj2, AuthorUserId = SeedIds.UserPm,
                CostItemId = SeedIds.ItemMat,
                Number = "МЗ-20261109-0002", MaterialName = "Арматура А500С Ø12 мм",
                Unit = "т", Quantity = 12.5m, EstimatedUnitPrice = 0m, EstimatedTotal = 0m,
                RequiredDate = new DateTime(2026, 11, 18), Purpose = "Армирование монолитных участков",
                Status = MaterialRequestStatus.Submitted, SubmittedAt = baseDate,
                CreatedAt = baseDate, UpdatedAt = baseDate
            },
            new()
            {
                Id = Guid.Parse("97000000-0000-0000-0000-000000000003"),
                ProjectId = SeedIds.Project1, ConstructionObjectId = SeedIds.Obj1, AuthorUserId = SeedIds.UserPm,
                CostItemId = SeedIds.ItemMat,
                Number = "МЗ-20261110-0003", MaterialName = "Цемент ПЦ 500-Д0",
                Unit = "т", Quantity = 8m, EstimatedUnitPrice = 0m, EstimatedTotal = 0m,
                RequiredDate = new DateTime(2026, 11, 21), Purpose = "Кладка внутренних перегородок",
                Status = MaterialRequestStatus.Rejected, SupplyComment = "Уточните марку цемента и условия хранения на объекте",
                SubmittedAt = baseDate, RejectedAt = baseDate,
                CreatedAt = baseDate, UpdatedAt = baseDate
            }
        }, ct);

        await db.SaveChangesAsync(ct);
    }
}
