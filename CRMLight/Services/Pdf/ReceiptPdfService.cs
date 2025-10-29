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

public class ReceiptPdfService(
    IDatabasePathProvider dbPathProvider,
    CRMLight.Services.Env.ClubProfileSettingsStore clubStore,
    IStringLocalizer<CRMLight.Resources.Strings> localizer,
    ILogger<ReceiptPdfService>? logger = null,
    CRMLight.Services.Env.PathRules? paths = null) : IReceiptPdfService
{
    public record ReceiptRequest(
        int AmountCents,
        string Reference,
        string Place,
        DateTime IssueDate,
        string? ReceiptNumber = null,
        int? ReceiptId = null,
        string? SignatureImagePath = null,
        string? StampImagePath = null,
        string? FooterNote = null,
        string? WatermarkText = null,
        string? VoidMotive = null,
        Socio? Socio = null,
        Person? Person = null);

    private readonly IDatabasePathProvider _dbPathProvider = dbPathProvider;
    private readonly CRMLight.Services.Env.ClubProfileSettingsStore _clubStore = clubStore;
    private readonly IStringLocalizer<CRMLight.Resources.Strings> _L = localizer;
    private readonly ILogger<ReceiptPdfService>? _logger = logger;
    private readonly CRMLight.Services.Env.PathRules _paths = paths ?? new CRMLight.Services.Env.PathRules(dbPathProvider);

    public async Task<string> GenerateSocioReceiptAsync(ReceiptRequest request, CancellationToken ct = default)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.EnableDebugging = false; // Disable debug borders

        // Prepare output directory under local DB folder (centralized rules)
        var baseDir = _dbPathProvider.GetDatabaseDirectory();
        var anexosDir = _paths.GetReceiptsDir(request.IssueDate.Year);

        var safeName = SanitizeFileName(request.Socio.NomeCompleto);
        var receiptIdPart = request.ReceiptId.HasValue ? $"_R{request.ReceiptId.Value}" : "";
        var suffix = !string.IsNullOrWhiteSpace(request.WatermarkText) ? "_ANULADO" : "";
        var fileName = $"Recibo_Socio{request.Socio.ID}_{safeName}{receiptIdPart}_{request.IssueDate:yyyyMMdd_HHmmss}{suffix}.pdf";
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

        // =====================================================================
        // LAYOUT CONFIGURATION - All adjustable parameters in one place
        // =====================================================================

        // Page & margins
        const float pageMargin = 28;
        const float contentTopPadding = 15;           // spacing after header

        // Header layout
        const float headerLogoWidth = 90;
        const float headerClubPaddingLeft = 18;       // spacing between logo and club block
        const float rightBlockWidth = 180;            // room for receipt number + Euro amount
        const float euroRowTopGap = 8;                 // spacing above Euro row in header

        // Font sizes
        const float titleSize = 24;                   // club name
        const float taglineSize = 11;                 // club tagline
        const float detailsSize = 10;                 // address/NIF in header
        const float receiptNumberSize = 16;           // "Recibo" title font size
        const float euroLabelSize = 16;               // "Euro" label
        const float euroValueSize = 18;               // amount value
        const float euroLabelSpacing = 4;             // gap between "Euro" label and value
        const float signatureLabelSize = 10;          // "Assinatura" label
        const float defaultBodyFontSize = 11;         // default text size for body
        const float footerFontSize = 8;               // footer note font size

        // Field lines (Recebemos de, Morada, etc.)
        const float underlineThickness = 0.8f;
        const float fieldGap = 12;                    // spacing between fields
        const float fieldUnderlinePaddingTop = 2;

        // Date/Signature section
        const float dateSignatureSectionTopGap = 36;  // space above date/signature section
        const float dateUnderlineWidth = 175;         // width of line under date
        const float dateUnderlineThickness = 0.8f;    // thickness of line under date
        const float dateUnderlinePaddingTop = 4;      // space before date underline

        // Signature section layout
        const float signatureLabelWidth = 75;         // width reserved for "Assinatura:" label
        const float signatureSectionWidth = 280;      // total width of signature area

        // Stamp (carimbo) settings
        const float stampMaxWidth = 175;              // carimbo image width
        const float stampTopPadding = -50;            // adjust to move stamp up/down relative to signature
        const float stampRightPadding = 0;            // horizontal offset for stamp (positive moves it left when aligned right)
        const float stampLeftPadding = 20;             // additional left padding for stamp (positive moves it right)
        const float stampPlaceholderWidth = 90;       // placeholder size if stamp not found
        const float stampPlaceholderHeight = 90;
        const float stampPlaceholderPadding = 6;      // internal padding for placeholder text
        const float stampPlaceholderFontSize = 9;

        // Signature image settings
        const float signMaxWidth = 140;               // signature image width
        const float signatureTopPadding = -16;        // adjust to move signature image up/down
        const float signatureUnderlineThickness = 0.5f; // line under signature
        const float signatureUnderlinePaddingTop = 0; // space before signature underline
        const float signaturePlaceholderHeight = 60;  // placeholder size if signature not found
        const float signaturePlaceholderPadding = 6;  // internal padding for placeholder text
        const float signaturePlaceholderFontSize = 9;

        // Alignment of signature section
        const float signatureLabelTopPadding = 0;     // adjust to move "Assinatura:" label up/down
        const float signatureStackTopPadding = 0;     // adjust to move entire stamp+signature stack up/down
        const float signatureLabelLeftPadding = 25;   // horizontal offset for "Assinatura:" label
        const float signatureStackRightPadding = 0;   // horizontal offset for image stack (negative = move left, positive = move right)

        // Colors
        var lightGrey = QColors.Grey.Lighten2;

        // Resolve assets: try local attachments/assets first, then wwwroot; case-insensitive
        string? FindAsset(params string[] names)
        {
            string? TryRoot(string root)
            {
                if (!Directory.Exists(root)) return null;
                var files = Directory.GetFiles(root, "*.*", SearchOption.AllDirectories);
                foreach (var name in names)
                {
                    var match = files.FirstOrDefault(f => string.Equals(Path.GetFileName(f), name, StringComparison.OrdinalIgnoreCase));
                    if (match is not null) return match;
                }
                return null;
            }

            var localAssets = TryRoot(_paths.GetAssetsDir());
            if (localAssets is not null) return localAssets;

            var wwwrootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot");
            return TryRoot(wwwrootPath);
        }

        // Layout
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(QuestPDF.Helpers.PageSizes.A4);
                page.Margin(pageMargin);
                page.DefaultTextStyle(x => x.FontSize(defaultBodyFontSize));

                if (!string.IsNullOrWhiteSpace(request.WatermarkText))
                {
                    page.Background().AlignCenter().AlignMiddle().Rotate(-30).Text(request.WatermarkText!)
                        .FontSize(96)
                        .Bold()
                        .FontColor(QColors.Grey.Lighten2);
                }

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
                        col.Item().AlignRight().Text(receiptLabel).FontSize(receiptNumberSize).SemiBold();
                        if (!string.IsNullOrWhiteSpace(request.ReceiptNumber))
                            col.Item().AlignRight().Text($"Nº {request.ReceiptNumber}");
                        col.Item().PaddingTop(euroRowTopGap).Row(r =>
                        {
                            r.RelativeItem().AlignRight().Text("Euro").FontSize(euroLabelSize);
                            r.ConstantItem(euroLabelSpacing).Text("");
                            r.AutoItem().AlignRight().Text(euroFormatted).FontSize(euroValueSize).Bold();
                        });
                    });
                });

                page.Content().PaddingTop(contentTopPadding).Column(col =>
                {
                    void Line(string label, string value)
                    {
                        col.Item().Text(text =>
                        {
                            text.Span(label + ": ").SemiBold();
                            text.Span(value);
                        });
                        col.Item().PaddingTop(fieldUnderlinePaddingTop).LineHorizontal(underlineThickness).LineColor(lightGrey);
                        col.Item().PaddingBottom(fieldGap);
                    }

                    Line(receivedFromLabel, request.Socio.NomeCompleto);
                    Line(addressLabel, request.Socio.Morada ?? string.Empty);
                    Line(taxShortLabel, request.Socio.NIF ?? string.Empty);
                    // Capitalize the first letter of amount label (e.g., "A quantia de")
                    var amountLabelCap = !string.IsNullOrEmpty(amountTextLabel) ? char.ToUpper(amountTextLabel[0]) + amountTextLabel[1..] : amountTextLabel;
                    Line(amountLabelCap, amountText);
                    Line(regardingLabel, request.Reference);

                    col.Item().PaddingTop(dateSignatureSectionTopGap);

                    col.Item().Row(r =>
                    {
                        // Left side: Date and location
                        r.RelativeItem().AlignTop().Column(left =>
                        {
                            var outputPlace = string.IsNullOrWhiteSpace(request.Place) ? club.DefaultPlace : request.Place;
                            var dateText = $"{outputPlace},  {request.IssueDate:dd 'de' MMMM 'de' yyyy}";
                            left.Item().Text(dateText);
                            left.Item().PaddingTop(dateUnderlinePaddingTop).Width(dateUnderlineWidth).LineHorizontal(dateUnderlineThickness).LineColor(QColors.Black);
                        });

                        // Right side: Stamp overlapping signature with label - all at same height
                        r.ConstantItem(signatureSectionWidth).AlignTop().Row(rightRow =>
                        {
                            // Signature label on the left - aligned to top to match date height
                            rightRow.ConstantItem(signatureLabelWidth).AlignTop().PaddingTop(signatureLabelTopPadding).PaddingLeft(signatureLabelLeftPadding).Text(signatureLabel).FontSize(signatureLabelSize).Italic();

                            // Stamp and signature stacked/overlapping on the right - aligned to top
                            rightRow.RelativeItem().AlignRight().AlignTop().PaddingTop(signatureStackTopPadding).PaddingRight(signatureStackRightPadding).Column(stackCol =>
                            {
                                // Load both images first
                                var stampResolved = FindAsset("carimbo.png", "Carimbo.png", "carimbo.PNG", "CARIMBO.PNG");
                                var signResolved = FindAsset("assinatura.png", "Assinatura.png", "assinatura.PNG", "ASSINATURA.PNG", "assunatura.png");

                                // Create a container for overlapping stamp on signature - starts at top
                                stackCol.Item().AlignTop().Layers(layers =>
                                {
                                    // Bottom layer: Signature
                                    layers.Layer().AlignRight().AlignTop().PaddingTop(signatureTopPadding).Column(signCol =>
                                    {
                                        if (!string.IsNullOrWhiteSpace(signResolved) && File.Exists(signResolved))
                                        {
                                            signCol.Item().Width(signMaxWidth).Image(signResolved).FitWidth();
                                            _logger?.LogInformation("Using signature image: {Path}", signResolved);
                                        }
                                        else
                                        {
                                            signCol.Item().Width(signMaxWidth).Height(signaturePlaceholderHeight).Padding(signaturePlaceholderPadding).Text(_L["Signature"].Value).FontSize(signaturePlaceholderFontSize).Italic();
                                            _logger?.LogWarning("Signature image not found, using placeholder");
                                        }

                                        // Line under signature
                                        signCol.Item().PaddingTop(signatureUnderlinePaddingTop).Width(signMaxWidth).LineHorizontal(signatureUnderlineThickness).LineColor(QColors.Black);
                                    });

                                    // Top layer: Stamp (overlapping on top of signature)
                                    layers.PrimaryLayer().AlignRight().AlignTop().PaddingTop(stampTopPadding).PaddingRight(stampRightPadding).Element(stampEl =>
                                    {
                                        if (!string.IsNullOrWhiteSpace(stampResolved) && File.Exists(stampResolved))
                                        {
                                            stampEl.PaddingLeft(stampLeftPadding).Width(stampMaxWidth).Image(stampResolved).FitWidth();
                                            _logger?.LogInformation("Using stamp image: {Path}", stampResolved);
                                        }
                                        else
                                        {
                                            stampEl.PaddingLeft(stampLeftPadding).Width(stampPlaceholderWidth).Height(stampPlaceholderHeight).Padding(stampPlaceholderPadding).Text("Carimbo").FontSize(stampPlaceholderFontSize).Italic();
                                            _logger?.LogWarning("Stamp image not found, using placeholder");
                                        }
                                    });
                                });
                            });
                        });
                    });
                });

                page.Footer().Column(footerCol =>
                {
                    if (!string.IsNullOrWhiteSpace(request.VoidMotive))
                    {
                        footerCol.Item().AlignCenter().Text(txt =>
                        {
                            txt.Span("Motivo de Anulação: ").FontSize(footerFontSize).SemiBold().FontColor(QColors.Red.Darken2);
                            txt.Span(request.VoidMotive!).FontSize(footerFontSize).FontColor(QColors.Red.Darken1);
                        });
                    }

                    if (!string.IsNullOrWhiteSpace(request.FooterNote))
                    {
                        footerCol.Item().AlignCenter().Text(request.FooterNote).FontSize(footerFontSize).FontColor(QColors.Grey.Darken1);
                    }
                });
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

    public async Task<string> GeneratePersonReceiptAsync(ReceiptRequest request, CancellationToken ct = default)
    {
        if (request.Person == null)
            throw new ArgumentException("Person is required for GeneratePersonReceiptAsync", nameof(request));

        // Convert Person to Socio for PDF generation (temporary compatibility bridge)
        // This allows reusing existing PDF layout code while transitioning to Person model
        var tempSocio = new Socio
        {
            ID = request.Person.ID,
            NomeCompleto = request.Person.NomeCompleto,
            Email = request.Person.Email,
            Telemovel = request.Person.Telemovel,
            Morada = request.Person.Morada,
            NIF = request.Person.NIF,
            CartaoCidadao = request.Person.CartaoCidadao,
            DataNascimento = request.Person.DataNascimento,
            IBAN = request.Person.IBAN,
            DataAdesao = request.Person.DataAdesao,
            DataVencimentoQuotas = request.Person.DataVencimentoQuotas,
            TipoQuota = request.Person.TipoQuota ?? CRMLight.Core.Models.TipoQuota.Semestral,
            ValorQuotas = request.Person.ValorQuotas
        };

        // Create a new request with the temp Socio
        var socioRequest = request with { Socio = tempSocio, Person = null };

        // Delegate to existing Socio PDF generation logic
        return await GenerateSocioReceiptAsync(socioRequest, ct);
    }
}
