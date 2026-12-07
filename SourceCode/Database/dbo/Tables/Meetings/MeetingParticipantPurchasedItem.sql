CREATE TABLE [dbo].[MeetingParticipantPurchasedItem]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [MeetingParticipantId] INT NOT NULL,
    [MeetingPurchaseableItemId] INT NOT NULL,
    [Day] TINYINT NULL,
    [Quantity] INT NOT NULL DEFAULT 1,
    [ItemPriceEuro] DECIMAL (9, 2) NOT NULL,
    [ItemPriceLocal] DECIMAL (9, 2) NULL,
    [LocalCurrency] NCHAR (3) NULL,
    [OrderedTime] DATETIMEOFFSET NOT NULL,
    [CancellationTime] DATETIMEOFFSET NULL,
    [InvoiceNumber] NVARCHAR (20) NULL,
    [InvoiceDateTime] DATETIMEOFFSET NULL,
    [PaymentDateTime] DATETIMEOFFSET NULL,
    [RefundDateTime] DATETIMEOFFSET NULL,
    CONSTRAINT [PK_MeetingParticipantPurchasedItem] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetingParticipantPurchasedItem_MeetingParticipant] FOREIGN KEY ([MeetingParticipantId]) REFERENCES [dbo].[MeetingParticipant] ([Id]),
    CONSTRAINT [FK_MeetingParticipantPurchasedItem_MeetingPurchaseableItem] FOREIGN KEY ([MeetingPurchaseableItemId]) REFERENCES [dbo].[MeetingPurchaseableItem] ([Id]),
)
GO

-- One row per participant, item and day (Day is NULL for an item bought for the whole meeting); more of the same is Quantity.
-- A cancelled order keeps its row (CancellationTime), so ordering it again takes the row back.
CREATE UNIQUE INDEX [IX_MeetingParticipantPurchasedItem_Participant_Item_Day] ON [MeetingParticipantPurchasedItem] ([MeetingParticipantId], [MeetingPurchaseableItemId], [Day])
GO
CREATE INDEX [IX_MeetingParticipantPurchasedItem_MeetingPurchaseableItemId] ON [MeetingParticipantPurchasedItem] ([MeetingPurchaseableItemId])
GO