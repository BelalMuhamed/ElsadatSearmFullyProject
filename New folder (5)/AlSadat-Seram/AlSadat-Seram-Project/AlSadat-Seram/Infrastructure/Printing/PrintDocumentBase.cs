using System.Globalization;
using Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Infrastructure.Printing;

/// <summary>
/// The base of every printed document and PDF export (F12, screens 19 and 75): A4 or A5, right to
/// left in Arabic, IBM Plex Sans Arabic, black on white with no text under 9pt, the company header
/// (full on A4; name and phone only on A5), and the footer «طبعها … · التاريخ» + «صفحة x من y».
/// A template only draws its body in <see cref="ComposeBody"/>.
/// </summary>
public abstract class PrintDocumentBase : IDocument
{
    /// <summary>The smallest text size allowed on paper (screen 19).</summary>
    protected const float MinFontSize = 9;

    private const float A4FontSize = 10;
    private const float A4MarginMm = 15;
    private const float A5MarginMm = 10;
    private const float A4LogoSize = 56;
    private const float A5LogoSize = 36;
    private const float A4CompanyNameSize = 14;
    private const float A5CompanyNameSize = 12;
    private const float TitleSize = 13;
    private const float RuleThickness = 1;
    private const float SectionGap = 8;
    private const float FormCellPadding = 4;
    private const float FormFieldPadding = 2;
    private const float FormRule = 0.5f;
    private const float SignatureLineSpace = 30;
    private const string CurrentPagePlaceholder = "{0}";
    private const string TotalPagesPlaceholder = "{1}";
    private const string Separator = " · ";

    /// <summary>Creates the base and makes sure the print font is registered.</summary>
    /// <param name="context">Header, footer and language data.</param>
    protected PrintDocumentBase(PrintContext context)
    {
        PrintFonts.EnsureRegistered();
        Context = context;
    }

    /// <summary>Header, footer and language data.</summary>
    protected PrintContext Context { get; }

    /// <summary>True on A4 paper.</summary>
    protected bool IsA4 => Context.PaperSize == PaperSize.A4;

    /// <summary>True to turn the page sideways (wide tables); portrait by default.</summary>
    protected virtual bool Landscape => false;

    /// <inheritdoc />
    public DocumentMetadata GetMetadata() => new()
    {
        Title = string.Join(' ', new[] { Context.Title, Context.DocumentNumber }.Where(s => !string.IsNullOrEmpty(s))),
        Author = Context.CompanyName,
        Creator = Context.CompanyName
    };

    /// <inheritdoc />
    public DocumentSettings GetSettings() => DocumentSettings.Default;

    /// <inheritdoc />
    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            var size = IsA4 ? PageSizes.A4 : PageSizes.A5;
            page.Size(Landscape ? size.Landscape() : size);
            page.Margin(IsA4 ? A4MarginMm : A5MarginMm, Unit.Millimetre);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(style => style
                .FontFamily(PrintFonts.Family)
                .FontSize(IsA4 ? A4FontSize : MinFontSize)
                .FontColor(Colors.Black));

            if (Context.IsArabic)
                page.ContentFromRightToLeft();

            page.Header().Element(ComposeHeader);
            page.Content().PaddingVertical(SectionGap).Element(ComposeBody);
            page.Footer().Element(ComposeFooter);
        });
    }

    /// <summary>Draws the document's own content between the header and the footer.</summary>
    /// <param name="container">The page content area.</param>
    protected abstract void ComposeBody(IContainer container);

    /// <summary>Logo and company block on the start side, title and number on the end side, a rule under them.</summary>
    /// <param name="container">The page header area.</param>
    protected virtual void ComposeHeader(IContainer container)
    {
        var company = Context.Company;
        container.BorderBottom(RuleThickness).PaddingBottom(SectionGap / 2).Row(row =>
        {
            if (company.Logo is { Length: > 0 } logo)
                row.ConstantItem(IsA4 ? A4LogoSize : A5LogoSize).PaddingHorizontal(SectionGap / 2).Image(logo).FitArea();

            row.RelativeItem().Column(column =>
            {
                column.Item().Text(Context.CompanyName).Bold().FontSize(IsA4 ? A4CompanyNameSize : A5CompanyNameSize);

                if (IsA4)
                {
                    if (!string.IsNullOrWhiteSpace(company.Address))
                        column.Item().Text(Context.Digits(company.Address));

                    var identity = IdentityLine();
                    if (identity.Length > 0)
                        column.Item().Text(identity);
                }
                else if (!string.IsNullOrWhiteSpace(company.Phone))
                {
                    column.Item().Text(Context.Ltr(company.Phone));
                }
            });

            row.AutoItem().AlignMiddle().Column(column =>
            {
                column.Item().Text(Context.Title).Bold().FontSize(TitleSize);
                if (!string.IsNullOrEmpty(Context.DocumentNumber))
                    column.Item().Text(Context.Ltr(Context.DocumentNumber));
            });
        });
    }

    /// <summary>«طبعها … · التاريخ» on the start side and «صفحة x من y» on the end side.</summary>
    /// <param name="container">The page footer area.</param>
    protected virtual void ComposeFooter(IContainer container)
    {
        container.BorderTop(RuleThickness).PaddingTop(SectionGap / 2)
            .DefaultTextStyle(style => style.FontSize(MinFontSize))
            .Row(row =>
            {
                row.RelativeItem().Text(Context.PrintedByLine);
                row.AutoItem().Text(text =>
                {
                    var format = Context.PageLabelFormat;
                    var current = format.IndexOf(CurrentPagePlaceholder, StringComparison.Ordinal);
                    var total = format.IndexOf(TotalPagesPlaceholder, StringComparison.Ordinal);
                    if (current < 0 || total < current)
                    {
                        text.CurrentPageNumber().Format(PageNumber);
                        return;
                    }

                    text.Span(format[..current]);
                    text.CurrentPageNumber().Format(PageNumber);
                    text.Span(format[(current + CurrentPagePlaceholder.Length)..total]);
                    text.TotalPages().Format(PageNumber);
                    text.Span(format[(total + TotalPagesPlaceholder.Length)..]);
                });
            });
    }

    /// <summary>«س.ت ١٢٣٤٥ · بطاقة ضريبية 412-588-901 · 048 260 1122» — only the parts that are filled in.</summary>
    private string IdentityLine()
    {
        var company = Context.Company;
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(company.CommercialRegister))
            parts.Add(string.Format(CultureInfo.InvariantCulture, Context.CommercialRegisterLabel, Context.Digits(company.CommercialRegister)));
        if (!string.IsNullOrWhiteSpace(company.TaxCard))
            parts.Add(string.Format(CultureInfo.InvariantCulture, Context.TaxCardLabel, Context.Ltr(company.TaxCard)));
        if (!string.IsNullOrWhiteSpace(company.Phone))
            parts.Add(Context.Ltr(company.Phone));
        return string.Join(Separator, parts);
    }

    /// <summary>«من مخزن: **القاهرة**» on a form.</summary>
    protected static void FormField(IContainer container, string label, string value)
        => container.PaddingVertical(FormFieldPadding).Text(text =>
        {
            text.Span($"{label}: ");
            text.Span(value).Bold();
        });

    /// <summary>A signature line under its label.</summary>
    protected static void FormSignature(IContainer container, string label)
        => container.Column(column =>
        {
            column.Item().PaddingBottom(SignatureLineSpace).Text(label).Bold();
            column.Item().LineHorizontal(FormRule);
        });

    /// <summary>A ruled cell of a form's table; quantities sit at the end side of their column (left in Arabic), header included.</summary>
    protected void FormCell(IContainer cell, string text, bool bold = false, bool atEnd = false)
    {
        var padded = cell.BorderBottom(FormRule).BorderColor(Colors.Grey.Lighten2).Padding(FormCellPadding);
        var span = (atEnd ? Context.IsArabic ? padded.AlignLeft() : padded.AlignRight() : padded).Text(text);
        if (bold)
            span.Bold();
    }

    private string PageNumber(int? number) => Context.Digits(number?.ToString(CultureInfo.InvariantCulture));
}
