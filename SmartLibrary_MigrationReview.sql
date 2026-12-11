BEGIN TRANSACTION;
ALTER TABLE [Books] ADD [RowVersion] rowversion NULL;

CREATE TABLE [Notifications] (
    [NotificationId] int NOT NULL IDENTITY,
    [RecipientUserId] int NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Message] nvarchar(2000) NOT NULL,
    [Type] nvarchar(50) NOT NULL,
    [RelatedId] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ReadAt] datetime2 NULL,
    [ActionUrl] nvarchar(200) NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationId])
);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261014000000_AddBookRowVersionAndNotifications', N'10.0.13');

COMMIT;
GO

