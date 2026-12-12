using Application.Services.contract.Finance;
using Domain.Entities.Finance;
using Domain.Enums;
using Domain.UnitOfWork.Contract;
using System.Threading.Tasks;

namespace Infrastructure.Services.FinanceService
{
    public sealed class SystemAccountGuard : ISystemAccountGuard
    {
        private readonly IUnitOfWork _unitOfWork;
        public SystemAccountGuard(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<ChartOfAccounts> GetBySystemCodeAsync(SystemAccountCode code)
        {
            var account = await _unitOfWork
                .GetRepository<ChartOfAccounts, int>()
                .FindAsync(a => a.SystemCode == code);

            return account
                ?? throw new System.InvalidOperationException(
                    $"System account '{code}' is missing. Run DbInitializer or seed migration.");
        }
    }
}
