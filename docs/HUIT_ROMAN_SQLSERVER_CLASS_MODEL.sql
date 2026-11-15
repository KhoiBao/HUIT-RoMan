-- ============================================================================
-- HỆ THỐNG QUẢN LÝ VÀ ĐẶT PHÒNG THƯ VIỆN HUIT (HUIT-RoMan)
-- KHOA CÔNG NGHỆ THÔNG TIN - ĐẠI HỌC CÔNG THƯƠNG TP.HCM (HUIT)
-- SCRIPT TẠO BẢNG & KHÓA CHUẨN MICROSOFT SQL SERVER (TƯƠNG THÍCH SƠ ĐỒ LỚP UML)
-- Loại bỏ hoàn toàn các cột Identity dư thừa, chuẩn hóa theo đúng sơ đồ thiết kế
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

-- ============================================================================
-- 1. XÓA BẢNG CŨ NẾU ĐÃ TỒN TẠI (THEO THỨ TỰ NGƯỢC)
-- ============================================================================
IF OBJECT_ID(N'[dbo].[chatMessages]', N'U') IS NOT NULL DROP TABLE [dbo].[chatMessages];
IF OBJECT_ID(N'[dbo].[chatConversations]', N'U') IS NOT NULL DROP TABLE [dbo].[chatConversations];
IF OBJECT_ID(N'[dbo].[notifications]', N'U') IS NOT NULL DROP TABLE [dbo].[notifications];
IF OBJECT_ID(N'[dbo].[systemSettings]', N'U') IS NOT NULL DROP TABLE [dbo].[systemSettings];
IF OBJECT_ID(N'[dbo].[workingHours]', N'U') IS NOT NULL DROP TABLE [dbo].[workingHours];
IF OBJECT_ID(N'[dbo].[shiftLogs]', N'U') IS NOT NULL DROP TABLE [dbo].[shiftLogs];
IF OBJECT_ID(N'[dbo].[employeeShifts]', N'U') IS NOT NULL DROP TABLE [dbo].[employeeShifts];
IF OBJECT_ID(N'[dbo].[shifts]', N'U') IS NOT NULL DROP TABLE [dbo].[shifts];
IF OBJECT_ID(N'[dbo].[incidentReports]', N'U') IS NOT NULL DROP TABLE [dbo].[incidentReports];
IF OBJECT_ID(N'[dbo].[violationAttachments]', N'U') IS NOT NULL DROP TABLE [dbo].[violationAttachments];
IF OBJECT_ID(N'[dbo].[violationRecords]', N'U') IS NOT NULL DROP TABLE [dbo].[violationRecords];
IF OBJECT_ID(N'[dbo].[violationTypes]', N'U') IS NOT NULL DROP TABLE [dbo].[violationTypes];
IF OBJECT_ID(N'[dbo].[feedbacks]', N'U') IS NOT NULL DROP TABLE [dbo].[feedbacks];
IF OBJECT_ID(N'[dbo].[equipmentConditionLogs]', N'U') IS NOT NULL DROP TABLE [dbo].[equipmentConditionLogs];
IF OBJECT_ID(N'[dbo].[sessionReminders]', N'U') IS NOT NULL DROP TABLE [dbo].[sessionReminders];
IF OBJECT_ID(N'[dbo].[usageSessions]', N'U') IS NOT NULL DROP TABLE [dbo].[usageSessions];
IF OBJECT_ID(N'[dbo].[bookingExtensions]', N'U') IS NOT NULL DROP TABLE [dbo].[bookingExtensions];
IF OBJECT_ID(N'[dbo].[approvalHistory]', N'U') IS NOT NULL DROP TABLE [dbo].[approvalHistory];
IF OBJECT_ID(N'[dbo].[bookingDetails]', N'U') IS NOT NULL DROP TABLE [dbo].[bookingDetails];
IF OBJECT_ID(N'[dbo].[bookings]', N'U') IS NOT NULL DROP TABLE [dbo].[bookings];
IF OBJECT_ID(N'[dbo].[maintenanceRecords]', N'U') IS NOT NULL DROP TABLE [dbo].[maintenanceRecords];
IF OBJECT_ID(N'[dbo].[roomEquipments]', N'U') IS NOT NULL DROP TABLE [dbo].[roomEquipments];
IF OBJECT_ID(N'[dbo].[equipments]', N'U') IS NOT NULL DROP TABLE [dbo].[equipments];
IF OBJECT_ID(N'[dbo].[equipmentCategories]', N'U') IS NOT NULL DROP TABLE [dbo].[equipmentCategories];
IF OBJECT_ID(N'[dbo].[roomTypeConditions]', N'U') IS NOT NULL DROP TABLE [dbo].[roomTypeConditions];
IF OBJECT_ID(N'[dbo].[usageConditions]', N'U') IS NOT NULL DROP TABLE [dbo].[usageConditions];
IF OBJECT_ID(N'[dbo].[periods]', N'U') IS NOT NULL DROP TABLE [dbo].[periods];
IF OBJECT_ID(N'[dbo].[rooms]', N'U') IS NOT NULL DROP TABLE [dbo].[rooms];
IF OBJECT_ID(N'[dbo].[roomTypes]', N'U') IS NOT NULL DROP TABLE [dbo].[roomTypes];
IF OBJECT_ID(N'[dbo].[userRestrictions]', N'U') IS NOT NULL DROP TABLE [dbo].[userRestrictions];
IF OBJECT_ID(N'[dbo].[employees]', N'U') IS NOT NULL DROP TABLE [dbo].[employees];
IF OBJECT_ID(N'[dbo].[users]', N'U') IS NOT NULL DROP TABLE [dbo].[users];
IF OBJECT_ID(N'[dbo].[departments]', N'U') IS NOT NULL DROP TABLE [dbo].[departments];
GO

-- ============================================================================
-- 2. TẠO CÁC BẢNG DỮ LIỆU & KHÓA CHÍNH (PRIMARY KEYS)
-- ============================================================================

-- Bảng: departments (Khoa / Đơn vị)
CREATE TABLE [dbo].[departments] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [name] NVARCHAR(255) NOT NULL,
    [type] NVARCHAR(100) NOT NULL,
    [status] NVARCHAR(50) NOT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_departments] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: users (Người dùng - Bỏ toàn bộ cột ASP.NET thừa, khớp 100% sơ đồ lớp)
CREATE TABLE [dbo].[users] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [cardCode] NVARCHAR(50) NOT NULL,
    [fullName] NVARCHAR(255) NOT NULL,
    [email] NVARCHAR(256) NULL,
    [password] NVARCHAR(255) NULL,
    [phoneNumber] NVARCHAR(50) NULL,
    [role] NVARCHAR(50) NOT NULL DEFAULT N'Student',
    [status] NVARCHAR(50) NOT NULL DEFAULT N'Hoạt động',
    [departmentId] INT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    [updated_at] DATETIME2 NULL,
    CONSTRAINT [PK_users] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: employees (Hồ sơ nhân sự thủ thư)
CREATE TABLE [dbo].[employees] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [code] NVARCHAR(50) NOT NULL,
    [position] NVARCHAR(100) NOT NULL,
    [hireDate] DATE NULL,
    [status] NVARCHAR(50) NOT NULL,
    [userId] INT NOT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_employees] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: userRestrictions (Chế tài hạn chế người dùng)
CREATE TABLE [dbo].[userRestrictions] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [userId] INT NOT NULL,
    [restrictionType] NVARCHAR(50) NOT NULL,
    [reason] NVARCHAR(500) NOT NULL,
    [startAt] DATETIME2 NOT NULL,
    [endAt] DATETIME2 NOT NULL,
    [status] NVARCHAR(50) NOT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_userRestrictions] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: roomTypes (Loại phòng)
CREATE TABLE [dbo].[roomTypes] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [name] NVARCHAR(100) NOT NULL,
    [description] NVARCHAR(1000) NULL,
    [defaultCapacity] INT NOT NULL,
    [status] NVARCHAR(50) NOT NULL,
    [departmentId] INT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_roomTypes] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: rooms (Phòng học thư viện)
CREATE TABLE [dbo].[rooms] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [name] NVARCHAR(100) NOT NULL,
    [roomCode] NVARCHAR(50) NOT NULL,
    [floor] INT NOT NULL,
    [building] NVARCHAR(50) NOT NULL,
    [roomNumber] NVARCHAR(20) NOT NULL,
    [capacity] INT NOT NULL,
    [status] NVARCHAR(50) NOT NULL,
    [description] NVARCHAR(MAX) NULL,
    [roomTypeId] INT NOT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_rooms] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: periods (Ca tiết học HUIT)
CREATE TABLE [dbo].[periods] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [name] NVARCHAR(50) NOT NULL,
    [periodNumber] INT NOT NULL,
    [startTime] TIME NOT NULL,
    [endTime] TIME NOT NULL,
    [status] NVARCHAR(50) NOT NULL,
    [roomTypeId] INT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_periods] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: usageConditions (Quy định & điều kiện mượn)
CREATE TABLE [dbo].[usageConditions] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [name] NVARCHAR(255) NOT NULL,
    [code] NVARCHAR(50) NOT NULL,
    [content] NVARCHAR(MAX) NOT NULL,
    [type] NVARCHAR(50) NOT NULL,
    [status] NVARCHAR(50) NOT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_usageConditions] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: roomTypeConditions (Điều kiện theo loại phòng)
CREATE TABLE [dbo].[roomTypeConditions] (
    [roomTypeId] INT NOT NULL,
    [usageConditionId] INT NOT NULL,
    [value] NVARCHAR(255) NULL,
    [is_required] BIT NOT NULL DEFAULT 1,
    CONSTRAINT [PK_roomTypeConditions] PRIMARY KEY CLUSTERED ([roomTypeId], [usageConditionId])
);
GO

-- Bảng: equipmentCategories (Nhóm thiết bị)
CREATE TABLE [dbo].[equipmentCategories] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [name] NVARCHAR(100) NOT NULL,
    [description] NVARCHAR(500) NULL,
    CONSTRAINT [PK_equipmentCategories] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: equipments (Trang thiết bị)
CREATE TABLE [dbo].[equipments] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [name] NVARCHAR(255) NOT NULL,
    [code] NVARCHAR(50) NOT NULL,
    [purchase_date] DATE NULL,
    [status] NVARCHAR(50) NOT NULL,
    [description] NVARCHAR(MAX) NULL,
    [categoryId] INT NOT NULL,
    CONSTRAINT [PK_equipments] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: roomEquipments (Thiết bị lắp trong phòng)
CREATE TABLE [dbo].[roomEquipments] (
    [roomId] INT NOT NULL,
    [equipmentId] INT NOT NULL,
    [assigned_date] DATE NOT NULL,
    [removed_date] DATE NULL,
    [quantity] INT NOT NULL DEFAULT 1,
    [status] NVARCHAR(50) NOT NULL,
    CONSTRAINT [PK_roomEquipments] PRIMARY KEY CLUSTERED ([roomId], [equipmentId])
);
GO

-- Bảng: maintenanceRecords (Bảo trì thiết bị)
CREATE TABLE [dbo].[maintenanceRecords] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [equipmentId] INT NOT NULL,
    [issueType] NVARCHAR(100) NOT NULL,
    [issueDescription] NVARCHAR(MAX) NOT NULL,
    [detectedDate] DATE NOT NULL,
    [startDate] DATE NULL,
    [completionDate] DATE NULL,
    [status] NVARCHAR(50) NOT NULL,
    CONSTRAINT [PK_maintenanceRecords] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: bookings (Đơn đặt phòng)
CREATE TABLE [dbo].[bookings] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [activityName] NVARCHAR(255) NOT NULL,
    [purpose] NVARCHAR(MAX) NOT NULL,
    [guestCount] INT NOT NULL,
    [requested_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    [status] NVARCHAR(50) NOT NULL,
    [rejection_reason] NVARCHAR(MAX) NULL,
    [note] NVARCHAR(MAX) NULL,
    [userId] INT NOT NULL,
    [approval_mode] NVARCHAR(20) NULL,
    [approved_by_user_id] INT NULL,
    [approved_at] DATETIME2 NULL,
    [checked_in_at] DATETIME2 NULL,
    [cancel_reason] NVARCHAR(255) NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_bookings] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: bookingDetails (Chi tiết ca đặt phòng)
CREATE TABLE [dbo].[bookingDetails] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [bookingId] INT NOT NULL,
    [roomId] INT NOT NULL,
    [start_at] DATETIME2 NOT NULL,
    [end_at] DATETIME2 NOT NULL,
    [guestCount] INT NOT NULL,
    [purpose] NVARCHAR(MAX) NULL,
    [status] NVARCHAR(50) NOT NULL,
    [rejection_reason] NVARCHAR(MAX) NULL,
    [startPeriodId] INT NULL,
    [endPeriodId] INT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_bookingDetails] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: approvalHistory (Lịch sử duyệt đơn)
CREATE TABLE [dbo].[approvalHistory] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [bookingId] INT NOT NULL,
    [actorUserId] INT NULL,
    [employeeId] INT NULL,
    [status] NVARCHAR(50) NOT NULL,
    [comment] NVARCHAR(MAX) NULL,
    [approvalMode] NVARCHAR(20) NULL,
    [decided_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_approvalHistory] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: bookingExtensions (Gia hạn thời gian sử dụng)
CREATE TABLE [dbo].[bookingExtensions] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [bookingDetailId] INT NOT NULL,
    [usageSessionId] INT NOT NULL,
    [requestedByUserId] INT NOT NULL,
    [previousEndAt] DATETIME2 NOT NULL,
    [newEndAt] DATETIME2 NOT NULL,
    [status] NVARCHAR(30) NOT NULL,
    [note] NVARCHAR(MAX) NULL,
    [requested_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_bookingExtensions] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: usageSessions (Phiên sử dụng phòng thực tế)
CREATE TABLE [dbo].[usageSessions] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [bookingDetailId] INT NOT NULL,
    [userId] INT NOT NULL,
    [confirmationCode] NVARCHAR(50) NOT NULL,
    [actualCheckIn] DATETIME2 NULL,
    [actualCheckOut] DATETIME2 NULL,
    [actualGuestCount] INT NULL,
    [status] NVARCHAR(50) NOT NULL,
    [devicesOk] BIT NULL,
    [cleaned] BIT NULL,
    [lightsOff] BIT NULL,
    [staffNote] NVARCHAR(MAX) NULL,
    CONSTRAINT [PK_usageSessions] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: sessionReminders (Nhắc nhở nội quy - Quy tắc 3 lần)
CREATE TABLE [dbo].[sessionReminders] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [usageSessionId] INT NOT NULL,
    [userId] INT NOT NULL,
    [roomId] INT NOT NULL,
    [reason] NVARCHAR(500) NOT NULL,
    [warningLevel] INT NOT NULL DEFAULT 1,
    [remindedByStaff] NVARCHAR(255) NULL,
    [remindedAt] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_sessionReminders] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: equipmentConditionLogs (Hiện trạng thiết bị bàn giao)
CREATE TABLE [dbo].[equipmentConditionLogs] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [usageSessionId] INT NOT NULL,
    [equipmentId] INT NOT NULL,
    [conditionBefore] NVARCHAR(100) NULL,
    [conditionAfter] NVARCHAR(100) NULL,
    [note] NVARCHAR(MAX) NULL,
    [recorded_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_equipmentConditionLogs] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: feedbacks (Đánh giá & phản hồi độc giả)
CREATE TABLE [dbo].[feedbacks] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [usageSessionId] INT NOT NULL,
    [userId] INT NULL,
    [rating] INT NOT NULL,
    [comment] NVARCHAR(MAX) NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_feedbacks] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: violationTypes (Danh mục loại vi phạm)
CREATE TABLE [dbo].[violationTypes] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [code] NVARCHAR(50) NOT NULL,
    [name] NVARCHAR(255) NOT NULL,
    [description] NVARCHAR(MAX) NULL,
    [severity] NVARCHAR(50) NOT NULL,
    [default_penalty] NVARCHAR(255) NULL,
    CONSTRAINT [PK_violationTypes] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: violationRecords (Biên bản vi phạm)
CREATE TABLE [dbo].[violationRecords] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [code] NVARCHAR(50) NOT NULL,
    [userId] INT NOT NULL,
    [usageSessionId] INT NULL,
    [violationTypeId] INT NOT NULL,
    [incidentTime] DATETIME2 NOT NULL,
    [description] NVARCHAR(MAX) NOT NULL,
    [severity] NVARCHAR(50) NOT NULL,
    [penaltyApplied] NVARCHAR(255) NULL,
    [status] NVARCHAR(50) NOT NULL,
    CONSTRAINT [PK_violationRecords] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: violationAttachments (Minh chứng tệp tin vi phạm)
CREATE TABLE [dbo].[violationAttachments] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [violationRecordId] INT NOT NULL,
    [fileName] NVARCHAR(255) NOT NULL,
    [fileKey] NVARCHAR(500) NOT NULL,
    [contentType] NVARCHAR(100) NULL,
    [fileSize] BIGINT NULL,
    [uploadedByUserId] INT NULL,
    [created_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_violationAttachments] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: incidentReports (Báo cáo sự cố phòng & thiết bị)
CREATE TABLE [dbo].[incidentReports] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [code] NVARCHAR(50) NOT NULL,
    [title] NVARCHAR(150) NOT NULL,
    [targetType] NVARCHAR(50) NOT NULL,
    [category] NVARCHAR(100) NULL,
    [severity] NVARCHAR(50) NOT NULL,
    [status] NVARCHAR(50) NOT NULL,
    [description] NVARCHAR(MAX) NOT NULL,
    [roomId] INT NULL,
    [usageSessionId] INT NULL,
    [equipmentId] INT NULL,
    [assignedTechnician] NVARCHAR(100) NULL,
    [resolutionNotes] NVARCHAR(MAX) NULL,
    [resolved_at] DATETIME2 NULL,
    CONSTRAINT [PK_incidentReports] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: shifts (Ca trực thủ thư)
CREATE TABLE [dbo].[shifts] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [date] DATE NOT NULL,
    [name] NVARCHAR(100) NOT NULL,
    [startTime] DATETIME2 NOT NULL,
    [endTime] DATETIME2 NOT NULL,
    [status] NVARCHAR(50) NOT NULL,
    CONSTRAINT [PK_shifts] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: employeeShifts (Phân công ca trực)
CREATE TABLE [dbo].[employeeShifts] (
    [employeeId] INT NOT NULL,
    [shiftId] INT NOT NULL,
    CONSTRAINT [PK_employeeShifts] PRIMARY KEY CLUSTERED ([employeeId], [shiftId])
);
GO

-- Bảng: shiftLogs (Nhật ký ca trực)
CREATE TABLE [dbo].[shiftLogs] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [employeeId] INT NOT NULL,
    [logTime] DATETIME2 NOT NULL DEFAULT GETDATE(),
    [content] NVARCHAR(MAX) NOT NULL,
    [type] NVARCHAR(50) NOT NULL,
    CONSTRAINT [PK_shiftLogs] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: workingHours (Khung giờ mở cửa thư viện HUIT)
CREATE TABLE [dbo].[workingHours] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [departmentId] INT NOT NULL,
    [dayOfWeek] INT NOT NULL,
    [openTime] TIME NOT NULL,
    [closeTime] TIME NOT NULL,
    [isClosed] BIT NOT NULL DEFAULT 0,
    CONSTRAINT [PK_workingHours] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: systemSettings (Cấu hình hệ thống)
CREATE TABLE [dbo].[systemSettings] (
    [key] NVARCHAR(100) NOT NULL,
    [value] NVARCHAR(255) NOT NULL,
    [description] NVARCHAR(500) NULL,
    [updatedAt] DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_systemSettings] PRIMARY KEY CLUSTERED ([key])
);
GO

-- Bảng: notifications (Thông báo người dùng)
CREATE TABLE [dbo].[notifications] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [userId] INT NOT NULL,
    [title] NVARCHAR(255) NOT NULL,
    [content] NVARCHAR(MAX) NOT NULL,
    [type] NVARCHAR(50) NOT NULL,
    [is_read] BIT NOT NULL DEFAULT 0,
    [sent_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    [read_at] DATETIME2 NULL,
    CONSTRAINT [PK_notifications] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: chatConversations (Hội thoại hỗ trợ trực tuyến)
CREATE TABLE [dbo].[chatConversations] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [userId] INT NOT NULL,
    [startTime] DATETIME2 NOT NULL DEFAULT GETDATE(),
    [endTime] DATETIME2 NULL,
    [status] NVARCHAR(50) NOT NULL,
    CONSTRAINT [PK_chatConversations] PRIMARY KEY CLUSTERED ([id])
);
GO

-- Bảng: chatMessages (Tin nhắn trao đổi)
CREATE TABLE [dbo].[chatMessages] (
    [id] INT IDENTITY(1,1) NOT NULL,
    [conversationId] INT NOT NULL,
    [senderId] INT NOT NULL,
    [content] NVARCHAR(MAX) NOT NULL,
    [sent_at] DATETIME2 NOT NULL DEFAULT GETDATE(),
    [is_read] BIT NOT NULL DEFAULT 0,
    CONSTRAINT [PK_chatMessages] PRIMARY KEY CLUSTERED ([id])
);
GO

-- ============================================================================
-- 3. THÊM TẤT CẢ KHÓA NGOẠI (FOREIGN KEYS)
-- ============================================================================

-- users -> departments
ALTER TABLE [dbo].[users] WITH CHECK ADD CONSTRAINT [FK_users_departments] FOREIGN KEY ([departmentId]) REFERENCES [dbo].[departments] ([id]);

-- employees -> users
ALTER TABLE [dbo].[employees] WITH CHECK ADD CONSTRAINT [FK_employees_users] FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id]);

-- userRestrictions -> users
ALTER TABLE [dbo].[userRestrictions] WITH CHECK ADD CONSTRAINT [FK_userRestrictions_users] FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id]);

-- roomTypes -> departments
ALTER TABLE [dbo].[roomTypes] WITH CHECK ADD CONSTRAINT [FK_roomTypes_departments] FOREIGN KEY ([departmentId]) REFERENCES [dbo].[departments] ([id]);

-- rooms -> roomTypes
ALTER TABLE [dbo].[rooms] WITH CHECK ADD CONSTRAINT [FK_rooms_roomTypes] FOREIGN KEY ([roomTypeId]) REFERENCES [dbo].[roomTypes] ([id]);

-- periods -> roomTypes
ALTER TABLE [dbo].[periods] WITH CHECK ADD CONSTRAINT [FK_periods_roomTypes] FOREIGN KEY ([roomTypeId]) REFERENCES [dbo].[roomTypes] ([id]);

-- roomTypeConditions -> roomTypes & usageConditions
ALTER TABLE [dbo].[roomTypeConditions] WITH CHECK ADD CONSTRAINT [FK_roomTypeConditions_roomTypes] FOREIGN KEY ([roomTypeId]) REFERENCES [dbo].[roomTypes] ([id]);
ALTER TABLE [dbo].[roomTypeConditions] WITH CHECK ADD CONSTRAINT [FK_roomTypeConditions_usageConditions] FOREIGN KEY ([usageConditionId]) REFERENCES [dbo].[usageConditions] ([id]);

-- equipments -> equipmentCategories
ALTER TABLE [dbo].[equipments] WITH CHECK ADD CONSTRAINT [FK_equipments_equipmentCategories] FOREIGN KEY ([categoryId]) REFERENCES [dbo].[equipmentCategories] ([id]);

-- roomEquipments -> rooms & equipments
ALTER TABLE [dbo].[roomEquipments] WITH CHECK ADD CONSTRAINT [FK_roomEquipments_rooms] FOREIGN KEY ([roomId]) REFERENCES [dbo].[rooms] ([id]);
ALTER TABLE [dbo].[roomEquipments] WITH CHECK ADD CONSTRAINT [FK_roomEquipments_equipments] FOREIGN KEY ([equipmentId]) REFERENCES [dbo].[equipments] ([id]);

-- maintenanceRecords -> equipments
ALTER TABLE [dbo].[maintenanceRecords] WITH CHECK ADD CONSTRAINT [FK_maintenanceRecords_equipments] FOREIGN KEY ([equipmentId]) REFERENCES [dbo].[equipments] ([id]);

-- bookings -> users
ALTER TABLE [dbo].[bookings] WITH CHECK ADD CONSTRAINT [FK_bookings_users] FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id]);
ALTER TABLE [dbo].[bookings] WITH CHECK ADD CONSTRAINT [FK_bookings_approvedByUser] FOREIGN KEY ([approved_by_user_id]) REFERENCES [dbo].[users] ([id]);

-- bookingDetails -> bookings & rooms & periods
ALTER TABLE [dbo].[bookingDetails] WITH CHECK ADD CONSTRAINT [FK_bookingDetails_bookings] FOREIGN KEY ([bookingId]) REFERENCES [dbo].[bookings] ([id]);
ALTER TABLE [dbo].[bookingDetails] WITH CHECK ADD CONSTRAINT [FK_bookingDetails_rooms] FOREIGN KEY ([roomId]) REFERENCES [dbo].[rooms] ([id]);
ALTER TABLE [dbo].[bookingDetails] WITH CHECK ADD CONSTRAINT [FK_bookingDetails_startPeriod] FOREIGN KEY ([startPeriodId]) REFERENCES [dbo].[periods] ([id]);
ALTER TABLE [dbo].[bookingDetails] WITH CHECK ADD CONSTRAINT [FK_bookingDetails_endPeriod] FOREIGN KEY ([endPeriodId]) REFERENCES [dbo].[periods] ([id]);

-- approvalHistory -> bookings & users & employees
ALTER TABLE [dbo].[approvalHistory] WITH CHECK ADD CONSTRAINT [FK_approvalHistory_bookings] FOREIGN KEY ([bookingId]) REFERENCES [dbo].[bookings] ([id]);
ALTER TABLE [dbo].[approvalHistory] WITH CHECK ADD CONSTRAINT [FK_approvalHistory_users] FOREIGN KEY ([actorUserId]) REFERENCES [dbo].[users] ([id]);
ALTER TABLE [dbo].[approvalHistory] WITH CHECK ADD CONSTRAINT [FK_approvalHistory_employees] FOREIGN KEY ([employeeId]) REFERENCES [dbo].[employees] ([id]);

-- bookingExtensions -> bookingDetails & usageSessions & users
ALTER TABLE [dbo].[bookingExtensions] WITH CHECK ADD CONSTRAINT [FK_bookingExtensions_bookingDetails] FOREIGN KEY ([bookingDetailId]) REFERENCES [dbo].[bookingDetails] ([id]);
ALTER TABLE [dbo].[bookingExtensions] WITH CHECK ADD CONSTRAINT [FK_bookingExtensions_usageSessions] FOREIGN KEY ([usageSessionId]) REFERENCES [dbo].[usageSessions] ([id]);
ALTER TABLE [dbo].[bookingExtensions] WITH CHECK ADD CONSTRAINT [FK_bookingExtensions_users] FOREIGN KEY ([requestedByUserId]) REFERENCES [dbo].[users] ([id]);

-- usageSessions -> bookingDetails & users
ALTER TABLE [dbo].[usageSessions] WITH CHECK ADD CONSTRAINT [FK_usageSessions_bookingDetails] FOREIGN KEY ([bookingDetailId]) REFERENCES [dbo].[bookingDetails] ([id]);
ALTER TABLE [dbo].[usageSessions] WITH CHECK ADD CONSTRAINT [FK_usageSessions_users] FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id]);

-- sessionReminders -> usageSessions & users & rooms
ALTER TABLE [dbo].[sessionReminders] WITH CHECK ADD CONSTRAINT [FK_sessionReminders_usageSessions] FOREIGN KEY ([usageSessionId]) REFERENCES [dbo].[usageSessions] ([id]);
ALTER TABLE [dbo].[sessionReminders] WITH CHECK ADD CONSTRAINT [FK_sessionReminders_users] FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id]);
ALTER TABLE [dbo].[sessionReminders] WITH CHECK ADD CONSTRAINT [FK_sessionReminders_rooms] FOREIGN KEY ([roomId]) REFERENCES [dbo].[rooms] ([id]);

-- equipmentConditionLogs -> usageSessions & equipments
ALTER TABLE [dbo].[equipmentConditionLogs] WITH CHECK ADD CONSTRAINT [FK_equipmentConditionLogs_usageSessions] FOREIGN KEY ([usageSessionId]) REFERENCES [dbo].[usageSessions] ([id]);
ALTER TABLE [dbo].[equipmentConditionLogs] WITH CHECK ADD CONSTRAINT [FK_equipmentConditionLogs_equipments] FOREIGN KEY ([equipmentId]) REFERENCES [dbo].[equipments] ([id]);

-- feedbacks -> usageSessions & users
ALTER TABLE [dbo].[feedbacks] WITH CHECK ADD CONSTRAINT [FK_feedbacks_usageSessions] FOREIGN KEY ([usageSessionId]) REFERENCES [dbo].[usageSessions] ([id]);
ALTER TABLE [dbo].[feedbacks] WITH CHECK ADD CONSTRAINT [FK_feedbacks_users] FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id]);

-- violationRecords -> users & usageSessions & violationTypes
ALTER TABLE [dbo].[violationRecords] WITH CHECK ADD CONSTRAINT [FK_violationRecords_users] FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id]);
ALTER TABLE [dbo].[violationRecords] WITH CHECK ADD CONSTRAINT [FK_violationRecords_usageSessions] FOREIGN KEY ([usageSessionId]) REFERENCES [dbo].[usageSessions] ([id]);
ALTER TABLE [dbo].[violationRecords] WITH CHECK ADD CONSTRAINT [FK_violationRecords_violationTypes] FOREIGN KEY ([violationTypeId]) REFERENCES [dbo].[violationTypes] ([id]);

-- violationAttachments -> violationRecords & users
ALTER TABLE [dbo].[violationAttachments] WITH CHECK ADD CONSTRAINT [FK_violationAttachments_violationRecords] FOREIGN KEY ([violationRecordId]) REFERENCES [dbo].[violationRecords] ([id]);
ALTER TABLE [dbo].[violationAttachments] WITH CHECK ADD CONSTRAINT [FK_violationAttachments_users] FOREIGN KEY ([uploadedByUserId]) REFERENCES [dbo].[users] ([id]);

-- incidentReports -> rooms & usageSessions & equipments
ALTER TABLE [dbo].[incidentReports] WITH CHECK ADD CONSTRAINT [FK_incidentReports_rooms] FOREIGN KEY ([roomId]) REFERENCES [dbo].[rooms] ([id]);
ALTER TABLE [dbo].[incidentReports] WITH CHECK ADD CONSTRAINT [FK_incidentReports_usageSessions] FOREIGN KEY ([usageSessionId]) REFERENCES [dbo].[usageSessions] ([id]);
ALTER TABLE [dbo].[incidentReports] WITH CHECK ADD CONSTRAINT [FK_incidentReports_equipments] FOREIGN KEY ([equipmentId]) REFERENCES [dbo].[equipments] ([id]);

-- employeeShifts -> employees & shifts
ALTER TABLE [dbo].[employeeShifts] WITH CHECK ADD CONSTRAINT [FK_employeeShifts_employees] FOREIGN KEY ([employeeId]) REFERENCES [dbo].[employees] ([id]);
ALTER TABLE [dbo].[employeeShifts] WITH CHECK ADD CONSTRAINT [FK_employeeShifts_shifts] FOREIGN KEY ([shiftId]) REFERENCES [dbo].[shifts] ([id]);

-- shiftLogs -> employees
ALTER TABLE [dbo].[shiftLogs] WITH CHECK ADD CONSTRAINT [FK_shiftLogs_employees] FOREIGN KEY ([employeeId]) REFERENCES [dbo].[employees] ([id]);

-- workingHours -> departments
ALTER TABLE [dbo].[workingHours] WITH CHECK ADD CONSTRAINT [FK_workingHours_departments] FOREIGN KEY ([departmentId]) REFERENCES [dbo].[departments] ([id]);

-- notifications -> users
ALTER TABLE [dbo].[notifications] WITH CHECK ADD CONSTRAINT [FK_notifications_users] FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id]);

-- chatConversations -> users
ALTER TABLE [dbo].[chatConversations] WITH CHECK ADD CONSTRAINT [FK_chatConversations_users] FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id]);

-- chatMessages -> chatConversations & users
ALTER TABLE [dbo].[chatMessages] WITH CHECK ADD CONSTRAINT [FK_chatMessages_chatConversations] FOREIGN KEY ([conversationId]) REFERENCES [dbo].[chatConversations] ([id]);
ALTER TABLE [dbo].[chatMessages] WITH CHECK ADD CONSTRAINT [FK_chatMessages_users] FOREIGN KEY ([senderId]) REFERENCES [dbo].[users] ([id]);
GO

-- ============================================================================
-- HOÀN TẤT: ĐÃ TẠO TOÀN BỘ 33 BẢNG VÀ KHÓA CHO SQL SERVER (CHUẨN SƠ ĐỒ LỚP UML)
-- ============================================================================
