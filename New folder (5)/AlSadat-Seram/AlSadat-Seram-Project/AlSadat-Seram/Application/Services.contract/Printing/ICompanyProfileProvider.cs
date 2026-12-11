using Application.DTOs.Printing;

namespace Application.Services.contract.Printing;

/// <summary>Gives the company data for printed headers (F12), from the <c>CompanyProfile</c> row.</summary>
public interface ICompanyProfileProvider
{
    /// <summary>The current company data, with the logo bytes when there is a logo.</summary>
    /// <param name="cancellationToken">Cancels reading the source.</param>
    Task<CompanyPrintProfile> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Forgets the cached copy, after a save: the next print has the new data.</summary>
    /// <param name="cancellationToken">Cancels the eviction.</param>
    Task InvalidateAsync(CancellationToken cancellationToken = default);

    /// <summary>The logo file that ships with the program, for a company that uploaded none.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    Task<byte[]> OriginalLogoAsync(CancellationToken cancellationToken = default);
}
