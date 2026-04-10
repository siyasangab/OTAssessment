using Dapper;
using OT.Assessment.Data.Models;

namespace OT.Assessment.Data.Repositories;

public sealed class CasinoWagerReadRepository : ICasinoWagerReadRepository
{
    private const string PlayerCasinoSql = """
        SELECT
            WagerId,
            GameName AS Game,
            Provider,
            Amount,
            CreatedDateTime AS CreatedDate
        FROM dbo.CasinoWagers
        WHERE AccountId = @AccountId
        ORDER BY CreatedDateTime DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1)
        FROM dbo.CasinoWagers
        WHERE AccountId = @AccountId;
        """;

    private const string TopSpendersSql = """
        SELECT TOP (@Count)
            p.AccountId,
            p.Username,
            SUM(cw.Amount) AS TotalAmountSpend
        FROM dbo.CasinoWagers cw
        INNER JOIN dbo.Players p ON p.AccountId = cw.AccountId
        GROUP BY p.AccountId, p.Username
        ORDER BY SUM(cw.Amount) DESC, p.Username ASC;
        """;

    private readonly IDbConnectionFactory _connectionFactory;

    public CasinoWagerReadRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<PagedResult<PlayerCasinoWagerSummary>> GetLatestAsync(Guid accountId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(page, 1);
        int safePageSize = Math.Max(pageSize, 1);
        int offset = (safePage - 1) * safePageSize;

        using var connection = _connectionFactory.CreateConnection();

        CommandDefinition command = new(
            PlayerCasinoSql,
            new { AccountId = accountId, Offset = offset, PageSize = safePageSize },
            cancellationToken: cancellationToken);

        using SqlMapper.GridReader grid = await connection.QueryMultipleAsync(command);
        IReadOnlyCollection<PlayerCasinoWagerSummary> data = (await grid.ReadAsync<PlayerCasinoWagerSummary>()).ToList();
        int total = await grid.ReadSingleAsync<int>();

        return new PagedResult<PlayerCasinoWagerSummary>
        {
            Data = data,
            Page = safePage,
            PageSize = safePageSize,
            Total = total
        };
    }

    public async Task<IReadOnlyCollection<TopSpenderSummary>> GetTopSpendersAsync(int count, CancellationToken cancellationToken = default)
    {
        int safeCount = Math.Max(count, 1);

        using var connection = _connectionFactory.CreateConnection();
        CommandDefinition command = new(TopSpendersSql, new { Count = safeCount }, cancellationToken: cancellationToken);
        return (await connection.QueryAsync<TopSpenderSummary>(command)).ToList();
    }
}