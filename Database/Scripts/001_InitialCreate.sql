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
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [ActorUserId] uniqueidentifier NULL,
        [Action] nvarchar(100) NOT NULL,
        [EntityName] nvarchar(100) NOT NULL,
        [EntityId] uniqueidentifier NULL,
        [DetailsJson] nvarchar(2000) NULL,
        [IpAddress] nvarchar(64) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [Organizations] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [SubscriptionPlan] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Organizations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [OwnerUsers] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [FullName] nvarchar(120) NOT NULL,
        [Email] nvarchar(200) NOT NULL,
        [PhoneNumber] nvarchar(20) NOT NULL,
        [PasswordHash] nvarchar(500) NOT NULL,
        [Role] int NOT NULL,
        [IsActive] bit NOT NULL,
        [LastLoginAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_OwnerUsers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OwnerUsers_Organizations_OrganizationId] FOREIGN KEY ([OrganizationId]) REFERENCES [Organizations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [Properties] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [AddressLine1] nvarchar(250) NOT NULL,
        [City] nvarchar(100) NOT NULL,
        [State] nvarchar(100) NOT NULL,
        [PinCode] nvarchar(10) NOT NULL,
        [ContactNumber] nvarchar(20) NOT NULL,
        [DefaultRentDueDay] int NOT NULL,
        [DefaultSecurityDeposit] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Properties] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Properties_Organizations_OrganizationId] FOREIGN KEY ([OrganizationId]) REFERENCES [Organizations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [Expenses] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [PropertyId] uniqueidentifier NOT NULL,
        [Category] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [ExpenseDate] date NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [RecordedByUserId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Expenses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Expenses_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [Rooms] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [PropertyId] uniqueidentifier NOT NULL,
        [RoomNumber] nvarchar(30) NOT NULL,
        [Floor] nvarchar(30) NOT NULL,
        [TotalBeds] int NOT NULL,
        [MonthlyRentPerBed] decimal(18,2) NOT NULL,
        [Status] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Rooms] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Rooms_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [Beds] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [PropertyId] uniqueidentifier NOT NULL,
        [RoomId] uniqueidentifier NOT NULL,
        [BedLabel] nvarchar(30) NOT NULL,
        [Status] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Beds] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Beds_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [TenantRegistrations] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [PropertyId] uniqueidentifier NOT NULL,
        [PreferredRoomId] uniqueidentifier NULL,
        [PreferredBedId] uniqueidentifier NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [IsRevoked] bit NOT NULL,
        [Status] int NOT NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [ReviewedByUserId] uniqueidentifier NULL,
        [RejectionReason] nvarchar(500) NULL,
        [FullName] nvarchar(150) NULL,
        [MobileNumber] nvarchar(20) NULL,
        [Email] nvarchar(200) NULL,
        [DateOfBirth] date NULL,
        [CurrentAddress] nvarchar(300) NULL,
        [PermanentAddress] nvarchar(300) NULL,
        [City] nvarchar(100) NULL,
        [State] nvarchar(100) NULL,
        [PinCode] nvarchar(10) NULL,
        [EmergencyContactName] nvarchar(150) NULL,
        [EmergencyContactRelationship] nvarchar(60) NULL,
        [EmergencyContactNumber] nvarchar(20) NULL,
        [ExpectedJoiningDate] date NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_TenantRegistrations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TenantRegistrations_Beds_PreferredBedId] FOREIGN KEY ([PreferredBedId]) REFERENCES [Beds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TenantRegistrations_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TenantRegistrations_Rooms_PreferredRoomId] FOREIGN KEY ([PreferredRoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [Tenants] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [PropertyId] uniqueidentifier NOT NULL,
        [RoomId] uniqueidentifier NULL,
        [BedId] uniqueidentifier NULL,
        [SourceRegistrationId] uniqueidentifier NULL,
        [FullName] nvarchar(150) NOT NULL,
        [MobileNumber] nvarchar(20) NOT NULL,
        [Email] nvarchar(200) NULL,
        [DateOfBirth] date NULL,
        [CurrentAddress] nvarchar(300) NULL,
        [PermanentAddress] nvarchar(300) NULL,
        [City] nvarchar(100) NULL,
        [State] nvarchar(100) NULL,
        [PinCode] nvarchar(10) NULL,
        [EmergencyContactName] nvarchar(150) NULL,
        [EmergencyContactRelationship] nvarchar(60) NULL,
        [EmergencyContactNumber] nvarchar(20) NULL,
        [JoiningDate] date NOT NULL,
        [VacatingDate] date NULL,
        [MonthlyRent] decimal(18,2) NOT NULL,
        [SecurityDeposit] decimal(18,2) NOT NULL,
        [Status] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Tenants] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Tenants_Beds_BedId] FOREIGN KEY ([BedId]) REFERENCES [Beds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Tenants_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Tenants_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Tenants_TenantRegistrations_SourceRegistrationId] FOREIGN KEY ([SourceRegistrationId]) REFERENCES [TenantRegistrations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [RentRecords] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [PropertyId] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [BillingYear] int NOT NULL,
        [BillingMonth] int NOT NULL,
        [DueAmount] decimal(18,2) NOT NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [DueDate] date NOT NULL,
        [Status] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_RentRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RentRecords_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RentRecords_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [Tenants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [TenantDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [TenantRegistrationId] uniqueidentifier NULL,
        [TenantId] uniqueidentifier NULL,
        [DocumentType] int NOT NULL,
        [OriginalFileName] nvarchar(255) NOT NULL,
        [StoredFileName] nvarchar(255) NOT NULL,
        [StorageRelativePath] nvarchar(500) NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [FileSizeBytes] bigint NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_TenantDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TenantDocuments_TenantRegistrations_TenantRegistrationId] FOREIGN KEY ([TenantRegistrationId]) REFERENCES [TenantRegistrations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TenantDocuments_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [Tenants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE TABLE [RentPayments] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [PropertyId] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [RentRecordId] uniqueidentifier NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [PaymentDate] date NOT NULL,
        [PaymentMethod] int NOT NULL,
        [ReferenceNumber] nvarchar(100) NULL,
        [Notes] nvarchar(300) NULL,
        [RecordedByUserId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_RentPayments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RentPayments_RentRecords_RentRecordId] FOREIGN KEY ([RentRecordId]) REFERENCES [RentRecords] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RentPayments_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [Tenants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_OrganizationId_CreatedAtUtc] ON [AuditLogs] ([OrganizationId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Beds_OrganizationId_PropertyId_Status] ON [Beds] ([OrganizationId], [PropertyId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Beds_OrganizationId_RoomId_BedLabel] ON [Beds] ([OrganizationId], [RoomId], [BedLabel]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Beds_RoomId] ON [Beds] ([RoomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Expenses_OrganizationId_PropertyId_ExpenseDate] ON [Expenses] ([OrganizationId], [PropertyId], [ExpenseDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Expenses_PropertyId] ON [Expenses] ([PropertyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OwnerUsers_Email] ON [OwnerUsers] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_OwnerUsers_OrganizationId] ON [OwnerUsers] ([OrganizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Properties_OrganizationId_Name] ON [Properties] ([OrganizationId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RentPayments_OrganizationId_PaymentDate] ON [RentPayments] ([OrganizationId], [PaymentDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RentPayments_OrganizationId_TenantId] ON [RentPayments] ([OrganizationId], [TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RentPayments_RentRecordId] ON [RentPayments] ([RentRecordId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RentPayments_TenantId] ON [RentPayments] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RentRecords_OrganizationId_BillingYear_BillingMonth_Status] ON [RentRecords] ([OrganizationId], [BillingYear], [BillingMonth], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RentRecords_OrganizationId_TenantId_BillingYear_BillingMonth] ON [RentRecords] ([OrganizationId], [TenantId], [BillingYear], [BillingMonth]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RentRecords_PropertyId] ON [RentRecords] ([PropertyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RentRecords_TenantId] ON [RentRecords] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Rooms_OrganizationId_PropertyId_RoomNumber] ON [Rooms] ([OrganizationId], [PropertyId], [RoomNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Rooms_PropertyId] ON [Rooms] ([PropertyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TenantDocuments_OrganizationId_TenantId] ON [TenantDocuments] ([OrganizationId], [TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TenantDocuments_OrganizationId_TenantRegistrationId] ON [TenantDocuments] ([OrganizationId], [TenantRegistrationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TenantDocuments_TenantId] ON [TenantDocuments] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TenantDocuments_TenantRegistrationId] ON [TenantDocuments] ([TenantRegistrationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TenantRegistrations_OrganizationId_PropertyId_Status] ON [TenantRegistrations] ([OrganizationId], [PropertyId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TenantRegistrations_PreferredBedId] ON [TenantRegistrations] ([PreferredBedId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TenantRegistrations_PreferredRoomId] ON [TenantRegistrations] ([PreferredRoomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TenantRegistrations_PropertyId] ON [TenantRegistrations] ([PropertyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TenantRegistrations_TokenHash] ON [TenantRegistrations] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Tenants_BedId] ON [Tenants] ([BedId]) WHERE [BedId] IS NOT NULL AND [Status] IN (1, 2)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Tenants_OrganizationId_MobileNumber] ON [Tenants] ([OrganizationId], [MobileNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Tenants_OrganizationId_PropertyId_Status] ON [Tenants] ([OrganizationId], [PropertyId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Tenants_PropertyId] ON [Tenants] ([PropertyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Tenants_RoomId] ON [Tenants] ([RoomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Tenants_SourceRegistrationId] ON [Tenants] ([SourceRegistrationId]) WHERE [SourceRegistrationId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207184103_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207184103_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

