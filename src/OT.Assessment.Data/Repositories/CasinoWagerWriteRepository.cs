using Dapper;
using OT.Assessment.Common.Contracts;

namespace OT.Assessment.Data.Repositories;

public sealed class CasinoWagerWriteRepository : ICasinoWagerWriteRepository
{
    private const int CommandTimeoutSeconds = 60;

    private const string UpsertSql = """
        SET NOCOUNT ON;

        INSERT INTO dbo.Players (AccountId, Username, CountryCode)
        SELECT @AccountId, @Username, @CountryCode
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.Players WITH (UPDLOCK, HOLDLOCK)
            WHERE AccountId = @AccountId
        );

        INSERT INTO dbo.CasinoWagers
        (
            WagerId,
            AccountId,
            Theme,
            Provider,
            GameName,
            TransactionId,
            BrandId,
            ExternalReferenceId,
            TransactionTypeId,
            Amount,
            CreatedDateTime,
            NumberOfBets,
            SessionData,
            Duration
        )
        SELECT
            @WagerId,
            @AccountId,
            @Theme,
            @Provider,
            @GameName,
            @TransactionId,
            @BrandId,
            @ExternalReferenceId,
            @TransactionTypeId,
            @Amount,
            @CreatedDateTime,
            @NumberOfBets,
            @SessionData,
            @Duration
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.CasinoWagers WITH (UPDLOCK, HOLDLOCK)
            WHERE WagerId = @WagerId
        );
        """;

    private readonly IDbConnectionFactory _connectionFactory;

    public CasinoWagerWriteRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task SaveAsync(CasinoWager wager, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();

        var parameters = new
        {
            WagerId = Guid.Parse(wager.WagerId),
            AccountId = Guid.Parse(wager.AccountId),
            wager.Theme,
            wager.Provider,
            wager.GameName,
            TransactionId = Guid.Parse(wager.TransactionId),
            BrandId = Guid.Parse(wager.BrandId),
            wager.Username,
            ExternalReferenceId = Guid.Parse(wager.ExternalReferenceId),
            TransactionTypeId = Guid.Parse(wager.TransactionTypeId),
            Amount = Convert.ToDecimal(wager.Amount),
            wager.CreatedDateTime,
            wager.NumberOfBets,
            wager.CountryCode,
            wager.SessionData,
            wager.Duration
        };

        CommandDefinition command = new(
            UpsertSql,
            parameters,
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }
}