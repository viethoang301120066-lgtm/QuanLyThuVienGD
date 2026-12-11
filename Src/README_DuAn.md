# PHẦN MỀM QUẢN LÝ THƯ VIỆN — Lập trình .NET (v2.0)

WinForms (C#) · .NET Framework 4.8 · SQL Server · ADO.NET · Kiến trúc 3 lớp chuẩn mực

## 1. Cấu trúc solution

```
QuanLyThuVien/
├── QuanLyThuVien.sln
├── Database/
│   ├── QuanLyThuVien.sql              ← Tạo CSDL an toàn (không DROP)
│   ├── 01_schema.sql                  ← Nguồn lược đồ duy nhất (idempotent v3, EmbeddedResource)
│   ├── 02_seed.sql                    ← Dữ liệu mẫu khởi tạo (PBKDF2-HMAC-SHA256)
│   ├── 03_least_privilege_login.sql   ← Tài khoản SQL quyền tối thiểu khi triển khai LAN
│   └── 99_reset_demo.sql              ← Reset dữ liệu demo (yêu cầu xác nhận tường minh)
├── DTO/                 Đối tượng truyền dữ liệu & ngoại lệ miền (DomainException, DataAccessException)
├── DAL/                 Truy cập dữ liệu (ADO.NET, SqlParameter có kiểu tường minh, UPDLOCK, RowVersion)
├── BLL/                 Nghiệp vụ, phân quyền 2 lớp, bảo mật PBKDF2/lockout, quy định động, nhật ký
├── GUI/                 Giao diện WinForms (DPI-aware manifest, TabIndex, xuất Excel/in phiếu)
└── QuanLyThuVien.Tests/ Dự án kiểm thử tự động tích hợp & đồng thời trên SQL Server
```

Hướng phụ thuộc một chiều: **GUI → BLL → DAL → (SQL Server)**, cùng sử dụng **DTO**. `GUI` không tham chiếu `DAL` và không sử dụng `System.Data.SqlClient`.

## 2. Cách chạy

1. Mở **SQL Server Management Studio**, chạy lần lượt `Database/QuanLyThuVien.sql`, `Database/01_schema.sql` và `Database/02_seed.sql` (an toàn, không xóa dữ liệu đang có). Hoặc để `AutoCreateDatabase=true` trong `GUI/App.config` để ứng dụng tự khởi tạo trên **đúng máy chủ đã cấu hình** (không tự chuyển sang máy chủ khác).
2. Mở `QuanLyThuVien.sln` bằng **Visual Studio 2019/2022** (build offline trên Windows có sẵn .NET 4.8 Developer Pack).
3. Nếu cần đổi máy chủ SQL Server hoặc triển khai mạng LAN, bấm nút **"Cấu hình CSDL..."** ngay trên màn hình Đăng nhập (hỗ trợ kiểm tra kết nối và mã hóa chuỗi kết nối bằng DPAPI).
4. Chuột phải project **GUI** → *Set as Startup Project* → **F5**.

### Tài khoản khởi tạo mẫu (chỉ dùng cho môi trường demo/học tập)

| Tài khoản | Mật khẩu khởi tạo | Vai trò | Ghi chú bảo mật |
|-----------|-------------------|---------|-----------------|
| `admin`   | `Admin@123`       | Admin   | Băm PBKDF2-HMAC-SHA256 (100.000 vòng + salt 16 byte), **bắt buộc đổi mật khẩu ở lần đăng nhập đầu** |
| `thuthu`  | `ThuThu@123`      | Thủ thư | Băm PBKDF2-HMAC-SHA256 (100.000 vòng + salt 16 byte), **bắt buộc đổi mật khẩu ở lần đăng nhập đầu** |

> Nếu nâng cấp từ CSDL phiên bản cũ (v1/v2 còn mật khẩu SHA-256), hệ thống tự động xác thực và nâng cấp lên PBKDF2-HMAC-SHA256 ngay khi đăng nhập thành công.

## 3. Chức năng chính

| Màn hình | Nội dung |
|----------|----------|
| **Đăng nhập & Cấu hình CSDL** | Bỏ điền sẵn tài khoản mặc định, tự động focus ô *Tên đăng nhập*; xác thực PBKDF2-HMAC-SHA256, khóa tạm 15 phút sau 5 lần nhập sai, bắt buộc đổi mật khẩu lần đầu; nút *Cấu hình CSDL...* (kiểm tra kết nối, mã hóa DPAPI). |
| **Tổng quan (Dashboard)** | 6 thẻ số liệu (đầu sách, tổng cuốn, độc giả, đang mượn kèm số sắp đến hạn, quá hạn, tổng tiền phạt & bồi thường theo chuẩn `vi-VN`), biểu đồ cột 6 tháng liên tục (trục tung số nguyên, không phụ thuộc culture Windows), biểu đồ tròn thể loại, sách quá hạn, top 5 sách kèm tên tác giả. |
| **Quản lý sách** | Thêm / sửa / xóa, quản lý **Giá bìa**, kiểm tra tồn kho nguyên tử & chống ghi đè đồng thời (`RowVersion`), năm XB từ 1000 đến năm hiện tại, bộ lọc kết hợp không dấu (hỗ trợ `Đ/đ`), giữ nguyên dữ liệu đang soạn khi tìm kiếm. |
| **Thể loại / Tác giả / NXB** | Form dùng chung, thống kê số đầu sách mỗi mục. |
| **Độc giả** | Thêm / sửa / xóa, cho phép nhiều độc giả cùng bỏ trống SĐT (`NULL` với Filtered Unique Index), kiểm tra tuổi/email/SĐT, chống ghi đè `RowVersion`, nút **Gia hạn (+1 năm)**. |
| **Mượn sách** | Ô **Tìm ĐG** lọc nhanh không dấu (theo tên/mã/SĐT) độc giả còn hạn, hiện tình trạng mượn tức thì, giới hạn thời gian mượn tối đa 30 ngày, lập phiếu trong `SqlTransaction` với `UPDLOCK` theo thứ tự `MaSach` tăng dần (chống race-condition & deadlock, tự thử lại khi gặp lỗi `1205`). |
| **Trả sách** | Mở mặc định tab **Sách đang mượn**, lọc *Sắp đến hạn (3 ngày)* / *Quá hạn*; xác nhận trả từng cuốn nguyên tử trong 1 transaction (hỗ trợ **Bình thường / Hỏng / Mất**, tính bồi thường theo giá bìa, trừ kho khi mất, xác nhận đã thu/chưa thu, lưu thủ thư nhận trả); tách biên lai theo từng độc giả; **Gia hạn từng cuốn (+7 ngày, tối đa 2 lần)**; **In lại phiếu mượn**; **Hủy phiếu nhập nhầm**. |
| **Tài khoản (Admin)** | Phân quyền 2 lớp (kiểm tra trực tiếp tại BLL + đối chiếu CSDL), thêm / sửa / xóa / **Khóa & Vô hiệu hóa** / **Mở khóa** / đặt lại mật khẩu. |
| **Hệ thống (Admin)** | Chỉnh sửa **Quy định thư viện động** (`CauHinhQuyDinh`, gồm tên đơn vị in trên phiếu), tra cứu & xuất Excel **Nhật ký thao tác (`NhatKy`)**, **Sao lưu & Phục hồi CSDL (`.bak`)**. |
| **Xuất Excel / In ấn** | Xuất `.xlsx` chuẩn OOXML với kiểu ngày thật (`numFmtId=14`), cố định dòng tiêu đề, bật `AutoFilter`, tự giãn độ rộng cột; in bảng, phiếu mượn và biên lai trả sách có tên đơn vị cấu hình được. |

## 4. Kiểm thử tự động

Chạy project `QuanLyThuVien.Tests` (kiểm thử tích hợp & đồng thời trên CSDL cô lập `QuanLyThuVien_AutoTest`, tự dọn dẹp sau khi chạy):
- Kiểm tra không fallback sai máy chủ (`L-05`), tự nâng cấp lược đồ v3 (`T-15`).
- Xác thực PBKDF2, nâng cấp tự động từ SHA-256 cũ, khóa tạm sau 5 lần sai, cấm mật khẩu yếu (`L-06`).
- Phân quyền 2 lớp BLL và thu hồi phiên ngay khi tài khoản bị vô hiệu hóa (`L-07`).
- Độc giả bỏ trống SĐT (`L-01`), reset mã khi thêm (`T-09`), tìm tiếng Việt có chữ `Đ/đ` (`T-01`), biểu đồ dưới culture `de-DE` (`T-02`).
- Tranh chấp đa luồng hạn mức 5 cuốn (`L-03`), mượn ngược thứ tự không deadlock (`L-04`), xung đột đồng thời `RowVersion` (`T-10`).
- Trả nhiều cuốn nguyên tử + rollback (`T-07`), báo mất sách trừ kho, gia hạn từng cuốn (`T-08`), hủy phiếu, trigger `NgayTra >= NgayMuon` (`T-14`).
- Quy định động, nhật ký thao tác, xuất Excel kiểu ngày + AutoFilter (`T-17`), thứ tự cột (`N-09`), định dạng tiền `vi-VN` (`N-10`).
