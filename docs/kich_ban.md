Kịch bản thuyết trình trong 15 phút
Mô tả:
    + Đề tài này sử dụng hệ thống quản lý sinh viên/ nhân sự có sẵn của trường nên tài khoản là giả lập
    + Chủ yếu là phẩn quản lý đặt phòng thư viên theo giờ, phần đặt phòng học lý thuyết thực hành là mở rộng quản lý phòng toàn trường.
Flow demo:
    + Login -> Trang chủ -> Trang lịch sử dụng phòng -> Thông tin người dùng và lịch sử vi phạm -> Đặt lịch
    + Sang quản lý -> mô tả các role của hệ thống -> Duyệt đặt phòng -> mô tả hình thành phiên sử dụng -> cách người dùng nhận phòng
    + Sau khi nhận phòng -> giới thiệu báo caó sự cố -> sang quản lý tiếp nhận sự cố -> quay lại gia hạn
    + Sơ lược về quản lý thiết bị, phòng, nhân sự, phân công, chat,...

---

# KỊCH BẢN THUYẾT TRÌNH & DEMO HỆ THỐNG HUIT-ROMAN (15 PHÚT)

## Chuẩn bị trước khi lên trình bày (mất 1 phút setup trước)
Mở sẵn **2 cửa sổ trình duyệt** (hoặc 1 tab thường + 1 tab Ẩn danh để không đụng JWT Token):
1. **Cửa sổ 1 — Sinh viên** (`http://.../login`): sẵn sàng đăng nhập tài khoản Sinh viên (ví dụ `2001230399`, mật khẩu `Huit@123`).
2. **Cửa sổ 2 — Quản lý Thư viện** (`http://.../login`): đăng nhập sẵn tài khoản Quản lý/Thủ thư Thư viện (ví dụ `400123001` — `Manager` Thư viện, hoặc `400123002` — `Employee` Thủ thư, mật khẩu `Huit@123`; nếu cần show cấu hình toàn trường chuẩn bị thêm `admin` / `Admin@123`).
3. **Dữ liệu thời gian thực (cực kỳ quan trọng):**
   - Đặt trước **1 đơn đã duyệt** có giờ bắt đầu sau thời điểm demo khoảng **8–12 phút** (để nằm gọn trong cửa sổ nhận phòng **`[T - 15 phút, T)`**) nhằm trình diễn bước hình thành `UsageSession` và bấm **Nhận phòng** thành công ngay trên sân khấu.
   - Đảm bảo **không có đơn nào đặt trùng ngay sau khung giờ đó** để bước quay lại **Gia hạn** chạy thông suốt.

---

## Bảng phân bổ thời gian (Tổng: 15 phút)

| Mốc thời gian | Thời lượng | Nội dung chính | Màn hình |
|---|---|---|---|
| `00:00 – 00:45` | 45 giây | Mở đầu, phạm vi đề tài (Thư viện là chính, toàn trường là mở rộng) | Slide / `/login` |
| `00:45 – 02:00` | 1 phút 15 giây | Đăng nhập & lý do dùng tài khoản định danh giả lập của trường | `/login` |
| `02:00 – 03:00` | 1 phút | Trang chủ Sinh viên & thống kê trạng thái phòng realtime | `/home` |
| `03:00 – 04:15` | 1 phút 15 giây | Lịch sử dụng phòng (Ngày/Tuần/Tháng, Timeline Gantt, lọc phòng) | `/lich-phong` |
| `04:15 – 05:15` | 1 phút | Thông tin người dùng, điều kiện mượn phòng & lịch sử vi phạm | Modal Hồ sơ |
| `05:15 – 06:30` | 1 phút 15 giây | Sinh viên tạo đơn đặt phòng theo giờ (kiểm tra ràng buộc) | `/dat-phong` |
| `06:30 – 07:30` | 1 phút | Chuyển sang Quản lý & giới thiệu 5 Role trong hệ thống | `/admin` |
| `07:30 – 09:00` | 1 phút 30 giây | Duyệt đặt phòng & giải thích hình thành phiên sử dụng (`UsageSession`) | Tab Duyệt & Phiên |
| `09:00 – 10:30` | 1 phút 30 giây | Cách người dùng nhận phòng (Check-in bằng mã `HUIT-xxxxx` / tại quầy) | `/dat-phong` |
| `10:30 – 12:30` | 2 phút | Báo cáo sự cố → Quản lý tiếp nhận bảo trì/mở lại → Quay lại Gia hạn | SV + Tab Sự cố |
| `12:30 – 14:30` | 2 phút | Sơ lược Thiết bị, Phòng, Nhân sự, Phân công/Ca trực, Vi phạm, Chat | Sidebar `/admin` |
| `14:30 – 15:00` | 30 giây | Tổng kết giá trị hệ thống & mời Hội đồng đặt câu hỏi | Tổng quan |

---

## PHẦN 1. MỞ ĐẦU & ĐĂNG NHẬP (`00:00 – 02:00`)

### 1.1. Dẫn nhập (`00:00 – 00:45`)
- **Thao tác:** Đứng tại màn hình `/login`.
- **Lời thoại:**
  > "Kính thưa Hội đồng, em xin trình bày demo hệ thống **Quản lý đăng ký và khai thác phòng dùng chung HUIT-RoMan**.
  > Về phạm vi bài toán, hệ thống tập trung giải quyết bài toán cốt lõi là **quản lý đặt và sử dụng phòng Thư viện theo giờ** (như phòng học nhóm, phòng thuyết trình, phòng hội thảo). Đồng thời, hệ thống cũng thiết kế sẵn phần **đặt phòng học Lý thuyết và Thực hành theo 2 bộ 16 tiết của Phòng Đào tạo** nhằm sẵn sàng mở rộng quản lý phòng dùng chung cho toàn trường HUIT."

### 1.2. Đăng nhập (`/login`) (`00:45 – 02:00`)
- **Thao tác:**
  1. Chỉ vào form đăng nhập bằng **Mã số thẻ HUIT (`CardCode`)** và mật khẩu.
  2. Chỉ nhanh qua nút **Quên mật khẩu?** (OTP 6 số).
  3. Nhập `2001230399` / `Huit@123`, bấm **Đăng nhập**.
- **Lời thoại:**
  > "Đầu tiên là màn hình **Đăng nhập**. Hệ thống không mở chức năng tự đăng ký tài khoản tự do mà **kế thừa dữ liệu định danh từ Hệ thống quản lý sinh viên và nhân sự sẵn có của Trường HUIT** — trong bản demo này dữ liệu tài khoản được giả lập đồng bộ sẵn theo MSSV và mã cán bộ.
  > Việc này đảm bảo 3 mục tiêu: sinh viên dùng ngay MSSV để đăng nhập; phân biệt chính xác đối tượng Sinh viên – Giảng viên – Nhân sự; và ngăn sinh viên tạo tài khoản ảo để lách hạn mức tuần hoặc lách lệnh cấm vi phạm.
  > Ngoài ra hệ thống hỗ trợ quên mật khẩu bằng **OTP 6 số** qua email (mã OTP lưu hash SHA-256, hạn 10 phút, tối đa 5 lần nhập sai) và giới hạn tần suất gọi API theo IP để chống brute-force. Sau khi đăng nhập, hệ thống cấp **JWT Token** và tự điều hướng đúng vai trò."

---

## PHẦN 2. LUỒNG SINH VIÊN: TRANG CHỦ → LỊCH PHÒNG → HỒ SƠ → ĐẶT LỊCH (`02:00 – 06:30`)

### 2.1. Trang chủ (`/home`) (`02:00 – 03:00`)
- **Thao tác:**
  1. Chỉ thanh điều hướng trên cùng: **Trang chủ**, **Lịch phòng**, **Đăng ký mượn phòng**, **Lịch sử**, **Chuông thông báo**, **Avatar/Tên người dùng**.
  2. Chỉ thẻ **Trạng thái phòng hiện tại** bên phải (4 trạng thái: Trống, Sắp sử dụng, Đang sử dụng, Bảo trì) và danh sách các **Loại phòng** bên dưới.
- **Lời thoại:**
  > "Sau khi đăng nhập, sinh viên vào **Trang chủ**. Điểm nhấn ở đây là bảng **Trạng thái phòng hiện tại** cập nhật theo thời gian thực giờ Việt Nam (UTC+7), cho biết ngay tại phút này có bao nhiêu phòng **Trống**, **Sắp sử dụng**, **Đang sử dụng** hay đang **Bảo trì**. Bên dưới là thông tin sức chứa và vị trí từng loại phòng để sinh viên chọn nhanh."

### 2.2. Trang Lịch sử dụng phòng (`/lich-phong`) (`03:00 – 04:15`)
- **Thao tác:**
  1. Bấm **Xem lịch phòng** (hoặc **Lịch phòng** trên menu).
  2. Chỉ 3 chế độ xem **Ngày | Tuần | Tháng** và các bộ lọc (Loại phòng, Tòa, Tầng, Trạng thái).
  3. Trên biểu đồ **Timeline Gantt (chế độ Ngày)**: chỉ vạch đỏ **Hiện tại**, các ca đã đặt/đang dùng (rê chuột hoặc bấm xem popup chi tiết), và chỉ khoảng trống màu xanh **Còn trống**.
  4. Chuyển nhanh qua tab **Tuần** hoặc **Tháng** 3 giây rồi quay lại **Ngày**.
  5. **Bấm thẳng vào 1 khung trống màu xanh** của một phòng Thư viện (ví dụ phòng học nhóm) để chuyển sang trang đặt lịch.
- **Lời thoại:**
  > "Tiếp theo là **Trang Lịch sử dụng phòng**. Màn hình hỗ trợ **3 chế độ Ngày – Tuần – Tháng** và lọc theo tòa, tầng, loại phòng. Lưu ý theo ma trận phân quyền, tài khoản **Sinh viên** chỉ thấy và được phép đặt **Phòng học nhóm** và **Phòng thuyết trình** tại Thư viện; còn các phòng Lý thuyết/Thực hành chỉ mở cho Giảng viên và Nhân sự.
  > Trên Timeline Gantt, thời gian đã qua được làm mờ trước vạch đỏ hiện tại. Sinh viên có thể xem khung giờ nào đang chờ duyệt, đã duyệt hoặc đang sử dụng, rồi **bấm trực tiếp vào dải màu xanh Còn trống** để hệ thống điền sẵn phòng và giờ sang bước đặt lịch."

### 2.3. Thông tin người dùng & Lịch sử vi phạm (`UserProfileModal`) (`04:15 – 05:15`)
- **Thao tác:**
  1. Trên Header góc phải, bấm vào **Avatar + Tên sinh viên** để mở modal **Thông tin người dùng**.
  2. Chỉ lần lượt: khối **Thông tin đơn vị & học thuật** (huy hiệu **Chuẩn quy chế** / **Bị cấm mượn phòng**), khối **Thông tin liên lạc** (bấm thử **Chỉnh sửa liên hệ** để thấy validate Email/SĐT 10–11 số), và khối **Lịch sử vi phạm & chế tài** (danh sách biên bản vi phạm, mức độ, hình phạt) + mục **Đổi mật khẩu**.
  3. Bấm **Đóng** modal để trở lại trang đặt phòng.
- **Lời thoại:**
  > "Trước khi gửi đơn đặt phòng, em xin giới thiệu mục **Thông tin người dùng**. Vì dữ liệu gốc lấy từ hệ thống trường nên sinh viên không tự sửa mã số thẻ hay khoa, nhưng có thể cập nhật **Email/Số điện thoại liên lạc** và **Đổi mật khẩu**.
  > Quan trọng nhất ở đây là phần **Trạng thái hồ sơ & Lịch sử vi phạm**: hệ thống công khai minh bạch các biên bản vi phạm (ví dụ trả phòng trễ giờ hoặc vi phạm nội quy). Nếu tài khoản đang có lệnh cấm còn hiệu lực, trạng thái sẽ cảnh báo đỏ kèm số ngày cấm còn lại và backend sẽ chặn ngay khi người này tạo đơn đặt phòng."

### 2.4. Đặt lịch (`/dat-phong`) (`05:15 – 06:30`)
- **Thao tác:**
  1. Kiểm tra lại thông tin phòng và khung giờ vừa chọn từ Lịch phòng (chú ý đặt khung giờ hợp lệ trong ngày, thời lượng <= 2 giờ, đúng giờ mở cửa thư viện).
  2. Nhập **Tên hoạt động**, **Mục đích**, **Số lượng người** (nằm trong sức chứa phòng), bấm **Gửi yêu cầu đặt phòng**.
  3. Chuyển qua tab **Lịch sử đăng ký sử dụng phòng**, chỉ đơn mới vừa tạo đang ở trạng thái **`Chờ duyệt`**.
- **Lời thoại:**
  > "Quay lại màn hình **Đặt phòng**. Khi sinh viên bấm gửi yêu cầu, hệ thống kiểm tra đồng thời **13 mã ràng buộc nghiệp vụ** (như không trùng lịch FIFO, nằm trong giờ mở cửa thư viện do quản trị cấu hình, không vượt 2 giờ/lượt, không đặt quá 14 ngày, đúng sức chứa, không vướng phòng bảo trì, không vượt hạn mức tuần — có khóa giao dịch PostgreSQL chống gửi trùng và chống race condition).
  > Ở tầng Database, PostgreSQL còn đặt thêm ràng buộc **`EXCLUDE USING gist`** để chặn tuyệt đối 2 đơn trùng khung giờ trên cùng phòng. Đơn vừa gửi đang ở trạng thái **`Chờ duyệt`**."

---

## PHẦN 3. QUẢN LÝ: PHÂN QUYỀN, DUYỆT ĐƠN, TẠO PHIÊN & CHECK-IN (`06:30 – 10:30`)

### 3.1. Chuyển sang giao diện Quản lý & Mô tả các Role (`/admin`) (`06:30 – 07:30`)
- **Thao tác:** Chuyển sang **Cửa sổ 2 (Quản lý Thư viện)** tại `/admin`. Rê nhẹ qua thanh menu bên trái để Hội đồng thấy cấu trúc phân quyền.
- **Lời thoại:**
  > "Bây giờ em chuyển sang giao diện **Quản lý / Thủ thư** (`400123001` thuộc đơn vị **Thư viện**).
  > Hệ thống phân chia **5 vai trò (Role)** chặt chẽ trên JWT:
  > 1. **Sinh viên (`Student`)**: Chỉ đặt phòng học nhóm và thuyết trình ở Thư viện.
  > 2. **Giảng viên (`Lecturer`)**: Được đặt thêm phòng Lý thuyết, Thực hành theo bộ 16 tiết của Phòng Đào tạo và phòng Hội thảo/Hội trường.
  > 3. **Nhân viên (`Employee` — Thủ thư / Chuyên viên)**: Xử lý nghiệp vụ hàng ngày (duyệt đơn, check-in/out, tiếp nhận sự cố, trực chat) nhưng **bị khóa phạm vi theo đúng Đơn vị (`DepartmentId`)** của mình. Thủ thư Thư viện chỉ thấy phòng Thư viện, không can thiệp được phòng của Phòng Đào tạo.
  > 4. **Quản lý đơn vị (`Manager`)**: Có đầy đủ quyền của Nhân viên trong đơn vị mình, **cộng thêm quyền duyệt cấp 2**, bật/tắt **Chế độ tự động duyệt**, **phân ca trực** và mở/gỡ hạn chế người dùng.
  > 5. **Quản trị viên (`Admin`)**: Toàn quyền trên tất cả đơn vị và quản trị nhân sự, danh mục hệ thống."

### 3.2. Duyệt đặt phòng & Hình thành Phiên sử dụng (`07:30 – 09:00`)
- **Thao tác:**
  1. Vào tab **Duyệt đặt phòng**, tìm đơn vừa đặt của sinh viên ở bước trước.
  2. Chỉ các công cụ hỗ trợ duyệt: công tắc **Tự động duyệt** (chỉ `Manager`/`Admin`), nút **Duyệt**, **Từ chối** (bắt buộc lý do), và mở popup **Duyệt** để chỉ cho Hội đồng thấy khả năng **Điều chỉnh phòng / giờ ngay khi duyệt** (trong cùng đơn vị), hoặc **Duyệt một phần** (nếu đơn có nhiều phòng), hoặc **Duyệt 2 cấp** (riêng phòng Hội thảo yêu cầu 2 người duyệt khác nhau).
  3. Bấm xác nhận **Duyệt** đơn của sinh viên.
  4. Chuyển ngay xuống tab **Phiên sử dụng** để chỉ bản ghi **`UsageSession`** vừa được sinh tự động ở trạng thái **`Chờ nhận phòng`** kèm **`ConfirmationCode` (`HUIT-xxxxx`)**.
- **Lời thoại:**
  > "Tại tab **Duyệt đặt phòng**, cán bộ có thể xem xét yêu cầu và bấm **Duyệt** hoặc **Từ chối**. Nếu phòng sinh viên chọn có vấn đề hoặc muốn điều phối hợp lý hơn, quản lý có thể **điều chỉnh sang phòng khác cùng đơn vị hoặc dời giờ ngay lúc duyệt**, hệ thống tự kiểm tra lại trùng lịch. Ngoài ra, với phòng đặc thù như **Phòng Hội thảo**, hệ thống hỗ trợ **Duyệt 2 cấp** tách bạch người duyệt cấp 1 và cấp 2; hoặc quản lý có thể bật **Chế độ tự động duyệt** khi cần.
  > Ngay khoảnh khắc đơn được **Duyệt**, hệ thống tự động thực hiện 3 việc: ghi nhật ký **Lịch sử duyệt (`ApprovalHistory`)**, gửi thông báo + email cho sinh viên, và khởi tạo ngay một **Phiên sử dụng (`UsageSession`)** ở trạng thái **`Chờ nhận phòng`** kèm **Mã nhận phòng (`HUIT-xxxxx`)**. Ta có thể thấy phiên chờ đó đã xuất hiện ở tab **Phiên sử dụng**."

### 3.3. Cách người dùng nhận phòng (Check-in) (`09:00 – 10:30`)
- **Thao tác:**
  1. Quay lại **Cửa sổ 1 (Sinh viên)** → tab **Lịch sử đăng ký sử dụng phòng**, bấm **Làm mới**.
  2. Bấm `...` → **Chi tiết đặt phòng** của đơn đã chuẩn bị sẵn nằm trong cửa sổ `[T - 15 phút, T)`: chỉ **Mã nhận phòng (`HUIT-xxxxx`)** và thông báo quy định hủy trước **3 giờ**.
  3. Thực hiện **Nhận phòng** (nhập mã `HUIT-xxxxx` hoặc bấm **Nhận phòng** ngay trên đơn/phiên).
  4. Chỉ trạng thái đơn, chi tiết và phòng chuyển thành **`Đang sử dụng`**. *(Nhắc thêm: nhân viên cũng có thể check-in hộ tại quầy trên tab **Phiên sử dụng** nếu sinh viên gặp sự cố điện thoại)*.
- **Lời thoại:**
  > "Quay lại phía **Sinh viên**, đơn đã chuyển sang **`Đã duyệt`** kèm **Mã nhận phòng `HUIT-xxxxx`**.
  > Để tránh tình trạng đặt giữ chỗ ảo rồi bỏ phòng, hệ thống áp dụng quy định nhận phòng nghiêm ngặt theo **cửa sổ `[T - 15 phút, T)`**: trước giờ bắt đầu 15 phút thì nút nhận phòng mở; nếu quá giờ bắt đầu `T` mà sinh viên không check-in, tác vụ nền **No-Show Watcher** chạy mỗi **30 giây** sẽ tự động hủy đơn, đánh dấu `NO_SHOW` và **giải phóng phòng ngay lập tức** cho người khác đặt. Còn nếu muốn tự hủy trực tuyến thì phải hủy trước ít nhất **3 giờ** và chọn lý do cụ thể.
  > Bây giờ sinh viên nhập đúng mã nhận phòng để Check-in — trạng thái đơn, phiên và phòng lập tức chuyển sang **`Đang sử dụng`**."

---

## PHẦN 4. SAU KHI NHẬN PHÒNG: BÁO CÁO SỰ CỐ → TIẾP NHẬN → GIA HẠN (`10:30 – 12:30`)

### 4.1. Sinh viên báo cáo sự cố trong khi đang dùng phòng (`10:30 – 11:10`)
- **Thao tác:**
  1. Tại đơn **`Đang sử dụng`** ở **Cửa sổ 1 (Sinh viên)**, mở menu `...` → chọn **Báo sự cố** (hoặc **Báo cáo sự cố**).
  2. Nhập tiêu đề/mô tả sự cố (VD: *"Máy chiếu bị mờ / không lên hình"*), chọn mức độ rồi bấm **Gửi báo cáo**.
- **Lời thoại:**
  > "Giả sử trong lúc đang học, nhóm sinh viên phát hiện máy chiếu bị lỗi. Tại đơn **`Đang sử dụng`**, sinh viên bấm **Báo sự cố** để gửi phiếu phản ánh trực tiếp gắn với phòng và phiên hiện tại.
  > Một điểm nghiệp vụ tinh tế ở đây là khi sinh viên vừa gửi phiếu, trạng thái phiếu là **`Chờ tiếp nhận`** và hệ thống **chưa tự động khóa phòng sang Bảo trì** ngay lập tức — nhằm tránh tình huống sinh viên bấm nhầm hoặc trêu đùa làm khóa nhầm phòng đang hoạt động."

### 4.2. Quản lý tiếp nhận sự cố & Bảo toàn trạng thái phòng (`11:10 – 12:00`)
- **Thao tác:**
  1. Chuyển sang **Cửa sổ 2 (Quản lý)** → tab **Báo cáo sự cố**.
  2. Thấy phiếu sự cố mới ở trạng thái **`Chờ tiếp nhận`**.
  3. Bấm nút **Tiếp nhận sự cố & Bảo trì phòng** (hoặc mở cập nhật sang **`Đang bảo trì`** kèm tùy chọn chuyển phòng sang **`Bảo trì`**). Giải thích trạng thái phòng chuyển `Bảo trì` để chặn đơn đặt mới.
  4. Sau đó bấm **Hoàn tất bảo trì & Mở lại phòng** (chuyển phiếu sang **`Đã khắc phục`**): **nhấn mạnh cơ chế thông minh vừa xử lý** — vì phiên của sinh viên ở Cửa sổ 1 vẫn **đang học (`Đang sử dụng`)**, phòng sẽ tự khôi phục đúng về **`Đang sử dụng`** thay vì nhảy sai về `Trống`! *(Còn nếu chưa sửa xong mà sinh viên bấm Trả phòng trước, hệ thống cũng giữ nguyên `Bảo trì` chứ không tự mở khóa phòng nhầm)*.
- **Lời thoại:**
  > "Sang phía **Quản lý → Báo cáo sự cố**, thủ thư thấy ngay phiếu vừa gửi. Khi xác nhận đúng sự cố cần xử lý, thủ thư bấm **Tiếp nhận sự cố & Bảo trì phòng** — phiếu sang **`Đang bảo trì`** và phòng lập tức khóa đặt mới.
  > Đặc biệt, hệ thống xử lý chặt 2 tình huống biên khi có người đang sử dụng: thứ nhất, nếu phòng vẫn đang bảo trì mà sinh viên kết thúc phiên trả phòng (hoặc quá giờ tự đóng phiên), phòng **vẫn giữ nguyên `Bảo trì`** chứ không tự mở lại `Trống`; thứ hai, như trên màn hình, khi kỹ thuật viên bấm **Hoàn tất bảo trì & Mở lại phòng** trong lúc buổi học vẫn đang diễn ra, hệ thống kiểm tra còn **`UsageSession` đang sử dụng** nên tự trả phòng về đúng trạng thái **`Đang sử dụng`**."

### 4.3. Quay lại Sinh viên thực hiện Gia hạn (`12:00 – 12:30`)
- **Thao tác:**
  1. Quay lại **Cửa sổ 1 (Sinh viên)** tại đơn **`Đang sử dụng`**.
  2. Mở menu `...` → chọn **Gia hạn**, chọn thêm `15` hoặc `30` phút → bấm xác nhận **Gia hạn**.
  3. Chỉ giờ kết thúc mới được cập nhật trên đơn và timeline.
- **Lời thoại:**
  > "Sau khi sự cố được xử lý xong, sinh viên có nhu cầu học thêm giờ có thể bấm **Gia hạn** ngay trên phiên **`Đang sử dụng`**.
  > Hệ thống kiểm tra 3 điều kiện: tổng thời gian gia hạn cộng dồn cho 1 lượt **tối đa 60 phút**, không vượt quá **giờ đóng cửa thư viện**, và **không đụng lịch đã đặt kế tiếp**. Sau khi xác nhận, giờ kết thúc được cộng thêm ngay và lưu lịch sử gia hạn (`BookingExtension`)."

---

## PHẦN 5. SƠ LƯỢC CÁC PHÂN HỆ QUẢN TRỊ & VẬN HÀNH (`12:30 – 14:30`)

- **Thao tác:** Ở **Cửa sổ 2 (Quản lý)**, lướt nhanh theo thanh sidebar bên trái (mỗi tab dừng 15–20 giây, chỉ bảng dữ liệu và 1–2 quy tắc đặc trưng):
  1. **Thiết bị & Quản lý phòng**:
     > "Ở tab **Thiết bị** và **Quản lý phòng**, hệ thống quản lý tồn kho thiết bị (Tổng / Sẵn sàng / Đã cấp cho phòng). Chỉ cần **1 thiết bị gắn trong phòng bị chuyển sang Bảo trì/Hỏng**, trạng thái phòng đó **tự động khóa sang `Bảo trì`** và không thể mở lại `Trống` khi thiết bị chưa sửa xong. Ngoài ra còn có tab **Loại phòng** và **Giờ phục vụ** để quản lý cấu hình mở–đóng cửa 7 ngày trong tuần."
  2. **Khoa / Đơn vị, Nhân sự, Người dùng & Xử lý vi phạm**:
     > "Nhóm **Khoa/Đơn vị – Nhân sự – Người dùng** quản lý phân cấp tài khoản (cấp dưới không sửa/reset mật khẩu cấp bằng hoặc cao hơn, tự động khóa đăng nhập khi đình chỉ).
     > Tại tab **Xử lý vi phạm**, nhân sự có thể lập biên bản kèm tệp minh chứng lưu trên **MinIO** (tối đa 25MB), áp dụng quy tắc **3 lần nhắc nhở trong 1 phiên** (đến lần thứ 4 tự lập biên bản + cấm mượn 3 ngày), tự động tính số ngày cấm theo mức độ (`14` hoặc `30` ngày) hoặc tự động lập biên bản **`VT01`** nếu quá giờ trả phòng **15 phút ân hạn**."
  3. **Ca trực & Sổ trực**:
     > "Tab **Ca trực & Sổ trực** dùng để phân công thủ thư trực theo ngày: chỉ được xếp lịch cho **ngày tương lai**, không trùng khung giờ trong cùng đơn vị, chỉ bấm bắt đầu ca khi đang nằm trong khung giờ trực, và lưu nhật ký bàn giao giữa các ca."
  4. **Tin nhắn hỗ trợ (Chat realtime) & Lịch tổng thể**:
     > "Cuối cùng là **Tin nhắn hỗ trợ** chạy realtime bằng **SignalR**: khi sinh viên nhắn hỏi ở góc màn hình, hệ thống tự động ghép tới **nhân viên đang có ca trực** và cân bằng tải theo số hội thoại đang mở; khi 1 thủ thư đã tiếp nhận thì phụ trách độc quyền để tránh trả lời chồng chéo. Mọi số liệu phòng, đơn và vi phạm cũng được tổng hợp tại tab **Tổng quan** và **Lịch tổng thể**."

---

## PHẦN 6. KẾT THÚC (`14:30 – 15:00`)

- **Thao tác:** Trở về tab **Tổng quan** (hoặc **Lịch tổng thể**).
- **Lời thoại:**
  > "Tóm lại, **HUIT-RoMan** giải quyết trọn vẹn vòng đời đặt và khai thác phòng Thư viện theo giờ — đồng thời mở rộng sẵn mô hình phòng Lý thuyết/Thực hành toàn trường — với cơ chế kiểm soát 3 tầng (Frontend, Backend, PostgreSQL Exclusion Constraint) và các tác vụ nền tự động (No-Show 30s, nhắc lịch, tự đóng phiên quá hạn).
  > Phần trình bày demo của em xin phép kết thúc tại đây, kính mong nhận được ý kiến đóng góp và câu hỏi từ quý Thầy/Cô trong Hội đồng ạ."

---

## Checklist các câu hỏi Hội đồng dễ hỏi sau demo (nhớ nhanh)
- **Vì sao không đăng ký tài khoản?** → Đồng bộ từ hệ thống SV/NS HUIT, chống tạo nick ảo lách hạn mức tuần & lệnh cấm vi phạm.
- **Đặt cùng lúc thì ai được?** → Hàng đợi FIFO kết hợp Advisory Lock theo user + PostgreSQL `EXCLUDE USING gist` trên `(RoomId, [StartAt, EndAt))`.
- **Quá giờ nhận hoặc quá giờ trả phòng thì sao?** → Quá giờ `T` chưa check-in: 30s tự hủy `NO_SHOW` trả phòng; quá `EndAt + 15 phút` chưa check-out: 60s tự đóng phiên + lập vi phạm `VT01` (vẫn bảo toàn `Bảo trì` nếu phòng đang sửa).
- **Gia hạn tối đa bao lâu?** → Cộng dồn tối đa **60 phút/lượt**, trong giờ mở cửa và không trùng lượt đặt sau.