IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [Items] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(200) NOT NULL,
    [Weight] decimal(18,4) NOT NULL,
    [IsProcessed] bit NOT NULL,
    [ParentItemId] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Items] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Items_Items_ParentItemId] FOREIGN KEY ([ParentItemId]) REFERENCES [Items] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Items_IsProcessed] ON [Items] ([IsProcessed]);
GO

CREATE INDEX [IX_Items_ParentItemId] ON [Items] ([ParentItemId]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260325155701_InitialCreate', N'8.0.25');
GO

COMMIT;
GO

