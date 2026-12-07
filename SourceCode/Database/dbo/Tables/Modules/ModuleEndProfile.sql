CREATE TABLE [dbo].[ModuleEndProfile] (
    [Id]            INT           IDENTITY (1, 1) NOT NULL,
    [ScaleId]       INT           NOT NULL,
    [Designation]   NVARCHAR (20) NOT NULL,
    [PdfDocumentId] INT           NULL,
    [ReferenceDocumentHref] NVARCHAR (500) NULL,
    [HeightMillimeter] INT        NULL,
    [WidthMillimeter] INT         NULL,
    [DrawingId]     INT           NULL,
    [ModuleStandardId] INT        NULL,
    [NumberOfTracks] INT          NULL,
    [IsDefault]     BIT           CONSTRAINT [DF_ModuleEndProfile_IsDefault] DEFAULT ((0)) NOT NULL,
    CONSTRAINT [PK_ModuleEndProfile] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ModuleEndProfile_Document] FOREIGN KEY ([PdfDocumentId]) REFERENCES [dbo].[Document] ([Id]),
    CONSTRAINT [FK_ModuleEndProfile_Drawing] FOREIGN KEY ([DrawingId]) REFERENCES [dbo].[Document] ([Id]),
    CONSTRAINT [FK_ModuleEndProfile_ModuleStandard] FOREIGN KEY ([ModuleStandardId]) REFERENCES [dbo].[ModuleStandard] ([Id]),
    CONSTRAINT [FK_ModuleEndProfile_Scale] FOREIGN KEY ([ScaleId]) REFERENCES [dbo].[Scale] ([Id])
);



