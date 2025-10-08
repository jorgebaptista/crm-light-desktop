using System.Text;
using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Core.Utils;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QColors = QuestPDF.Helpers.Colors;
using QuestPDF.Infrastructure;

namespace CRMLight.Services.Pdf;

public class ReceiptPdfService
{
    public record ReceiptRequest(
        Socio Socio,
        int AmountCents,
        string Reference,
        string Place,
        DateTime IssueDate,
        string? ReceiptNumber = null,
        string? SignatureImagePath = null,
        string? StampImagePath = null);

    private readonly IDatabasePathProvider _dbPathProvider;
    private readonly CRMLight.Services.Env.ClubProfileSettingsStore _clubStore;
    private readonly IStringLocalizer<CRMLight.Resources.Strings> _L;
    private readonly ILogger<ReceiptPdfService>? _logger;

    public ReceiptPdfService(IDatabasePathProvider dbPathProvider,
        CRMLight.Services.Env.ClubProfileSettingsStore clubStore,
        IStringLocalizer<CRMLight.Resources.Strings> localizer,
        ILogger<ReceiptPdfService>? logger = null)
    {
        _dbPathProvider = dbPathProvider;
        _clubStore = clubStore;
        _L = localizer;
        _logger = logger;
    }

    public async Task<string> GenerateSocioReceiptAsync(ReceiptRequest request, CancellationToken ct = default)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        // Prepare output directory under local DB folder
        var baseDir = _dbPathProvider.GetDatabaseDirectory();
        var anexosDir = Path.Combine(baseDir, "anexos", "recibos", request.IssueDate.Year.ToString());
        Directory.CreateDirectory(anexosDir);

        var safeName = SanitizeFileName(request.Socio.NomeCompleto);
        var fileName = $"Recibo_Socio{request.Socio.ID}_{safeName}_{request.IssueDate:yyyyMMdd_HHmmss}.pdf";
        var filePath = Path.Combine(anexosDir, fileName);

        // Default asset location: allow user to simply drop images next to DB
        var assetsDir = Path.Combine(baseDir, "anexos", "assets");
        var signaturePath = request.SignatureImagePath ?? Path.Combine(assetsDir, "assinatura.png");
        var stampPath = request.StampImagePath ?? Path.Combine(assetsDir, "carimbo.png");

        _logger?.LogInformation("Generating receipt PDF for socio {SocioId} at {FilePath}", request.Socio.ID, filePath);

        // Build document
        var euroFormatted = MoneyUtils.FormatEuro(request.AmountCents);
        var amountWords = CRMLight.Core.Utils.MoneyWordsPt.ToEurosWords(request.AmountCents, includeCents: true);
        var amountText = $"{amountWords} ({euroFormatted})";

        var club = _clubStore.Get();
        var brandName = string.IsNullOrWhiteSpace(club.ClubName) ? _L["BrandName"].Value : club.ClubName;
        var receiptLabel = _L["Receipt"].Value;

        var receivedFromLabel = _L["ReceivedFrom"].Value; // Recebemos de
        var addressLabel = _L["Address"].Value;            // Morada
        var taxShortLabel = _L["TaxNumberAbbrev"].Value;   // N.º Contribuinte
        var amountTextLabel = _L["AmountTextLabel"].Value; // a quantia de
        var regardingLabel = _L["Regarding"].Value;        // Referente a
        var signatureLabel = _L["Signature"].Value;        // Assinatura

        var placeAndDate = $"{request.Place}, {request.IssueDate:dd 'de' MMMM 'de' yyyy}";

        // Layout
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(QuestPDF.Helpers.PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Row(row =>
                {
                    row.ConstantItem(80).AlignLeft().AlignMiddle().Element(e =>
                    {
                        var logoPath = _clubStore.GetPackagedLogoPath();
                        if (!string.IsNullOrWhiteSpace(logoPath) && File.Exists(logoPath))
                        {
                            e.Image(logoPath);
                        }
                    });

                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(brandName).FontSize(22).SemiBold().FontColor(QColors.Black);
                        col.Item().Text(string.IsNullOrWhiteSpace(club.Tagline) ? (_L["ClubTagline"].Value ?? string.Empty) : club.Tagline)
                            .FontSize(10).FontColor(QColors.Grey.Darken2);
                        if (!string.IsNullOrWhiteSpace(club.ClubNif))
                            col.Item().Text($"Contribuinte nº {club.ClubNif}");
                        if (!string.IsNullOrWhiteSpace(club.AddressLine1))
                            col.Item().Text(club.AddressLine1);
                        if (!string.IsNullOrWhiteSpace(club.AddressLine2))
                            col.Item().Text(club.AddressLine2);
                        if (!string.IsNullOrWhiteSpace(club.CityPostal))
                            col.Item().Text(club.CityPostal);
                    });

                    row.ConstantItem(160).Column(col =>
                    {
                        col.Item().AlignRight().Text(receiptLabel).FontSize(16).SemiBold();
                        if (!string.IsNullOrWhiteSpace(request.ReceiptNumber))
                            col.Item().AlignRight().Text($"Nº {request.ReceiptNumber}");
                        col.Item().AlignRight().Text("Euro");
                        col.Item().AlignRight().Text(euroFormatted).FontSize(16).Bold();
                    });
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    void Line(string label, string value)
                    {
                        col.Item().Text(text =>
                        {
                            text.Span(label + ": ").SemiBold();
                            text.Span(value);
                        });
                        col.Item().LineHorizontal(0.5f);
                        col.Item().PaddingBottom(10);
                    }

                    Line(receivedFromLabel, request.Socio.NomeCompleto);
                    Line(addressLabel, request.Socio.Morada ?? string.Empty);
                    Line(taxShortLabel, request.Socio.NIF ?? string.Empty);
                    Line(amountTextLabel, amountText);
                    Line(regardingLabel, request.Reference);

                    // If caller didn't pass place, take default from settings
                    var outputPlace = string.IsNullOrWhiteSpace(request.Place) ? club.DefaultPlace : request.Place;
                    col.Item().Text($"{outputPlace}, {request.IssueDate:dd 'de' MMMM 'de' yyyy}");
                    col.Item().LineHorizontal(0.5f);
                    col.Item().PaddingBottom(18);

                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Text(""); // spacer

                        r.ConstantItem(260).Column(s =>
                        {
                            // Stamp image (optional)
                            if (File.Exists(stampPath))
                            {
                                s.Item().AlignRight().Image(stampPath);
                            }
                            else
                            {
                                s.Item().AlignRight().Border(1).Padding(5).Text("Carimbo").FontSize(9).Italic();
                            }

                            // Signature image (optional)
                            if (File.Exists(signaturePath))
                            {
                                s.Item().AlignRight().Image(signaturePath);
                            }
                            else
                            {
                                s.Item().AlignRight().Border(1).Padding(5).Text(_L["Signature"].Value).FontSize(9).Italic();
                            }

                            s.Item().AlignRight().Text(signatureLabel).FontSize(10).Italic();
                        });
                    });
                });

                page.Footer().AlignCenter().Text("[RODAPÉ_GRÁFICA_INFO]").FontSize(8);
            });
        });

        await Task.Run(() => doc.GeneratePdf(filePath), ct);

        _logger?.LogInformation("Receipt PDF generated at {File}", filePath);
        return filePath;
    }

    private static string SanitizeFileName(string input)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
            sb.Append(invalid.Contains(ch) ? '_' : ch);
        return sb.ToString();
    }
}
