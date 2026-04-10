using OT.Assessment.Data.Models;

namespace OT.Assessment.Data.Repositories;

public interface ICasinoWagerReadRepository
{
    Task<PagedResult<PlayerCasinoWagerSummary>> GetLatestAsync(Guid accountId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TopSpenderSummary>> GetTopSpendersAsync(int count, CancellationToken cancellationToken = default);
}