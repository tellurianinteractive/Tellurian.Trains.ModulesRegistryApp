CREATE TABLE [dbo].[ScheduledTaskRun] (
    [Name]            NVARCHAR (50)      NOT NULL,
    [LastStartedAt]   DATETIMEOFFSET (7) NULL,
    [LastCompletedAt] DATETIMEOFFSET (7) NULL,
    [LastResult]      NVARCHAR (200)     NULL,
    CONSTRAINT [PK_ScheduledTaskRun] PRIMARY KEY CLUSTERED ([Name] ASC)
);