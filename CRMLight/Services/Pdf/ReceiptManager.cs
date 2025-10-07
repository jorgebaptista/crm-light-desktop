using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Services.Env;
using CRMLight.Services.GoogleDrive;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services.Pdf;

public class ReceiptManager
{
    private readonly ReceiptPdfService _pdf;
    private readonly ReceiptService _receipts;
    private readonly GoogleDriveBackupService _drive;
    private readonly ClubProfileOptions _club;
    private readonly ILogger<ReceiptManager>? _logger;

    public ReceiptManager(ReceiptPdfService pdf, ReceiptService receipts, GoogleDriveBackupService drive, ClubProfileOptions club, ILogger<ReceiptManager>? logger = null)
    {
        _pdf = pdf;
        _receipts = receipts;
        _drive = drive;
        _club = club;
        _logger = logger;
    }

    public async Task<(Receipt receipt, string filePath)> CreateForSocioAsync(Socio socio, int amountCents, string reference, string place, DateTime issueDate, CancellationToken ct = default)
    {
        var number = await _receipts.GetNextReceiptNumberAsync(issueDate.Year, ct);

        var req = new ReceiptPdfService.ReceiptRequest(
            Socio: socio,
            AmountCents: amountCents,
            Reference: reference,
            Place: string.IsNullOrWhiteSpace(place) ? _club.DefaultPlace : place,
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

        rec = await _receipts.AddAsync(rec);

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

