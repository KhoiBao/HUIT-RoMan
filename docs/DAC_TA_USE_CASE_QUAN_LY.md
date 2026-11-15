# TÀI LIỆU ĐẶC TẢ CHI TIẾT CÁC USE CASE PHÂN HỆ QUẢN LÝ & VẬN HÀNH
## HỆ THỐNG QUẢN LÝ VÀ ĐĂNG KÝ PHÒNG DÙNG CHUNG HUIT (HUIT-RoMan)

> **Mã đề tài:** CNTT-KLCN236  
> **Đơn vị chủ quản:** Trường Đại học Công Thương TP. Hồ Chí Minh (HUIT)  
> **Phân hệ:** Quản lý & Vận hành (Management & Operations Subsystem)  
> **Chuẩn đặc tả:** RUP / IEEE 830 / UML 2.5 — Tài liệu kỹ thuật phục vụ báo cáo khóa luận tốt nghiệp và nghiệm thu phần mềm.

---

## MỤC LỤC TỔNG QUAN

1. [SƠ ĐỒ TỔNG THỂ USE CASE VÀ MA TRẬN PHÂN QUYỀN](#1-sơ-đồ-tổng-thể-use-case-và-ma-trận-phân-quyền)
2. [DANH SÁCH CÁC USE CASE PHÂN HỆ QUẢN LÝ](#2-danh-sách-các-use-case-phân-hệ-quản-lý)
3. [ĐẶC TẢ CHI TIẾT TỪNG USE CASE](#3-đặc-tả-chi-tiết-từng-use-case)
   - [UC-QL01: Xét duyệt & Xử lý đơn đăng ký mượn phòng](#uc-ql01-xét-duyệt--xử-lý-đơn-đăng-ký-mượn-phòng)
   - [UC-QL02: Cấu hình chế độ Duyệt tự động & Quét duyệt tồn đọng](#uc-ql02-cấu-hình-chế-độ-duyệt-tự-động--quét-duyệt-tồn-đọng)
   - [UC-QL03: Hủy duyệt & Thu hồi phê duyệt phòng đã cấp](#uc-ql03-hủy-duyệt--thu-hồi-phê-duyệt-phòng-đã-cấp)
   - [UC-QL04: Điểm danh nhận phòng & Khai thác phiên sử dụng](#uc-ql04-điểm-danh-nhận-phòng--khai-thác-phiên-sử-dụng)
   - [UC-QL05: Trả phòng & Khảo sát bàn giao hiện trạng 3 tiêu chí](#uc-ql05-trả-phòng--khảo-sát-bàn-giao-hiện-trạng-3-tiêu-chí)
   - [UC-QL06: Giám sát trật tự & Nhắc nhở nội quy 3 cấp độ (Rule of 3)](#uc-ql06-giám-sát-trật-tự--nhắc-nhở-nội-quy-3-cấp-độ-rule-of-3)
   - [UC-QL07: Tiếp nhận báo cáo sự cố & Nghiệm thu mở lại phòng 1-click](#uc-ql07-tiếp-nhận-báo-cáo-sự-cố--nghiệm-thu-mở-lại-phòng-1-click)
   - [UC-QL08: Quản lý kho thiết bị, Phân bổ & Luân chuyển theo phòng](#uc-ql08-quản-lý-kho-thiết-bị-phân-bổ--luân-chuyển-theo-phòng)
   - [UC-QL09: Lập biên bản vi phạm, Đính kèm chứng cứ & Áp dụng chế tài cấm mượn](#uc-ql09-lập-biên-bản-vi-phạm-đính-kèm-chứng-cứ--áp-dụng-chế-tài-cấm-mượn)
   - [UC-QL10: Xử lý giải trình, Đánh giá khắc phục & Phê duyệt gỡ cấm sớm](#uc-ql10-xử-lý-giải-trình-đánh-giá-khắc-phục--phê-duyệt-gỡ-cấm-sớm)
   - [UC-QL11: Quản lý danh mục phòng học, Bộ 16 tiết HUIT & Khóa/Mở phòng](#uc-ql11-quản-lý-danh-mục-phòng-học-bộ-16-tiết-huit--khóamở-phòng)
   - [UC-QL12: Phân công lịch trực tuần, Điểm danh & Ghi nhật ký sổ trực](#uc-ql12-phân-công-lịch-trực-tuần-điểm-danh--ghi-nhật-ký-sổ-trực)
   - [UC-QL13: Quản lý nhân sự, Phân quyền đơn vị (Scope RBAC) & Hồ sơ công tác](#uc-ql13-quản-lý-nhân-sự-phân-quyền-đơn-vị-scope-rbac--hồ-sơ-công-tác)
   - [UC-QL14: Giám sát sơ đồ lịch tổng thể (Timetable Grid) & Điều phối tức thời](#uc-ql14-giám-sát-sơ-đồ-lịch-tổng-thể-timetable-grid--điều-phối-tức-thời)
   - [UC-QL15: Tổng hợp báo cáo thống kê & Đo lường chỉ số hiệu suất KPI](#uc-ql15-tổng-hợp-báo-cáo-thống-kê--đo-lường-chỉ-số-hiệu-suất-kpi)
4. [BẢNG ÁNH XẠ USE CASE - API ENDPOINT - THỰC THỂ CSDL](#4-bảng-ánh-xạ-use-case---api-endpoint---thực-thể-csdl)

---

## 1. SƠ ĐỒ TỔNG THỂ USE CASE VÀ MA TRẬN PHÂN QUYỀN

### 1.1. Sơ đồ Use Case phân hệ Quản lý & Vận hành

```mermaid
flowchart LR
    subgraph Actors["Tác nhân Phân hệ Quản lý"]
        Staff["Thủ thư / Cán bộ trực ca\n(Employee)"]
        Manager["Trưởng đơn vị / Trưởng khoa\n(Manager)"]
        Admin["Quản trị viên hệ thống\n(Admin)"]
        SystemWorker["Tiến trình ngầm hệ thống\n(System Background Worker)"]
    end

    subgraph Approvals["1. Duyệt & Khai thác phòng"]
        UC01(["UC-QL01: Xét duyệt đơn mượn phòng"])
        UC02(["UC-QL02: Cấu hình Duyệt tự động"])
        UC03(["UC-QL03: Hủy duyệt & Thu hồi phòng"])
        UC04(["UC-QL04: Điểm danh nhận phòng"])
        UC05(["UC-QL05: Khảo sát trả phòng 3 tiêu chí"])
    end

    subgraph Operations["2. Kiểm soát & Kỷ luật"]
        UC06(["UC-QL06: Nhắc nhở nội quy (Rule of 3)"])
        UC07(["UC-QL07: Xử lý sự cố & Mở phòng 1-click"])
        UC08(["UC-QL08: Quản lý kho & Thiết bị phòng"])
        UC09(["UC-QL09: Lập biên bản & Cấm mượn phòng"])
        UC10(["UC-QL10: Phê duyệt gỡ cấm mượn sớm"])
    end

    subgraph Administration["3. Quản trị & Điều hành"]
        UC11(["UC-QL11: Quản lý phòng & Bộ 16 tiết"])
        UC12(["UC-QL12: Phân ca trực & Sổ trực nhật ký"])
        UC13(["UC-QL13: Quản lý nhân sự & Phân quyền"])
        UC14(["UC-QL14: Giám sát lịch tổng thể"])
        UC15(["UC-QL15: Báo cáo thống kê & Đo lường KPI"])
    end

    Staff --> UC01
    Staff --> UC03
    Staff --> UC04
    Staff --> UC05
    Staff --> UC06
    Staff --> UC07
    Staff --> UC08
    Staff --> UC09
    Staff --> UC12
    Staff --> UC14

    Manager --> UC01
    Manager --> UC02
    Manager --> UC03
    Manager --> UC07
    Manager --> UC08
    Manager --> UC10
    Manager --> UC11
    Manager --> UC12
    Manager --> UC13
    Manager --> UC14
    Manager --> UC15

    Admin --> UC01
    Admin --> UC02
    Admin --> UC03
    Admin --> UC04
    Admin --> UC05
    Admin --> UC06
    Admin --> UC07
    Admin --> UC08
    Admin --> UC09
    Admin --> UC10
    Admin --> UC11
    Admin --> UC12
    Admin --> UC13
    Admin --> UC14
    Admin --> UC15

    SystemWorker -.-> UC02
    SystemWorker -.-> UC04
    SystemWorker -.-> UC06
    SystemWorker -.-> UC09
```

### 1.2. Ma trận Phân quyền Use Case theo Vai trò

| Mã UC | Tên Use Case | Thủ thư / Nhân sự (Employee) | Trưởng Đơn vị (Manager) | Quản trị viên (Admin) | Tác vụ ngầm (Worker) |
|:---:|---|:---:|:---:|:---:|:---:|
| **UC-QL01** | Xét duyệt đơn mượn phòng | Phạm vi đơn vị | Phạm vi đơn vị | Toàn hệ thống | — |
| **UC-QL02** | Cấu hình Duyệt tự động | Xem trạng thái | Cấu hình đơn vị | Toàn quyền cấu hình | Quét duyệt định kỳ |
| **UC-QL03** | Hủy duyệt & Thu hồi phòng | Thao tác đơn vị | Thao tác đơn vị | Toàn quyền | — |
| **UC-QL04** | Điểm danh nhận phòng | Thực hiện check-in hộ | Giám sát / Can thiệp | Toàn quyền can thiệp | Quét No-Show hủy tự động |
| **UC-QL05** | Khảo sát trả phòng 3 tiêu chí | Khảo sát & Ký xác nhận | Khảo sát & Kiểm tra | Toàn quyền | — |
| **UC-QL06** | Nhắc nhở nội quy (Rule of 3) | Lập nhắc nhở L1/L2 | Toàn quyền kiểm soát | Toàn quyền | Tự động nâng thành vi phạm |
| **UC-QL07** | Xử lý sự cố & Mở phòng 1-click | Tiếp nhận & Đề xuất | Nghiệm thu & Mở phòng | Toàn quyền | — |
| **UC-QL08** | Quản lý kho & Thiết bị phòng | Luân chuyển / Gán | Quản lý kho đơn vị | Toàn trường | — |
| **UC-QL09** | Lập biên bản & Cấm mượn phòng | Lập biên bản & Upload | Duyệt chế tài | Toàn quyền | Tự động khóa đặt phòng |
| **UC-QL10** | Phê duyệt gỡ cấm mượn sớm | Xem hồ sơ | Thẩm định & Gỡ cấm | Toàn quyền | Quét hết hạn cấm |
| **UC-QL11** | Quản lý phòng & Bộ 16 tiết | Xem trạng thái | Khóa/Mở phòng đơn vị | Khởi tạo/Sửa phòng/Tiết | — |
| **UC-QL12** | Phân ca trực & Sổ trực nhật ký | Ký nhận ca / Bàn giao | Phân lịch ca tuần | Toàn quyền | — |
| **UC-QL13** | Quản lý nhân sự & Phân quyền | Xem thông tin cá nhân | Quản lý nhân sự đơn vị | Quản lý tài khoản/Role | — |
| **UC-QL14** | Giám sát lịch tổng thể | Giám sát ca trực | Giám sát đơn vị | Toàn trường | Cập nhật thời gian thực |
| **UC-QL15** | Báo cáo thống kê & KPI | Xem chỉ số ca trực | Xem KPI đơn vị / Xuất | Toàn trường / Xuất Excel | Tự động tổng hợp số liệu |

---

## 2. DANH SÁCH CÁC USE CASE PHÂN HỆ QUẢN LÝ

Hệ thống quản lý phòng dùng chung HUIT được chia thành 15 Use Case trọng tâm, bao quát toàn diện chu trình sống của một lượt mượn phòng: từ khi đơn đăng ký phát sinh, kiểm duyệt, nhận phòng, giám sát hoạt động trong phòng, nghiệm thu hoàn trả, bảo trì thiết bị đến quản lý nhân sự trực ban và phân tích dữ liệu điều hành.

---

## 3. ĐẶC TẢ CHI TIẾT TỪNG USE CASE

### UC-QL01: Xét duyệt & Xử lý đơn đăng ký mượn phòng

#### Bảng đặc tả Use Case chuẩn báo cáo Khóa luận

| Mục | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | Xét duyệt đơn đăng ký mượn phòng |
| **Actor** | Cán bộ quản lý phòng / Thủ thư / Quản trị viên (`Employee`, `Manager`, `Admin`) |
| **Mục tiêu** | Phê duyệt hoặc từ chối các yêu cầu đăng ký mượn phòng học của người dùng (sinh viên, giảng viên) dựa trên kiểm tra tính hợp lệ và tình trạng phòng |
| **Tiền điều kiện** | • Cán bộ đã đăng nhập thành công vào hệ thống và có quyền quản lý phòng thuộc đơn vị.<br>• Đơn đăng ký mượn phòng đang ở trạng thái Chờ duyệt (`Pending`).<br>• Thời gian bắt đầu của đơn mượn chưa trôi qua so với thời điểm hiện tại. |
| **Kết quả mong đợi** | Đơn được phê duyệt thành công (chuyển sang trạng thái `Đã duyệt` hoặc `Duyệt một phần`), hệ thống sinh mã nhận phòng (`ConfirmationCode`), khởi tạo phiên sử dụng phòng (`UsageSession`), phòng được giữ chỗ trên lịch và hệ thống gửi thông báo/email xác nhận đến người mượn. |
| **Luồng chính** | 1. Cán bộ truy cập chức năng "Duyệt đặt phòng".<br>2. Hệ thống hiển thị danh sách các đơn đang chờ duyệt theo thứ tự thời gian gửi.<br>3. Cán bộ chọn xem thông tin chi tiết đơn (người mượn, mục đích, số lượng người, danh sách phòng và khung giờ/tiết học).<br>4. Hệ thống tự động kiểm tra trạng thái phòng và đối soát xung đột lịch.<br>5. Cán bộ chọn thao tác duyệt đơn.<br>6. Hệ thống hiển thị hộp thoại xác nhận danh sách phòng được duyệt.<br>7. Cán bộ xác nhận phê duyệt.<br>8. Hệ thống cập nhật trạng thái đơn thành "Đã duyệt" và các chi tiết phòng thành "Đã chấp thuận".<br>9. Hệ thống sinh mã nhận phòng và tạo phiên sử dụng phòng ở trạng thái chờ Check-in.<br>10. Hệ thống lưu vết kiểm toán vào lịch sử duyệt (`ApprovalHistories`).<br>11. Hệ thống gửi email thông báo kèm mã nhận phòng và hướng dẫn đến người mượn.<br>12. Hệ thống thông báo phê duyệt thành công và làm mới danh sách. |
| **Luồng thay thế** | 4a. Phòng đăng ký trùng lịch với đơn khác đã được duyệt trước đó → Hệ thống cảnh báo xung đột lịch, cán bộ chọn từ chối phòng trùng hoặc thông báo người mượn đổi phòng.<br>4b. Phòng đang ở trạng thái bảo trì/sửa chữa hoặc tạm khóa → Hệ thống cảnh báo không khả dụng, không cho phép duyệt phòng này.<br>5a. Mục đích mượn không phù hợp hoặc người mượn không đủ điều kiện → Cán bộ chọn "Từ chối toàn bộ", hệ thống yêu cầu chọn/nhập lý do từ chối (bắt buộc) → Hệ thống chuyển trạng thái đơn sang "Từ chối", giải phóng lịch và gửi email thông báo lý do từ chối cho người mượn.<br>5b. Đơn đăng ký nhiều phòng nhưng chỉ một số phòng đáp ứng điều kiện → Cán bộ chọn "Duyệt một phần", duyệt các phòng đủ điều kiện và từ chối các phòng còn lại kèm lý do → Hệ thống cập nhật đơn là "Duyệt một phần", chỉ tạo phiên sử dụng cho các phòng được duyệt và gửi email giải trình chi tiết cho người mượn. |

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL01`
- **Tên Use Case:** Xét duyệt & Xử lý đơn đăng ký mượn phòng
- **Tác nhân chính:** Thủ thư / Cán bộ quản lý phòng (`Employee`, `Manager`, `Admin`)
- **Mục đích:** Cho phép cán bộ xem xét các yêu cầu mượn phòng, kiểm tra tính hợp lệ và đưa ra quyết định: Duyệt toàn bộ, Duyệt một phần, hoặc Từ chối kèm lý do phản hồi cho người mượn.
- **Tiền điều kiện:** Cán bộ đã đăng nhập thành công vào phân hệ quản lý và có quyền quản lý phòng thuộc đơn vị (`DepartmentId`). Đơn mượn đang ở trạng thái `Pending` (Chờ duyệt).
- **Hậu điều kiện:** Đơn mượn được chuyển sang trạng thái tương ứng (`Approved`, `PartiallyApproved`, hoặc `Rejected`). Ghi nhận vết kiểm toán vào bảng `ApprovalHistories`. Người đặt nhận được thông báo tức thời qua Notification Center và Email.

#### 2. Luồng sự kiện chính (Main Flow - Duyệt toàn bộ)
1. Cán bộ truy cập tab **"Duyệt đặt phòng"** (`/admin/approvals`).
2. Hệ thống tải danh sách các đơn mượn phòng đang chờ duyệt theo phạm vi quyền hạn của cán bộ, sắp xếp đơn gửi sớm nhất lên đầu.
3. Cán bộ bấm xem thông tin đơn: Tên hoạt động, mục đích, người mượn (MSSV/MSGV, Email, SĐT), quy mô số người, danh sách các phòng và khung giờ/tiết học cụ thể.
4. Cán bộ nhấn nút **"Duyệt đặt phòng"** (`CheckCircleIcon`).
5. Hệ thống hiển thị Modal xác nhận kèm danh sách phòng sẽ duyệt, cảnh báo nếu có bất kỳ xung đột lịch nào.
6. Cán bộ nhấn **"Xác nhận duyệt"**.
7. Hệ thống cập nhật trạng thái đơn thành `Đã duyệt` (`Approved`), tạo mã nhận phòng (`ConfirmationCode`), sinh các bản ghi phiên sử dụng (`UsageSession`) ở trạng thái chờ nhận phòng.
8. Hệ thống lưu vết kiểm toán vào bảng `ApprovalHistories` với `Decision = "APPROVED"`, `ApprovalMode = "MANUAL"`, lưu thời gian và ID cán bộ duyệt.
9. Hệ thống gửi email kèm thông báo đẩy đến người mượn chứa mã OTP nhận phòng và lịch nhận phòng.
10. Giao diện làm mới danh sách, hiển thị thông báo thành công.

#### 3. Luồng sự kiện rẽ nhánh (Alternative Flows)
- **A1 — Duyệt một phần (Partial Approval):**
  - Tại bước 4, cán bộ mở rộng chi tiết danh sách phòng trong đơn.
  - Cán bộ nhận thấy phòng A thỏa mãn điều kiện nhưng phòng B không phù hợp hoặc trùng lịch nội bộ.
  - Cán bộ nhấn nút **"Duyệt phòng này"** tại dòng phòng A và nhấn **"Từ chối"** tại dòng phòng B, chọn lý do từ chối cụ thể cho phòng B.
  - Hệ thống cập nhật phòng A thành `Approved`, phòng B thành `Rejected`, giải phóng lịch phòng B.
  - Trạng thái chung của đơn chuyển thành `Duyệt một phần` (`PartiallyApproved`).
  - Hệ thống gửi email giải trình chi tiết: phòng nào được duyệt, phòng nào bị từ chối và lý do tương ứng.
- **A2 — Từ chối toàn bộ đơn:**
  - Tại bước 4, cán bộ nhấn nút **"Từ chối"**.
  - Hệ thống mở modal yêu cầu nhập lý do từ chối. Cán bộ chọn một lý do mẫu (`REASON_CONFLICT`, `REASON_MAINTENANCE`, `REASON_EVENT`, `REASON_INVALID_PURPOSE`) hoặc chọn `OTHER` để tự gõ lý do cụ thể.
  - Cán bộ bấm **"Xác nhận từ chối"**.
  - Hệ thống chuyển trạng thái đơn thành `Từ chối` (`Rejected`), giải phóng tất cả các phòng được đăng ký trong đơn.
  - Lưu bản ghi kiểm toán với `Decision = "REJECTED"` và ghi nhận lý do vào `RejectionReason`.

#### 4. Luồng ngoại lệ (Exception Flows)
- **E1 — Xung đột lịch phát sinh (Conflict Detected):** Tại thời điểm cán bộ bấm xác nhận duyệt, một đơn khác đã được duyệt trước đó giữ trùng khung giờ của phòng. Hệ thống chặn thao tác, thông báo lỗi: *"Phòng [Mã phòng] đã được đặt trong khung giờ này bởi đơn #[ID]. Vui lòng từ chối hoặc chọn duyệt phòng khác"*.
- **E2 — Tài khoản người mượn bị khóa/cấm mượn:** Nếu trong thời gian chờ duyệt, người mượn bị áp dụng lệnh kỷ luật cấm mượn phòng, hệ thống hiển thị cảnh báo đỏ và tự động chuyển đề xuất từ chối đơn.

#### 5. Quy tắc nghiệp vụ (Business Rules)
- **BR-01 (Scope Enforcement):** Cán bộ chỉ được duyệt các phòng thuộc phạm vi đơn vị mình quản lý. Admin hệ thống có thể duyệt tất cả các đơn trên toàn trường.
- **BR-02 (Immutable History):** Mọi thao tác duyệt/từ chối đều phải ghi vào `ApprovalHistories`, không bao giờ được phép sửa hoặc xóa lịch sử duyệt.

---

### UC-QL02: Cấu hình chế độ Duyệt tự động & Quét duyệt tồn đọng

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL02`
- **Tên Use Case:** Cấu hình chế độ Duyệt tự động & Quét duyệt tồn đọng
- **Tác nhân chính:** Trưởng đơn vị (`Manager`), Quản trị viên (`Admin`), Tiến trình ngầm (`AutoApprovalEngine`)
- **Mục đích:** Thiết lập bật/tắt chính sách tự động duyệt các đơn mượn phòng thỏa mãn điều kiện tiên quyết (không trùng lịch, đúng quy chuẩn hạn mức sinh viên, đúng mục đích học tập).
- **Tiền điều kiện:** Người dùng có vai trò `Manager` của đơn vị hoặc `Admin`.
- **Hậu điều kiện:** Cấu hình `booking.autoApprove` được cập nhật. Nếu chọn quét duyệt tồn đọng, các đơn hợp lệ đang ở hàng đợi sẽ được hệ thống tự động phê duyệt ngay lập tức.

#### 2. Luồng sự kiện chính
1. Cán bộ truy cập mục cấu hình duyệt tự động trên thanh công cụ của tab Duyệt đặt phòng.
2. Hệ thống hiển thị trạng thái hiện tại: Đang **BẬT** hoặc đang **TẮT** kèm số lượng đơn đang chờ duyệt.
3. Cán bộ gạt công tắc chuyển sang **BẬT** (`ON`).
4. Hệ thống hiển thị hộp thoại xác nhận:
   - Tùy chọn 1: Chỉ áp dụng cho các đơn gửi mới sau thời điểm này.
   - Tùy chọn 2: Quét và tự động duyệt ngay toàn bộ các đơn đang chờ hợp lệ trong danh sách tồn đọng.
5. Cán bộ lựa chọn tùy chọn và nhấn **"Xác nhận kích hoạt"**.
6. Hệ thống lưu cấu hình vào bảng `SystemSettings` theo khóa đơn vị tương ứng.
7. Động cơ tự động (`AutoApprovalEngine`) kích hoạt quy trình duyệt:
   - Quét từng đơn trong hàng đợi.
   - Kiểm tra hạn mức sinh viên: Tối đa 2 phòng/tuần, mỗi lượt tối đa 2 giờ đối với phòng nhóm thư viện.
   - Quét xung đột lịch giao thoa bằng toán tử PostgreSQL Range.
   - Nếu đạt yêu cầu: Duyệt đơn, gán `ApprovedBy = "system.auto-approve"`, `ApprovalMode = "AUTO"`, phát hành mã PIN OTP nhận phòng.
8. Hệ thống thông báo tổng số đơn đã được duyệt tự động thành công và số đơn giữ lại hàng đợi do xung đột/vượt hạn mức.

#### 3. Quy tắc nghiệp vụ
- **BR-03 (Strict Safety Check):** Động cơ tự động duyệt tuyệt đối không được bỏ qua bất kỳ ràng buộc nào về phòng bảo trì, người dùng bị kỷ luật hoặc trùng khung giờ. Bất kỳ đơn nào có nghi vấn hoặc xung đột tiềm ẩn đều được chuyển sang hàng đợi duyệt thủ công.

---

### UC-QL03: Hủy duyệt & Thu hồi phê duyệt phòng đã cấp

#### Bảng đặc tả Use Case chuẩn báo cáo Khóa luận

| Mục | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | Hủy duyệt đơn đăng ký mượn phòng (Thu hồi duyệt) |
| **Actor** | Cán bộ quản lý phòng / Thủ thư / Quản trị viên (`Employee`, `Manager`, `Admin`) |
| **Mục tiêu** | Thu hồi quyết định phê duyệt đã cấp đối với đơn mượn phòng trước giờ nhận phòng khi phát sinh trường hợp khẩn cấp (sự cố hỏng hóc cơ sở vật chất, trưng dụng phục vụ sự kiện/thi cử nhà trường, người mượn liên hệ xin hủy) |
| **Tiền điều kiện** | • Cán bộ đã đăng nhập với vai trò Quản lý / Thủ thư / Admin.<br>• Đơn mượn đang ở trạng thái `Đã duyệt` hoặc `Duyệt một phần`.<br>• Đơn **chưa thực hiện điểm danh nhận phòng** (`CheckedInAt` là null). |
| **Kết quả mong đợi** | Quyết định phê duyệt bị thu hồi, đơn chuyển sang trạng thái `Đã hủy`, các phiên sử dụng phòng đang chờ bị hủy, phòng học được giải phóng ngay lập tức trên lịch và hệ thống gửi thông báo/email giải trình lý do hủy đến người mượn. |
| **Luồng chính** | 1. Cán bộ truy cập danh sách đơn mượn phòng đã duyệt.<br>2. Cán bộ tìm kiếm và chọn đơn cần thu hồi.<br>3. Cán bộ nhấn nút chức năng mở rộng (`...`) và chọn "Hủy duyệt toàn bộ".<br>4. Hệ thống hiển thị hộp thoại xác nhận thu hồi phê duyệt kèm thông tin các phòng bị ảnh hưởng.<br>5. Cán bộ chọn lý do hủy duyệt từ danh mục quy chuẩn (phòng hỏng đột xuất, trưng dụng sự kiện trường, người mượn xin hủy...) hoặc nhập lý do giải trình cụ thể.<br>6. Cán bộ nhấn "Xác nhận hủy duyệt".<br>7. Hệ thống chuyển trạng thái đơn và các chi tiết phòng sang "Đã hủy".<br>8. Hệ thống hủy các phiên sử dụng phòng đang chờ tương ứng.<br>9. Hệ thống giải phóng ngay lập tức khung giờ phòng trên lịch phục vụ người khác.<br>10. Hệ thống lưu vết kiểm toán vào lịch sử duyệt (`Decision = CANCELLED`, lưu cán bộ thực hiện và lý do).<br>11. Hệ thống gửi email khẩn cấp kèm thông báo hệ thống giải thích lý do đến người mượn.<br>12. Hệ thống thông báo thu hồi phê duyệt thành công. |
| **Luồng thay thế** | 3a. Người mượn đã thực hiện check-in nhận phòng (`CheckedInAt` đã có giá trị) → Hệ thống chặn thao tác, thông báo lỗi *"Không thể hủy duyệt đơn đã nhận phòng. Vui lòng thực hiện thủ tục trả phòng hoặc kết thúc phiên sử dụng"*, cán bộ chuyển sang luồng trả phòng.<br>5a. Cán bộ chưa chọn hoặc chưa nhập lý do hủy duyệt → Hệ thống cảnh báo *"Lý do hủy duyệt là bắt buộc"* và yêu cầu bổ sung trước khi xác nhận. |

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL03`
- **Tên Use Case:** Hủy duyệt & Thu hồi phê duyệt phòng đã cấp
- **Tác nhân chính:** Cán bộ quản lý (`Employee`, `Manager`, `Admin`)
- **Mục đích:** Thu hồi quyết định phê duyệt đối với các đơn đã được duyệt trước đó khi phát sinh sự cố khẩn cấp (phòng hỏng đột xuất, trưng dụng phòng cho sự kiện/thi cử nhà trường, phát hiện người mượn vi phạm).
- **Tiền điều kiện:** Đơn mượn đang ở trạng thái `Đã duyệt` hoặc `Duyệt một phần` và **chưa thực hiện check-in nhận phòng**.
- **Hậu điều kiện:** Đơn mượn bị hủy (`Cancelled`), các phiên sử dụng chờ bị giải phóng, phòng học được mở trống trở lại, thông báo lý do hủy khẩn cấp gửi đến người mượn.

#### 2. Luồng sự kiện chính
1. Cán bộ tìm kiếm đơn cần xử lý trong danh mục đơn đã duyệt.
2. Tại cột Thao tác, cán bộ nhấp vào nút **`...`** (Thao tác mở rộng) và chọn **"Hủy duyệt toàn bộ"**.
3. Hệ thống mở Modal thu hồi phê duyệt, hiển thị danh sách các phòng và thời gian bị ảnh hưởng.
4. Cán bộ bắt buộc chọn lý do thu hồi từ danh mục lý do quy chuẩn:
   - *"Phòng cần sửa chữa, bảo trì thiết bị hoặc cơ sở vật chất đột xuất"*
   - *"Khu học thuật tạm đóng cửa theo chỉ đạo của nhà trường"*
   - *"Trùng lịch sự kiện, hội thảo hoặc thi cử của nhà trường"*
   - *"Người mượn liên hệ xin hủy / thay đổi kế hoạch"*
   - *"Lý do khác"* (Yêu cầu nhập tối thiểu 10 ký tự giải trình).
5. Cán bộ nhấn nút **"Xác nhận hủy duyệt"**.
6. Hệ thống thu hồi trạng thái `Approved` của đơn và các phòng con, chuyển thành `Cancelled`.
7. Giải phóng lịch đặt, hủy phiên `UsageSession` đang chờ.
8. Ghi log kiểm toán vào `ApprovalHistories` với `Decision = "CANCELLED"`, lưu rõ cán bộ thực hiện và lý do giải trình.
9. Gửi Email và thông báo đỏ khẩn cấp đến người mượn xin lỗi về sự bất tiện kèm lý do hủy của nhà trường.

#### 3. Quy tắc nghiệp vụ
- **BR-04 (No Cancellation After Check-In):** Không cho phép hủy duyệt nếu đơn đã Check-in (`CheckedInAt != null`). Nếu đã nhận phòng mà muốn chấm dứt sử dụng, cán bộ phải thực hiện luồng "Buộc trả phòng sớm / Thu hồi phiên sử dụng" tại `UC-QL05`.

---

### UC-QL04: Điểm danh nhận phòng & Khai thác phiên sử dụng

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL04`
- **Tên Use Case:** Điểm danh nhận phòng & Khai thác phiên sử dụng
- **Tác nhân chính:** Người mượn phòng (`Student`, `Lecturer`), Cán bộ trực ca (`Employee`), Tiến trình ngầm (`BookingNoShowWatcher`)
- **Mục đích:** Xác thực người mượn có mặt đúng giờ, bàn giao phòng học và kích hoạt phiên sử dụng phòng thực tế (`UsageSession`). Tự động thu hồi phòng nếu vắng mặt quá thời gian quy định.
- **Tiền điều kiện:** Đơn mượn ở trạng thái `Đã duyệt`. Thời điểm hiện tại nằm trong cửa sổ cho phép điểm danh (`T - 15 phút` đến `T`).
- **Hậu điều kiện:** Trạng thái phòng chuyển sang `Đang sử dụng` (`InUse`), phiên sử dụng bắt đầu tính giờ thực tế.

#### 2. Luồng sự kiện chính (Điểm danh bằng mã xác thực OTP)
1. Người mượn đến quầy trực của Thư viện / Phòng Quản lý thiết bị trong khoảng `T - 15 phút` trước giờ bắt đầu.
2. Người mượn mở ứng dụng hoặc email trường để lấy mã OTP 6 số (hoặc xuất trình mã cho cán bộ trực).
3. Người mượn bấm nút **"Check-in"** trên giao diện cá nhân và nhập mã OTP 6 số.
4. Hệ thống kiểm tra:
   - Mã OTP khớp và còn hiệu lực.
   - Đúng khung giờ cho phép (`CheckInWindow = 15 phút`).
5. Hệ thống xác nhận thành công:
   - Ghi nhận `CheckedInAt = Thời gian thực`.
   - Cập nhật phiên `UsageSession` sang `InUse`.
   - Chuyển trạng thái phòng tương ứng sang `Đang sử dụng`.
6. Cán bộ trực bàn giao chìa khóa hoặc thẻ mở cửa phòng cho người mượn.

#### 3. Luồng sự kiện rẽ nhánh (Alternative Flows)
- **A1 — Cán bộ check-in hộ (Staff Check-In Override):**
  - Trong trường hợp sinh viên quên điện thoại, thiết bị hết pin hoặc mạng chập chờn:
  - Sinh viên xuất trình Thẻ sinh viên HUIT chính chủ cho cán bộ trực.
  - Cán bộ mở tab **"Phiên sử dụng"**, tìm phiên theo MSSV hoặc mã đơn.
  - Cán bộ bấm nút **"Check-in bằng mã"** hoặc nhấn nút thao tác **`...`** $\rightarrow$ **"Xác nhận nhận phòng trực tiếp"**.
  - Hệ thống ghi nhận điểm danh với cờ `CheckInMethod = "STAFF_OVERRIDE"`, lưu ID cán bộ hỗ trợ điểm danh.

#### 4. Luồng tự động ngầm (Exception / Automatic Flow - Tự động hủy vắng mặt No-Show)
- **Tác vụ ngầm `BookingNoShowWatcher` quét liên tục mỗi 30 giây:**
  1. Tiến trình tìm các đơn đã duyệt có giờ bắt đầu `StartAt <= Now` mà `CheckedInAt == null`.
  2. Hệ thống xác định người mượn vắng mặt (No-Show).
  3. Hệ thống tự động:
     - Chuyển trạng thái đơn và phòng sang `Đã hủy` (`Cancelled`).
     - Ghi nhận `CancelSource = "AUTO"` và `CancelReason = "NO_SHOW"`.
     - Lập tức giải phóng lịch phòng, đưa phòng về trạng thái `Available` để phục vụ người dùng khác.
     - Gửi email cảnh báo vi phạm vắng mặt không lý do cho người đặt.
     - Tự động cộng 1 điểm cảnh cáo No-Show vào hồ sơ người dùng theo quy chế mượn phòng.

---

### UC-QL05: Trả phòng & Khảo sát bàn giao hiện trạng 3 tiêu chí

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL05`
- **Tên Use Case:** Trả phòng & Khảo sát bàn giao hiện trạng 3 tiêu chí
- **Tác nhân chính:** Thủ thư / Cán bộ trực ca (`Employee`), Quản trị viên (`Admin`)
- **Mục đích:** Nghiệm thu phòng sau khi người mượn kết thúc sử dụng, đánh giá 3 tiêu chí quy chuẩn (Cơ sở vật chất, Vệ sinh trật tự, Bàn giao tài sản) trước khi đóng phiên sử dụng.
- **Tiền điều kiện:** Phiên sử dụng phòng đang ở trạng thái `InUse` (Đang sử dụng).
- **Hậu điều kiện:** Phiên sử dụng chuyển sang `Completed` (Đã hoàn tất), kết quả khảo sát 3 tiêu chí được lưu vào CSDL, phòng học được giải phóng sẵn sàng cho phiên tiếp theo.

#### 2. Luồng sự kiện chính
1. Người mượn hoàn tất phiên sử dụng, dọn dẹp vệ sinh và đến bàn trực bàn giao lại phòng.
2. Cán bộ trực truy cập tab **"Phiên sử dụng"**, bấm nút **`...`** tại dòng phiên tương ứng $\rightarrow$ chọn **"Khảo sát bàn giao & Trả phòng"**.
3. Hệ thống mở Modal **"Khảo sát bàn giao hiện trạng phòng"** gồm 3 tiêu chí đánh giá chuẩn HUIT:
   - **Tiêu chí 1: Cơ sở vật chất & Thiết bị** (Đạt / Không đạt — có hư hỏng, mất mát thiết bị như remote, máy chiếu, micro).
   - **Tiêu chí 2: Vệ sinh & Môi trường phòng** (Đạt / Không đạt — phòng sạch sẽ, tắt đèn, tắt điều hòa, không để lại rác thải, thức ăn).
   - **Tiêu chí 3: Trật tự & Bàn giao đúng giờ** (Đạt / Không đạt — trả phòng đúng giờ, chấp hành nhắc nhở của thủ thư).
4. Cán bộ chấm điểm từng tiêu chí:
   - Nếu cả 3 tiêu chí đều **Đạt**: Cán bộ có thể ghi chú thêm lời khen hoặc lưu ý nhỏ (tùy chọn).
   - Cán bộ nhấn **"Xác nhận hoàn tất trả phòng"**.
5. Hệ thống:
   - Ghi nhận `CheckedOutAt = Thời gian thực`.
   - Cập nhật trạng thái phiên thành `Completed`.
   - Lưu kết quả 3 tiêu chí vào bảng khảo sát hoàn trả.
   - Chuyển trạng thái phòng về `Available`.
6. Hệ thống hiển thị thông báo thành công và gửi thông báo cảm ơn kèm kết quả bàn giao đến người mượn.

#### 3. Luồng sự kiện rẽ nhánh (Không đạt tiêu chí & Chuyển sự cố/vi phạm)
- **A1 — Phát hiện hư hỏng thiết bị (Tiêu chí 1 Không đạt):**
  - Cán bộ chọn tiêu chí 1 là **"Không đạt"**, nhập mô tả hư hỏng (ví dụ: *Điều hòa phòng báo lỗi E4, remote máy chiếu bị rơi vỡ*).
  - Tích chọn ô: `Tự động tạo báo cáo sự cố kỹ thuật`.
  - Hệ thống tự động kích hoạt `UC-QL07`, chuyển phòng sang trạng thái `Maintenance` và thông báo cho tổ bảo trì kỹ thuật.
- **A2 — Người mượn vi phạm nghiêm trọng (Xả rác bừa bãi, làm hỏng tài sản cố ý):**
  - Cán bộ tích chọn ô: `Chuyển tiếp lập biên bản xử lý kỷ luật`.
  - Hệ thống tự động chuyển dữ liệu phiên sang giao diện Lập biên bản vi phạm (`UC-QL09`) kèm thông tin người chịu trách nhiệm.

---

### UC-QL06: Giám sát trật tự & Nhắc nhở nội quy 3 cấp độ (Rule of 3)

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL06`
- **Tên Use Case:** Giám sát trật tự & Nhắc nhở nội quy 3 cấp độ (Rule of 3)
- **Tác nhân chính:** Thủ thư / Cán bộ trực phòng (`Employee`), Hệ thống
- **Mục đích:** Thực hiện giám sát không gian phòng học nhóm/thuyết trình tại Thư viện HUIT, ghi nhận các hành vi gây ồn, ăn uống hoặc vi phạm nội quy theo quy tắc 3 bước leo thang tự động.
- **Tiền điều kiện:** Phiên sử dụng phòng đang ở trạng thái `InUse`.
- **Hậu điều kiện:** Lịch sử nhắc nhở được ghi nhận. Nếu đạt cấp độ 3, hệ thống tự động cưỡng chế chấm dứt phiên mượn và chuyển hồ sơ sang lập biên bản vi phạm kỷ luật.

#### 2. Luồng sự kiện chính (Quy trình leo thang 3 cấp độ - Rule of 3)
```mermaid
stateDiagram-v2
    [*] --> InUse: Đang sử dụng phòng
    InUse --> Reminder1: Vi phạm lần 1 -> Nhắc nhở hòa nhã (Level 1)
    Reminder1 --> InUse: Tiếp thu & giữ trật tự
    Reminder1 --> Reminder2: Tái phạm lần 2 -> Cảnh cáo chính thức (Level 2)
    Reminder2 --> InUse: Tiếp thu & sửa đổi
    Reminder2 --> Level3Escalation: Tái phạm lần 3 -> Leo thang Kỷ luật (Level 3)
    Level3Escalation --> TerminateSession: Thu hồi phòng lập tức
    Level3Escalation --> CreateViolation: Tự động chuyển tạo Biên bản vi phạm
    TerminateSession --> [*]
    CreateViolation --> [*]
```

1. Trong ca trực, thủ thư phát hiện nhóm sinh viên trong phòng có hành vi gây mất trật tự hoặc vi phạm nội quy phòng thư viện.
2. Cán bộ mở tab **"Phiên sử dụng"**, tìm phòng tương ứng, bấm nút **`...`** $\rightarrow$ chọn **"Nhắc nhở nội quy"**.
3. Hệ thống hiển thị số lần nhóm này đã bị nhắc nhở trong phiên hiện tại (mặc định khởi đầu là lần 1).
4. **Cấp độ 1 — Nhắc nhở hòa nhã (First Warning):**
   - Cán bộ chọn lý do vi phạm (`Gây ồn`, `Ăn uống trong phòng`, `Quá số người quy định`, `Sử dụng thiết bị sai hướng dẫn`).
   - Nhấn **"Gửi nhắc nhở"**. Hệ thống gửi thông báo nhắc nhở hòa nhã đến ứng dụng sinh viên và ghi log.
5. **Cấp độ 2 — Cảnh cáo nghiêm khắc (Second Warning):**
   - Nếu nhóm tiếp tục tái phạm trong cùng phiên, cán bộ thao tác nhắc nhở lần 2.
   - Hệ thống cảnh báo cấp độ 2: *"Đây là lần nhắc nhở thứ 2. Nếu tái phạm lần nữa, hệ thống sẽ tự động thu hồi phòng và áp dụng chế tài kỷ luật"*.
   - Thông báo cảnh cáo màu vàng được gửi đồng loạt đến trưởng nhóm và tất cả thành viên.
6. **Cấp độ 3 — Cưỡng chế thu hồi & Chuyển kỷ luật (Level 3 Escalation):**
   - Nếu nhóm tiếp tục tái phạm lần thứ 3, cán bộ bấm xác nhận vi phạm lần 3.
   - Hệ thống lập tức thực hiện:
     - Buộc dừng phiên sử dụng, khóa quyền tiếp tục mượn phòng.
     - Tự động sinh một hồ sơ vi phạm dự thảo chuyển thẳng sang Phân hệ Xử lý vi phạm (`UC-QL09`).
     - Yêu cầu nhóm thu dọn đồ đạc và rời khỏi phòng ngay lập tức.

---

### UC-QL07: Tiếp nhận báo cáo sự cố & Nghiệm thu mở lại phòng 1-click

#### Bảng đặc tả Use Case chuẩn báo cáo Khóa luận

| Mục | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | Tiếp nhận báo cáo sự cố & Nghiệm thu mở lại phòng 1-click |
| **Actor** | Cán bộ trực ca / Nhân viên kỹ thuật bảo trì / Trưởng đơn vị (`Employee`, `Manager`, `Admin`) |
| **Mục tiêu** | Quản lý toàn diện quy trình tiếp nhận sự cố cơ sở vật chất, điều phối kỹ thuật sửa chữa, nghiệm thu hoàn tất và tự động mở lại phòng học hoạt động chỉ bằng một cú nhấp chuột (1-click) |
| **Tiền điều kiện** | • Cán bộ đã đăng nhập thành công vào phân hệ quản trị với quyền quản lý phòng/thiết bị.<br>• Sự cố phòng học đã được ghi nhận vào hệ thống (từ sinh viên báo cáo, thủ thư trực phát hiện hoặc tự động chuyển từ biên bản trả phòng) và đang ở trạng thái Chờ xử lý (`Reported`) hoặc Đang sửa chữa (`In_Progress`). |
| **Kết quả mong đợi** | Sự cố được chuyển sang trạng thái "Đã khắc phục" (`Resolved`), giải pháp sửa chữa và chi phí được ghi nhận vào `MaintenanceLogs`, phòng học tự động cập nhật từ "Bảo trì" (`Maintenance`) sang "Sẵn sàng" (`Available`) và hiển thị xanh trở lại trên sơ đồ lịch mượn phòng. |
| **Luồng chính** | 1. Cán bộ truy cập tab "Báo cáo sự cố & Lịch sử bảo trì".<br>2. Hệ thống hiển thị danh sách các sự cố cần xử lý, sắp xếp theo mức độ ưu tiên (Khẩn cấp, Nghiêm trọng, Trung bình, Thấp).<br>3. Cán bộ chọn xem chi tiết sự cố: Phòng học, thiết bị gặp sự cố, người báo cáo, hình ảnh hiện trường và mô tả hư hỏng.<br>4. Cán bộ bấm nút chức năng (`...`) và chọn "Tiếp nhận & Chuyển kỹ thuật".<br>5. Cán bộ nhập thông tin phân công: Đơn vị/nhân viên kỹ thuật tiếp nhận, phương án xử lý dự kiến và ngày hẹn hoàn thành.<br>6. Hệ thống chuyển trạng thái sự cố sang "Đang sửa chữa" (`In_Progress`) và chuyển phòng tương ứng sang "Bảo trì" (`Maintenance`) để khóa nhận đơn mới.<br>7. Nhân viên kỹ thuật tiến hành khắc phục, thay thế linh kiện hoặc sửa chữa thiết bị tại phòng.<br>8. Cán bộ trực kiểm tra thực tế, vận hành thử thiết bị (máy chiếu, âm thanh, điều hòa) sau khi sửa.<br>9. Cán bộ bấm nút chức năng (`...`) tại dòng sự cố và chọn "Nghiệm thu & Mở lại phòng" (Thao tác 1-Click).<br>10. Hệ thống hiển thị hộp thoại nghiệm thu: Cho phép nhập mô tả giải pháp kỹ thuật đã xử lý, chi phí bảo trì (nếu có) và tùy chọn "Mở lại phòng ngay lập tức".<br>11. Cán bộ nhấn "Xác nhận nghiệm thu & Mở phòng".<br>12. Hệ thống cập nhật trạng thái sự cố thành "Đã khắc phục" (`Resolved`), lưu thời gian và cán bộ nghiệm thu.<br>13. Hệ thống tự động chuyển trạng thái phòng học từ "Bảo trì" (`Maintenance`) về "Sẵn sàng" (`Available`).<br>14. Hệ thống lưu vết kiểm toán vào bảng `MaintenanceLogs`.<br>15. Hệ thống gửi thông báo hoàn tất đến người báo cáo và hiển thị phòng trống sẵn sàng trên lịch tổng thể. |
| **Luồng thay thế** | 3a. Sự cố thuộc mức độ Khẩn cấp (chập điện, vỡ kính, hỏng toàn bộ điều hòa) → Hệ thống tự động kích hoạt chế độ khóa phòng bảo trì khẩn cấp ngay khi đơn báo cáo được gửi lên, đồng thời gửi cảnh báo đỏ đến quản trị viên.<br>5a. Sự cố nhỏ không ảnh hưởng đến an toàn và việc dạy học (cháy 1 bóng đèn phụ, mất remote dự phòng) → Cán bộ chọn không khóa phòng, phòng vẫn giữ trạng thái hoạt động bình thường trong thời gian chờ linh kiện.<br>7a. Thiết bị hư hỏng nghiêm trọng không thể sửa chữa tại chỗ → Cán bộ liên kết sang chức năng Quản lý kho (`UC-QL08`) để thu hồi thiết bị hỏng về kho thanh lý và xuất thiết bị mới từ kho gắn vào phòng.<br>9a. Sau khi sửa chữa, kiểm tra thực tế thiết bị vẫn chưa hoạt động ổn định → Cán bộ từ chối nghiệm thu, nhập yêu cầu khắc phục tiếp và chuyển trạng thái về "Yêu cầu kiểm tra lại". |

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL07`
- **Tên Use Case:** Tiếp nhận báo cáo sự cố & Nghiệm thu mở lại phòng 1-click
- **Tác nhân chính:** Cán bộ trực ca, Nhân viên kỹ thuật bảo trì, Trưởng đơn vị (`Manager`, `Admin`)
- **Mục đích:** Quản lý quy trình xử lý sự cố thiết bị/cơ sở vật chất phòng học từ khi phát sinh báo cáo đến khi sửa chữa hoàn tất và kích hoạt mở phòng hoạt động trở lại chỉ bằng 1 cú nhấp chuột.
- **Tiền điều kiện:** Phòng học hoặc thiết bị gặp sự cố kỹ thuật.
- **Hậu điều kiện:** Sự cố được chuyển trạng thái `Resolved`. Phòng học được cập nhật từ `Maintenance` sang `Available` và hiển thị trên lịch phục vụ người học.

#### 2. Luồng sự kiện chính
1. Cán bộ truy cập tab **"Báo cáo sự cố & Lịch sử bảo trì"** (`/admin/incidents`).
2. Cán bộ xem danh sách sự cố với các mức độ nghiêm trọng: `Thấp`, `Trung bình`, `Nghiêm trọng`, `Khẩn cấp`.
3. Khi nhận sự cố mới: Cán bộ bấm nút **`...`** tại dòng sự cố $\rightarrow$ chọn **"Tiếp nhận & Chuyển kỹ thuật"**.
4. Cán bộ nhập phương án xử lý, người tiếp nhận sửa chữa, ngày dự kiến hoàn thành. Trạng thái sự cố chuyển thành `In_Progress` (Đang sửa chữa).
5. Sau khi đội ngũ kỹ thuật khắc phục xong thiết bị:
   - Cán bộ kiểm tra thực tế tại phòng học (bật thử máy chiếu, điều hòa, hệ thống mạng).
   - Cán bộ bấm nút **`...`** tại dòng sự cố $\rightarrow$ chọn **"Nghiệm thu & Mở lại phòng"** (Thao tác 1-Click).
6. Hệ thống hiển thị hộp thoại xác nhận nghiệm thu:
   - Cho phép nhập chi phí bảo trì (nếu có) và mô tả giải pháp sửa chữa đã thực hiện.
   - Tùy chọn: `Mở lại phòng học ngay lập tức để tiếp nhận đặt phòng`.
7. Cán bộ nhấn **"Xác nhận nghiệm thu & Mở phòng"**.
8. Hệ thống đồng bộ:
   - Chuyển trạng thái sự cố thành `Resolved` (`Đã khắc phục`).
   - Tự động cập nhật trạng thái phòng tương ứng từ `Maintenance` về `Available`.
   - Ghi nhận lịch sử bảo trì hoàn tất vào bảng `MaintenanceLogs`.
9. Phòng lập tức xuất hiện trở lại trạng thái xanh trên Sơ đồ lịch mượn phòng.

---

### UC-QL08: Quản lý kho thiết bị, Phân bổ & Luân chuyển theo phòng

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL08`
- **Tên Use Case:** Quản lý kho thiết bị, Phân bổ & Luân chuyển theo phòng
- **Tác nhân chính:** Cán bộ quản lý thiết bị (`Employee`, `Manager`, `Admin`)
- **Mục đích:** Theo dõi số lượng thiết bị tổng, thiết bị sẵn sàng trong kho, phân bổ thiết bị vào từng phòng học và điều chuyển thiết bị khi cần thay thế.
- **Tiền điều kiện:** Cán bộ có quyền quản lý tài sản cơ sở vật chất.
- **Hậu điều kiện:** Dữ liệu tồn kho và dữ liệu thiết bị gắn theo phòng được cập nhật chính xác.

#### 2. Luồng sự kiện chính
1. Cán bộ truy cập tab **"Quản lý thiết bị & Tài sản"** (`/admin/equipments`).
2. Giao diện cung cấp 3 chế độ xem: **Kho tổng**, **Theo phòng học**, và **Loại thiết bị**.
3. **Phân bổ thiết bị từ kho vào phòng:**
   - Cán bộ chọn thiết bị sẵn sàng trong kho (ví dụ: *Bộ chia HDMI, Micro không dây*).
   - Nhấp vào nút **`...`** $\rightarrow$ chọn **"Phân bổ vào phòng"**.
   - Chọn phòng học đích từ danh sách 105 phòng và nhập số lượng điều chuyển.
   - Nhấn **"Xác nhận phân bổ"**.
   - Hệ thống trừ số lượng sẵn sàng tại kho tổng và cộng vào số lượng thiết bị của phòng tương ứng.
4. **Thu hồi thiết bị từ phòng về kho:**
   - Tại tab "Theo phòng học", cán bộ chọn phòng học cần bảo dưỡng thiết bị.
   - Bấm nút **`...`** tại thiết bị tương ứng $\rightarrow$ chọn **"Thu hồi về kho"**.
   - Nhập lý do (bảo dưỡng định kỳ, phòng chuyển đổi công năng).
   - Hệ thống cập nhật giảm số lượng tại phòng và hoàn lại vào kho tổng.

---

### UC-QL09: Lập biên bản vi phạm, Đính kèm chứng cứ & Áp dụng chế tài cấm mượn

#### Bảng đặc tả Use Case chuẩn báo cáo Khóa luận

| Mục | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | Lập biên bản vi phạm & Áp dụng chế tài mượn phòng |
| **Actor** | Cán bộ quản lý phòng / Thủ thư trực ca / Quản trị viên (`Employee`, `Manager`, `Admin`) |
| **Mục tiêu** | Ghi nhận hành vi vi phạm nội quy sử dụng phòng (làm hư hỏng trang thiết bị, gây mất trật tự nghiêm trọng, gian lận thông tin), tải tệp minh chứng và áp dụng chế tài cấm mượn phòng đối với người vi phạm |
| **Tiền điều kiện** | • Cán bộ đã đăng nhập với vai trò Thủ thư / Quản lý / Admin.<br>• Đã xác định được đối tượng vi phạm (Mã số sinh viên MSSV hoặc Mã số giảng viên MSGV) và hành vi sai phạm cụ thể. |
| **Kết quả mong đợi** | Biên bản vi phạm được lưu trữ trong CSDL, tài liệu/hình ảnh chứng cứ được tải lên hệ thống lưu trữ MinIO Storage an toàn, lệnh cấm mượn phòng được kích hoạt, tài khoản người vi phạm bị khóa quyền đăng ký phòng và thông báo kỷ luật được gửi đến người vi phạm. |
| **Luồng chính** | 1. Cán bộ truy cập tab "Xử lý vi phạm & Chế tài mượn".<br>2. Cán bộ nhấn nút "+ Lập biên bản vi phạm".<br>3. Hệ thống hiển thị biểu mẫu lập biên bản.<br>4. Cán bộ nhập mã định danh người vi phạm (MSSV/MSGV).<br>5. Hệ thống tự động tra cứu và hiển thị thông tin người dùng (Họ và tên, Email, Lớp, Khoa).<br>6. Cán bộ chọn phòng học xảy ra sự việc, thời điểm xảy ra và phân loại hành vi vi phạm (Hư hỏng tài sản, Gây mất trật tự nghiêm trọng, Sử dụng sai mục đích, Gian lận điểm danh, Khác).<br>7. Cán bộ nhập nội dung mô tả chi tiết diễn biến sự việc và số tiền bồi thường thiệt hại (nếu có).<br>8. Cán bộ tải lên các tệp minh chứng (ảnh hiện trường hư hại, biên bản giấy quét dạng PDF/PNG/JPG).<br>9. Cán bộ thiết lập chế tài: Chọn thời hạn cấm mượn phòng (Cảnh cáo nhắc nhở / Cấm 7 ngày / 14 ngày / 30 ngày / Học kỳ 90 ngày / Vĩnh viễn).<br>10. Cán bộ kiểm tra lại thông tin và nhấn "Lưu biên bản & Thi hành chế tài".<br>11. Hệ thống lưu biên bản vi phạm vào bảng `Violations`, lưu tệp chứng cứ lên MinIO và tạo lệnh cấm trong bảng `UserRestrictions`.<br>12. Hệ thống tự động khóa tính năng đăng ký mượn phòng trên tài khoản của người vi phạm.<br>13. Hệ thống gửi email thông báo kỷ luật kèm trích lục biên bản, mức đền bù và hướng dẫn thủ tục khiếu nại/khắc phục đến người vi phạm.<br>14. Hệ thống thông báo lập biên bản thành công và làm mới danh sách. |
| **Luồng thay thế** | 4a. Mã số người dùng không tồn tại trên hệ thống → Hệ thống báo lỗi *"Không tìm thấy thông tin tài khoản với mã [MSSV/MSGV]"*, yêu cầu cán bộ kiểm tra và nhập lại.<br>8a. Tệp minh chứng vượt quá dung lượng cho phép (> 10MB) hoặc sai định dạng → Hệ thống từ chối tệp và yêu cầu chọn lại tệp ảnh hoặc PDF hợp lệ.<br>9a. Người dùng hiện đang có lệnh cấm mượn phòng chưa hết hạn → Hệ thống cảnh báo *"Người dùng đang có lệnh cấm còn hiệu lực"*, cán bộ chọn gia hạn thêm thời gian cấm hoặc nâng mức chế tài kỷ luật cao hơn. |

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL09`
- **Tên Use Case:** Lập biên bản vi phạm, Đính kèm chứng cứ & Áp dụng chế tài cấm mượn
- **Tác nhân chính:** Cán bộ trực ca, Quản lý đơn vị, Quản trị viên
- **Mục đích:** Lập biên bản ghi nhận hành vi sai phạm quy chế (làm hỏng trang thiết bị, gây mất trật tự nghiêm trọng, gian lận thông tin), tải tệp hình ảnh/chứng cứ lên MinIO Storage và áp dụng chế tài cấm mượn phòng có thời hạn hoặc vĩnh viễn.
- **Tiền điều kiện:** Người dùng có hành vi vi phạm trong hoặc sau quá trình mượn phòng.
- **Hậu điều kiện:** Biên bản vi phạm được lưu trữ, tệp đính kèm được bảo mật trên MinIO, quyền mượn phòng của người dùng bị khóa theo thời hạn quy định.

#### 2. Luồng sự kiện chính
1. Cán bộ truy cập tab **"Xử lý vi phạm & Chế tài mượn"** (`/admin/violations`).
2. Cán bộ nhấn nút **"+ Lập biên bản vi phạm"**.
3. Hệ thống mở biểu mẫu tiếp nhận thông tin vi phạm:
   - Nhập Mã sinh viên/Mã giảng viên người vi phạm (hệ thống tự động tra cứu họ tên, lớp, khoa).
   - Chọn phòng xảy ra sự việc và khung giờ.
   - Chọn loại vi phạm: `Hư hỏng tài sản`, `Mất trật tự nghiêm trọng`, `Sử dụng sai mục đích`, `Gian lận điểm danh`, `Khác`.
   - Nhập nội dung mô tả chi tiết diễn biến sự việc.
   - Chọn mức bồi thường thiệt hại (nếu có, tính bằng VNĐ).
4. **Đính kèm tài liệu chứng cứ:**
   - Cán bộ bấm tải tệp: Chọn ảnh hiện trường chụp qua điện thoại (`.png`, `.jpg`, `.jpeg`) hoặc biên bản quét PDF (`.pdf`).
   - Hệ thống kiểm tra: Dung lượng tối đa 10MB/tệp, tối đa 5 tệp, quét định dạng hợp lệ.
   - Hệ thống tải trực tiếp tệp lên MinIO Object Storage, cấp `ObjectKey` duy nhất và liên kết với biên bản.
5. **Thiết lập chế tài cấm mượn phòng:**
   - Cán bộ tích chọn: `Kích hoạt lệnh cấm mượn phòng`.
   - Chọn khung thời hạn chế tài: `7 ngày`, `14 ngày`, `30 ngày`, `Học kỳ hiện tại (90 ngày)`, hoặc `Vĩnh viễn`.
6. Cán bộ nhấn **"Lưu biên bản & Thi hành chế tài"**.
7. Hệ thống:
   - Lưu biên bản vào bảng `Violations`.
   - Tạo bản ghi cấm mượn trong bảng `UserRestrictions` với trạng thái `Active`.
   - Khóa tức thời tính năng đặt phòng trên tài khoản của người vi phạm.
   - Gửi thông báo kèm nội dung biên bản và hướng dẫn thủ tục bồi thường/khiếu nại về email của người dùng.

---

### UC-QL10: Xử lý giải trình, Đánh giá khắc phục & Phê duyệt gỡ cấm sớm

#### Bảng đặc tả Use Case chuẩn báo cáo Khóa luận

| Mục | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | Xử lý giải trình & Phê duyệt gỡ lệnh cấm mượn phòng |
| **Actor** | Trưởng đơn vị quản lý / Quản trị viên (`Manager`, `Admin`) |
| **Mục tiêu** | Xem xét hồ sơ giải trình, khiếu nại hoặc biên lai bồi thường khắc phục hậu quả của người bị kỷ luật để quyết định gỡ bỏ lệnh cấm mượn phòng trước thời hạn |
| **Tiền điều kiện** | • Người dùng đang có lệnh cấm mượn phòng ở trạng thái Có hiệu lực (`Active`).<br>• Cán bộ đăng nhập có vai trò Trưởng đơn vị (`Manager`) hoặc Quản trị viên (`Admin`).<br>• Người dùng đã gửi đơn giải trình kèm minh chứng khắc phục (biên lai nộp phạt/đền bù, bản kiểm điểm). |
| **Kết quả mong đợi** | Lệnh cấm mượn phòng được gỡ bỏ (chuyển sang trạng thái `Revoked`), quyền đăng ký phòng của người dùng được khôi phục bình thường và hệ thống gửi thông báo xác nhận đến người dùng. |
| **Luồng chính** | 1. Cán bộ truy cập danh sách "Lệnh cấm mượn phòng" trong tab Xử lý vi phạm.<br>2. Cán bộ tìm kiếm người dùng theo MSSV/MSGV hoặc lọc các hồ sơ có yêu cầu giải trình.<br>3. Cán bộ bấm xem chi tiết hồ sơ: Xem biên bản vi phạm gốc, tệp ảnh minh chứng hư hại ban đầu và đơn giải trình kèm biên lai khắc phục của người dùng.<br>4. Cán bộ thẩm định tính xác thực của chứng từ bồi thường và thái độ tiếp thu.<br>5. Cán bộ bấm nút chức năng (`...`) tại dòng lệnh cấm và chọn "Phê duyệt gỡ lệnh cấm".<br>6. Hệ thống hiển thị hộp thoại xác nhận gỡ lệnh cấm mượn phòng.<br>7. Cán bộ nhập căn cứ / lý do gỡ cấm (ví dụ: *Người mượn đã hoàn tất bồi thường thiệt hại và nộp bản kiểm điểm theo biên bản số...*).<br>8. Cán bộ nhấn "Xác nhận gỡ cấm".<br>9. Hệ thống cập nhật trạng thái lệnh cấm thành "Đã gỡ" (`Revoked`), ghi nhận cán bộ phê duyệt và thời gian thực hiện.<br>10. Hệ thống mở khóa quyền đăng ký mượn phòng cho tài khoản người dùng trên toàn hệ thống.<br>11. Hệ thống lưu vết kiểm toán vào nhật ký quản trị.<br>12. Hệ thống gửi email và thông báo chúc mừng kèm lời nhắc nhở tuân thủ nội quy đến người dùng.<br>13. Hệ thống thông báo thao tác gỡ cấm thành công. |
| **Luồng thay thế** | 4a. Chứng từ bồi thường chưa hợp lệ hoặc chưa khắc phục xong hậu quả → Cán bộ chọn "Từ chối gỡ cấm", nhập lý do phản hồi yêu cầu người dùng bổ sung chứng từ hợp lệ.<br>7a. Cán bộ để trống lý do gỡ cấm → Hệ thống cảnh báo *"Lý do giải trình/căn cứ gỡ cấm là bắt buộc"* và yêu cầu nhập thông tin trước khi hoàn tất. |

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL10`
- **Tên Use Case:** Xử lý giải trình, Đánh giá khắc phục & Phê duyệt gỡ cấm sớm
- **Tác nhân chính:** Trưởng đơn vị (`Manager`), Quản trị viên (`Admin`)
- **Mục đích:** Xem xét đơn khiếu nại/giải trình của sinh viên, xác minh biên lai nộp tiền đền bù hư hỏng hoặc hoàn thành cam kết khắc phục để phê duyệt gỡ lệnh cấm mượn phòng trước thời hạn.
- **Tiền điều kiện:** Người dùng đang có lệnh cấm mượn phòng `Active` và đã nộp đơn xin khắc phục.
- **Hậu điều kiện:** Lệnh cấm mượn chuyển sang trạng thái `Revoked` (Đã gỡ), người dùng được khôi phục quyền đặt phòng bình thường.

#### 2. Luồng sự kiện chính
1. Trưởng đơn vị truy cập danh sách **"Lệnh cấm mượn phòng"** trong tab Xử lý vi phạm.
2. Tìm sinh viên cần xem xét theo MSSV.
3. Cán bộ bấm xem chi tiết hồ sơ: Xem lý do cấm, biên bản gốc, tệp ảnh chứng cứ đính kèm qua cửa sổ xem trước (Preview Modal).
4. Cán bộ xem đơn giải trình và bằng chứng khắc phục (ví dụ: *Biên lai chuyển khoản bồi hoàn mua mới remote máy chiếu, bản tự kiểm điểm có xác nhận của Cố vấn học tập*).
5. Cán bộ nhấp vào nút **`...`** tại dòng lệnh cấm $\rightarrow$ chọn **"Phê duyệt gỡ lệnh cấm"**.
6. Hệ thống hiển thị Modal xác nhận gỡ cấm:
   - Cán bộ bắt buộc nhập căn cứ gỡ cấm: *"Sinh viên đã hoàn tất bồi thường thiệt hại và có thái độ tiếp thu tốt theo biên bản số..."*.
7. Cán bộ bấm **"Xác nhận gỡ cấm"**.
8. Hệ thống:
   - Chuyển trạng thái lệnh cấm thành `Revoked`.
   - Lưu thời gian gỡ cấm và ID cán bộ phê duyệt vào `RevokedAt`, `RevokedBy`.
   - Mở khóa quyền đặt phòng cho sinh viên trên toàn hệ thống.
   - Gửi thông báo chúc mừng và nhắc nhở tuân thủ nội quy đến tài khoản sinh viên.

---

### UC-QL11: Quản lý danh mục phòng học, Bộ 16 tiết HUIT & Khóa/Mở phòng

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL11`
- **Tên Use Case:** Quản lý danh mục phòng học, Bộ 16 tiết HUIT & Khóa/Mở phòng
- **Tác nhân chính:** Quản trị viên (`Admin`), Trưởng đơn vị (`Manager`)
- **Mục đích:** Khởi tạo, chỉnh sửa thông tin 105 phòng học tại HUIT, gán phòng vào đúng bộ 16 tiết học chuẩn (Lý thuyết hoặc Thực hành) và chủ động khóa/mở phòng phục vụ công tác vệ sinh, sửa chữa.
- **Tiền điều kiện:** Có quyền quản trị danh mục hệ thống.
- **Hậu điều kiện:** Dữ liệu phòng học được cập nhật; người dùng tra cứu lịch sẽ thấy ngay trạng thái mới nhất.

#### 2. Luồng sự kiện chính
1. Cán bộ truy cập tab **"Quản lý phòng & Cơ sở vật chất"** (`/admin/rooms`).
2. **Khóa phòng đột xuất (Chuyển sang bảo trì):**
   - Cán bộ tìm phòng cần thao tác (ví dụ: `A204`).
   - Bấm nút **`...`** tại dòng phòng $\rightarrow$ chọn **"Khóa phòng / Bảo trì"**.
   - Nhập lý do khóa: *"Sơn lại tường và sửa điều hòa từ ngày 10/11 đến 12/11"*.
   - Hệ thống cảnh báo nếu đang có đơn đã duyệt trong khoảng thời gian này.
   - Nhấn xác nhận. Phòng chuyển sang trạng thái `Maintenance` màu cam, toàn bộ người dùng bên ngoài không thể chọn phòng này trên lịch.
3. **Mở phòng vận hành:**
   - Tại phòng đang bảo trì, bấm nút **`...`** $\rightarrow$ chọn **"Mở phòng vận hành"**.
   - Phòng chuyển về trạng thái `Available` màu xanh lá cây, sẵn sàng nhận đơn.
4. **Cập nhật thông số phòng:**
   - Bấm nút **`...`** $\rightarrow$ chọn **"Chỉnh sửa thông tin"**.
   - Cho phép cập nhật: Tên phòng, Tòa nhà, Tầng, Loại phòng (`RoomTypeId`), Sức chứa người tối đa, Danh mục trang thiết bị cố định.
   - Bấm **"Lưu thay đổi"**.

---

### UC-QL12: Phân công lịch trực tuần, Điểm danh & Ghi nhật ký sổ trực

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL12`
- **Tên Use Case:** Phân công lịch trực tuần, Điểm danh & Ghi nhật ký sổ trực
- **Tác nhân chính:** Trưởng đơn vị (`Manager`), Thủ thư trực ban (`Employee`)
- **Mục đích:** Quản lý lịch phân ca trực hàng tuần của nhân viên thư viện, điểm danh vào/ra ca và ghi chép bàn giao tài sản, ghi chú sự cố phát sinh trong ca vào Sổ trực điện tử.
- **Tiền điều kiện:** Cán bộ có tài khoản nhân sự trực thuộc đơn vị.
- **Hậu điều kiện:** Nhật ký sổ trực được lưu vết an toàn, phục vụ đối soát ca trực khi phát sinh khiếu nại hoặc mất mát tài sản.

#### 2. Luồng sự kiện chính
1. **Phân ca trực (Dành cho Quản lý):**
   - Quản lý truy cập tab **"Ca trực & Sổ trực"** (`/admin/shifts`).
   - Chọn tuần làm việc từ lịch tuần.
   - Nhấn **"+ Phân ca trực mới"**: Chọn cán bộ trực, chọn ca (Ca sáng: `07:00 - 11:30`, Ca chiều: `12:30 - 17:00`, Ca tối: `17:00 - 20:30`), chọn khu vực phụ trách (Thư viện tầng 3, Tòa A).
   - Nhấn lưu. Lịch trực hiển thị trực quan dạng lưới tuần.
2. **Điểm danh vào ca & Mở sổ trực (Dành cho Thủ thư):**
   - Thủ thư đến ca trực, đăng nhập hệ thống, bấm **"Vào ca trực"** (`Check-in ca`).
   - Hệ thống ghi nhận thời gian bắt đầu ca thực tế.
3. **Ghi nhật ký & Bàn giao ca (Dành cho Thủ thư):**
   - Khi kết thúc ca, thủ thư mở biểu mẫu Sổ trực nhật ký ca.
   - Nhập nội dung: Số lượng phòng đã phục vụ, các sự việc bất thường trong ca (ví dụ: *Phòng TV02 làm ồn đã nhắc nhở, nhặt được 1 thẻ sinh viên bỏ quên tại bàn trực*).
   - Kiểm đếm tài sản bàn giao: Số chìa khóa phòng, số remote máy chiếu đang giữ tại quầy.
   - Nhập tên nhân viên ca sau tiếp nhận bàn giao.
   - Bấm **"Chốt ca & Ký sổ trực"**.
   - Hệ thống khóa sổ trực ca, ghi nhận `HandoverNotes` và thời gian kết thúc ca.

---

### UC-QL13: Quản lý nhân sự, Phân quyền đơn vị (Scope RBAC) & Hồ sơ công tác

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL13`
- **Tên Use Case:** Quản lý nhân sự, Phân quyền đơn vị (Scope RBAC) & Hồ sơ công tác
- **Tác nhân chính:** Quản trị viên (`Admin`)
- **Mục đích:** Quản lý danh sách tài khoản cán bộ/thủ thư, phân bổ đúng đơn vị quản lý (`DepartmentId`), cấp quyền vai trò (Role-Based Access Control) và tạm khóa tài khoản khi nhân viên nghỉ việc hoặc chuyển công tác.
- **Tiền điều kiện:** Có quyền quản trị hệ thống cấp cao nhất (`Admin`).
- **Hậu điều kiện:** Quyền hạn tài khoản được áp dụng ngay lập tức cho các phiên đăng nhập JWT.

#### 2. Luồng sự kiện chính
1. Quản trị viên truy cập tab **"Quản lý Nhân sự & Thủ thư"** (`/admin/employees`).
2. Xem danh sách cán bộ: Mã nhân viên, Họ và tên, Email HUIT, Đơn vị/Khoa trực thuộc, Vai trò (`Admin`, `Manager`, `Employee`), Trạng thái hoạt động.
3. **Thêm mới nhân sự:**
   - Nhấn nút **"+ Thêm nhân sự mới"**.
   - Nhập thông tin định danh: Mã nhân viên (`NVxxx`), Họ tên, Email trường, Số điện thoại.
   - Gán đơn vị trực thuộc (ví dụ: *Trung tâm Thư viện*, *Khoa Công nghệ Thông tin*).
   - Gán vai trò quyền hạn.
   - Bấm **"Khởi tạo tài khoản"**. Hệ thống tạo tài khoản Identity và gửi mật khẩu tạm thời qua email công vụ.
4. **Cập nhật phân quyền / Đổi đơn vị:**
   - Bấm nút **`...`** tại dòng cán bộ $\rightarrow$ chọn **"Phân quyền / Đổi đơn vị"**.
   - Cập nhật đơn vị quản lý mới hoặc nâng cấp quyền.
   - Bấm **"Lưu thay đổi"**. Token JWT của cán bộ sẽ phản ánh quyền mới trong lần làm mới phiên tiếp theo.
5. **Khóa tài khoản:**
   - Bấm nút **`...`** $\rightarrow$ chọn **"Khóa tài khoản"**. Xác nhận lý do. Tài khoản bị vô hiệu hóa đăng nhập ngay lập tức.

---

### UC-QL14: Giám sát sơ đồ lịch tổng thể (Timetable Grid) & Điều phối tức thời

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL14`
- **Tên Use Case:** Giám sát sơ đồ lịch tổng thể (Timetable Grid) & Điều phối tức thời
- **Tác nhân chính:** Cán bộ trực ca, Quản lý đơn vị, Quản trị viên
- **Mục đích:** Cung cấp góc nhìn toàn cảnh về tình trạng hoạt động của toàn bộ 105 phòng học theo trục thời gian trong ngày/tuần, hỗ trợ phát hiện sớm nguy cơ xung đột lịch và điều phối phòng khẩn cấp.
- **Tiền điều kiện:** Người dùng đã đăng nhập hệ thống quản lý.
- **Hậu điều kiện:** Nắm bắt chính xác hiện trạng phòng thời gian thực, thực hiện can thiệp lịch kịp thời.

#### 2. Luồng sự kiện chính
1. Cán bộ truy cập tab **"Lịch tổng thể"** (`/admin/timetable`).
2. Hệ thống hiển thị bảng ma trận lưới thời gian:
   - Trục dọc: Danh sách phòng học, phân nhóm theo Tòa nhà / Tầng.
   - Trục ngang: Các khung giờ / Ca tiết học từ `06:30` đến `21:30`.
   - Các khối màu trực quan:
     - **Màu xanh lá:** Phòng trống (`Available`).
     - **Màu xanh dương đậm:** Đang có lớp/phiên sử dụng (`InUse`).
     - **Màu vàng cam:** Đã duyệt chờ đến giờ (`Reserved`).
     - **Màu xám/đỏ:** Đang bảo trì / khóa phòng (`Maintenance`).
3. Cán bộ nhấp chuột vào một khối phiên bất kỳ để xem nhanh Tooltip: Người mượn, môn học/mục đích, số người, thời gian check-in.
4. **Điều phối phòng khẩn cấp:**
   - Khi một phòng gặp sự cố mất điện đột xuất, cán bộ có thể bấm chọn phiên đang chạy và chọn chức năng **"Điều chuyển sang phòng trống khác"**.
   - Hệ thống gợi ý danh sách phòng trống tương đương về sức chứa và trang thiết bị trong cùng khung giờ.
   - Cán bộ xác nhận điều chuyển. Hệ thống cập nhật phòng mới cho phiên và gửi SMS/Email thông báo vị trí phòng mới cho sinh viên trong lớp.

---

### UC-QL15: Tổng hợp báo cáo thống kê & Đo lường chỉ số hiệu suất KPI

#### 1. Thông tin chung
- **Mã Use Case:** `UC-QL15`
- **Tên Use Case:** Tổng hợp báo cáo thống kê & Đo lường chỉ số hiệu suất KPI
- **Tác nhân chính:** Trưởng đơn vị (`Manager`), Quản trị viên hệ thống (`Admin`)
- **Mục đích:** Cung cấp các biểu đồ phân tích dữ liệu, đo lường công suất khai thác phòng, tỷ lệ hủy/vắng mặt (No-Show Rate), tần suất xảy ra sự cố thiết bị và xuất báo cáo phục vụ họp giao ban trường.
- **Tiền điều kiện:** Người dùng có vai trò `Manager` hoặc `Admin`.
- **Hậu điều kiện:** Dữ liệu thống kê được kết xuất trực quan và có thể xuất ra file Microsoft Excel (`.xlsx`) hoặc PDF.

#### 2. Luồng sự kiện chính
1. Cán bộ truy cập tab **"Tổng quan"** (`/admin/overview`) hoặc mục Báo cáo thống kê.
2. Cán bộ chọn bộ lọc thời gian: *Hôm nay, Tuần này, Tháng này, Học kỳ I, Năm học 2026-2027* và lọc theo đơn vị quản lý.
3. Hệ thống kết xuất Dashboard điều hành với các chỉ số KPI trọng điểm:
   - **Tỷ lệ lấp đầy phòng (Room Utilization Rate):** $\frac{\text{Tổng giờ sử dụng thực tế}}{\text{Tổng giờ mở cửa khả dụng}} \times 100\%$.
   - **Tỷ lệ vắng mặt No-Show:** $\frac{\text{Số lượt đơn bị hủy do vắng mặt}}{\text{Tổng số lượt đơn đã duyệt}} \times 100\%$.
   - **Thời gian xử lý sự cố trung bình (MTTR - Mean Time To Repair):** Số giờ trung bình từ lúc báo sự cố đến khi nghiệm thu mở lại phòng.
   - **Top 5 phòng có tần suất sử dụng cao nhất** và **Top 5 lỗi thiết bị thường gặp nhất**.
4. **Xuất báo cáo dữ liệu:**
   - Cán bộ nhấn nút **"Xuất báo cáo Excel"**.
   - Hệ thống tổng hợp dữ liệu chi tiết từng lượt mượn, điểm khảo sát bàn giao, danh sách sự cố và tải file về máy tính.

---

## 4. BẢNG ÁNH XẠ USE CASE - API ENDPOINT - THỰC THỂ CSDL

| Mã Use Case | Phương thức & API Endpoint Backend | Thực thể / Bảng CSDL tác động | Quyền truy cập tối thiểu |
|:---:|---|---|:---:|
| **UC-QL01** | `POST /api/Bookings/{id}/approve`<br>`POST /api/Bookings/{id}/reject`<br>`POST /api/Bookings/bulk-approve` | `Bookings`, `BookingDetails`, `ApprovalHistories`, `UsageSessions` | `Employee` (Theo đơn vị) |
| **UC-QL02** | `GET /api/Bookings/auto-approval-setting`<br>`PUT /api/Bookings/auto-approval-setting`<br>`POST /api/Bookings/approve-pending-auto` | `SystemSettings`, `ApprovalHistories` | `Manager` / `Admin` |
| **UC-QL03** | `POST /api/Bookings/{id}/cancel-by-staff`<br>`POST /api/Bookings/bulk-cancel` | `Bookings`, `BookingDetails`, `UsageSessions`, `ApprovalHistories` | `Employee` / `Manager` |
| **UC-QL04** | `POST /api/UsageSessions/checkin-by-code`<br>`POST /api/UsageSessions/{id}/checkin`<br>`Worker: BookingNoShowWatcher` | `UsageSessions`, `Bookings`, `Rooms`, `NotificationLogs` | `Employee` / `System` |
| **UC-QL05** | `POST /api/UsageSessions/{id}/checkout-survey` | `UsageSessions`, `HandoverSurveys`, `Rooms` | `Employee` / `Manager` |
| **UC-QL06** | `POST /api/UsageSessions/{id}/reminders`<br>`GET /api/UsageSessions/{id}/reminders` | `SessionReminders`, `UsageSessions`, `Violations` | `Employee` |
| **UC-QL07** | `GET /api/Incidents`<br>`PUT /api/Incidents/{id}/status`<br>`POST /api/Incidents/{id}/resolve-and-open-room` | `Incidents`, `MaintenanceLogs`, `Rooms` | `Employee` / `Manager` |
| **UC-QL08** | `GET /api/Equipments/warehouse`<br>`POST /api/Equipments/allocate`<br>`POST /api/Equipments/recall` | `Equipments`, `RoomEquipments`, `EquipmentAllocations` | `Employee` / `Manager` |
| **UC-QL09** | `POST /api/Violations`<br>`POST /api/Violations/{id}/attachments`<br>`GET /api/Violations/attachments/{attId}/view` | `Violations`, `ViolationAttachments`, `UserRestrictions` | `Employee` / `Manager` |
| **UC-QL10** | `GET /api/Violations/restrictions`<br>`POST /api/Violations/restrictions/{id}/revoke` | `UserRestrictions`, `Violations`, `AuditLogs` | `Manager` / `Admin` |
| **UC-QL11** | `GET /api/Rooms`<br>`POST /api/Rooms`<br>`PUT /api/Rooms/{id}/status` | `Rooms`, `RoomTypes`, `TimeSlots` | `Manager` / `Admin` |
| **UC-QL12** | `GET /api/Shifts/week`<br>`POST /api/Shifts`<br>`POST /api/Shifts/{id}/handover-log` | `StaffShifts`, `ShiftHandovers` | `Employee` / `Manager` |
| **UC-QL13** | `GET /api/Users/staff`<br>`POST /api/Users/staff`<br>`PUT /api/Users/{id}/scope-role` | `AspNetUsers`, `AspNetUserRoles`, `Departments` | `Admin` |
| **UC-QL14** | `GET /api/Timetable/grid`<br>`POST /api/UsageSessions/{id}/emergency-relocate` | `Rooms`, `UsageSessions`, `Bookings` | `Employee` / `Manager` |
| **UC-QL15** | `GET /api/Reports/dashboard-kpi`<br>`GET /api/Reports/export-excel` | `Bookings`, `UsageSessions`, `Incidents`, `HandoverSurveys` | `Manager` / `Admin` |

---

> **Ghi chú nghiệm thu:** Tài liệu này được biên soạn bám sát 100% hiện trạng mã nguồn thực tế của hệ thống HUIT-RoMan (gồm ASP.NET Core Web API 8.0, PostgreSQL 16 và React 18 / TypeScript). Mọi quy chuẩn được thiết kế đồng bộ với Đề cương Khóa luận Tốt nghiệp CNTT-KLCN236 và Quy chế Khai thác Cơ sở vật chất Trường Đại học Công Thương TP. Hồ Chí Minh.

