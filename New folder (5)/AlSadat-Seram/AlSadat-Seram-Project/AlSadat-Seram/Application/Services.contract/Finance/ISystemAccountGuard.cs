using Domain.Entities.Finance;
using System.Threading.Tasks;

namespace Application.Services.contract.Finance
{
    /// <summary>Finds a system account by its identity (D9), never by a magic id.</summary>
    public interface ISystemAccountGuard
    {
        /// <summary>
        /// Resolves an account by SystemAccountCode. Throws InvalidOperationException
        /// if not found — system accounts must always exist.
        /// </summary>
        Task<ChartOfAccounts> GetBySystemCodeAsync(Domain.Enums.SystemAccountCode code);
    }
}
