using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests validating that deleting a Person PRESERVES all related financial data.
///
/// CRITICAL REQUIREMENT: Person deletion must be SOFT DELETE (only sets DeletedAt timestamp).
/// All receipts, transactions, and event participants MUST be preserved for audit trail.
///
/// Database FK Constraints:
/// - Receipt → Person: SetNull (PersonId becomes null, receipt preserved)
/// - Transaction → Person: SetNull (PersonId becomes null, transaction preserved)
/// - EventoPerson → Person: NoAction (participant records preserved)
///
/// This prevents data loss and maintains financial integrity when a person is removed.
/// </summary>
public partial class PersonDeletionDataPreservationTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;

    public PersonDeletionDataPreservationTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Test: Deleting a person is SOFT DELETE (sets DeletedAt timestamp)
    /// Critical: Person record remains in database for audit trail
    /// </summary>
    [Fact]
    public async Task DeletePerson_IsSoftDelete_PreservesPersonRecord()
    {
        // Arrange
        var personRepo = new GenericRepository<Person>(_dbContext);
        var personService = new PersonService(personRepo, _dbContext, NullLogger<PersonService>.Instance);

        var person = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "Maria Santos",
            Status = PersonStatus.Socio,
            Email = "maria@example.com"
        });

        var personId = person.ID;

        // Act: Delete the person
        var deleted = await personService.DeletePersonAsync(personId);

        // Assert: DeletePersonAsync returns the deleted person
        Assert.NotNull(deleted);
        Assert.Equal(personId, deleted.ID);

        // Assert: Person has DeletedAt timestamp set (soft delete)
        Assert.NotNull(deleted.DeletedAt);
        Assert.Equal("System", deleted.DeletedBy);

        // Assert: Person still exists in database (use IgnoreQueryFilters to see soft-deleted records)
        var personInDb = await _dbContext.Persons
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.ID == personId);

        Assert.NotNull(personInDb);
        Assert.NotNull(personInDb.DeletedAt);
        Assert.Equal("Maria Santos", personInDb.NomeCompleto); // All data preserved
    }

    /// <summary>
    /// Test: Soft-deleting a person preserves all receipts with PersonId intact for audit trail
    /// Critical: Receipts must remain in system; PersonId allows name lookup via IgnoreQueryFilters
    /// </summary>
    [Fact]
    public async Task DeletePerson_PreservesReceipts_MaintainsPersonIdForAudit()
    {
        // Arrange
        var personRepo = new GenericRepository<Person>(_dbContext);
        var personService = new PersonService(personRepo, _dbContext, NullLogger<PersonService>.Instance);

        var person = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "João Silva",
            Status = PersonStatus.Socio,
            Email = "joao@example.com"
        });

        // Create receipts directly in database (using actual Receipt model properties)
        var att1 = new Attachment { Type = AttachmentType.Receipt, FileName = "2025-001.pdf", FilePath = "/receipts/2025-001.pdf", ContentType = "application/pdf" };
        var att2 = new Attachment { Type = AttachmentType.Receipt, FileName = "2025-002.pdf", FilePath = "/receipts/2025-002.pdf", ContentType = "application/pdf" };
        _dbContext.Attachments.AddRange(att1, att2);
        await _dbContext.SaveChangesAsync();

        var receipt1 = new Receipt
        {
            PersonId = person.ID,
            AmountCents = 5000, // €50.00
            Number = "2025/001",
            IssueDate = DateTime.Today.AddDays(-10),
            AttachmentId = att1.ID,
            Reference = "Annual Quota 2025",
            Place = "Porto"
        };
        _dbContext.Receipts.Add(receipt1);

        var receipt2 = new Receipt
        {
            PersonId = person.ID,
            AmountCents = 1000, // €10.00
            Number = "2025/002",
            IssueDate = DateTime.Today.AddDays(-5),
            AttachmentId = att2.ID,
            Reference = "Event Registration",
            Place = "Porto"
        };
        _dbContext.Receipts.Add(receipt2);
        await _dbContext.SaveChangesAsync();

        var receipt1Id = receipt1.ID;
        var receipt2Id = receipt2.ID;

        // Act: Delete the person
        await personService.DeletePersonAsync(person.ID);

        // Assert: Receipts still exist (NOT cascade deleted)
        var receipt1AfterDelete = await _dbContext.Receipts.Include(r => r.Attachment).FirstOrDefaultAsync(r => r.ID == receipt1Id);
        var receipt2AfterDelete = await _dbContext.Receipts.Include(r => r.Attachment).FirstOrDefaultAsync(r => r.ID == receipt2Id);

        Assert.NotNull(receipt1AfterDelete);
        Assert.NotNull(receipt2AfterDelete);

        // Assert: PersonId UNCHANGED after soft delete (maintains audit trail and allows person name lookup)
        // FK SetNull only applies on hard delete. Soft delete just sets Person.DeletedAt timestamp.
        // This is correct: UI can still show person name by querying Person with IgnoreQueryFilters()
        Assert.Equal(person.ID, receipt1AfterDelete.PersonId);
        Assert.Equal(person.ID, receipt2AfterDelete.PersonId);

        // Assert: All receipt data preserved
        Assert.Equal("2025/001", receipt1AfterDelete.Number);
        Assert.Equal(5000, receipt1AfterDelete.AmountCents);
        Assert.Equal("Annual Quota 2025", receipt1AfterDelete.Reference);
        Assert.Equal("/receipts/2025-001.pdf", receipt1AfterDelete.Attachment?.FilePath);

        Assert.Equal("2025/002", receipt2AfterDelete.Number);
        Assert.Equal(1000, receipt2AfterDelete.AmountCents);
        Assert.Equal("Event Registration", receipt2AfterDelete.Reference);
    }

    /// <summary>
    /// Test: Soft-deleting a person preserves all transactions with PersonId intact
    /// Critical: Balance page must continue showing accurate totals; PersonId enables audit
    /// </summary>
    [Fact]
    public async Task DeletePerson_PreservesTransactions_MaintainsPersonIdForAudit()
    {
        // Arrange
        var personRepo = new GenericRepository<Person>(_dbContext);
        var personService = new PersonService(personRepo, _dbContext, NullLogger<PersonService>.Instance);
        var transactionService = new TransactionService(_dbContext);

        var person = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "Ana Costa",
            Status = PersonStatus.Socio,
            Email = "ana@example.com"
        });

        // Create transactions for this person
        var transaction1 = new Transaction
        {
            PersonId = person.ID,
            TransactionDate = DateTime.Today.AddDays(-15),
            Type = TransactionType.QuotaPayment,
            IncomeCents = 5000, // €50.00
            ExpenseCents = 0,
            Description = "Annual Quota Payment"
        };
        await transactionService.CreateTransactionAsync(transaction1);

        var transaction2 = new Transaction
        {
            PersonId = person.ID,
            TransactionDate = DateTime.Today.AddDays(-7),
            Type = TransactionType.EventIncome,
            IncomeCents = 1000, // €10.00
            ExpenseCents = 0,
            Description = "Event Registration Fee"
        };
        await transactionService.CreateTransactionAsync(transaction2);

        var transaction1Id = transaction1.ID;
        var transaction2Id = transaction2.ID;

        // Count transactions before deletion
        var transactionCountBefore = await _dbContext.Transactions
            .Where(t => !t.IsVoided)
            .CountAsync();

        // Act: Delete the person
        await personService.DeletePersonAsync(person.ID);

        // Assert: Transactions still exist (NOT cascade deleted)
        var transaction1AfterDelete = await _dbContext.Transactions.FindAsync(transaction1Id);
        var transaction2AfterDelete = await _dbContext.Transactions.FindAsync(transaction2Id);

        Assert.NotNull(transaction1AfterDelete);
        Assert.NotNull(transaction2AfterDelete);

        // Assert: PersonId UNCHANGED after soft delete (maintains audit trail)
        // FK SetNull only applies on hard delete. Soft delete just sets Person.DeletedAt timestamp.
        Assert.Equal(person.ID, transaction1AfterDelete.PersonId);
        Assert.Equal(person.ID, transaction2AfterDelete.PersonId);

        // Assert: All transaction data preserved
        Assert.Equal(TransactionType.QuotaPayment, transaction1AfterDelete.Type);
        Assert.Equal(5000, transaction1AfterDelete.IncomeCents);
        Assert.Equal("Annual Quota Payment", transaction1AfterDelete.Description);

        Assert.Equal(TransactionType.EventIncome, transaction2AfterDelete.Type);
        Assert.Equal(1000, transaction2AfterDelete.IncomeCents);
        Assert.Equal("Event Registration Fee", transaction2AfterDelete.Description);

        // Assert: Transaction count unchanged (transactions preserved)
        var transactionCountAfter = await _dbContext.Transactions
            .Where(t => !t.IsVoided)
            .CountAsync();
        Assert.Equal(transactionCountBefore, transactionCountAfter);
    }

    /// <summary>
    /// Test: Soft-deleting a person with receipts AND transactions preserves both with PersonId intact
    /// Critical: Complete financial audit trail must be maintained; PersonId enables historical lookups
    /// </summary>
    [Fact]
    public async Task DeletePerson_WithReceiptsAndTransactions_PreservesBothWithPersonId()
    {
        // Arrange
        var personRepo = new GenericRepository<Person>(_dbContext);
        var personService = new PersonService(personRepo, _dbContext, NullLogger<PersonService>.Instance);
        var transactionService = new TransactionService(_dbContext);

        var person = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "Pedro Oliveira",
            Status = PersonStatus.Socio,
            Email = "pedro@example.com"
        });

        // Create receipt with linked transaction (realistic scenario)
        var att = new Attachment { Type = AttachmentType.Receipt, FileName = "2025-010.pdf", FilePath = "/receipts/2025-010.pdf", ContentType = "application/pdf" };
        _dbContext.Attachments.Add(att);
        await _dbContext.SaveChangesAsync();

        var receipt = new Receipt
        {
            PersonId = person.ID,
            AmountCents = 5000,
            Number = "2025/010",
            IssueDate = DateTime.Today.AddDays(-30),
            AttachmentId = att.ID,
            Reference = "Annual Quota 2025",
            Place = "Porto"
        };
        _dbContext.Receipts.Add(receipt);
        await _dbContext.SaveChangesAsync();

        var transaction = new Transaction
        {
            PersonId = person.ID,
            ReceiptId = receipt.ID, // Linked to receipt
            TransactionDate = receipt.IssueDate,
            Type = TransactionType.QuotaPayment,
            IncomeCents = 5000,
            ExpenseCents = 0,
            Description = "Annual Quota Payment - Receipt 2025/010"
        };
        await transactionService.CreateTransactionAsync(transaction);

        var receiptId = receipt.ID;
        var transactionId = transaction.ID;

        // Count both before deletion
        var receiptCountBefore = await _dbContext.Receipts.CountAsync();
        var transactionCountBefore = await _dbContext.Transactions.Where(t => !t.IsVoided).CountAsync();

        // Act: Delete the person
        await personService.DeletePersonAsync(person.ID);

        // Assert: Receipt still exists with PersonId UNCHANGED (soft delete)
        var receiptAfter = await _dbContext.Receipts.FindAsync(receiptId);
        Assert.NotNull(receiptAfter);
        Assert.Equal(person.ID, receiptAfter.PersonId); // Soft delete preserves PersonId
        Assert.Equal("2025/010", receiptAfter.Number);
        Assert.Equal(5000, receiptAfter.AmountCents);

        // Assert: Transaction still exists with PersonId UNCHANGED (soft delete)
        var transactionAfter = await _dbContext.Transactions.FindAsync(transactionId);
        Assert.NotNull(transactionAfter);
        Assert.Equal(person.ID, transactionAfter.PersonId); // Soft delete preserves PersonId
        Assert.Equal(5000, transactionAfter.IncomeCents);

        // Assert: Receipt-Transaction link preserved (ReceiptId still set)
        Assert.Equal(receiptId, transactionAfter.ReceiptId);

        // Assert: Counts unchanged (both preserved)
        var receiptCountAfter = await _dbContext.Receipts.CountAsync();
        var transactionCountAfter = await _dbContext.Transactions.Where(t => !t.IsVoided).CountAsync();
        Assert.Equal(receiptCountBefore, receiptCountAfter);
        Assert.Equal(transactionCountBefore, transactionCountAfter);
    }

    /// <summary>
    /// Test: Soft-deleted person is excluded from normal queries
    /// Critical: Deleted persons should not appear in UI unless explicitly queried
    /// </summary>
    [Fact]
    public async Task DeletePerson_ExcludedFromNormalQueries_ButVisibleWithIgnoreQueryFilters()
    {
        // Arrange
        var personRepo = new GenericRepository<Person>(_dbContext);
        var personService = new PersonService(personRepo, _dbContext, NullLogger<PersonService>.Instance);

        var person = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "Clara Mendes",
            Status = PersonStatus.Socio,
            Email = "clara@example.com"
        });

        var personId = person.ID;

        // Assert: Person appears in normal query before deletion
        var allPersonsBefore = await personService.GetAllPersonsAsync();
        Assert.Contains(allPersonsBefore, p => p.ID == personId);

        // Act: Delete the person
        await personService.DeletePersonAsync(personId);

        // Assert: Person does NOT appear in normal query after deletion
        var allPersonsAfter = await personService.GetAllPersonsAsync();
        Assert.DoesNotContain(allPersonsAfter, p => p.ID == personId);

        // Assert: Person IS visible with IgnoreQueryFilters (for admin/audit purposes)
        var deletedPerson = await _dbContext.Persons
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.ID == personId);

        Assert.NotNull(deletedPerson);
        Assert.NotNull(deletedPerson.DeletedAt);
        Assert.Equal("Clara Mendes", deletedPerson.NomeCompleto);
    }
}