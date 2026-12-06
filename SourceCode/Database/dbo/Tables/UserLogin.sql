CREATE TABLE [dbo].[UserLogin] (
    [UserId]    INT                NOT NULL,
    [Timestamp] DATETIMEOFFSET (7) NOT NULL,
    [Type]      INT                NOT NULL,
    CONSTRAINT [PK_UserLogin] PRIMARY KEY CLUSTERED ([UserId] ASC, [Timestamp] ASC, [Type] ASC),
    CONSTRAINT [FK_UserLogin_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [CK_UserLogin_Type] CHECK ([Type] IN (1, 2, 3))
);