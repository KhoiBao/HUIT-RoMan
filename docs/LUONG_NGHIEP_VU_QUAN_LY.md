# TÀI LIỆU ĐẶC TẢ TẤT CẢ LUỒNG NGHIỆP VỤ PHÂN HỆ QUẢN LÝ & VẬN HÀNH
## HỆ THỐNG QUẢN LÝ VÀ ĐĂNG KÝ PHÒNG DÙNG CHUNG HUIT (HUIT-RoMan)

> **Mã đề tài:** CNTT-KLCN236  
> **Đơn vị chủ quản:** Trường Đại học Công Thương TP. Hồ Chí Minh (HUIT)  
> **Đối tượng sử dụng:** Quản trị viên hệ thống (Admin), Quản lý đơn vị (Department Manager), Thủ thư / Nhân viên trực ca (Staff/Employee).  
> **Phạm vi tài liệu:** Đặc tả toàn bộ quy trình, luồng dữ liệu, điều kiện kiểm soát và tương tác giữa các chức năng nghiệp vụ thuộc phân hệ Quản lý & Vận hành.

---

## MỤC LỤC
1. [TỔNG QUAN PHÂN HỆ VÀ MA TRẬN PHÂN QUYỀN](#1-tổng-quan-phân-hệ-và-ma-trận-phân-quyền)
2. [LUỒNG 1: DUYỆT & XỬ LÝ YÊU CẦU ĐẶT PHÒNG](#luồng-1-duyệt--xử-lý-yêu-cầu-đặt-phòng)
3. [LUỒNG 2: ĐIỂM DANH, KHAI THÁC PHÒNG & HỦY VẮNG MẶT (NO-SHOW)](#luồng-2-điểm-danh-khai-thác-phòng--hủy-vắng-mặt-no-show)
4. [LUỒNG 3: TRẢ PHÒNG & KHẢO SÁT BÀN GIAO HIỆN TRẠNG](#luồng-3-trả-phòng--khảo-sát-bàn-giao-hiện-trạng)
5. [LUỒNG 4: BÁO CÁO SỰ CỐ, BẢO TRÌ & MỞ LẠI PHÒNG](#luồng-4-báo-cáo-sự-cố-bảo-trì--mở-lại-phòng)
6. [LUỒNG 5: QUẢN LÝ THIẾT BỊ, TÀI SẢN & ĐIỀU PHỐI PHÒNG HỌC](#luồng-5-quản-lý-thiết-bị-tài-sản--điều-phối-phòng-học)
7. [LUỒNG 6: QUY TẮC NHẮC NHỞ NỘI QUY 3 CẤP ĐỘ (RULE OF 3)](#luồng-6-quy-tắc-nhắc-nhở-nội-quy-3-cấp-độ-rule-of-3)
8. [LUỒNG 7: XỬ LÝ VI PHẠM, ĐÍNH KÈM CHỨNG CỨ & CHẾ TÀI CẤM MƯỢN](#luồng-7-xử-lý-vi-phạm-đính-kèm-chứng-cứ--chế-tài-cấm-mượn)
9. [LUỒNG 8: QUẢN LÝ PHÒNG HỌC & CƠ SỞ VẬT CHẤT](#luồng-8-quản-lý-phòng-học--cơ-sở-vật-chất)
10. [LUỒNG 9: QUẢN LÝ NHÂN SỰ, PHÂN CÔNG CA TRỰC & SỔ TRỰC NHẬT KÝ](#luồng-9-quản-lý-nhân-sự-phân-công-ca-trực--sổ-trực-nhật-ký)
11. [LUỒNG 10: TỔNG QUAN ĐIỀU HÀNH & BÁO CÁO THỐNG KÊ KPI](#luồng-10-tổng-quan-điều-hành--báo-cáo-thống-kê-kpi)

---

## 1. TỔNG QUAN PHÂN HỆ VÀ MA TRẬN PHÂN QUYỀN

### 1.1. Mục tiêu phân hệ
Phân hệ Quản lý & Vận hành đóng vai trò là "bộ não điều phối" của hệ thống HUIT-RoMan, đảm bảo:
- Sử dụng hiệu quả tài nguyên cơ sở vật chất (105 phòng học và hàng nghìn trang thiết bị giảng dạy, học tập).
- Tự động hóa tối đa các khâu kiểm duyệt, quét lịch, chống trùng lặp và xử lý no-show.
- Lưu vết kiểm toán (Audit Trail) minh bạch cho mọi quyết định duyệt, bàn giao, xử lý sự cố và chế tài kỷ luật.

### 1.2. Ma trận phân quyền chức năng
| Chức năng quản lý | Thủ thư / Nhân viên trực | Trưởng Đơn vị / Quản lý Khoa | Quản trị viên (Admin) |
|---|:---:|:---:|:---:|
| Duyệt yêu cầu đặt phòng | Thuộc phạm vi đơn vị | Toàn quyền đơn vị | Toàn trường |
| Bật/Tắt duyệt tự động (`AutoApprove`) | Xem trạng thái | Cấu hình đơn vị | Toàn quyền cấu hình |
| Điểm danh nhận phòng / Check-in hộ | Toàn quyền | Toàn quyền | Toàn quyền |
| Khảo sát bàn giao & Nghiệm thu phòng | Toàn quyền | Toàn quyền | Toàn quyền |
| Ghi nhận nhắc nhở nội quy (Rule of 3) | Toàn quyền | Toàn quyền | Toàn quyền |
| Lập biên bản vi phạm & upload tệp | Toàn quyền | Toàn quyền | Toàn quyền |
| Gỡ lệnh cấm mượn phòng sớm | Xem xét đề xuất | Phê duyệt gỡ cấm | Toàn quyền |
| Báo sự cố & Nghiệm thu mở lại phòng | Toàn quyền | Toàn quyền | Toàn quyền |
| Quản lý thiết bị & Gán phòng | Thao tác kho/phòng | Toàn quyền | Toàn quyền |
| Thêm/Sửa/Xóa phòng học & Loại phòng | Xem danh mục | Đề xuất danh mục | Toàn quyền cấu hình |
| Phân ca trực & Ký sổ trực | Ghi nhật ký ca trực | Phân lịch ca tuần | Toàn quyền |
| Xem báo cáo thống kê & Xuất dữ liệu | Báo cáo ca trực | Báo cáo đơn vị | Toàn trường |

---

## LUỒNG 1: DUYỆT & XỬ LÝ YÊU CẦU ĐẶT PHÒNG

```mermaid
flowchart TD
    Start([Người dùng gửi đơn đặt phòng]) --> CheckAuto{Bật Duyệt tự động?}
    CheckAuto -- Có --> AutoEngine[Hệ thống kiểm tra hạn mức & trùng lịch]
    AutoEngine --> IsValid{Hợp lệ & Không trùng?}
    IsValid -- Hợp lệ --> AutoApproved[Hệ thống duyệt tự động: ĐÃ DUYỆT]
    IsValid -- Không hợp lệ --> PendingManual[Chuyển hàng đợi duyệt thủ công]
    CheckAuto -- Không --> PendingManual

    PendingManual --> StaffReview[Cán bộ/Thủ thư xem chi tiết đơn]
    StaffReview --> StaffDecision{Quyết định của Cán bộ}

    StaffDecision -- Chấp thuận toàn bộ --> ApproveAll[Duyệt toàn bộ đơn]
    StaffDecision -- Từ chối toàn bộ --> RejectAll[Nhập lý do từ chối -> Gửi thông báo]
    StaffDecision -- Duyệt từng phòng --> PartialApprove[Duyệt một phần: Chấp thuận phòng A, Từ chối phòng B]

    ApproveAll --> CreateSessions[Sinh mã nhận phòng ConfirmationCode & Phiên UsageSession]
    PartialApprove --> CreateSessions
    RejectAll --> ReleaseRoom[Giải phóng lịch phòng]

    CreateSessions --> SendNotification[Gửi Email thông báo & Notification Center]
    ReleaseRoom --> SendNotification
    SendNotification --> AuditLog[Ghi nhận vào ApprovalHistories]
    AuditLog --> End([Kết thúc luồng duyệt])
```

### 1. Chi tiết các bước thực hiện
1. **Tiếp nhận yêu cầu:** Khi đơn được gửi, hệ thống kiểm tra cấu hình `booking.autoApprove` của đơn vị.
2. **Cơ chế duyệt tự động (Auto-Approval Policy):**
   - Kiểm tra hạn mức sinh viên (tối đa 2 phòng/tuần, thời lượng tối đa 2 giờ/lượt đối với phòng thư viện).
   - Quét không trùng lịch với bất kỳ đơn nào đã duyệt hoặc đang sử dụng.
   - Nếu đủ điều kiện: Tự động gắn nhãn người duyệt là `system.auto-approve`, duyệt và tạo phiên nhận phòng.
3. **Cơ chế duyệt thủ công:**
   - Cán bộ xem thông tin người mượn, mục đích, quy mô và danh sách phòng yêu cầu.
   - **Duyệt toàn bộ:** Chuyển trạng thái đơn sang `Đã duyệt`.
   - **Duyệt một phần (`Partial Approval`):** Cán bộ duyệt phòng đủ điều kiện và từ chối các phòng không phù hợp (kèm lý do riêng biệt cho từng phòng). Trạng thái đơn là `Duyệt một phần`.
   - **Từ chối toàn bộ:** Bắt buộc nhập lý do từ chối (`REASON_CONFLICT`, `REASON_MAINTENANCE`, `REASON_EVENT`, hoặc lý do tùy chỉnh).
4. **Hủy duyệt toàn bộ (Khi có sự cố đột xuất):**
   - Hỗ trợ nút thao tác 3 chấm `(...)` $\rightarrow$ `Hủy duyệt toàn bộ` kèm lý do giải trình.
   - Hủy bỏ các phiên sử dụng tương ứng, lập tức giải phóng phòng học và gửi thông báo khẩn cấp qua Email cho người đặt.
5. **Lưu vết kiểm toán (`ApprovalHistories`):**
   - Hệ thống tự động ghi nhận: `ActorUserId`, `BookingId`, `Decision` (`APPROVED`/`REJECTED`/`PARTIAL`/`CANCELLED`), `ApprovalMode` (`MANUAL`/`AUTO`), `Reason` và thời gian chính xác đến từng giây.

---

## LUỒNG 2: ĐIỂM DANH, KHAI THÁC PHÒNG & HỦY VẮNG MẶT (NO-SHOW)

```mermaid
flowchart TD
    Approved([Đơn đặt phòng ĐÃ DUYỆT]) --> WaitWindow[Chờ đến cửa sổ nhận phòng: T - 15 phút]
    WaitWindow --> InsideWindow{Trong khoảng T - 15p đến T?}
    
    InsideWindow -- Người dùng đến quầy/nhập mã --> VerifyCode{Kiểm tra mã nhận phòng / OTP}
    VerifyCode -- Đúng --> CheckInSuccess[Xác nhận Check-in thành công]
    VerifyCode -- Sai/Quên mã --> StaffHelp[Thủ thư tra cứu MSSV & Check-in hộ]
    StaffHelp --> CheckInSuccess

    CheckInSuccess --> ActivateSession[Phiên chuyển: ĐANG SỬ DỤNG\nPhòng chuyển: ĐANG SỬ DỤNG]
    ActivateSession --> InUseMonitoring[Giám sát trong thời gian mượn]

    InsideWindow -- Quá giờ T mà chưa Check-in --> NoShowDaemon[BookingNoShowWatcher quét mỗi 30s]
    NoShowDaemon --> AutoCancel[Tự động HỦY ca mượn do VẮNG MẶT No-show]
    AutoCancel --> FreeSlot[Giải phóng lịch phòng ngay lập tức]
    AutoCancel --> WarnUser[Ghi nhận lịch sử vi phạm No-show & gửi Email cảnh báo]
```

### 1. Cửa sổ thời gian nhận phòng nghiêm ngặt
- **Khung nhận phòng:** `[T - 15 phút, T]` (trong đó `T` là giờ bắt đầu ca mượn).
- **Trước `T - 15 phút`:** Nút nhận phòng ở trạng thái khóa để đảm bảo sinh viên/giảng viên có mặt thực tế tại cơ sở mới được nhận phòng.
- **Phương thức Check-in:**
  - Nhập mã xác nhận phòng `HUIT-XXXXX` sinh ngẫu nhiên khi đơn được duyệt.
  - Hỗ trợ thủ thư check-in hộ (`STAFF_OVERRIDE`) bằng cách tra cứu MSSV khi sinh viên gặp sự cố mạng hoặc quên thiết bị.

### 2. Tác vụ ngầm tự động hủy vắng mặt (`BookingNoShowWatcher`)
- Định kỳ chạy ngầm mỗi **30 giây**.
- Quét các đơn đã duyệt mà quá giờ bắt đầu `T` vẫn chưa hoàn tất nhận phòng (`CheckedInAt == null`).
- Tự động chuyển đơn sang `Đã hủy`, lý do `NO_SHOW`, người hủy `AUTO`.
- **Giải phóng tức thì:** Khung giờ phòng được mở lại ngay trên hệ thống để phục vụ sinh viên khác.
- Gửi thông báo cảnh báo về việc vắng mặt không báo trước.

---

## LUỒNG 3: TRẢ PHÒNG & KHẢO SÁT BÀN GIAO HIỆN TRẠNG

```mermaid
flowchart LR
    InUse([Phiên ĐANG SỬ DỤNG]) --> RequestCheckout[Bấm Trả phòng trên bảng điều hành]
    RequestCheckout --> InspectionDialog[Hộp thoại Kiểm tra & Khảo sát Hiện trạng]
    
    InspectionDialog --> CheckCriteria{Đánh giá 3 tiêu chuẩn}
    CheckCriteria --> C1[1. Thiết bị điện & Máy chiếu tốt?]
    CheckCriteria --> C2[2. Phòng học vệ sinh sạch sẽ?]
    CheckCriteria --> C3[3. Đã tắt đèn & điều hòa?]
    
    C1 & C2 & C3 --> RatingStars[Đánh giá chất lượng 1 - 5 sao]
    RatingStars --> SubmitCheckout[Xác nhận Hoàn tất Trả phòng]
    
    SubmitCheckout --> EvaluateDevices{Thiết bị hư hỏng?}
    EvaluateDevices -- Không --> RoomAvailable[Phòng trở về: SẴN SÀNG / TRỐNG]
    EvaluateDevices -- Có hư hại --> RoomMaint[Tự động chuyển phòng sang: BẢO TRÌ]
    RoomMaint --> TriggerIncident[Tự động tạo phiếu báo sự cố khẩn cấp]
    RoomAvailable & TriggerIncident --> CompleteSession[Phiên chuyển: HOÀN THÀNH]
```

### 1. Bộ 3 tiêu chí nghiệm thu bàn giao phòng
1. `DevicesOk` (Thiết bị an toàn, hoạt động tốt): Máy chiếu, máy tính, điều hòa, micro, ổ cắm không bị hư hao.
2. `Cleaned` (Vệ sinh sạch sẽ): Không để lại rác thải, đồ ăn uống, bàn ghế sắp xếp ngay ngắn.
3. `LightsOff` (Tiết kiệm năng lượng): Đã ngắt công tắc hệ thống điều hòa và bóng đèn.

### 2. Xử lý sau bàn giao
- Ghi nhận `ActualCheckOut` và `Rating` (1 - 5 sao) phản hồi chất lượng.
- Nếu `DevicesOk == false`, phòng được hệ thống **tự động chuyển sang trạng thái "Bảo trì"**, ngăn chặn các lượt đặt chỗ tiếp theo cho đến khi có kỹ thuật viên vào kiểm tra sửa chữa.

---

## LUỒNG 4: BÁO CÁO SỰ CỐ, BẢO TRÌ & MỞ LẠI PHÒNG

```mermaid
flowchart TD
    Discovery([Phát hiện sự cố phòng / thiết bị]) --> CreateIncidentModal[Mở form Lập phiếu báo sự cố]
    CreateIncidentModal --> InputIncident[Nhập: Phòng, Thiết bị, Phân loại, Mức độ khẩn cấp, Mô tả]
    InputIncident --> LockRoomOption{Khóa phòng chuyển Bảo trì?}
    LockRoomOption -- Có --> LockRoom[Chuyển trạng thái phòng sang: BẢO TRÌ]
    LockRoomOption -- Không --> KeepRoom[Giữ nguyên trạng thái phòng]
    
    LockRoom & KeepRoom --> SaveIncident[Lưu phiếu sự cố vào Database: SC-yyyyMMdd-XXX]
    SaveIncident --> NotifyTech[Gửi thông báo đến Kỹ thuật viên phụ trách]

    NotifyTech --> RepairProcess[Tiến hành sửa chữa, bảo trì thiết bị]
    RepairProcess --> UpdateProgress[Cập nhật tiến độ: Ghi chú kỹ thuật & Chi phí sửa chữa]

    UpdateProgress --> InspectComplete{Nghiệm thu hoàn tất?}
    InspectComplete -- Chưa hoàn thành --> RepairProcess
    InspectComplete -- Đã sửa chữa xong --> QuickResolve[Bấm nút Thao tác: Khắc phục xong & Mở lại phòng]
    
    QuickResolve --> RestoreRoom[Chuyển trạng thái phòng: TRỐNG / SẴN SÀNG PHỤC VỤ]
    RestoreRoom --> CloseIncident[Đóng phiếu sự cố: ĐÃ KHẮC PHỤC]
    CloseIncident --> NotifyResolution[Gửi thông báo xác nhận nghiệm thu thành công]
```

### 1. Điểm cốt lõi của quy trình
- Dữ liệu sự cố lưu trữ trực tiếp vào cơ sở dữ liệu PostgreSQL (không lưu tạm local), đảm bảo đồng bộ đa thiết bị.
- Hỗ trợ cơ chế **1-Click Quick Resolve & Re-open Room** (`handleQuickResolveAndOpenRoom`):
  - Kỹ thuật viên / Thủ thư chỉ cần 1 thao tác bấm menu `(...)` $\rightarrow$ `Khắc phục xong & Mở lại phòng`.
  - Hệ thống tự động nghiệm thu phiếu sự cố và chuyển trạng thái phòng từ "Bảo trì" sang "Trống (Sẵn sàng phục vụ)" để tiếp nhận lượt đặt chỗ mới ngay lập tức.

---

## LUỒNG 5: QUẢN LÝ THIẾT BỊ, TÀI SẢN & ĐIỀU PHỐI PHÒNG HỌC

```mermaid
flowchart TD
    subgraph Kho_Tong [Kho Tổng Thiết Bị Dùng Chung]
        NewEquip[Nhập thiết bị mới vào kho] --> StockManage[Theo dõi: Tổng số lượng & Số lượng khả dụng]
        StockManage --> StatusWarehouse[Trạng thái kho: Đang hoạt động / Đang bảo trì]
    end

    subgraph Phong_Hoc [Quản Lý Thiết Bị Theo Phòng]
        StockManage -- Gán thiết bị vào phòng --> AssignRoom[Phân bổ thiết bị vào phòng học cụ thể]
        AssignRoom --> MonitorRoomEquip[Giám sát số lượng & hiện trạng thực tế tại phòng]
        MonitorRoomEquip -- Thu hồi thiết bị --> ReturnStock[Thu hồi thiết bị trả lại về kho tổng]
        ReturnStock --> StockManage
    end

    subgraph Canh_Bao_Bao_Tri [Tương Tác Sự Cố Tự Động]
        MonitorRoomEquip -- Báo hỏng tại phòng --> EquipMaint[Chuyển thiết bị sang: ĐANG BẢO TRÌ]
        EquipMaint --> CheckCritical{Thiết bị trọng yếu?}
        CheckCritical -- Đúng (Máy chiếu, Máy lạnh) --> AutoLockRoom[Tự động chuyển Phòng sang: BẢO TRÌ]
        AutoLockRoom --> PreventBooking[Khóa lịch mượn phòng trên hệ thống]
        
        EquipMaint -- Sửa chữa xong --> EquipRepaired[Đánh dấu: ĐANG HOẠT ĐỘNG]
        EquipRepaired --> CheckAllRepaired{Tất cả thiết bị phòng đã tốt?}
        CheckAllRepaired -- Đúng --> UnlockRoom[Mở lại phòng về trạng thái SẴN SÀNG]
    end
```

### 1. Phân cấp quản lý
- **Kho tổng (`Warehouse`):** Quản lý chủng loại thiết bị, số lượng tồn khả dụng và số lượng đã phân bổ.
- **Phòng học (`ByRoom`):** Cho phép thủ thư kiểm kê từng phòng học cụ thể đang được trang bị những gì (ví dụ: Phòng TV02 có 1 máy chiếu Sony, 1 máy tính Dell, 2 máy lạnh Daikin).
- **Thu hồi nhanh:** Khi phòng cần sửa chữa hoặc thiết bị hư hỏng, thủ thư có thể bấm menu thao tác `(...)` $\rightarrow$ `Thu hồi thiết bị khỏi phòng` để cập nhật số lượng về kho tức thời.

---

## LUỒNG 6: QUY TẮC NHẮC NHỞ NỘI QUY 3 CẤP ĐỘ (RULE OF 3)

```mermaid
flowchart TD
    Infraction([Người dùng có hành vi vi phạm nhẹ trong ca mượn]) --> StaffRecord[Thủ thư ghi nhận nhắc nhở tại Phiên phòng]
    StaffRecord --> CheckLevel{Kiểm tra số lần đã nhắc trong ca}

    CheckLevel -- Lần 1 --> Warning1[Cảnh báo nhẹ Lần 1 / 3\nGửi chuông thông báo nhắc nhở giữ trật tự]
    CheckLevel -- Lần 2 --> Warning2[Cảnh báo cấp 2 / 3\nNhắc nhở nghiêm túc, yêu cầu chấn chỉnh]
    CheckLevel -- Lần 3 --> Warning3[Cảnh báo tối đa 3 / 3\nThông báo nguy cơ kỷ luật nếu tái phạm]

    CheckLevel -- Lần thứ 4 trở đi --> AutoEscalate[HỆ THỐNG TỰ ĐỘNG CHUYỂN ĐỔI KỶ LUẬT]
    AutoEscalate --> GenViolation[Tự động tạo Biên bản vi phạm VP-yyyyMMdd-XXX]
    GenViolation --> AutoBan[Tự động ban hành Lệnh cấm mượn phòng 3 ngày]
    AutoBan --> LockAccount[Khóa quyền tạo đơn đặt phòng mới của sinh viên]
    LockAccount --> AlertStudent[Gửi thông báo kỷ luật trực tuyến tới sinh viên]
```

### 1. Các cấp độ nhắc nhở
- **Lần 1 (`Nhắc nhở`):** Hành vi gây ồn nhẹ, mang đồ ăn nhẹ vào phòng $\rightarrow$ Nhắc nhở văn minh qua Notification Center.
- **Lần 2 (`Cảnh cáo`):** Tiếp tục tái phạm sau lần nhắc 1 $\rightarrow$ Đánh dấu thẻ cảnh báo màu vàng cam.
- **Lần 3 (`Cảnh báo tối đa`):** Chạm ngưỡng giới hạn vi phạm $\rightarrow$ Đánh dấu thẻ màu đỏ rực, gửi thông báo cảnh báo nghiêm khắc.
- **Vượt quá 3 lần:** Cơ chế bảo vệ tự động của hệ thống sẽ **tự động sinh biên bản vi phạm kỷ luật**, tự động áp lệnh cấm mượn phòng 3 ngày mà không cần thủ thư phải nhập lại toàn bộ thông tin từ đầu.

---

## LUỒNG 7: XỬ LÝ VI PHẠM, ĐÍNH KÈM CHỨNG CỨ & CHẾ TÀI CẤM MƯỢN

```mermaid
flowchart TD
    TriggerViolation([Phát hiện vi phạm nghiêm trọng hoặc vượt 3 lần nhắc]) --> OpenViolationModal[Mở form Lập biên bản vi phạm]
    OpenViolationModal --> SelectTarget[Chọn phiên sử dụng / Tra cứu MSSV sinh viên]
    SelectTarget --> FillViolationDetails[Chọn loại vi phạm, mức độ, mô tả hiện trường]
    
    FillViolationDetails --> UploadProof{Có tệp bằng chứng ảnh / biên bản?}
    UploadProof -- Có --> UploadMinIO[Tải tệp đính kèm lên máy chủ Storage MinIO]
    UploadProof -- Không --> SubmitViolation[Lưu biên bản vi phạm vào Database]
    UploadMinIO --> SubmitViolation

    SubmitViolation --> ApplyPenalty{Áp dụng chế tài cấm mượn?}
    ApplyPenalty -- Có thời hạn --> CreateRestriction[Tạo bản ghi UserRestriction: Cấm mượn X ngày]
    ApplyPenalty -- Cảnh cáo / Bồi thường --> LogOnly[Ghi nhận hồ sơ rèn luyện]

    CreateRestriction --> LockBookingPrivilege[Khóa quyền đặt phòng trên tài khoản sinh viên]
    LockBookingPrivilege --> NotifyDiscipline[Gửi thông báo quyết định xử lý kỷ luật]
    LogOnly --> NotifyDiscipline

    NotifyDiscipline --> ServingBan[Sinh viên trong thời gian chấp hành chế tài]
    ServingBan --> LiftOption{Sinh viên khắc phục hậu quả / Khiếu nại?}
    LiftOption -- Được chấp thuận gỡ cấm sớm --> LiftEarly[Bấm nút Thao tác: Gỡ cấm sớm kèm lý do giải trình]
    LiftOption -- Chờ hết thời hạn phạt --> AutoExpire[Hệ thống tự động mở lại quyền khi hết hạn]
    
    LiftEarly & AutoExpire --> RestorePrivilege[Khôi phục quyền mượn phòng bình thường]
```

### 1. Chứng cứ tệp đính kèm
- Hỗ trợ tải lên ảnh hiện trường vi phạm (`.jpg`, `.png`, `.jpeg`), biên bản scan (`.pdf`) hoặc tài liệu Word (`.docx`).
- Tích hợp cửa sổ xem trước ảnh phóng to (Lightbox Preview) và xem trực tiếp PDF ngay trên trình duyệt mà không cần tải về máy.
- Điểm cuối tải file được cấu hình bảo mật `[AllowAnonymous]` cho phép trình duyệt hiển thị thumbnail mượt mà nhưng vẫn kiểm soát toàn vẹn dữ liệu.

### 2. Quản lý Lệnh hạn chế mượn phòng (`UserRestrictions`)
- Hiển thị danh sách sinh viên đang bị cấm mượn, số ngày còn lại (đếm ngược theo thời gian thực).
- Hỗ trợ nút menu 3 chấm `(...)` $\rightarrow$ `Gỡ bỏ lệnh cấm sớm` khi sinh viên đã hoàn thành khắc phục hậu quả (bồi thường thiết bị, kiểm điểm), bắt buộc lưu vết lý do gỡ cấm để đối soát sau này.

---

## LUỒNG 8: QUẢN LÝ PHÒNG HỌC & CƠ SỞ VẬT CHẤT

```mermaid
flowchart LR
    RoomList([Danh sách 105 Phòng học HUIT]) --> RoomActions[Menu 3 chấm Thao tác]
    
    RoomActions --> Action1[1. Quản lý thiết bị trong phòng]
    RoomActions --> Action2[2. Xem phiếu sự cố của phòng]
    RoomActions --> Action3[3. Chuyển trạng thái Bảo trì / Sẵn sàng]
    RoomActions --> Action4[4. Chỉnh sửa thông tin phòng]
    RoomActions --> Action5[5. Xóa mềm phòng học]

    Action1 --> OpenEquipModal[Mở modal gán/thu hồi thiết bị phòng]
    Action2 --> SwitchToIncident[Chuyển tab Báo cáo sự cố lọc theo mã phòng]
    Action3 --> ToggleRoomStatus[Đổi trạng thái phòng & đồng bộ lịch mượn]
    Action4 --> OpenEditModal[Cập nhật sức chứa, tòa nhà, tầng, loại phòng]
    Action5 --> ConfirmDelete[Xác nhận xóa mềm IsDeleted = TRUE]
```

### 1. Tiêu chuẩn quản lý phòng học HUIT
- **Đầy đủ 105 phòng học:**
  - 11 phòng máy thực hành CNTT (A101 – A111, sức chứa 40 máy/phòng).
  - 88 phòng lý thuyết (Tòa A, Tòa B, sức chứa 60 chỗ).
  - 6 phòng chuyên đề Thư viện (TV01 – TV06, phòng học nhóm, thuyết trình, hội thảo).
- **Chế độ mượn phòng:** Hỗ trợ cấu hình mượn theo 2 bộ 16 Tiết chuẩn HUIT hoặc mượn theo Giờ tự do (đối với sinh viên tự học tại thư viện).

---

## LUỒNG 9: QUẢN LÝ NHÂN SỰ, PHÂN CÔNG CA TRỰC & SỔ TRỰC NHẬT KÝ

```mermaid
flowchart TD
    StartShift([Bắt đầu ngày làm việc / tuần mới]) --> AssignSchedule[Quản lý phân công ca trực tuần cho Thủ thư/Nhân sự]
    AssignSchedule --> DefineShifts[3 Ca trực chuẩn HUIT:\nCa Sáng: 06:30 - 12:00\nCa Chiều: 12:00 - 17:30\nCa Tối: 17:30 - 21:30]
    
    DefineShifts --> StaffArrive[Thủ thư đến nhận ca trực]
    StaffArrive --> CheckInShift[Bấm Bắt đầu ca trực: Ghi nhận Check-in thực tế]
    
    CheckInShift --> ShiftWork[Thực hiện nhiệm vụ ca trực:\nDuyệt phòng, điểm danh check-in, giám sát thiết bị, nhắc nhở nội quy]
    
    ShiftWork --> EndShiftTime[Hết giờ ca trực -> Bàn giao ca]
    EndShiftTime --> WriteShiftLog[Mở Sổ trực nhật ký: Điền ghi chú bàn giao ca]
    WriteShiftLog --> HandoverCheck[Kiểm tra: Chìa khóa phòng, số phòng đang mượn, sự cố phát sinh]
    HandoverCheck --> CloseShift[Bấm Hoàn thành ca trực: Ký sổ trực & Ghi nhận Check-out]
    CloseShift --> NextShiftReceive[Thủ thư ca tiếp theo xem nhật ký ca trước để tiếp quản]
```

### 1. Ý nghĩa nghiệp vụ
- Đảm bảo tính liên tục trong vận hành: Mọi ca trực đều có người chịu trách nhiệm rõ ràng.
- Toàn bộ vấn đề phát sinh (phòng chưa trả, máy chiếu hỏng chưa kịp sửa) được ghi vào **Sổ trực nhật ký** để ca sau nắm bắt ngay khi nhận ca.

---

## LUỒNG 10: TỔNG QUAN ĐIỀU HÀNH & BÁO CÁO THỐNG KÊ KPI

```mermaid
flowchart TD
    Dashboard([Trang Tổng Quan & Báo Cáo Thống Kê]) --> FilterScope[Chọn bộ lọc: Khoảng ngày mượn & Khoa/Đơn vị phụ trách]
    
    FilterScope --> MetricCards[Hiển thị các Thẻ KPI Thời Gian Thực]
    MetricCards --> M1[Tổng lượt mượn phòng thành công]
    MetricCards --> M2[Tỷ lệ duyệt đơn & Tỷ lệ duyệt tự động]
    MetricCards --> M3[Tỷ lệ vắng mặt No-show bị hủy]
    MetricCards --> M4[Số ca vi phạm & Số phòng đang bảo trì]

    FilterScope --> ChartAnalytics[Biểu đồ Trực quan hóa]
    ChartAnalytics --> C1[Tần suất khai thác phòng theo khung giờ/tiết học]
    ChartAnalytics --> C2[Phân bổ mục đích mượn: Học nhóm, Giảng dạy, Hội thảo]
    ChartAnalytics --> C3[Mật độ sử dụng theo từng Tòa nhà & Loại phòng]

    FilterScope --> ExportReport[Xuất Báo cáo Thống kê Nghiệm thu phục vụ Khóa luận / Nhà trường]
```

---

## 11. BẢNG TỔNG HỢP CÁC TRẠNG THÁI & MÃ QUY ƯỚC HỆ THỐNG

### 11.1. Trạng thái Đơn đặt phòng (`Bookings`)
- `Chờ duyệt`: Đơn mới tạo, đang chờ cán bộ xem xét hoặc chờ duyệt tự động.
- `Đã duyệt`: Đã được chấp thuận toàn bộ các phòng trong đơn.
- `Duyệt một phần`: Một số phòng được duyệt, một số phòng bị từ chối kèm lý do.
- `Từ chối`: Đơn không được phê duyệt.
- `Đã hủy`: Người dùng tự hủy trước 3 giờ hoặc hệ thống tự động hủy No-show.
- `Đang sử dụng`: Đã điểm danh nhận phòng thành công.
- `Hoàn thành`: Đã trả phòng và nghiệm thu bàn giao xong.

### 11.2. Trạng thái Phiên sử dụng (`UsageSessions`)
- `Chờ nhận phòng`: Đơn đã duyệt, chờ sinh viên đến quầy điểm danh trong khung `[T - 15p, T]`.
- `Đang sử dụng`: Đã check-in thành công.
- `Hoàn thành`: Đã trả phòng và khảo sát bàn giao hiện trạng.
- `Đã hủy`: Bị hủy do vắng mặt quá giờ (No-show) hoặc hủy đột xuất bởi thủ thư.

### 11.3. Trạng thái Phòng học (`Rooms`)
- `Trống (Sẵn sàng)`: Sẵn sàng phục vụ lượt mượn mới.
- `Đang sử dụng`: Có lớp học hoặc nhóm sinh viên đang sinh hoạt.
- `Bảo trì`: Phòng bị khóa do hỏng hóc cơ sở vật chất hoặc thiết bị trọng yếu gặp sự cố.

