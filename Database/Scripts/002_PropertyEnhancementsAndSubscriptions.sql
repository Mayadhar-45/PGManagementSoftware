BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Properties]') AND [c].[name] = N'PinCode');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Properties] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Properties] ALTER COLUMN [PinCode] nvarchar(10) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    ALTER TABLE [Properties] ADD [Description] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    ALTER TABLE [Properties] ADD [PropertyType] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    ALTER TABLE [Properties] ADD [TotalFloors] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    ALTER TABLE [Organizations] ADD [HasUsedIntroductoryTrial] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE TABLE [OwnerNotifications] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [NotificationType] int NOT NULL,
        [DeduplicationKey] nvarchar(100) NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [IsRead] bit NOT NULL,
        [ReadAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_OwnerNotifications] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE TABLE [SubscriptionPlans] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Tagline] nvarchar(200) NOT NULL,
        [MonthlyPriceInr] decimal(18,2) NOT NULL,
        [YearlyPriceInr] decimal(18,2) NOT NULL,
        [MaxProperties] int NOT NULL,
        [DefaultTrialDays] int NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_SubscriptionPlans] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE TABLE [SystemSettings] (
        [Id] uniqueidentifier NOT NULL,
        [Key] nvarchar(100) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [Description] nvarchar(250) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_SystemSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE TABLE [OrganizationSubscriptions] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [SubscriptionPlanId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        [BillingCycle] int NOT NULL,
        [StartDateUtc] datetime2 NOT NULL,
        [EndDateUtc] datetime2 NOT NULL,
        [TrialEndsAtUtc] datetime2 NULL,
        [IsTrialUsed] bit NOT NULL,
        [CancelledAtUtc] datetime2 NULL,
        [AdminNotes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_OrganizationSubscriptions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrganizationSubscriptions_Organizations_OrganizationId] FOREIGN KEY ([OrganizationId]) REFERENCES [Organizations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrganizationSubscriptions_SubscriptionPlans_SubscriptionPlanId] FOREIGN KEY ([SubscriptionPlanId]) REFERENCES [SubscriptionPlans] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE TABLE [SubscriptionPlanEntitlements] (
        [Id] uniqueidentifier NOT NULL,
        [SubscriptionPlanId] uniqueidentifier NOT NULL,
        [FeatureKey] nvarchar(80) NOT NULL,
        [DisplayName] nvarchar(120) NOT NULL,
        [Category] nvarchar(60) NOT NULL,
        [IsEnabled] bit NOT NULL,
        [UsageLimit] int NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_SubscriptionPlanEntitlements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SubscriptionPlanEntitlements_SubscriptionPlans_SubscriptionPlanId] FOREIGN KEY ([SubscriptionPlanId]) REFERENCES [SubscriptionPlans] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE TABLE [SubscriptionTransactions] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [OrganizationSubscriptionId] uniqueidentifier NOT NULL,
        [SubscriptionPlanId] uniqueidentifier NOT NULL,
        [BillingCycle] int NOT NULL,
        [AmountInr] decimal(18,2) NOT NULL,
        [Status] int NOT NULL,
        [InvoiceNumber] nvarchar(60) NOT NULL,
        [PaymentReference] nvarchar(120) NULL,
        [PaymentMethod] nvarchar(50) NOT NULL,
        [PaidAtUtc] datetime2 NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_SubscriptionTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SubscriptionTransactions_OrganizationSubscriptions_OrganizationSubscriptionId] FOREIGN KEY ([OrganizationSubscriptionId]) REFERENCES [OrganizationSubscriptions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SubscriptionTransactions_SubscriptionPlans_SubscriptionPlanId] FOREIGN KEY ([SubscriptionPlanId]) REFERENCES [SubscriptionPlans] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE INDEX [IX_OrganizationSubscriptions_OrganizationId_Status] ON [OrganizationSubscriptions] ([OrganizationId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE INDEX [IX_OrganizationSubscriptions_SubscriptionPlanId] ON [OrganizationSubscriptions] ([SubscriptionPlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OwnerNotifications_OrganizationId_DeduplicationKey] ON [OwnerNotifications] ([OrganizationId], [DeduplicationKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE INDEX [IX_OwnerNotifications_OrganizationId_IsRead_CreatedAtUtc] ON [OwnerNotifications] ([OrganizationId], [IsRead], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SubscriptionPlanEntitlements_SubscriptionPlanId_FeatureKey] ON [SubscriptionPlanEntitlements] ([SubscriptionPlanId], [FeatureKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SubscriptionPlans_Code] ON [SubscriptionPlans] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SubscriptionTransactions_InvoiceNumber] ON [SubscriptionTransactions] ([InvoiceNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE INDEX [IX_SubscriptionTransactions_OrganizationId_CreatedAtUtc] ON [SubscriptionTransactions] ([OrganizationId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE INDEX [IX_SubscriptionTransactions_OrganizationSubscriptionId] ON [SubscriptionTransactions] ([OrganizationSubscriptionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE INDEX [IX_SubscriptionTransactions_SubscriptionPlanId] ON [SubscriptionTransactions] ([SubscriptionPlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SystemSettings_Key] ON [SystemSettings] ([Key]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207194118_PropertyEnhancementsAndSubscriptions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207194118_PropertyEnhancementsAndSubscriptions', N'10.0.15');
END;

COMMIT;
GO

