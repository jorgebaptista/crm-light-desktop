using CRMLight.Core.Data;
using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.ViewModels;

/// <summary>
/// View model for the unified Attachments page, consolidating receipts and user-uploaded attachments.
/// </summary>
public class AttachmentsViewModel
{
    private readonly AppDbContext _context;
    private readonly ILogger<AttachmentsViewModel>? _logger;

    public AttachmentsViewModel(AppDbContext context, ILogger<AttachmentsViewModel>? logger = null)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Loads all attachments from all sources (receipts, stock invoices, transaction documents, event documents).
    /// </summary>
    public async Task<List<AttachmentInfo>> LoadAllAttachmentsAsync()
    {
        var attachments = new List<AttachmentInfo>();

        try
        {
            // Load all attachments directly from unified Attachment table
            var allAttachments = await _context.Attachments
                .Include(a => a.Receipt).ThenInclude(r => r!.Person)
                .Include(a => a.Transaction)
                .Include(a => a.StockEntry).ThenInclude(s => s!.Item)
                .Include(a => a.Evento)
                .AsNoTracking()
                .ToListAsync();

            foreach (var attachment in allAttachments)
            {
                var info = new AttachmentInfo
                {
                    Id = attachment.ID,
                    Type = attachment.Type,
                    FileName = attachment.FileName,
                    FilePath = attachment.FilePath,
                    DriveFileId = attachment.DriveFileId,
                    Date = attachment.CreatedUtc.ToLocalTime(),
                    FileSizeBytes = attachment.FileSizeBytes,
                    Description = attachment.Description,
                    ContentType = attachment.ContentType,
                    IsVoided = false // Attachments themselves aren't voided, but their parents might be
                };

                // Set type-specific fields and relationships
                if (attachment.ReceiptId.HasValue && attachment.Receipt != null)
                {
                    info = info with
                    {
                        ReceiptNumber = attachment.Receipt.Number,
                        AmountCents = attachment.Receipt.AmountCents,
                        PersonName = attachment.Receipt.Person?.NomeCompleto,
                        IsVoided = attachment.Receipt.IsVoided,
                        RelatedEntity = attachment.Receipt.Person != null
                            ? new EntityReference
                            {
                                Type = EntityType.Person,
                                Id = attachment.Receipt.Person.ID,
                                DisplayName = attachment.Receipt.Person.NomeCompleto
                            }
                            : null
                    };
                }
                else if (attachment.StockEntryId.HasValue && attachment.StockEntry != null)
                {
                    info = info with
                    {
                        IsVoided = attachment.StockEntry.IsVoided,
                        RelatedEntity = new EntityReference
                        {
                            Type = EntityType.Equipment,
                            Id = attachment.StockEntry.Item.ID,
                            DisplayName = attachment.StockEntry.Item.Name,
                            SecondaryInfo = $"Stock Entry #{attachment.StockEntry.ID}"
                        }
                    };
                }
                else if (attachment.TransactionId.HasValue && attachment.Transaction != null)
                {
                    info = info with
                    {
                        RelatedEntity = new EntityReference
                        {
                            Type = EntityType.Transaction,
                            Id = attachment.Transaction.ID,
                            DisplayName = attachment.Transaction.Description,
                            SecondaryInfo = $"Transaction #{attachment.Transaction.ID}"
                        }
                    };
                }
                else if (attachment.EventoId.HasValue && attachment.Evento != null)
                {
                    info = info with
                    {
                        RelatedEntity = new EntityReference
                        {
                            Type = EntityType.Event,
                            Id = attachment.Evento.ID,
                            DisplayName = attachment.Evento.NomeEvento,
                            SecondaryInfo = $"Event #{attachment.Evento.ID}"
                        }
                    };
                }

                attachments.Add(info);
            }

            _logger?.LogInformation("Loaded {Count} attachments from unified table", attachments.Count);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to load attachments");
            throw;
        }

        return attachments.OrderByDescending(a => a.Date).ToList();
    }

    /// <summary>
    /// Determines content type based on file extension.
    /// </summary>
    private static string GetContentType(string filePath)
    {
        var extension = System.IO.Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => "application/octet-stream"
        };
    }
}
