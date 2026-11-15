# TÀI LIỆU MÔ TẢ VÀ ĐẶC TẢ USE CASE HỆ THỐNG
## HỆ THỐNG QUẢN LÝ VÀ ĐĂNG KÝ PHÒNG DÙNG CHUNG HUIT (HUIT-RoMan)
### (Phiên bản tinh gọn: Tác nhân Học sinh / Giảng viên & Thủ thư trực ca)

> **Mã đề tài:** CNTT-KLCN236  
> **Đơn vị chủ quản:** Trường Đại học Công Thương TP. Hồ Chí Minh (HUIT)  
> **Hai tác nhân trọng tâm:**  
> 1. **👨‍🎓 Học sinh / Giảng viên (HS/GV):** Người dùng có nhu cầu tìm kiếm, đăng ký mượn, sử dụng phòng và phản hồi chất lượng.  
> 2. **🧑‍💼 Thủ thư trực ca (Librarian / Staff):** Cán bộ trực tiếp vận hành cơ sở vật chất, xét duyệt đơn, điểm danh, nghiệm thu bàn giao phòng, nhắc nhở nội quy và xử lý sự cố/vi phạm.  
> **Quy chuẩn mẫu bảng:** Chuẩn hóa 7 mục theo cấu trúc báo cáo Khóa luận Tốt nghiệp: *Tên UC, Actor, Mục tiêu, Tiền điều kiện, Kết quả mong đợi, Luồng chính, Luồng thay thế*.

---

## 1. SƠ ĐỒ TỔNG THỂ USE CASE (HS/GV & THỦ THƯ)

```mermaid
flowchart LR
    subgraph ActorsLeft["NGƯỜI DÙNG"]
        User["👨‍🎓 Học sinh / Giảng viên\n(HS / GV)"]
    end

    subgraph CoreSystem["HỆ THỐNG QUẢN LÝ VÀ ĐĂNG KÝ PHÒNG HUIT-RoMan"]
        subgraph Group1["1. Tra cứu & Đăng ký mượn"]
            UC01(["UC01: Tra cứu lịch & Tìm phòng trống"])
            UC02(["UC02: Đăng ký mượn phòng"])
            UC03(["UC03: Theo dõi trạng thái & Hủy đơn"])
            UC04(["UC04: Gia hạn thời gian sử dụng phòng"])
        end

        subgraph Group2["2. Phê duyệt & Điều phối"]
            UC05(["UC05: Xét duyệt / Từ chối đơn đặt phòng"])
            UC06(["UC06: Hủy duyệt & Thu hồi phòng đã cấp"])
        end

        subgraph Group3["3. Điểm danh & Bàn giao phòng"]
            UC07(["UC07: Điểm danh nhận phòng bằng OTP"])
            UC08(["UC08: Thủ thư điểm danh nhận phòng hộ"])
            UC09(["UC09: Trả phòng & Đánh giá dịch vụ"])
            UC10(["UC10: Khảo sát bàn giao hiện trạng 3 tiêu chí"])
        end

        subgraph Group4["4. Giám sát trật tự, Sự cố & Kỷ luật"]
            UC11(["UC11: Giám sát trật tự Rule of 3"])
            UC12(["UC12: Báo cáo sự cố cơ sở vật chất"])
            UC13(["UC13: Nghiệm thu sự cố & Mở phòng 1-click"])
            UC14(["UC14: Lập biên bản vi phạm & Cấm mượn"])
        end

        subgraph Group5["5. Vận hành ca trực & Hỗ trợ"]
            UC15(["UC15: Quản lý thiết bị phòng học"])
            UC16(["UC16: Điểm danh ca & Ký sổ trực nhật ký"])
            UC17(["UC17: Chat hỗ trợ trực tuyến"])
        end
    end

    subgraph ActorsRight["CÁN BỘ QUẢN LÝ"]
        Staff["🧑‍💼 Thủ thư trực ca\n(Librarian / Staff)"]
    end

    %% Tương tác của Học sinh / Giảng viên
    User --> UC01
    User --> UC02
    User --> UC03
    User --> UC04
    User --> UC07
    User --> UC09
    User --> UC12
    User --> UC17

    %% Tương tác của Thủ thư
    Staff --> UC05
    Staff --> UC06
    Staff --> UC08
    Staff --> UC10
    Staff --> UC11
    Staff --> UC13
    Staff --> UC14
    Staff --> UC15
    Staff --> UC16
    Staff --> UC17
```

---

## 2. BẢNG PHÂN CÔNG CHỨC NĂNG GIỮA HS/GV VÀ THỦ THƯ

| Nhóm nghiệp vụ | Mã UC | Tên Use Case | Học sinh / Giảng viên (HS/GV) | Thủ thư trực ca |
|---|:---:|---|:---:|:---:|
| **1. Tra cứu & Đặt phòng** | **UC01** | Tra cứu lịch & Tìm phòng trống | ✔ Tra cứu trực tuyến | — |
| | **UC02** | Đăng ký mượn phòng học | ✔ Gửi yêu cầu đặt | — |
| | **UC03** | Theo dõi trạng thái & Hủy đơn | ✔ Xem trạng thái, hủy đơn trước giờ | — |
| | **UC04** | Gia hạn thời gian sử dụng phòng | ✔ Yêu cầu gia hạn thêm | — |
| **2. Phê duyệt đơn** | **UC05** | Xét duyệt / Từ chối đơn đặt phòng | — | ✔ Kiểm tra & Phê duyệt |
| | **UC06** | Hủy duyệt & Thu hồi phòng đã cấp | — | ✔ Thu hồi khi có sự cố khẩn |
| **3. Điểm danh & Trả phòng**| **UC07** | Điểm danh nhận phòng bằng mã OTP | ✔ Nhập OTP 6 số qua email | — |
| | **UC08** | Thủ thư điểm danh nhận phòng hộ | — | ✔ Check-in hộ khi có sự cố |
| | **UC09** | Trả phòng & Đánh giá dịch vụ | ✔ Dọn phòng, chấm sao | — |
| | **UC10** | Khảo sát bàn giao hiện trạng 3 tiêu chí | — | ✔ Nghiệm thu CSVC, vệ sinh |
| **4. Kiểm soát & Kỷ luật** | **UC11** | Giám sát trật tự & Nhắc nhở Rule of 3 | Tiếp nhận nhắc nhở | ✔ Ghi nhận 3 cấp độ |
| | **UC12** | Báo cáo sự cố cơ sở vật chất | ✔ Gửi phản ánh hư hỏng | Tiếp nhận sự cố |
| | **UC13** | Nghiệm thu sự cố & Mở phòng 1-click | — | ✔ 1-Click mở lại phòng |
| | **UC14** | Lập biên bản vi phạm & Cấm mượn | Tiếp nhận biên bản | ✔ Lập biên bản, upload ảnh |
| **5. Vận hành & Hỗ trợ** | **UC15** | Quản lý kho & Thiết bị phòng | — | ✔ Phân bổ / Thu hồi thiết bị |
| | **UC16** | Điểm danh ca & Ký sổ trực nhật ký | — | ✔ Chốt ca, bàn giao sổ trực |
| | **UC17** | Chat hỗ trợ trực tuyến thời gian thực | ✔ Gửi tin nhắn hỏi đáp | ✔ Trả lời hỗ trợ người mượn |

---

## 3. ĐẶC TẢ CHI TIẾT CÁC USE CASE CHÍNH THEO MẪU BÁO CÁO

---

### PHẦN I: CÁC USE CASE DÀNH CHO HỌC SINH / GIẢNG VIÊN (HS/GV)

#### Bảng 1: UC02 — Đăng ký mượn phòng học

| Tên trường | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | **Đăng ký mượn phòng học** |
| **Actor** | Học sinh / Giảng viên (HS/GV) |
| **Mục tiêu** | Đăng ký sử dụng phòng học theo khung giờ hoặc theo bộ 16 tiết học chuẩn HUIT |
| **Tiền điều kiện** | • Người dùng đã đăng nhập hệ thống bằng tài khoản trường HUIT.<br>• Tài khoản không có lệnh cấm mượn phòng đang có hiệu lực.<br>• Phòng chọn đăng ký đang ở trạng thái Trống (`Available`). |
| **Kết quả mong đợi** | Đơn được gửi thành công ở trạng thái Chờ duyệt (`Pending`), phòng được giữ chỗ tạm thời và gửi email thông báo |
| **Luồng chính** | 1. Người dùng chọn chức năng "Đặt phòng".<br>2. Chọn ngày, hình thức đặt (Theo tiết HUIT hoặc Theo khung giờ tự do).<br>3. Chọn phòng học phù hợp với quy mô nhóm.<br>4. Nhập thông tin: Tên hoạt động, mục đích, số lượng người tham gia và số điện thoại.<br>5. Bấm nút "Gửi yêu cầu đặt phòng".<br>6. Hệ thống kiểm tra điều kiện quyền hạn và chống trùng lịch.<br>7. Hệ thống lưu đơn vào cơ sở dữ liệu và hiển thị mã đơn mượn.<br>8. Hệ thống gửi email xác nhận đã nhận đơn đến người dùng. |
| **Luồng thay thế** | **6a.** Tài khoản đang bị kỷ luật cấm mượn phòng $\rightarrow$ Hệ thống chặn gửi đơn, hiển thị lý do và thời hạn cấm.<br>**6b.** Khung giờ đăng ký vừa bị người khác đặt trước $\rightarrow$ Hệ thống báo trùng lịch, gợi ý chọn phòng hoặc giờ khác. |

---

#### Bảng 2: UC04 — Gia hạn thời gian sử dụng phòng

| Tên trường | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | **Gia hạn thời gian sử dụng phòng** |
| **Actor** | Học sinh / Giảng viên (HS/GV) |
| **Mục tiêu** | Kéo dài thêm thời gian sử dụng đối với phòng đang mượn khi có nhu cầu học tập thêm |
| **Tiền điều kiện** | • Người dùng đã đăng nhập và là người đứng tên đơn đặt phòng.<br>• Phòng gia hạn phải đang được sử dụng thực tế và đã Check-in nhận phòng.<br>• Khung thời gian xin gia hạn sau đó chưa có người đặt.<br>• Thời gian gia hạn phải trong ngày và sau phiên mượn vừa rồi (Tối đa gia hạn thêm 1 giờ). |
| **Kết quả mong đợi** | Phòng được gia hạn thành công (ví dụ đặt phòng từ 10:00 - 11:00, gia hạn thêm đến 12:00 thành công), cập nhật lại lịch phòng sử dụng |
| **Luồng chính** | 1. Hệ thống hiển thị lịch sử / phiên sử dụng phòng hiện tại.<br>2. Chọn phòng hiện tại đang sử dụng.<br>3. Bấm nút "Gia hạn sử dụng".<br>4. Chọn thời gian muốn gia hạn thêm.<br>5. Hệ thống kiểm tra trạng thái phòng.<br>6. Hệ thống kiểm tra điều kiện gia hạn phòng (không trùng lịch đơn kế tiếp, không quá giờ đóng cửa thư viện).<br>7. Người dùng xác nhận thông tin gia hạn.<br>8. Hệ thống gia hạn phòng và hiển thị trên trang lịch phòng sử dụng.<br>9. Hệ thống thông báo gia hạn phòng thành công. |
| **Luồng thay thế** | **4a.** Thời gian gia hạn phòng trùng hoặc dính với đơn đặt phòng của người khác $\rightarrow$ Hệ thống yêu cầu chọn thời gian khác hoặc từ chối gia hạn.<br>**4b.** Phòng chuẩn bị vào lịch bảo trì $\rightarrow$ Không cho gia hạn.<br>**4c.** Quá giờ phục vụ trong ngày của Thư viện $\rightarrow$ Hệ thống thông báo hết giờ phục vụ, yêu cầu bàn giao phòng đúng hạn.<br>**5a.** Thời gian không hợp lệ $\rightarrow$ Yêu cầu người dùng chọn lại. |

---

#### Bảng 3: UC07 — Điểm danh nhận phòng bằng mã OTP

| Tên trường | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | **Điểm danh nhận phòng bằng mã OTP** |
| **Actor** | Học sinh / Giảng viên (HS/GV) |
| **Mục tiêu** | Xác thực người mượn có mặt đúng giờ thông qua mã OTP bảo mật 6 số gửi qua Gmail trường HUIT |
| **Tiền điều kiện** | • Đơn đặt phòng đang ở trạng thái `Đã duyệt`.<br>• Thời điểm hiện tại nằm trong cửa sổ mở nhận phòng (15 phút trước giờ bắt đầu đến đúng giờ bắt đầu: `[T - 15 phút, T]`). |
| **Kết quả mong đợi** | Phiên sử dụng chuyển sang trạng thái "Đang sử dụng" (`InUse`), phòng học đổi sang màu xanh dương trên sơ đồ lịch và bắt đầu tính giờ |
| **Luồng chính** | 1. Người dùng có mặt tại phòng học trong khung giờ nhận phòng.<br>2. Kiểm tra email trường nhận mã xác thực OTP 6 chữ số.<br>3. Nhấn nút "Nhận phòng" trên giao diện Đơn của tôi.<br>4. Nhập mã OTP 6 số và số lượng người thực tế có mặt.<br>5. Hệ thống kiểm tra mã OTP hợp lệ và còn thời hạn.<br>6. Hệ thống cập nhật: `CheckedInAt = Giờ thực tế`, chuyển phiên sử dụng sang `InUse`.<br>7. Hệ thống chuyển trạng thái phòng học sang `InUse`.<br>8. Thông báo điểm danh nhận phòng thành công. |
| **Luồng thay thế** | **1a.** Người dùng đến trước giờ quá 15 phút $\rightarrow$ Nút nhận phòng khóa, thông báo *"Chưa đến giờ nhận phòng"*.<br>**5a.** Nhập sai mã OTP $\rightarrow$ Hệ thống thông báo sai mã và hiển thị số lần thử còn lại (tối đa 5 lần).<br>**Ghi chú tự động:** Nếu quá giờ bắt đầu `T` mà người dùng không điểm danh, hệ thống tự động hủy đơn do vắng mặt (No-Show). |

---

### PHẦN II: CÁC USE CASE DÀNH CHO THỦ THƯ TRỰC CA

#### Bảng 4: UC05 — Xét duyệt / Từ chối đơn đặt phòng

| Tên trường | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | **Xét duyệt / Từ chối đơn đặt phòng** |
| **Actor** | Thủ thư trực ca / Cán bộ quản lý phòng |
| **Mục tiêu** | Kiểm tra và phê duyệt hoặc từ chối các yêu cầu đặt phòng của học sinh, giảng viên theo đúng quy chế |
| **Tiền điều kiện** | • Thủ thư đã đăng nhập vào hệ thống phân hệ quản lý.<br>• Đơn mượn đang ở hàng đợi Chờ duyệt (`Pending`). |
| **Kết quả mong đợi** | Đơn được chuyển trạng thái tương ứng (`Đã duyệt`, `Duyệt một phần`, `Từ chối`), tạo phiên nhận phòng và gửi email thông báo cho người đặt |
| **Luồng chính** | 1. Thủ thư mở danh mục "Duyệt đặt phòng".<br>2. Xem danh sách đơn đang chờ duyệt theo thứ tự gửi sớm nhất.<br>3. Bấm xem chi tiết đơn: Thông tin người mượn, mục đích, quy mô và danh sách phòng.<br>4. Hệ thống tự động kiểm tra tình trạng phòng và kiểm tra trùng lịch.<br>5. Thủ thư chọn thao tác duyệt đơn.<br>6. Hệ thống hiển thị hộp thoại xác nhận danh sách phòng duyệt.<br>7. Thủ thư bấm xác nhận phê duyệt.<br>8. Hệ thống cập nhật trạng thái đơn thành "Đã duyệt", tạo mã nhận phòng và phiên sử dụng phòng.<br>9. Hệ thống lưu lịch sử duyệt vào `ApprovalHistories`.<br>10. Hệ thống gửi email thông báo kèm mã nhận phòng đến người mượn. |
| **Luồng thay thế** | **4a.** Phòng bị trùng lịch với đơn khác $\rightarrow$ Cảnh báo trùng lịch, thủ thư từ chối phòng trùng.<br>**5a.** Mục đích mượn không phù hợp $\rightarrow$ Thủ thư chọn "Từ chối toàn bộ", nhập lý do từ chối (bắt buộc) $\rightarrow$ Đơn chuyển sang "Từ chối", giải phóng lịch và gửi email cho người đặt.<br>**5b.** Đơn mượn nhiều phòng nhưng chỉ một số phòng hợp lệ $\rightarrow$ Thủ thư duyệt phòng đủ điều kiện và từ chối các phòng còn lại kèm lý do (Duyệt một phần). |

---

#### Bảng 5: UC06 — Hủy duyệt & Thu hồi phòng đã cấp

| Tên trường | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | **Hủy duyệt & Thu hồi phòng đã cấp (Thu hồi duyệt)** |
| **Actor** | Thủ thư trực ca / Cán bộ quản lý phòng |
| **Mục tiêu** | Thu hồi quyết định phê duyệt trước khi người mượn nhận phòng khi có sự cố khẩn cấp (hỏng đột xuất, trưng dụng sự kiện trường) |
| **Tiền điều kiện** | Đơn đang ở trạng thái `Đã duyệt` hoặc `Duyệt một phần` và **chưa thực hiện nhận phòng** (`CheckedInAt == null`) |
| **Kết quả mong đợi** | Đơn chuyển sang trạng thái `Đã hủy`, phiên chờ bị giải phóng, phòng học mở trống trở lại và gửi email giải trình lý do đến người mượn |
| **Luồng chính** | 1. Thủ thư vào danh sách đơn mượn phòng đã duyệt.<br>2. Tìm và chọn đơn cần thu hồi.<br>3. Bấm nút chức năng ba chấm (`...`) và chọn "Hủy duyệt toàn bộ".<br>4. Hệ thống hiển thị hộp thoại xác nhận thu hồi kèm thông tin các phòng bị ảnh hưởng.<br>5. Thủ thư chọn lý do hủy duyệt từ danh mục chuẩn (phòng hỏng đột xuất, trưng dụng sự kiện trường...) hoặc nhập lý do giải trình.<br>6. Thủ thư nhấn "Xác nhận hủy duyệt".<br>7. Hệ thống chuyển trạng thái đơn và các phòng sang "Đã hủy".<br>8. Hệ thống hủy phiên sử dụng đang chờ, giải phóng lịch phòng ngay lập tức.<br>9. Ghi nhận log kiểm toán vào lịch sử duyệt (`Decision = CANCELLED`).<br>10. Gửi email khẩn cấp giải thích lý do đến người mượn. |
| **Luồng thay thế** | **3a.** Người mượn đã check-in nhận phòng $\rightarrow$ Hệ thống chặn thao tác, thông báo đơn đã nhận phòng, yêu cầu chuyển sang thủ tục kết thúc phiên sử dụng.<br>**5a.** Chưa nhập lý do hủy duyệt $\rightarrow$ Hệ thống yêu cầu bắt buộc bổ sung lý do trước khi xác nhận. |

---

#### Bảng 6: UC10 — Khảo sát bàn giao hiện trạng phòng 3 tiêu chí

| Tên trường | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | **Khảo sát bàn giao hiện trạng phòng 3 tiêu chí (Trả phòng)** |
| **Actor** | Thủ thư trực ca |
| **Mục tiêu** | Kiểm tra và nghiệm thu phòng sau khi người mượn hoàn tất sử dụng dựa trên 3 tiêu chí quy chuẩn của nhà trường |
| **Tiền điều kiện** | Phiên sử dụng phòng đang ở trạng thái Đang sử dụng (`InUse`) |
| **Kết quả mong đợi** | Phiên chuyển sang trạng thái "Hoàn tất" (`Completed`), lưu kết quả khảo sát và giải phóng phòng về trạng thái "Trống" (`Available`) |
| **Luồng chính** | 1. Người mượn đến quầy trực bàn giao lại phòng.<br>2. Thủ thư mở tab "Phiên sử dụng", bấm nút `...` và chọn "Khảo sát bàn giao & Trả phòng".<br>3. Hệ thống hiển thị biểu mẫu khảo sát 3 tiêu chí chuẩn HUIT:<br>&nbsp;&nbsp;&nbsp;&nbsp;• **Tiêu chí 1: Cơ sở vật chất & Thiết bị** (Đạt / Không đạt).<br>&nbsp;&nbsp;&nbsp;&nbsp;• **Tiêu chí 2: Vệ sinh & Môi trường phòng** (Đạt / Không đạt).<br>&nbsp;&nbsp;&nbsp;&nbsp;• **Tiêu chí 3: Trật tự & Bàn giao đúng giờ** (Đạt / Không đạt).<br>4. Thủ thư kiểm tra thực tế và tích chọn kết quả đánh giá từng tiêu chí.<br>5. Thủ thư nhấn "Xác nhận hoàn tất trả phòng".<br>6. Hệ thống cập nhật: `CheckedOutAt = Giờ thực tế`, chuyển phiên sang `Completed`.<br>7. Hệ thống chuyển phòng học về trạng thái "Trống" (`Available`).<br>8. Lưu kết quả bàn giao vào CSDL và gửi thông báo cảm ơn đến người mượn. |
| **Luồng thay thế** | **4a.** Tiêu chí 1 Không đạt (thiết bị hư hỏng, mất remote) $\rightarrow$ Thủ thư tích chọn tự động tạo báo cáo sự cố kỹ thuật $\rightarrow$ Hệ thống chuyển phòng sang trạng thái Bảo trì (`Maintenance`).<br>**4b.** Người mượn xả rác bừa bãi hoặc làm hư hại tài sản $\rightarrow$ Thủ thư chọn chuyển tiếp hồ sơ sang Lập biên bản vi phạm kỷ luật (`UC14`). |

---

#### Bảng 7: UC11 — Giám sát trật tự & Nhắc nhở nội quy (Rule of 3)

| Tên trường | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | **Giám sát trật tự & Nhắc nhở nội quy 3 cấp độ (Rule of 3)** |
| **Actor** | Thủ thư trực ca |
| **Mục tiêu** | Giám sát trật tự phòng học và thực hiện nhắc nhở theo quy tắc 3 bước leo thang tự động khi người mượn vi phạm nội quy |
| **Tiền điều kiện** | Phiên sử dụng phòng đang ở trạng thái Đang sử dụng (`InUse`) |
| **Kết quả mong đợi** | Lịch sử nhắc nhở được lưu lại; nếu vi phạm đến lần 3, hệ thống tự động cưỡng chế kết thúc phiên và chuyển hồ sơ kỷ luật |
| **Luồng chính** | 1. Thủ thư phát hiện người dùng trong phòng gây mất trật tự hoặc vi phạm nội quy thư viện.<br>2. Mở tab "Phiên sử dụng", bấm nút `...` tại phòng vi phạm $\rightarrow$ chọn "Nhắc nhở nội quy".<br>3. **Lần 1 (Nhắc nhở hòa nhã):** Chọn lỗi vi phạm (gây ồn, ăn uống...) và bấm gửi $\rightarrow$ Hệ thống gửi thông báo nhắc nhở hòa nhã và ghi log lần 1.<br>4. **Lần 2 (Cảnh cáo nghiêm khắc):** Nếu tiếp tục tái phạm trong cùng phiên, thủ thư thao tác nhắc nhở lần 2 $\rightarrow$ Hệ thống gửi thông báo cảnh cáo màu vàng đến tất cả thành viên trong phòng.<br>5. **Lần 3 (Cưỡng chế thu hồi & Kỷ luật):** Nếu tiếp tục tái phạm lần 3, thủ thư bấm xác nhận vi phạm lần 3 $\rightarrow$ Hệ thống lập tức thu hồi phòng, chấm dứt phiên sử dụng, tự động chuyển hồ sơ sang Lập biên bản vi phạm (`UC14`) và yêu cầu nhóm rời phòng ngay lập tức. |
| **Luồng thay thế** | **3a.** Nhóm sinh viên tiếp thu và giữ trật tự tốt sau khi nhắc nhở $\rightarrow$ Phiên mượn phòng tiếp tục diễn ra bình thường cho đến khi hết giờ. |

---

#### Bảng 8: UC13 — Tiếp nhận sự cố & Nghiệm thu mở lại phòng 1-click

| Tên trường | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | **Tiếp nhận sự cố & Nghiệm thu mở lại phòng 1-click** |
| **Actor** | Thủ thư trực ca / Cán bộ quản lý phòng |
| **Mục tiêu** | Tiếp nhận báo cáo sự cố cơ sở vật chất từ người dùng, điều phối sửa chữa và tự động mở lại phòng học hoạt động chỉ bằng 1 cú nhấp chuột |
| **Tiền điều kiện** | Sự cố thiết bị phòng học đã được ghi nhận trên hệ thống ở trạng thái Chờ xử lý (`Reported`) hoặc Đang sửa chữa (`In_Progress`) |
| **Kết quả mong đợi** | Sự cố chuyển sang trạng thái "Đã khắc phục" (`Resolved`), phòng học tự động chuyển từ "Bảo trì" (`Maintenance`) sang "Sẵn sàng" (`Available`) |
| **Luồng chính** | 1. Thủ thư mở tab "Báo cáo sự cố & Lịch sử bảo trì".<br>2. Xem danh sách sự cố theo mức độ nghiêm trọng.<br>3. Chọn sự cố cần xử lý, bấm nút `...` và chọn "Tiếp nhận & Chuyển kỹ thuật".<br>4. Nhập người sửa chữa, phương án xử lý và hẹn ngày xong. Sự cố chuyển sang "Đang sửa chữa", phòng chuyển sang "Bảo trì".<br>5. Đội kỹ thuật khắc phục xong thiết bị tại phòng học.<br>6. Thủ thư kiểm tra thực tế, bật thử thiết bị (máy chiếu, điều hòa).<br>7. Bấm nút `...` tại dòng sự cố và chọn "Nghiệm thu & Mở lại phòng" (Thao tác 1-Click).<br>8. Nhập chi phí bảo trì (nếu có) và mô tả giải pháp đã thực hiện trong hộp thoại nghiệm thu.<br>9. Nhấn "Xác nhận nghiệm thu & Mở phòng".<br>10. Hệ thống cập nhật sự cố thành "Đã khắc phục" (`Resolved`), tự động đổi phòng từ `Maintenance` về `Available` và lưu nhật ký bảo trì. |
| **Luồng thay thế** | **3a.** Sự cố khẩn cấp (chập điện, vỡ kính) $\rightarrow$ Hệ thống tự động khóa phòng bảo trì khẩn cấp ngay khi báo cáo được gửi lên.<br>**6a.** Thiết bị kiểm tra chưa đạt yêu cầu $\rightarrow$ Thủ thư từ chối nghiệm thu, yêu cầu tiếp tục khắc phục. |

---

#### Bảng 9: UC14 — Lập biên bản vi phạm & Áp dụng chế tài cấm mượn

| Tên trường | Nội dung đặc tả |
|:---|:---|
| **Tên UC** | **Lập biên bản vi phạm & Áp dụng chế tài mượn phòng** |
| **Actor** | Thủ thư trực ca / Cán bộ quản lý phòng |
| **Mục tiêu** | Ghi nhận hành vi vi phạm nội quy (làm hư hỏng trang thiết bị, gây mất trật tự nghiêm trọng), tải tệp chứng cứ và áp dụng chế tài cấm mượn phòng |
| **Tiền điều kiện** | Đã xác định được người vi phạm (MSSV/MSGV) và hành vi vi phạm cụ thể |
| **Kết quả mong đợi** | Biên bản được lưu vào CSDL, tài liệu/ảnh chứng cứ được lưu trữ trên MinIO Storage, lệnh cấm mượn phòng được kích hoạt và khóa tính năng đặt phòng |
| **Luồng chính** | 1. Thủ thư mở tab "Xử lý vi phạm & Chế tài mượn".<br>2. Nhấn nút "+ Lập biên bản vi phạm".<br>3. Nhập mã số người vi phạm (MSSV/MSGV), hệ thống tự tra cứu họ tên, lớp, khoa.<br>4. Chọn phòng học, thời điểm xảy ra sự việc và loại vi phạm (hư hỏng tài sản, mất trật tự, gian lận...).<br>5. Nhập mô tả chi tiết diễn biến sự việc và số tiền bồi thường thiệt hại (nếu có).<br>6. Tải tệp minh chứng đính kèm (ảnh hiện trường hư hại, biên bản giấy quét PDF).<br>7. Thiết lập chế tài: Chọn thời hạn cấm mượn phòng (7 ngày, 14 ngày, 30 ngày, 90 ngày hoặc Vĩnh viễn).<br>8. Nhấn "Lưu biên bản & Thi hành chế tài".<br>9. Hệ thống lưu biên bản, lưu tệp lên MinIO và tạo lệnh cấm trong `UserRestrictions`.<br>10. Hệ thống khóa quyền đặt phòng của người dùng và gửi email thông báo chi tiết biên bản. |
| **Luồng thay thế** | **3a.** Không tìm thấy MSSV/MSGV $\rightarrow$ Hệ thống cảnh báo và yêu cầu kiểm tra lại mã số.<br>**6a.** Tệp tải lên vượt quá dung lượng 10MB $\rightarrow$ Hệ thống từ chối tệp và yêu cầu chọn lại ảnh hoặc PDF hợp lệ.<br>**8a.** Người dùng đang có lệnh cấm chưa hết hạn $\rightarrow$ Hệ thống cho phép cộng dồn thời gian cấm hoặc nâng mức chế tài. |

---

> **Tổng kết:** Bản mô tả Use Case tinh gọn này tập trung trọn vẹn vào 2 đối tượng thực tế nhất của đề tài: **Học sinh / Giảng viên (HS/GV)** và **Thủ thư trực ca**. Bản vẽ Mermaid và 9 bảng đặc tả tương ứng đã được tối ưu hóa ngắn gọn, mạch lạc, rất phù hợp để trình bày trong báo cáo Khóa luận Tốt nghiệp HUIT.
