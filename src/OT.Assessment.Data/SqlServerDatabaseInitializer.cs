using Dapper;
using Microsoft.Data.SqlClient;

namespace OT.Assessment.Data;

public sealed class SqlServerDatabaseInitializer : IDatabaseInitializer
{
    private const string CreateDatabaseSqlTemplate = """
        IF DB_ID(N'{0}') IS NULL
        BEGIN
            CREATE DATABASE [{1}];
        END;
        """;

    private const string EnsureSchemaSql = """
        IF OBJECT_ID(N'dbo.Players', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.Players
            (
                AccountId UNIQUEIDENTIFIER NOT NULL,
                Username NVARCHAR(100) NOT NULL,
                CountryCode CHAR(2) NOT NULL,
                CreatedDateUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Players_CreatedDateUtc DEFAULT SYSUTCDATETIME(),
                UpdatedDateUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Players_UpdatedDateUtc DEFAULT SYSUTCDATETIME(),
                CONSTRAINT PK_Players PRIMARY KEY CLUSTERED (AccountId)
            );
        END;

        IF OBJECT_ID(N'dbo.CasinoWagers', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.CasinoWagers
            (
                WagerId UNIQUEIDENTIFIER NOT NULL,
                AccountId UNIQUEIDENTIFIER NOT NULL,
                Theme NVARCHAR(50) NOT NULL,
                Provider NVARCHAR(200) NOT NULL,
                GameName NVARCHAR(200) NOT NULL,
                TransactionId UNIQUEIDENTIFIER NOT NULL,
                BrandId UNIQUEIDENTIFIER NOT NULL,
                ExternalReferenceId UNIQUEIDENTIFIER NOT NULL,
                TransactionTypeId UNIQUEIDENTIFIER NOT NULL,
                Amount DECIMAL(19, 8) NOT NULL,
                CreatedDateTime DATETIME2(7) NOT NULL,
                NumberOfBets INT NOT NULL,
                SessionData NVARCHAR(1000) NOT NULL,
                Duration BIGINT NOT NULL,
                InsertedDateUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CasinoWagers_InsertedDateUtc DEFAULT SYSUTCDATETIME(),
                CONSTRAINT PK_CasinoWagers PRIMARY KEY CLUSTERED (WagerId),
                CONSTRAINT FK_CasinoWagers_Players FOREIGN KEY (AccountId) REFERENCES dbo.Players(AccountId),
                CONSTRAINT UQ_CasinoWagers_TransactionId UNIQUE (TransactionId)
            );
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM sys.indexes
            WHERE name = N'IX_CasinoWagers_AccountId_CreatedDateTime'
              AND object_id = OBJECT_ID(N'dbo.CasinoWagers')
        )
        BEGIN
            CREATE INDEX IX_CasinoWagers_AccountId_CreatedDateTime
                ON dbo.CasinoWagers (AccountId, CreatedDateTime DESC)
                INCLUDE (Provider, GameName, Amount);
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM sys.indexes
            WHERE name = N'IX_CasinoWagers_AccountId_Amount'
              AND object_id = OBJECT_ID(N'dbo.CasinoWagers')
        )
        BEGIN
            CREATE INDEX IX_CasinoWagers_AccountId_Amount
                ON dbo.CasinoWagers (AccountId)
                INCLUDE (Amount);
        END;
        """;

    private readonly string _connectionString;
    private readonly SqlConnectionStringBuilder _connectionStringBuilder;

    public SqlServerDatabaseInitializer(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string cannot be empty.", nameof(connectionString));
        }

        _connectionString = connectionString;
        _connectionStringBuilder = new SqlConnectionStringBuilder(connectionString);

        if (string.IsNullOrWhiteSpace(_connectionStringBuilder.InitialCatalog))
        {
            throw new InvalidOperationException("Database name is missing from the connection string.");
        }
    }

    public async Task EnsureInitializedAsync(CancellationToken cancellationToken = default)
    {
        string databaseName = _connectionStringBuilder.InitialCatalog;
        string escapedDatabaseName = databaseName.Replace("]", "]]", StringComparison.Ordinal);
        string createDatabaseSql = string.Format(CreateDatabaseSqlTemplate, databaseName.Replace("'", "''", StringComparison.Ordinal), escapedDatabaseName);

        SqlConnectionStringBuilder masterBuilder = new(_connectionString)
        {
            InitialCatalog = "master"
        };

        await using (SqlConnection masterConnection = new(masterBuilder.ConnectionString))
        {
            await masterConnection.OpenAsync(cancellationToken);
            CommandDefinition createDatabaseCommand = new(createDatabaseSql, cancellationToken: cancellationToken);
            await masterConnection.ExecuteAsync(createDatabaseCommand);
        }

        await using SqlConnection databaseConnection = new(_connectionString);
        await databaseConnection.OpenAsync(cancellationToken);
        CommandDefinition ensureSchemaCommand = new(EnsureSchemaSql, cancellationToken: cancellationToken);
        await databaseConnection.ExecuteAsync(ensureSchemaCommand);
    }
}