CREATE TABLE [dbo].[MeetingParticipantRoommate]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [MeetingParticipantId] INT NOT NULL,
    [MeetingPurchaseableItemId] INT NOT NULL,
    [RoommateParticipantId] INT NOT NULL,
    CONSTRAINT [PK_MeetingParticipantRoommate] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetingParticipantRoommate_MeetingParticipant] FOREIGN KEY ([MeetingParticipantId]) REFERENCES [dbo].[MeetingParticipant] ([Id]),
    CONSTRAINT [FK_MeetingParticipantRoommate_MeetingPurchaseableItem] FOREIGN KEY ([MeetingPurchaseableItemId]) REFERENCES [dbo].[MeetingPurchaseableItem] ([Id]),
    CONSTRAINT [FK_MeetingParticipantRoommate_RoommateParticipant] FOREIGN KEY ([RoommateParticipantId]) REFERENCES [dbo].[MeetingParticipant] ([Id]),
)
GO

-- One row per booking (booker and room item) and roommate, whatever the nights.
CREATE UNIQUE INDEX [IX_MeetingParticipantRoommate_Booking_Roommate] ON [MeetingParticipantRoommate] ([MeetingParticipantId], [MeetingPurchaseableItemId], [RoommateParticipantId])
GO
CREATE INDEX [IX_MeetingParticipantRoommate_MeetingPurchaseableItemId] ON [MeetingParticipantRoommate] ([MeetingPurchaseableItemId])
GO
CREATE INDEX [IX_MeetingParticipantRoommate_RoommateParticipantId] ON [MeetingParticipantRoommate] ([RoommateParticipantId])
GO