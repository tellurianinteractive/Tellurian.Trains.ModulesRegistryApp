CREATE TABLE [dbo].[UserActivity] (
    [UserId] INT     NOT NULL,
    [Month]  DATE    NOT NULL,
    [Kind]   TINYINT NOT NULL,
    [Count]  INT     NOT NULL,
    CONSTRAINT [PK_UserActivity] PRIMARY KEY CLUSTERED ([UserId] ASC, [Month] ASC, [Kind] ASC),
    CONSTRAINT [FK_UserActivity_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [CK_UserActivity_Kind] CHECK ([Kind] IN (1, 2, 3))
);