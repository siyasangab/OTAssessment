IF DB_ID(N'OT_Assessment_DB') IS NULL
BEGIN
	CREATE DATABASE OT_Assessment_DB;
END;
GO

USE OT_Assessment_DB;
GO

IF OBJECT_ID(N'dbo.CasinoWagers', N'U') IS NOT NULL
BEGIN
	DROP TABLE dbo.CasinoWagers;
END;
GO

IF OBJECT_ID(N'dbo.Players', N'U') IS NOT NULL
BEGIN
	DROP TABLE dbo.Players;
END;
GO

CREATE TABLE dbo.Players
(
	AccountId UNIQUEIDENTIFIER NOT NULL,
	Username NVARCHAR(100) NOT NULL,
	CountryCode CHAR(2) NOT NULL,
	CreatedDateUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Players_CreatedDateUtc DEFAULT SYSUTCDATETIME(),
	UpdatedDateUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Players_UpdatedDateUtc DEFAULT SYSUTCDATETIME(),
	CONSTRAINT PK_Players PRIMARY KEY CLUSTERED (AccountId)
);
GO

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
GO

CREATE INDEX IX_CasinoWagers_AccountId_CreatedDateTime
	ON dbo.CasinoWagers (AccountId, CreatedDateTime DESC)
	INCLUDE (Provider, GameName, Amount);
GO

CREATE INDEX IX_CasinoWagers_AccountId_Amount
	ON dbo.CasinoWagers (AccountId)
	INCLUDE (Amount);
GO
