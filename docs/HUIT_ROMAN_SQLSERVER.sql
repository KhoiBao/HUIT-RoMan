-- ============================================================================
-- HỆ THỐNG QUẢN LÝ VÀ ĐẶT PHÒNG THƯ VIỆN HUIT (HUIT-RoMan)
-- KHOA CÔNG NGHỆ THÔNG TIN - ĐẠI HỌC CÔNG THƯƠNG TP.HCM (HUIT)
-- SCRIPT TẠO BẢNG & TẠO KHÓA (MICROSOFT SQL SERVER)
-- Bao gồm: 35 Bảng + Khóa chính (PK) + Khóa ngoại (FK)
-- ============================================================================

USE [master];
GO
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'HuitRoManDb')
BEGIN
    CREATE DATABASE [HuitRoManDb];
END
GO
USE [HuitRoManDb];
GO

-- XÓA BẢNG CŨ NẾU ĐÃ TỒN TẠI (THEO THỨ TỰ NGƯỢC)

IF OBJECT_ID(N'[dbo].[ChatMessages]', N'U') IS NOT NULL DROP TABLE [dbo].[ChatMessages];
IF OBJECT_ID(N'[dbo].[ChatConversations]', N'U') IS NOT NULL DROP TABLE [dbo].[ChatConversations];
IF OBJECT_ID(N'[dbo].[Notifications]', N'U') IS NOT NULL DROP TABLE [dbo].[Notifications];
IF OBJECT_ID(N'[dbo].[SystemSettings]', N'U') IS NOT NULL DROP TABLE [dbo].[SystemSettings];
IF OBJECT_ID(N'[dbo].[WorkingHours]', N'U') IS NOT NULL DROP TABLE [dbo].[WorkingHours];
IF OBJECT_ID(N'[dbo].[ShiftLogs]', N'U') IS NOT NULL DROP TABLE [dbo].[ShiftLogs];
IF OBJECT_ID(N'[dbo].[EmployeeShift]', N'U') IS NOT NULL DROP TABLE [dbo].[EmployeeShift];
IF OBJECT_ID(N'[dbo].[Shifts]', N'U') IS NOT NULL DROP TABLE [dbo].[Shifts];
IF OBJECT_ID(N'[dbo].[IncidentReports]', N'U') IS NOT NULL DROP TABLE [dbo].[IncidentReports];
IF OBJECT_ID(N'[dbo].[ViolationAttachments]', N'U') IS NOT NULL DROP TABLE [dbo].[ViolationAttachments];
IF OBJECT_ID(N'[dbo].[ViolationRecords]', N'U') IS NOT NULL DROP TABLE [dbo].[ViolationRecords];
IF OBJECT_ID(N'[dbo].[ViolationTypes]', N'U') IS NOT NULL DROP TABLE [dbo].[ViolationTypes];
IF OBJECT_ID(N'[dbo].[Feedbacks]', N'U') IS NOT NULL DROP TABLE [dbo].[Feedbacks];
IF OBJECT_ID(N'[dbo].[EquipmentConditionLogs]', N'U') IS NOT NULL DROP TABLE [dbo].[EquipmentConditionLogs];
IF OBJECT_ID(N'[dbo].[SessionReminders]', N'U') IS NOT NULL DROP TABLE [dbo].[SessionReminders];
IF OBJECT_ID(N'[dbo].[UsageSessions]', N'U') IS NOT NULL DROP TABLE [dbo].[UsageSessions];
IF OBJECT_ID(N'[dbo].[BookingExtensions]', N'U') IS NOT NULL DROP TABLE [dbo].[BookingExtensions];
IF OBJECT_ID(N'[dbo].[ApprovalHistories]', N'U') IS NOT NULL DROP TABLE [dbo].[ApprovalHistories];
IF OBJECT_ID(N'[dbo].[BookingDetails]', N'U') IS NOT NULL DROP TABLE [dbo].[BookingDetails];
IF OBJECT_ID(N'[dbo].[Bookings]', N'U') IS NOT NULL DROP TABLE [dbo].[Bookings];
IF OBJECT_ID(N'[dbo].[MaintenanceRecords]', N'U') IS NOT NULL DROP TABLE [dbo].[MaintenanceRecords];
IF OBJECT_ID(N'[dbo].[RoomEquipments]', N'U') IS NOT NULL DROP TABLE [dbo].[RoomEquipments];
IF OBJECT_ID(N'[dbo].[Equipments]', N'U') IS NOT NULL DROP TABLE [dbo].[Equipments];
IF OBJECT_ID(N'[dbo].[EquipmentCategories]', N'U') IS NOT NULL DROP TABLE [dbo].[EquipmentCategories];
IF OBJECT_ID(N'[dbo].[RoomTypeConditions]', N'U') IS NOT NULL DROP TABLE [dbo].[RoomTypeConditions];
IF OBJECT_ID(N'[dbo].[UsageConditions]', N'U') IS NOT NULL DROP TABLE [dbo].[UsageConditions];
IF OBJECT_ID(N'[dbo].[Periods]', N'U') IS NOT NULL DROP TABLE [dbo].[Periods];
IF OBJECT_ID(N'[dbo].[Rooms]', N'U') IS NOT NULL DROP TABLE [dbo].[Rooms];
IF OBJECT_ID(N'[dbo].[RoomTypes]', N'U') IS NOT NULL DROP TABLE [dbo].[RoomTypes];
IF OBJECT_ID(N'[dbo].[UserRestrictions]', N'U') IS NOT NULL DROP TABLE [dbo].[UserRestrictions];
IF OBJECT_ID(N'[dbo].[Employees]', N'U') IS NOT NULL DROP TABLE [dbo].[Employees];
IF OBJECT_ID(N'[dbo].[AspNetUserRoles]', N'U') IS NOT NULL DROP TABLE [dbo].[AspNetUserRoles];
IF OBJECT_ID(N'[dbo].[AspNetUsers]', N'U') IS NOT NULL DROP TABLE [dbo].[AspNetUsers];
IF OBJECT_ID(N'[dbo].[AspNetRoles]', N'U') IS NOT NULL DROP TABLE [dbo].[AspNetRoles];
IF OBJECT_ID(N'[dbo].[Departments]', N'U') IS NOT NULL DROP TABLE [dbo].[Departments];

GO
-- ============================================================================
-- TẠO CÁC BẢNG DỮ LIỆU & KHÓA CHÍNH (PRIMARY KEYS)
-- ============================================================================

-- Bảng: [Departments]
CREATE TABLE [dbo].[Departments] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Name] NVARCHAR(255) NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [Type] NVARCHAR(100) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_Departments] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [AspNetRoles]
CREATE TABLE [dbo].[AspNetRoles] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [ConcurrencyStamp] NVARCHAR(MAX) NULL,
    [Name] NVARCHAR(256) NULL,
    [NormalizedName] NVARCHAR(256) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [AspNetUsers]
CREATE TABLE [dbo].[AspNetUsers] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CardCode] NVARCHAR(50) NOT NULL,
    [ConcurrencyStamp] NVARCHAR(MAX) NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [DepartmentId] INT NULL,
    [Email] NVARCHAR(256) NULL,
    [FullName] NVARCHAR(255) NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [LockoutEnabled] BIT NOT NULL,
    [LockoutEnd] DATETIMEOFFSET NULL,
    [NormalizedEmail] NVARCHAR(256) NULL,
    [NormalizedUserName] NVARCHAR(256) NULL,
    [OtpExpiresAt] DATETIME2 NULL,
    [OtpFailedAttempts] INT NOT NULL,
    [OtpHash] NVARCHAR(MAX) NULL,
    [PasswordHash] NVARCHAR(MAX) NULL,
    [PhoneNumber] NVARCHAR(MAX) NULL,
    [SecurityStamp] NVARCHAR(MAX) NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UserName] NVARCHAR(256) NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [AspNetUserRoles]
CREATE TABLE [dbo].[AspNetUserRoles] (
    [UserId] INT NOT NULL,
    [RoleId] INT NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY CLUSTERED ([UserId], [RoleId])
);
GO

-- Bảng: [Employees]
CREATE TABLE [dbo].[Employees] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Code] NVARCHAR(50) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [HireDate] DATETIME2 NULL,
    [IsDeleted] BIT NOT NULL,
    [Position] NVARCHAR(100) NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UserId] INT NOT NULL,
    CONSTRAINT [PK_Employees] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [UserRestrictions]
CREATE TABLE [dbo].[UserRestrictions] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [EndAt] DATETIME2 NULL,
    [IsDeleted] BIT NOT NULL,
    [Reason] NVARCHAR(MAX) NOT NULL,
    [RestrictionType] NVARCHAR(100) NOT NULL,
    [StartAt] DATETIME2 NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UserId] INT NOT NULL,
    CONSTRAINT [PK_UserRestrictions] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [RoomTypes]
CREATE TABLE [dbo].[RoomTypes] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [DefaultCapacity] INT NOT NULL,
    [DepartmentId] INT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [IsBookingByPeriod] BIT NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Name] NVARCHAR(255) NOT NULL,
    [RequiresSecondApproval] BIT NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_RoomTypes] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [Rooms]
CREATE TABLE [dbo].[Rooms] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Building] NVARCHAR(100) NOT NULL,
    [Capacity] INT NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [Floor] NVARCHAR(50) NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Name] NVARCHAR(255) NOT NULL,
    [RoomCode] NVARCHAR(50) NOT NULL,
    [RoomNumber] NVARCHAR(50) NOT NULL,
    [RoomTypeId] INT NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_Rooms] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [Periods]
CREATE TABLE [dbo].[Periods] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [EndTime] TIME NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Name] NVARCHAR(50) NOT NULL,
    [RoomTypeId] INT NULL,
    [StartTime] TIME NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_Periods] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [UsageConditions]
CREATE TABLE [dbo].[UsageConditions] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Code] NVARCHAR(50) NOT NULL,
    [Content] NVARCHAR(MAX) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Name] NVARCHAR(255) NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [Type] INT NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_UsageConditions] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [RoomTypeConditions]
CREATE TABLE [dbo].[RoomTypeConditions] (
    [RoomTypeId] INT NOT NULL,
    [UsageConditionId] INT NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [IsRequired] BIT NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [Value] NVARCHAR(MAX) NOT NULL,
    CONSTRAINT [PK_RoomTypeConditions] PRIMARY KEY CLUSTERED ([RoomTypeId], [UsageConditionId])
);
GO

-- Bảng: [EquipmentCategories]
CREATE TABLE [dbo].[EquipmentCategories] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Name] NVARCHAR(255) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_EquipmentCategories] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [Equipments]
CREATE TABLE [dbo].[Equipments] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [AvailableQuantity] INT NOT NULL,
    [Code] NVARCHAR(50) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [EquipmentCategoryId] INT NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Name] NVARCHAR(255) NOT NULL,
    [PurchaseDate] DATETIME2 NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [TotalQuantity] INT NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_Equipments] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [RoomEquipments]
CREATE TABLE [dbo].[RoomEquipments] (
    [RoomId] INT NOT NULL,
    [EquipmentId] INT NOT NULL,
    [AssignedDate] DATETIME2 NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Quantity] INT NOT NULL,
    [RemovedDate] DATETIME2 NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_RoomEquipments] PRIMARY KEY CLUSTERED ([RoomId], [EquipmentId])
);
GO

-- Bảng: [MaintenanceRecords]
CREATE TABLE [dbo].[MaintenanceRecords] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CompletionDate] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [DetectedDate] DATETIME2 NOT NULL,
    [EmployeeId] INT NOT NULL,
    [EquipmentId] INT NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [IssueDescription] NVARCHAR(MAX) NOT NULL,
    [IssueType] NVARCHAR(100) NOT NULL,
    [StartDate] DATETIME2 NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_MaintenanceRecords] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [Bookings]
CREATE TABLE [dbo].[Bookings] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [ActivityName] NVARCHAR(255) NOT NULL,
    [ApprovalMode] NVARCHAR(10) NULL,
    [ApprovedAt] DATETIME2 NULL,
    [ApprovedByUserId] INT NULL,
    [CancelReason] NVARCHAR(50) NULL,
    [CancelReasonDetail] NVARCHAR(1000) NULL,
    [CancelSource] NVARCHAR(20) NULL,
    [CheckedInAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [GuestCount] INT NOT NULL,
    [IdempotencyKey] NVARCHAR(64) NULL,
    [IsDeleted] BIT NOT NULL,
    [Note] NVARCHAR(MAX) NOT NULL,
    [Purpose] NVARCHAR(MAX) NOT NULL,
    [RejectionReason] NVARCHAR(MAX) NOT NULL,
    [RequestedAt] DATETIME2 NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UserId] INT NOT NULL,
    CONSTRAINT [PK_Bookings] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [BookingDetails]
CREATE TABLE [dbo].[BookingDetails] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [ApprovalMode] NVARCHAR(10) NULL,
    [ApprovedAt] DATETIME2 NULL,
    [ApprovedByUserId] INT NULL,
    [BookingId] INT NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [EndAt] DATETIME2 NOT NULL,
    [EndPeriodId] INT NULL,
    [GuestCount] INT NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Purpose] NVARCHAR(MAX) NOT NULL,
    [RejectionReason] NVARCHAR(MAX) NOT NULL,
    [RoomId] INT NOT NULL,
    [StartAt] DATETIME2 NOT NULL,
    [StartPeriodId] INT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_BookingDetails] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [ApprovalHistories]
CREATE TABLE [dbo].[ApprovalHistories] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [ActorUserId] INT NULL,
    [ApprovalMode] NVARCHAR(10) NULL,
    [BookingId] INT NOT NULL,
    [Comment] NVARCHAR(MAX) NOT NULL,
    [DecidedAt] DATETIME2 NOT NULL,
    [EmployeeId] INT NULL,
    [Level] INT NULL,
    [Status] INT NOT NULL,
    CONSTRAINT [PK_ApprovalHistories] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [BookingExtensions]
CREATE TABLE [dbo].[BookingExtensions] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [BookingDetailId] INT NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [NewEndAt] DATETIME2 NOT NULL,
    [NewEndPeriodId] INT NULL,
    [Note] NVARCHAR(2000) NULL,
    [PreviousEndAt] DATETIME2 NOT NULL,
    [PreviousEndPeriodId] INT NULL,
    [RequestedAt] DATETIME2 NOT NULL,
    [RequestedByUserId] INT NOT NULL,
    [Status] NVARCHAR(30) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UsageSessionId] INT NOT NULL,
    CONSTRAINT [PK_BookingExtensions] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [UsageSessions]
CREATE TABLE [dbo].[UsageSessions] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [ActualCheckIn] DATETIME2 NULL,
    [ActualCheckOut] DATETIME2 NULL,
    [ActualGuestCount] INT NULL,
    [BookingDetailId] INT NOT NULL,
    [Cleaned] BIT NULL,
    [ConfirmationCode] NVARCHAR(50) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [DevicesOk] BIT NULL,
    [IsDeleted] BIT NOT NULL,
    [LightsOff] BIT NULL,
    [StaffNote] NVARCHAR(2000) NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UserId] INT NOT NULL,
    CONSTRAINT [PK_UsageSessions] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [SessionReminders]
CREATE TABLE [dbo].[SessionReminders] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [EscalatedToViolation] BIT NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Note] NVARCHAR(1000) NULL,
    [Reason] NVARCHAR(500) NOT NULL,
    [RemindedAt] DATETIME2 NOT NULL,
    [RemindedByStaff] NVARCHAR(255) NOT NULL,
    [RoomId] INT NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UsageSessionId] INT NOT NULL,
    [UserId] INT NOT NULL,
    [ViolationRecordId] INT NULL,
    [WarningLevel] INT NOT NULL,
    CONSTRAINT [PK_SessionReminders] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [EquipmentConditionLogs]
CREATE TABLE [dbo].[EquipmentConditionLogs] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [ConditionAfter] NVARCHAR(MAX) NOT NULL,
    [ConditionBefore] NVARCHAR(MAX) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [EquipmentId] INT NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Note] NVARCHAR(MAX) NOT NULL,
    [RecordedAt] DATETIME2 NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UsageSessionId] INT NOT NULL,
    CONSTRAINT [PK_EquipmentConditionLogs] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [Feedbacks]
CREATE TABLE [dbo].[Feedbacks] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Comment] NVARCHAR(MAX) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Rating] INT NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UsageSessionId] INT NOT NULL,
    [UserId] INT NOT NULL,
    CONSTRAINT [PK_Feedbacks] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [ViolationTypes]
CREATE TABLE [dbo].[ViolationTypes] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Code] NVARCHAR(50) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [DefaultPenalty] NVARCHAR(MAX) NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Name] NVARCHAR(255) NOT NULL,
    [Severity] INT NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_ViolationTypes] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [ViolationRecords]
CREATE TABLE [dbo].[ViolationRecords] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Code] NVARCHAR(50) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [IncidentTime] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [PenaltyApplied] NVARCHAR(MAX) NOT NULL,
    [Severity] INT NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UsageSessionId] INT NULL,
    [UserId] INT NOT NULL,
    [ViolationTypeId] INT NOT NULL,
    CONSTRAINT [PK_ViolationRecords] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [ViolationAttachments]
CREATE TABLE [dbo].[ViolationAttachments] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [ContentType] NVARCHAR(100) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [FileKey] NVARCHAR(500) NOT NULL,
    [FileSize] BIGINT NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [OriginalFileName] NVARCHAR(255) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UploadedByUserId] INT NULL,
    [ViolationRecordId] INT NOT NULL,
    CONSTRAINT [PK_ViolationAttachments] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [IncidentReports]
CREATE TABLE [dbo].[IncidentReports] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [AssignedTechnician] NVARCHAR(100) NULL,
    [BookingDetailId] INT NULL,
    [Category] NVARCHAR(100) NOT NULL,
    [Code] NVARCHAR(50) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [EquipmentId] INT NULL,
    [EquipmentName] NVARCHAR(150) NULL,
    [IsDeleted] BIT NOT NULL,
    [RepairCost] NVARCHAR(MAX) NULL,
    [ReportedAt] DATETIME2 NOT NULL,
    [ReportedByName] NVARCHAR(100) NULL,
    [ReportedByUserId] INT NULL,
    [ReporterPhone] NVARCHAR(30) NULL,
    [ResolvedAt] DATETIME2 NULL,
    [ResolvedByUserId] INT NULL,
    [RoomId] INT NULL,
    [Severity] NVARCHAR(50) NOT NULL,
    [StaffNote] NVARCHAR(500) NOT NULL,
    [Status] NVARCHAR(50) NOT NULL,
    [TargetType] NVARCHAR(50) NOT NULL,
    [TechnicianNote] NVARCHAR(MAX) NULL,
    [Title] NVARCHAR(150) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_IncidentReports] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [Shifts]
CREATE TABLE [dbo].[Shifts] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [Date] DATETIME2 NOT NULL,
    [EndTime] TIME NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [Name] NVARCHAR(100) NOT NULL,
    [StartTime] TIME NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_Shifts] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [EmployeeShift]
CREATE TABLE [dbo].[EmployeeShift] (
    [EmployeesId] INT NOT NULL,
    [ShiftsId] INT NOT NULL,
    CONSTRAINT [PK_EmployeeShift] PRIMARY KEY CLUSTERED ([EmployeesId], [ShiftsId])
);
GO

-- Bảng: [ShiftLogs]
CREATE TABLE [dbo].[ShiftLogs] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Content] NVARCHAR(MAX) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [EmployeeId] INT NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [LogTime] DATETIME2 NOT NULL,
    [Type] INT NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_ShiftLogs] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [WorkingHours]
CREATE TABLE [dbo].[WorkingHours] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CloseTime] TIME NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [DayOfWeek] INT NOT NULL,
    [DepartmentId] INT NOT NULL,
    [IsClosed] BIT NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [OpenTime] TIME NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [PK_WorkingHours] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [SystemSettings]
CREATE TABLE [dbo].[SystemSettings] (
    [Key] NVARCHAR(100) NOT NULL,
    [UpdatedAt] DATETIME2 NOT NULL,
    [UpdatedByUserId] INT NULL,
    [Value] NVARCHAR(255) NOT NULL,
    CONSTRAINT [PK_SystemSettings] PRIMARY KEY CLUSTERED ([Key])
);
GO

-- Bảng: [Notifications]
CREATE TABLE [dbo].[Notifications] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Content] NVARCHAR(MAX) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [IsRead] BIT NOT NULL,
    [ReadAt] DATETIME2 NULL,
    [SentAt] DATETIME2 NOT NULL,
    [Title] NVARCHAR(255) NOT NULL,
    [Type] INT NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UserId] INT NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [ChatConversations]
CREATE TABLE [dbo].[ChatConversations] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [EndTime] DATETIME2 NULL,
    [IsDeleted] BIT NOT NULL,
    [StartTime] DATETIME2 NOT NULL,
    [Status] NVARCHAR(MAX) NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UserId] INT NOT NULL,
    CONSTRAINT [PK_ChatConversations] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- Bảng: [ChatMessages]
CREATE TABLE [dbo].[ChatMessages] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [ChatConversationId] INT NOT NULL,
    [Content] NVARCHAR(MAX) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL,
    [IsRead] BIT NOT NULL,
    [SentAt] DATETIME2 NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [UserId] INT NOT NULL,
    CONSTRAINT [PK_ChatMessages] PRIMARY KEY CLUSTERED ([Id])
);
GO

-- ============================================================================
-- TẠO CÁC KHÓA NGOẠI (FOREIGN KEYS)
-- ============================================================================

ALTER TABLE [dbo].[EmployeeShift] WITH CHECK ADD CONSTRAINT [FK_EmployeeShift_Employees_EmployeesId] FOREIGN KEY ([EmployeesId]) REFERENCES [dbo].[Employees] ([Id]);
ALTER TABLE [dbo].[EmployeeShift] WITH CHECK ADD CONSTRAINT [FK_EmployeeShift_Shifts_ShiftsId] FOREIGN KEY ([ShiftsId]) REFERENCES [dbo].[Shifts] ([Id]);
ALTER TABLE [dbo].[ApprovalHistories] WITH CHECK ADD CONSTRAINT [FK_ApprovalHistories_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[ApprovalHistories] WITH CHECK ADD CONSTRAINT [FK_ApprovalHistories_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings] ([Id]);
ALTER TABLE [dbo].[ApprovalHistories] WITH CHECK ADD CONSTRAINT [FK_ApprovalHistories_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [dbo].[Employees] ([Id]);
ALTER TABLE [dbo].[Bookings] WITH CHECK ADD CONSTRAINT [FK_Bookings_AspNetUsers_ApprovedByUserId] FOREIGN KEY ([ApprovedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[Bookings] WITH CHECK ADD CONSTRAINT [FK_Bookings_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[BookingDetails] WITH CHECK ADD CONSTRAINT [FK_BookingDetails_AspNetUsers_ApprovedByUserId] FOREIGN KEY ([ApprovedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[BookingDetails] WITH CHECK ADD CONSTRAINT [FK_BookingDetails_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings] ([Id]);
ALTER TABLE [dbo].[BookingDetails] WITH CHECK ADD CONSTRAINT [FK_BookingDetails_Periods_EndPeriodId] FOREIGN KEY ([EndPeriodId]) REFERENCES [dbo].[Periods] ([Id]);
ALTER TABLE [dbo].[BookingDetails] WITH CHECK ADD CONSTRAINT [FK_BookingDetails_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [dbo].[Rooms] ([Id]);
ALTER TABLE [dbo].[BookingDetails] WITH CHECK ADD CONSTRAINT [FK_BookingDetails_Periods_StartPeriodId] FOREIGN KEY ([StartPeriodId]) REFERENCES [dbo].[Periods] ([Id]);
ALTER TABLE [dbo].[BookingExtensions] WITH CHECK ADD CONSTRAINT [FK_BookingExtensions_BookingDetails_BookingDetailId] FOREIGN KEY ([BookingDetailId]) REFERENCES [dbo].[BookingDetails] ([Id]);
ALTER TABLE [dbo].[BookingExtensions] WITH CHECK ADD CONSTRAINT [FK_BookingExtensions_AspNetUsers_RequestedByUserId] FOREIGN KEY ([RequestedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[BookingExtensions] WITH CHECK ADD CONSTRAINT [FK_BookingExtensions_UsageSessions_UsageSessionId] FOREIGN KEY ([UsageSessionId]) REFERENCES [dbo].[UsageSessions] ([Id]);
ALTER TABLE [dbo].[ChatConversations] WITH CHECK ADD CONSTRAINT [FK_ChatConversations_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[ChatMessages] WITH CHECK ADD CONSTRAINT [FK_ChatMessages_ChatConversations_ChatConversationId] FOREIGN KEY ([ChatConversationId]) REFERENCES [dbo].[ChatConversations] ([Id]);
ALTER TABLE [dbo].[ChatMessages] WITH CHECK ADD CONSTRAINT [FK_ChatMessages_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[Equipments] WITH CHECK ADD CONSTRAINT [FK_Equipments_EquipmentCategories_EquipmentCategoryId] FOREIGN KEY ([EquipmentCategoryId]) REFERENCES [dbo].[EquipmentCategories] ([Id]);
ALTER TABLE [dbo].[EquipmentConditionLogs] WITH CHECK ADD CONSTRAINT [FK_EquipmentConditionLogs_Equipments_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [dbo].[Equipments] ([Id]);
ALTER TABLE [dbo].[EquipmentConditionLogs] WITH CHECK ADD CONSTRAINT [FK_EquipmentConditionLogs_UsageSessions_UsageSessionId] FOREIGN KEY ([UsageSessionId]) REFERENCES [dbo].[UsageSessions] ([Id]);
ALTER TABLE [dbo].[Feedbacks] WITH CHECK ADD CONSTRAINT [FK_Feedbacks_UsageSessions_UsageSessionId] FOREIGN KEY ([UsageSessionId]) REFERENCES [dbo].[UsageSessions] ([Id]);
ALTER TABLE [dbo].[Feedbacks] WITH CHECK ADD CONSTRAINT [FK_Feedbacks_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[IncidentReports] WITH CHECK ADD CONSTRAINT [FK_IncidentReports_BookingDetails_BookingDetailId] FOREIGN KEY ([BookingDetailId]) REFERENCES [dbo].[BookingDetails] ([Id]);
ALTER TABLE [dbo].[IncidentReports] WITH CHECK ADD CONSTRAINT [FK_IncidentReports_AspNetUsers_ReportedByUserId] FOREIGN KEY ([ReportedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[IncidentReports] WITH CHECK ADD CONSTRAINT [FK_IncidentReports_AspNetUsers_ResolvedByUserId] FOREIGN KEY ([ResolvedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[IncidentReports] WITH CHECK ADD CONSTRAINT [FK_IncidentReports_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [dbo].[Rooms] ([Id]);
ALTER TABLE [dbo].[MaintenanceRecords] WITH CHECK ADD CONSTRAINT [FK_MaintenanceRecords_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [dbo].[Employees] ([Id]);
ALTER TABLE [dbo].[MaintenanceRecords] WITH CHECK ADD CONSTRAINT [FK_MaintenanceRecords_Equipments_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [dbo].[Equipments] ([Id]);
ALTER TABLE [dbo].[Notifications] WITH CHECK ADD CONSTRAINT [FK_Notifications_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[Periods] WITH CHECK ADD CONSTRAINT [FK_Periods_RoomTypes_RoomTypeId] FOREIGN KEY ([RoomTypeId]) REFERENCES [dbo].[RoomTypes] ([Id]);
ALTER TABLE [dbo].[Rooms] WITH CHECK ADD CONSTRAINT [FK_Rooms_RoomTypes_RoomTypeId] FOREIGN KEY ([RoomTypeId]) REFERENCES [dbo].[RoomTypes] ([Id]);
ALTER TABLE [dbo].[RoomEquipments] WITH CHECK ADD CONSTRAINT [FK_RoomEquipments_Equipments_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [dbo].[Equipments] ([Id]);
ALTER TABLE [dbo].[RoomEquipments] WITH CHECK ADD CONSTRAINT [FK_RoomEquipments_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [dbo].[Rooms] ([Id]);
ALTER TABLE [dbo].[RoomTypes] WITH CHECK ADD CONSTRAINT [FK_RoomTypes_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [dbo].[Departments] ([Id]);
ALTER TABLE [dbo].[RoomTypeConditions] WITH CHECK ADD CONSTRAINT [FK_RoomTypeConditions_RoomTypes_RoomTypeId] FOREIGN KEY ([RoomTypeId]) REFERENCES [dbo].[RoomTypes] ([Id]);
ALTER TABLE [dbo].[RoomTypeConditions] WITH CHECK ADD CONSTRAINT [FK_RoomTypeConditions_UsageConditions_UsageConditionId] FOREIGN KEY ([UsageConditionId]) REFERENCES [dbo].[UsageConditions] ([Id]);
ALTER TABLE [dbo].[SessionReminders] WITH CHECK ADD CONSTRAINT [FK_SessionReminders_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [dbo].[Rooms] ([Id]);
ALTER TABLE [dbo].[SessionReminders] WITH CHECK ADD CONSTRAINT [FK_SessionReminders_UsageSessions_UsageSessionId] FOREIGN KEY ([UsageSessionId]) REFERENCES [dbo].[UsageSessions] ([Id]);
ALTER TABLE [dbo].[SessionReminders] WITH CHECK ADD CONSTRAINT [FK_SessionReminders_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[SessionReminders] WITH CHECK ADD CONSTRAINT [FK_SessionReminders_ViolationRecords_ViolationRecordId] FOREIGN KEY ([ViolationRecordId]) REFERENCES [dbo].[ViolationRecords] ([Id]);
ALTER TABLE [dbo].[ShiftLogs] WITH CHECK ADD CONSTRAINT [FK_ShiftLogs_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [dbo].[Employees] ([Id]);
ALTER TABLE [dbo].[SystemSettings] WITH CHECK ADD CONSTRAINT [FK_SystemSettings_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[UsageSessions] WITH CHECK ADD CONSTRAINT [FK_UsageSessions_BookingDetails_BookingDetailId] FOREIGN KEY ([BookingDetailId]) REFERENCES [dbo].[BookingDetails] ([Id]);
ALTER TABLE [dbo].[UsageSessions] WITH CHECK ADD CONSTRAINT [FK_UsageSessions_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[AspNetUsers] WITH CHECK ADD CONSTRAINT [FK_AspNetUsers_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [dbo].[Departments] ([Id]);
ALTER TABLE [dbo].[UserRestrictions] WITH CHECK ADD CONSTRAINT [FK_UserRestrictions_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[ViolationAttachments] WITH CHECK ADD CONSTRAINT [FK_ViolationAttachments_AspNetUsers_UploadedByUserId] FOREIGN KEY ([UploadedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[ViolationAttachments] WITH CHECK ADD CONSTRAINT [FK_ViolationAttachments_ViolationRecords_ViolationRecordId] FOREIGN KEY ([ViolationRecordId]) REFERENCES [dbo].[ViolationRecords] ([Id]);
ALTER TABLE [dbo].[ViolationRecords] WITH CHECK ADD CONSTRAINT [FK_ViolationRecords_UsageSessions_UsageSessionId] FOREIGN KEY ([UsageSessionId]) REFERENCES [dbo].[UsageSessions] ([Id]);
ALTER TABLE [dbo].[ViolationRecords] WITH CHECK ADD CONSTRAINT [FK_ViolationRecords_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [dbo].[ViolationRecords] WITH CHECK ADD CONSTRAINT [FK_ViolationRecords_ViolationTypes_ViolationTypeId] FOREIGN KEY ([ViolationTypeId]) REFERENCES [dbo].[ViolationTypes] ([Id]);
ALTER TABLE [dbo].[WorkingHours] WITH CHECK ADD CONSTRAINT [FK_WorkingHours_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [dbo].[Departments] ([Id]);
ALTER TABLE [dbo].[AspNetUserRoles] WITH CHECK ADD CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[AspNetRoles] ([Id]);
ALTER TABLE [dbo].[AspNetUserRoles] WITH CHECK ADD CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);

GO
-- HOÀN TẤT TẠO BẢNG VÀ KHÓA CHO SQL SERVER