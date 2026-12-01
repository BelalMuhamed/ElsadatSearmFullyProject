using Application.DTOs.Printing;

namespace Application.Services.contract.Printing;

/// <summary>Gives the company data for printed headers (F12). M2 swaps the source for the <c>CompanyProfile</c> table.</summary>
public interface ICompanyProfileProvider
{
    /// <summary>The current company data, with the logo bytes when there is a logo.</summary>
    /// <param name="cancellationToken">Cancels reading the source.</param>
    Task<CompanyPrintProfile> GetAsync(CancellationToken cancellationToken = default);
}
