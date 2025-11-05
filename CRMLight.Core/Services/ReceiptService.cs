using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

public class ReceiptService(AppDbContext db, IGenericRepository<Receipt> repo, TransactionService transactionService, ILogger<ReceiptService>? logger = null)
{
    private readonly AppDbContext _db = db;
    private readonly IGenericRepository<Receipt> _repo = repo;
    private readonly TransactionService _transactionService = transactionService;
    private readonly ILogger<ReceiptService>? _logger = logger;

    public async Task<string> GetNextReceiptNumberAsync(int year, CancellationToken ct = default)
    {
        var prefix = $"{year}-";
        var lastForYear = await _db.Receipts
            .AsNoTracking()
            .Where(r => r.Number.StartsWith(prefix))
            .OrderByDescending(r => r.Number)
            .Select(r => r.Number)
            .FirstOrDefaultAsync(ct);

        int nextSeq = 1;
        if (!string.IsNullOrWhiteSpace(lastForYear) && lastForYear.Length > prefix.Length)
        {
            var part = lastForYear[prefix.Length..];
            if (int.TryParse(part, out var n)) nextSeq = n + 1;
        }

        var number = $"{prefix}{nextSeq:0000}";
        _logger?.LogInformation("Generated receipt number {Number}", number);
        return number;
    }

    public async Task<Receipt> AddAsync(Receipt r)
    {
        try
        {
            return await _repo.CreateAsync(r);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
        {
            try
            {
                var added = _db.ChangeTracker.Entries()
                    .Where(e => e.State == Microsoft.EntityFrameworkCore.EntityState.Added)
                    .Select(e => e.Entity.GetType().Name)
                    .ToList();
                _logger?.LogError(ex, "Failed to save Receipt. Pending added entities in tracker: {Entities}", string.Join(", ", added));
            }
            catch { }
            throw;
        }
    }

    public async Task<(Receipt receipt, bool wasUpdated)> UpdateAsync(Receipt r) => await _repo.UpdateAsync(r);

    public async Task<Receipt?> GetByIdAsync(int id) => await _repo.GetByIdAsync(id);

    public async Task<List<Receipt>> GetByPersonAsync(int personId, CancellationToken ct = default)
    {
        return await _db.Receipts
            .AsNoTracking()
            .Include(r => r.Attachment)
            .Where(r => r.PersonId == personId)
            .OrderByDescending(r => r.ID)
            .ToListAsync(ct);
    }

    public async Task<Dictionary<int, List<Receipt>>> GetByPersonIdsAsync(IEnumerable<int> personIds, CancellationToken ct = default)
    {
        var ids = personIds.Distinct().ToList();
        var list = await _db.Receipts.AsNoTracking()
            .Include(r => r.Attachment)
            .Where(r => r.PersonId.HasValue && ids.Contains(r.PersonId.Value))
            .ToListAsync(ct);
        return list.Where(r => r.PersonId.HasValue).GroupBy(r => r.PersonId!.Value).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.ID).ToList());
    }

    public async Task<List<Receipt>> GetAllWithPersonAsync(CancellationToken ct = default)
    {
        return await _db.Receipts
            .AsNoTracking()
            .Include(r => r.Person)
            .Include(r => r.Attachment)
            .OrderByDescending(r => r.ID)
            .ToListAsync(ct);
    }

    public async Task<Receipt?> GetWithPersonAsync(int id, CancellationToken ct = default)
    {
        return await _db.Receipts
            .AsNoTracking()
            .Include(r => r.Person)
            .Include(r => r.Attachment)
            .FirstOrDefaultAsync(r => r.ID == id, ct);
    }

    public async Task<Receipt?> FindSimilarAsync(int personId, int amountCents, string reference, DateTime issueDate, CancellationToken ct = default)
    {
        var refNorm = (reference ?? string.Empty).Trim();
        var date = issueDate.Date;
        return await _db.Receipts.AsNoTracking()
            .Where(r => r.PersonId == personId
                        && r.AmountCents == amountCents
                        && (r.Reference ?? "").Trim() == refNorm
                        && r.IssueDate.Date == date)
            .OrderByDescending(r => r.ID)
            .FirstOrDefaultAsync(ct);
    }

    public async Task AddAuditAsync(int receiptId, string action, string? details = null, CancellationToken ct = default)
    {
        var entry = new ReceiptAudit { ReceiptId = receiptId, Action = action, Details = details, CreatedUtc = DateTime.UtcNow };
        _db.ReceiptAudits.Add(entry);
        await _db.SaveChangesAsync(ct);
        _logger?.LogInformation("Receipt audit: {Action} for receipt {ReceiptId} - {Details}", action, receiptId, details);
    }

    public async Task<Receipt?> MarkVoidedAsync(int id, string? reason = null, CancellationToken ct = default)
    {
        var receipt = await _db.Receipts.FirstOrDefaultAsync(r => r.ID == id, ct);
        if (receipt is null) return null;
        if (!receipt.IsVoided)
        {
            receipt.IsVoided = true;

            // Also void the associated transaction if it exists
            var transaction = await _db.Transactions.FirstOrDefaultAsync(t => t.ReceiptId == id, ct);
            if (transaction != null)
            {
                await _transactionService.VoidTransactionAsync(transaction.ID, reason ?? "Receipt voided");
            }

            await _db.SaveChangesAsync(ct);
            await AddAuditAsync(receipt.ID, "Voided", reason, ct);
            _logger?.LogWarning("Receipt {Number} (ID={Id}) marked as voided. Reason: {Reason}", receipt.Number, receipt.ID, reason);
        }
        return receipt;
    }

    // Person-based methods
    public async Task<Receipt?> FindSimilarForPersonAsync(int personId, int amountCents, string reference, DateTime issueDate, CancellationToken ct = default)
    {
        var refNorm = (reference ?? string.Empty).Trim();
        var date = issueDate.Date;
        return await _db.Receipts.AsNoTracking()
            .Include(r => r.Attachment)
            .Where(r => r.PersonId == personId
                        && r.AmountCents == amountCents
                        && (r.Reference ?? "").Trim() == refNorm
                        && r.IssueDate.Date == date
                        && !r.IsVoided) // CRITICAL: Exclude voided receipts from similarity check
            .OrderByDescending(r => r.ID)
            .FirstOrDefaultAsync(ct);
    }
}
