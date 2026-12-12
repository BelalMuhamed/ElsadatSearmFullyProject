using Application.Common;
using Application.DTOs.FinanceDtos;
using Application.Services.contract.Finance;
using Domain.Common;
using Domain.Entities.Finance;
using Domain.Enums;
using Domain.UnitOfWork.Contract;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Services.FinanceService
{
    /// <summary>
    /// The account the old customer and supplier services make for a new party (contract M3 §1.9, §2.7),
    /// inside their transaction. M5/M6 replace it with <see cref="IAccountService"/>.
    /// </summary>
    public class TreeAccountsService : ITreeAccounts
    {
        private readonly IUnitOfWork _unitOfWork;

        public TreeAccountsService(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        /// <summary>
        /// A leaf under <c>parentAccountId</c>: code = parent + next number (D9), type from the parent;
        /// the parent stops being a leaf. Returns the new code.
        /// </summary>
        public async Task<Result<string>> AddNewAccount(CreateAccountDto accountDto)
        {
            var repo = _unitOfWork.GetRepository<ChartOfAccounts, int>();
            var parent = accountDto.parentAccountId is { } parentId ? await repo.GetByIdAsync(parentId) : null;
            if (parent is null)
                return Result<string>.FailureKey("Account.NotFound", System.Net.HttpStatusCode.NotFound);

            var siblings = await repo.GetAsync(a => a.ParentAccountId == parent.Id);
            var code = AccountCodes.NextChildCode(parent.AccountCode, siblings.Select(s => s.AccountCode));
            var account = new ChartOfAccounts
            {
                AccountCode = code,
                CodeSortKey = AccountCodes.SortKey(code),
                UserId = accountDto.userId,
                Type = parent.Type,
                Kind = AccountKind.Normal,
                ParentAccountId = parent.Id,
                IsLeaf = true,
                IsActive = true,
                IsSystemAccount = false
            };
            LocalizedNames.Apply(account, accountDto.accountName, null);
            parent.IsLeaf = false;

            await repo.AddWithoutSaveAsync(account);
            await _unitOfWork.SaveChangesAsync();
            return Result<string>.Success(code);
        }
    }
}
