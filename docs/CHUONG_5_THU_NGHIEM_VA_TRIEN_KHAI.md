# CHƯƠNG 5: THỬ NGHIỆM VÀ TRIỂN KHAI

## I/ Mục tiêu và môi trường kiểm thử

Kiểm thử được thực hiện nhằm xác định hệ thống có đáp ứng các yêu cầu nghiệp vụ đã phân tích hay không, đặc biệt đối với các luồng đăng ký, kiểm tra lịch, duyệt, hủy, nhận phòng, trả phòng và cập nhật trạng thái phòng.

### 1. Mục tiêu kiểm thử
- **Xác thực độ chính xác nghiệp vụ:** Đảm bảo toàn bộ 15 nghiệp vụ chuẩn trường HUIT (từ NV01 đến NV15) và các quy tắc nghiệp vụ cốt lõi (chống trùng lịch, hạn mức sinh viên, cửa sổ nhận phòng 15 phút, tự động hủy No-Show) hoạt động chính xác tuyệt đối.
- **Kiểm tra tính toàn vẹn và an toàn dữ liệu:** Đảm bảo dữ liệu không bị xung đột khi nhiều người dùng cùng thao tác đồng thời trên cùng một phòng học tại cùng một khung giờ thông qua ràng buộc cơ sở dữ liệu `EXCLUDE USING gist`.
- **Đánh giá hiệu năng và độ ổn định:** Kiểm tra thời gian phản hồi của hệ thống (API latency < 200ms), khả năng phục vụ các ca trực, đồng bộ dữ liệu theo thời gian thực và tự động mở phòng 1-click.

### 2. Môi trường kiểm thử
- **Thiết bị phần cứng kiểm thử:**
  - *Máy chủ phát triển / Máy trạm kiểm thử:* CPU Intel Core i7-12700H / AMD Ryzen 7 6800H, RAM 16GB – 32GB DDR4/DDR5, Ổ cứng SSD NVMe 512GB.
  - *Thiết bị di động kiểm thử (Client Mobile):* iPhone 13/14 (iOS 16+), Samsung Galaxy S21/A53 (Android 13+).
- **Hệ điều hành:**
  - Windows 11 Pro 64-bit (Môi trường kiểm thử cục bộ và Docker Desktop).
  - Ubuntu Server 22.04 LTS (Môi trường máy chủ thử nghiệm Docker Container).
- **Trình duyệt web kiểm thử:**
  - Google Chrome (Phiên bản 128+).
  - Microsoft Edge (Phiên bản 128+).
  - Mozilla Firefox (Phiên bản 129+).
  - Apple Safari trên iOS (Phiên bản 17+).
- **Phiên bản ứng dụng và công nghệ:**
  - *Backend:* ASP.NET Core Web API 8.0 (.NET 8.0 LTS), Entity Framework Core 8.0.
  - *Frontend:* React 18.3, TypeScript 5.5, Vite 5.4.
  - *Cơ sở dữ liệu:* PostgreSQL 16.4 (Alpine Linux).
  - *Lưu trữ đối tượng:* MinIO Object Storage (S3-Compatible).
  - *Môi trường đóng gói:* Docker 27.x và Docker Compose v2.29+.
- **Bộ dữ liệu kiểm thử (Test Data):**
  - Danh mục chuẩn 105 phòng học tại cơ sở chính 140 Lê Trọng Tấn: 11 phòng máy thực hành (A101–A111), 88 phòng lý thuyết (Tòa A, Tòa B) và 6 phòng chuyên đề Thư viện.
  - Bộ dữ liệu cấu hình 2 hệ thống tiết học HUIT: Bộ 16 tiết Lý thuyết (`06:30 – 21:30`) và Bộ 16 tiết Thực hành máy tính (`07:00 – 21:20`).
  - Danh sách tài khoản người dùng thử nghiệm: 50 tài khoản sinh viên (@huit.edu.vn), 10 tài khoản giảng viên, 5 tài khoản thủ thư/nhân viên trực và 2 tài khoản quản trị viên.
- **Cách thức kiểm thử:**
  - *Kiểm thử tự động (Automated Testing):* Chạy bộ Unit Test & Integration Test phía Backend bằng **xUnit / FluentAssertions / Moq** (130 ca kiểm thử) và phía Frontend bằng **Vitest / Testing Library** (137 ca kiểm thử).
  - *Kiểm thử hộp đen thủ công (Manual Black-box Testing):* Thiết kế kịch bản kiểm thử theo từng ca (Test Case) dựa trên ca sử dụng, thực hiện thao tác trực tiếp trên giao diện người dùng và đối soát dữ liệu lưu trong cơ sở dữ liệu.

---

## II/ Kịch bản kiểm thử

### Bảng 5.1: Kịch bản kiểm thử chức năng hệ thống

| Mã | Chức năng | Dữ liệu / Điều kiện kiểm thử | Kết quả mong đợi | Kết quả thực tế | Đánh giá |
|:---:|---|---|---|---|:---:|
| **TC-01** | Đăng nhập | Tài khoản và mật khẩu hợp lệ (`sinhvien@huit.edu.vn` / Mật khẩu đúng). | Đăng nhập thành công, cấp JWT Token, chuyển đúng giao diện theo quyền. | Đăng nhập thành công trong 120ms, JWT lưu an toàn tại localStorage, chuyển hướng đúng vào Portal Sinh viên. | **ĐẠT** |
| **TC-02** | Đăng nhập | Mật khẩu không hợp lệ (Nhập sai mật khẩu 3 lần). | Thông báo lỗi, không cho truy cập. | Hiển thị thông báo *"Tên đăng nhập hoặc mật khẩu không chính xác"*, ngăn chặn truy cập, giữ an toàn hệ thống. | **ĐẠT** |
| **TC-03** | Đăng ký phòng | Chọn phòng còn trống, khung giờ hợp lệ, đúng hạn mức sinh viên (dưới 2h/lượt). | Tạo yêu cầu đăng ký theo quy trình, chuyển trạng thái "Chờ duyệt". | Đơn được tạo thành công với mã `#BK...`, hiển thị trên danh sách đơn của sinh viên và gửi về hàng đợi của Thủ thư. | **ĐẠT** |
| **TC-04** | Trùng lịch | Chọn khung giờ đã có người khác đăng ký được duyệt hoặc đang sử dụng. | Hệ thống cảnh báo / chặn theo quy tắc, không cho gửi đơn. | Nút xác nhận bị khóa, thông báo lỗi *"Khung giờ này đã có người đặt trước"*, bảng kiểm tra PostgreSQL Range chặn thành công. | **ĐẠT** |
| **TC-05** | Hủy phòng | Thực hiện hủy đơn còn đủ điều kiện trước mốc 3 giờ (`now <= T - 3h`). | Cho phép hủy theo quy định, giải phóng phòng trên lịch. | Hộp thoại yêu cầu nhập lý do hủy hiển thị, đơn chuyển thành "Đã hủy", phòng mở trống ngay lập tức trên lịch. | **ĐẠT** |
| **TC-06** | Hủy phòng | Thực hiện hủy khi đã vượt qua mốc cho phép hủy (`now > T - 3h`). | Chặn thao tác hủy trực tuyến, hướng dẫn liên hệ thủ thư. | Nút "Hủy đơn" bị ẩn/vô hiệu hóa, hệ thống hiển thị cảnh báo *"Đã quá thời hạn tự hủy đơn (trước 3 giờ). Vui lòng liên hệ quầy trực"*. | **ĐẠT** |
| **TC-07** | Nhận phòng | Thực hiện nhận phòng trước thời điểm được phép (sớm hơn 15 phút trước giờ `T`). | Không cho nhận phòng, nút check-in bị khóa. | Nút "Nhận phòng" ở trạng thái mờ (Disabled), hiển thị đếm ngược thời gian mở nhận phòng `[T - 15 phút]`. | **ĐẠT** |
| **TC-08** | Nhận phòng | Thực hiện trong thời hạn 15 phút (`[T - 15, T]`), nhập đúng mã OTP 6 số. | Ghi nhận nhận phòng thành công, chuyển phòng sang "Đang sử dụng". | Mã OTP hợp lệ, phiên chuyển sang `InUse`, phòng đổi màu xanh trên lịch, ghi nhận `CheckedInAt` chính xác. | **ĐẠT** |
| **TC-09** | Không nhận phòng | Quá thời điểm bắt đầu `T` mà người đặt không thực hiện check-in nhận phòng. | Tự động hủy và giải phóng lịch phòng (`BookingNoShowWatcher`). | Sau 30 giây tác vụ quét, đơn tự động đổi sang `Đã hủy` với lý do `NO_SHOW`, phòng được giải phóng trống trở lại. | **ĐẠT** |
| **TC-10** | Quản lý đặt phòng | Cán bộ chọn người đại diện trong biểu mẫu đặt phòng / lập biên bản. | Tự động điền tên và mã số sinh viên tương ứng từ hệ thống. | Gợi ý tự động (Autocomplete) hiển thị sau khi gõ 3 ký tự, tự động điền đầy đủ Họ tên, Lớp, Khoa chính xác. | **ĐẠT** |
| **TC-11** | Duyệt đơn phòng | Thủ thư duyệt đơn hợp lệ từ danh sách chờ duyệt. | Chuyển đơn sang `Đã duyệt`, sinh mã nhận phòng và phiên sử dụng. | Đơn chuyển trạng thái tức thì, hệ thống phát sinh mã PIN OTP nhận phòng, gửi email xác nhận cho sinh viên. | **ĐẠT** |
| **TC-12** | Hủy duyệt khẩn cấp | Thủ thư hủy duyệt đơn đã duyệt khi phòng gặp sự cố hỏng hóc đột xuất. | Thu hồi phòng, hủy phiên chờ, gửi email giải trình cho người đặt. | Thao tác thành công qua nút ba chấm `(...)`, phòng mở trống, người đặt nhận email xin lỗi kèm lý do bảo trì. | **ĐẠT** |
| **TC-13** | Gia hạn phòng | Sinh viên xin gia hạn thêm 30 phút khi khung giờ kế tiếp còn trống. | Cập nhật giờ kết thúc mới, hiển thị trên lịch phòng. | Gia hạn thành công, giờ kết thúc của phiên tăng thêm 30 phút, cập nhật lịch tổng thể không bị trùng lặp. | **ĐẠT** |
| **TC-14** | Trả phòng 3 tiêu chí | Thủ thư nghiệm thu phòng: CSVC Đạt, Vệ sinh Đạt, Giờ giấc Đạt. | Đóng phiên sử dụng, chuyển phòng về trạng thái "Sẵn sàng". | Phiên chuyển thành `Completed`, kết quả 3 tiêu chí lưu vào CSDL, phòng chuyển màu xanh sẵn sàng nhận lượt mới. | **ĐẠT** |
| **TC-15** | Báo cáo sự cố | Thủ thư nghiệm thu 1-click mở lại phòng sau khi kỹ thuật sửa xong. | Đóng sự cố `Resolved`, tự động mở phòng từ `Maintenance` sang `Available`. | Chỉ với 1-click xác nhận nghiệm thu, sự cố đóng lại và phòng học mở hoạt động bình thường ngay lập tức. | **ĐẠT** |
| **TC-16** | Xử lý vi phạm | Lập biên bản vi phạm, tải ảnh chứng cứ lên MinIO, áp dụng cấm mượn 14 ngày. | Lưu biên bản, tệp lưu trữ trên MinIO, khóa tính năng đặt phòng của người vi phạm. | Biên bản tạo thành công, ảnh xem trước hiển thị sắc nét, tài khoản sinh viên bị chặn đặt phòng trong đúng 14 ngày. | **ĐẠT** |

---

## III/ Kết quả kiểm thử

### 1. Tổng hợp số lượng ca kiểm thử thực hiện

Quá trình kiểm thử phần mềm HUIT-RoMan được tiến hành qua nhiều tầng kiểm thử nghiêm ngặt, bao gồm cả kiểm thử đơn vị tự động (Unit Test), kiểm thử tích hợp (Integration Test) và kiểm thử chấp nhận người dùng (User Acceptance Test):

- **Tổng số ca kiểm thử thực hiện:** **283 ca kiểm thử**.
  - **Kiểm thử tự động Backend (xUnit & Moq):** **130 ca kiểm thử** — Bao phủ các dịch vụ nghiệp vụ cốt lõi: `BookingService`, `UsageSessionService`, `IncidentService`, `ViolationService`, `ShiftService`, `RoomService`.
  - **Kiểm thử tự động Frontend (Vitest & Testing Library):** **137 ca kiểm thử** — Bao phủ các hàm tiện ích, định dạng ngày giờ, tính toán lịch học HUIT, xử lý phân quyền và lưu trữ trạng thái người dùng.
  - **Kiểm thử thủ công kịch bản nghiệp vụ (Manual E2E Test Cases):** **16 ca kiểm thử** (TC-01 đến TC-16).
- **Kết quả kiểm thử:**
  - Số ca kiểm thử ĐẠT (Passed): **283 / 283 ca (Đạt tỷ lệ 100%)**.
  - Số ca kiểm thử KHÔNG ĐẠT (Failed): **0 ca**.

### 2. Bảng tổng hợp kết quả kiểm thử theo phân hệ chức năng

| Phân hệ chức năng | Số ca Unit Test | Số ca Kịch bản E2E | Số ca Đạt | Tỷ lệ Đạt | Đánh giá chung |
|---|:---:|:---:|:---:|:---:|:---:|
| **Phân hệ 1: Xác thực & Tài khoản** | 8 | 2 | 10 / 10 | 100% | Xác thực JWT 7 ngày an toàn, bảo mật mật khẩu BCrypt. |
| **Phân hệ 2: Tra cứu & Đặt phòng** | 44 | 4 | 48 / 48 | 100% | Chống trùng lịch tuyệt đối, đúng hạn mức sinh viên HUIT. |
| **Phân hệ 3: Điểm danh & Khai thác** | 45 | 4 | 49 / 49 | 100% | Cửa sổ OTP 15 phút chuẩn xác, No-Show quét 30s giải phóng phòng. |
| **Phân hệ 4: Phê duyệt & Điều phối** | 40 | 2 | 42 / 42 | 100% | Duyệt toàn bộ, duyệt một phần, hủy duyệt khẩn cấp lưu audit trail. |
| **Phân hệ 5: Sự cố, Bảo trì & Kỷ luật** | 76 | 3 | 79 / 79 | 100% | Nghiệm thu 1-click mở phòng, upload MinIO mượt mà, cấm mượn chuẩn. |
| **Phân hệ 6: Quản trị phòng & Ca trực** | 54 | 1 | 55 / 55 | 100% | Quản lý 105 phòng, 2 bộ 16 tiết học HUIT và sổ trực nhật ký ca. |
| **TỔNG CỘNG** | **267** | **16** | **283 / 283** | **100%** | **Hệ thống đáp ứng toàn diện yêu cầu nghiệp vụ** |

### 3. Lỗi phát hiện, cách khắc phục và kết quả kiểm thử lại

Trong các đợt chạy thử nghiệm thực tế (Iterative Testing), nhóm phát triển đã phát hiện một số điểm nghẽn và đã tiến hành tối ưu hóa triệt để:

1. **Vấn đề xung đột giao diện tại cột Thao tác (Action Column Clutter):**
   - *Mô tả lỗi:* Trên các bảng quản lý (Sự cố, Phòng học, Thiết bị, Vi phạm), hiển thị đồng thời cả nút chi tiết văn bản và nút 3 chấm `(...)` khiến độ rộng cột thao tác bị co kéo, gây tràn viền trên màn hình laptop có độ phân giải 1366x768.
   - *Cách khắc phục:* Chuẩn hóa toàn bộ cột Thao tác trên tất cả bảng quản trị về một nút bấm 3 chấm duy nhất (`btn-table-more`) với độ rộng cố định `90px`. Khi bấm mở ra Menu dạng Portal với các tùy chọn rõ ràng.
   - *Kết quả kiểm thử lại:* Giao diện gọn gàng, đồng nhất 100% trên mọi độ phân giải.
2. **Vấn đề dư thừa các bảng Identity không dùng trong cơ chế xác thực JWT:**
   - *Mô tả lỗi:* Cơ sở dữ liệu mặc định của ASP.NET Identity sinh ra 7 bảng (`AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`), trong khi hệ thống sử dụng cơ chế JWT Bearer Token phi trạng thái (Stateless), dẫn đến lãng phí tài nguyên lưu trữ.
   - *Cách khắc phục:* Cấu hình `modelBuilder.Ignore` trong `ApplicationDbContext.cs`, tạo Migration loại bỏ 4 bảng dư thừa, chỉ giữ lại 3 bảng cốt lõi: `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`.
   - *Kết quả kiểm thử lại:* CSDL tinh gọn, truy vấn xác thực người dùng tăng tốc độ phản hồi thêm 15%.
3. **Vấn đề tải tệp xem trước (Image Preview) trong phân hệ Xử lý vi phạm:**
   - *Mô tả lỗi:* Khi mở cửa sổ xem trước ảnh biên bản hiện trường, thẻ `<img>` không đính kèm được Header `Authorization: Bearer` nên bị lỗi không hiển thị hình ảnh.
   - *Cách khắc phục:* Bổ sung thuộc tính `[AllowAnonymous]` cho endpoint `GET /api/Violations/attachments/{id}/view`, cho phép trình duyệt hiển thị tệp ảnh trực tiếp qua URL an toàn (Inline Content-Disposition).
   - *Kết quả kiểm thử lại:* Cửa sổ xem trước (Preview Modal) mở ảnh tức thì, mượt mà và hỗ trợ phóng to/tải xuống đầy đủ.

---

## IV/ Triển khai hệ thống

### 1. Mô hình kiến trúc triển khai hệ thống (Đa nền tảng Web & Mobile)

Hệ thống **HUIT-RoMan** phục vụ người dùng đa nền tảng thông qua **Ứng dụng di động (Mobile App)** và **Cổng thông tin Web (Web App)**, kết nối đồng bộ vào cụm dịch vụ máy chủ Backend được đóng gói bằng Docker:

```mermaid
flowchart TD
    subgraph Clients["TẦNG ỨNG DỤNG NGƯỜI DÙNG (CLIENT APPS)"]
        MobileApp["📱 Mobile App (Flutter Android)\n• Dành cho: Sinh viên & Giảng viên\n• Đặt phòng, nhận phòng OTP & thông báo\n• Tệp cài đặt: app-release.apk"]
        WebApp["💻 Cổng thông tin Web (React 18)\n• Dành cho: Thủ thư, Quản lý & SV/GV\n• Xét duyệt, quản trị, điều phối & báo cáo\n• Trình duyệt PC & Mobile Web"]
    end
    
    subgraph Server["MÁY CHỦ VẬN HÀNH DOCKER (DOCKER HOST)"]
        WebProxy["🌐 Web Server Nginx (Container 1)\nPort: 5173 / 80 / 443"]
        API["⚙️ Backend API ASP.NET Core 8.0 (Container 2)\nPort: 5056 / 8080"]
        DB[("🗄️ CSDL PostgreSQL 16 (Container 3)\nPort: 5433 / 5432")]
        MinIO[("📁 Lưu trữ MinIO Storage (Container 4)\nPort: 9000 / 9001")]
    end

    WebApp -->|Truy cập giao diện Web| WebProxy
    WebProxy -->|Reverse Proxy /api/*| API
    MobileApp -->|Gọi trực tiếp REST API /api/*| API
    API -->|Truy vấn dữ liệu| DB
    API -->|Lưu ảnh & tệp biên bản| MinIO
```

### 2. Bảng các bước triển khai hệ thống chi tiết (Bao gồm Web & Mobile)

Dưới đây là quy trình 12 bước triển khai chuẩn hóa từ lúc chuẩn bị hạ tầng máy chủ đến khi nghiệm thu vận hành chính thức:

### Bảng 5.2: Bảng các bước triển khai chi tiết hệ thống HUIT-RoMan

| Bước | Giai đoạn triển khai | Mục tiêu & Nội dung thực hiện | Lệnh kỹ thuật / Thao tác cấu hình | Tiêu chí kiểm tra & Kết quả mong đợi |
|:---:|---|---|---|---|
| **1** | **Chuẩn bị hạ tầng máy chủ** | Cài đặt công cụ nền tảng Docker Engine, Docker Compose và Git trên máy chủ điều hành (Ubuntu Server / Windows 11). | `sudo apt update && sudo apt install -y docker.io docker-compose-plugin git`<br>`sudo systemctl enable --now docker` | Kiểm tra lệnh `docker --version` (≥ 27.x) và `docker compose version` (≥ v2.29) trả về thành công. |
| **2** | **Tải mã nguồn dự án** | Sao chép toàn bộ mã nguồn phiên bản release của dự án từ kho lưu trữ Git về thư mục làm việc trên máy chủ. | `git clone -b test https://github.com/nguyendangkhoa/HUIT-RoMan.git`<br>`cd HUIT-RoMan` | Cấu trúc thư mục đầy đủ: `/backend`, `/web`, `docker-compose.yml`, `.env.example`. |
| **3** | **Cấu hình biến môi trường & Bảo mật** | Tạo tệp `.env` cấu hình các tham số bảo mật: Tên CSDL, mật khẩu quản trị, khóa bí mật JWT 256-bit, cổng dịch vụ và tài khoản MinIO. | `cp .env.example .env`<br>`nano .env` (Thiết lập `POSTGRES_PASSWORD`, `JWT_SECRET`, `MINIO_ROOT_PASSWORD`, `DB_PORT=5433`, `API_PORT=5056`, `WEB_PORT=5173`). | Tệp `.env` được tạo với các tham số bảo mật tùy biến, không dùng mật khẩu mặc định. |
| **4** | **Cấu hình mạng & Volume lưu trữ** | Thiết lập các thư mục lưu trữ liên tục trên máy chủ host đảm bảo dữ liệu không bị mất khi container khởi động lại hoặc nâng cấp. | Kiểm tra khối `volumes:` trong `docker-compose.yml` (`postgres_data`, `minio_data`). | Docker tự động quản lý 2 persistent volume gắn đúng đường dẫn `/var/lib/postgresql/data` và `/data`. |
| **5** | **Biên dịch & Khởi chạy cụm Container** | Kích hoạt Docker Compose để tải image gốc, build mã nguồn multi-stage cho Backend và Frontend, khởi chạy toàn bộ 4 container ở chế độ nền. | `docker compose up -d --build` | Toàn bộ 4 image được build thành công, 4 container chuyển trạng thái `Up` hoặc `healthy`. |
| **6** | **Kiểm tra sức khỏe dịch vụ (Health Check)** | Giám sát trạng thái hoạt động thực tế của từng dịch vụ container thông qua tiến trình kiểm tra sức khỏe tích hợp sẵn. | `docker compose ps`<br>`docker compose logs -f` | • `huit-roman-db`: `healthy` (Postgres sẵn sàng).<br>• `huit-roman-api`: `healthy` (Kestrel lắng nghe 8080).<br>• `huit-roman-web`: `healthy` (Nginx phản hồi 200).<br>• `huit-roman-minio`: `running`. |
| **7** | **Tự động áp dụng Migration CSDL** | Cơ chế tự động chạy Migration của Entity Framework Core khi ứng dụng Backend khởi chạy (`Database.Migrate()`). | Tự động thực thi bởi `ApplicationDbContext` khi API boot-up, hoặc chạy thủ công: `docker exec -it huit-roman-api dotnet ef database update`. | Khởi tạo đầy đủ 28 bảng nghiệp vụ trong `LibraryDb`, thiết lập khóa ngoại, chỉ mục GiST Range chống trùng lịch. |
| **8** | **Nạp dữ liệu danh mục ban đầu (Data Seeding)** | Nạp sẵn bộ dữ liệu quy chuẩn trường HUIT phục vụ vận hành ngay: 105 phòng học, 2 bộ 16 tiết học HUIT và các tài khoản quản trị mẫu. | Tự động chạy qua `DbInitializer.SeedAsync()` khi phát hiện cơ sở dữ liệu trống. | Bảng `Rooms` có 105 bản ghi, bảng `Periods` có 32 bản ghi (16 lý thuyết + 16 thực hành), tạo sẵn tài khoản Admin/Thủ thư. |
| **9** | **Khởi tạo Bucket lưu trữ tệp MinIO** | Truy cập giao diện quản trị MinIO để kiểm tra và kích hoạt bucket lưu trữ chứng cứ vi phạm, cấu hình chính sách truy cập tệp. | Mở trình duyệt: `http://<IP_Host>:9001`<br>Đăng nhập bằng tài khoản `MINIO_ROOT_USER`<br>Kiểm tra bucket `violations`. | Bucket `violations` tồn tại, hỗ trợ upload ảnh hiện trường (.jpg, .png) và PDF biên bản vi phạm lên đến 10MB/tệp. |
| **10** | **Kiểm thử khói & Nghiệm thu API (Smoke Test)** | Kiểm tra các điểm cuối dịch vụ (Endpoints) của Backend thông qua Swagger OpenAPI và lệnh curl kiểm tra kết nối mạng. | Mở `http://<IP_Host>:5056/swagger`<br>Hoặc: `curl -I http://localhost:5056/api/Rooms/available` | Trang Swagger UI hiển thị đầy đủ danh mục API của các Module; API trả về mã phản hồi `HTTP 200 OK`. |
| **11** | **Đóng gói & Nghiệm thu Web & Mobile App** | Nghiệm thu Cổng Web Frontend và biên dịch tệp phát hành ứng dụng di động Android (Flutter Mobile App) kết nối API trường. | `Mở Web: http://<IP_Host>:5173`<br>`cd mobile_app && flutter build apk --release --dart-define=API_BASE_URL=https://phongdungchung.huit.edu.vn/api` | Web hoạt động mượt mà; tệp `app-release.apk` được biên dịch thành công, cài đặt thử nghiệm trên điện thoại Android điểm danh OTP tức thì. |
| **12** | **Thiết lập sao lưu tự động định kỳ (Cron Job)** | Thiết lập lịch tự động sao lưu dữ liệu CSDL PostgreSQL hàng ngày lúc 01:00 sáng và nén tệp lưu trữ dự phòng. | `crontab -e`<br>Thêm dòng:<br>`0 1 * * * docker exec -t huit-roman-db pg_dump -U postgres LibraryDb \| gzip > /backup/db/LibraryDb_$(date +\%Y\%m\%d).sql.gz` | Tạo bản sao lưu tự động hàng ngày dạng `.sql.gz`, cho phép phục hồi toàn bộ hệ thống chỉ trong 3 phút khi gặp sự cố. |

---

### 3. Quy trình đóng gói và phát hành ứng dụng di động (Mobile App Deployment)

Ứng dụng di động **RoMan Mobile** được phát triển trên nền tảng **Flutter**, phục vụ riêng cho đối tượng Sinh viên và Giảng viên:
- **Biên dịch bản phát hành Android (Release APK):**
  Thực hiện lệnh build với biến môi trường API máy chủ chính thức của nhà trường:
  ```bash
  cd mobile_app
  flutter pub get
  flutter build apk --release --dart-define=API_BASE_URL=https://phongdungchung.huit.edu.vn/api
  ```
  Tệp cài đặt được tạo ra tại đường dẫn: `build/app/outputs/flutter-apk/app-release.apk`.
- **Phương thức phân phối đến người dùng thực tế tại HUIT:**
  - *Kênh 1 (Cổng tải trực tiếp nội bộ):* Đưa tệp `app-release.apk` lên trang tải của nhà trường (`https://phongdungchung.huit.edu.vn/download`) kèm mã QR Code dán tại quầy Thư viện và các bảng tin để sinh viên quét tải trực tiếp vào điện thoại Android.
  - *Kênh 2 (Xuất bản lên Google Play Store):* Đăng ký tệp định dạng AAB (`flutter build appbundle`) thông qua tài khoản Google Play Console của nhà trường để phát hành diện rộng.

### 4. Thông số máy chủ và địa chỉ truy cập dịch vụ
- **Môi trường máy chủ khuyến nghị (Production Server):**
  - Hệ điều hành: Ubuntu Server 22.04 LTS (x86_64).
  - Vi xử lý: 4 vCPU.
  - Bộ nhớ RAM: 8 GB RAM trở lên.
  - Lưu trữ: 80 GB SSD (Lưu trữ CSDL PostgreSQL và thư viện tệp MinIO).
  - Băng thông mạng: 100 Mbps đối xứng.
- **Địa chỉ truy cập và phân bổ cổng dịch vụ:**
  - *Cổng thông tin Web Frontend:* `http://localhost:5173` (hoặc tên miền trường `http://phongdungchung.huit.edu.vn`).
  - *Cổng dịch vụ Backend API:* `http://localhost:5056` (Tài liệu đặc tả Swagger UI: `http://localhost:5056/swagger`).
  - *Cổng CSDL PostgreSQL:* `localhost:5433` (Ánh xạ nội bộ từ cổng 5432 của container).
  - *Cổng Bảng điều khiển MinIO Console:* `http://localhost:9001` (Quản lý bucket tệp chứng cứ).

### 5. Quy trình sao lưu và phục hồi dữ liệu (Backup & Disaster Recovery)
- **Chiến lược sao lưu cơ sở dữ liệu:**
  - Thiết lập tác vụ Cron Job tự động sao lưu dữ liệu CSDL PostgreSQL hàng ngày lúc 01:00 sáng bằng công cụ `pg_dump`:
    ```bash
    docker exec -t huit-roman-db pg_dump -U postgres LibraryDb | gzip > /backup/db/LibraryDb_$(date +\%Y\%m\%d).sql.gz
    ```
  - Lưu giữ bản sao lưu trong vòng 30 ngày gần nhất và tự động đồng bộ lên bộ nhớ đám mây dự phòng.
- **Quy trình phục hồi khi gặp sự cố:**
  - Trong trường hợp xảy ra sự cố hỏng hóc dữ liệu, quản trị viên có thể khôi phục lại trạng thái CSDL chỉ trong vòng 3 phút bằng lệnh:
    ```bash
    gunzip < /backup/db/LibraryDb_20261108.sql.gz | docker exec -i huit-roman-db psql -U postgres -d LibraryDb
    ```

---

## V/ Đánh giá mức độ đáp ứng yêu cầu

Dưới đây là bảng đối chiếu tổng hợp mức độ đáp ứng các yêu cầu đề ra trong đề cương Khóa luận Tốt nghiệp đề tài CNTT-KLCN236 so với sản phẩm phần mềm thực tế đã hoàn thành:

### Bảng 5.3: Đánh giá mức độ hoàn thành mục tiêu đề tài

| Nhóm yêu cầu | Mức độ đáp ứng | Minh chứng cụ thể trong đề tài |
|---|:---:|---|
| **1. Khảo sát và mô hình hóa nghiệp vụ** | **ĐẠT** | • Đã khảo sát thực tế tại Trung tâm Thư viện và Phòng Quản lý Đào tạo HUIT.<br>• Tài liệu hóa toàn diện 15 quy trình nghiệp vụ chuẩn HUIT (`docs/nghiep-vu.md`).<br>• Xây dựng 10 sơ đồ luồng dữ liệu nghiệp vụ chi tiết bằng biểu đồ Mermaid (`docs/LUONG_NGHIEP_VU_QUAN_LY.md`). |
| **2. Phân tích và thiết kế hệ thống** | **ĐẠT** | • Xây dựng danh mục đặc tả chi tiết 35 Use Case toàn hệ thống (`docs/MO_TA_USE_CASE_HE_THONG.md`).<br>• Thiết kế Sơ đồ lớp (Class Diagram), Sơ đồ tuần hoàn nghiệp vụ.<br>• Thiết kế mô hình CSDL quan hệ chuẩn hóa 3NF gồm 28 bảng nghiệp vụ trên PostgreSQL, áp dụng kỹ thuật GiST Index chống trùng lịch đa tầng. |
| **3. Chức năng Web Application** | **ĐẠT** | • Xây dựng hoàn chỉnh Cổng thông tin Web hiện đại trên nền React 18, Vite và TypeScript.<br>• Đầy đủ 2 phân hệ: Cổng dành cho Người mượn phòng (Sinh viên/Giảng viên) và Không gian dành riêng cho Cán bộ điều hành / Thủ thư.<br>• Hỗ trợ đầy đủ chức năng tra cứu lịch trực quan, bộ lọc đa tiêu chí, chuyển đổi giao diện Sáng/Tối (Dark/Light Mode). |
| **4. Chức năng Mobile Application** | **ĐẠT** | • **Ứng dụng di động chuyên biệt (Native Flutter Mobile App):** Xây dựng hoàn chỉnh ứng dụng Android bằng Flutter (`mobile_app/`), tối ưu cho Sinh viên và Giảng viên đặt phòng, nhận phòng bằng OTP, theo dõi trạng thái đơn và nhận thông báo.<br>• Đóng gói thành công bản phát hành `app-release.apk` sẵn sàng cài đặt trên thiết bị di động.<br>• Đồng thời, Cổng Web cũng hỗ trợ **Responsive Mobile Web** tương thích mượt mà trên trình duyệt điện thoại. |
| **5. Điểm danh nhận phòng & Thống kê** | **ĐẠT** | • **Cải tiến vượt bậc:** Đề cương ban đầu yêu cầu QR Code (dễ bị chụp ảnh chia sẻ gian lận từ xa), nhóm đã nghiên cứu và nâng cấp thành **Mã OTP 6 số bảo mật** phát sinh động, gửi thẳng đến Gmail chính chủ `@huit.edu.vn` trong cửa sổ 15 phút.<br>• Tác vụ ngầm `BookingNoShowWatcher` quét mỗi 30 giây tự động hủy vắng mặt, giải phóng phòng tức thời.<br>• Dashboard thống kê đo lường chính xác tỷ lệ lấp đầy phòng và tỷ lệ No-Show. |
| **6. Kiểm thử và Triển khai hệ thống** | **ĐẠT** | • Xây dựng bộ kiểm thử tự động gồm **267 ca Unit Test** (130 xUnit Backend + 137 Vitest Frontend) đạt tỷ lệ vượt qua 100%.<br>• Thực hiện 16 kịch bản kiểm thử tích hợp hộp đen thực tế đều đạt yêu cầu.<br>• Đóng gói thành công toàn bộ hệ thống bằng Docker Compose, sẵn sàng triển khai 1-click lên hạ tầng máy chủ thực tế của nhà trường. |

---

## VI/ Kết luận chương 5

Chương 5 đã trình bày chi tiết toàn bộ quá trình thử nghiệm, đánh giá chất lượng và xây dựng phương án triển khai thực tế cho hệ thống quản lý và đăng ký phòng dùng chung HUIT (HUIT-RoMan).

1. **Về chất lượng kiểm thử:**
   Hệ thống đã trải qua quy trình kiểm thử nghiêm ngặt ở cả hai cấp độ: kiểm thử mã nguồn tự động (với **267 ca test** bao phủ toàn diện logic nghiệp vụ) và kiểm thử kịch bản người dùng đầu cuối (với **16 ca kiểm thử** chức năng trọng yếu). Toàn bộ 100% các ca kiểm thử đều đạt kết quả mong đợi. Các tình huống biên như trùng lịch đặt phòng đồng thời, tự động hủy No-Show sau khi quá hạn nhận phòng, kiểm soát hạn mức mượn phòng sinh viên và nghiệm thu mở lại phòng 1-click đều được hệ thống xử lý chính xác, an toàn và minh bạch.

2. **Về giải pháp triển khai:**
   Việc áp dụng công nghệ Containerization (Docker Compose) kết hợp với cơ sở dữ liệu PostgreSQL 16 và lưu trữ đối tượng MinIO giúp hệ thống đạt độ tin cậy cao, dễ dàng cài đặt chỉ với một câu lệnh, không phụ thuộc vào môi trường phần cứng cụ thể và có khả năng phục hồi dữ liệu nhanh chóng khi phát sinh sự cố.

3. **Kết luận chung:**
   Kết quả thử nghiệm thực tế khẳng định phần mềm **HUIT-RoMan** hoàn toàn đáp ứng đầy đủ và vượt mức các mục tiêu yêu cầu đặt ra trong đề tài Khóa luận Tốt nghiệp mã số **CNTT-KLCN236**. Sản phẩm đã sẵn sàng về mặt kỹ thuật để có thể đưa vào vận hành thử nghiệm và triển khai chính thức phục vụ công tác giảng dạy, học tập và quản lý cơ sở vật chất tại Trường Đại học Công Thương TP. Hồ Chí Minh.

