# BẢNG PHÂN CHIA CÔNG VIỆC DỰ ÁN QUẢN LÝ THƯ VIỆN (PHIÊN BẢN 2.0)

**Thành viên nhóm:**
* **Hoàng**
* **Cường**
* **Hiếu**

**Mô hình triển khai:** Kiến trúc 3 lớp (**GUI – BLL – DAL – DTO**) trên **.NET Framework 4.8 (C# WinForms & SQL Server)** kèm dự án kiểm thử tự động (**QuanLyThuVien.Tests**), kết hợp cơ chế phân công **Chính – Hỗ trợ** nhằm đảm bảo đồng bộ toàn bộ mã nguồn phiên bản nâng cấp v2.0 (62 tệp mã nguồn & cấu hình).

---

## 1. Bảng tổng hợp phân công Chính – Hỗ trợ (v2.0)

| Thành viên | Phụ trách CHÍNH | Phối hợp & Hỗ trợ |
| :--- | :--- | :--- |
| **Hoàng** *(31 tệp)* | • Khởi tạo Solution 5 project, cấu hình build & siêu dữ liệu (`QuanLyThuVien.sln`, `Directory.Build.props`, `.gitignore`, `*.csproj`, `AssemblyInfo.cs`, `app.manifest`)<br>• Tầng DTO & Giao diện nền chuẩn DPI (`DTOs.cs`, `Program.cs`, `UI.cs`, `frmMain`)<br>• Quản lý Tài khoản & Bảo mật 2 lớp PBKDF2 (`frmDangNhap`, `frmDoiMatKhau`, `frmTaiKhoan`, `TaiKhoanBLL/DAL`)<br>• Quản lý Danh mục (`frmDanhMuc`, `DanhMucDAL`)<br>• **Quản trị Hệ thống [MỚI]:** Quy định động, Nhật ký thao tác, Sao lưu/Phục hồi (`frmHeThong`, `HeThongDAL`) | • **Hỗ trợ Cường:** Đồng bộ giao diện CRUD, chuẩn DPI (`AutoScaleMode.Dpi`), tiện ích dùng chung trong `UI.cs` và tích hợp nút `Cấu hình CSDL...` vào `frmDangNhap` / `frmHeThong`.<br>• **Hỗ trợ Hiếu:** Xử lý phân quyền 2 lớp Admin/Thủ thư, điều hướng từ `frmMain` và cung cấp các DTO mở rộng (`TraSachItemDTO`, `CauHinhQuyDinhDTO`, `UpdateResult`). |
| **Cường** *(16 tệp)* | • **CSDL v3 (11 bảng, Trigger, 10 Index) [NÂNG CẤP]:** `Database/01_schema.sql`, `02_seed.sql`, `03_least_privilege_login.sql`, `99_reset_demo.sql`, `QuanLyThuVien.sql`<br>• Tầng kết nối, tìm không dấu `Đ/đ` & **Cấu hình SQL/DPAPI [MỚI]:** `DatabaseInitializer`, `DataProvider`, `SqlFilter`, `App.config`, `frmCauHinhKetNoi`<br>• Quản lý Sách nâng cấp `GiaBia` & `RowVersion` (`frmSach`, `SachDAL`)<br>• Quản lý Độc giả nâng cấp SĐT `NULL` & `RowVersion` (`frmDocGia`, `DocGiaDAL`) | • **Hỗ trợ Hoàng:** Chuẩn hóa `SqlParameter` tường minh, dịch lỗi SQL sang `DataAccessException` và hỗ trợ Backup/Restore `.bak` cho module Tài khoản & Hệ thống.<br>• **Hỗ trợ Hiếu:** Đồng bộ lược đồ v3, cột `GiaBia`, `RowVersion`, Trigger `NgayTra >= NgayMuon` và trạng thái Sách – Độc giả cho nghiệp vụ Mượn/Trả. |
| **Hiếu** *(15 tệp)* | • Nghiệp vụ Mượn – Trả nâng cao (`Transaction + UPDLOCK`, chống deadlock 1205, gia hạn từng cuốn, in lại/hủy phiếu, xử lý **Hỏng/Mất**): `PhieuMuonDAL`, `frmMuonSach`, `frmTraSach`, **`frmXacNhanTraSach` [MỚI]**<br>• Thống kê & Dashboard 6 KPI (`frmDashboard`, `ThongKeDAL`)<br>• Xuất báo cáo Excel chuẩn ngày + AutoFilter & In ấn (`XlsxWriter`, `XuatFile`)<br>• Tổng hợp nghiệp vụ trong `NghiepVuBLL.cs` & **Dự án Kiểm thử tự động [MỚI]** (`QuanLyThuVien.Tests/*`) | • **Hỗ trợ Cường:** Kiểm tra điều kiện nghiệp vụ Sách/Độc giả trong `NghiepVuBLL.cs` và kiểm chứng đa luồng `UpdateAtomic` / `RowVersion`.<br>• **Hỗ trợ Hoàng:** Kết nối luồng dữ liệu tổng quan vào `frmDashboard`, tích hợp `HeThongBLL` vào `NghiepVuBLL.cs` và chạy bộ 15 nhóm test tự động toàn hệ thống. |

---

## 2. Chi tiết phạm vi công việc từng thành viên (v2.0)

### 2.1. Hoàng — Kiến trúc Solution, DTO, Giao diện nền, Tài khoản, Danh mục & Quản trị Hệ thống (31 tệp)
Phụ trách khung dự án 5 project, toàn bộ đối tượng truyền tải dữ liệu & ngoại lệ miền, điểm khởi chạy có bẫy lỗi toàn cục, giao diện điều hướng chính chuẩn DPI và các phân hệ quản trị nền tảng.

* **Cấu trúc Solution, Cấu hình build & Siêu dữ liệu dự án (12 tệp):**
  * `Src/.gitignore`, `Src/Directory.Build.props`, `Src/QuanLyThuVien.sln`, `Src/README_DuAn.md`.
  * `Src/DTO/DTO.csproj`, `Src/DAL/DAL.csproj`, `Src/BLL/BLL.csproj`, `Src/GUI/GUI.csproj`.
  * `Src/DTO/Properties/AssemblyInfo.cs`, `Src/DAL/Properties/AssemblyInfo.cs`, `Src/BLL/Properties/AssemblyInfo.cs`, `Src/GUI/Properties/AssemblyInfo.cs`.
* **Tầng DTO & Giao diện nền chuẩn DPI (6 tệp):**
  * `Src/DTO/DTOs.cs`: Toàn bộ DTO (`TaiKhoanDTO`, `DanhMucDTO`, `SachDTO`, `SachFilter`, `DocGiaDTO`, `PhieuMuonDTO`, `TraSachItemDTO`, `KetQuaTraSachDTO`, `CauHinhQuyDinhDTO`), enum (`LoaiDanhMuc`, `UpdateResult`) và ngoại lệ miền (`DomainException`, `DataAccessException`).
  * `Src/GUI/app.manifest`: Khai báo DPI-aware (`PerMonitorV2`) hiển thị sắc nét trên màn hình High-DPI.
  * `Src/GUI/Program.cs`: Vòng lặp Đăng nhập → Chính → Đăng xuất và bẫy ngoại lệ toàn cục ghi `error.log`.
  * `Src/GUI/UI.cs`: Tách sạch khỏi `System.Data.SqlClient`, chuẩn hóa lưới `DataGridView`, định dạng tiền `vi-VN`, bắt lỗi tập trung `UI.Try()` và căn chiều cao theo DPI.
  * `Src/GUI/frmMain.cs`, `Src/GUI/frmMain.Designer.cs`: Thanh điều hướng 10 mục, hiển thị `[Server / Database]` trên tiêu đề, phân quyền ẩn/hiện mục Quản trị và tự đồng bộ nhãn `Xin chào`.
* **Module Tài khoản & Bảo mật 2 lớp (8 tệp):**
  * `Src/DAL/TaiKhoanDAL.cs`: Truy vấn tài khoản (salt, vòng lặp, số lần sai, khóa tạm, buộc đổi MK, `RowVersion`).
  * `Src/BLL/TaiKhoanBLL.cs`: Băm mật khẩu **PBKDF2-HMAC-SHA256** (100.000 vòng, salt 16 byte, tự nâng cấp SHA-256 cũ), khóa tạm 15 phút sau 5 lần sai, cấm mật khẩu yếu, kiểm tra Regex tên ĐN, `QuyDinh` đọc động từ CSDL và `PhienDangNhap` đối chiếu trạng thái sống từ CSDL.
  * `Src/GUI/frmDangNhap.cs` (+ `.Designer.cs`), `Src/GUI/frmDoiMatKhau.cs` (+ `.Designer.cs`), `Src/GUI/frmTaiKhoan.cs` (+ `.Designer.cs`).
* **Module Danh mục (3 tệp):**
  * `Src/DAL/DanhMucDAL.cs`: Thao tác dữ liệu dùng chung cho Thể loại, Tác giả, Nhà xuất bản.
  * `Src/GUI/frmDanhMuc.cs` (+ `.Designer.cs`): Giao diện thêm, sửa, xóa, tìm kiếm không dấu danh mục.
  * Phần `DanhMucBLL` trong `Src/BLL/NghiepVuBLL.cs` *(phối hợp cùng Hiếu)*.
* **Module Quản trị Hệ thống — MỚI (2 tệp):**
  * `Src/DAL/HeThongDAL.cs`: Đọc/ghi cấu hình quy định động (`CauHinhQuyDinh`) và ghi/lọc nhật ký thao tác (`NhatKy`).
  * `Src/GUI/frmHeThong.cs`: Màn hình quản trị 3 tab (chỉ Admin) dùng bố cục `TableLayoutPanel`/`FlowLayoutPanel` chuẩn DPI — **Quy định thư viện**, **Nhật ký thao tác** (xuất Excel), **Sao lưu & Phục hồi `.bak`**.
  * Phần `HeThongBLL` trong `Src/BLL/NghiepVuBLL.cs` *(phối hợp cùng Hiếu)*.

---

### 2.2. Cường — Cơ sở dữ liệu v3, Tầng kết nối & Cấu hình SQL, Sách & Độc giả (16 tệp)
Phụ trách chuẩn hóa lược đồ cơ sở dữ liệu phiên bản v3, tầng kết nối ADO.NET an toàn, màn hình cấu hình kết nối cục bộ/LAN và 2 module quản lý đối tượng cốt lõi là Sách và Độc giả.

* **Cơ sở dữ liệu SQL Server v3 (5 tệp trong `Database/`):**
  * `Database/01_schema.sql`: Nguồn lược đồ duy nhất (11 bảng, `CHECK`, `RowVersion`, `GiaBia`, `View vw_Sach`, Trigger `TR_ChiTietPhieuMuon_NgayTra`, 10 Index), chạy lại an toàn (idempotent) kèm `SchemaVersion`.
  * `Database/02_seed.sql`: Dữ liệu mẫu với mã băm PBKDF2-HMAC-SHA256 (`admin / Admin@123`, `thuthu / ThuThu@123`) và cờ bắt buộc đổi mật khẩu lần đầu.
  * `Database/03_least_privilege_login.sql`: Tạo tài khoản SQL quyền tối thiểu (`qltv_app`: `db_datareader` + `db_datawriter`) phục vụ triển khai LAN.
  * `Database/99_reset_demo.sql`: Kịch bản reset dữ liệu demo có xác nhận tường minh tránh xóa nhầm.
  * `Database/QuanLyThuVien.sql`: Tệp hướng dẫn tổng hợp thứ tự chạy kịch bản.
* **Tầng kết nối, Tìm kiếm không dấu & Cấu hình CSDL (5 tệp):**
  * `Src/DAL/DatabaseInitializer.cs`: Đọc lược đồ từ `EmbeddedResource`, tự tạo/nâng cấp đúng máy chủ cấu hình khi `AutoCreateDatabase=true` (không tự fallback sai server), ghi `db_init.log`.
  * `Src/DAL/DataProvider.cs`: Tham số `SqlParameter` có kiểu tường minh, dịch mọi mã lỗi SQL sang `DataAccessException`, hỗ trợ Backup/Restore `.bak` và `TestConnection`.
  * `Src/DAL/SqlFilter.cs`: Tìm kiếm không dấu đa từ khóa chuẩn hóa cả `Đ/đ` + `Latin1_General_100_CI_AI`, thoát ký tự đại diện LIKE.
  * `Src/GUI/App.config`: Cấu hình chuỗi kết nối và cờ `AutoCreateDatabase`.
  * `Src/GUI/frmCauHinhKetNoi.cs` *(MỚI)*: Hộp thoại cấu hình máy chủ SQL Server (Windows Auth / SQL Auth cho LAN), nút Kiểm tra kết nối và mã hóa `App.config` bằng **DPAPI**.
* **Module Quản lý Sách (3 tệp):**
  * `Src/DAL/SachDAL.cs`: CRUD sách kèm `GiaBia`, `UpdateAtomic` chống giảm tồn kho âm và kiểm tra `RowVersion`.
  * `Src/GUI/frmSach.cs` (+ `.Designer.cs`): Quản lý sách (năm XB từ 1000, tìm kiếm giữ nguyên ô đang soạn, chuẩn DPI).
* **Module Quản lý Độc giả (3 tệp):**
  * `Src/DAL/DocGiaDAL.cs`: Chuẩn hóa SĐT/Email rỗng → `NULL` (Filtered Unique Index), `RowVersion`, gia hạn thẻ theo đồng hồ SQL Server.
  * `Src/GUI/frmDocGia.cs` (+ `.Designer.cs`): Quản lý hồ sơ độc giả, nút Gia hạn (+1 năm), chuẩn DPI.
* **Tầng BLL:** Phần `SachBLL` và `DocGiaBLL` trong `Src/BLL/NghiepVuBLL.cs` *(phối hợp cùng Hiếu)*.

---

### 2.3. Hiếu — Nghiệp vụ Mượn/Trả nâng cao, Thống kê, Xuất báo cáo & Kiểm thử tự động (15 tệp)
Phụ trách luồng giao dịch mượn – trả an toàn đồng thời, xử lý sách hỏng/mất và biên lai, bảng điều khiển Dashboard, xuất Excel OpenXML/in ấn, tổng hợp `NghiepVuBLL.cs` và bộ kiểm thử tích hợp tự động.

* **Module Mượn – Trả sách nâng cao (6 tệp):**
  * `Src/DAL/PhieuMuonDAL.cs`: Lập phiếu bọc `SqlTransaction` khóa `DocGia (UPDLOCK)` và khóa `Sach` theo `MaSach` tăng dần chống deadlock (tự retry lỗi `1205`), trả nhiều cuốn nguyên tử trong 1 transaction, ghi nhận Hỏng/Mất (trừ kho khi mất), gia hạn riêng từng cuốn, in lại và hủy phiếu.
  * `Src/GUI/frmMuonSach.cs` (+ `.Designer.cs`): Ô lọc nhanh ĐG không dấu, trần mượn tối đa 30 ngày, chuẩn DPI.
  * `Src/GUI/frmTraSach.cs` (+ `.Designer.cs`): Mở mặc định tab Sách đang mượn, lọc Sắp đến hạn/Quá hạn, gia hạn từng cuốn, in lại phiếu, hủy phiếu và tách biên lai theo từng độc giả.
  * `Src/GUI/frmXacNhanTraSach.cs` *(MỚI)*: Hộp thoại xác nhận tình trạng từng cuốn (`Bình thường` / `Hỏng` / `Mất`), tự gợi ý tiền bồi thường theo giá bìa và xác nhận thu phí.
* **Module Thống kê & Dashboard (3 tệp):**
  * `Src/DAL/ThongKeDAL.cs`: Tổng hợp 6 KPI (gồm Sắp đến hạn 3 ngày), lượt mượn 6 tháng (`InvariantCulture`) và Top 5 sách kèm Tác giả.
  * `Src/GUI/frmDashboard.cs` (+ `.Designer.cs`): Tái sử dụng Font chống rò rỉ GDI, biểu đồ trục Y số nguyên, định dạng tiền `vi-VN`, chuẩn DPI.
* **Module Xuất báo cáo & In ấn (2 tệp):**
  * `Src/GUI/XlsxWriter.cs`: Tạo `.xlsx` chuẩn OpenXML với kiểu ngày serial (`numFmtId="14"`), cố định dòng tiêu đề (Freeze Panes) và bật AutoFilter.
  * `Src/GUI/XuatFile.cs`: In phiếu mượn (hỗ trợ in lại), biên lai trả sách (tách theo độc giả, có tiền bồi thường) và bảng danh sách với tên đơn vị đọc động từ `QuyDinh`.
* **Tầng BLL & Dự án Kiểm thử tự động — MỚI (4 tệp):**
  * `Src/BLL/NghiepVuBLL.cs`: Tổng hợp 6 lớp nghiệp vụ (`DanhMucBLL`, `SachBLL`, `DocGiaBLL`, `MuonTraBLL`, `ThongKeBLL`, `HeThongBLL`).
  * `Src/QuanLyThuVien.Tests/QuanLyThuVien.Tests.csproj`, `Src/QuanLyThuVien.Tests/App.config`, `Src/QuanLyThuVien.Tests/Program.cs`: Bộ **15 nhóm kiểm thử tích hợp & đa luồng tự động** trên SQL Server cô lập (`15 PASS, 0 FAIL`).

---

## 3. Các thành phần dùng chung & Quy ước phối hợp

Để đảm bảo không xảy ra xung đột mã nguồn (conflict) trên Git và tích hợp trơn tru toàn dự án v2.0, nhóm thống nhất 3 đầu mối giao tiếp chính:

1. **`Src/DTO/DTOs.cs` & các tệp `*.sln` / `*.csproj` (Hoàng đầu mối):** Quản lý tập trung toàn bộ DTO, ngoại lệ miền (`DomainException`, `DataAccessException`) và danh sách tệp biên dịch trong Solution.
2. **`Database/01_schema.sql` & `Src/DAL/DataProvider.cs` (Cường đầu mối):** Đảm bảo 1 nguồn lược đồ duy nhất và toàn bộ tầng DAL dùng `SqlParameter` có kiểu tường minh + dịch lỗi tập trung.
3. **`Src/BLL/NghiepVuBLL.cs` & `Src/QuanLyThuVien.Tests/` (Hiếu đầu mối):** Phân vùng rõ các lớp nghiệp vụ (`DanhMucBLL`, `SachBLL`, `DocGiaBLL`, `MuonTraBLL`, `ThongKeBLL`, `HeThongBLL`) và chạy bộ 15 nhóm kiểm thử tự động sau mỗi lần ghép code.

---

## 4. Kế hoạch tích hợp & Kiểm chứng (v2.0)

1. **Giai đoạn 1 (Hoàng):** Đẩy bản cập nhật phân công `README.md`, Solution 5 project, DTO, giao diện nền chuẩn DPI, module Tài khoản PBKDF2, Danh mục và Quản trị Hệ thống (`frmHeThong`, `HeThongDAL`).
2. **Giai đoạn 2 (Cường):** Cập nhật bộ 4 script `Database/` v3, `DataProvider`, `DatabaseInitializer`, `SqlFilter`, `frmCauHinhKetNoi` (DPAPI) và nâng cấp Sách / Độc giả (`GiaBia`, `RowVersion`, SĐT `NULL`).
3. **Giai đoạn 3 (Hiếu):** Cập nhật Mượn/Trả nguyên tử (`UPDLOCK` + `frmXacNhanTraSach`), Dashboard, `XlsxWriter`/`XuatFile`, `NghiepVuBLL.cs` và chạy toàn bộ dự án `QuanLyThuVien.Tests` (đạt 15/15 PASS, biên dịch Release 0 lỗi, 0 cảnh báo).
