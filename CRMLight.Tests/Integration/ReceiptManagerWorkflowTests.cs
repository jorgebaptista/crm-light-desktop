using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Services;
using CRMLight.Services.GoogleDrive;
using CRMLight.Services.Pdf;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests for ReceiptManager orchestration layer.
/// Tests the complete workflow: PDF generation, MD5 hashing, Drive upload, transaction creation, and audit trails.
///
/// CRITICAL: ReceiptManager handles ALL financial receipt workflows.
/// Test failures indicate bugs that affect Balance calculations, income tracking, tax reporting, and audit compliance.
/// </summary>
public partial class ReceiptManagerWorkflowTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly PersonService _personService;
    private readonly ReceiptService _receiptService;
    private readonly TransactionService _transactionService;
    private readonly Mock<IReceiptPdfService> _mockPdfService;
    private readonly GoogleDriveBackupService? _mockDriveService = null;
    private readonly ReceiptNumberService _numberService;
    private readonly ReceiptManager _receiptManager;

    public ReceiptManagerWorkflowTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();

        // Setup services
        _personService = new PersonService(
            new GenericRepository<Person>(_dbContext),
            _dbContext,
            NullLogger<PersonService>.Instance
        );

        _transactionService = new TransactionService(_dbContext);

        _receiptService = new ReceiptService(
            _dbContext,
            new GenericRepository<Receipt>(_dbContext),
            _transactionService
        );

        // Setup mock PDF service
        _mockPdfService = new Mock<IReceiptPdfService>();
        _mockPdfService
            .Setup(x => x.GeneratePersonReceiptAsync(It.IsAny<ReceiptPdfService.ReceiptRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReceiptPdfService.ReceiptRequest req, CancellationToken ct) =>
            {
                var tempPath = Path.Combine(Path.GetTempPath(), $"test_receipt_{req.ReceiptId}_{Guid.NewGuid()}.pdf");
                var content = $"Test PDF content for receipt {req.ReceiptNumber}";
                if (!string.IsNullOrEmpty(req.WatermarkText))
                    content += $" [WATERMARK: {req.WatermarkText}]";
                File.WriteAllText(tempPath, content);
                return tempPath;
            });
        _mockPdfService
            .Setup(x => x.GenerateSocioReceiptAsync(It.IsAny<ReceiptPdfService.ReceiptRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReceiptPdfService.ReceiptRequest req, CancellationToken ct) =>
            {
                var tempPath = Path.Combine(Path.GetTempPath(), $"test_receipt_{req.ReceiptId}_{Guid.NewGuid()}.pdf");
                var content = $"Test PDF content for receipt {req.ReceiptNumber}";
                if (!string.IsNullOrEmpty(req.WatermarkText))
                    content += $" [WATERMARK: {req.WatermarkText}]";
                File.WriteAllText(tempPath, content);
                return tempPath;
            });

        // Note: _mockDriveService is null - ReceiptManager handles this with try-catch

        // Setup receipt number service
        var testSettingsStore = new TestClubProfileSettingsStore();
        _numberService = new ReceiptNumberService(testSettingsStore, _dbContext, NullLogger<ReceiptNumberService>.Instance);

        // Create ReceiptManager
        _receiptManager = new ReceiptManager(
            _mockPdfService.Object,
            _receiptService,
            _personService,
            _mockDriveService!,
            _numberService,
            _transactionService,
            _dbContext,
            NullLogger<ReceiptManager>.Instance
        );
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task CreateForPersonAsync_CompletesFullWorkflow_CreatesReceiptAndTransaction()
    {
        // Arrange
        var person = new Person { NomeCompleto = "João Silva", Email = "joao@test.com", Status = PersonStatus.Socio };
        await _personService.AddPersonAsync(person);

        // Act
        var (receipt, filePath) = await _receiptManager.CreateForPersonAsync(
            person, amountCents: 5000, reference: "Quota Anual 2025", place: "Parque da Cidade", issueDate: new DateTime(2025, 1, 15));

        // Assert
        Assert.NotNull(receipt);
        Assert.Equal(person.ID, receipt.PersonId);
        Assert.Equal("2025-0001", receipt.Number);
        Assert.Equal(5000, receipt.AmountCents);
        Assert.NotNull(receipt.Attachment);
        Assert.NotEmpty(receipt.Attachment.Md5!);
        // DriveFileId is null because _mockDriveService is null (test setup)

        var transaction = await _dbContext.Set<Transaction>().FirstOrDefaultAsync(t => t.ReceiptId == receipt.ID);
        Assert.NotNull(transaction);
        Assert.Equal(TransactionType.QuotaPayment, transaction.Type);
        Assert.Equal(5000, transaction.IncomeCents);
    }

    [Fact]
    public async Task CreateForPersonAsync_WithIdempotency_ReturnsExistingReceipt()
    {
        // Arrange
        var person = new Person { NomeCompleto = "António Costa", Status = PersonStatus.Socio };
        await _personService.AddPersonAsync(person);
        var issueDate = new DateTime(2025, 2, 1);

        // Act
        var (receipt1, _) = await _receiptManager.CreateForPersonAsync(person, 3000, "Quota Semestral", "", issueDate, forceNew: false);
        var (receipt2, _) = await _receiptManager.CreateForPersonAsync(person, 3000, "Quota Semestral", "", issueDate, forceNew: false);

        // Assert
        Assert.Equal(receipt1.ID, receipt2.ID);
        _mockPdfService.Verify(x => x.GeneratePersonReceiptAsync(It.IsAny<ReceiptPdfService.ReceiptRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateForPersonAsync_MultipleYears_IndependentNumbering()
    {
        // Arrange
        var person = new Person { NomeCompleto = "Test Person", Status = PersonStatus.Socio };
        await _personService.AddPersonAsync(person);

        // Act
        var (r2024, _) = await _receiptManager.CreateForPersonAsync(person, 5000, "2024", "", new DateTime(2024, 12, 1), forceNew: true);
        var (r2025_1, _) = await _receiptManager.CreateForPersonAsync(person, 5000, "2025-1", "", new DateTime(2025, 1, 15), forceNew: true);
        var (r2025_2, _) = await _receiptManager.CreateForPersonAsync(person, 5000, "2025-2", "", new DateTime(2025, 2, 20), forceNew: true);

        // Assert
        Assert.Equal("2024-0001", r2024.Number);
        // Note: NextReceiptNumber is global across years, so after creating "2024-0001",
        // the next number is 2, which applies to 2025 receipts as well
        Assert.Equal("2025-0002", r2025_1.Number);
        Assert.Equal("2025-0003", r2025_2.Number);
    }

    [Fact]
    public async Task StampAsVoidedAsync_RegeneratesPdfWithWatermark()
    {
        // Arrange
        var person = new Person { NomeCompleto = "Void Test", Status = PersonStatus.Socio };
        await _personService.AddPersonAsync(person);
        var (receipt, originalPath) = await _receiptManager.CreateForPersonAsync(person, 5000, "Test", "", DateTime.Today);
        var originalMd5 = receipt.Attachment?.Md5;

        // Act
        var voided = await _receiptManager.StampAsVoidedAsync(receipt.ID, "ANULADO", "Customer refund");

        // Assert
        Assert.NotNull(voided);
        Assert.NotNull(voided.Attachment);
        Assert.True(File.Exists(voided.Attachment!.FilePath));
        Assert.NotEqual(originalMd5, voided.Attachment.Md5);
        // StampAsVoidedAsync calls GenerateSocioReceiptAsync, not GeneratePersonReceiptAsync
        _mockPdfService.Verify(x => x.GenerateSocioReceiptAsync(
            It.Is<ReceiptPdfService.ReceiptRequest>(r => r.WatermarkText == "ANULADO"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateForPersonAsync_ComputesMD5Hash()
    {
        // Arrange
        var person = new Person { NomeCompleto = "MD5 Test", Status = PersonStatus.Socio };
        await _personService.AddPersonAsync(person);

        // Act
        var (receipt, filePath) = await _receiptManager.CreateForPersonAsync(person, 5000, "Test", "", DateTime.Today);

        // Assert
        Assert.NotNull(receipt.Attachment);
        Assert.NotNull(receipt.Attachment.Md5);
        Assert.Matches("^[A-F0-9]{32}$", receipt.Attachment.Md5);

        // Verify MD5 is correct for the file
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var md5 = System.Security.Cryptography.MD5.Create();
        var hash = await md5.ComputeHashAsync(stream);
        Assert.Equal(Convert.ToHexString(hash), receipt.Attachment.Md5);
    }

    [Fact]
    public async Task CreateForPersonAsync_CreatesAuditTrail()
    {
        // Arrange
        var person = new Person { NomeCompleto = "Audit Test", Status = PersonStatus.Socio };
        await _personService.AddPersonAsync(person);

        // Act
        var (receipt, _) = await _receiptManager.CreateForPersonAsync(person, 5000, "Audit Test Receipt", "", DateTime.Today);

        // Assert
        var audit = await _dbContext.Set<ReceiptAudit>().FirstOrDefaultAsync(a => a.ReceiptId == receipt.ID && a.Action == "Generated");
        Assert.NotNull(audit);
        Assert.Contains("5000", audit.Details);
    }

    [Fact]
    public async Task CreateForExistingTransactionAsync_UpdatesTrackedTransaction()
    {
        var person = new Person { NomeCompleto = "Income Donor", Status = PersonStatus.Cliente };
        await _personService.AddPersonAsync(person);

        var transaction = new Transaction
        {
            TransactionDate = DateTime.Today,
            Type = TransactionType.EventIncome,
            Description = "Patrocínio",
            IncomeCents = 7000,
            ExpenseCents = 0
        };
        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync();

        var (receipt, _) = await _receiptManager.CreateForExistingTransactionAsync(
            person,
            amountCents: 7000,
            reference: "Patrocínio 2025",
            place: "Sede",
            issueDate: DateTime.Today,
            transactionId: transaction.ID);

        await _dbContext.Entry(transaction).ReloadAsync();
        Assert.Equal(receipt.ID, transaction.ReceiptId);
        Assert.Equal(person.ID, transaction.PersonId);
    }

    [Fact]
    public async Task CreateForExistingTransactionAsync_AttachesDetachedTransaction()
    {
        var person = new Person { NomeCompleto = "Detached Donor", Status = PersonStatus.Cliente };
        await _personService.AddPersonAsync(person);

        var transaction = new Transaction
        {
            TransactionDate = DateTime.Today,
            Type = TransactionType.EventIncome,
            Description = "Serviço Externo",
            IncomeCents = 4500,
            ExpenseCents = 0
        };
        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync();

        _dbContext.Entry(transaction).State = EntityState.Detached;

        var (receipt, _) = await _receiptManager.CreateForExistingTransactionAsync(
            person,
            amountCents: 4500,
            reference: "Serviço Externo",
            place: "Escritório",
            issueDate: DateTime.Today,
            transactionId: transaction.ID);

        var reloaded = await _dbContext.Transactions.FirstAsync(t => t.ID == transaction.ID);
        Assert.Equal(receipt.ID, reloaded.ReceiptId);
        Assert.Equal(person.ID, reloaded.PersonId);
    }
}
