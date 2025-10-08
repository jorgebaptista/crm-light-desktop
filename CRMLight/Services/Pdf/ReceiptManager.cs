using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Services.GoogleDrive;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace CRMLight.Services.Pdf;

public class ReceiptManager
{
    private readonly ReceiptPdfService _pdf;
    private readonly ReceiptService _receipts;
    private readonly GoogleDriveBackupService _drive;
    private readonly ILogger<ReceiptManager>? _logger;

    public ReceiptManager(ReceiptPdfService pdf, ReceiptService receipts, GoogleDriveBackupService drive, ILogger<ReceiptManager>? logger = null)
    {
        _pdf = pdf;
        _receipts = receipts;
        _drive = drive;
        _logger = logger;
    }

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

        var number = await _receipts.GetNextReceiptNumberAsync(issueDate.Year, ct);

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
        catch { }

        await _receipts.UpdateAsync(rec);
        try { await _receipts.AddAuditAsync(rec.ID, "Generated", $"Number={number}; AmountCents={amountCents}; Reference={reference}", ct); } catch { }

        try
        {
            var driveId = await _drive.UploadAttachmentAsync(path, new[] { "Receipts", issueDate.Year.ToString() }, ct);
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

    public async Task<Receipt?> StampAsVoidedAsync(int receiptId, string watermarkText = "ANULADO", CancellationToken ct = default)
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
            WatermarkText: watermarkText
        );

        var stampedPath = await _pdf.GenerateSocioReceiptAsync(req, ct);

        try
        {
            await using var stream = new FileStream(stampedPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = System.Security.Cryptography.MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            r.Md5 = Convert.ToHexString(hash);
        }
        catch { }

        r.FilePath = stampedPath;
        await _receipts.UpdateAsync(r);

        try
        {
            var driveId = await _drive.UploadAttachmentAsync(stampedPath, new[] { "Receipts", r.IssueDate.Year.ToString() }, ct);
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

        try { await _receipts.AddAuditAsync(r.ID, "StampedVoided", $"Watermark={watermarkText}", ct); } catch { }

        return r;
    }
}
