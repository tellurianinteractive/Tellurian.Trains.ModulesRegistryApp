CREATE TABLE [dbo].[ApiCallerBlock] (
    [AddressHash]   CHAR (64)          NOT NULL,
    [FailedCount]   INT                NOT NULL,
    [FirstFailedAt] DATETIMEOFFSET (7) NOT NULL,
    [BlockedUntil]  DATETIMEOFFSET (7) NULL,
    CONSTRAINT [PK_ApiCallerBlock] PRIMARY KEY CLUSTERED ([AddressHash] ASC)
);