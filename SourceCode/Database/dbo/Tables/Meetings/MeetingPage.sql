CREATE TABLE [dbo].[MeetingPage] (
    [MeetingId] INT                NOT NULL,
    [Address]   NVARCHAR (500)     NOT NULL,
    [Text]      NVARCHAR (MAX)     NOT NULL,
    [FetchedAt] DATETIMEOFFSET (7) NOT NULL,
    CONSTRAINT [PK_MeetingPage] PRIMARY KEY CLUSTERED ([MeetingId] ASC),
    CONSTRAINT [FK_MeetingPage_Meeting] FOREIGN KEY ([MeetingId]) REFERENCES [dbo].[Meeting] ([Id]) ON DELETE CASCADE
);