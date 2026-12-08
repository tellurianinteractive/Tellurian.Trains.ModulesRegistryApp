CREATE TABLE [dbo].[MeetingPurchaseableItem]
(
    [Id] INT IDENTITY (1, 1) NOT NULL, 
    [MeetingId] INT NOT NULL,
    [LayoutId] INT NULL,
    [Category] INT NOT NULL, 
    [Subtype] INT NULL,
    [Beds] INT NULL,
    [Description] NVARCHAR(50) NULL,
    [EnglishDescription] NVARCHAR(50) NULL,
    [NumberAvailable] INT NULL,
    [MaxPerParticipant] INT NULL,
    [ItemPriceEuro] DECIMAL (9, 2) NOT NULL,
    [ItemPriceLocal] DECIMAL (9, 2) NULL,
    [IsMandatory] BIT NOT NULL DEFAULT 0,
    [LastRefundableDate] DATE NULL,
    [AvailableDay1] BIT NOT NULL DEFAULT 0,
    [AvailableDay2] BIT NOT NULL DEFAULT 0,
    [AvailableDay3] BIT NOT NULL DEFAULT 0,
    [AvailableDay4] BIT NOT NULL DEFAULT 0,
    [AvailableDay5] BIT NOT NULL DEFAULT 0,
    [AvailableDay6] BIT NOT NULL DEFAULT 0,
    [AvailableNightBefore] BIT NOT NULL DEFAULT 0,
    [RequiredItemId] INT NULL,
    [IsAppliedAutomatically] BIT NOT NULL DEFAULT 0,
    CONSTRAINT [PK_MeetingPurchaseableItem] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetingPurchaseableItem_Meeting] FOREIGN KEY ([MeetingId]) REFERENCES [dbo].[Meeting] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_MeetingPurchaseableItem_Layout] FOREIGN KEY ([LayoutId]) REFERENCES [dbo].[Layout] ([Id]),
    CONSTRAINT [FK_MeetingPurchaseableItem_RequiredItem] FOREIGN KEY ([RequiredItemId]) REFERENCES [dbo].[MeetingPurchaseableItem] ([Id]),
)
GO

CREATE INDEX [IX_MeetingPurchaseableItem_MeetingId] ON [MeetingPurchaseableItem] ([MeetingId])
GO
CREATE INDEX [IX_MeetingPurchaseableItem_LayoutId] ON [MeetingPurchaseableItem] ([LayoutId])
GO
CREATE INDEX [IX_MeetingPurchaseableItem_RequiredItemId] ON [MeetingPurchaseableItem] ([RequiredItemId])
GO
