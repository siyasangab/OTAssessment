using OT.Assessment.Common.Contracts;

namespace OT.Assessment.Data.Repositories;

public interface ICasinoWagerWriteRepository
{
    Task SaveAsync(CasinoWager wager, CancellationToken cancellationToken = default);
}