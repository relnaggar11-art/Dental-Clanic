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

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Description] nvarchar(max) NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [LastLoginAtUtc] datetime2 NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NULL,
        [UserEmail] nvarchar(150) NULL,
        [Action] nvarchar(80) NOT NULL,
        [EntityName] nvarchar(80) NOT NULL,
        [EntityId] nvarchar(80) NULL,
        [OldValuesJson] nvarchar(max) NULL,
        [NewValuesJson] nvarchar(max) NULL,
        [IpAddress] nvarchar(45) NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [ClinicSettings] (
        [Id] uniqueidentifier NOT NULL,
        [ClinicName] nvarchar(150) NOT NULL,
        [Phone] nvarchar(30) NULL,
        [Email] nvarchar(150) NULL,
        [Address] nvarchar(300) NULL,
        [DefaultSlotMinutes] int NOT NULL,
        [CurrencyCode] varchar(3) NOT NULL,
        [TaxRatePercent] decimal(5,2) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ClinicSettings] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [Patients] (
        [Id] uniqueidentifier NOT NULL,
        [PatientCode] nvarchar(20) NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [Email] nvarchar(150) NULL,
        [NationalId] nvarchar(30) NULL,
        [DateOfBirth] date NOT NULL,
        [Gender] tinyint NOT NULL,
        [BloodType] varchar(5) NULL,
        [Address] nvarchar(300) NULL,
        [EmergencyContactName] nvarchar(150) NULL,
        [EmergencyContactPhone] nvarchar(30) NULL,
        [Allergies] nvarchar(1000) NULL,
        [ChronicConditions] nvarchar(1000) NULL,
        [Notes] nvarchar(1000) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedByUserId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_Patients] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [Procedures] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [DefaultPrice] decimal(18,2) NOT NULL,
        [EstimatedMinutes] int NOT NULL,
        [RequiresTooth] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_Procedures] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Procedures_Minutes] CHECK ([EstimatedMinutes] > 0),
        CONSTRAINT [CK_Procedures_Price] CHECK ([DefaultPrice] >= 0)
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [SurfaceCatalog] (
        [SurfaceCode] varchar(2) NOT NULL,
        [SurfaceName] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_SurfaceCatalog] PRIMARY KEY ([SurfaceCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [ToothCatalog] (
        [FdiCode] int NOT NULL,
        [DentitionType] tinyint NOT NULL,
        [Quadrant] tinyint NOT NULL,
        [Arch] tinyint NOT NULL,
        [ToothName] nvarchar(80) NOT NULL,
        [IsAnterior] bit NOT NULL,
        CONSTRAINT [PK_ToothCatalog] PRIMARY KEY ([FdiCode])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [Doctors] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [Specialization] nvarchar(100) NOT NULL,
        [LicenseNumber] nvarchar(50) NOT NULL,
        [Phone] nvarchar(30) NULL,
        [ConsultationFee] decimal(18,2) NOT NULL,
        [Bio] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_Doctors] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Doctors_ConsultationFee] CHECK ([ConsultationFee] >= 0),
        CONSTRAINT [FK_Doctors_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [Employees] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [JobTitle] nvarchar(100) NOT NULL,
        [Department] nvarchar(100) NULL,
        [HireDate] date NOT NULL,
        [BaseSalary] decimal(18,2) NOT NULL,
        [Phone] nvarchar(30) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_Employees] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Employees_BaseSalary] CHECK ([BaseSalary] >= 0),
        CONSTRAINT [FK_Employees_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [TokenFamilyId] uniqueidentifier NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [RevokedAtUtc] datetime2 NULL,
        [ReplacedByTokenHash] nvarchar(128) NULL,
        [CreatedByIp] nvarchar(45) NULL,
        [RevokedByIp] nvarchar(45) NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [Appointments] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [StartTimeUtc] datetime2 NOT NULL,
        [EndTimeUtc] datetime2 NOT NULL,
        [DurationMinutes] int NOT NULL,
        [Status] tinyint NOT NULL,
        [Reason] nvarchar(300) NULL,
        [Notes] nvarchar(1000) NULL,
        [CancellationReason] nvarchar(300) NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_Appointments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Appointments_Duration] CHECK ([DurationMinutes] BETWEEN 10 AND 240),
        CONSTRAINT [CK_Appointments_Range] CHECK ([EndTimeUtc] > [StartTimeUtc]),
        CONSTRAINT [FK_Appointments_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [DoctorSchedules] (
        [Id] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [DayOfWeek] int NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [SlotDurationMinutes] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_DoctorSchedules] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DoctorSchedules_SlotDuration] CHECK ([SlotDurationMinutes] BETWEEN 10 AND 120),
        CONSTRAINT [CK_DoctorSchedules_TimeRange] CHECK ([EndTime] > [StartTime]),
        CONSTRAINT [FK_DoctorSchedules_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [DoctorTimeOffs] (
        [Id] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [StartDateTimeUtc] datetime2 NOT NULL,
        [EndDateTimeUtc] datetime2 NOT NULL,
        [Reason] nvarchar(300) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_DoctorTimeOffs] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DoctorTimeOffs_Range] CHECK ([EndDateTimeUtc] > [StartDateTimeUtc]),
        CONSTRAINT [FK_DoctorTimeOffs_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [PatientToothStatuses] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [FdiCode] int NOT NULL,
        [StructuralStatus] tinyint NOT NULL,
        [UpdatedByDoctorId] uniqueidentifier NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_PatientToothStatuses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientToothStatuses_Doctors_UpdatedByDoctorId] FOREIGN KEY ([UpdatedByDoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientToothStatuses_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientToothStatuses_ToothCatalog_FdiCode] FOREIGN KEY ([FdiCode]) REFERENCES [ToothCatalog] ([FdiCode]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [TreatmentPlans] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [Status] tinyint NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_TreatmentPlans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TreatmentPlans_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TreatmentPlans_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [MedicalRecords] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NULL,
        [ChiefComplaint] nvarchar(500) NOT NULL,
        [ExaminationFindings] nvarchar(2000) NULL,
        [ClinicalNotes] nvarchar(4000) NULL,
        [IsFinalized] bit NOT NULL,
        [FinalizedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_MedicalRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MedicalRecords_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MedicalRecords_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MedicalRecords_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [Invoices] (
        [Id] uniqueidentifier NOT NULL,
        [InvoiceNumber] nvarchar(30) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [TreatmentPlanId] uniqueidentifier NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [Status] tinyint NOT NULL,
        [IssuedAtUtc] datetime2 NULL,
        [DueDate] date NULL,
        [VoidReason] nvarchar(300) NULL,
        [Notes] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_Invoices] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Invoices_Amounts] CHECK ([TotalAmount] >= 0 AND [PaidAmount] >= 0 AND [PaidAmount] <= [TotalAmount]),
        CONSTRAINT [FK_Invoices_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_TreatmentPlans_TreatmentPlanId] FOREIGN KEY ([TreatmentPlanId]) REFERENCES [TreatmentPlans] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [TreatmentItems] (
        [Id] uniqueidentifier NOT NULL,
        [TreatmentPlanId] uniqueidentifier NOT NULL,
        [ProcedureId] uniqueidentifier NOT NULL,
        [FdiCode] int NULL,
        [SurfaceCode] varchar(2) NULL,
        [UnitPriceSnapshot] decimal(18,2) NOT NULL,
        [Quantity] int NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [Status] tinyint NOT NULL,
        [CompletedAtUtc] datetime2 NULL,
        [AppointmentId] uniqueidentifier NULL,
        [Notes] nvarchar(500) NULL,
        CONSTRAINT [PK_TreatmentItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TreatmentItems_Discount] CHECK ([DiscountAmount] >= 0),
        CONSTRAINT [CK_TreatmentItems_Price] CHECK ([UnitPriceSnapshot] >= 0),
        CONSTRAINT [CK_TreatmentItems_Qty] CHECK ([Quantity] >= 1),
        CONSTRAINT [FK_TreatmentItems_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TreatmentItems_Procedures_ProcedureId] FOREIGN KEY ([ProcedureId]) REFERENCES [Procedures] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TreatmentItems_SurfaceCatalog_SurfaceCode] FOREIGN KEY ([SurfaceCode]) REFERENCES [SurfaceCatalog] ([SurfaceCode]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TreatmentItems_ToothCatalog_FdiCode] FOREIGN KEY ([FdiCode]) REFERENCES [ToothCatalog] ([FdiCode]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TreatmentItems_TreatmentPlans_TreatmentPlanId] FOREIGN KEY ([TreatmentPlanId]) REFERENCES [TreatmentPlans] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [Diagnoses] (
        [Id] uniqueidentifier NOT NULL,
        [MedicalRecordId] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [FdiToothCode] int NULL,
        [SurfaceCode] varchar(2) NULL,
        CONSTRAINT [PK_Diagnoses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Diagnoses_MedicalRecords_MedicalRecordId] FOREIGN KEY ([MedicalRecordId]) REFERENCES [MedicalRecords] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Diagnoses_SurfaceCatalog_SurfaceCode] FOREIGN KEY ([SurfaceCode]) REFERENCES [SurfaceCatalog] ([SurfaceCode]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Diagnoses_ToothCatalog_FdiToothCode] FOREIGN KEY ([FdiToothCode]) REFERENCES [ToothCatalog] ([FdiCode]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [MedicalRecordAddenda] (
        [Id] uniqueidentifier NOT NULL,
        [MedicalRecordId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [Note] nvarchar(2000) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_MedicalRecordAddenda] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MedicalRecordAddenda_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MedicalRecordAddenda_MedicalRecords_MedicalRecordId] FOREIGN KEY ([MedicalRecordId]) REFERENCES [MedicalRecords] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [PatientAttachments] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [MedicalRecordId] uniqueidentifier NULL,
        [UploadedByUserId] uniqueidentifier NOT NULL,
        [Category] tinyint NOT NULL,
        [OriginalFileName] nvarchar(255) NOT NULL,
        [StoredFileName] nvarchar(255) NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [FileSizeBytes] bigint NOT NULL,
        [Notes] nvarchar(500) NULL,
        [UploadedAtUtc] datetime2 NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_PatientAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PatientAttachments_Size] CHECK ([FileSizeBytes] > 0),
        CONSTRAINT [FK_PatientAttachments_MedicalRecords_MedicalRecordId] FOREIGN KEY ([MedicalRecordId]) REFERENCES [MedicalRecords] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientAttachments_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [Prescriptions] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NULL,
        [MedicalRecordId] uniqueidentifier NULL,
        [Notes] nvarchar(500) NULL,
        [IssuedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Prescriptions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Prescriptions_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Prescriptions_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Prescriptions_MedicalRecords_MedicalRecordId] FOREIGN KEY ([MedicalRecordId]) REFERENCES [MedicalRecords] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Prescriptions_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [Payments] (
        [Id] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [PaymentMethod] tinyint NOT NULL,
        [ReferenceNumber] nvarchar(100) NULL,
        [Notes] nvarchar(300) NULL,
        [PaidAtUtc] datetime2 NOT NULL,
        [RecordedByUserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Payments_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [FK_Payments_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [InvoiceItems] (
        [Id] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [TreatmentItemId] uniqueidentifier NULL,
        [ProcedureId] uniqueidentifier NOT NULL,
        [Description] nvarchar(200) NOT NULL,
        [FdiCode] int NULL,
        [Quantity] int NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_InvoiceItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_InvoiceItems_LineTotal] CHECK ([LineTotal] >= 0 AND [UnitPrice] >= 0 AND [Quantity] >= 1),
        CONSTRAINT [FK_InvoiceItems_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_InvoiceItems_Procedures_ProcedureId] FOREIGN KEY ([ProcedureId]) REFERENCES [Procedures] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InvoiceItems_TreatmentItems_TreatmentItemId] FOREIGN KEY ([TreatmentItemId]) REFERENCES [TreatmentItems] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [ToothConditions] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [FdiCode] int NOT NULL,
        [SurfaceCode] varchar(2) NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [MedicalRecordId] uniqueidentifier NULL,
        [TreatmentItemId] uniqueidentifier NULL,
        [ConditionType] tinyint NOT NULL,
        [ConditionStatus] tinyint NOT NULL,
        [Material] nvarchar(60) NULL,
        [Notes] nvarchar(500) NULL,
        [RecordedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ToothConditions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ToothConditions_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ToothConditions_MedicalRecords_MedicalRecordId] FOREIGN KEY ([MedicalRecordId]) REFERENCES [MedicalRecords] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ToothConditions_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ToothConditions_SurfaceCatalog_SurfaceCode] FOREIGN KEY ([SurfaceCode]) REFERENCES [SurfaceCatalog] ([SurfaceCode]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ToothConditions_ToothCatalog_FdiCode] FOREIGN KEY ([FdiCode]) REFERENCES [ToothCatalog] ([FdiCode]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ToothConditions_TreatmentItems_TreatmentItemId] FOREIGN KEY ([TreatmentItemId]) REFERENCES [TreatmentItems] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE TABLE [PrescriptionItems] (
        [Id] uniqueidentifier NOT NULL,
        [PrescriptionId] uniqueidentifier NOT NULL,
        [MedicationName] nvarchar(150) NOT NULL,
        [Dosage] nvarchar(100) NOT NULL,
        [Frequency] nvarchar(100) NOT NULL,
        [Duration] nvarchar(100) NOT NULL,
        [Instructions] nvarchar(300) NULL,
        CONSTRAINT [PK_PrescriptionItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PrescriptionItems_Prescriptions_PrescriptionId] FOREIGN KEY ([PrescriptionId]) REFERENCES [Prescriptions] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Appointments_DoctorId_StartTimeUtc_EndTimeUtc] ON [Appointments] ([DoctorId], [StartTimeUtc], [EndTimeUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Appointments_PatientId_StartTimeUtc] ON [Appointments] ([PatientId], [StartTimeUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_EntityName_EntityId] ON [AuditLogs] ([EntityName], [EntityId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_OccurredAtUtc] ON [AuditLogs] ([OccurredAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Diagnoses_FdiToothCode] ON [Diagnoses] ([FdiToothCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Diagnoses_MedicalRecordId] ON [Diagnoses] ([MedicalRecordId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Diagnoses_SurfaceCode] ON [Diagnoses] ([SurfaceCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Doctors_LicenseNumber] ON [Doctors] ([LicenseNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Doctors_UserId] ON [Doctors] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_DoctorSchedules_DoctorId_DayOfWeek] ON [DoctorSchedules] ([DoctorId], [DayOfWeek]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_DoctorTimeOffs_DoctorId_StartDateTimeUtc_EndDateTimeUtc] ON [DoctorTimeOffs] ([DoctorId], [StartDateTimeUtc], [EndDateTimeUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Employees_UserId] ON [Employees] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_InvoiceItems_InvoiceId] ON [InvoiceItems] ([InvoiceId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_InvoiceItems_ProcedureId] ON [InvoiceItems] ([ProcedureId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InvoiceItems_TreatmentItemId] ON [InvoiceItems] ([TreatmentItemId]) WHERE [TreatmentItemId] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Invoices_InvoiceNumber] ON [Invoices] ([InvoiceNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Invoices_IssuedAtUtc] ON [Invoices] ([IssuedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Invoices_PatientId_Status] ON [Invoices] ([PatientId], [Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Invoices_TreatmentPlanId] ON [Invoices] ([TreatmentPlanId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MedicalRecordAddenda_DoctorId] ON [MedicalRecordAddenda] ([DoctorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MedicalRecordAddenda_MedicalRecordId] ON [MedicalRecordAddenda] ([MedicalRecordId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MedicalRecords_AppointmentId] ON [MedicalRecords] ([AppointmentId]) WHERE [AppointmentId] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MedicalRecords_DoctorId] ON [MedicalRecords] ([DoctorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MedicalRecords_PatientId_CreatedAtUtc] ON [MedicalRecords] ([PatientId], [CreatedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PatientAttachments_MedicalRecordId] ON [PatientAttachments] ([MedicalRecordId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PatientAttachments_PatientId] ON [PatientAttachments] ([PatientId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PatientAttachments_StoredFileName] ON [PatientAttachments] ([StoredFileName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Patients_FullName] ON [Patients] ([FullName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Patients_NationalId] ON [Patients] ([NationalId]) WHERE [NationalId] IS NOT NULL AND [IsDeleted] = 0');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Patients_PatientCode] ON [Patients] ([PatientCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Patients_Phone] ON [Patients] ([Phone]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PatientToothStatuses_FdiCode] ON [PatientToothStatuses] ([FdiCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PatientToothStatuses_PatientId_FdiCode] ON [PatientToothStatuses] ([PatientId], [FdiCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PatientToothStatuses_UpdatedByDoctorId] ON [PatientToothStatuses] ([UpdatedByDoctorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Payments_InvoiceId_PaidAtUtc] ON [Payments] ([InvoiceId], [PaidAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PrescriptionItems_PrescriptionId] ON [PrescriptionItems] ([PrescriptionId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Prescriptions_AppointmentId] ON [Prescriptions] ([AppointmentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Prescriptions_DoctorId] ON [Prescriptions] ([DoctorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Prescriptions_MedicalRecordId] ON [Prescriptions] ([MedicalRecordId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Prescriptions_PatientId_IssuedAtUtc] ON [Prescriptions] ([PatientId], [IssuedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Procedures_Code] ON [Procedures] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ToothConditions_DoctorId] ON [ToothConditions] ([DoctorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ToothConditions_FdiCode] ON [ToothConditions] ([FdiCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ToothConditions_MedicalRecordId] ON [ToothConditions] ([MedicalRecordId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ToothConditions_PatientId_FdiCode_RecordedAtUtc] ON [ToothConditions] ([PatientId], [FdiCode], [RecordedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ToothConditions_SurfaceCode] ON [ToothConditions] ([SurfaceCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ToothConditions_TreatmentItemId] ON [ToothConditions] ([TreatmentItemId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TreatmentItems_AppointmentId] ON [TreatmentItems] ([AppointmentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TreatmentItems_FdiCode] ON [TreatmentItems] ([FdiCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TreatmentItems_ProcedureId] ON [TreatmentItems] ([ProcedureId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TreatmentItems_SurfaceCode] ON [TreatmentItems] ([SurfaceCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TreatmentItems_TreatmentPlanId] ON [TreatmentItems] ([TreatmentPlanId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TreatmentPlans_DoctorId] ON [TreatmentPlans] ([DoctorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TreatmentPlans_PatientId_Status] ON [TreatmentPlans] ([PatientId], [Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202170529_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202170529_InitialCreate', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172528_AddInventoryModule'
)
BEGIN
    CREATE TABLE [InventoryItems] (
        [Id] uniqueidentifier NOT NULL,
        [Sku] nvarchar(40) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [Unit] nvarchar(30) NOT NULL,
        [QuantityOnHand] int NOT NULL,
        [ReorderLevel] int NOT NULL,
        [UnitCost] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedByUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_InventoryItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_InventoryItems_Cost] CHECK ([UnitCost] >= 0),
        CONSTRAINT [CK_InventoryItems_Qty] CHECK ([QuantityOnHand] >= 0),
        CONSTRAINT [CK_InventoryItems_Reorder] CHECK ([ReorderLevel] >= 0)
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172528_AddInventoryModule'
)
BEGIN
    CREATE TABLE [InventoryTransactions] (
        [Id] uniqueidentifier NOT NULL,
        [InventoryItemId] uniqueidentifier NOT NULL,
        [TransactionType] tinyint NOT NULL,
        [QuantityChange] int NOT NULL,
        [BalanceAfter] int NOT NULL,
        [Notes] nvarchar(300) NULL,
        [PerformedByUserId] uniqueidentifier NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_InventoryTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InventoryTransactions_InventoryItems_InventoryItemId] FOREIGN KEY ([InventoryItemId]) REFERENCES [InventoryItems] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172528_AddInventoryModule'
)
BEGIN
    CREATE INDEX [IX_InventoryItems_IsActive_QuantityOnHand_ReorderLevel] ON [InventoryItems] ([IsActive], [QuantityOnHand], [ReorderLevel]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172528_AddInventoryModule'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InventoryItems_Sku] ON [InventoryItems] ([Sku]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172528_AddInventoryModule'
)
BEGIN
    CREATE INDEX [IX_InventoryTransactions_InventoryItemId_OccurredAtUtc] ON [InventoryTransactions] ([InventoryItemId], [OccurredAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202172528_AddInventoryModule'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202172528_AddInventoryModule', N'8.0.11');
END;
GO

COMMIT;
GO

