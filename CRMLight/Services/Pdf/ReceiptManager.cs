using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Core.Utils;
using CRMLight.Services.GoogleDrive;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Security.Cryptography;

namespace CRMLight.Services.Pdf;

public class ReceiptManager(
    IReceiptPdfService pdf,
    ReceiptService receipts,
    SocioService socios,
    GoogleDriveBackupService drive,
    ReceiptNumberService numberService,
    CRMLight.Core.Services.TransactionService transactions,
    ILogger<ReceiptManager>? logger = null)
{
    private readonly IReceiptPdfService _pdf = pdf;
    private readonly ReceiptService _receipts = receipts;
    private readonly SocioService _socios = socios;
    private readonly GoogleDriveBackupService _drive = drive;
    private readonly ReceiptNumberService _numberService = numberService;
    private readonly CRMLight.Core.Services.TransactionService _transactions = transactions;
    private readonly ILogger<ReceiptManager>? _logger = logger;

    public async Task<(Receipt receipt, string filePath)> CreateForSocioAsync(
        Socio socio,
        int amountCents,
        string reference,
        string place,
        DateTime issueDate,
        bool forceNew = false,
        CancellationToken ct = default)
    {
        if (!forceNew)
        {
            // Idempotency: do not create duplicates for same socio/date/amount/reference
            var existing = await _receipts.FindSimilarAsync(socio.ID, amountCents, reference, issueDate, ct);
            if (existing is not null && File.Exists(existing.FilePath))
            {
                _logger?.LogInformation("Using existing receipt {Number} for socio {SocioId}", existing.Number, socio.ID);
                return (existing, existing.FilePath);
            }
        }

        var number = await _numberService.GetNextReceiptNumberAsync(issueDate.Year, ct);

        // Create receipt record first to get an ID
        var rec = new Receipt
        {
            SocioId = socio.ID,
            Number = number,
            IssueDate = issueDate,
            AmountCents = amountCents,
            Reference = reference,
            Place = place,
            FilePath = string.Empty // temporary, will be updated after PDF generation
        };

        rec = await _receipts.AddAsync(rec);

        // Now generate PDF with the receipt ID
        var req = new ReceiptPdfService.ReceiptRequest(
            Socio: socio,
            AmountCents: amountCents,
            Reference: reference,
            Place: place,
            IssueDate: issueDate,
            ReceiptNumber: number,
            ReceiptId: rec.ID
        );

        var path = await _pdf.GenerateSocioReceiptAsync(req, ct);

        // Update receipt with file path and MD5
        rec.FilePath = path;

        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            rec.Md5 = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for receipt {ReceiptId}", rec.ID);
            // Continue without MD5 - not critical for receipt functionality
        }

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

        try
        {
            var driveId = await _drive.UploadAttachmentAsync(path, ["Receipts", issueDate.Year.ToString()], ct);
            if (!string.IsNullOrWhiteSpace(driveId))
            {
                rec.DriveFileId = driveId;
                await _receipts.UpdateAsync(rec);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload receipt to Drive. Proceeding without Drive ID.");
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
                SocioId = socio.ID,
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
    /// Creates a receipt for an event participant (socio or cliente).
    /// Uses the same receipt numbering sequence as membership receipts.
    /// </summary>
    /// <param name="socio">Socio receiving the receipt (null if cliente)</param>
    /// <param name="evento">Event for which the receipt is being generated</param>
    /// <param name="amountCents">Amount in cents (PrecoSocio or PrecoCliente)</param>
    /// <param name="place">Place where receipt is issued</param>
    /// <param name="issueDate">Date of receipt issuance</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Tuple containing the created receipt and file path</returns>
    public async Task<(Receipt receipt, string filePath)> CreateForEventParticipantAsync(
        Socio socio,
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
            SocioId = socio.ID,
            Number = number,
            IssueDate = issueDate,
            AmountCents = amountCents,
            Reference = $"Participação Evento - {evento.NomeEvento}",
            Place = place,
            FilePath = string.Empty // temporary, will be updated after PDF generation
        };

        rec = await _receipts.AddAsync(rec);

        // Generate PDF with the receipt ID
        var req = new ReceiptPdfService.ReceiptRequest(
            Socio: socio,
            AmountCents: amountCents,
            Reference: $"Participação Evento - {evento.NomeEvento}",
            Place: place,
            IssueDate: issueDate,
            ReceiptNumber: number,
            ReceiptId: rec.ID
        );

        var path = await _pdf.GenerateSocioReceiptAsync(req, ct);

        // Update receipt with file path and MD5
        rec.FilePath = path;

        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            rec.Md5 = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for event receipt {ReceiptId}", rec.ID);
            // Continue without MD5 - not critical for receipt functionality
        }

        await _receipts.UpdateAsync(rec);

        try
        {
            await _receipts.AddAuditAsync(rec.ID, "Generated", $"Number={number}; AmountCents={amountCents}; Event={evento.NomeEvento}", ct);
        }
        catch (Exception ex)
        {
            // Don't fail the main operation, but log the audit failure
            _logger?.LogWarning(ex, "Failed to write audit entry for event receipt {ReceiptId}", rec.ID);
        }

        // Upload to Google Drive
        try
        {
            var driveId = await _drive.UploadAttachmentAsync(path, ["Receipts", issueDate.Year.ToString()], ct);
            if (!string.IsNullOrWhiteSpace(driveId))
            {
                rec.DriveFileId = driveId;
                await _receipts.UpdateAsync(rec);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload event participant receipt to Drive. Proceeding without Drive ID.");
        }

        _logger?.LogInformation("Created event participant receipt {Number} for socio {SocioId} at event {EventoId}",
            number, socio.ID, evento.ID);

        return (rec, path);
    }

    public async Task<Receipt?> StampAsVoidedAsync(int receiptId, string watermarkText = "ANULADO", string? motive = null, CancellationToken ct = default)
    {
        var r = await _receipts.GetWithSocioAsync(receiptId, ct);
        if (r is null || r.Socio is null) return null;

        // Generate a stamped copy with same details, number, and ID (preserves original receipt identity)
        var req = new ReceiptPdfService.ReceiptRequest(
            Socio: r.Socio,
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

        try
        {
            await using var stream = new FileStream(stampedPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = System.Security.Cryptography.MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            r.Md5 = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for voided receipt {ReceiptId}", r.ID);
            // Continue without MD5 - not critical for receipt functionality
        }

        r.FilePath = stampedPath;
        await _receipts.UpdateAsync(r);

        try
        {
            var driveId = await _drive.UploadAttachmentAsync(stampedPath, ["Receipts", r.IssueDate.Year.ToString()], ct);
            if (!string.IsNullOrWhiteSpace(driveId))
            {
                r.DriveFileId = driveId;
                await _receipts.UpdateAsync(r);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload voided receipt to Drive.");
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
    /// Updates the socio's membership information accordingly.
    /// </summary>
    /// <param name="oldReceiptId">ID of the receipt to regenerate</param>
    /// <param name="newAmountCents">New amount in cents</param>
    /// <param name="newReference">New reference text</param>
    /// <param name="newQuotaType">New quota type</param>
    /// <param name="customStartDate">Optional custom start date (uses original issue date if null)</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Tuple containing the new receipt and the updated socio</returns>
    public async Task<(Receipt newReceipt, Socio updatedSocio)> RegenerateReceiptAsync(
        int oldReceiptId,
        int newAmountCents,
        string newReference,
        TipoQuota newQuotaType,
        DateTime? customStartDate = null,
        CancellationToken ct = default)
    {
        // Fetch old receipt with socio
        var oldReceipt = await _receipts.GetWithSocioAsync(oldReceiptId, ct);
        if (oldReceipt is null || oldReceipt.Socio is null)
            throw new InvalidOperationException($"Receipt {oldReceiptId} not found or has no associated socio");

        // Fetch fresh untracked socio to avoid EF tracking issues
        var socio = await _socios.GetSocioByIdUntrackedAsync(oldReceipt.SocioId)
            ?? throw new InvalidOperationException($"Socio {oldReceipt.SocioId} not found");

        // 1. Stamp old receipt as voided
        await StampAsVoidedAsync(oldReceiptId, "ANULADO", null, ct);

        // 2. Create new receipt with updated values (keeping original issue date unless custom start specified)
        var issueDate = customStartDate ?? oldReceipt.IssueDate;
        var (newReceipt, _) = await CreateForSocioAsync(
            socio,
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

        // 5. Update socio's membership: revert old quota period, then apply new one
        var oldType = socio.TipoQuota;
        socio.DataVencimentoQuotas = SocioService.RollbackQuotaPeriod(socio, oldType);

        // Apply new quota type
        socio.TipoQuota = newQuotaType;
        var startDate = customStartDate ?? issueDate.Date;
        var baseAdd = socio.DataVencimentoQuotas.HasValue && socio.DataVencimentoQuotas.Value.Date > startDate
            ? socio.DataVencimentoQuotas.Value
            : startDate;
        socio.DataVencimentoQuotas = DateUtils.CalculateQuotaDueDate(baseAdd, newQuotaType);

        // Save socio changes
        await _socios.UpdateSocioAsync(socio);

        return (newReceipt, socio);
    }

    /// <summary>
    /// Checks if a receipt file exists locally.
    /// </summary>
    public static bool CanOpenReceiptFile(Receipt receipt)
        => !string.IsNullOrWhiteSpace(receipt.FilePath) && File.Exists(receipt.FilePath);

    /// <summary>
    /// Checks if a receipt has a Google Drive file ID.
    /// </summary>
    public static bool CanOpenReceiptInDrive(Receipt receipt)
        => !string.IsNullOrWhiteSpace(receipt.DriveFileId);

    /// <summary>
    /// Opens a receipt file locally using the default PDF viewer.
    /// </summary>
    public void OpenReceiptFile(Receipt receipt)
    {
        if (!CanOpenReceiptFile(receipt))
        {
            _logger?.LogWarning("Cannot open receipt {ReceiptId}: file not found at {FilePath}", receipt.ID, receipt.FilePath);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = receipt.FilePath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to open receipt file {ReceiptId} at {FilePath}", receipt.ID, receipt.FilePath);
            throw;
        }
    }

    /// <summary>
    /// Opens a receipt in Google Drive using the system's default browser.
    /// </summary>
    public async Task OpenReceiptInDriveAsync(Receipt receipt)
    {
        if (!CanOpenReceiptInDrive(receipt))
        {
            _logger?.LogWarning("Cannot open receipt {ReceiptId}: no Drive file ID", receipt.ID);
            return;
        }

        try
        {
            var url = $"https://drive.google.com/file/d/{receipt.DriveFileId}/view";
            await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync(url);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to open receipt {ReceiptId} in Drive", receipt.ID);
            throw;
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
            if (existing is not null && File.Exists(existing.FilePath))
            {
                _logger?.LogInformation("Using existing receipt {Number} for person {PersonId}", existing.Number, person.ID);
                return (existing, existing.FilePath);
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
            Place = place,
            FilePath = string.Empty // temporary, will be updated after PDF generation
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

        // Update receipt with file path and MD5
        rec.FilePath = path;

        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            rec.Md5 = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for receipt {ReceiptId}", rec.ID);
            // Continue without MD5 - not critical for receipt functionality
        }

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

        try
        {
            var driveId = await _drive.UploadAttachmentAsync(path, ["Receipts", issueDate.Year.ToString()], ct);
            if (!string.IsNullOrWhiteSpace(driveId))
            {
                rec.DriveFileId = driveId;
                await _receipts.UpdateAsync(rec);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload receipt to Drive. Proceeding without Drive ID.");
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
            Place = place,
            FilePath = string.Empty // temporary, will be updated after PDF generation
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

        // Update receipt with file path and MD5
        rec.FilePath = path;

        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            rec.Md5 = Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to compute MD5 for receipt {ReceiptId}", rec.ID);
        }

        await _receipts.UpdateAsync(rec);

        try
        {
            await _receipts.AddAuditAsync(rec.ID, "Generated", $"Event={evento.NomeEvento}; Number={number}; AmountCents={amountCents}", ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to write audit entry for receipt {ReceiptId}", rec.ID);
        }

        try
        {
            var driveId = await _drive.UploadAttachmentAsync(path, ["Receipts", issueDate.Year.ToString()], ct);
            if (!string.IsNullOrWhiteSpace(driveId))
            {
                rec.DriveFileId = driveId;
                await _receipts.UpdateAsync(rec);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to upload receipt to Drive. Proceeding without Drive ID.");
        }

        return (rec, path);
    }
}
