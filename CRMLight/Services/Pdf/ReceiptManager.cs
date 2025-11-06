using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Core.Utils;
using CRMLight.Core.Data;
using CRMLight.Services.GoogleDrive;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Linq;

namespace CRMLight.Services.Pdf;

public class ReceiptManager(
    IReceiptPdfService pdf,
    ReceiptService receipts,
    PersonService persons,
    GoogleDriveBackupService drive,
    ReceiptNumberService numberService,
    CRMLight.Core.Services.TransactionService transactions,
    AppDbContext dbContext,
    ILogger<ReceiptManager>? logger = null)
{
    private readonly IReceiptPdfService _pdf = pdf;
    private readonly ReceiptService _receipts = receipts;
    private readonly PersonService _persons = persons;
    private readonly GoogleDriveBackupService _drive = drive;
    private readonly ReceiptNumberService _numberService = numberService;
    private readonly CRMLight.Core.Services.TransactionService _transactions = transactions;
    private readonly AppDbContext _dbContext = dbContext;
    private readonly ILogger<ReceiptManager>? _logger = logger;

    public async Task<(Receipt receipt, string filePath)> CreateForSocioAsync(
        Person person,
        int amountCents,
        string reference,
        string place,
        DateTime issueDate,
        bool forceNew = false,
        CancellationToken ct = default)
    {
        if (!forceNew)
        {
            // Idempotency: do not create duplicates for same person/date/amount/reference
            var existing = await _receipts.FindSimilarForPersonAsync(person.ID, amountCents, reference, issueDate, ct);
            if (existing is not null && existing.Attachment != null && File.Exists(existing.Attachment.FilePath))
            {
                _logger?.LogInformation("Using existing receipt {Number} for person {PersonId}", existing.Number, person.ID);
                return (existing, existing.Attachment.FilePath);
            }
        }

        var number = await _numberService.GetNextReceiptNumberAsync(issueDate.Year, ct);

        // Create receipt record first to get an ID
        var rec = new Receipt
        {
            PersonId = person.ID,
            Number = number,
            IssueDate = issueDate,
            AmountCents = amountCents,
            Reference = reference,
            Place = place
        };

        rec = await _receipts.AddAsync(rec);

        // Now generate PDF with the receipt ID
        var req = new ReceiptPdfService.ReceiptRequest(
            Person: person,
            AmountCents: amountCents,
            Reference: reference,
            Place: place,
            IssueDate: issueDate,
            ReceiptNumber: number,
            ReceiptId: rec.ID
        );

        var path = await _pdf.GenerateSocioReceiptAsync(req, ct);

        // Compute MD5 for integrity verification
        string? md5Hash = null;
        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            md5Hash = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for receipt {ReceiptId}", rec.ID);
        }

        // Upload to Drive
        string? driveFileId = null;
        try
        {
            driveFileId = await _drive.UploadAttachmentAsync(path, ["Receipts", issueDate.Year.ToString()], ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload receipt to Drive. Proceeding without Drive ID.");
        }

        // Create Attachment record
        var attachment = await CreateReceiptAttachmentAsync(path, rec.ID, driveFileId, md5Hash, ct);

        // Link attachment to receipt
        rec.AttachmentId = attachment.ID;
        rec.Attachment = attachment; // Set navigation property for immediate use
        await _receipts.UpdateAsync(rec);

        try
        {
            await _receipts.AddAuditAsync(rec.ID, "Generated", $"Number={number}; AmountCents={amountCents}; Reference={reference}", ct);
        }
        catch (Exception ex)
        {
            // Don't fail the main operation, but log the audit failure
            _logger?.LogWarning(ex, "Failed to write audit entry for receipt {ReceiptId}", rec.ID);
        }

        // Create Transaction record (mandatory for all receipts)
        try
        {
            var transaction = new CRMLight.Core.Models.Transaction
            {
                TransactionDate = issueDate,
                Type = CRMLight.Core.Models.TransactionType.QuotaPayment,
                Description = reference,
                IncomeCents = amountCents,
                ExpenseCents = 0,
                ReceiptId = rec.ID,
                PersonId = person.ID,
                PaymentMethod = null, // TODO: Capture from UI if available
                ExternalReference = null,
                Notes = null,
                IsProjected = false,
                CreatedUtc = DateTime.UtcNow,
                ModifiedUtc = DateTime.UtcNow
            }; await _transactions.CreateTransactionAsync(transaction);
            _logger?.LogInformation("Created Transaction {TransactionId} for Receipt {ReceiptId}", transaction.ID, rec.ID);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to create Transaction for Receipt {ReceiptId}. Receipt saved but Transaction missing!", rec.ID);
            // Don't fail the receipt creation if Transaction fails
        }

        return (rec, path);
    }

    /// <summary>
    /// Creates a receipt for an event participant (member or client).
    /// Uses the same receipt numbering sequence as membership receipts.
    /// </summary>
    /// <param name="person">Person receiving the receipt</param>
    /// <param name="evento">Event for which the receipt is being generated</param>
    /// <param name="amountCents">Amount in cents (PrecoSocio or PrecoCliente)</param>
    /// <param name="place">Place where receipt is issued</param>
    /// <param name="issueDate">Date of receipt issuance</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Tuple containing the created receipt and file path</returns>
    public async Task<(Receipt receipt, string filePath)> CreateForEventParticipantAsync(
        Person person,
        Evento evento,
        int amountCents,
        string place,
        DateTime issueDate,
        CancellationToken ct = default)
    {
        var number = await _numberService.GetNextReceiptNumberAsync(issueDate.Year, ct);

        // Create receipt record first to get an ID
        var rec = new Receipt
        {
            PersonId = person.ID,
            Number = number,
            IssueDate = issueDate,
            AmountCents = amountCents,
            Reference = $"Participação Evento - {evento.NomeEvento}",
            Place = place
        };

        rec = await _receipts.AddAsync(rec);

        // Generate PDF with the receipt ID
        var req = new ReceiptPdfService.ReceiptRequest(
            Person: person,
            AmountCents: amountCents,
            Reference: $"Participação Evento - {evento.NomeEvento}",
            Place: place,
            IssueDate: issueDate,
            ReceiptNumber: number,
            ReceiptId: rec.ID
        );

        var path = await _pdf.GenerateSocioReceiptAsync(req, ct);

        // Compute MD5 for integrity verification
        string? md5Hash = null;
        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            md5Hash = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for event receipt {ReceiptId}", rec.ID);
        }

        // Upload to Google Drive
        string? driveFileId = null;
        try
        {
            driveFileId = await _drive.UploadAttachmentAsync(path, ["Receipts", issueDate.Year.ToString()], ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload event participant receipt to Drive. Proceeding without Drive ID.");
        }

        // Create Attachment record
        var attachment = await CreateReceiptAttachmentAsync(path, rec.ID, driveFileId, md5Hash, ct);

        // Link attachment to receipt
        rec.AttachmentId = attachment.ID;
        rec.Attachment = attachment; // Set navigation property for immediate use
        await _receipts.UpdateAsync(rec);

        try
        {
            await _receipts.AddAuditAsync(rec.ID, "Generated", $"Number={number}; AmountCents={amountCents}; Event={evento.NomeEvento}", ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to write audit entry for event receipt {ReceiptId}", rec.ID);
        }

        // Create Transaction record (mandatory for all receipts)
        try
        {
            var transaction = new CRMLight.Core.Models.Transaction
            {
                TransactionDate = issueDate,
                Type = CRMLight.Core.Models.TransactionType.EventIncome,
                Description = $"Participação Evento - {evento.NomeEvento}",
                IncomeCents = amountCents,
                ExpenseCents = 0,
                ReceiptId = rec.ID,
                PersonId = person.ID,
                EventoId = evento.ID,
                PaymentMethod = null,
                ExternalReference = null,
                Notes = null,
                IsProjected = false,
                CreatedUtc = DateTime.UtcNow,
                ModifiedUtc = DateTime.UtcNow
            };
            await _transactions.CreateTransactionAsync(transaction);
            _logger?.LogInformation("Created Transaction {TransactionId} for Event Receipt {ReceiptId}", transaction.ID, rec.ID);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to create Transaction for Event Receipt {ReceiptId}. Receipt saved but Transaction missing!", rec.ID);
            // Don't fail the receipt creation if Transaction fails
        }

        _logger?.LogInformation("Created event participant receipt {Number} for person {PersonId} at event {EventoId}",
            number, person.ID, evento.ID);

        return (rec, path);
    }

    public async Task<Receipt?> StampAsVoidedAsync(int receiptId, string watermarkText = "ANULADO", string? motive = null, CancellationToken ct = default)
    {
        var r = await _receipts.GetWithPersonAsync(receiptId, ct);
        if (r is null || r.Person is null) return null;

        var previousPath = r.Attachment?.FilePath;

        // Generate a stamped copy with same details, number, and ID (preserves original receipt identity)
        var req = new ReceiptPdfService.ReceiptRequest(
            Person: r.Person,
            AmountCents: r.AmountCents,
            Reference: r.Reference ?? string.Empty,
            Place: r.Place ?? string.Empty,
            IssueDate: r.IssueDate,
            ReceiptNumber: r.Number,
            ReceiptId: r.ID,
            WatermarkText: watermarkText,
            VoidMotive: motive
        );

        var stampedPath = await _pdf.GenerateSocioReceiptAsync(req, ct);

        // If we had a previous file and path changed, replace the old file contents or delete it
        try
        {
            if (!string.IsNullOrWhiteSpace(previousPath) && File.Exists(previousPath))
            {
                if (!string.Equals(previousPath, stampedPath, StringComparison.OrdinalIgnoreCase))
                {
                    // Prefer keeping the new "_ANULADO" file name; remove the old file to avoid stale copies
                    try { File.Delete(previousPath); } catch { /* best-effort */ }
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to cleanup old receipt file for {ReceiptId}", r.ID);
        }

        // Compute MD5 for integrity verification
        string? md5Hash = null;
        try
        {
            await using var stream = new FileStream(stampedPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = System.Security.Cryptography.MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            md5Hash = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for voided receipt {ReceiptId}", r.ID);
        }

        // Upload to Drive
        string? driveFileId = null;
        try
        {
            driveFileId = await _drive.UploadAttachmentAsync(stampedPath, ["Receipts", r.IssueDate.Year.ToString()], ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload voided receipt to Drive.");
        }

        // If receipt already has an attachment, update it; otherwise create new
        if (r.AttachmentId.HasValue)
        {
            // Resolve an attachment instance tracked by this DbContext to avoid tracking conflicts
            Attachment? target = null;
            try
            {
                // Prefer a tracked local entity
                target = _dbContext.Attachments.Local.FirstOrDefault(a => a.ID == r.AttachmentId.Value);
                if (target is null)
                {
                    // Fallback to database lookup (will be tracked by this context)
                    target = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
                        _dbContext.Attachments.Where(a => a.ID == r.AttachmentId.Value), ct);
                }
            }
            catch { }

            // If still null, use the provided navigation (may be detached)
            target ??= r.Attachment;

            if (target is null)
            {
                // If we cannot resolve an existing attachment, create a new one instead of failing
                var attachment = await CreateReceiptAttachmentAsync(stampedPath, r.ID, driveFileId, md5Hash, ct);
                r.AttachmentId = attachment.ID;
                r.Attachment = attachment;
                await _receipts.UpdateAsync(r);
                _logger?.LogInformation("Created new attachment {AttachmentId} for voided receipt {ReceiptId} (fallback)", attachment.ID, r.ID);
            }
            else
            {
                // Update attachment properties
                target.FilePath = stampedPath;
                target.FileName = Path.GetFileName(stampedPath);
                target.FileSizeBytes = new FileInfo(stampedPath).Length;
                target.DriveFileId = driveFileId;
                target.Md5 = md5Hash;

                var entry = _dbContext.Entry(target);
                if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
                {
                    _dbContext.Attach(target);
                }
                entry.State = Microsoft.EntityFrameworkCore.EntityState.Modified;
                await _dbContext.SaveChangesAsync(ct);

                _logger?.LogInformation("Updated existing attachment {AttachmentId} for voided receipt {ReceiptId} with new file {FilePath}",
                    target.ID, r.ID, stampedPath);
            }
        }
        else
        {
            // Create new attachment
            var attachment = await CreateReceiptAttachmentAsync(stampedPath, r.ID, driveFileId, md5Hash, ct);
            r.AttachmentId = attachment.ID;
            r.Attachment = attachment; // Set navigation property for immediate use
            await _receipts.UpdateAsync(r);

            _logger?.LogInformation("Created new attachment {AttachmentId} for voided receipt {ReceiptId} with file {FilePath}",
                attachment.ID, r.ID, stampedPath);
        }

        try
        {
            await _receipts.AddAuditAsync(r.ID, "StampedVoided", $"Watermark={watermarkText}", ct);
        }
        catch (Exception ex)
        {
            // Don't fail the main operation, but log the audit failure
            _logger?.LogWarning(ex, "Failed to write audit entry for voided receipt {ReceiptId}", r.ID);
        }

        return r;
    }

    /// <summary>
    /// Regenerates a receipt with updated values (amount, reference, quota type, start date).
    /// Stamps the old receipt as voided and creates a new one.
    /// Updates the person's membership information accordingly.
    /// </summary>
    /// <param name="oldReceiptId">ID of the receipt to regenerate</param>
    /// <param name="newAmountCents">New amount in cents</param>
    /// <param name="newReference">New reference text</param>
    /// <param name="newQuotaType">New quota type</param>
    /// <param name="customStartDate">Optional custom start date (uses original issue date if null)</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Tuple containing the new receipt and the updated person</returns>
    public async Task<(Receipt newReceipt, Person updatedPerson)> RegenerateReceiptAsync(
        int oldReceiptId,
        int newAmountCents,
        string newReference,
        TipoQuota newQuotaType,
        DateTime? customStartDate = null,
        CancellationToken ct = default)
    {
        // Fetch old receipt with person
        var oldReceipt = await _receipts.GetWithPersonAsync(oldReceiptId, ct);
        if (oldReceipt is null || oldReceipt.Person is null)
            throw new InvalidOperationException($"Receipt {oldReceiptId} not found or has no associated person");

        // Fetch fresh untracked person to avoid EF tracking issues
        var person = await _persons.GetPersonByIdUntrackedAsync(oldReceipt.PersonId!.Value)
            ?? throw new InvalidOperationException($"Person {oldReceipt.PersonId} not found");

        // 1. Stamp old receipt as voided
        await StampAsVoidedAsync(oldReceiptId, "ANULADO", null, ct);

        // 2. Create new receipt with updated values (keeping original issue date unless custom start specified)
        var issueDate = customStartDate ?? oldReceipt.IssueDate;
        var (newReceipt, _) = await CreateForSocioAsync(
            person,
            newAmountCents,
            newReference,
            oldReceipt.Place ?? string.Empty,
            issueDate,
            forceNew: true,
            ct);

        // 3. Add audit trail
        await _receipts.AddAuditAsync(
            newReceipt.ID,
            "Regenerated",
            $"From={oldReceipt.Number}; OldAmount={oldReceipt.AmountCents}; OldRef={oldReceipt.Reference}",
            ct);

        // 4. Mark old receipt as voided in DB
        await _receipts.MarkVoidedAsync(oldReceiptId, $"Replaced by {newReceipt.Number}", ct);

        // 5. Update person's membership: revert old quota period, then apply new one
        var oldType = person.TipoQuota;
        person.DataVencimentoQuotas = PersonService.RollbackQuotaPeriod(person, oldType);

        // Apply new quota type
        person.TipoQuota = newQuotaType;
        var startDate = customStartDate ?? issueDate.Date;
        var baseAdd = person.DataVencimentoQuotas.HasValue && person.DataVencimentoQuotas.Value.Date > startDate
            ? person.DataVencimentoQuotas.Value
            : startDate;
        person.DataVencimentoQuotas = DateUtils.CalculateQuotaDueDate(baseAdd, newQuotaType);

        // Save person changes
        await _persons.UpdateAsync(person);

        return (newReceipt, person);
    }

    /// <summary>
    /// Checks if a receipt file exists locally.
    /// </summary>
    public static bool CanOpenReceiptFile(Receipt receipt)
        => receipt.Attachment != null && !string.IsNullOrWhiteSpace(receipt.Attachment.FilePath) && File.Exists(receipt.Attachment.FilePath);

    /// <summary>
    /// Checks if a receipt has a Google Drive file ID.
    /// </summary>
    public static bool CanOpenReceiptInDrive(Receipt receipt)
        => receipt.Attachment?.DriveFileId != null;

    /// <summary>
    /// Opens a receipt file locally using the default PDF viewer.
    /// </summary>
    public void OpenReceiptFile(Receipt receipt)
    {
        if (!CanOpenReceiptFile(receipt))
        {
            _logger?.LogWarning("Cannot open receipt {ReceiptId}: file not found at {FilePath}", receipt.ID, receipt.Attachment?.FilePath);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = receipt.Attachment!.FilePath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to open receipt file {ReceiptId} at {FilePath}", receipt.ID, receipt.Attachment?.FilePath);
            throw;
        }
    }

    /// <summary>
    /// Opens a receipt in Google Drive using the system's default browser.
    /// </summary>
    public async Task OpenReceiptInDriveAsync(Receipt receipt)
    {
        // Try to open from Google Drive first if available
        if (CanOpenReceiptInDrive(receipt))
        {
            try
            {
                var url = $"https://drive.google.com/file/d/{receipt.Attachment!.DriveFileId}/view";
                await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync(url);
                return;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Failed to open receipt {ReceiptId} in Drive, falling back to local file", receipt.ID);
                // Fall through to local file fallback
            }
        }

        // Fallback: Open local PDF file if it exists
        if (receipt.Attachment != null && !string.IsNullOrEmpty(receipt.Attachment.FilePath) && File.Exists(receipt.Attachment.FilePath))
        {
            try
            {
                _logger?.LogInformation("Opening receipt {ReceiptId} from local file: {FilePath}", receipt.ID, receipt.Attachment.FilePath);
                await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync(new Microsoft.Maui.ApplicationModel.OpenFileRequest
                {
                    File = new Microsoft.Maui.Storage.ReadOnlyFile(receipt.Attachment.FilePath)
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to open receipt {ReceiptId} from local file", receipt.ID);
                throw;
            }
        }
        else
        {
            _logger?.LogWarning("Cannot open receipt {ReceiptId}: no Drive file ID and local file not found at {FilePath}",
                receipt.ID, receipt.Attachment?.FilePath ?? "(null)");
            throw new FileNotFoundException($"Receipt file not found: {receipt.Attachment?.FilePath}");
        }
    }

    // ============================================================================
    // PERSON-BASED METHODS (New unified approach)
    // ============================================================================

    /// <summary>
    /// Creates a receipt for a Person (member or client). Uses Person data instead of Socio.
    /// </summary>
    public async Task<(Receipt receipt, string filePath)> CreateForPersonAsync(
        Person person,
        int amountCents,
        string reference,
        string place,
        DateTime issueDate,
        bool forceNew = false,
        CancellationToken ct = default)
    {
        if (!forceNew)
        {
            // Idempotency: do not create duplicates for same person/date/amount/reference
            var existing = await _receipts.FindSimilarForPersonAsync(person.ID, amountCents, reference, issueDate, ct);
            if (existing is not null && existing.Attachment != null && File.Exists(existing.Attachment.FilePath))
            {
                _logger?.LogInformation("Using existing receipt {Number} for person {PersonId}", existing.Number, person.ID);
                return (existing, existing.Attachment.FilePath);
            }
        }

        var number = await _numberService.GetNextReceiptNumberAsync(issueDate.Year, ct);

        // Create receipt record first to get an ID
        var rec = new Receipt
        {
            PersonId = person.ID,
            Number = number,
            IssueDate = issueDate,
            AmountCents = amountCents,
            Reference = reference,
            Place = place
        };

        rec = await _receipts.AddAsync(rec);

        // Now generate PDF with the receipt ID
        var req = new ReceiptPdfService.ReceiptRequest(
            Person: person,
            AmountCents: amountCents,
            Reference: reference,
            Place: place,
            IssueDate: issueDate,
            ReceiptNumber: number,
            ReceiptId: rec.ID
        );

        var path = await _pdf.GeneratePersonReceiptAsync(req, ct);

        // Compute MD5 for integrity verification
        string? md5Hash = null;
        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            md5Hash = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for receipt {ReceiptId}", rec.ID);
        }

        // Upload to Google Drive
        string? driveFileId = null;
        try
        {
            driveFileId = await _drive.UploadAttachmentAsync(path, ["Receipts", issueDate.Year.ToString()], ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload receipt to Drive. Proceeding without Drive ID.");
        }

        // Create Attachment record
        var attachment = await CreateReceiptAttachmentAsync(path, rec.ID, driveFileId, md5Hash, ct);

        // Link attachment to receipt
        rec.AttachmentId = attachment.ID;
        rec.Attachment = attachment; // Set navigation property for immediate use
        await _receipts.UpdateAsync(rec);

        try
        {
            await _receipts.AddAuditAsync(rec.ID, "Generated", $"Number={number}; AmountCents={amountCents}; Reference={reference}", ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to write audit entry for receipt {ReceiptId}", rec.ID);
        }

        // Create Transaction record (mandatory for all receipts)
        try
        {
            var transaction = new CRMLight.Core.Models.Transaction
            {
                TransactionDate = issueDate,
                Type = CRMLight.Core.Models.TransactionType.QuotaPayment,
                Description = reference,
                IncomeCents = amountCents,
                ExpenseCents = 0,
                ReceiptId = rec.ID,
                PersonId = person.ID,
                PaymentMethod = null,
                ExternalReference = null,
                Notes = null,
                IsProjected = false,
                CreatedUtc = DateTime.UtcNow,
                ModifiedUtc = DateTime.UtcNow
            };
            await _transactions.CreateTransactionAsync(transaction);
            _logger?.LogInformation("Created Transaction {TransactionId} for Receipt {ReceiptId}", transaction.ID, rec.ID);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to create Transaction for Receipt {ReceiptId}. Receipt saved but Transaction missing!", rec.ID);
            // Don't fail the receipt creation if Transaction fails
        }

        return (rec, path);
    }

    public async Task<(Receipt receipt, string filePath)> CreateForExistingTransactionAsync(
        Person person,
        int amountCents,
        string reference,
        string place,
        DateTime issueDate,
        int transactionId,
        CancellationToken ct = default)
    {
        var number = await _numberService.GetNextReceiptNumberAsync(issueDate.Year, ct);

        var rec = new Receipt
        {
            PersonId = person.ID,
            Number = number,
            IssueDate = issueDate,
            AmountCents = amountCents,
            Reference = reference,
            Place = place
        };

        rec = await _receipts.AddAsync(rec);

        var req = new ReceiptPdfService.ReceiptRequest(
            Person: person,
            AmountCents: amountCents,
            Reference: reference,
            Place: place,
            IssueDate: issueDate,
            ReceiptNumber: number,
            ReceiptId: rec.ID
        );

        var path = await _pdf.GeneratePersonReceiptAsync(req, ct);

        string? md5Hash = null;
        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            md5Hash = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for manual receipt {ReceiptId}", rec.ID);
        }

        string? driveFileId = null;
        try
        {
            driveFileId = await _drive.UploadAttachmentAsync(path, ["Receipts", issueDate.Year.ToString()], ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload manual receipt to Drive.");
        }

        var attachment = await CreateReceiptAttachmentAsync(path, rec.ID, driveFileId, md5Hash, ct);
        rec.AttachmentId = attachment.ID;
        rec.Attachment = attachment;
        await _receipts.UpdateAsync(rec);

        try
        {
            await _receipts.AddAuditAsync(rec.ID, "Generated", $"Number={number}; AmountCents={amountCents}; Reference={reference}", ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to write audit entry for manual receipt {ReceiptId}", rec.ID);
        }

        var transaction = _dbContext.ChangeTracker.Entries<CRMLight.Core.Models.Transaction>()
            .FirstOrDefault(e => e.Entity.ID == transactionId)?.Entity;

        if (transaction is null)
        {
            transaction = await _dbContext.Transactions
                .FirstOrDefaultAsync(t => t.ID == transactionId, ct)
                ?? throw new InvalidOperationException($"Transaction {transactionId} not found for receipt generation.");
        }

        if (_dbContext.Entry(transaction).State == Microsoft.EntityFrameworkCore.EntityState.Detached)
        {
            _dbContext.Attach(transaction);
        }

        transaction.ReceiptId = rec.ID;
        transaction.PersonId = person.ID;
        transaction.ModifiedUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);

        return (rec, path);
    }

    /// <summary>
    /// Creates a receipt for an event participant (Person-based).
    /// Uses the same receipt numbering sequence as membership receipts.
    /// </summary>
    public async Task<(Receipt receipt, string filePath)> CreateForEventParticipantPersonAsync(
        Person person,
        Evento evento,
        int amountCents,
        string place,
        DateTime issueDate,
        CancellationToken ct = default)
    {
        var number = await _numberService.GetNextReceiptNumberAsync(issueDate.Year, ct);

        // Create receipt record first to get an ID
        var rec = new Receipt
        {
            PersonId = person.ID,
            Number = number,
            IssueDate = issueDate,
            AmountCents = amountCents,
            Reference = $"Participação Evento - {evento.NomeEvento}",
            Place = place
        };

        rec = await _receipts.AddAsync(rec);

        // Generate PDF with the receipt ID
        var req = new ReceiptPdfService.ReceiptRequest(
            Person: person,
            AmountCents: amountCents,
            Reference: $"Participação Evento - {evento.NomeEvento}",
            Place: place,
            IssueDate: issueDate,
            ReceiptNumber: number,
            ReceiptId: rec.ID
        );

        var path = await _pdf.GeneratePersonReceiptAsync(req, ct);

        // Compute MD5 for integrity verification
        string? md5Hash = null;
        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            md5Hash = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for receipt {ReceiptId}", rec.ID);
        }

        // Upload to Google Drive
        string? driveFileId = null;
        try
        {
            driveFileId = await _drive.UploadAttachmentAsync(path, ["Receipts", issueDate.Year.ToString()], ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload receipt to Drive. Proceeding without Drive ID.");
        }

        // Create Attachment record
        var attachment = await CreateReceiptAttachmentAsync(path, rec.ID, driveFileId, md5Hash, ct);

        // Link attachment to receipt
        rec.AttachmentId = attachment.ID;
        rec.Attachment = attachment; // Set navigation property for immediate use
        await _receipts.UpdateAsync(rec);

        try
        {
            await _receipts.AddAuditAsync(rec.ID, "Generated", $"Event={evento.NomeEvento}; Number={number}; AmountCents={amountCents}", ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to write audit entry for receipt {ReceiptId}", rec.ID);
        }

        return (rec, path);
    }

    /// <summary>
    /// Helper method to create an Attachment record for a receipt PDF.
    /// </summary>
    private async Task<Attachment> CreateReceiptAttachmentAsync(
        string filePath,
        int receiptId,
        string? driveFileId = null,
        string? md5 = null,
        CancellationToken ct = default)
    {
        var fileInfo = new FileInfo(filePath);
        var attachment = new Attachment
        {
            Type = AttachmentType.Receipt,
            FileName = Path.GetFileName(filePath),
            FilePath = filePath,
            DriveFileId = driveFileId,
            Md5 = md5,
            ContentType = "application/pdf",
            FileSizeBytes = fileInfo.Length,
            ReceiptId = receiptId,
            CreatedUtc = DateTime.UtcNow
        };

        _dbContext.Attachments.Add(attachment);
        await _dbContext.SaveChangesAsync(ct);

        return attachment;
    }
}
