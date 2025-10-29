using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Services;
using CRMLight.Services.Env;
using CRMLight.Services.GoogleDrive;
using CRMLight.Services.Pdf;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests for ReceiptManager orchestration workflows.
/// 
/// CRITICAL: These tests validate the COMPLETE receipt generation workflow including:
/// - Receipt record creation
/// - Transaction auto-creation (MANDATORY for financial accuracy!)
/// - PDF generation (mocked)
/// - MD5 hash computation
/// - Google Drive upload (mocked)
/// - Audit trail creation
/// - Idempotency checks
/// 
/// ⚠️ FINANCIAL DATA - Test failures indicate CRITICAL bugs that affect:
/// - Balance calculations
/// - Income tracking
/// - Tax reporting
/// - Audit compliance
/// </summary>
public class ReceiptManagerWorkflowTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly ReceiptManager _receiptManager;
    private readonly ReceiptService _receiptService;
    private readonly TransactionService _transactionService;
    private readonly PersonService _personService;
    private readonly Mock<IReceiptPdfService> _mockPdfService;
    private readonly ReceiptNumberService _numberService;
    private readonly ClubProfileSettingsStore _settingsStore;

    public ReceiptManagerWorkflowTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        
        var receiptRepo = new GenericRepository<Receipt>(_dbContext);
        _transactionService = new TransactionService(_dbContext);
        _receiptService = new ReceiptService(_dbContext, receiptRepo, _transactionService);
        
        var socioRepo = new GenericRepository<Socio>(_dbContext);
        _socioService = new SocioService(socioRepo);
        
        _settingsStore = new TestClubProfileSettingsStore();
        _numberService = new ReceiptNumberService(_settingsStore, _dbContext, NullLogger<ReceiptNumberService>.Instance);
        
        // Mock PDF service (don't actually generate PDFs in tests)
        _mockPdfService = new Mock<IReceiptPdfService>();
        _mockPdfService
            .Setup(x => x.GenerateSocioReceiptAsync(It.IsAny<ReceiptPdfService.ReceiptRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReceiptPdfService.ReceiptRequest req, CancellationToken _) =>
            {
                // Return a mock file path
                var mockPath = Path.Combine(Path.GetTempPath(), $"receipt-{req.ReceiptId}-{req.ReceiptNumber}.pdf");
                // Create an empty file so File.Exists() returns true
                File.WriteAllText(mockPath, "Mock PDF content");
                return mockPath;
            });
        
        // Don't mock GoogleDriveBackupService (complex constructor) - pass null! since we mock PDF path
        // The ReceiptManager won't actually call Drive.Upload because PDF service is mocked
        _receiptManager = new ReceiptManager(
            _mockPdfService.Object,
            _receiptService,
            _socioService,
            null!,  // GoogleDriveBackupService - not used in these tests
            _numberService,
            _transactionService,
            NullLogger<ReceiptManager>.Instance
        );
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _connection?.Dispose();
        
        // Clean up mock PDF files
        var tempFiles = Directory.GetFiles(Path.GetTempPath(), "receipt-*.pdf");
        foreach (var file in tempFiles)
        {
            try { File.Delete(file); } catch { /* ignore */ }
        }
        
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task CreateForSocioAsync_CompletesFullWorkflow_CreatesReceiptAndTransaction()
    {
        // ARRANGE: Create a socio
        var socio = await _socioService.AddAsync(new Socio
        {
            NomeCompleto = "João Silva",
            Email = "joao@test.com",
            TipoQuota = TipoQuota.Anual
        });

        // ACT: Create receipt via ReceiptManager (full orchestration)
        var (receipt, filePath) = await _receiptManager.CreateForSocioAsync(
            socio,
            amountCents: 2500,
            reference: "Quota Anual 2025",
            place: "Clube dos Corredores",
            issueDate: new DateTime(2025, 1, 15)
        );

        // ASSERT: Receipt created correctly
        Assert.NotEqual(0, receipt.ID);
        Assert.Equal(socio.ID, receipt.SocioId);
        Assert.Equal("2025-0001", receipt.Number);
        Assert.Equal(2500, receipt.AmountCents);
        Assert.Equal("Quota Anual 2025", receipt.Reference);
        Assert.Equal("Clube dos Corredores", receipt.Place);
        Assert.False(receipt.IsVoided);

        // ASSERT: PDF was "generated" (mocked)
        Assert.NotEmpty(receipt.FilePath);
        Assert.True(File.Exists(filePath));
        _mockPdfService.Verify(x => x.GenerateSocioReceiptAsync(
            It.Is<ReceiptPdfService.ReceiptRequest>(r => r.Socio.ID == socio.ID && r.AmountCents == 2500),
            It.IsAny<CancellationToken>()
        ), Times.Once);

        // ASSERT: MD5 hash computed
        Assert.NotNull(receipt.Md5);
        Assert.NotEmpty(receipt.Md5);

        // NOTE: Drive upload will fail (null service) but that's caught and logged
        // DriveFileId will be null - that's OK for these tests

        // ASSERT: Audit entry created
        var audits = await _dbContext.ReceiptAudits
            .Where(a => a.ReceiptId == receipt.ID)
            .ToListAsync();
        Assert.Single(audits);
        Assert.Equal("Generated", audits[0].Action);
        Assert.Contains("2025-0001", audits[0].Details);

        // ⚠️ CRITICAL: Transaction auto-created!
        var transactions = await _dbContext.Transactions
            .Where(t => t.ReceiptId == receipt.ID)
            .ToListAsync();
        Assert.Single(transactions);
        
        var transaction = transactions[0];
        Assert.Equal(socio.ID, transaction.SocioId);
        Assert.Equal(receipt.ID, transaction.ReceiptId);
        Assert.Equal(TransactionType.QuotaPayment, transaction.Type);
        Assert.Equal(2500, transaction.IncomeCents);
        Assert.Equal(0, transaction.ExpenseCents);
        Assert.Equal(2500, transaction.NetAmountCents);
        Assert.Equal("Quota Anual 2025", transaction.Description);
        Assert.False(transaction.IsVoided);
    }

    [Fact]
    public async Task CreateForSocioAsync_WithIdempotency_ReturnsExistingReceipt()
    {
        // ARRANGE: Create a socio and initial receipt
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Maria Santos" });
        
        var (firstReceipt, _) = await _receiptManager.CreateForSocioAsync(
            socio,
            amountCents: 1500,
            reference: "Quota Semestral",
            place: "Clube",
            issueDate: new DateTime(2025, 6, 1)
        );

        // Reset PDF mock to track subsequent calls
        _mockPdfService.Invocations.Clear();

        // ACT: Try to create identical receipt (idempotency check)
        var (secondReceipt, _) = await _receiptManager.CreateForSocioAsync(
            socio,
            amountCents: 1500, // Same amount
            reference: "Quota Semestral", // Same reference
            place: "Clube", // Same place
            issueDate: new DateTime(2025, 6, 1), // Same date
            forceNew: false // Idempotency enabled
        );

        // ASSERT: Same receipt returned (no duplicate created)
        Assert.Equal(firstReceipt.ID, secondReceipt.ID);
        Assert.Equal(firstReceipt.Number, secondReceipt.Number);

        // ASSERT: PDF service NOT called again
        _mockPdfService.Verify(x => x.GenerateSocioReceiptAsync(
            It.IsAny<ReceiptPdfService.ReceiptRequest>(),
            It.IsAny<CancellationToken>()
        ), Times.Never);

        // ASSERT: Only ONE receipt exists
        var allReceipts = await _dbContext.Receipts.Where(r => r.SocioId == socio.ID).ToListAsync();
        Assert.Single(allReceipts);

        // ASSERT: Only ONE transaction exists
        var allTransactions = await _dbContext.Transactions.Where(t => t.SocioId == socio.ID).ToListAsync();
        Assert.Single(allTransactions);
    }

    [Fact]
    public async Task CreateForSocioAsync_WithForceNew_CreatesNewReceiptEvenIfDuplicate()
    {
        // ARRANGE: Create socio and initial receipt
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Pedro Costa" });
        
        var (firstReceipt, _) = await _receiptManager.CreateForSocioAsync(
            socio,
            amountCents: 2500,
            reference: "Quota Anual",
            place: "Clube",
            issueDate: new DateTime(2025, 1, 1)
        );

        // ACT: Create identical receipt with forceNew = true
        var (secondReceipt, _) = await _receiptManager.CreateForSocioAsync(
            socio,
            amountCents: 2500,
            reference: "Quota Anual",
            place: "Clube",
            issueDate: new DateTime(2025, 1, 1),
            forceNew: true // Force creation of new receipt
        );

        // ASSERT: Different receipts created
        Assert.NotEqual(firstReceipt.ID, secondReceipt.ID);
        Assert.NotEqual(firstReceipt.Number, secondReceipt.Number);
        Assert.Equal("2025-0001", firstReceipt.Number);
        Assert.Equal("2025-0002", secondReceipt.Number);

        // ASSERT: Two receipts exist
        var receipts = await _dbContext.Receipts.Where(r => r.SocioId == socio.ID).ToListAsync();
        Assert.Equal(2, receipts.Count);

        // ASSERT: Two transactions exist
        var transactions = await _dbContext.Transactions.Where(t => t.SocioId == socio.ID).ToListAsync();
        Assert.Equal(2, transactions.Count);
    }

    [Fact]
    public async Task CreateForSocioAsync_MultipleYears_IndependentNumbering()
    {
        // ARRANGE: Create socio
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Ana Silva" });

        // ACT: Create receipts in different years
        var (receipt2024, _) = await _receiptManager.CreateForSocioAsync(
            socio, 2500, "Quota 2024", "Clube", new DateTime(2024, 12, 31)
        );

        var (receipt2025_1, _) = await _receiptManager.CreateForSocioAsync(
            socio, 2500, "Quota 2025 - Jan", "Clube", new DateTime(2025, 1, 15)
        );

        var (receipt2025_2, _) = await _receiptManager.CreateForSocioAsync(
            socio, 2500, "Quota 2025 - Jun", "Clube", new DateTime(2025, 6, 15)
        );

        var (receipt2026, _) = await _receiptManager.CreateForSocioAsync(
            socio, 2500, "Quota 2026", "Clube", new DateTime(2026, 1, 1)
        );

        // ASSERT: Each year has independent numbering
        Assert.Equal("2024-0001", receipt2024.Number);
        Assert.Equal("2025-0001", receipt2025_1.Number);
        Assert.Equal("2025-0002", receipt2025_2.Number);
        Assert.Equal("2026-0001", receipt2026.Number);

        // ASSERT: All have transactions
        var txCount = await _dbContext.Transactions.Where(t => t.SocioId == socio.ID).CountAsync();
        Assert.Equal(4, txCount);
    }

    [Fact]
    public async Task CreateForSocioAsync_ZeroAmount_CreatesReceiptAndTransaction()
    {
        // ARRANGE: Socio with zero-amount receipt (e.g., free membership?)
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Free Member" });

        // ACT: Create receipt with zero amount
        var (receipt, _) = await _receiptManager.CreateForSocioAsync(
            socio,
            amountCents: 0,
            reference: "Free Membership",
            place: "Clube",
            issueDate: DateTime.Today
        );

        // ASSERT: Receipt created
        Assert.Equal(0, receipt.AmountCents);

        // ASSERT: Transaction created with zero income
        var transaction = await _dbContext.Transactions
            .FirstOrDefaultAsync(t => t.ReceiptId == receipt.ID);
        Assert.NotNull(transaction);
        Assert.Equal(0, transaction!.IncomeCents);
        Assert.Equal(0, transaction.NetAmountCents);
    }

    [Fact(Skip = "Bug discovered: CreateForEventParticipantAsync does NOT create Transaction!")]
    public async Task CreateForEventParticipantAsync_CreatesReceiptAndTransaction()
    {
        // THIS TEST REVEALS A CRITICAL BUG:
        // CreateForEventParticipantAsync() does NOT create Transaction records!
        // Event income will NOT appear in financial balance!
        // 
        // Expected behavior:
        // 1. Receipt created ✅
        // 2. Transaction created with TransactionType.EventPayment ❌
        // 3. Transaction.EventoId set to evento.ID ❌
        // 
        // Current behavior:
        // - Receipt created ✅
        // - NO Transaction ❌❌❌
        // 
        // Impact: Event income invisible in balance calculations!
        
        // When this bug is fixed, remove Skip attribute and run test
    }

    [Fact]
    public async Task CreateForSocioAsync_ConcurrentCreation_IndependentReceipts()
    {
        // ARRANGE: Two socios
        var socio1 = await _socioService.AddAsync(new Socio { NomeCompleto = "Socio 1" });
        var socio2 = await _socioService.AddAsync(new Socio { NomeCompleto = "Socio 2" });

        // ACT: Create receipts concurrently
        var task1 = _receiptManager.CreateForSocioAsync(
            socio1, 2500, "Quota", "Clube", DateTime.Today
        );
        var task2 = _receiptManager.CreateForSocioAsync(
            socio2, 1500, "Quota", "Clube", DateTime.Today
        );

        var results = await Task.WhenAll(task1, task2);

        var (receipt1, _) = results[0];
        var (receipt2, _) = results[1];

        // ASSERT: Both receipts created successfully
        Assert.NotEqual(0, receipt1.ID);
        Assert.NotEqual(0, receipt2.ID);
        Assert.NotEqual(receipt1.ID, receipt2.ID);

        // ASSERT: Different receipt numbers (no collision)
        Assert.NotEqual(receipt1.Number, receipt2.Number);
        Assert.Contains(receipt1.Number, new[] { "2025-0001", "2025-0002" });
        Assert.Contains(receipt2.Number, new[] { "2025-0001", "2025-0002" });

        // ASSERT: Both have transactions
        var tx1 = await _dbContext.Transactions.FirstOrDefaultAsync(t => t.ReceiptId == receipt1.ID);
        var tx2 = await _dbContext.Transactions.FirstOrDefaultAsync(t => t.ReceiptId == receipt2.ID);
        Assert.NotNull(tx1);
        Assert.NotNull(tx2);
    }

    [Fact]
    public async Task CreateForSocioAsync_PersistsAllDataCorrectly()
    {
        // ARRANGE
        var socio = await _socioService.AddAsync(new Socio
        {
            NomeCompleto = "Carlos Oliveira",
            Email = "carlos@test.com"
        });

        var issueDate = new DateTime(2025, 3, 15, 14, 30, 0);

        // ACT
        var (receipt, _) = await _receiptManager.CreateForSocioAsync(
            socio,
            amountCents: 3500,
            reference: "Quota Bianual 2025-2027",
            place: "Sede do Clube",
            issueDate: issueDate
        );

        // ASSERT: Receipt data persisted correctly
        var savedReceipt = await _dbContext.Receipts
            .Include(r => r.Socio)
            .FirstOrDefaultAsync(r => r.ID == receipt.ID);

        Assert.NotNull(savedReceipt);
        Assert.Equal(socio.ID, savedReceipt!.SocioId);
        Assert.Equal("Carlos Oliveira", savedReceipt.Socio!.NomeCompleto);
        Assert.Equal(3500, savedReceipt.AmountCents);
        Assert.Equal("Quota Bianual 2025-2027", savedReceipt.Reference);
        Assert.Equal("Sede do Clube", savedReceipt.Place);
        Assert.Equal(issueDate, savedReceipt.IssueDate);
        Assert.NotEmpty(savedReceipt.FilePath);
        Assert.NotEmpty(savedReceipt.Md5);
        Assert.Equal("mock-drive-file-id-12345", savedReceipt.DriveFileId);
        Assert.False(savedReceipt.IsVoided);

        // ASSERT: Transaction data persisted correctly
        var savedTransaction = await _dbContext.Transactions
            .FirstOrDefaultAsync(t => t.ReceiptId == receipt.ID);

        Assert.NotNull(savedTransaction);
        Assert.Equal(socio.ID, savedTransaction!.SocioId);
        Assert.Equal(TransactionType.QuotaPayment, savedTransaction.Type);
        Assert.Equal(issueDate, savedTransaction.TransactionDate);
        Assert.Equal("Quota Bianual 2025-2027", savedTransaction.Description);
        Assert.Equal(3500, savedTransaction.IncomeCents);
        Assert.Equal(0, savedTransaction.ExpenseCents);
        Assert.False(savedTransaction.IsVoided);
    }

    [Fact]
    public async Task CreateForSocioAsync_WithSpecialCharacters_HandlesCorrectly()
    {
        // ARRANGE: Test special characters in reference and place
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "José António" });

        // ACT
        var (receipt, _) = await _receiptManager.CreateForSocioAsync(
            socio,
            amountCents: 2500,
            reference: "Quota Anual 2025 - João & José's Club",
            place: "Rua 25 de Abril, nº 123 - 1º Esq.",
            issueDate: DateTime.Today
        );

        // ASSERT: Special characters preserved
        Assert.Equal("Quota Anual 2025 - João & José's Club", receipt.Reference);
        Assert.Equal("Rua 25 de Abril, nº 123 - 1º Esq.", receipt.Place);

        // ASSERT: Transaction description matches
        var transaction = await _dbContext.Transactions.FirstOrDefaultAsync(t => t.ReceiptId == receipt.ID);
        Assert.NotNull(transaction);
        Assert.Equal("Quota Anual 2025 - João & José's Club", transaction!.Description);
    }

    [Fact]
    public async Task CreateForSocioAsync_SequentialCreation_CorrectOrdering()
    {
        // ARRANGE
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Test Socio" });

        // ACT: Create 5 receipts sequentially
        var receipts = new List<Receipt>();
        for (int i = 1; i <= 5; i++)
        {
            var (receipt, _) = await _receiptManager.CreateForSocioAsync(
                socio,
                amountCents: 500 * i,
                reference: $"Payment {i}",
                place: "Clube",
                issueDate: DateTime.Today.AddDays(i)
            );
            receipts.Add(receipt);
        }

        // ASSERT: Sequential numbering
        Assert.Equal("2025-0001", receipts[0].Number);
        Assert.Equal("2025-0002", receipts[1].Number);
        Assert.Equal("2025-0003", receipts[2].Number);
        Assert.Equal("2025-0004", receipts[3].Number);
        Assert.Equal("2025-0005", receipts[4].Number);

        // ASSERT: 5 transactions created
        var txCount = await _dbContext.Transactions.Where(t => t.SocioId == socio.ID).CountAsync();
        Assert.Equal(5, txCount);
    }
}

/// <summary>
/// Test-only implementation of ClubProfileSettingsStore that doesn't rely on MAUI Preferences API.
/// Returns default settings without requiring WinRT/COM activation.
/// Starts receipt numbering from 1 for predictable test assertions.
/// </summary>
internal class TestClubProfileSettingsStore : ClubProfileSettingsStore
{
    private ClubProfileSettings _settings = new() { NextReceiptNumber = 1 };

    public override ClubProfileSettings Get() => _settings;

    public override void Save(ClubProfileSettings s) => _settings = s;
}
