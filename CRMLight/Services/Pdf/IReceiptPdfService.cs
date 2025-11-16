namespace CRMLight.Services.Pdf;

/// <summary>
/// Service for generating PDF receipts.
/// </summary>
public interface IReceiptPdfService
{
    /// <summary>
    /// Generates a PDF receipt for a socio (member) and returns the full file path.
    /// </summary>
    /// <param name="request">Receipt data including socio details, amount, reference, etc.</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Full file path to the generated PDF</returns>
    Task<string> GenerateSocioReceiptAsync(ReceiptPdfService.ReceiptRequest request, CancellationToken ct = default);

    /// <summary>
    /// Generates a PDF receipt for a Person (unified member/client) and returns the full file path.
    /// </summary>
    /// <param name="request">Receipt data including person details, amount, reference, etc.</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Full file path to the generated PDF</returns>
    Task<string> GeneratePersonReceiptAsync(ReceiptPdfService.ReceiptRequest request, CancellationToken ct = default);
}
