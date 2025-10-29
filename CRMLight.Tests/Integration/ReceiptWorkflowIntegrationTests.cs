using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Services.Pdf;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests for Receipt Generation workflows.
/// These tests verify the complete receipt generation process including:
/// - Receipt record creation
/// - Transaction creation
/// - Receipt numbering
/// - PDF generation (mocked)
/// - Voiding receipts
/// 
/// IMPORTANT: Financial workflows are still under active development.
/// When these tests fail, they reveal THREE types of findings:
/// 1. BUGS - Something implemented incorrectly
/// 2. GAPS - Features not yet implemented
/// 3. IMPROVEMENTS - Opportunities to enhance the workflow
/// 
/// Use test failures as design feedback, not just error detection.
/// </summary>
public class ReceiptWorkflowIntegrationTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly ReceiptService _receiptService;
    private readonly TransactionService _transactionService;
    private readonly PersonService _personService;

    public ReceiptWorkflowIntegrationTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        
        var receiptRepo = new GenericRepository<Receipt>(_dbContext);
        _receiptService = new ReceiptService(_dbContext, receiptRepo, new TransactionService(_dbContext));
        _transactionService = new TransactionService(_dbContext);
        
        var personRepo = new GenericRepository<Person>(_dbContext);
        _personService = new PersonService(personRepo);
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task CreateReceipt_ForSocio_CreatesReceiptRecord()
    {
        // ARRANGE: Create a socio
        var socio = new Socio
        {
            NomeCompleto = "João Silva",
            Email = "joao@test.com"
        };
        await _socioService.AddAsync(socio);

        // ACT: Create receipt record (simulating manual receipt creation)
        var receipt = new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0001",
            IssueDate = DateTime.Today,
            AmountCents = 2500, // €25.00
            Reference = "Quota Anual 2025",
            Place = "Clube dos Corredores",
            FilePath = "/receipts/2025-0001.pdf" // Mock path
        };
        var created = await _receiptService.AddAsync(receipt);

        // ASSERT: Receipt created with correct data
        Assert.NotEqual(0, created.ID);
        Assert.Equal(socio.ID, created.SocioId);
        Assert.Equal("2025-0001", created.Number);
        Assert.Equal(2500, created.AmountCents);
        Assert.Equal("Quota Anual 2025", created.Reference);
        Assert.False(created.IsVoided);

        // ASSERT: Receipt persisted to database
        var saved = await _dbContext.Receipts.FindAsync(created.ID);
        Assert.NotNull(saved);
        Assert.Equal("João Silva", (await _dbContext.Socios.FindAsync(saved!.SocioId))!.NomeCompleto);
    }

    [Fact]
    public async Task CreateReceipt_WithTransaction_LinksCorrectly()
    {
        // ARRANGE: Create socio and receipt
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Maria Santos" });
        var receipt = await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0002",
            IssueDate = DateTime.Today,
            AmountCents = 1500, // €15.00
            Reference = "Quota Semestral",
            Place = "Clube",
            FilePath = "/receipts/2025-0002.pdf"
        });

        // ACT: Create transaction linked to receipt (simulates what ReceiptManager does)
        var transaction = await _transactionService.CreateTransactionAsync(new Transaction
        {
            TransactionDate = receipt.IssueDate,
            Type = TransactionType.QuotaPayment,
            Description = $"Recibo {receipt.Number} - {receipt.Reference}",
            IncomeCents = receipt.AmountCents,
            ExpenseCents = 0,
            ReceiptId = receipt.ID,
            SocioId = socio.ID,
            PaymentMethod = "MBWay"
        });

        // ASSERT: Transaction created correctly
        Assert.NotEqual(0, transaction.ID);
        Assert.Equal(receipt.ID, transaction.ReceiptId);
        Assert.Equal(socio.ID, transaction.SocioId);
        Assert.Equal(TransactionType.QuotaPayment, transaction.Type);
        Assert.Equal(1500, transaction.IncomeCents);
        Assert.Equal(0, transaction.ExpenseCents);
        Assert.Equal(1500, transaction.NetAmountCents);

        // ASSERT: Can navigate from transaction to receipt
        var txWithReceipt = await _dbContext.Transactions
            .Include(t => t.Receipt)
            .FirstOrDefaultAsync(t => t.ID == transaction.ID);
        Assert.NotNull(txWithReceipt);
        Assert.NotNull(txWithReceipt!.Receipt);
        Assert.Equal("2025-0002", txWithReceipt.Receipt!.Number);
    }

    [Fact]
    public async Task GetNextReceiptNumber_FirstOfYear_Returns0001()
    {
        // ACT: Get first receipt number for 2025
        var number = await _receiptService.GetNextReceiptNumberAsync(2025);

        // ASSERT: Should be 2025-0001
        Assert.Equal("2025-0001", number);
    }

    [Fact]
    public async Task GetNextReceiptNumber_AfterExisting_IncrementsCorrectly()
    {
        // ARRANGE: Create 3 receipts for 2025
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Test Socio" });
        
        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0001",
            IssueDate = new DateTime(2025, 1, 15),
            AmountCents = 1000,
            Reference = "Test 1",
            Place = "Clube",
            FilePath = "/receipts/2025-0001.pdf"
        });

        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0002",
            IssueDate = new DateTime(2025, 2, 20),
            AmountCents = 1000,
            Reference = "Test 2",
            Place = "Clube",
            FilePath = "/receipts/2025-0002.pdf"
        });

        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0003",
            IssueDate = new DateTime(2025, 3, 10),
            AmountCents = 1000,
            Reference = "Test 3",
            Place = "Clube",
            FilePath = "/receipts/2025-0003.pdf"
        });

        // ACT: Get next receipt number
        var nextNumber = await _receiptService.GetNextReceiptNumberAsync(2025);

        // ASSERT: Should be 2025-0004
        Assert.Equal("2025-0004", nextNumber);
    }

    [Fact]
    public async Task GetNextReceiptNumber_DifferentYears_IndependentSequences()
    {
        // ARRANGE: Create receipts in 2024 and 2025
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Test Socio" });
        
        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2024-0005",
            IssueDate = new DateTime(2024, 12, 31),
            AmountCents = 1000,
            Reference = "Test 2024",
            Place = "Clube",
            FilePath = "/receipts/2024-0005.pdf"
        });

        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0001",
            IssueDate = new DateTime(2025, 1, 1),
            AmountCents = 1000,
            Reference = "Test 2025",
            Place = "Clube",
            FilePath = "/receipts/2025-0001.pdf"
        });

        // ACT: Get next for each year
        var next2024 = await _receiptService.GetNextReceiptNumberAsync(2024);
        var next2025 = await _receiptService.GetNextReceiptNumberAsync(2025);

        // ASSERT: Each year has independent sequence
        Assert.Equal("2024-0006", next2024);
        Assert.Equal("2025-0002", next2025);
    }

    [Fact]
    public async Task VoidReceipt_MarksReceiptAsVoided()
    {
        // ARRANGE: Create receipt
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Pedro Costa" });
        var receipt = await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0010",
            IssueDate = DateTime.Today,
            AmountCents = 2500,
            Reference = "Quota Anual",
            Place = "Clube",
            FilePath = "/receipts/2025-0010.pdf"
        });

        // ACT: Void the receipt
        var voided = await _receiptService.MarkVoidedAsync(receipt.ID, "Duplicate payment");

        // ASSERT: Receipt marked as voided
        Assert.NotNull(voided);
        Assert.True(voided!.IsVoided);

        // ASSERT: Changes persisted
        var fromDb = await _dbContext.Receipts.FindAsync(receipt.ID);
        Assert.NotNull(fromDb);
        Assert.True(fromDb!.IsVoided);
    }

    [Fact]
    public async Task VoidReceipt_WithLinkedTransaction_VoidsTransaction()
    {
        // ARRANGE: Create receipt with transaction
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Ana Silva" });
        var receipt = await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0011",
            IssueDate = DateTime.Today,
            AmountCents = 1500,
            Reference = "Quota Semestral",
            Place = "Clube",
            FilePath = "/receipts/2025-0011.pdf"
        });

        var transaction = await _transactionService.CreateTransactionAsync(new Transaction
        {
            TransactionDate = receipt.IssueDate,
            Type = TransactionType.QuotaPayment,
            Description = $"Recibo {receipt.Number}",
            IncomeCents = receipt.AmountCents,
            ExpenseCents = 0,
            ReceiptId = receipt.ID,
            SocioId = socio.ID
        });

        // ACT: Void the receipt (should void transaction too)
        await _receiptService.MarkVoidedAsync(receipt.ID, "Member cancelled");

        // ASSERT: Transaction also voided
        var txFromDb = await _dbContext.Transactions.FindAsync(transaction.ID);
        Assert.NotNull(txFromDb);
        Assert.True(txFromDb!.IsVoided);
        Assert.Equal("Member cancelled", txFromDb.VoidedReason);
        Assert.NotNull(txFromDb.VoidedAt);
    }

    [Fact]
    public async Task FindSimilarReceipt_WithMatchingData_ReturnsExisting()
    {
        // ARRANGE: Create a receipt
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Carlos Oliveira" });
        var existingReceipt = await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0020",
            IssueDate = new DateTime(2025, 5, 15),
            AmountCents = 2500,
            Reference = "Quota Anual 2025",
            Place = "Clube",
            FilePath = "/receipts/2025-0020.pdf"
        });

        // ACT: Search for similar receipt
        var found = await _receiptService.FindSimilarAsync(
            socioId: socio.ID,
            amountCents: 2500,
            reference: "Quota Anual 2025",
            issueDate: new DateTime(2025, 5, 15)
        );

        // ASSERT: Found the existing receipt
        Assert.NotNull(found);
        Assert.Equal(existingReceipt.ID, found!.ID);
        Assert.Equal(existingReceipt.Number, found.Number);
    }

    [Fact]
    public async Task FindSimilarReceipt_WithDifferentAmount_ReturnsNull()
    {
        // ARRANGE: Create a receipt
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Luís Martins" });
        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0021",
            IssueDate = new DateTime(2025, 6, 1),
            AmountCents = 2500,
            Reference = "Quota Anual",
            Place = "Clube",
            FilePath = "/receipts/2025-0021.pdf"
        });

        // ACT: Search with different amount
        var found = await _receiptService.FindSimilarAsync(
            socioId: socio.ID,
            amountCents: 1500, // Different amount
            reference: "Quota Anual",
            issueDate: new DateTime(2025, 6, 1)
        );

        // ASSERT: Should not find it (amount differs)
        Assert.Null(found);
    }

    [Fact]
    public async Task GetReceiptsBySocio_ReturnsAllSocioReceipts()
    {
        // ARRANGE: Create socio with multiple receipts
        var socio1 = await _socioService.AddAsync(new Socio { NomeCompleto = "Socio 1" });
        var socio2 = await _socioService.AddAsync(new Socio { NomeCompleto = "Socio 2" });

        // Add 3 receipts for socio1
        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio1.ID,
            Number = "2025-0030",
            IssueDate = new DateTime(2025, 1, 1),
            AmountCents = 1500,
            Reference = "Quota Jan",
            Place = "Clube",
            FilePath = "/receipts/2025-0030.pdf"
        });

        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio1.ID,
            Number = "2025-0031",
            IssueDate = new DateTime(2025, 6, 1),
            AmountCents = 1500,
            Reference = "Quota Jun",
            Place = "Clube",
            FilePath = "/receipts/2025-0031.pdf"
        });

        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio1.ID,
            Number = "2025-0032",
            IssueDate = new DateTime(2025, 12, 1),
            AmountCents = 1500,
            Reference = "Quota Dec",
            Place = "Clube",
            FilePath = "/receipts/2025-0032.pdf"
        });

        // Add 1 receipt for socio2 (should not appear in socio1's results)
        await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio2.ID,
            Number = "2025-0033",
            IssueDate = new DateTime(2025, 3, 1),
            AmountCents = 2500,
            Reference = "Quota",
            Place = "Clube",
            FilePath = "/receipts/2025-0033.pdf"
        });

        // ACT: Get receipts for socio1
        var receipts = await _receiptService.GetBySocioAsync(socio1.ID);

        // ASSERT: Only socio1's 3 receipts returned
        Assert.Equal(3, receipts.Count);
        Assert.All(receipts, r => Assert.Equal(socio1.ID, r.SocioId));
        
        // ASSERT: Ordered by ID descending (most recent first)
        Assert.True(receipts[0].ID > receipts[1].ID);
        Assert.True(receipts[1].ID > receipts[2].ID);
    }

    [Fact]
    public async Task ReceiptAudit_CreatesAuditTrail()
    {
        // ARRANGE: Create receipt
        var socio = await _socioService.AddAsync(new Socio { NomeCompleto = "Test Socio" });
        var receipt = await _receiptService.AddAsync(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0040",
            IssueDate = DateTime.Today,
            AmountCents = 2500,
            Reference = "Test Receipt",
            Place = "Clube",
            FilePath = "/receipts/2025-0040.pdf"
        });

        // ACT: Add audit entries
        await _receiptService.AddAuditAsync(receipt.ID, "Generated", "Initial creation");
        await _receiptService.AddAuditAsync(receipt.ID, "Downloaded", "User downloaded PDF");
        await _receiptService.AddAuditAsync(receipt.ID, "Regenerated", "PDF regenerated");

        // ASSERT: Audit entries created
        var audits = await _dbContext.ReceiptAudits
            .Where(a => a.ReceiptId == receipt.ID)
            .OrderBy(a => a.CreatedUtc)
            .ToListAsync();

        Assert.Equal(3, audits.Count);
        Assert.Equal("Generated", audits[0].Action);
        Assert.Equal("Downloaded", audits[1].Action);
        Assert.Equal("Regenerated", audits[2].Action);
        Assert.True(audits[0].CreatedUtc > DateTime.MinValue);
        Assert.True(audits[1].CreatedUtc > DateTime.MinValue);
        Assert.True(audits[2].CreatedUtc > DateTime.MinValue);
    }
}
