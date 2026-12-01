using Application.DTOs.Printing;
using Application.Services.contract.Printing;
using Infrastructure.Printing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.PrintingServices;

/// <summary>The <c>Company</c> configuration section: the printed header until M2 adds <c>CompanyProfile</c> (screen 75).</summary>
public sealed class CompanyProfileOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Company";

    /// <summary>Arabic name (required).</summary>
    public string NameAr { get; set; } = string.Empty;

    /// <summary>English name.</summary>
    public string? NameEn { get; set; }

    /// <summary>السجل التجاري.</summary>
    public string? CommercialRegister { get; set; }

    /// <summary>البطاقة الضريبية.</summary>
    public string? TaxCard { get; set; }

    /// <summary>Address line.</summary>
    public string? Address { get; set; }

    /// <summary>First phone.</summary>
    public string? Phone { get; set; }

    /// <summary>Second phone.</summary>
    public string? Phone2 { get; set; }

    /// <summary>The line at the bottom of an invoice.</summary>
    public string? InvoiceFooter { get; set; }

    /// <summary>Logo file, relative to the API's content root; empty for no logo.</summary>
    public string? LogoPath { get; set; }
}

/// <summary>
/// Reads the company header from configuration and the logo from its file once, shrunk with
/// <see cref="LogoImage"/> (F12). Registered
/// as a singleton; M2 replaces it with a provider over the <c>CompanyProfile</c> table.
/// </summary>
public sealed class ConfigCompanyProfileProvider : ICompanyProfileProvider
{
    private readonly CompanyPrintProfile _profile;

    /// <summary>Validates the section and loads the logo file.</summary>
    /// <param name="options">The <c>Company</c> section.</param>
    /// <param name="environment">Gives the content root the logo path is relative to.</param>
    public ConfigCompanyProfileProvider(IOptions<CompanyProfileOptions> options, IHostEnvironment environment)
    {
        var value = options.Value;
        if (string.IsNullOrWhiteSpace(value.NameAr))
            throw new InvalidOperationException($"Configuration {CompanyProfileOptions.SectionName}:{nameof(CompanyProfileOptions.NameAr)} is required for printing.");

        byte[]? logo = null;
        if (!string.IsNullOrWhiteSpace(value.LogoPath))
        {
            var path = Path.Combine(environment.ContentRootPath, value.LogoPath);
            logo = File.Exists(path)
                ? LogoImage.Shrink(File.ReadAllBytes(path))
                : throw new InvalidOperationException($"Company logo not found at {path}.");
        }

        _profile = new CompanyPrintProfile(value.NameAr, Blank(value.NameEn), Blank(value.CommercialRegister), Blank(value.TaxCard),
            Blank(value.Address), Blank(value.Phone), Blank(value.Phone2), Blank(value.InvoiceFooter), logo);
    }

    /// <inheritdoc />
    public Task<CompanyPrintProfile> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(_profile);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
