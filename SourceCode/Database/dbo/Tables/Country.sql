CREATE TABLE [dbo].[Country] (
    [Id]           INT           IDENTITY (1, 1) NOT NULL,
    [EnglishName]  NVARCHAR (50) NOT NULL,
    [IsoCode]       NCHAR (2)     NULL,
    [DomainSuffix] NCHAR (2)     NOT NULL,
    [Languages]    NVARCHAR (10) NULL,
    [PhoneNumber]  SMALLINT NOT NULL,
    [TimeZoneName] NVARCHAR (50) NULL,
    [IsFullySupported] BIT NOT NULL DEFAULT 0, 
    [Currency]     NCHAR (3)     NULL,
    CONSTRAINT [PK_Country] PRIMARY KEY CLUSTERED ([Id] ASC)
);

GO


