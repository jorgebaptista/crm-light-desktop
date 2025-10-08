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
        string? StampImagePath = null,
        string? FooterNote = null);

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
        QuestPDF.Settings.EnableDebugging = false; // Disable debug borders

        // Prepare output directory under local DB folder
        var baseDir = _dbPathProvider.GetDatabaseDirectory();
        var anexosDir = Path.Combine(baseDir, "anexos", "recibos", request.IssueDate.Year.ToString());
        Directory.CreateDirectory(anexosDir);

        var safeName = SanitizeFileName(request.Socio.NomeCompleto);
        var fileName = $"Recibo_Socio{request.Socio.ID}_{safeName}_{request.IssueDate:yyyyMMdd_HHmmss}.pdf";
        var filePath = Path.Combine(anexosDir, fileName);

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

        // Layout metrics
        const float pageMargin = 28;
        const float headerLogoWidth = 90;     // a bit wider so club block starts further right
        const float headerClubPaddingLeft = 16; // spacing between logo and club block
        const float rightBlockWidth = 180;    // room for Euro row
        const float underlineThickness = 0.8f;
        const float fieldGap = 12;
        const float dateTopGap = 4;          // extra gap before date underline
        const float stampMaxWidth = 200;     // even bigger stamp
        const float signMaxWidth = 140;      // signature stays same size
        const float euroRowTopGap = 6;       // more gap above Euro row
        const float signatureLabelWidth = 70; // space for signature label on left
        const float euroLabelSize = 16;      // Euro label font size
        const float euroValueSize = 18;      // Amount font size
        const float titleSize = 24;          // Club title
        const float taglineSize = 11;        // Slogan size
        const float detailsSize = 10;        // Address/NIF
        var lightGrey = QColors.Grey.Lighten2;

        // Resolve assets with tolerant names (case-insensitive) from wwwroot
        string? FindAsset(params string[] names)
        {
            // Look in wwwroot folder (bundled with app)
            var wwwrootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot");
            if (!Directory.Exists(wwwrootPath))
            {
                _logger?.LogWarning("wwwroot directory does not exist: {Path}", wwwrootPath);
                return null;
            }

            var existingFiles = Directory.GetFiles(wwwrootPath, "*.*", SearchOption.AllDirectories);
            _logger?.LogDebug("Searching for assets in wwwroot: {Path}", wwwrootPath);
            _logger?.LogDebug("Files in wwwroot: {Files}", string.Join(", ", existingFiles.Select(Path.GetFileName)));

            foreach (var name in names)
            {
                // Try case-insensitive match in wwwroot and subdirectories
                var match = existingFiles.FirstOrDefault(f =>
                    string.Equals(Path.GetFileName(f), name, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    _logger?.LogDebug("Found asset (case-insensitive match): {Path}", match);
                    return match;
                }
            }

            _logger?.LogWarning("Asset not found in wwwroot. Tried: {Names}", string.Join(", ", names));
            return null;
        }

        // Layout
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(QuestPDF.Helpers.PageSizes.A4);
                page.Margin(pageMargin);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Row(row =>
                {
                    // Logo left
                    row.ConstantItem(headerLogoWidth).AlignLeft().AlignMiddle().Element(e =>
                    {
                        var logoPath = _clubStore.GetPackagedLogoPath();
                        if (!string.IsNullOrWhiteSpace(logoPath) && File.Exists(logoPath))
                        {
                            e.Image(logoPath).FitWidth();
                        }
                    });

                    // Club block with spacing from logo
                    row.RelativeItem().PaddingLeft(headerClubPaddingLeft).Column(col =>
                    {
                        col.Item().Text(brandName).FontSize(titleSize).SemiBold().FontColor(QColors.Black);
                        var slogan = string.IsNullOrWhiteSpace(club.Tagline) ? (_L["ClubTagline"].Value ?? string.Empty) : club.Tagline;
                        if (!string.IsNullOrWhiteSpace(slogan))
                            col.Item().Text(slogan).FontSize(taglineSize).SemiBold().FontColor(QColors.Grey.Darken2);
                        if (!string.IsNullOrWhiteSpace(club.ClubNif))
                            col.Item().Text($"Contribuinte nº {club.ClubNif}").FontSize(detailsSize);
                        if (!string.IsNullOrWhiteSpace(club.AddressLine1))
                            col.Item().Text(club.AddressLine1).FontSize(detailsSize);
                        if (!string.IsNullOrWhiteSpace(club.AddressLine2))
                            col.Item().Text(club.AddressLine2).FontSize(detailsSize);
                        if (!string.IsNullOrWhiteSpace(club.CityPostal))
                            col.Item().Text(club.CityPostal).FontSize(detailsSize);
                    });

                    // Right block: receipt + number + Euro label and amount in one row
                    row.ConstantItem(rightBlockWidth).Column(col =>
                    {
                        col.Item().AlignRight().Text(receiptLabel).FontSize(16).SemiBold();
                        if (!string.IsNullOrWhiteSpace(request.ReceiptNumber))
                            col.Item().AlignRight().Text($"Nº {request.ReceiptNumber}");
                        col.Item().PaddingTop(euroRowTopGap).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("Euro").FontSize(euroLabelSize);
                            r.ConstantItem(4).Text("");
                            r.AutoItem().AlignRight().Text(euroFormatted).FontSize(euroValueSize).Bold();
                        });
                    });
                });

                page.Content().PaddingTop(12).Column(col =>
                {
                    void Line(string label, string value)
                    {
                        col.Item().Text(text =>
                        {
                            text.Span(label + ": ").SemiBold();
                            text.Span(value);
                        });
                        col.Item().PaddingTop(2).LineHorizontal(underlineThickness).LineColor(lightGrey);
                        col.Item().PaddingBottom(fieldGap);
                    }

                    Line(receivedFromLabel, request.Socio.NomeCompleto);
                    Line(addressLabel, request.Socio.Morada ?? string.Empty);
                    Line(taxShortLabel, request.Socio.NIF ?? string.Empty);
                    // Capitalize the first letter of amount label (e.g., "A quantia de")
                    var amountLabelCap = !string.IsNullOrEmpty(amountTextLabel) ? char.ToUpper(amountTextLabel[0]) + amountTextLabel[1..] : amountTextLabel;
                    Line(amountLabelCap, amountText);
                    Line(regardingLabel, request.Reference);

                    col.Item().PaddingTop(36); // More space before date/signature section

                    col.Item().Row(r =>
                    {
                        // Left side: Date and location
                        r.RelativeItem().Column(left =>
                        {
                            var outputPlace = string.IsNullOrWhiteSpace(request.Place) ? club.DefaultPlace : request.Place;
                            var dateText = $"{outputPlace},  {request.IssueDate:dd 'de' MMMM 'de' yyyy}";
                            left.Item().Text(dateText);
                            left.Item().PaddingTop(dateTopGap).Width(200).LineHorizontal(1f).LineColor(QColors.Black);
                        });

                        // Right side: Stamp overlapping signature with label
                        r.ConstantItem(280).AlignTop().Row(rightRow =>
                        {
                            // Signature label on the left - aligned to middle of the stack
                            rightRow.ConstantItem(signatureLabelWidth).AlignMiddle().Text(signatureLabel).FontSize(10).Italic();
                            
                            // Stamp and signature stacked/overlapping on the right
                            rightRow.RelativeItem().AlignRight().Column(stackCol =>
                            {
                                // Load both images first
                                var stampResolved = FindAsset("carimbo.png", "Carimbo.png", "carimbo.PNG", "CARIMBO.PNG");
                                var signResolved = FindAsset("assinatura.png", "Assinatura.png", "assinatura.PNG", "ASSINATURA.PNG", "assunatura.png");

                                // Create a container for overlapping stamp on signature
                                stackCol.Item().Layers(layers =>
                                {
                                    // Bottom layer: Signature (positioned lower)
                                    layers.Layer().AlignRight().AlignBottom().Column(signCol =>
                                    {
                                        if (!string.IsNullOrWhiteSpace(signResolved) && File.Exists(signResolved))
                                        {
                                            signCol.Item().Width(signMaxWidth).Image(signResolved).FitWidth();
                                            _logger?.LogInformation("Using signature image: {Path}", signResolved);
                                        }
                                        else
                                        {
                                            signCol.Item().Width(signMaxWidth).Height(60).Padding(6).Text(_L["Signature"].Value).FontSize(9).Italic();
                                            _logger?.LogWarning("Signature image not found, using placeholder");
                                        }
                                        
                                        // Line under signature
                                        signCol.Item().PaddingTop(2).Width(signMaxWidth).LineHorizontal(0.8f).LineColor(QColors.Black);
                                    });

                                    // Top layer: Stamp (overlapping on top and positioned higher)
                                    layers.PrimaryLayer().AlignRight().AlignTop().PaddingTop(-10).Element(stampEl =>
                                    {
                                        if (!string.IsNullOrWhiteSpace(stampResolved) && File.Exists(stampResolved))
                                        {
                                            stampEl.Width(stampMaxWidth).Image(stampResolved).FitWidth();
                                            _logger?.LogInformation("Using stamp image: {Path}", stampResolved);
                                        }
                                        else
                                        {
                                            stampEl.Width(90).Height(90).Padding(6).Text("Carimbo").FontSize(9).Italic();
                                            _logger?.LogWarning("Stamp image not found, using placeholder");
                                        }
                                    });
                                });
                            });
                        });
                    });
                });

                if (!string.IsNullOrWhiteSpace(request.FooterNote))
                    page.Footer().AlignCenter().Text(request.FooterNote).FontSize(8).FontColor(QColors.Grey.Darken1);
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
