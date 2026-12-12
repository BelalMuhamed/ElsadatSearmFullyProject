using Application.DTOs.FinanceDtos;
using Domain.Common;
using System.Threading.Tasks;

namespace Application.Services.contract.Finance
{
    /// <summary>
    /// What is left of the old tree service (contract M3 §2.7): the account the old customer and supplier
    /// services make for a new party, until M5/M6 move them to <see cref="IAccountService"/>.
    /// </summary>
    public interface ITreeAccounts
    {
        /// <summary>
        /// Creates a new account. The account code is auto-generated from the parent's
        /// code (e.g. parent "1" → child "1.1", "1.2", ...). The client cannot supply
        /// or influence the code.
        /// </summary>
        Task<Result<string>> AddNewAccount(CreateAccountDto account);
    }
}