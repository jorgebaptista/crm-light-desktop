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

        var req = new ReceiptPdfService.ReceiptRequest(
            Socio: socio,
            AmountCents: amountCents,
            Reference: reference,
            Place: place,
            IssueDate: issueDate,
            ReceiptNumber: number
        );

        var path = await _pdf.GenerateSocioReceiptAsync(req, ct);

        var rec = new Receipt
        {
            SocioId = socio.ID,
            Number = number,
            IssueDate = issueDate,
            AmountCents = amountCents,
            Reference = reference,
            Place = req.Place,
            FilePath = path
        };

        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var md5 = MD5.Create();
            var hash = await md5.ComputeHashAsync(stream, ct);
            rec.Md5 = Convert.ToHexString(hash);
        }
        catch { }

        rec = await _receipts.AddAsync(rec);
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
}
