using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class ReceiptServiceTests
{
    [Fact]
    public async Task GetNextReceiptNumber_IncrementsWithinYear()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Receipt>(db);
        var service = new ReceiptService(db, repo, new TransactionService(db));

        var person = new Person { NomeCompleto = "Tester", Status = PersonStatus.Socio };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        // Create receipts with attachments
        var att1 = new Attachment { Type = AttachmentType.Receipt, FileName = "a.pdf", FilePath = "a.pdf", ContentType = "application/pdf" };
        var att2 = new Attachment { Type = AttachmentType.Receipt, FileName = "b.pdf", FilePath = "b.pdf", ContentType = "application/pdf" };
        db.Attachments.AddRange(att1, att2);
        await db.SaveChangesAsync();

        db.Receipts.AddRange(
            new Receipt { PersonId = person.ID, Number = "2025-0001", IssueDate = new DateTime(2025, 1, 10), AmountCents = 1000, Place = "X", AttachmentId = att1.ID },
            new Receipt { PersonId = person.ID, Number = "2025-0002", IssueDate = new DateTime(2025, 2, 11), AmountCents = 1000, Place = "X", AttachmentId = att2.ID }
        );
        await db.SaveChangesAsync();

        var num = await service.GetNextReceiptNumberAsync(2025);
        Assert.Equal("2025-0003", num);
    }

    [Fact]
    public async Task GetNextReceiptNumber_ResetsNewYear()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Receipt>(db);
        var service = new ReceiptService(db, repo, new TransactionService(db));

        var person = new Person { NomeCompleto = "Tester", Status = PersonStatus.Socio };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var att = new Attachment { Type = AttachmentType.Receipt, FileName = "a.pdf", FilePath = "a.pdf", ContentType = "application/pdf" };
        db.Attachments.Add(att);
        await db.SaveChangesAsync();

        db.Receipts.Add(new Receipt { PersonId = person.ID, Number = "2024-0050", IssueDate = new DateTime(2024, 12, 31), AmountCents = 1000, Place = "X", AttachmentId = att.ID });
        await db.SaveChangesAsync();

        var num = await service.GetNextReceiptNumberAsync(2025);
        Assert.Equal("2025-0001", num);
    }
}