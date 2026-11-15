# CHƯƠNG 4: HIỆN THỰC HỆ THỐNG

---

## 4.1 MÔI TRƯỜNG VÀ CÔNG CỤ PHÁT TRIỂN

### 4.1.1 Môi trường phần cứng và phần mềm máy chủ / máy trạm
Quá trình xây dựng và đóng gói hệ thống Quản lý và Đặt phòng Thư viện HUIT (HUIT-RoMan) được thực hiện trên môi trường máy trạm và máy chủ phát triển chuẩn hóa:
- **Cấu hình phần cứng máy phát triển và thử nghiệm:**
  - *Vi xử lý (CPU):* Intel Core i7-12700H / AMD Ryzen 7 6800H (14 nhân, 20 luồng, xung nhịp tối đa 4.7 GHz), đảm bảo khả năng biên dịch đồng thời cả Backend .NET 8 và gói ứng dụng Frontend/Mobile.
  - *Bộ nhớ trong (RAM):* 32 GB DDR5 Bus 4800 MHz, đáp ứng việc vận hành song song nhiều Docker Containers (PostgreSQL, MinIO, Backend API, Web Client, Emulators).
  - *Lưu trữ (Storage):* 1 TB SSD NVMe PCIe 4.0 (tốc độ đọc/ghi 7000/5000 MB/s).
  - *Thiết bị di động thử nghiệm thực tế:* iPhone 13/14 (iOS 16.5+), Samsung Galaxy S21 / A53 (Android 13/14).
- **Hệ điều hành và môi trường nền tảng:**
  - *Máy trạm phát triển:* Microsoft Windows 11 Pro 64-bit và Ubuntu 22.04 LTS (WSL2).
  - *Máy chủ staging thử nghiệm:* Ubuntu Server 22.04 LTS chạy trên hạ tầng mạng nội bộ trường Đại học Công Thương TP.HCM.
  - *Nền tảng thực thi (Runtimes):* .NET 8.0 SDK (phiên bản 8.0.403), Node.js LTS (v20.15.1), Flutter SDK (v3.24.3, kênh stable).

### 4.1.2 Công nghệ và thư viện nền tảng
Hệ thống được xây dựng trên nền tảng kiến trúc phân tán đa tầng hiện đại:
1. **Phía Backend (Máy chủ dịch vụ Web API):**
   - *Ngôn ngữ và Framework:* C# 12 trên nền **ASP.NET Core Web API (.NET 8 LTS)**, áp dụng mô hình kiến trúc sạch (Clean Architecture) phân chia thành 4 tầng riêng biệt: `Domain`, `Application`, `Infrastructure`, `API`.
   - *Tầng truy xuất CSDL (ORM):* **Entity Framework Core 8.0** kết hợp thư viện `Npgsql.EntityFrameworkCore.PostgreSQL`, hỗ trợ cơ chế Global Query Filters (xóa mềm), Interceptors tự động cập nhật Audit Logs (`CreatedAt`, `UpdatedAt`) và ánh xạ kiểu dữ liệu dải thời gian `tstzrange`.
   - *Bảo mật & Phân quyền:* Xác thực phi trạng thái bằng **JSON Web Token (JWT Bearer Token)** thuật toán HMAC-SHA256, kiểm soát phân quyền dựa trên vai trò (Role-Based Access Control - RBAC) tại các Controller và Policy-based Authorization.
   - *Giao tiếp thời gian thực:* **SignalR Core** thông qua `ChatHub` (`/hubs/chat`), cho phép trao đổi tin nhắn trực tiếp giữa độc giả và thủ thư cũng như đồng bộ tức thời trạng thái phòng học khi có phiên check-in mới.
   - *Dịch vụ xử lý nền (Background Tasks):* Triển khai kế thừa `Microsoft.Extensions.Hosting.BackgroundService`, phục vụ quét tự động hủy đơn vắng mặt (No-Show Watcher), gửi email nhắc lịch (Reminder Watcher) và tự động thu hồi phòng quá giờ (Overdue Session Watcher).
2. **Phía Frontend Web (Cổng thông tin Quản trị & Vận hành Thư viện):**
   - *Ngôn ngữ & Thư viện lõi:* **React 18.3**, TypeScript 5.5, gói đóng gói tốc độ cao **Vite 5.4**.
   - *Giao diện người dùng (UI Framework):* **Tailwind CSS 3.4** kết hợp bộ biểu tượng Lucide Icons và hệ thống thành phần thiết kế riêng theo chuẩn màu nhận diện trường HUIT (Xanh dương đậm `#1b365d`, viền đỏ nhấn `#d9232e`).
   - *Quản lý trạng thái và kết nối:* React Hooks (`useMemo`, `useCallback`, `useReducer`), Context API cho xác thực người dùng (`AuthContext`) và hộp thoại xác nhận tập trung (`ConfirmContext`); Axios HTTP Client tích hợp bộ lọc chặn Token (Interceptors).
3. **Phía Mobile App (Ứng dụng Độc giả Sinh viên & Giảng viên):**
   - *Nền tảng phát triển:* **Flutter 3.24 (Dart 3.5)**, hỗ trợ biên dịch mã gốc (Native code) cho cả hệ điều hành Android và iOS từ một cơ sở mã nguồn duy nhất.
   - *Kiến trúc ứng dụng:* Áp dụng mô hình **Feature-first Clean Architecture** (chia theo từng tính năng nghiệp vụ: `auth`, `rooms`, `schedule`, `booking`, `usage`, `notification`, `profile`).
   - *Quản lý trạng thái:* Riverpod / Provider kết hợp cơ chế bộ nhớ đệm an toàn `FlutterSecureStorage` để lưu trữ mã băm Token và khóa phiên sinh trắc học (Local Authentication: FaceID / Vân tay).
   - *Kết nối mạng:* Thư viện `Dio Client` cấu hình Interceptor tự động làm mới token và bao đóng dữ liệu phản hồi dạng `ApiEnvelope<T>`.
4. **Hạ tầng Cơ sở dữ liệu và Lưu trữ đối tượng:**
   - *Hệ quản trị CSDL:* **PostgreSQL 16.4 (Alpine Linux)**, tích hợp phần mở rộng `btree_gist` để vận hành chỉ mục loại trừ khoảng thời gian chống đặt trùng lịch.
   - *Hệ thống lưu trữ đối tượng:* **MinIO Object Storage** (chuẩn tương thích AWS S3), triển khai trong Docker Container quản lý các Bucket `violation-evidences` và `incident-reports`.

### 4.1.3 Công cụ hỗ trợ phát triển và quản lý phiên bản
- *Môi trường phát triển tích hợp (IDEs):* Visual Studio 2022 Community (Backend .NET), Visual Studio Code (React & TypeScript), Android Studio & Xcode (Flutter Mobile).
- *Công cụ kiểm thử và tài liệu hóa API:* Postman, Swagger UI (OpenAPI Specification 3.0 tích hợp sẵn tại đường dẫn `/swagger`).
- *Môi trường ảo hóa và đóng gói:* Docker Desktop 4.34, Docker Engine 27.x và Docker Compose v2.29+ điều phối đồng thời các dịch vụ Backend, PostgreSQL và MinIO.
- *Quản lý phiên bản:* Git kết hợp nền tảng lưu trữ mã nguồn GitHub, tuân thủ mô hình phân nhánh GitFlow (`main`, `develop`, `feature/*`, `hotfix/*`).

---

## 4.2 HIỆN THỰC CÁC CHỨC NĂNG TRÊN NỀN TẢNG WEB (FULL PHÂN HỆ ĐỘC GIẢ VÀ QUẢN TRỊ)

Nền tảng Web của hệ thống HUIT-RoMan được hiện thực hóa toàn diện, bao gồm cả không gian dịch vụ dành cho **Độc giả (Sinh viên, Giảng viên, Khách vãng lai)** và không gian làm việc chuyên sâu dành cho **Cán bộ Quản lý (Thủ thư, Quản trị viên)**:

---

### A. PHÂN HỆ ĐỘC GIẢ VÀ CÔNG CỘNG TRÊN WEB

#### 4.2.1 Giao diện Trang chủ Cổng thông tin Thư viện (`HomePage.tsx`)
- **Thành phần hiển thị:** Banner giới thiệu hệ thống nhận diện HUIT; khối trạng thái vận hành tức thời của thư viện (tổng số phòng sẵn sàng phục vụ); khu vực giới thiệu các loại hình phòng học (phòng học nhóm, phòng hội thảo mini, phòng media); widget hiển thị ca mượn đang hoạt động của cá nhân kèm nút điểm danh nhận phòng nhanh.
- **Chức năng thao tác:** Độc giả có thể xem nhanh giờ mở cửa phục vụ, tra cứu loại phòng phù hợp và nhấp nút *"Đặt phòng ngay"* để chuyển sang quy trình đăng ký mượn phòng.

*(Hình 4.1: Giao diện Trang chủ Cổng thông tin Thư viện HUIT)*

#### 4.2.2 Giao diện Đăng nhập và xác thực hệ thống (`LoginPage.tsx`)
- **Thành phần hiển thị:** Khung trái thể hiện hình ảnh cổng trường HUIT 140 Lê Trọng Tấn và thông tin đường dây nóng hỗ trợ; khung phải là biểu mẫu đăng nhập với ô nhập *Mã số thẻ HUIT* (MSSV/MSCB), *Mật khẩu* (có nút ẩn/hiện), tùy chọn *Ghi nhớ đăng nhập* và liên kết *Quên mật khẩu*.
- **Chức năng thao tác:** Xác thực danh tính người dùng với CSDL, băm mật khẩu bảo mật và cấp mã định danh JWT Bearer Token, tự động phân quyền điều hướng người dùng (sinh viên về trang chủ, thủ thư về dashboard quản trị).

*(Hình 4.2: Giao diện Đăng nhập tại website HUIT-RoMan)*

#### 4.2.3 Giao diện Tra cứu Nội quy & Quy định mượn phòng (`RegulationsPage.tsx`)
- **Thành phần hiển thị:** Toàn văn quy định sử dụng phòng dùng chung thư viện HUIT: đối tượng được phép mượn, khung giờ phục vụ, sức chứa tối thiểu cho từng loại phòng, quy tắc ứng xử (giữ gìn vệ sinh, không mang thức ăn), chế tài xử phạt khi vi phạm và chính sách hủy đơn No-Show quá hạn 15 phút.
- **Chức năng thao tác:** Cung cấp thanh tìm kiếm điều khoản nhanh và bảng tổng hợp quy chuẩn đánh giá 3 tiêu chí nghiệm thu phòng giúp sinh viên nắm vững trước khi tạo đơn.

*(Hình 4.3: Giao diện Tra cứu Nội quy và Quy định mượn phòng)*

#### 4.2.4 Giao diện Xem Lịch phòng thời gian thực theo ca tiết (`SchedulePage.tsx`)
- **Thành phần hiển thị:** Lưới thời gian trực quan (Weekly/Daily Timeline Grid). Trục ngang thể hiện danh sách các phòng học theo từng tầng; trục dọc là các ca tiết chuẩn HUIT (từ Tiết 1 đến Tiết 12, tương ứng 07:00 đến 21:00). Các ô trạng thái hiển thị màu sắc: *Xanh lá* (Trống), *Đỏ* (Đã duyệt), *Vàng* (Chờ duyệt), *Xám* (Bảo trì).
- **Chức năng thao tác:** Bộ lọc theo Tầng lầu, Sức chứa và Ngày mượn. Người dùng rê chuột vào từng ô để xem thông tin chi tiết ca mượn hoặc nhấp giữ chuột kéo trên các khung giờ trống để mở nhanh form đặt phòng.

*(Hình 4.4: Giao diện Xem Lịch phòng thời gian thực theo ca tiết)*

#### 4.2.5 Giao diện Đăng ký mượn phòng học trực tuyến (`BookingPage.tsx`)
- **Thành phần hiển thị:** Quy trình đặt phòng từng bước (Booking Wizard) chuyên nghiệp: Bước 1 - Chọn loại phòng và khung thời gian; Bước 2 - Chọn phòng học phù hợp trên sơ đồ; Bước 3 - Nhập số lượng người tham gia dự kiến, tên hoạt động học tập và mục đích chi tiết; Bước 4 - Xác nhận điều khoản nội quy.
- **Chức năng thao tác:** Hệ thống tự động kiểm tra tính hợp lệ và ràng buộc số người tối thiểu. Khi bấm *"Xác nhận đặt phòng"*, hệ thống gửi kèm mã `Idempotency-Key` qua Header để chống bấm đúp gửi trùng đơn.

*(Hình 4.5: Giao diện Đăng ký mượn phòng học trực tuyến)*

#### 4.2.6 Giao diện Quản lý Đơn đặt phòng của tôi (`BookingPage.tsx` - My Bookings Tab)
- **Thành phần hiển thị:** Bảng danh sách các đơn đặt phòng của chính độc giả, phân loại theo trạng thái: *Chờ duyệt*, *Đã duyệt*, *Đang sử dụng*, *Lịch sử hoàn tất*, *Đã hủy*. Mỗi dòng hiển thị mã đơn, tên phòng, khung giờ, mã xác nhận nhận phòng và lý do từ chối (nếu có).
- **Chức năng thao tác:** Cho phép độc giả xem chi tiết ca mượn, bấm nút *Hủy đơn* (nếu trước giờ bắt đầu tối thiểu 2 tiếng) hoặc mở hộp thoại nhập mã OTP nhận phòng khi đến giờ hẹn.

*(Hình 4.6: Giao diện Quản lý Đơn đặt phòng cá nhân của độc giả)*

#### 4.2.7 Tiện ích Khung chat Hỗ trợ trực tuyến thời gian thực (`LiveChatWidget.tsx`)
- **Thành phần hiển thị:** Cửa sổ chat nổi (Floating Widget) ở góc phải dưới màn hình; hiển thị tên thủ thư trực ca, danh sách tin nhắn trao đổi và ô nhập nội dung hỗ trợ.
- **Chức năng thao tác:** Kết nối máy chủ qua SignalR WebSocket (`/hubs/chat`), cho phép độc giả gửi thắc mắc tức thời về quy định, sự cố phòng hoặc thủ tục nhận phòng và nhận phản hồi từ thủ thư trực ca ngay lập tức.

*(Hình 4.7: Tiện ích Khung chat Hỗ trợ trực tuyến thời gian thực trên Web)*

---

### B. PHÂN HỆ QUẢN TRỊ VÀ THỦ THƯ TRÊN WEB (`AdminDashboardPage.tsx`)

#### 4.2.8 Bảng điều khiển Quản trị tổng quan (Admin Dashboard)
- **Thành phần hiển thị:** Hệ thống các thẻ số liệu thống kê nhanh (KPI Cards): Số phòng đang trống, số phòng đang có người học, số đơn đang chờ xét duyệt và số phòng đang bảo trì; khung cảnh báo danh sách các ca học sắp hết giờ và ca quá hạn chưa trả phòng.
- **Chức năng thao tác:** Cung cấp lối tắt điều hướng nhanh đến các tab nghiệp vụ chuyên sâu và nút mở ca trực thư viện đầu ngày.

*(Hình 4.8: Giao diện Bảng điều khiển Quản trị tổng quan Dashboard)*

#### 4.2.9 Giao diện Phê duyệt đơn đặt phòng & Đối soát xung đột tự động (`AdminBookingApprovalTab.tsx`)
- **Thành phần hiển thị:** Danh sách các đơn mượn phòng chờ duyệt kèm thông tin chi tiết người mượn, MSSV, khoa/lớp, phòng, thời gian và mục đích; khung cảnh báo viền đỏ nổi bật nếu ca đặt bị chồng lấn thời gian với ca khác.
- **Chức năng thao tác:** Thủ thư bấm *Duyệt ngay (1-Click Approve)* để chấp thuận và gửi email mã nhận phòng; hoặc bấm *Từ chối* kèm nhập lý do gửi về cho sinh viên; xem lịch sử phê duyệt đa cấp.

*(Hình 4.9: Giao diện Phê duyệt đơn đặt phòng và Cảnh báo xung đột lịch)*

#### 4.2.10 Phiên sử dụng phòng (`AdminUsageSessionsTab.tsx`)
- **Thành phần giao diện:** Khối thẻ chỉ số thời gian thực (*Đang sử dụng phòng*, *Chờ nhận phòng*, *Đã trả phòng*, *Tổng phiên theo lịch*); bộ lọc trạng thái ca mượn và thanh tìm kiếm nhanh theo MSSV, Tên người mượn, Mã xác nhận; bảng dữ liệu phiên phòng hiển thị mã check-in, phòng học, người chịu trách nhiệm, ca tiết đăng ký, thời điểm check-in/check-out thực tế và nút thao tác nghiệm thu.
- **Chức năng thao tác:** 
  - *Check-in nhận phòng:* Nhân viên nhập mã xác nhận 6 số để kích hoạt phiên phòng cho độc giả khi đến quầy.
  - *Nghiệm thu & Bàn giao:* Mở form nghiệm thu 3 tiêu chí (*Vệ sinh*, *Trang thiết bị*, *Hiện trạng cơ sở vật chất*) theo thang 1–5 sao, ghi nhận tình trạng thực tế và bấm xác nhận để tự động chuyển phòng về trạng thái "Trống".
  - *Hỗ trợ khẩn cấp:* Cho phép hủy phiên hoặc can thiệp đổi phòng khi có sự cố kỹ thuật đột xuất.

*(Hình 4.10: Giao diện Giám sát phiên phòng và Khảo sát bàn giao)*

#### 4.2.11 Quản lý danh mục phòng học (`AdminRoomTypesTab.tsx`)
- **Thành phần giao diện:** Bảng danh mục các loại hình phòng học dùng chung trong toàn trường (*Phòng học nhóm*, *Phòng lý thuyết*, *Phòng thuyết trình*, *Phòng hội thảo*...); các cột thông số cấu hình: *Mã loại phòng*, *Tên loại phòng*, *Đơn vị trực thuộc* (Thư viện / Phòng Đào tạo), *Sức chứa chuẩn*, *Cơ chế duyệt 2 cấp (RequiresSecondApproval)*, *Quy tắc đặt (Theo ca tiết / Theo giờ tự do)* và *Trạng thái*; nút *Thêm loại phòng mới*.
- **Chức năng thao tác:**
  - *Thêm/Sửa loại phòng:* Khai báo tên loại phòng, phân bổ đơn vị quản lý, thiết lập sức chứa tối thiểu/tối đa và thời lượng mượn tối đa cho phép.
  - *Cấu hình nghiệp vụ duyệt 2 cấp:* Bật/tắt cờ duyệt cấp 2 đối với các phòng đặc thù (như hội trường, phòng máy chuyên dụng) yêu cầu sự phê duyệt thêm từ Trưởng đơn vị.
  - *Khóa/Mở danh mục:* Tạm ngưng áp dụng loại phòng khi có kế hoạch tu sửa đồng loạt cơ sở vật chất.

*(Hình 4.11: Giao diện Quản lý danh mục loại phòng học)*

#### 4.2.12 Quản lý phòng học (`AdminRoomsManagementTab.tsx`)
- **Thành phần giao diện:** Bộ lọc đa năng theo *Khoa/Đơn vị*, *Loại phòng*, *Tòa nhà*, *Tầng lầu* và *Trạng thái*; bảng danh sách phòng học vật lý chi tiết gồm: *Mã phòng (RoomCode)*, *Tên phòng*, *Vị trí (Dãy/Tầng)*, *Sức chứa*, *Loại phòng*, *Trạng thái vận hành (Trống, Đang sử dụng, Bảo trì)*, *Số lượng thiết bị phân bổ* và các nút thao tác *Sửa*, *Đổi trạng thái*, *Xem thiết bị*, *Xóa mềm*.
- **Chức năng thao tác:**
  - *Thêm mới & Cập nhật phòng:* Nhập thông tin định danh phòng, vị trí mặt bằng và gán vào loại phòng tương ứng.
  - *Chuyển trạng thái vận hành:* Chuyển nhanh phòng sang trạng thái "Bảo trì" khi phát hiện sự cố để tự động ẩn khỏi sơ đồ đặt phòng trực tuyến của sinh viên; chuyển lại "Trống" khi hoàn tất sửa chữa.
  - *Quản lý thiết bị theo phòng:* Xem chi tiết danh mục thiết bị và điều chuyển trang thiết bị vật lý trong phòng.

*(Hình 4.12: Giao diện Quản lý danh sách phòng học)*

#### 4.2.13 Quản lý khoa đơn vị (`AdminDepartmentsTab.tsx`)
- **Thành phần giao diện:** Bảng danh sách các Đơn vị / Phòng ban / Khoa trong trường tham gia quản trị tài nguyên phòng dùng chung (*Thư viện HUIT*, *Phòng Đào tạo*, *Khoa CNTT*...); các cột dữ liệu: *Mã đơn vị*, *Tên đơn vị*, *Email liên hệ*, *Số điện thoại*, *Trưởng đơn vị phụ trách (Manager)*, *Tổng số phòng trực thuộc*, *Số lượng nhân sự*; modal thêm mới và chỉnh sửa đơn vị.
- **Chức năng thao tác:**
  - *Thêm mới & Cập nhật đơn vị:* Khai báo và quản lý thông tin các đơn vị quản lý phòng học trên toàn trường.
  - *Phân định phạm vi tài nguyên:* Phân bổ phòng học và nhân sự thuộc quyền quản lý của đơn vị, bảo đảm nguyên tắc phân quyền đa đơn vị (Manager và Employee đơn vị nào chỉ quản lý phòng của đơn vị đó).
  - *Xóa đơn vị:* Xóa đơn vị khi hoàn tất sáp nhập hoặc ngừng khai thác (có ràng buộc bảo đảm không còn phòng học hay nhân sự trực thuộc).

*(Hình 4.13: Giao diện Quản lý khoa đơn vị)*

#### 4.2.14 Quản lý nhân sự (`AdminEmployeesTab.tsx` & `AdminUsersTab.tsx`)
- **Thành phần giao diện:** Bảng danh sách nhân sự và tài khoản hệ thống: *Mã cán bộ (CardCode)*, *Họ và tên*, *Email trường*, *Đơn vị trực thuộc*, *Chức vụ*, *Vai trò hệ thống (Admin, Manager, Employee)*, *Trạng thái (Hoạt động / Tạm khóa)*; bộ lọc theo Đơn vị, Vai trò và thanh tìm kiếm; modal tạo mới hồ sơ cán bộ và modal phân quyền chức danh.
- **Chức năng thao tác:**
  - *Thêm hồ sơ nhân sự:* Tạo mới tài khoản cán bộ, thiết lập mật khẩu khởi tạo, phân bổ vào đơn vị làm việc và chức danh chuyên môn.
  - *Phân quyền vai trò:* Gán quyền truy cập hệ thống theo đúng phân cấp: *Quản trị viên (Admin)*, *Quản lý đơn vị (Manager)* hoặc *Nhân viên trực ban (Employee)*.
  - *Khóa/Mở tài khoản & Cấp lại mật khẩu:* Vô hiệu hóa quyền truy cập khi nhân sự nghỉ việc hoặc kích hoạt quy trình cấp lại mật khẩu an toàn qua OTP.

*(Hình 4.14: Giao diện Quản lý nhân sự và phân quyền)*

#### 4.2.15 Quản lý ca trực nhật (`AdminShiftsTab.tsx`)
- **Thành phần giao diện:** Lịch trực tuần/tháng dạng lưới trực quan thể hiện các ca trực trong ngày (*Ca 1 - Sáng*, *Ca 2 - Chiều*, *Ca 3 - Tối*) cùng danh sách nhân sự được bố trí; khu vực **Sổ giao ban trực ban** ghi nhận diễn biến trong ca, số lượng phòng đã phục vụ và lưu ý phát sinh; thẻ thông tin ca trực hiện hành kèm danh sách nhân sự đang trực (On-Duty Staff).
- **Chức năng thao tác:**
  - *Phân công lịch trực:* Gán nhân sự vào từng ca trực tuần, hệ thống tự động kiểm tra tránh trùng lặp ca hoặc vượt quá giờ quy định.
  - *Điểm danh vào ca:* Cán bộ bấm xác nhận nhận ca trực, hệ thống đồng bộ danh tính cán bộ trực lên widget chat hỗ trợ để tiếp nhận yêu cầu từ độc giả.
  - *Ghi sổ bàn giao điện tử:* Kết thúc ca, nhân viên nhập nhật ký bàn giao ca, tổng kết các sự cố phát sinh và chuyển giao trách nhiệm cho ca kế tiếp.

*(Hình 4.15: Giao diện Quản lý ca trực và Sổ giao ban trực nhật)*

#### 4.2.16 Xử lý vi phạm (`AdminViolationsTab.tsx`)
- **Thành phần giao diện:** Bảng danh sách biên bản vi phạm nội quy: *Mã biên bản*, *Sinh viên vi phạm (MSSV, Họ tên)*, *Phòng học liên quan*, *Hành vi vi phạm*, *Thời điểm lập*, *Hình thức chế tài*, *Trạng thái chế tài (Đang hiệu lực / Đã hết hạn / Đã gỡ)*; modal lập biên bản vi phạm mới kèm vùng kéo-thả tải lên minh chứng ảnh/video; khung xem trước minh chứng kết nối trực tiếp MinIO Object Storage.
- **Chức năng thao tác:**
  - *Lập biên bản vi phạm:* Nhập thông tin vi phạm, liên kết ca mượn phòng, tải ảnh/video bằng chứng hiện trường lên máy chủ MinIO.
  - *Áp dụng chế tài tự động:* Hệ thống tự động kích hoạt mức phạt tương ứng (nhắc nhở, cảnh cáo, hoặc tạm khóa quyền đặt phòng của sinh viên trong 7–30 ngày lưu vào bảng `UserRestrictions`).
  - *Xem xét khiếu nại & Gỡ phạt:* Cho phép cán bộ quản lý xem xét giải trình hợp lý từ sinh viên để gỡ chế tài hoặc kết thúc sớm thời hạn phạt.

*(Hình 4.16: Giao diện Lập biên bản vi phạm và Quản lý chế tài)*

#### 4.2.17 Quản lý thiết bị (`AdminEquipmentsManagementTab.tsx`)
- **Thành phần giao diện:** Bảng thống kê trang thiết bị theo từng phòng: *Mã thiết bị*, *Tên thiết bị*, *Nhóm thiết bị (Máy chiếu, Máy lạnh, Loa, Micro, Bảng thông minh)*, *Phòng được bố trí*, *Tình trạng kỹ thuật (Hoạt động tốt, Cần bảo trì, Hỏng)*, *Ngày lắp đặt*; bộ lọc theo nhóm thiết bị, phòng học và tình trạng; modal thêm mới và điều chuyển thiết bị.
- **Chức năng thao tác:**
  - *Thêm và định danh thiết bị:* Đăng ký thiết bị mới vào kho tài sản hệ thống, phân nhóm và cấu hình thông số kỹ thuật.
  - *Phân bổ và điều chuyển:* Gán thiết bị vào phòng học cụ thể hoặc luân chuyển thiết bị giữa các phòng đáp ứng nhu cầu sử dụng.
  - *Cập nhật tình trạng & Chuyển bảo dưỡng:* Đánh dấu thiết bị hư hỏng, chuyển trạng thái "Bảo trì" và tự động sinh bản ghi theo dõi lịch sử sửa chữa (`MaintenanceRecords`).

*(Hình 4.17: Giao diện Quản lý danh mục và phân bổ trang thiết bị)*

#### 4.2.18 Quản lý báo cáo sự cố (`AdminIncidentsTab.tsx`)
- **Thành phần giao diện:** Thống kê sự cố (*Tổng số*, *Chờ tiếp nhận*, *Đang xử lý*, *Đã khắc phục*); danh sách phiếu báo cáo sự cố cơ sở vật chất từ sinh viên/thủ thư: *Mã sự cố*, *Phòng học*, *Thiết bị gặp sự cố*, *Mô tả lỗi*, *Ảnh hiện trường*, *Mức độ khẩn cấp*, *Người báo cáo*, *Trạng thái*; nút thao tác *Tiếp nhận*, *Phân công* và nút hành động nhanh *Khắc phục 1 chạm (Resolve)*.
- **Chức năng thao tác:**
  - *Tiếp nhận và đánh giá sự cố:* Xem báo cáo và hình ảnh hiện trường để thẩm định mức độ khẩn cấp.
  - *Khóa phòng bảo trì:* Với sự cố nghiêm trọng ảnh hưởng đến việc học, hệ thống tự động khóa phòng sang trạng thái "Bảo trì" để ngăn chặn các lượt đặt mới.
  - *Khắc phục 1 chạm (Resolve):* Khi kỹ thuật viên sửa xong ngoài thực địa, cán bộ bấm nút 1 chạm; hệ thống tự động đóng sự cố kỹ thuật và hoàn trả trạng thái phòng từ "Bảo trì" về "Trống" tức thì.

*(Hình 4.18: Giao diện Tiếp nhận và Xử lý sự cố kỹ thuật phòng học 1 chạm)*

---

## 4.3 HIỆN THỰC CÁC CHỨC NĂNG TRÊN NỀN TẢNG MOBILE (SINH VIÊN & GIẢNG VIÊN)

### 4.3.1 Đăng nhập và Thẻ sinh viên điện tử (Mã QR)
- **Màn hình Đăng nhập Mobile (`login_page.dart`):**
  - Sinh viên và giảng viên đăng nhập bằng Mã số thẻ HUIT (MSSV) và mật khẩu tài khoản trường.
  - Tích hợp tính năng đăng nhập sinh trắc học thông qua thư viện `local_auth` của Flutter: Sau lần đăng nhập đầu tiên thành công, người dùng có thể kích hoạt FaceID hoặc Quét vân tay để mở ứng dụng tức thì mà không cần nhập lại mật khẩu.
- **Thẻ thư viện điện tử (`profile_page.dart`):**
  - Màn hình cá nhân mô phỏng trực quan chiếc thẻ sinh viên/cán bộ HUIT với màu xanh nhận diện thương hiệu, họ tên, MSSV, khoa trực thuộc và niên khóa.
  - Tâm điểm của thẻ là **Mã QR định danh động (Dynamic QR Code)**. Khi đến thư viện, sinh viên có thể xuất trình mã QR này để thủ thư dùng máy quét cầm tay quét nhận diện danh tính và đối soát nhận phòng nhanh chóng.

*(Hình 4.6: Màn hình Đăng nhập và Thẻ sinh viên điện tử trên Mobile App)*

### 4.3.2 Tra cứu phòng học và tình trạng trống
- **Lưới thời gian thực các phòng (`schedule_page.dart`):**
  - Giao diện được thiết kế tối ưu cho thao tác vuốt chạm trên thiết bị di động: Trục ngang thể hiện danh sách các phòng học theo từng tầng lầu; trục dọc là các mốc thời gian từ 07:00 sáng đến 21:00 tối.
  - Mã màu sắc thể hiện rõ ràng: Màu xanh lá cây thể hiện khung giờ còn trống có thể đăng ký; màu đỏ thể hiện phòng đã có lịch mượn; màu xám sọc thể hiện phòng đang bảo trì.
- **Bộ lọc phòng học thông minh (`rooms_page.dart`):**
  - Cho phép người dùng chạm chọn ngày cần mượn thông qua lịch tuần trượt ngang.
  - Lọc nhanh theo sức chứa nhóm (2-5 người, 6-10 người, trên 15 người) và lọc theo tiện ích phòng (có máy chiếu, có màn hình TV lớn, có bảng kính viết bút lông).

*(Hình 4.7: Màn hình Tra cứu tình trạng phòng học thời gian thực trên Mobile App)*

### 4.3.3 Đăng ký mượn phòng học
- Khi người dùng chạm vào một khung giờ còn trống trên màn hình tra cứu, ứng dụng tự động mở biểu mẫu đăng ký dạng **Modal Bottom Sheet** trượt mượt mà từ đáy màn hình (`booking_create_page.dart`).
- **Quy trình điền thông tin đăng ký:**
  1. *Chọn khung giờ:* Người dùng có thể chọn mượn theo các ca tiết học chuẩn HUIT hoặc chọn giờ bắt đầu/kết thúc tùy chỉnh.
  2. *Nhập số người tham gia dự kiến:* Ứng dụng tự động kiểm tra với sức chứa tối thiểu của phòng. Nếu người dùng chọn phòng 10 người nhưng chỉ nhập 2 người, hệ thống sẽ cảnh báo không đủ số lượng tối thiểu theo quy định.
  3. *Mục đích mượn phòng:* Nhập lý do (Ví dụ: "Học nhóm môn Kiến trúc Phần mềm", "Luyện thuyết trình khóa luận tốt nghiệp").
- Sau khi bấm nút *"Gửi yêu cầu đặt phòng"*, ứng dụng gửi mã khóa chống gửi trùng lặp `Idempotency-Key` qua Header. Khi gửi thành công, giao diện chuyển sang màn hình chúc mừng (`booking_success_page.dart`) và chuyển đơn vào trạng thái "Chờ duyệt".

*(Hình 4.8: Màn hình Biểu mẫu đăng ký mượn phòng học trên Mobile App)*

### 4.3.4 Theo dõi trạng thái ca đặt và điều khiển phiên sử dụng
- **Quản lý danh sách ca đặt (`bookings_page.dart`):**
  - Phân loại rõ ràng qua 4 tab: *Chờ duyệt*, *Đã duyệt*, *Đang sử dụng*, *Lịch sử*.
  - Tại mỗi thẻ ca đặt, người dùng có thể xem chi tiết phòng, thời gian, tên thủ thư đã phê duyệt và lý do từ chối (nếu có). Người dùng có thể chủ động hủy đơn mượn phòng trước 2 tiếng so với giờ bắt đầu thông qua hộp thoại `cancel_booking_sheet.dart`.
- **Điểm danh nhận phòng bằng mã OTP (`usage_code_sheet.dart`):**
  - Đúng vào khung giờ bắt đầu ca mượn phòng (trong khung cửa sổ cho phép từ 0 đến 15 phút), nút *"Điểm danh nhận phòng"* trên giao diện sẽ sáng lên.
  - Sinh viên chạm vào nút, backend tự động sinh một mã OTP 6 số ngẫu nhiên và gửi thẳng về email sinh viên `@huit.edu.vn`. Sinh viên mở email lấy mã và nhập vào ô gồm 6 ô số trên ứng dụng. Khi mã chính xác, phòng lập tức mở khóa và chuyển sang trạng thái "Đang sử dụng".
- **Giao diện phiên sử dụng đang diễn ra (`usage_history_page.dart`):**
  - Hiển thị đồng hồ đếm ngược thời gian còn lại của ca mượn phòng (Countdown Timer).
  - *Nút "Xin gia hạn thêm giờ" (`extend_session_sheet.dart`):* Nếu ca học sau đó chưa có ai đặt, sinh viên có thể xin gia hạn thêm 30 hoặc 60 phút. Yêu cầu được gửi tự động lên hệ thống để thủ thư xét duyệt.
  - *Nút "Báo hỏng thiết bị":* Cho phép sinh viên gửi ảnh chụp thiết bị trong phòng bị sự cố kỹ thuật về cho thủ thư hỗ trợ.
- **Đánh giá sau khi trả phòng (`feedback_sheet.dart`):**
  - Ngay sau khi thủ thư hoàn tất nghiệm thu trả phòng tại quầy, ứng dụng di động của sinh viên tự động hiển thị hộp thoại chấm điểm độ hài lòng (từ 1 đến 5 sao) và gửi lời nhận xét về không gian học tập.

*(Hình 4.9: Màn hình Điểm danh nhận phòng bằng OTP và Điều khiển phiên sử dụng)*

### 4.3.5 Tiếp nhận thông báo đẩy (Push Notifications)
Màn hình thông báo (`notifications_page.dart`) kết nối trực tiếp với trung tâm thông báo của máy chủ:
- Nhận thông báo đẩy tức thời ngay khi đơn đặt phòng được thủ thư phê duyệt thành công hoặc bị từ chối kèm lý do chi tiết.
- Nhận thông báo nhắc nhở chuẩn bị nhận phòng trước 15 phút giờ bắt đầu buổi học, giúp sinh viên không bị trễ giờ dẫn đến bị phạt No-Show.
- Nhận cảnh báo nhắc nhở giữ gìn trật tự và vệ sinh từ thủ thư trực ca. Chạm vào thông báo sẽ mở ngay ca đặt hoặc phiên sử dụng tương ứng.

*(Hình 4.10: Màn hình Trung tâm thông báo đẩy trên Mobile App)*

---

## 4.4 HIỆN THỰC CÁC DỊCH VỤ XỬ LÝ NỀN TẢNG (BACKGROUND SERVICES)

### 4.4.1 Cơ chế chống đặt trùng lịch mức CSDL (PostgreSQL GiST Range Exclusion Constraint)
Để giải quyết bài toán cốt lõi về tranh chấp tài nguyên phòng học trong môi trường nhiều người dùng truy cập đồng thời, hệ thống áp dụng ràng buộc loại trừ độc đáo tại nhân PostgreSQL:
- **Cấu hình Migration (`20261022085713_AddBookingOverlapConstraint.cs`):**
  ```sql
  CREATE EXTENSION IF NOT EXISTS btree_gist;

  ALTER TABLE "BookingDetails"
  ADD CONSTRAINT "EX_BookingDetails_Room_NoOverlap"
  EXCLUDE USING gist (
      "RoomId" WITH =,
      tstzrange("StartAt", "EndAt", '[)') WITH &&
  )
  WHERE ("Status" IN ('Đã duyệt', 'Đang sử dụng', 'Chờ duyệt') AND "IsDeleted" = FALSE);
  ```
- **Ý nghĩa kỹ thuật:** Ràng buộc vận hành hoàn toàn tự động ở tầng nhân cơ sở dữ liệu. Mọi hành vi cố gắng ghi đè hai ca đặt phòng có dải thời gian giao nhau (`&&`) của cùng một phòng (`RoomId WITH =`) đều bị hệ thống chặn đứng tuyệt đối và tung ngoại lệ `ScheduleConflictException`, đảm bảo an toàn dữ liệu 100% mà không phụ thuộc vào lock phần mềm.

### 4.4.2 Dịch vụ nền tự động hủy đơn No-Show quá hạn 15 phút
Dịch vụ `BookingNoShowWatcher.cs` được đăng ký như một `IHostedService` trong .NET 8, vận hành ngầm định kỳ mỗi 60 giây:
- **Nguyên lý hoạt động:**
  1. Dịch vụ quét các bản ghi trong bảng `BookingDetails` có trạng thái 'Đã duyệt' mà giờ bắt đầu (`StartAt`) đã trôi qua quá 15 phút nhưng người dùng chưa thực hiện điểm danh nhận phòng (`UsageSession` chưa được tạo hoặc chưa check-in).
  2. Hệ thống tự động chuyển trạng thái đơn sang 'Đã hủy do No-Show', giải phóng phòng học về trạng thái 'Trống' để phục vụ các độc giả khác có nhu cầu đột xuất.
  3. Tự động ghi nhận một điểm phạt vào lịch sử người dùng và gửi thông báo nhắc nhở cảnh báo chế tài qua Email.

### 4.4.3 Dịch vụ sinh và xác thực mã OTP qua Email
Dịch vụ `EmailService.cs` kết nối máy chủ thư điện tử trường HUIT:
- Khi sinh viên bấm "Nhận phòng", hệ thống sử dụng bộ sinh số ngẫu nhiên an toàn (Cryptographic RNG) để tạo mã số OTP gồm 6 chữ số ngẫu nhiên (từ `100000` đến `999999`).
- Mã OTP được băm bảo mật bằng thuật toán SHA-256 (`CheckinOtpHash`) và lưu trong bảng `UsageSessions` kèm thời hạn hết hạn nghiêm ngặt là 10 phút (`CheckinOtpExpiresAt`).
- Email gửi đi được thiết kế theo chuẩn HTML Email nhận diện HUIT, cung cấp đầy đủ thông tin phòng, mã đối soát và mã OTP nổi bật.

### 4.4.4 Dịch vụ lưu trữ đối tượng MinIO Object Storage
Dịch vụ `MinioStorageService.cs` hiện thực hóa interface `IStorageService`:
- Khi thủ thư hoặc sinh viên tải lên tệp ảnh, video bằng chứng vi phạm hoặc sự cố kỹ thuật, dịch vụ tự động nén tệp, sinh tên tệp duy nhất theo định dạng GUID (`{guid}_{fileName}`) và đẩy trực tiếp vào Bucket lưu trữ an toàn trong MinIO.
- Dịch vụ cung cấp phương thức sinh đường dẫn có chữ ký bảo mật (Presigned URL) có thời hạn, cho phép trình duyệt hiển thị tệp tin xem trước trực quan mà không làm lộ cấu trúc lưu trữ nội bộ của máy chủ.

---

## KẾT LUẬN CHƯƠNG 4

Chương 4 đã phản ánh toàn diện và chi tiết quá trình hiện thực hóa mã nguồn hệ thống Quản lý và Đặt phòng Thư viện HUIT (HUIT-RoMan), bám sát toàn bộ các yêu cầu nghiệp vụ và mô hình thiết kế đã đề ra:
1. **Thiết lập môi trường vững chắc:** Triển khai thành công môi trường phát triển đồng bộ, kết hợp hài hòa giữa ASP.NET Core Web API (.NET 8), React 18, Flutter, PostgreSQL 16 và MinIO Object Storage.
2. **Hiện thực hóa phân hệ Web Quản trị & Vận hành:** Xây dựng đầy đủ các màn hình nghiệp vụ cho cán bộ quản lý thư viện: từ Đăng nhập phân quyền, Quản lý danh mục phòng học & thiết bị, Phê duyệt đơn đặt đối soát xung đột tự động, Ma trận theo dõi sử dụng phòng thời gian thực (nghiệm thu 3 tiêu chí, xử lý sự cố 1 chạm, xử phạt vi phạm) đến Báo cáo thống kê chuyên sâu xuất Excel/PDF.
3. **Hiện thực hóa phân hệ Mobile cho Độc giả:** Xây dựng ứng dụng di động Flutter mượt mà, tiện lợi cho sinh viên và giảng viên: từ Đăng nhập sinh trắc học, Thẻ sinh viên điện tử có mã QR, Tra cứu phòng trực quan, Đăng ký mượn phòng nhanh, Điểm danh nhận phòng bằng mã OTP bảo mật đến Tiếp nhận thông báo đẩy tức thời.
4. **Vận hành tự động hóa:** Triển khai thành công các dịch vụ nền tảng xử lý tự động (ràng buộc GiST loại trừ trùng lịch, quét tự động hủy đơn No-Show quá hạn 15 phút, dịch vụ OTP Email và lưu trữ MinIO), đảm bảo hệ thống vận hành tin cậy, chính xác và có hiệu năng cao.

Các kết quả hiện thực hóa này là tiền đề then chốt để tiến hành công tác kiểm thử chất lượng phần mềm, đánh giá hiệu năng và đóng gói triển khai thực tế tại Chương 5.
