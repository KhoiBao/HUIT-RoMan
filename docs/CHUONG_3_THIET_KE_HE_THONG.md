# CHƯƠNG 3: THIẾT KẾ HỆ THỐNG

---

## 3.1 KIẾN TRÚC TỔNG THỂ HỆ THỐNG

### 3.1.1 Mô hình kiến trúc phân lớp (Clean Architecture / N-Tier Architecture)

Hệ thống Quản lý và Đặt phòng Thư viện HUIT (**HUIT-RoMan**) được thiết kế theo mô hình **Kiến trúc phân tầng hướng dịch vụ (Clean Architecture / N-Tier Modular Monolith)**. Kiến trúc này tối ưu hóa việc phân tách mối quan tâm (Separation of Concerns), đảm bảo tính module hóa cao, dễ bảo trì, dễ kiểm thử tự động và đáp ứng tiến độ phát triển của đồ án tốt nghiệp trong khi vẫn cung cấp khả năng mở rộng ổn định trong thực tế.

Kiến trúc tổng thể được chia thành 3 tầng vật lý chính:
1. **Tầng Trình diễn (Presentation Layer - Client Side)**:
   - **Ứng dụng Web SPA (Single Page Application)**: Xây dựng trên nền tảng **React 18**, **TypeScript**, **Vite** và **Tailwind CSS**. Đóng vai trò là cổng thông tin trực tuyến dành cho Sinh viên/Giảng viên thực hiện tra cứu, đặt phòng, theo dõi lịch, và giao diện quản trị điều hành chuyên sâu dành cho Thủ thư/Ban quản lý thư viện.
   - **Ứng dụng Di động (Mobile App)**: Xây dựng bằng framework **Flutter (Dart)** hỗ trợ đa nền tảng (Android/iOS). Cung cấp giao diện tối ưu hóa cho tác vụ di động: tra cứu nhanh, nhận thông báo đẩy tức thì, yêu cầu mã OTP và điểm danh nhận phòng trực tiếp tại quầy thư viện.
2. **Tầng Ứng dụng & Dịch vụ nghiệp vụ (Application & API Layer - Server Side)**:
   - Nền tảng **ASP.NET Core 8 Web API** hoạt động trên môi trường container hóa (Docker).
   - Tầng điều khiển (`Controllers`): Định tuyến HTTP RESTful endpoints, kiểm thực JWT Bearer Token, kiểm tra phân quyền người dùng (Role-based Authorization: Admin, Librarian, Lecturer, Student).
   - Tầng nghiệp vụ (`Application Core & Domain Services`): Đóng gói toàn bộ quy tắc nghiệp vụ (Business Rules), điều phối giao dịch (Transaction Management), dịch vụ cấp phát OTP, xử lý vi phạm, duyệt đơn và quản lý thiết bị.
   - Dịch vụ thời gian thực (`SignalR ChatHub` tại `/hubs/chat`): Điều phối tin nhắn trao đổi hai chiều giữa độc giả và thủ thư trực ban.
   - Tác vụ nền định kỳ (`Hosted Background Services`):
     - `BookingNoShowWatcher`: Tự động quét và hủy các lượt đặt phòng quá hạn 15 phút mà người dùng không điểm danh nhận phòng (No-show), giải phóng tài nguyên phòng và ghi nhận cảnh cáo.
     - `BookingReminderWatcher`: Định kỳ kiểm tra và phát thông báo nhắc nhở sắp đến giờ nhận phòng (`SessionReminders`).
     - `ShiftScheduleWatcher`: Giám sát và chốt ca trực của nhân viên thư viện.
3. **Tầng Dữ liệu & Lưu trữ hạ tầng (Infrastructure & Persistence Layer)**:
   - **Cơ sở dữ liệu quan hệ PostgreSQL 16**: Lưu trữ tập trung dữ liệu nghiệp vụ, quản lý phiên và tài khoản. Sử dụng chỉ mục chuyên sâu **GiST Range Index** (`tstzrange`) cùng ràng buộc loại trừ (`EXCLUDE USING gist`) để ngăn chặn tuyệt đối tình trạng đặt phòng trùng lặp thời gian ở mức vật lý.
   - **Kho lưu trữ đối tượng MinIO (S3 Compatible Storage)**: Quản lý và lưu trữ tệp tin nhị phân (hình ảnh biên bản hiện trường vi phạm, tài liệu đính kèm, ảnh đại diện) với URL truy cập an toàn.
   - **Dịch vụ gửi thư điện tử SMTP**: Tích hợp máy chủ SMTP gửi email mã xác thực OTP điểm danh và thông báo trạng thái phê duyệt đơn.

```mermaid
flowchart TB
    subgraph ClientLayer["1. TẦNG TRÌNH DIỄN (CLIENTS)"]
        Web["Web Portal (React 18 + TypeScript + Vite)<br/>- Tra cứu phòng & Xem sơ đồ thời gian thực<br/>- Đặt phòng cá nhân/nhóm & Gửi yêu cầu<br/>- Dashboard quản trị Thủ thư / Admin"]
        Mobile["Mobile App (Flutter / Android)<br/>- Tra cứu & Đặt phòng nhanh<br/>- Nhận mã OTP điểm danh & Check-in<br/>- Nhận thông báo nhắc lịch & Vi phạm"]
    end

    subgraph APIGateway["REVERSE PROXY & GATEWAY"]
        Nginx["Nginx Reverse Proxy / Port Mapping<br/>(Cung cấp cổng vào API :5056 & Web :5173 trên IP Máy chủ)"]
    end

    subgraph BackendLayer["2. TẦNG NGHIỆP VỤ & ỨNG DỤNG (ASP.NET CORE 8)"]
        API["ASP.NET Core 8 Web API<br/>(Controllers: Auth, Bookings, Sessions, Rooms, Violations, Shifts)"]
        Hub["SignalR Hub (/hubs/chat)<br/>(Tin nhắn hỗ trợ trực tuyến thời gian thực)"]
        
        subgraph InternalLayers["Cấu trúc phân tầng bên trong Backend"]
            direction TB
            AppServices["Application Services & DTOs<br/>(BookingService, AttendanceService, RoomService, ViolationService)"]
            DomainLogic["Domain Entities & Core Policies<br/>(Business Rules, Overlap Validation, Audit Logging)"]
            InfraService["Infrastructure & Data Access<br/>(EF Core 8, Query Filters, Repositories, SMTP Sender)"]
            AppServices --> DomainLogic --> InfraService
        end

        subgraph BackgroundWorkers["Background Services (Hosted Services)"]
            NoShow["BookingNoShowWatcher<br/>(Tự động hủy đơn & phạt nếu trễ check-in 15p)"]
            Reminder["BookingReminderWatcher<br/>(Gửi thông báo & Email nhắc lịch trước 30p)"]
            ShiftLog["ShiftScheduleWatcher<br/>(Tự động chốt và đồng bộ nhật ký ca trực)"]
        end
    end

    subgraph StorageLayer["3. TẦNG DỮ LIỆU & LƯU TRỮ HẠ TẦNG"]
        PG[("PostgreSQL 16 CSDL Quan Hệ<br/>- 28 bảng nghiệp vụ + 3 bảng Identity<br/>- GiST Exclusion Constraint chống trùng lịch<br/>- Soft-delete Global Filters (IsDeleted)")]
        MinIO[("MinIO Object Storage (S3 API)<br/>- Lưu trữ ảnh minh chứng vi phạm (ViolationAttachments)<br/>- Lưu trữ ảnh phòng & ảnh đại diện")]
        MailServer["SMTP Email Server (Gmail/HUIT Mail)<br/>(Chuyển phát OTP điểm danh & Thông báo)"]
    end

    Web -->|HTTPS / RESTful API (JSON) + JWT| Nginx
    Mobile -->|HTTPS / RESTful API (JSON) + JWT| Nginx
    Web <-->|WSS WebSocket| Hub
    Mobile <-->|WSS WebSocket| Hub
    Nginx --> API
    API --> AppServices
    InfraService --> PG
    InfraService --> MinIO
    InfraService --> MailServer
    BackgroundWorkers --> InfraService
```

### 3.1.2 Giao thức và cơ chế bảo mật trao đổi dữ liệu
- **Giao thức truyền thông**: Mọi tương tác dữ liệu giữa Client và Server sử dụng chuẩn **RESTful HTTP/HTTPS**, dữ liệu đóng gói định dạng JSON. Các luồng thông tin phản hồi tức thì sử dụng kênh **WebSocket (SignalR)**.
- **Xác thực và phân quyền (Authentication & Authorization)**:
  - Hệ thống sử dụng cơ chế xác thực phi trạng thái **JSON Web Token (JWT Bearer Token)**. Mã Token được ký số an toàn bằng thuật toán `HmacSha256`, tích hợp sẵn định danh người dùng (`UserId`), tên đăng nhập (`UserName`), mã sinh viên/cán bộ (`CardCode`), đơn vị phòng ban (`DepartmentId`) và các vai trò (`Roles`).
  - Phân quyền theo vai trò (RBAC) nghiêm ngặt tại Controller: `Admin`, `Librarian`, `Lecturer`, `Student`.
- **Cơ chế Idempotency chống gửi trùng lặp**:
  - Tại các thao tác nhạy cảm (Tạo phiếu đặt phòng), ứng dụng Client gửi kèm một giá trị duy nhất `Idempotency-Key` (UUIDv4) qua Header. Hệ thống kiểm tra ràng buộc duy nhất `IX_Bookings_UserId_IdempotencyKey` trong CSDL nhằm triệt tiêu hoàn toàn rủi ro người dùng nhấn đúp nút hoặc do mạng trễ sinh ra hai phiếu đặt phòng giống hệt nhau.

---

## 3.2 THIẾT KẾ LỚP ĐỐI TƯỢNG

### 3.2.1 Sơ đồ lớp mức phân tích (Analysis Class Diagram)

Sơ đồ lớp mức phân tích của đề tài được xây dựng theo mô hình BCE (Boundary - Control - Entity) nhằm phân rã toàn bộ nghiệp vụ quản lý và mượn phòng thư viện HUIT thành ba nhóm đối tượng logic rõ rệt. Nhóm đối tượng biên đóng vai trò làm cầu nối tương tác, cho phép sinh viên, giảng viên tra cứu sơ đồ phòng, gửi yêu cầu đặt chỗ, nhập mã xác thực điểm danh và hỗ trợ thủ thư thao tác xét duyệt, nghiệm thu phòng cũng như lập biên bản sự cố. Nhóm đối tượng điều khiển đảm nhận vai trò 'bộ não' xử lý toàn bộ quy tắc nghiệp vụ đặc thù của thư viện trường đại học, bao gồm việc kiểm tra tính khả dụng của phòng học theo ca tiết, tự động phát hiện và ngăn chặn xung đột trùng lịch, điều phối quy trình cấp phát mã OTP nhận phòng, áp dụng chế tài vi phạm và tự động mở lại phòng khi hoàn tất sửa chữa. Nhóm đối tượng thực thể chịu trách nhiệm mô hình hóa và duy trì trạng thái dữ liệu xuyên suốt chu trình mượn trả, đại diện cho thông tin tài khoản độc giả, hồ sơ nhân sự, danh mục phòng học, thiết bị gắn kèm, đơn đặt phòng, phiên sử dụng thực tế và các biên bản xử lý vi phạm phát sinh.

```mermaid
classDiagram
    direction TB
    
    namespace Boundary_Classes {
        class LoginForm {
            +txtUsername: string
            +txtPassword: string
            +submitLogin()
        }
        class BookingForm {
            +cboRoom: int
            +dtStartAt: DateTime
            +dtEndAt: DateTime
            +txtGuestCount: int
            +txtPurpose: string
            +submitBooking()
        }
        class ApprovalView {
            +lstPendingBookings: List
            +btnApprove(bookingId)
            +btnReject(bookingId, reason)
        }
        class CheckinOtpModal {
            +txtOtpCode: string
            +btnRequestOtp()
            +btnVerifyCheckin()
        }
        class CheckoutInspectionView {
            +ratingCleanliness: int
            +ratingEquipment: int
            +ratingFacility: int
            +btnConfirmCheckout()
        }
        class ViolationModal {
            +cboViolationType: int
            +txtDescription: string
            +fileEvidence: File
            +btnRecordViolation()
        }
    }

    namespace Control_Classes {
        class AuthController {
            +Login(dto): TokenResponse
            +GetProfile(userId): UserDto
        }
        class BookingController {
            +CreateBooking(dto): BookingResult
            +ApproveBooking(id, status): bool
            +CancelBooking(id, reason): bool
        }
        class AttendanceController {
            +SendCheckinOtp(sessionId): bool
            +VerifyCheckinOtp(sessionId, otp): bool
            +ProcessCheckout(sessionId, criteria): bool
        }
        class ViolationController {
            +CreateViolation(dto): ViolationResult
            +UploadAttachment(violationId, file): bool
        }
        class IncidentController {
            +ReportIncident(dto): IncidentResult
            +ResolveIncident(id, note): bool
        }
    }

    namespace Entity_Classes {
        class User {
            +Id: int
            +CardCode: string
            +FullName: string
            +Email: string
            +Status: string
        }
        class Room {
            +Id: int
            +RoomCode: string
            +Capacity: int
            +Status: string
        }
        class Booking {
            +Id: int
            +UserId: int
            +Status: string
            +GuestCount: int
            +ApprovalMode: string
        }
        class BookingDetail {
            +Id: int
            +BookingId: int
            +RoomId: int
            +StartAt: DateTime
            +EndAt: DateTime
        }
        class UsageSession {
            +Id: int
            +BookingDetailId: int
            +ConfirmationCode: string
            +ActualCheckIn: DateTime
            +ActualCheckOut: DateTime
            +Status: string
        }
        class ViolationRecord {
            +Id: int
            +Code: string
            +UserId: int
            +Severity: string
            +PenaltyApplied: string
        }
        class IncidentReport {
            +Id: int
            +RoomId: int
            +Title: string
            +Severity: string
            +Status: string
        }
    }

    LoginForm ..> AuthController : "gửi thông tin đăng nhập"
    AuthController ..> User : "xác thực tài khoản"

    BookingForm ..> BookingController : "yêu cầu lập phiếu"
    BookingController ..> Room : "kiểm tra trạng thái phòng"
    BookingController ..> Booking : "tạo mới đơn"
    BookingController ..> BookingDetail : "lập chi tiết ca đặt"

    ApprovalView ..> BookingController : "thực hiện phê duyệt"
    BookingController ..> Booking : "cập nhật trạng thái duyệt"

    CheckinOtpModal ..> AttendanceController : "xác thực mã OTP"
    AttendanceController ..> UsageSession : "mở phiên sử dụng"

    CheckoutInspectionView ..> AttendanceController : "đánh giá 3 tiêu chí"
    AttendanceController ..> UsageSession : "hoàn tất phiên & trả phòng"

    ViolationModal ..> ViolationController : "ghi nhận lỗi"
    ViolationController ..> ViolationRecord : "lưu biên bản vi phạm"
    ViolationController ..> User : "áp dụng chế tài"

    IncidentController ..> IncidentReport : "quản lý sự cố kỹ thuật"
    IncidentController ..> Room : "cập nhật trạng thái bảo trì"
```

---

### 3.2.2 Sơ đồ lớp mức thiết kế (Design Class Diagram)

Sơ đồ lớp mức thiết kế chuyển đổi các khái niệm nghiệp vụ mượn phòng thư viện thành cấu trúc hướng đối tượng chi tiết, gắn kết trực tiếp với kiến trúc phần mềm và lược đồ cơ sở dữ liệu quan hệ của hệ thống. Tại mức này, toàn bộ các thực thể thư viện được chuẩn hóa thông qua cơ chế kế thừa lớp cơ sở chung nhằm đồng bộ việc quản lý mã định danh, dấu vết kiểm toán thời gian và chiến lược xóa mềm phục vụ công tác thanh tra dữ liệu; thông tin người dùng được mở rộng các thuộc tính định danh học đường như mã số sinh viên, mã cán bộ, vai trò và đơn vị khoa trực thuộc. Hệ thống đặc tả chặt chẽ các mối quan hệ sở hữu và phụ thuộc giữa các thành phần cơ sở vật chất như phòng học gắn liền với trang thiết bị, ca tiết học gắn với khung giờ mở cửa và các ràng buộc điều kiện theo từng loại phòng; đồng thời thiết lập đầy đủ các phương thức nghiệp vụ kiểm soát toàn bộ vòng đời phiên mượn phòng, từ khâu đối soát phê duyệt đa cấp, gia hạn thời gian sử dụng, kiểm tra hiện trạng thiết bị bàn giao, xử lý báo cáo hư hại cho đến liên kết lưu trữ minh chứng vi phạm, đảm bảo tính đóng gói, toàn vẹn dữ liệu và sẵn sàng cho việc hiện thực hóa mã nguồn.

```mermaid
classDiagram
    direction TB

    class BaseEntity {
        <<abstract>>
        +int Id
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +bool IsDeleted
    }

    class User {
        +string CardCode
        +string FullName
        +string Status
        +int? DepartmentId
        +string UserName
        +string Email
        +string PhoneNumber
        +string PasswordHash
        +Employee EmployeeProfile
        +List~Booking~ Bookings
        +List~UserRestriction~ Restrictions
    }

    class Employee {
        +string Code
        +string Position
        +DateTime? HireDate
        +string Status
        +int UserId
        +User User
        +List~Shift~ Shifts
        +List~ShiftLog~ ShiftLogs
    }

    class Department {
        +string Name
        +string Type
        +string Status
        +List~User~ Users
        +List~WorkingHour~ WorkingHours
    }

    class RoomType {
        +string Name
        +string Description
        +int DefaultCapacity
        +string Status
        +List~Room~ Rooms
        +List~Period~ Periods
    }

    class Room {
        +string Name
        +string RoomCode
        +int Floor
        +string Building
        +string RoomNumber
        +int Capacity
        +string Status
        +string Description
        +int RoomTypeId
        +RoomType RoomType
        +List~BookingDetail~ BookingDetails
        +List~RoomEquipment~ RoomEquipments
    }

    class Period {
        +int PeriodNumber
        +TimeSpan StartTime
        +TimeSpan EndTime
        +string Name
        +string Status
        +int RoomTypeId
        +RoomType RoomType
    }

    class Booking {
        +string ActivityName
        +string Purpose
        +int GuestCount
        +DateTime RequestedAt
        +string Status
        +string RejectionReason
        +string Note
        +string ApprovalMode
        +string CancelReason
        +string CancelReasonDetail
        +string CancelSource
        +DateTime? CancelledAt
        +string IdempotencyKey
        +DateTime? ApprovedAt
        +DateTime? CheckedInAt
        +int UserId
        +User User
        +int? ApprovedByUserId
        +User ApprovedByUser
        +List~BookingDetail~ BookingDetails
        +List~ApprovalHistory~ ApprovalHistories
    }

    class BookingDetail {
        +int BookingId
        +Booking Booking
        +int RoomId
        +Room Room
        +DateTime StartAt
        +DateTime EndAt
        +int? PeriodId
        +Period Period
        +int GuestCount
        +string Purpose
        +string Status
        +string RejectionReason
        +string ApprovalMode
        +int? ApprovedByUserId
        +User ApprovedByUser
        +DateTime? ApprovedAt
        +UsageSession UsageSession
        +List~BookingExtension~ Extensions
        +List~SessionReminder~ Reminders
    }

    class ApprovalHistory {
        +int BookingId
        +Booking Booking
        +int? ActorUserId
        +User ActorUser
        +int? EmployeeId
        +Employee Employee
        +string Action
        +string ApprovalMode
        +string Comments
        +int StepOrder
        +DateTime RecordedAt
    }

    class UsageSession {
        +int BookingDetailId
        +BookingDetail BookingDetail
        +string ConfirmationCode
        +DateTime? ActualCheckIn
        +DateTime? ActualCheckOut
        +int? ActualGuestCount
        +string Status
        +string CheckinOtpHash
        +DateTime? CheckinOtpExpiresAt
        +int? CleanlinessScore
        +int? EquipmentScore
        +int? FacilityScore
        +string CheckoutNotes
        +List~ViolationRecord~ Violations
        +List~IncidentReport~ Incidents
        +List~Feedback~ Feedbacks
    }

    class ViolationRecord {
        +string Code
        +DateTime IncidentTime
        +string Description
        +string Severity
        +string PenaltyApplied
        +string Status
        +int UserId
        +User User
        +int? UsageSessionId
        +UsageSession UsageSession
        +int ViolationTypeId
        +ViolationType ViolationType
        +List~ViolationAttachment~ Attachments
    }

    class ViolationAttachment {
        +int ViolationRecordId
        +ViolationRecord ViolationRecord
        +string FileName
        +string FilePath
        +string FileUrl
        +string ContentType
        +long FileSize
        +DateTime UploadedAt
    }

    class IncidentReport {
        +int? UsageSessionId
        +UsageSession UsageSession
        +int RoomId
        +Room Room
        +int ReportedByUserId
        +User ReportedByUser
        +string Title
        +string Description
        +string Severity
        +string Status
        +DateTime? ResolvedAt
        +string ResolutionNotes
    }

    class Equipment {
        +string Name
        +string Code
        +DateTime? PurchaseDate
        +string Status
        +string Description
        +int CategoryId
        +List~RoomEquipment~ RoomEquipments
        +List~MaintenanceRecord~ MaintenanceRecords
    }

    class RoomEquipment {
        +int RoomId
        +Room Room
        +int EquipmentId
        +Equipment Equipment
        +DateTime AssignedDate
        +DateTime? RemovedDate
        +int Quantity
        +string Status
    }

    BaseEntity <|-- Department
    BaseEntity <|-- Employee
    BaseEntity <|-- RoomType
    BaseEntity <|-- Room
    BaseEntity <|-- Period
    BaseEntity <|-- Booking
    BaseEntity <|-- BookingDetail
    BaseEntity <|-- ApprovalHistory
    BaseEntity <|-- UsageSession
    BaseEntity <|-- ViolationRecord
    BaseEntity <|-- ViolationAttachment
    BaseEntity <|-- IncidentReport
    BaseEntity <|-- Equipment
    BaseEntity <|-- RoomEquipment

    User "1" o-- "0..1" Employee : "hồ sơ nhân sự"
    Department "1" o-- "0..*" User : "thuộc khoa/phòng"
    Department "1" o-- "0..*" RoomType : "quản lý"
    RoomType "1" o-- "1..*" Room : "phân loại phòng"
    RoomType "1" o-- "0..*" Period : "áp dụng bộ tiết"
    User "1" o-- "0..*" Booking : "tạo phiếu đặt"
    Booking "1" *-- "1..*" BookingDetail : "chứa chi tiết"
    Booking "1" o-- "0..*" ApprovalHistory : "lưu vết duyệt"
    Room "1" o-- "0..*" BookingDetail : "được đặt"
    BookingDetail "1" o-- "0..1" UsageSession : "sinh phiên sử dụng"
    UsageSession "1" o-- "0..*" ViolationRecord : "ghi nhận vi phạm"
    ViolationRecord "1" *-- "0..*" ViolationAttachment : "chứa minh chứng MinIO"
    UsageSession "1" o-- "0..*" IncidentReport : "báo cáo sự cố"
    Room "1" o-- "0..*" RoomEquipment : "chứa thiết bị"
    Equipment "1" o-- "0..*" RoomEquipment : "được lắp đặt"
```

---

## 3.3 THIẾT KẾ CƠ SỞ DỮ LIỆU

### 3.3.1 Sơ đồ quan hệ thực thể CSDL (Physical Entity Relationship Diagram)

![Sơ đồ CSDL vật lý toàn diện HUIT-RoMan](huit_roman_database_erd.png)

*Hình 3.x: Sơ đồ Cơ sở dữ liệu vật lý toàn diện hệ thống HUIT-RoMan (35 bảng trên PostgreSQL 16)*

Hệ thống cơ sở dữ liệu được triển khai trên **PostgreSQL 16**, bao gồm **28 bảng thực thể nghiệp vụ** và **3 bảng bảo mật tài khoản** thuộc ASP.NET Core Identity (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`).

**Các đặc điểm kỹ thuật then chốt của CSDL**:
1. **Ràng buộc loại trừ chống trùng lặp thời gian (Exclusion Constraint)**:
   ```sql
   ALTER TABLE "BookingDetails" ADD CONSTRAINT "EX_BookingDetails_Room_NoOverlap"
   EXCLUDE USING gist (
       "RoomId" WITH =,
       tstzrange("StartAt", "EndAt", '[)') WITH &&
   )
   WHERE ("Status" IN ('Đã duyệt', 'Đang sử dụng', 'Chờ duyệt') AND "IsDeleted" = FALSE);
   ```
   Ràng buộc này vận hành tại nhân PostgreSQL, đảm bảo tuyệt đối không một ca đặt phòng nào của cùng một phòng bị trùng hoặc đè khoảng thời gian với nhau dù có hàng nghìn giao dịch đồng thời gửi tới máy chủ.
2. **Chiến lược Xóa mềm (Soft-Delete) & Global Query Filters**:
   Mọi bảng nghiệp vụ chứa cột `"IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE`. Entity Framework Core tự động gắn điều kiện lọc `WHERE "IsDeleted" = false` vào mọi câu truy vấn, bảo toàn toàn vẹn lịch sử dữ liệu và liên kết khóa ngoại (`ON DELETE RESTRICT`).
3. **Audit Tra cứu phê duyệt toàn diện**:
   Mọi quyết định phê duyệt đều lưu trữ song song: `ApprovalMode` ('MANUAL' / 'AUTO'), `ApprovedByUserId`, `ApprovedAt` và bản ghi chi tiết trong `ApprovalHistories`.

```mermaid
erDiagram
    AspNetUsers ||--o| Employees : "UserId"
    Departments ||--o{ AspNetUsers : "DepartmentId"
    Departments ||--o{ RoomTypes : "DepartmentId"
    Departments ||--o{ WorkingHours : "DepartmentId"
    RoomTypes ||--o{ Rooms : "RoomTypeId"
    RoomTypes ||--o{ Periods : "RoomTypeId"
    AspNetUsers ||--o{ Bookings : "UserId"
    AspNetUsers ||--o{ Bookings : "ApprovedByUserId"
    Bookings ||--o{ BookingDetails : "BookingId"
    Rooms ||--o{ BookingDetails : "RoomId"
    Periods ||--o{ BookingDetails : "PeriodId"
    Bookings ||--o{ ApprovalHistories : "BookingId"
    BookingDetails ||--o| UsageSessions : "BookingDetailId"
    BookingDetails ||--o{ BookingExtensions : "BookingDetailId"
    BookingDetails ||--o{ SessionReminders : "BookingDetailId"
    UsageSessions ||--o{ ViolationRecords : "UsageSessionId"
    ViolationTypes ||--o{ ViolationRecords : "ViolationTypeId"
    AspNetUsers ||--o{ ViolationRecords : "UserId"
    ViolationRecords ||--o{ ViolationAttachments : "ViolationRecordId"
    UsageSessions ||--o{ IncidentReports : "UsageSessionId"
    Rooms ||--o{ IncidentReports : "RoomId"
    UsageSessions ||--o{ Feedbacks : "UsageSessionId"
    Rooms ||--o{ RoomEquipments : "RoomId"
    Equipments ||--o{ RoomEquipments : "EquipmentId"
    EquipmentCategories ||--o{ Equipments : "CategoryId"
    Equipments ||--o{ MaintenanceRecords : "EquipmentId"
    Equipments ||--o{ EquipmentConditionLogs : "EquipmentId"
    Shifts ||--o{ EmployeeShifts : "ShiftId"
    Employees ||--o{ EmployeeShifts : "EmployeeId"
    Employees ||--o{ ShiftLogs : "EmployeeId"
    AspNetUsers ||--o{ UserRestrictions : "UserId"
    AspNetUsers ||--o{ Notifications : "UserId"
    ChatConversations ||--o{ ChatMessages : "ConversationId"

    AspNetUsers {
        int Id PK
        varchar UserName UK
        varchar Email UK
        varchar CardCode
        varchar FullName
        varchar Status
        int DepartmentId FK
        boolean IsDeleted
    }

    Rooms {
        int Id PK
        varchar RoomCode UK
        varchar Name
        int RoomTypeId FK
        int Floor
        varchar Building
        int Capacity
        varchar Status
        boolean IsDeleted
    }

    Bookings {
        int Id PK
        int UserId FK
        varchar ActivityName
        varchar Purpose
        int GuestCount
        timestamptz RequestedAt
        varchar Status
        varchar ApprovalMode
        int ApprovedByUserId FK
        timestamptz ApprovedAt
        timestamptz CheckedInAt
        varchar CancelReason
        varchar CancelReasonDetail
        varchar IdempotencyKey UK
        boolean IsDeleted
    }

    BookingDetails {
        int Id PK
        int BookingId FK
        int RoomId FK
        timestamptz StartAt
        timestamptz EndAt
        int PeriodId FK
        int GuestCount
        varchar Status
        varchar ApprovalMode
        int ApprovedByUserId FK
        timestamptz ApprovedAt
        boolean IsDeleted
    }

    UsageSessions {
        int Id PK
        int BookingDetailId FK
        varchar ConfirmationCode UK
        timestamptz ActualCheckIn
        timestamptz ActualCheckOut
        int ActualGuestCount
        varchar Status
        varchar CheckinOtpHash
        timestamptz CheckinOtpExpiresAt
        int CleanlinessScore
        int EquipmentScore
        int FacilityScore
        boolean IsDeleted
    }

    ApprovalHistories {
        int Id PK
        int BookingId FK
        int ActorUserId FK
        int EmployeeId FK
        varchar Action
        varchar ApprovalMode
        varchar Comments
        int StepOrder
        timestamptz RecordedAt
    }

    ViolationRecords {
        int Id PK
        varchar Code UK
        int UserId FK
        int UsageSessionId FK
        int ViolationTypeId FK
        timestamptz IncidentTime
        varchar Description
        varchar Severity
        varchar PenaltyApplied
        varchar Status
        boolean IsDeleted
    }

    ViolationAttachments {
        int Id PK
        int ViolationRecordId FK
        varchar FileName
        varchar FilePath
        varchar FileUrl
        varchar ContentType
        bigint FileSize
        timestamptz UploadedAt
    }

    IncidentReports {
        int Id PK
        int UsageSessionId FK
        int RoomId FK
        int ReportedByUserId FK
        varchar Title
        varchar Description
        varchar Severity
        varchar Status
        timestamptz ResolvedAt
        varchar ResolutionNotes
    }

    Periods {
        int Id PK
        int RoomTypeId FK
        int PeriodNumber
        time StartTime
        time EndTime
        varchar Name
        varchar Status
    }
```

---

### 3.3.2 Mô tả chi tiết các bảng CSDL (Data Dictionary)

Dưới đây là mô tả chi tiết từ điển dữ liệu của 33 bảng trong hệ thống HUIT-RoMan, được chuẩn hóa theo đúng sơ đồ lớp thiết kế và lược đồ cơ sở dữ liệu vật lý:

#### Bảng 3.1. Bảng đơn vị (departments)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã đơn vị (khóa chính) |
| 2 | name | NVARCHAR(255) | Tên khoa / phòng ban / đơn vị |
| 3 | type | NVARCHAR(100) | Phân loại đơn vị (Khoa, Viện, Trung tâm, Thư viện) |
| 4 | status | NVARCHAR(50) | Trạng thái hoạt động |
| 5 | created_at | DATETIME2 | Thời gian tạo đơn vị |

#### Bảng 3.2. Bảng người dùng (users)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã tài khoản người dùng (khóa chính) |
| 2 | cardCode | NVARCHAR(50) | Mã số sinh viên / cán bộ giảng viên (MSSV/MSCB) |
| 3 | fullName | NVARCHAR(255) | Họ và tên đầy đủ |
| 4 | email | NVARCHAR(256) | Địa chỉ email trường (@huit.edu.vn) |
| 5 | password | NVARCHAR(255) | Mật khẩu đăng nhập (chuỗi băm bảo mật) |
| 6 | phoneNumber | NVARCHAR(50) | Số điện thoại liên lạc |
| 7 | role | NVARCHAR(50) | Vai trò hệ thống (Student, Lecturer, Librarian, Admin) |
| 8 | status | NVARCHAR(50) | Trạng thái tài khoản (Hoạt động, Tạm khóa) |
| 9 | departmentId | INT | Mã đơn vị trực thuộc (khóa ngoại tham chiếu departments) |
| 10 | created_at | DATETIME2 | Thời gian tạo tài khoản |
| 11 | updated_at | DATETIME2 | Thời gian cập nhật gần nhất |

#### Bảng 3.3. Bảng hồ sơ nhân viên (employees)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã hồ sơ nhân viên (khóa chính) |
| 2 | code | NVARCHAR(50) | Mã định danh nhân viên thư viện |
| 3 | position | NVARCHAR(100) | Vị trí công tác (Thủ thư, Quản lý ca, Kỹ thuật viên) |
| 4 | hireDate | DATE | Ngày bắt đầu công tác |
| 5 | status | NVARCHAR(50) | Trạng thái nhân sự (Đang làm việc, Nghỉ việc) |
| 6 | userId | INT | Mã tài khoản người dùng (khóa ngoại tham chiếu users) |
| 7 | created_at | DATETIME2 | Thời gian tạo hồ sơ |

#### Bảng 3.4. Bảng chế tài người dùng (userRestrictions)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã biên bản chế tài (khóa chính) |
| 2 | userId | INT | Mã người dùng bị hạn chế (khóa ngoại tham chiếu users) |
| 3 | restrictionType | NVARCHAR(50) | Hình thức hạn chế (Cấm mượn phòng, Tạm khóa) |
| 4 | reason | NVARCHAR(500) | Lý do áp dụng chế tài |
| 5 | startAt | DATETIME2 | Thời điểm bắt đầu hiệu lực |
| 6 | endAt | DATETIME2 | Thời điểm kết thúc hiệu lực |
| 7 | status | NVARCHAR(50) | Trạng thái chế tài (Đang áp dụng, Đã hết hạn) |
| 8 | created_at | DATETIME2 | Thời gian lập chế tài |

#### Bảng 3.5. Bảng loại phòng (roomTypes)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã loại phòng (khóa chính) |
| 2 | name | NVARCHAR(100) | Tên loại phòng (Phòng nhóm, Hội thảo mini, Media) |
| 3 | description | NVARCHAR(1000) | Mô tả công năng của loại phòng |
| 4 | defaultCapacity | INT | Sức chứa tiêu chuẩn mặc định |
| 5 | status | NVARCHAR(50) | Trạng thái hoạt động |
| 6 | departmentId | INT | Mã đơn vị quản lý (khóa ngoại tham chiếu departments) |
| 7 | created_at | DATETIME2 | Thời gian tạo loại phòng |

#### Bảng 3.6. Bảng phòng học (rooms)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã phòng (khóa chính) |
| 2 | name | NVARCHAR(100) | Tên phòng hiển thị |
| 3 | roomCode | NVARCHAR(50) | Mã định danh phòng duy nhất (LIB-201,...) |
| 4 | floor | INT | Tầng bố trí phòng |
| 5 | building | NVARCHAR(50) | Tòa nhà / Dãy nhà thuộc thư viện |
| 6 | roomNumber | NVARCHAR(20) | Số hiệu phòng thực tế |
| 7 | capacity | INT | Sức chứa tối đa (số người) |
| 8 | status | NVARCHAR(50) | Trạng thái phòng (Trống, Đang sử dụng, Bảo trì) |
| 9 | description | NVARCHAR(MAX) | Mô tả chi tiết tiện ích và không gian phòng |
| 10 | roomTypeId | INT | Mã loại phòng (khóa ngoại tham chiếu roomTypes) |
| 11 | created_at | DATETIME2 | Thời gian tạo phòng |

#### Bảng 3.7. Bảng ca tiết học (periods)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã ca tiết học (khóa chính) |
| 2 | name | NVARCHAR(50) | Tên ca học (Tiết 1-3, Tiết 4-6, Tiết 7-9,...) |
| 3 | periodNumber | INT | Thứ tự ca tiết trong ngày |
| 4 | startTime | TIME | Giờ bắt đầu ca học |
| 5 | endTime | TIME | Giờ kết thúc ca học |
| 6 | status | NVARCHAR(50) | Trạng thái áp dụng |
| 7 | roomTypeId | INT | Mã loại phòng áp dụng (khóa ngoại tham chiếu roomTypes) |
| 8 | created_at | DATETIME2 | Thời gian tạo ca tiết |

#### Bảng 3.8. Bảng quy định điều kiện mượn (usageConditions)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã điều kiện mượn (khóa chính) |
| 2 | name | NVARCHAR(255) | Tên quy định / điều kiện |
| 3 | code | NVARCHAR(50) | Mã quy định duy nhất |
| 4 | content | NVARCHAR(MAX) | Nội dung quy định chi tiết |
| 5 | type | NVARCHAR(50) | Phân loại (Số lượng tối thiểu, Đối tượng, Thời gian) |
| 6 | status | NVARCHAR(50) | Trạng thái quy định |
| 7 | created_at | DATETIME2 | Thời gian tạo |

#### Bảng 3.9. Bảng điều kiện theo loại phòng (roomTypeConditions)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | roomTypeId | INT | Mã loại phòng (khóa chính, khóa ngoại tham chiếu roomTypes) |
| 2 | usageConditionId | INT | Mã quy định điều kiện (khóa chính, khóa ngoại tham chiếu usageConditions) |
| 3 | value | NVARCHAR(255) | Giá trị áp dụng cụ thể |
| 4 | is_required | BIT | Ràng buộc bắt buộc (1: Bắt buộc, 0: Tùy chọn) |

#### Bảng 3.10. Bảng nhóm thiết bị (equipmentCategories)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã nhóm thiết bị (khóa chính) |
| 2 | name | NVARCHAR(100) | Tên nhóm thiết bị (Máy chiếu, Màn hình TV, Máy lạnh) |
| 3 | description | NVARCHAR(500) | Mô tả thông tin nhóm thiết bị |

#### Bảng 3.11. Bảng trang thiết bị (equipments)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã trang thiết bị (khóa chính) |
| 2 | name | NVARCHAR(255) | Tên trang thiết bị |
| 3 | code | NVARCHAR(50) | Mã tài sản / Mã định danh thiết bị |
| 4 | purchase_date | DATE | Ngày mua sắm / đưa vào sử dụng |
| 5 | status | NVARCHAR(50) | Trạng thái thiết bị (Tốt, Hỏng, Đang sửa) |
| 6 | description | NVARCHAR(MAX) | Thông số kỹ thuật chi tiết |
| 7 | categoryId | INT | Mã nhóm thiết bị (khóa ngoại tham chiếu equipmentCategories) |

#### Bảng 3.12. Bảng thiết bị phòng (roomEquipments)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | roomId | INT | Mã phòng (khóa chính, khóa ngoại tham chiếu rooms) |
| 2 | equipmentId | INT | Mã thiết bị (khóa chính, khóa ngoại tham chiếu equipments) |
| 3 | assigned_date | DATE | Ngày bàn giao lắp đặt vào phòng |
| 4 | removed_date | DATE | Ngày thu hồi khỏi phòng (nếu có) |
| 5 | quantity | INT | Số lượng thiết bị bố trí trong phòng |
| 6 | status | NVARCHAR(50) | Trạng thái hoạt động tại phòng |

#### Bảng 3.13. Bảng nhật ký bảo trì (maintenanceRecords)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã nhật ký bảo trì (khóa chính) |
| 2 | equipmentId | INT | Mã thiết bị bảo trì (khóa ngoại tham chiếu equipments) |
| 3 | issueType | NVARCHAR(100) | Phân loại lỗi / sự cố thiết bị |
| 4 | issueDescription | NVARCHAR(MAX) | Mô tả chi tiết nguyên nhân và hư hại |
| 5 | detectedDate | DATE | Ngày phát hiện sự cố |
| 6 | startDate | DATE | Ngày bắt đầu tiến hành sửa chữa |
| 7 | completionDate | DATE | Ngày hoàn thành khắc phục |
| 8 | status | NVARCHAR(50) | Tiến độ bảo trì (Đang xử lý, Đã hoàn thành) |

#### Bảng 3.14. Bảng đơn đặt phòng (bookings)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã đơn đặt phòng (khóa chính) |
| 2 | activityName | NVARCHAR(255) | Tên hoạt động học tập / buổi họp |
| 3 | purpose | NVARCHAR(MAX) | Mục đích sử dụng phòng chi tiết |
| 4 | guestCount | INT | Số lượng người tham gia dự kiến |
| 5 | requested_at | DATETIME2 | Thời điểm gửi đơn đặt phòng |
| 6 | status | NVARCHAR(50) | Trạng thái đơn (Chờ duyệt, Đã duyệt, Từ chối, Đã hủy) |
| 7 | rejection_reason | NVARCHAR(MAX) | Lý do từ chối phê duyệt (nếu có) |
| 8 | note | NVARCHAR(MAX) | Ghi chú bổ sung từ người đặt |
| 9 | userId | INT | Mã người lập đơn (khóa ngoại tham chiếu users) |
| 10 | approval_mode | NVARCHAR(20) | Phương thức duyệt (AUTO / MANUAL) |
| 11 | approved_by_user_id | INT | Mã người phê duyệt (khóa ngoại tham chiếu users) |
| 12 | approved_at | DATETIME2 | Thời điểm đơn được duyệt |
| 13 | checked_in_at | DATETIME2 | Thời điểm nhận phòng đầu tiên |
| 14 | cancel_reason | NVARCHAR(255) | Lý do hủy đơn phòng (nếu có) |
| 15 | created_at | DATETIME2 | Thời gian tạo bản ghi |

#### Bảng 3.15. Bảng chi tiết ca đặt phòng (bookingDetails)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã chi tiết ca đặt phòng (khóa chính) |
| 2 | bookingId | INT | Mã đơn đặt phòng tổng (khóa ngoại tham chiếu bookings) |
| 3 | roomId | INT | Mã phòng đăng ký mượn (khóa ngoại tham chiếu rooms) |
| 4 | start_at | DATETIME2 | Thời điểm bắt đầu sử dụng |
| 5 | end_at | DATETIME2 | Thời điểm kết thúc sử dụng |
| 6 | guestCount | INT | Số lượng người sử dụng thực tế của ca |
| 7 | purpose | NVARCHAR(MAX) | Mục đích sử dụng cụ thể của ca |
| 8 | status | NVARCHAR(50) | Trạng thái ca (Chờ duyệt, Đã duyệt, Đang dùng, Hoàn tất) |
| 9 | rejection_reason | NVARCHAR(MAX) | Lý do từ chối ca này (nếu có) |
| 10 | startPeriodId | INT | Mã tiết bắt đầu (khóa ngoại tham chiếu periods) |
| 11 | endPeriodId | INT | Mã tiết kết thúc (khóa ngoại tham chiếu periods) |
| 12 | created_at | DATETIME2 | Thời gian tạo ca đặt phòng |

#### Bảng 3.16. Bảng lịch sử duyệt đơn (approvalHistory)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã lịch sử duyệt đơn (khóa chính) |
| 2 | bookingId | INT | Mã đơn đặt phòng (khóa ngoại tham chiếu bookings) |
| 3 | actorUserId | INT | Mã người thực hiện duyệt (khóa ngoại tham chiếu users) |
| 4 | employeeId | INT | Mã nhân sự xử lý (khóa ngoại tham chiếu employees) |
| 5 | status | NVARCHAR(50) | Quyết định phê duyệt (Chấp thuận, Từ chối) |
| 6 | comment | NVARCHAR(MAX) | Ý kiến phản hồi / ghi chú duyệt |
| 7 | approvalMode | NVARCHAR(20) | Chế độ duyệt (AUTO / MANUAL) |
| 8 | decided_at | DATETIME2 | Thời điểm đưa ra quyết định |

#### Bảng 3.17. Bảng gia hạn thời gian mượn (bookingExtensions)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã yêu cầu gia hạn (khóa chính) |
| 2 | bookingDetailId | INT | Mã chi tiết ca đặt phòng (khóa ngoại tham chiếu bookingDetails) |
| 3 | usageSessionId | INT | Mã phiên sử dụng phòng (khóa ngoại tham chiếu usageSessions) |
| 4 | requestedByUserId | INT | Mã người xin gia hạn (khóa ngoại tham chiếu users) |
| 5 | previousEndAt | DATETIME2 | Thời gian kết thúc ca ban đầu |
| 6 | newEndAt | DATETIME2 | Thời gian kết thúc mới đề xuất |
| 7 | status | NVARCHAR(30) | Trạng thái yêu cầu (Chờ duyệt, Chấp thuận, Từ chối) |
| 8 | note | NVARCHAR(MAX) | Lý do xin gia hạn thêm giờ |
| 9 | requested_at | DATETIME2 | Thời điểm gửi yêu cầu gia hạn |

#### Bảng 3.18. Bảng phiên sử dụng thực tế (usageSessions)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã phiên sử dụng phòng (khóa chính) |
| 2 | bookingDetailId | INT | Mã chi tiết ca đặt phòng (khóa ngoại tham chiếu bookingDetails) |
| 3 | userId | INT | Mã độc giả đại diện nhận phòng (khóa ngoại tham chiếu users) |
| 4 | confirmationCode | NVARCHAR(50) | Mã xác nhận điểm danh nhận phòng (Check-in Code) |
| 5 | actualCheckIn | DATETIME2 | Thời điểm Check-in thực tế |
| 6 | actualCheckOut | DATETIME2 | Thời điểm Check-out thực tế |
| 7 | actualGuestCount | INT | Số lượng người thực tế có mặt |
| 8 | status | NVARCHAR(50) | Trạng thái phiên (Đang sử dụng, Đã trả phòng, Quá giờ) |
| 9 | devicesOk | BIT | Hiện trạng thiết bị khi trả (1: Tốt, 0: Có vấn đề) |
| 10 | cleaned | BIT | Hiện trạng vệ sinh khi trả (1: Sạch sẽ, 0: Bẩn) |
| 11 | lightsOff | BIT | Tắt thiết bị điện khi về (1: Đã tắt, 0: Chưa tắt) |
| 12 | staffNote | NVARCHAR(MAX) | Ghi chú nghiệm thu của thủ thư khi nhận lại phòng |

#### Bảng 3.19. Bảng nhắc nhở nội quy (sessionReminders)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã biên bản nhắc nhở (khóa chính) |
| 2 | usageSessionId | INT | Mã phiên sử dụng (khóa ngoại tham chiếu usageSessions) |
| 3 | userId | INT | Mã người dùng bị nhắc nhở (khóa ngoại tham chiếu users) |
| 4 | roomId | INT | Mã phòng vi phạm nội quy (khóa ngoại tham chiếu rooms) |
| 5 | reason | NVARCHAR(500) | Lý do nhắc nhở (Gây ồn, ăn uống trong phòng,...) |
| 6 | warningLevel | INT | Cấp độ cảnh cáo (1: Lần 1, 2: Lần 2, 3: Thu hồi phòng) |
| 7 | remindedByStaff | NVARCHAR(255) | Họ tên nhân viên thủ thư nhắc nhở |
| 8 | remindedAt | DATETIME2 | Thời điểm lập nhắc nhở |

#### Bảng 3.20. Bảng hiện trạng thiết bị bàn giao (equipmentConditionLogs)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã nhật ký hiện trạng thiết bị (khóa chính) |
| 2 | usageSessionId | INT | Mã phiên sử dụng (khóa ngoại tham chiếu usageSessions) |
| 3 | equipmentId | INT | Mã thiết bị bàn giao (khóa ngoại tham chiếu equipments) |
| 4 | conditionBefore | NVARCHAR(100) | Hiện trạng thiết bị trước khi bắt đầu dùng |
| 5 | conditionAfter | NVARCHAR(100) | Hiện trạng thiết bị sau khi trả phòng |
| 6 | note | NVARCHAR(MAX) | Ghi chú tình trạng bất thường / hư hỏng |
| 7 | recorded_at | DATETIME2 | Thời điểm ghi nhận biên bản |

#### Bảng 3.21. Bảng đánh giá phản hồi (feedbacks)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã phiếu phản hồi (khóa chính) |
| 2 | usageSessionId | INT | Mã phiên sử dụng được phản hồi (khóa ngoại tham chiếu usageSessions) |
| 3 | userId | INT | Mã người gửi đánh giá (khóa ngoại tham chiếu users) |
| 4 | rating | INT | Điểm đánh giá hài lòng (1 đến 5 sao) |
| 5 | comment | NVARCHAR(MAX) | Nội dung ý kiến đóng góp độc giả |
| 6 | created_at | DATETIME2 | Thời gian gửi phản hồi |

#### Bảng 3.22. Bảng danh mục loại vi phạm (violationTypes)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã loại vi phạm (khóa chính) |
| 2 | code | NVARCHAR(50) | Mã danh mục vi phạm duy nhất |
| 3 | name | NVARCHAR(255) | Tên hành vi vi phạm (Gây mất trật tự, Hỏng tài sản,...) |
| 4 | description | NVARCHAR(MAX) | Mô tả chi tiết hành vi vi phạm |
| 5 | severity | NVARCHAR(50) | Mức độ vi phạm (Nhẹ, Trung bình, Nghiêm trọng) |
| 6 | default_penalty | NVARCHAR(255) | Hình thức xử lý mặc định |

#### Bảng 3.23. Bảng biên bản vi phạm (violationRecords)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã biên bản vi phạm (khóa chính) |
| 2 | code | NVARCHAR(50) | Số hiệu biên bản vi phạm duy nhất |
| 3 | userId | INT | Mã sinh viên / người vi phạm (khóa ngoại tham chiếu users) |
| 4 | usageSessionId | INT | Mã phiên sử dụng vi phạm (khóa ngoại tham chiếu usageSessions) |
| 5 | violationTypeId | INT | Mã loại vi phạm (khóa ngoại tham chiếu violationTypes) |
| 6 | incidentTime | DATETIME2 | Thời điểm xảy ra hành vi vi phạm |
| 7 | description | NVARCHAR(MAX) | Mô tả cụ thể sự việc vi phạm |
| 8 | severity | NVARCHAR(50) | Mức độ nghiêm trọng xác định |
| 9 | penaltyApplied | NVARCHAR(255) | Hình thức chế tài đã áp dụng |
| 10 | status | NVARCHAR(50) | Trạng thái biên bản (Chờ xử lý, Đã xử lý) |

#### Bảng 3.24. Bảng tệp minh chứng vi phạm (violationAttachments)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã tệp minh chứng (khóa chính) |
| 2 | violationRecordId | INT | Mã biên bản vi phạm (khóa ngoại tham chiếu violationRecords) |
| 3 | fileName | NVARCHAR(255) | Tên tệp tin đính kèm |
| 4 | fileKey | NVARCHAR(500) | Đường dẫn tệp tin trên hệ thống MinIO Storage |
| 5 | contentType | NVARCHAR(100) | Định dạng MIME của tệp (image/jpeg, application/pdf) |
| 6 | fileSize | BIGINT | Kích thước tệp tin (bytes) |
| 7 | uploadedByUserId | INT | Mã người tải tệp lên (khóa ngoại tham chiếu users) |
| 8 | created_at | DATETIME2 | Thời gian tải lên |

#### Bảng 3.25. Bảng báo cáo sự cố (incidentReports)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã báo cáo sự cố (khóa chính) |
| 2 | code | NVARCHAR(50) | Mã sự cố duy nhất (INC-...) |
| 3 | title | NVARCHAR(150) | Tiêu đề sự cố phát sinh |
| 4 | targetType | NVARCHAR(50) | Đối tượng gặp sự cố (Room / Equipment) |
| 5 | category | NVARCHAR(100) | Phân loại (Điện, Nước, Máy lạnh, Mạng cáp) |
| 6 | severity | NVARCHAR(50) | Mức độ nghiêm trọng (Khẩn cấp, Bình thường, Thấp) |
| 7 | status | NVARCHAR(50) | Trạng thái xử lý (Mới, Đang xử lý, Đã giải quyết) |
| 8 | description | NVARCHAR(MAX) | Mô tả chi tiết tình trạng sự cố |
| 9 | roomId | INT | Mã phòng xảy ra sự cố (khóa ngoại tham chiếu rooms) |
| 10 | usageSessionId | INT | Mã phiên sử dụng liên quan (khóa ngoại tham chiếu usageSessions) |
| 11 | equipmentId | INT | Mã thiết bị gặp sự cố (khóa ngoại tham chiếu equipments) |
| 12 | assignedTechnician | NVARCHAR(100) | Kỹ thuật viên phụ trách sửa chữa |
| 13 | resolutionNotes | NVARCHAR(MAX) | Nội dung khắc phục và kết quả xử lý |
| 14 | resolved_at | DATETIME2 | Thời điểm giải quyết xong sự cố |

#### Bảng 3.26. Bảng ca trực thủ thư (shifts)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã ca trực (khóa chính) |
| 2 | date | DATE | Ngày trực |
| 3 | name | NVARCHAR(100) | Tên ca trực (Ca sáng, Ca chiều, Ca tối) |
| 4 | startTime | DATETIME2 | Thời điểm bắt đầu ca trực |
| 5 | endTime | DATETIME2 | Thời điểm kết thúc ca trực |
| 6 | status | NVARCHAR(50) | Trạng thái ca trực (Chưa trực, Đang trực, Đã xong) |

#### Bảng 3.27. Bảng phân công ca trực (employeeShifts)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | employeeId | INT | Mã nhân viên thủ thư (khóa chính, khóa ngoại tham chiếu employees) |
| 2 | shiftId | INT | Mã ca trực (khóa chính, khóa ngoại tham chiếu shifts) |

#### Bảng 3.28. Bảng nhật ký ca trực (shiftLogs)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã nhật ký ca trực (khóa chính) |
| 2 | employeeId | INT | Mã nhân viên ghi nhật ký (khóa ngoại tham chiếu employees) |
| 3 | logTime | DATETIME2 | Thời điểm ghi nhận nhật ký |
| 4 | content | NVARCHAR(MAX) | Nội dung bàn giao ca hoặc diễn biến trong ca |
| 5 | type | NVARCHAR(50) | Phân loại ghi chú (Bàn giao ca, Sự cố, Bất thường) |

#### Bảng 3.29. Bảng khung giờ mở cửa thư viện (workingHours)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã khung giờ hoạt động (khóa chính) |
| 2 | departmentId | INT | Mã đơn vị thư viện (khóa ngoại tham chiếu departments) |
| 3 | dayOfWeek | INT | Thứ trong tuần (0: Chủ nhật, 1: Thứ hai, ..., 6: Thứ bảy) |
| 4 | openTime | TIME | Giờ mở cửa phục vụ |
| 5 | closeTime | TIME | Giờ đóng cửa kết thúc |
| 6 | isClosed | BIT | Đóng cửa cả ngày (1: Đóng cửa, 0: Mở cửa bình thường) |

#### Bảng 3.30. Bảng cấu hình hệ thống (systemSettings)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | key | NVARCHAR(100) | Khóa tham số cấu hình hệ thống (khóa chính) |
| 2 | value | NVARCHAR(255) | Giá trị thiết lập |
| 3 | description | NVARCHAR(500) | Giải thích ý nghĩa và công dụng cấu hình |
| 4 | updatedAt | DATETIME2 | Thời điểm cập nhật cấu hình gần nhất |

#### Bảng 3.31. Bảng thông báo người dùng (notifications)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã thông báo (khóa chính) |
| 2 | userId | INT | Mã người nhận thông báo (khóa ngoại tham chiếu users) |
| 3 | title | NVARCHAR(255) | Tiêu đề thông báo |
| 4 | content | NVARCHAR(MAX) | Nội dung thông báo chi tiết |
| 5 | type | NVARCHAR(50) | Phân loại (Duyệt đơn, Nhắc nhở, Cảnh báo vi phạm) |
| 6 | is_read | BIT | Trạng thái đã đọc (1: Đã đọc, 0: Chưa xem) |
| 7 | sent_at | DATETIME2 | Thời điểm gửi thông báo |
| 8 | read_at | DATETIME2 | Thời điểm người dùng xem thông báo |

#### Bảng 3.32. Bảng hội thoại hỗ trợ trực tuyến (chatConversations)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã cuộc trò chuyện (khóa chính) |
| 2 | userId | INT | Mã người dùng cần hỗ trợ (khóa ngoại tham chiếu users) |
| 3 | startTime | DATETIME2 | Thời điểm bắt đầu phiên hỗ trợ |
| 4 | endTime | DATETIME2 | Thời điểm kết thúc phiên hỗ trợ |
| 5 | status | NVARCHAR(50) | Trạng thái hội thoại (Đang mở, Đã đóng) |

#### Bảng 3.33. Bảng tin nhắn hỗ trợ (chatMessages)

| STT | Thuộc tính | Kiểu dữ liệu | Mô tả |
|---|---|---|---|
| 1 | id | INT | Mã tin nhắn (khóa chính) |
| 2 | conversationId | INT | Mã cuộc hội thoại (khóa ngoại tham chiếu chatConversations) |
| 3 | senderId | INT | Mã người gửi tin nhắn (khóa ngoại tham chiếu users) |
| 4 | content | NVARCHAR(MAX) | Nội dung tin nhắn trao đổi |
| 5 | sent_at | DATETIME2 | Thời điểm gửi tin nhắn |
| 6 | is_read | BIT | Trạng thái xem tin nhắn (1: Đã xem, 0: Chưa xem) |

---

## 3.4 THIẾT KẾ API (RESTFUL API SPECIFICATION)

### 3.4.1 Chuẩn thiết kế và quy ước giao tiếp API
Hệ thống HUIT-RoMan tuân thủ nghiêm ngặt các nguyên tắc thiết kế **RESTful API**:
- **Đường dẫn chuẩn (Base URL)**: `http://<SERVER_IP>:5056/api`
- **Định dạng dữ liệu**: Toàn bộ Body của Request và Response sử dụng chuẩn `application/json; charset=utf-8` (ngoại trừ các endpoint tải tệp đính kèm sử dụng `multipart/form-data`).
- **Xác thực bảo mật**: Client truyền JWT qua HTTP Header: `Authorization: Bearer <token>`.
- **Mã phản hồi chuẩn HTTP (Status Codes)**:
  - `200 OK`: Truy vấn hoặc xử lý thành công trả về kết quả.
  - `201 Created`: Tạo mới thành công thực thể (kèm URL tài nguyên mới).
  - `204 No Content`: Cập nhật hoặc xóa thành công không cần nội dung trả về.
  - `400 Bad Request`: Dữ liệu đầu vào vi phạm quy tắc kiểm thực (Validation Errors).
  - `401 Unauthorized`: Người dùng chưa đăng nhập hoặc Token hết hạn.
  - `403 Forbidden`: Người dùng không có quyền truy cập chức năng này (sai vai trò).
  - `409 Conflict`: Xảy ra xung đột tài nguyên (trùng lịch đặt phòng, trùng mã duy nhất).

### 3.4.2 Danh sách các API chính của hệ thống

| Nhóm nghiệp vụ | Phương thức | Endpoint | Phân quyền | Mô tả chức năng |
|---|---|---|---|---|
| **1. Xác thực** | `POST` | `/api/auth/login` | Anonymous | Đăng nhập tài khoản, trả về JWT Token và Profile |
| | `GET` | `/api/auth/profile` | Authorized | Lấy thông tin tài khoản hiện hành |
| | `POST` | `/api/auth/change-password` | Authorized | Đổi mật khẩu cá nhân |
| **2. Đặt phòng** | `GET` | `/api/bookings` | Admin, Staff | Danh sách tất cả đơn đặt phòng (phân trang, lọc) |
| | `GET` | `/api/bookings/my` | Authorized | Danh sách đơn đặt phòng của chính người dùng |
| | `POST` | `/api/bookings` | Authorized | Tạo mới đơn đặt phòng (kèm Header `Idempotency-Key`) |
| | `GET` | `/api/bookings/{id}` | Authorized | Lấy chi tiết thông tin đơn đặt phòng và các ca |
| | `POST` | `/api/bookings/{id}/approve` | Admin, Staff | Phê duyệt đơn đặt phòng (duyệt toàn bộ / một phần) |
| | `POST` | `/api/bookings/{id}/reject` | Admin, Staff | Từ chối đơn đặt phòng kèm lý do |
| | `DELETE`| `/api/bookings/{id}` | Authorized | Hủy đơn đặt phòng (nếu chưa diễn ra) |
| **3. Phiên sử dụng**| `GET` | `/api/usagesessions` | Admin, Staff | Danh sách phiên sử dụng theo ngày/phòng |
| | `POST` | `/api/usagesessions/checkin-otp/send`| Authorized | Yêu cầu sinh và gửi mã OTP 6 số qua Email |
| | `POST` | `/api/usagesessions/checkin-otp/verify`| Authorized | Xác thực mã OTP điểm danh và mở phòng |
| | `POST` | `/api/usagesessions/{id}/checkout` | Admin, Staff | Hoàn tất phiên, kiểm tra phòng và chấm điểm 3 tiêu chí |
| | `POST` | `/api/usagesessions/{id}/extend` | Authorized | Yêu cầu gia hạn thêm thời gian sử dụng phòng |
| **4. Phòng học** | `GET` | `/api/rooms` | Anonymous | Lấy danh mục phòng (kèm bộ lọc sức chứa, loại phòng) |
| | `GET` | `/api/rooms/availability` | Authorized | Kiểm tra phòng trống theo khoảng thời gian thực tế |
| | `POST` | `/api/rooms` | Admin | Thêm mới phòng học |
| | `PUT` | `/api/rooms/{id}` | Admin | Cập nhật thông tin phòng học |
| | `DELETE`| `/api/rooms/{id}` | Admin | Xóa mềm phòng học |
| **5. Vi phạm** | `GET` | `/api/violations` | Admin, Staff | Danh sách biên bản vi phạm quy định |
| | `POST` | `/api/violations` | Admin, Staff | Lập biên bản vi phạm mới đối với người dùng |
| | `POST` | `/api/violations/{id}/evidence` | Admin, Staff | Tải tệp hình ảnh/video bằng chứng lên MinIO |
| **6. Sự cố kỹ thuật**| `GET` | `/api/incidentreports`| Admin, Staff | Danh sách sự cố trang thiết bị phòng |
| | `POST` | `/api/incidentreports`| Authorized | Khai báo sự cố phát sinh tại phòng |
| | `POST` | `/api/incidentreports/{id}/resolve`| Admin, Staff | Xử lý sự cố 1 chạm: khôi phục phòng về 'Trống' |
| **7. Ca trực** | `GET` | `/api/shifts` | Admin, Staff | Lịch phân công ca trực của thủ thư |
| | `POST` | `/api/shifts/{id}/log` | Staff | Ghi nhận nhật ký bàn giao ca trực |

### 3.4.3 Cấu trúc dữ liệu yêu cầu và phản hồi mẫu (Data Contracts)

#### 1. Yêu cầu tạo mới đơn đặt phòng (`POST /api/bookings`)
*Header:*
```http
Authorization: Bearer <jwt-token>
Idempotency-Key: c9b21f8a-45f8-4e8c-8f92-b485d9cf231a
Content-Type: application/json
```
*Request Body:*
```json
{
  "activityName": "Học nhóm môn Kiến trúc Phần mềm",
  "purpose": "Thảo luận bài tập lớn và vẽ sơ đồ kiến trúc hệ thống",
  "guestCount": 6,
  "details": [
    {
      "roomId": 12,
      "startAt": "2026-11-15T08:00:00Z",
      "endAt": "2026-11-15T11:00:00Z",
      "periodId": null,
      "guestCount": 6
    }
  ]
}
```
*Response Body (201 Created):*
```json
{
  "success": true,
  "data": {
    "bookingId": 1045,
    "status": "Chờ duyệt",
    "requestedAt": "2026-11-09T03:15:20Z",
    "activityName": "Học nhóm môn Kiến trúc Phần mềm",
    "guestCount": 6,
    "roomDetails": [
      {
        "detailId": 1520,
        "roomCode": "LIB-203",
        "roomName": "Phòng học nhóm 203",
        "startAt": "2026-11-15T08:00:00Z",
        "endAt": "2026-11-15T11:00:00Z",
        "status": "Chờ duyệt"
      }
    ]
  },
  "message": "Đơn đặt phòng đã được tạo thành công và đang chờ xét duyệt."
}
```

#### 2. Xác thực OTP điểm danh nhận phòng (`POST /api/usagesessions/checkin-otp/verify`)
*Request Body:*
```json
{
  "bookingDetailId": 1520,
  "otpCode": "849201",
  "actualGuestCount": 6
}
```
*Response Body (200 OK):*
```json
{
  "success": true,
  "data": {
    "sessionId": 892,
    "confirmationCode": "SES-849201",
    "roomCode": "LIB-203",
    "actualCheckIn": "2026-11-15T07:55:12Z",
    "status": "Đang sử dụng"
  },
  "message": "Điểm danh nhận phòng thành công. Chúc bạn có buổi học hiệu quả!"
}
```

#### 3. Bàn giao trả phòng và chấm điểm 3 tiêu chí (`POST /api/usagesessions/892/checkout`)
*Request Body:*
```json
{
  "cleanlinessScore": 5,
  "equipmentScore": 5,
  "facilityScore": 4,
  "checkoutNotes": "Phòng vệ sinh sạch sẽ, thiết bị hoạt động bình thường, bàn ghế kê ngay ngắn."
}
```
*Response Body (200 OK):*
```json
{
  "success": true,
  "data": {
    "sessionId": 892,
    "status": "Hoàn thành",
    "actualCheckOut": "2026-11-15T11:02:15Z",
    "roomStatus": "Trống"
  },
  "message": "Đã hoàn tất thủ tục bàn giao và trả phòng."
}
```

---

## 3.5 THIẾT KẾ GIAO DIỆN HỆ THỐNG (USER INTERFACE DESIGN)

### 3.5.1 Nguyên lý tổ chức giao diện theo vai trò và nền tảng

Giao diện hệ thống HUIT-RoMan được thiết kế theo nguyên tắc phân định tường minh giữa **vai trò người dùng** và **nền tảng công nghệ** nhằm tối ưu hóa hiệu suất và trải nghiệm tác vụ:

1. **Ứng dụng Web (Web Application - React/Desktop)**:
   - **Đối tượng sử dụng**: Cán bộ Quản trị viên (Admin) và Nhân viên Thủ thư (Staff).
   - **Mục tiêu thiết kế**: Tối ưu cho không gian hiển thị rộng trên màn hình máy tính; tập trung vào các nghiệp vụ xử lý dữ liệu quy mô lớn, bảng biểu đối soát, giám sát đa màn hình, kiểm soát an ninh và ra quyết định quản trị.
   - **Các nhóm màn hình chính**:
     - *Bảng điều khiển quản trị (Dashboard & KPIs)*.
     - *Quản lý danh mục phòng học và trang thiết bị*.
     - *Phê duyệt đơn đăng ký mượn phòng (tự động đối soát xung đột lịch)*.
     - *Theo dõi và giám sát sử dụng phòng thời gian thực (nghiệm thu 3 tiêu chí, xử lý sự cố 1 chạm, lập biên bản vi phạm)*.
     - *Báo cáo thống kê chuyên sâu và xuất dữ liệu*.

2. **Ứng dụng Di động (Mobile Application - Flutter/Mobile)**:
   - **Đối tượng sử dụng**: Sinh viên và Cán bộ Giảng viên (Độc giả thư viện).
   - **Mục tiêu thiết kế**: Tối ưu cho thao tác chạm lướt nhanh bằng một tay trên điện thoại di động; giao diện trực quan, tinh gọn, thời gian phản hồi tức thời.
   - **Các nhóm màn hình chính**:
     - *Tra cứu phòng học và tình trạng trống theo sơ đồ thời gian thực*.
     - *Đăng ký mượn phòng học nhanh chóng*.
     - *Theo dõi trạng thái đơn và điều khiển phiên sử dụng (điểm danh OTP, đếm ngược giờ, gia hạn, trả phòng và đánh giá)*.
     - *Tiếp nhận thông báo đẩy tức thời (Push Notifications)*.
     - *Hồ sơ cá nhân và Thẻ thư viện điện tử tích hợp mã QR định danh*.

---

### 3.5.2 Thiết kế các màn hình chức năng Ứng dụng Web (Quản trị & Vận hành)

#### 1. Màn hình Bảng điều khiển quản trị (Admin Dashboard)
- **Bố cục & Thông tin**:
  - Hàng thẻ số liệu thống kê nhanh (KPI Cards): Tổng số phòng đang hoạt động, tỷ lệ lấp đầy phòng hôm nay, số đơn đặt phòng đang chờ duyệt, số phòng đang bảo trì kỹ thuật.
  - Khung cảnh báo nóng: Danh sách các phòng sắp hết giờ sử dụng, các ca quá giờ chưa trả phòng (Overdue Sessions).
  - Lối tắt tác vụ nhanh: Nút mở nhanh ca trực, duyệt nhanh đơn khẩn cấp.

#### 2. Màn hình Quản lý Phòng học & Trang thiết bị
- **Bố cục & Thông tin**:
  - Bảng danh mục phòng học kèm bộ lọc theo Dãy nhà, Tầng lầu, Loại phòng (Học nhóm, Hội thảo mini, Media) và Trạng thái (Trống, Đang sử dụng, Bảo trì).
  - Biểu mẫu chi tiết phòng: Cập nhật thông số sức chứa tối thiểu/tối đa, thiết lập quy định mượn gắn với từng loại phòng.
  - Phân hệ quản lý trang thiết bị: Danh mục máy chiếu, điều hòa, màn hình TV, micro lắp đặt trong từng phòng; quản lý nhật ký bảo trì thiết bị hư hỏng.

#### 3. Màn hình Phê duyệt Đăng ký mượn phòng
- **Bố cục & Thông tin**:
  - Danh sách đơn đặt phòng được nhóm khoa học theo mức độ ưu tiên và thời gian gửi.
  - Mỗi đơn hiển thị đầy đủ: Họ tên người đặt, MSSV/MSCB, Khoa/Đơn vị, Khung giờ sử dụng, Số lượng người và Mục đích mượn.
  - Cơ chế đối soát xung đột lịch tự động: Hệ thống tự động kiểm tra với chỉ mục GiST Range; nếu phát hiện trùng lịch hoặc vi phạm điều kiện, đơn sẽ được đánh dấu viền đỏ cảnh báo.
  - Cụm nút hành động: *Duyệt ngay (1-Click Approve)* gửi thông báo kèm mã nhận phòng; *Từ chối (Reject)* yêu cầu nhập lý do; *Xem lịch sử duyệt* hiển thị tiến trình xử lý.

#### 4. Màn hình Theo dõi & Giám sát sử dụng phòng (Live Monitor)
- **Bố cục & Thông tin**:
  - Giám sát trực quan trạng thái tất cả các phòng thư viện theo thời gian thực (Realtime Room Matrix).
  - *Nghiệm thu trả phòng*: Đánh giá 3 tiêu chí chuẩn hóa (Vệ sinh 1-5 sao, Thiết bị 1-5 sao, Cơ sở vật chất 1-5 sao).
  - *Xử lý sự cố 1 chạm (1-Click Resolve)*: Khi kỹ thuật viên sửa chữa xong, thủ thư nhấp nút để đóng sự cố và chuyển trạng thái phòng từ "Bảo trì" về "Trống" ngay lập tức.
  - *Lập biên bản vi phạm*: Biểu mẫu ghi nhận hành vi sai phạm, hỗ trợ kéo thả tệp ảnh/video bằng chứng đẩy trực tiếp lên hệ thống lưu trữ MinIO Object Storage.

#### 5. Màn hình Báo cáo & Thống kê (Reports & Analytics)
- **Bố cục & Thông tin**:
  - Biểu đồ cột biểu diễn tần suất mượn phòng theo các khung giờ trong ngày và các ngày trong tuần.
  - Biểu đồ tròn phân tích tỷ lệ sử dụng theo từng loại phòng học và đơn vị khoa.
  - Báo cáo số liệu vi phạm nội quy, tỷ lệ vắng mặt không hủy đơn (No-show).
  - Bộ công cụ trích xuất dữ liệu: Xuất báo cáo tổng hợp ra định dạng Excel (.xlsx) và PDF phục vụ công tác thanh tra.

---

### 3.5.3 Thiết kế các màn hình chức năng Ứng dụng Mobile (Sinh viên & Giảng viên)

#### 1. Màn hình Tra cứu phòng học thời gian thực
- **Bố cục & Thông tin**:
  - Thanh tìm kiếm và bộ lọc nhanh: Lọc theo Tầng lầu, Sức chứa phòng (nhóm 3-5 người, nhóm 6-10 người, hội trường nhỏ) và chọn Ngày cần mượn.
  - Lưới thời gian trực quan (Mobile Timeline): Hiển thị trạng thái các khung ca tiết trong ngày bằng mã màu trực quan (Xanh lá: Còn trống; Đỏ: Đã có lịch; Vàng: Đang chờ duyệt; Xám: Đang bảo trì).

#### 2. Màn hình Đăng ký mượn phòng học
- **Bố cục & Thông tin**:
  - Thiết kế dạng Bottom Sheet trượt mượt mà khi người dùng chạm vào khung giờ trống.
  - Biểu mẫu đăng ký: Chọn thời gian bắt đầu/kết thúc (hoặc chọn theo tiết học), nhập số người tham gia dự kiến, ghi rõ mục đích học tập/họp nhóm.
  - Hệ thống tự động kiểm tra điều kiện mượn (số người tối thiểu của phòng) trước khi cho phép bấm nút "Gửi yêu cầu đặt phòng".

#### 3. Màn hình Theo dõi trạng thái & Điều khiển phiên sử dụng
- **Bố cục & Thông tin**:
  - Tab quản lý danh sách đơn: "Chờ duyệt", "Đã duyệt", "Đang sử dụng", "Lịch sử".
  - *Điểm danh nhận phòng bằng OTP*: Khi đến giờ hẹn, sinh viên chạm nút "Nhận phòng", hệ thống gửi OTP 6 số qua Email trường, người dùng nhập vào giao diện để kích hoạt mở phiên sử dụng.
  - *Giao diện phiên đang diễn ra*: Hiển thị đồng hồ đếm ngược thời gian còn lại, tích hợp nút "Xin gia hạn thêm giờ" và nút "Báo hỏng thiết bị".
  - *Đánh giá phòng*: Sau khi hoàn tất trả phòng, giao diện tự động hiển thị hộp thoại chấm điểm độ hài lòng (1 đến 5 sao) và gửi góp ý.

#### 4. Màn hình Tiếp nhận thông báo đẩy (Push Notifications)
- **Bố cục & Thông tin**:
  - Danh sách thông báo được phân loại rõ ràng: Thông báo kết quả duyệt đơn (Chấp thuận / Từ chối kèm lý do), Thông báo nhắc nhở chuẩn bị nhận phòng trước 15 phút, Cảnh báo nhắc nhở nội quy (giữ trật tự, vệ sinh).
  - Chạm trực tiếp vào thông báo sẽ mở ngay ca đặt phòng hoặc phiên sử dụng tương ứng.

#### 5. Màn hình Cá nhân & Thẻ sinh viên điện tử (Digital ID Card)
- **Bố cục & Thông tin**:
  - Hiển thị Thẻ thư viện điện tử chứa Mã QR định danh (MSSV/MSCB) phục vụ việc quét mã xác thực nhanh tại quầy thư viện.
  - Tra cứu lịch sử vi phạm nội quy và trạng thái chế tài (nếu có).
  - Kênh chat hỗ trợ trực tuyến kết nối trực tiếp với nhân viên thủ thư trực ca.
  - Đổi mật khẩu tài khoản và bật xác thực sinh trắc học (Vân tay / FaceID).

---

### 3.5.4 Sơ đồ điều hướng giao diện Web và Mobile (Thiết kế chiều dọc tinh gọn)

Để đảm bảo tài liệu khóa luận hiển thị vừa vặn trên khổ giấy A4 và **hoàn toàn không bị kéo dài hoặc tràn lề theo chiều ngang**, các sơ đồ điều hướng được thiết kế tinh gọn theo cấu trúc cây dọc (Vertical Flow):

#### 1. Sơ đồ điều hướng giao diện Web (Quản trị & Vận hành Thư viện)

```mermaid
flowchart TD
    W_LOGIN["Đăng nhập Web Quản trị<br/>(Thủ thư / Quản trị viên)"]
    W_LOGIN --> W_MAIN["BẢNG ĐIỀU KHIỂN TRUNG TÂM (DASHBOARD)"]

    subgraph WEB_MODULES ["Các Phân hệ Nghiệp vụ Web"]
        direction TB
        M1["1. Quản lý Phòng & Loại phòng<br/>• Danh mục phòng, tầng, sức chứa, trạng thái"]
        M2["2. Quản lý Trang thiết bị<br/>• Phân bổ thiết bị trong phòng, lịch sử bảo trì"]
        M3["3. Phê duyệt Đăng ký mượn phòng<br/>• Đối soát xung đột lịch, Duyệt / Từ chối đơn"]
        M4["4. Theo dõi & Giám sát sử dụng<br/>• Phiên thực tế, nghiệm thu 3 tiêu chí, sự cố, vi phạm"]
        M5["5. Thống kê & Báo cáo chuyên sâu<br/>• Tần suất mượn, tỷ lệ sử dụng, xuất file Excel"]

        M1 --> M2 --> M3 --> M4 --> M5
    end

    W_MAIN --> M1
```

*Hình 3.x: Sơ đồ điều hướng giao diện Web Quản trị (Dạng cây dọc tinh gọn)*

---

#### 2. Sơ đồ điều hướng giao diện Mobile (Sinh viên & Giảng viên)

```mermaid
flowchart TD
    M_LOGIN["Đăng nhập Mobile App<br/>(Sinh viên / Giảng viên)"]
    M_LOGIN --> M_MAIN["GIAO DIỆN CHÍNH (MOBILE APP)"]

    subgraph MOB_MODULES ["Các Chức năng Độc giả trên Mobile"]
        direction TB
        F1["1. Tra cứu phòng học<br/>• Sơ đồ trực quan, bộ lọc tầng lầu & sức chứa"]
        F2["2. Đăng ký mượn phòng<br/>• Chọn khung ca giờ, số khách & gửi đơn đặt"]
        F3["3. Theo dõi trạng thái & Phiên dùng<br/>• Điểm danh OTP, đồng hồ đếm ngược, gia hạn & trả phòng"]
        F4["4. Tiếp nhận thông báo đẩy<br/>• Kết quả duyệt đơn, nhắc giờ nhận phòng trước 15p"]
        F5["5. Cá nhân & Thẻ SV điện tử<br/>• Mã QR thẻ thư viện, chat thủ thư & đổi mật khẩu"]

        F1 --> F2 --> F3 --> F4 --> F5
    end

    M_MAIN --> F1
```

*Hình 3.y: Sơ đồ điều hướng giao diện Mobile Sinh viên & Giảng viên (Dạng cây dọc tinh gọn)*

---

## KẾT LUẬN CHƯƠNG 3

Chương 3 đã hoàn thành toàn diện việc nghiên cứu và thiết kế chi tiết hệ thống Quản lý và Đặt phòng Thư viện HUIT (**HUIT-RoMan**), bám sát yêu cầu thực tiễn và chuẩn mực công nghệ:
1. **Kiến trúc hệ thống**: Thiết lập mô hình Clean Architecture / N-Tier Modular Monolith vững chắc, phân định rõ ràng giữa tầng Client (React 18 và Flutter), tầng Ứng dụng Backend (.NET 8 Web API, SignalR, Hosted Background Services) và tầng Lưu trữ hạ tầng (PostgreSQL 16, MinIO S3).
2. **Thiết kế hướng đối tượng**: Hoàn thiện các sơ đồ lớp mức phân tích (BCE) và mức thiết kế với đầy đủ thuộc tính, phương thức, các lớp cơ sở chuẩn mực và quan hệ kế thừa/liên kết chặt chẽ.
3. **Thiết kế cơ sở dữ liệu**: Xây dựng cấu trúc CSDL PostgreSQL chuẩn hóa với 28 bảng nghiệp vụ và 3 bảng bảo mật tài khoản. Đã loại bỏ các bảng Identity dư thừa, thiết lập chỉ mục GiST Range Exclusion Constraint độc đáo giúp triệt tiêu hoàn toàn lỗi đặt trùng phòng ở cấp độ vật lý, cùng từ điển dữ liệu chi tiết cho toàn bộ các bảng nòng cốt.
4. **Thiết kế API & Giao tiếp**: Đặc tả danh mục các endpoints RESTful API an toàn với JWT Bearer Token, kiểm soát chặt chẽ mã trạng thái HTTP, cơ chế Idempotency chống gửi trùng đơn và các hợp đồng dữ liệu mẫu JSON.
5. **Thiết kế giao diện**: Xây dựng bố cục UI/UX tối ưu cho 6 màn hình chức năng trọng tâm, mang lại trải nghiệm tiện lợi cho độc giả sinh viên và nâng cao hiệu suất làm việc cho cán bộ quản lý thư viện.

Các kết quả thiết kế chi tiết này đóng vai trò là kim chỉ nam vững chắc để tiến hành hiện thực hóa mã nguồn (Chương 4) và thực hiện kiểm thử, đóng gói triển khai thực tế trên môi trường máy chủ trường đại học (Chương 5).

