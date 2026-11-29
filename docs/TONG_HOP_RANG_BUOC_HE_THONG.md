# TỔNG HỢP TOÀN BỘ RÀNG BUỘC HỆ THỐNG HUIT-RoMan
### Hệ Thống Quản Lý Đặt Phòng Học & Không Gian Dùng Chung — Trường ĐH Công Thương TP.HCM (HUIT)

---

## 1. TỔNG QUAN KIẾN TRÚC RÀNG BUỘC ĐA TẦNG

Hệ thống **HUIT-RoMan** áp dụng kiến trúc **Bảo vệ toàn vẹn dữ liệu 3 lớp (3-Tier Constraint Architecture)** nhằm bảo đảm tính toàn vẹn dữ liệu, chống xung đột tài nguyên, ngăn chặn race-condition và bảo vệ hệ thống trước các thao tác bất thường:

```mermaid
flowchart TD
    subgraph Layer1["LỚP 1: FRONTEND VALIDATION (React / TypeScript)"]
        UI1["Chặn ngày quá khứ (min = today)"]
        UI2["Ràng buộc Sức chứa (1 <= GuestCount <= Room.Capacity)"]
        UI3["Ràng buộc Tiết học (StartPeriod <= EndPeriod)"]
        UI4["Ràng buộc Tệp đính kèm (Ảnh .jpg/.png, Văn bản .pdf/.docx)"]
    end

    subgraph Layer2["LỚP 2: BACKEND APPLICATION LOGIC (.NET 8 & EF Core)"]
        BE1["Bộ 13 Luật Nghiệp vụ Đặt phòng (R01 -> R13)"]
        BE2["Global Query Filter: Tự động ẩn bản ghi IsDeleted = TRUE"]
        BE3["Chống gửi lặp đơn qua X-Idempotency-Key"]
        BE4["Tự động đồng bộ số ngày cấm mượn phòng theo mức độ vi phạm"]
        BE5["Phân quyền theo Role và Phạm vi Đơn vị (Department Scope)"]
    end

    subgraph Layer3["LỚP 3: DATABASE CONSTRAINTS (PostgreSQL)"]
        DB1["GiST Range Exclusion Constraint (EX_BookingDetails_Room_NoOverlap)"]
        DB2["Filtered Unique Indexes (RoomCode, ConfirmationCode, WorkingHours...)"]
        DB3["Check Constraints (CK_Rooms_Capacity, CK_Status, CK_Time_Range...)"]
        DB4["Foreign Key Constraints ON DELETE RESTRICT (Chống xóa dây chuyền)"]
        DB5["PostgreSQL Functions & Procedures (fn_check_booking_conflict...)"]
    end

    Layer1 -->|Gửi Request| Layer2
    Layer2 -->|Giao dịch CSDL| Layer3
```

---

## 2. MA TRẬN ĐỐI CHIẾU RÀNG BUỘC (TOÀN HỆ THỐNG)

| STT | Nghiệp vụ / Đối tượng | Tên / Định danh ràng buộc | Vị trí (Code / CSDL) | Chi tiết cách thức thực thi |
| :---: | :--- | :--- | :---: | :--- |
| **1** | **Chống trùng lịch phòng** | `EX_BookingDetails_Room_NoOverlap` | **Cả hai** *(CSDL + Code)* | **CSDL:** PostgreSQL GiST Exclusion `[RoomId =, tstzrange(StartAt, EndAt) &&]`.<br>**Code:** `fn_check_booking_conflict` & kiểm tra LINQ trong `BookingService`. |
| **2** | **Mã phòng duy nhất** | `IX_Rooms_RoomCode` | **Cả hai** *(CSDL + Code)* | **CSDL:** Filtered Unique Index (`IsDeleted = FALSE`).<br>**Code:** Kiểm tra trùng mã trong `RoomService.CreateAsync` & `UpdateAsync`. |
| **3** | **Phiên nhận phòng duy nhất** | `IX_UsageSessions_BookingDetailId` | **CSDL** | **CSDL:** Filtered Unique Index (`IsDeleted = FALSE`). Mỗi chi tiết đặt phòng chỉ có duy nhất 1 phiên nhận phòng. |
| **4** | **Mã nhận phòng duy nhất** | `IX_UsageSessions_ConfirmationCode` | **CSDL** | **CSDL:** Filtered Unique Index (`IsDeleted = FALSE`). Mã QR/Code check-in không được trùng lặp. |
| **5** | **Chống gửi trùng đơn (Idempotency)** | `IX_Bookings_UserId_IdempotencyKey` | **Cả hai** *(CSDL + Code)* | **CSDL:** Unique Index trên cặp `(UserId, IdempotencyKey)`.<br>**Code:** Đọc header `X-Idempotency-Key` để trả lại kết quả cũ khi mạng lag. |
| **6** | **Giờ làm việc không trùng thứ** | `IX_WorkingHours_DepartmentId_DayOfWeek` | **CSDL** | **CSDL:** Unique Index trên `(DepartmentId, DayOfWeek)` có điều kiện `IsDeleted = FALSE`. |
| **7** | **Quan hệ 1-1 Người dùng - Nhân viên** | `IX_Employees_UserId` | **CSDL** | **CSDL:** Unique Index trên `Employees(UserId)` kết hợp Foreign Key 1-1. |
| **8** | **Tài khoản / Mã thẻ duy nhất** | `UserNameIndex`, `EmailIndex` | **Cả hai** *(CSDL + Code)* | **CSDL:** Unique Index trên `AspNetUsers(NormalizedUserName)`.<br>**Code:** `AuthService`/`UserService` kiểm tra MSSV/MSGV khi tạo/import. |
| **9** | **Thiết bị gắn vào phòng** | `PK_RoomEquipments` | **CSDL** | **CSDL:** Khóa chính kết hợp 2 cột `(RoomId, EquipmentId)`. |
| **10** | **Điều kiện loại phòng** | `PK_RoomTypeConditions` | **CSDL** | **CSDL:** Khóa chính kết hợp 2 cột `(RoomTypeId, UsageConditionId)`. |
| **11** | **Phân ca trực nhân viên** | `PK_EmployeeShift` | **CSDL** | **CSDL:** Khóa chính kết hợp 2 cột `(EmployeesId, ShiftsId)`. |
| **12** | **Sức chứa phòng dương** | `CK_Rooms_Capacity_Positive` | **Cả hai** *(CSDL + Code)* | **CSDL:** `CHECK ("Capacity" > 0)`.<br>**Frontend:** input `min="1"`. |
| **13** | **Trạng thái phòng hợp lệ** | `CK_Rooms_Status` | **CSDL** | **CSDL:** `CHECK ("Status" IN ('Trống', 'Đang sử dụng', 'Bảo trì'))`. |
| **14** | **Sức chứa mặc định loại phòng** | `CK_RoomTypes_DefaultCapacity_Positive` | **CSDL** | **CSDL:** `CHECK ("DefaultCapacity" > 0)`. |
| **15** | **Thời gian tiết học hợp lệ** | `CK_Periods_Time_Range` | **CSDL** | **CSDL:** `CHECK ("EndTime" > "StartTime")`. |
| **16** | **Số lượng khách dự kiến** | `CK_Bookings_GuestCount_Positive` | **Cả hai** *(CSDL + Code)* | **CSDL:** `CHECK ("GuestCount" > 0)`.<br>**Code:** Kiểm tra `request.GuestCount > 0`. |
| **17** | **Trạng thái đơn đặt phòng** | `CK_Bookings_Status` | **CSDL** | **CSDL:** `CHECK ("Status" IN ('Chờ duyệt', 'Đã duyệt', 'Duyệt một phần', 'Chờ duyệt cấp 2', 'Từ chối', 'Đã hủy', 'Đang sử dụng', 'Hoàn thành'))`. |
| **18** | **Kiểm toán duyệt đơn (Audit)** | `CK_Bookings_Approval_Audit` | **CSDL** | **CSDL:** Bắt buộc có thông tin người duyệt/chế độ duyệt và ngày duyệt khi đơn ở trạng thái đã được xử lý. |
| **19** | **Khoảng thời gian mượn phòng** | `CK_BookingDetails_Time_Range` | **Cả hai** *(CSDL + Code)* | **CSDL:** `CHECK ("EndAt" > "StartAt")`.<br>**Code:** Bắt lỗi mã `R10_THOI_GIAN_KHONG_HOP_LE`. |
| **20** | **Kiểm toán duyệt chi tiết đơn** | `CK_BookingDetails_Approval_Audit` | **CSDL** | **CSDL:** Kiểm soát tính nhất quán giữa `ApprovalMode`, `ApprovedByUserId` và `ApprovedAt`. |
| **21** | **Chủ thể phê duyệt** | `CK_ApprovalHistories_Actor` | **CSDL** | **CSDL:** `CHECK ("ActorUserId" IS NOT NULL OR "EmployeeId" IS NOT NULL OR "ApprovalMode" = 'AUTO')`. |
| **22** | **Chế độ phê duyệt** | `CK_ApprovalHistories_Mode` | **CSDL** | **CSDL:** `CHECK ("ApprovalMode" IS NULL OR "ApprovalMode" IN ('MANUAL', 'AUTO'))`. |
| **23** | **Thời gian trả phòng thực tế** | `CK_UsageSessions_Checkout_After_Checkin`| **CSDL** | **CSDL:** `CHECK ("ActualCheckOut" IS NULL OR "ActualCheckOut" >= "ActualCheckIn")`. |
| **24** | **Trạng thái phiên nhận phòng** | `CK_UsageSessions_Status` | **CSDL** | **CSDL:** `CHECK ("Status" IN ('Chờ nhận phòng', 'Đang sử dụng', 'Hoàn thành', 'Đã hủy'))`. |
| **25** | **Thời gian gia hạn hợp lệ** | `CK_BookingExtensions_Time_Range` | **CSDL** | **CSDL:** `CHECK ("NewEndAt" > "PreviousEndAt")`. |
| **26** | **Trạng thái gia hạn** | `CK_BookingExtensions_Status` | **CSDL** | **CSDL:** `CHECK ("Status" IN ('Đã áp dụng'))`. |
| **27** | **Thứ trong tuần hợp lệ** | `CK_WorkingHours_DayOfWeek` | **CSDL** | **CSDL:** `CHECK ("DayOfWeek" BETWEEN 0 AND 6)`. |
| **28** | **Giờ đóng/mở cửa làm việc** | `CK_WorkingHours_Time_Range` | **CSDL** | **CSDL:** `CHECK ("IsClosed" = TRUE OR "CloseTime" > "OpenTime")`. |
| **29** | **Chặn xóa dây chuyền (No Cascade)** | `FK_* (ON DELETE RESTRICT)` | **CSDL** | **CSDL:** Toàn bộ 30+ khóa ngoại đều đặt `DeleteBehavior.Restrict`. |
| **30** | **Bộ lọc xóa mềm (Soft Delete)** | `HasQueryFilter(e => !e.IsDeleted)` | **Code Backend** | **Code:** EF Core tự động chèn `"IsDeleted" = FALSE` vào mọi câu lệnh truy vấn của các entity kế thừa `ISoftDelete`. |
| **31** | **Quy tắc Nghiệp vụ R01 -> R13** | `BookingReasonCodes.cs` | **Code Backend** | **Code:** Kiểm tra hạn mức, giờ thư viện, sức chứa, vai trò phòng, kỷ luật cấm mượn. |
| **32** | **Kỷ luật cấm mượn phòng** | `UserRestrictions` | **Code Backend** | **Code:** Tự động đối chiếu số ngày cấm từ mô tả (30 ngày/14 ngày/7 ngày) và chặn mượn phòng. |

---

## 3. CHI TIẾT CÁC RÀNG BUỘC Ở TẦNG CƠ SỞ DỮ LIỆU (PostgreSQL)

### 3.1. Ràng buộc Loại trừ Chống trùng lịch (Exclusion Constraint)
Đây là tính năng cao cấp của PostgreSQL sử dụng extension `btree_gist`:
```sql
ALTER TABLE "BookingDetails"
ADD CONSTRAINT "EX_BookingDetails_Room_NoOverlap"
EXCLUDE USING gist (
    "RoomId" WITH =,
    tstzrange("StartAt", "EndAt", '[)') WITH &&
)
WHERE ("IsDeleted" = FALSE AND "Status" NOT IN ('Từ chối', 'Đã hủy'));
```
- **Nguyên lý hoạt động:** Toán tử `&&` kiểm tra sự giao nhau giữa 2 dải thời gian nửa mở `[StartAt, EndAt)`. Nếu hai bản ghi có cùng `RoomId` và dải thời gian giao nhau, CSDL sẽ ném lỗi ngay lập tức mà không phụ thuộc vào code ứng dụng.
- **Phạm vi áp dụng:** Chỉ áp dụng cho các chi tiết đặt phòng còn hiệu lực (`IsDeleted = FALSE` và trạng thái khác `'Từ chối'`, `'Đã hủy'`).

### 3.2. Toàn bộ Check Constraints (Kiểm tra miền giá trị)
```sql
-- 1. Bảng Rooms
ALTER TABLE "Rooms" ADD CONSTRAINT "CK_Rooms_Capacity_Positive" CHECK ("Capacity" > 0);
ALTER TABLE "Rooms" ADD CONSTRAINT "CK_Rooms_Status" CHECK ("Status" IN ('Trống', 'Đang sử dụng', 'Bảo trì'));

-- 2. Bảng RoomTypes
ALTER TABLE "RoomTypes" ADD CONSTRAINT "CK_RoomTypes_DefaultCapacity_Positive" CHECK ("DefaultCapacity" > 0);

-- 3. Bảng Periods
ALTER TABLE "Periods" ADD CONSTRAINT "CK_Periods_Time_Range" CHECK ("EndTime" > "StartTime");

-- 4. Bảng Bookings
ALTER TABLE "Bookings" ADD CONSTRAINT "CK_Bookings_GuestCount_Positive" CHECK ("GuestCount" > 0);
ALTER TABLE "Bookings" ADD CONSTRAINT "CK_Bookings_Status" CHECK ("Status" IN ('Chờ duyệt', 'Đã duyệt', 'Duyệt một phần', 'Chờ duyệt cấp 2', 'Từ chối', 'Đã hủy', 'Đang sử dụng', 'Hoàn thành'));
ALTER TABLE "Bookings" ADD CONSTRAINT "CK_Bookings_Approval_Audit" CHECK (
    ("ApprovalMode" IS NULL AND "ApprovedByUserId" IS NULL AND "ApprovedAt" IS NULL) 
    OR ("ApprovalMode" IN ('MANUAL', 'AUTO') AND "ApprovedByUserId" IS NOT NULL AND "ApprovedAt" IS NOT NULL)
);

-- 5. Bảng BookingDetails
ALTER TABLE "BookingDetails" ADD CONSTRAINT "CK_BookingDetails_GuestCount_Positive" CHECK ("GuestCount" > 0);
ALTER TABLE "BookingDetails" ADD CONSTRAINT "CK_BookingDetails_Time_Range" CHECK ("EndAt" > "StartAt");
ALTER TABLE "BookingDetails" ADD CONSTRAINT "CK_BookingDetails_Status" CHECK ("Status" IN ('Chờ duyệt', 'Đã duyệt', 'Chờ duyệt cấp 2', 'Từ chối', 'Đã hủy', 'Đang sử dụng', 'Hoàn thành'));
ALTER TABLE "BookingDetails" ADD CONSTRAINT "CK_BookingDetails_Approval_Audit" CHECK (
    ("ApprovalMode" IS NULL AND "ApprovedByUserId" IS NULL AND "ApprovedAt" IS NULL) 
    OR ("ApprovalMode" IN ('MANUAL', 'AUTO') AND "ApprovedByUserId" IS NOT NULL AND "ApprovedAt" IS NOT NULL)
);

-- 6. Bảng ApprovalHistories
ALTER TABLE "ApprovalHistories" ADD CONSTRAINT "CK_ApprovalHistories_Actor" CHECK ("ActorUserId" IS NOT NULL OR "EmployeeId" IS NOT NULL OR "ApprovalMode" = 'AUTO');
ALTER TABLE "ApprovalHistories" ADD CONSTRAINT "CK_ApprovalHistories_Mode" CHECK ("ApprovalMode" IS NULL OR "ApprovalMode" IN ('MANUAL', 'AUTO'));

-- 7. Bảng UsageSessions
ALTER TABLE "UsageSessions" ADD CONSTRAINT "CK_UsageSessions_ActualGuestCount_Positive" CHECK ("ActualGuestCount" IS NULL OR "ActualGuestCount" > 0);
ALTER TABLE "UsageSessions" ADD CONSTRAINT "CK_UsageSessions_Checkout_After_Checkin" CHECK ("ActualCheckOut" IS NULL OR "ActualCheckIn" IS NULL OR "ActualCheckOut" >= "ActualCheckIn");
ALTER TABLE "UsageSessions" ADD CONSTRAINT "CK_UsageSessions_Status" CHECK ("Status" IN ('Chờ nhận phòng', 'Đang sử dụng', 'Hoàn thành', 'Đã hủy'));

-- 8. Bảng BookingExtensions
ALTER TABLE "BookingExtensions" ADD CONSTRAINT "CK_BookingExtensions_Time_Range" CHECK ("NewEndAt" > "PreviousEndAt");
ALTER TABLE "BookingExtensions" ADD CONSTRAINT "CK_BookingExtensions_Status" CHECK ("Status" IN ('Đã áp dụng'));

-- 9. Bảng WorkingHours
ALTER TABLE "WorkingHours" ADD CONSTRAINT "CK_WorkingHours_DayOfWeek" CHECK ("DayOfWeek" BETWEEN 0 AND 6);
ALTER TABLE "WorkingHours" ADD CONSTRAINT "CK_WorkingHours_Time_Range" CHECK ("IsClosed" = TRUE OR "CloseTime" > "OpenTime");
```

### 3.3. Filtered Unique Indexes (Chỉ mục duy nhất có điều kiện)
```sql
CREATE UNIQUE INDEX "IX_Rooms_RoomCode" ON "Rooms" ("RoomCode") WHERE ("IsDeleted" = FALSE);
CREATE UNIQUE INDEX "IX_UsageSessions_BookingDetailId" ON "UsageSessions" ("BookingDetailId") WHERE ("IsDeleted" = FALSE);
CREATE UNIQUE INDEX "IX_UsageSessions_ConfirmationCode" ON "UsageSessions" ("ConfirmationCode") WHERE ("IsDeleted" = FALSE);
CREATE UNIQUE INDEX "IX_Bookings_UserId_IdempotencyKey" ON "Bookings" ("UserId", "IdempotencyKey") WHERE ("IdempotencyKey" IS NOT NULL);
CREATE UNIQUE INDEX "IX_WorkingHours_DepartmentId_DayOfWeek" ON "WorkingHours" ("DepartmentId", "DayOfWeek") WHERE ("IsDeleted" = FALSE);
CREATE UNIQUE INDEX "IX_Employees_UserId" ON "Employees" ("UserId");
CREATE UNIQUE INDEX "UserNameIndex" ON "AspNetUsers" ("NormalizedUserName");
```

### 3.4. Stored Procedures & Functions trong CSDL
1. `fn_check_booking_conflict(p_room_id, p_start_at, p_end_at, p_exclude_detail_id)`:
   - Trả về `TRUE` nếu có bất kỳ đơn nào đang hoạt động trùng vào khoảng thời gian yêu cầu.
2. `fn_get_room_schedule(p_room_id, p_window_start, p_window_end)`:
   - Trả về bảng danh sách lịch đặt chi tiết của phòng trong khung thời gian tra cứu.
3. `fn_get_available_rooms(p_start_at, p_end_at, p_room_type_id, p_capacity)`:
   - Trả về danh sách phòng trống đủ sức chứa và không vướng lịch.
4. `sp_process_room_checkout(p_usage_session_id, p_actual_checkout, p_staff_note)`:
   - Procedure chạy transaction đóng phiên nhận phòng, cập nhật trạng thái đơn sang 'Hoàn thành' và đưa phòng về trạng thái 'Trống'.

---

## 4. CHI TIẾT CÁC RÀNG BUỘC Ở TẦNG BACKEND (.NET 8)

### 4.1. Bộ 13 Mã Luật Đặt Phòng Cốt Lõi (`BookingReasonCodes.cs`)

Hệ thống mã hóa rõ ràng 13 quy tắc đặt phòng để trả về mã code kèm thông báo lỗi chuẩn hóa cho client:

| Mã Luật | Tên Hằng Số | Nội dung kiểm tra nghiệp vụ | Hành động khi vi phạm |
| :--- | :--- | :--- | :--- |
| **R01** | `ScheduleConflict` (`R01_TRUNG_LICH`) | Phòng đã có đơn khác mượn trong khoảng thời gian này. | Từ chối đơn hoặc Rollback transaction ngay (đối với nhân sự đặt thủ công). |
| **R02** | `QuotaExceeded` (`R02_VUOT_HAN_MUC`) | Sinh viên/người dùng đã đạt số lượng đơn đặt phòng tối đa được phép mượn cùng lúc. | Báo lỗi vượt hạn mức đặt phòng. |
| **R03** | `InvalidStudentWindow` (`R03_QUA_THOI_GIAN`) | Vượt quá khung thời gian được phép đặt trước (Advance Booking Window, VD: chỉ được đặt trước tối đa 7-14 ngày). | Báo lỗi thời gian đặt trước chưa mở. |
| **R04** | `Restricted` (`R04_BI_CAM`) | Người dùng đang chịu án kỷ luật/lệnh cấm mượn phòng trong `UserRestrictions`. | Chặn toàn bộ quyền đặt phòng của tài khoản. |
| **R05** | `Maintenance` (`R05_BAO_TRI`) | Phòng đang trong trạng thái bảo trì thiết bị hoặc cơ sở vật chất. | Chặn đặt phòng và thông báo phòng đang bảo trì. |
| **R06** | `Capacity` (`R06_SUC_CHUA`) | Số người tham gia (`GuestCount`) vượt quá sức chứa tối đa của phòng. | Báo lỗi số người vượt sức chứa quy định. |
| **R07** | `RoleRoomMismatch` (`R07_SAI_VAI_TRO_PHONG`) | Sinh viên cố tình đặt phòng giảng viên/hội thảo, hoặc không đúng phân quyền loại phòng. | Báo lỗi không đúng đối tượng được phép mượn. |
| **R08** | `OutOfDepartmentScope` (`R08_NGOAI_PHAM_VI_DONVI`) | Cán bộ/giảng viên đặt phòng chuyên môn thuộc khoa khác mà không được phân quyền. | Báo lỗi phòng nằm ngoài phạm vi quản lý của đơn vị. |
| **R09** | `InvalidPeriod` (`R09_SAI_TIET`) | Phòng học lý thuyết/thực hành nhưng không chọn tiết, chọn sai tiết, hoặc `Tiết bắt đầu > Tiết kết thúc`. | Báo lỗi chọn tiết học không hợp lệ. |
| **R10** | `InvalidTimeRange` (`R10_THOI_GIAN_KHONG_HOP_LE`) | `Giờ kết thúc <= Giờ bắt đầu` hoặc đặt thời gian trong quá khứ. | Báo lỗi thời gian không hợp lệ. |
| **R11** | `OutsideLibraryHours` (`R11_NGOAI_GIO_THU_VIEN`) | Thời gian đặt phòng nằm ngoài khung giờ mở cửa theo ngày trong tuần của Thư viện (`WorkingHours`). | Báo lỗi ngoài giờ phục vụ của Thư viện. |
| **R12** | `InvalidRequest` (`R12_THIEU_THONG_TIN`) | Thiếu tên hoạt động, thiếu mục đích sử dụng hoặc không chọn phòng nào. | Báo lỗi thiếu thông tin bắt buộc. |
| **R13** | `ExtensionQuotaExceeded` (`R13_VUOT_HAN_MUC_GIA_HAN`) | Đơn gia hạn vượt quá số lần cho phép hoặc phòng kế tiếp đã có người đặt trước. | Từ chối yêu cầu gia hạn phòng. |

### 4.2. Ràng buộc Xử lý Vi phạm & Kỷ luật (`ViolationService.cs`)
1. **Phân cấp mức độ nghiêm trọng (Severity):**
   - **Mức 1 (Nhẹ):** Nhắc nhở, cảnh cáo (Không cấm mượn phòng: `0 ngày`).
   - **Mức 2 (Vừa):** Cảnh cáo, phạt vệ sinh, cấm mượn phòng ngắn hạn (`3 - 7 ngày`).
   - **Mức 3 (Nghiêm trọng):** Bồi thường hư hại tài sản, cấm mượn phòng trung hạn (`14 ngày`).
   - **Mức 4 (Rất nghiêm trọng):** Sử dụng sai mục đích, cho thuê lại, chuyển nhượng: cấm mượn phòng dài hạn (`30 ngày`) & trừ điểm rèn luyện.
2. **Cơ chế đồng bộ an toàn (Safe Guard Sync):**
   - Backend tự động trích xuất số ngày từ hình thức phạt (`Regex: (\d+)\s*ngày`). Nếu mô tả ghi 30 ngày (hoặc mức 4), backend sẽ tự động tính đúng `EndAt = StartAt.AddDays(30)`, ngăn chặn hoàn toàn tình trạng lệch giữa lý do biên bản và thời hạn cấm thực tế.

### 4.3. Ràng buộc Bộ lọc Toàn cục (Global Query Filters)
Trong `ApplicationDbContext.cs`, toàn bộ thực thể kế thừa giao diện `ISoftDelete` (Users, Rooms, Bookings, BookingDetails, UsageSessions, WorkingHours...) đều được cấu hình:
```csharp
modelBuilder.Entity(clrType).HasQueryFilter(e => !e.IsDeleted);
```
- Khi gọi `_repo.GetAllAsync()` hay `FindAsync()`, EF Core sẽ tự động bổ sung điều kiện `WHERE "IsDeleted" = FALSE`.
- Dữ liệu bị xóa mềm vẫn được lưu vết để phục vụ công tác thanh tra/thống kê nhưng người dùng bình thường không thể truy cập.

---

## 5. CHI TIẾT CÁC RÀNG BUỘC Ở TẦNG FRONTEND (React / TypeScript)

1. **Ràng buộc trường dữ liệu bắt buộc & Định dạng:**
   - Sử dụng thuộc tính `required`, kiểm tra `trim()` chuỗi rỗng đối với các trường: Tên hoạt động, Lý do, Mã thẻ, Mật khẩu, Tên phòng.
2. **Ràng buộc Lịch và Thời gian:**
   - Input chọn ngày luôn có thuộc tính `min={today}` ngăn chặn chọn ngày trong quá khứ.
   - Khi chọn giờ bắt đầu, input giờ kết thúc tự động điều chỉnh `min={startTime}`.
   - Khi chọn Tiết học: Dropdown Tiết kết thúc chỉ hiển thị các tiết có số thứ tự `>= Tiết bắt đầu`.
3. **Ràng buộc Số lượng người & Sức chứa:**
   - Input số người mượn phòng: `min={1}`, `max={room.capacity}`.
4. **Ràng buộc Tải tệp minh chứng lên MinIO (`AdminViolationsTab.tsx` / `IncidentModal.tsx`):**
   - Loại file được chấp nhận: Ảnh (`.jpg`, `.jpeg`, `.png`, `.webp`) và tài liệu (`.pdf`, `.docx`, `.xlsx`).
   - Giới hạn dung lượng: Tối đa `10MB` mỗi tệp.
5. **Ràng buộc Phân quyền Hiển thị (UI Security Guards):**
   - Sinh viên không nhìn thấy các nút Phê duyệt / Từ chối hoặc các tab Quản trị nâng cao.
   - Nhân sự chỉ được thao tác với danh sách đơn đặt phòng và phòng thuộc khoa/đơn vị của mình.

---

> [!NOTE]
> Toàn bộ các ràng buộc trên được thiết kế theo nguyên tắc: **Frontend hỗ trợ trải nghiệm người dùng tức thì; Backend xác thực nghiệp vụ chặt chẽ; Cơ sở dữ liệu PostgreSQL chốt chặn tính toàn vẹn tuyệt đối.**
