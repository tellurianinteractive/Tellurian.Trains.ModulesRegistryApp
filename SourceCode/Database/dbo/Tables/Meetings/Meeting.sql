CREATE TABLE [dbo].[Meeting] (
    [Id]                   INT           IDENTITY (1, 1) NOT NULL,
    [OrganiserGroupId]     INT           NOT NULL,
    [CityName]             NVARCHAR (50) NOT NULL,
    [VenueName]            NVARCHAR (50) NULL,
    [Name]                 NVARCHAR (50) NOT NULL,
    [StartDate]            DATETIME      NOT NULL,
    [EndDate]              DATETIME      NOT NULL,
    [Status]               INT           NOT NULL,
    [GroupDomainId]        INT           NULL,
    [Details]              NVARCHAR(MAX) NULL, 
    [Accomodation]         NVARCHAR(MAX) NULL, 
    [Food]                 NVARCHAR(MAX) NULL,
    [IsOrganiserInternal]  BIT NOT NULL DEFAULT 0  ,
    [ExternalLink]         VARCHAR(MAX) NULL, 
    [MeetingType]          INT NOT NULL DEFAULT 0, 
    [AccessKey]            UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), 
    [LatestArrivalTimeWithModules] TIME(0) NULL, 
    [EarliestDepartureTimeWithModules] TIME(0) NULL, 
    [VenueLocalityId]      INT NULL,
    [ExternalUid]          VARCHAR(100) NULL,
    [Scales]               NVARCHAR(50) NULL,
    [NearCityName]         NVARCHAR(50) NULL,
    CONSTRAINT [PK_Meeting] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Meeting_Group] FOREIGN KEY ([OrganiserGroupId]) REFERENCES [dbo].[Group] ([Id]),
    CONSTRAINT [FK_Meeting_GroupDomain] FOREIGN KEY ([GroupDomainId]) REFERENCES [dbo].[GroupDomain] ([Id]),
    CONSTRAINT [FK_Meeting_VenueLocality] FOREIGN KEY ([VenueLocalityId]) REFERENCES [dbo].[Locality] ([Id])

);
GO
CREATE INDEX [IX_Meeting_VenueLocalityId] ON [Meeting] ([VenueLocalityId]);
GO
CREATE UNIQUE NONCLUSTERED INDEX [IX_Meeting_ExternalUid]
    ON [dbo].[Meeting]([ExternalUid] ASC) WHERE ([ExternalUid] IS NOT NULL);
GO
CREATE TRIGGER [DeleteMeeting] ON [Meeting] INSTEAD OF DELETE
AS
BEGIN
    DELETE FROM [MeetingParticipant] WHERE [MeetingId] IN (SELECT Id FROM DELETED)
    DELETE FROM [Layout] WHERE [MeetingId] IN (SELECT Id FROM DELETED)
    DELETE FROM [Meeting] WHERE Id IN (SELECT Id FROM DELETED)
END
GO


