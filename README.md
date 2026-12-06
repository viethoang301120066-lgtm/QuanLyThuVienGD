# BẢNG PHÂN CHIA CÔNG VIỆC DỰ ÁN QUẢN LÝ THƯ VIỆN

**Thành viên nhóm:**
* **Hoàng**
* **Cường**
* **Hiếu**

**Mô hình triển khai:** Kiến trúc 3 lớp (**GUI – BLL – DAL – DTO**) kết hợp cơ chế phân công **Chính – Hỗ trợ** nhằm đảm bảo tính đồng bộ trong toàn bộ mã nguồn và sự phối hợp nhịp nhàng giữa các thành viên.

---

## 1. Bảng tổng hợp phân công Chính – Hỗ trợ

| Thành viên | Phụ trách Chính | Phối hợp & Hỗ trợ |
| :--- | :--- | :--- |
| **Hoàng** | • Khởi chạy hệ thống & Giao diện chung (`Program`, `UI`, `frmMain`, `DTOs`)<br>• Quản lý Tài khoản (`frmDangNhap`, `frmDoiMatKhau`, `frmTaiKhoan`, `TaiKhoanBLL/DAL`)<br>• Quản lý Danh mục (`frmDanhMuc`, `DanhMucDAL`) | • **Hỗ trợ Cường:** Đồng bộ giao diện CRUD và các hàm tiện ích dùng chung trong `UI.cs`.<br>• **Hỗ trợ Hiếu:** Xử lý phân quyền và điều hướng chức năng từ `frmMain`. |
| **Cường** | • Cơ sở dữ liệu & Tầng kết nối (`QuanLyThuVien.sql`, `DatabaseInitializer`, `DataProvider`, `SqlFilter`, `App.config`)<br>• Quản lý Sách (`frmSach`, `SachDAL`)<br>• Quản lý Độc giả (`frmDocGia`, `DocGiaDAL`) | • **Hỗ trợ Hoàng:** Chuẩn hóa truy vấn SQL và kết nối `DataProvider` cho module Tài khoản và Danh mục.<br>• **Hỗ trợ Hiếu:** Đồng bộ cấu trúc bảng, khóa ngoại và trạng thái dữ liệu Sách – Độc giả cho nghiệp vụ Mượn/Trả. |
| **Hiếu** | • Nghiệp vụ Mượn – Trả sách (`frmMuonSach`, `frmTraSach`, `PhieuMuonDAL`)<br>• Thống kê & Dashboard (`frmDashboard`, `ThongKeDAL`)<br>• Xuất báo cáo Excel (`XlsxWriter`, `XuatFile`)<br>• Tổng hợp luồng xử lý chung trong `NghiepVuBLL.cs` | • **Hỗ trợ Cường:** Kiểm tra điều kiện nghiệp vụ và tối ưu các truy vấn tìm kiếm/lọc dữ liệu.<br>• **Hỗ trợ Hoàng:** Kết nối luồng dữ liệu tổng quan từ màn hình chính vào `frmDashboard`. |

---

## 2. Chi tiết phạm vi công việc từng thành viên

### 2.1. Hoàng — Hệ thống chung, Tài khoản & Danh mục
Phụ trách cấu trúc đối tượng truyền tải dữ liệu (DTO), điểm khởi chạy ứng dụng, giao diện điều hướng chính và các module quản trị nền tảng.

* **Tầng DTO:**
  * `DTO/DTOs.cs`: Định nghĩa các lớp đối tượng dữ liệu dùng chung cho toàn dự án.
* **Tầng GUI (Khởi chạy & Giao diện chung):**
  * `GUI/Program.cs`: Điểm khởi chạy chương trình.
  * `GUI/UI.cs`: Các hàm hỗ trợ hiển thị và chuẩn hóa giao diện dùng chung.
  * `GUI/frmMain.cs`, `GUI/frmMain.Designer.cs`: Giao diện chính, thanh điều hướng và phân quyền hiển thị chức năng.
* **Module Tài khoản:**
  * `DAL/TaiKhoanDAL.cs`, `BLL/TaiKhoanBLL.cs`: Xử lý truy vấn, xác thực đăng nhập, đổi mật khẩu và quản lý tài khoản.
  * `GUI/frmDangNhap.cs` (+ `.Designer.cs`), `GUI/frmDoiMatKhau.cs` (+ `.Designer.cs`), `GUI/frmTaiKhoan.cs` (+ `.Designer.cs`).
* **Module Danh mục:**
  * `DAL/DanhMucDAL.cs`: Thao tác dữ liệu bảng Danh mục.
  * `GUI/frmDanhMuc.cs` (+ `.Designer.cs`): Giao diện thêm, sửa, xóa, tra cứu danh mục.
  * Phần nghiệp vụ Danh mục trong `BLL/NghiepVuBLL.cs`.

---

### 2.2. Cường — Cơ sở dữ liệu, Tầng kết nối, Sách & Độc giả
Phụ trách thiết kế cơ sở dữ liệu, xây dựng lớp kết nối truy xuất dữ liệu dùng chung và phát triển 2 module quản lý đối tượng cốt lõi là Sách và Độc giả.

* **Cơ sở dữ liệu & Kết nối:**
  * `Database/QuanLyThuVien.sql`: Kịch bản tạo bảng, khóa chính, khóa ngoại và ràng buộc dữ liệu.
  * `DAL/DatabaseInitializer.cs`: Tự động khởi tạo cơ sở dữ liệu và dữ liệu mẫu.
  * `DAL/DataProvider.cs`: Lớp thực thi câu lệnh SQL dùng chung cho toàn bộ tầng DAL.
  * `DAL/SqlFilter.cs`: Hỗ trợ xây dựng điều kiện lọc và tìm kiếm dữ liệu.
  * `GUI/App.config`: Cấu hình chuỗi kết nối cơ sở dữ liệu.
* **Module Quản lý Sách:**
  * `DAL/SachDAL.cs`: Truy vấn, thêm, sửa, xóa và tìm kiếm đầu sách.
  * `GUI/frmSach.cs` (+ `.Designer.cs`): Giao diện quản lý thông tin sách và số lượng tồn.
* **Module Quản lý Độc giả:**
  * `DAL/DocGiaDAL.cs`: Truy vấn, quản lý thông tin và trạng thái thẻ độc giả.
  * `GUI/frmDocGia.cs` (+ `.Designer.cs`): Giao diện quản lý hồ sơ độc giả.
* **Tầng BLL:**
  * Phần nghiệp vụ Sách và Độc giả trong `BLL/NghiepVuBLL.cs`.

---

### 2.3. Hiếu — Nghiệp vụ Mượn/Trả, Thống kê & Xuất báo cáo
Phụ trách luồng nghiệp vụ mượn – trả sách, tổng hợp số liệu thống kê hiển thị trên Dashboard và chức năng xuất dữ liệu ra tệp Excel.

* **Module Mượn – Trả sách:**
  * `DAL/PhieuMuonDAL.cs`: Xử lý dữ liệu phiếu mượn, chi tiết mượn/trả và cập nhật số lượng sách.
  * `GUI/frmMuonSach.cs` (+ `.Designer.cs`): Giao diện lập phiếu mượn sách.
  * `GUI/frmTraSach.cs` (+ `.Designer.cs`): Giao diện xác nhận trả sách và theo dõi tình trạng quá hạn.
* **Module Thống kê & Dashboard:**
  * `DAL/ThongKeDAL.cs`: Tổng hợp các chỉ số hoạt động của thư viện.
  * `GUI/frmDashboard.cs` (+ `.Designer.cs`): Màn hình tổng quan hiển thị số liệu thống kê.
* **Module Xuất báo cáo:**
  * `GUI/XlsxWriter.cs`: Xử lý cấu trúc và ghi dữ liệu định dạng `.xlsx`.
  * `GUI/XuatFile.cs`: Điều phối xuất báo cáo dữ liệu từ các màn hình quản lý.
* **Tầng BLL:**
  * Phần nghiệp vụ Mượn/Trả, Thống kê và tổng hợp cấu trúc file `BLL/NghiepVuBLL.cs`.

---

## 3. Các thành phần dùng chung & Quy ước phối hợp

Để đảm bảo không xảy ra xung đột mã nguồn (conflict) khi làm việc trên Git và giữ thống nhất toàn dự án, nhóm thống nhất 3 điểm giao tiếp chính:

1. **`DTO/DTOs.cs` (Hoàng đầu mối):** Mọi thay đổi về thuộc tính đối tượng đều được thông báo chung để đồng bộ giữa GUI, BLL và DAL.
2. **`DAL/DataProvider.cs` (Cường đầu mối):** Toàn bộ các lớp DAL sử dụng thống nhất các phương thức truy vấn từ `DataProvider` để đảm bảo an toàn và dễ bảo trì.
3. **`BLL/NghiepVuBLL.cs` (Hiếu đầu mối):** Phân tách rõ vùng code theo từng module (Danh mục, Sách, Độc giả, Mượn/Trả, Thống kê) để các thành viên dễ dàng cập nhật và kiểm thử độc lập.

---

## 4. Kế hoạch tích hợp & Trình bày

1. **Giai đoạn 1:** Hoàn thiện Database, `DataProvider`, `DTOs` và luồng Đăng nhập / Giao diện chính.
2. **Giai đoạn 2:** Phát triển song song các module Danh mục (Hoàng), Sách & Độc giả (Cường), Mượn/Trả & Thống kê (Hiếu).
3. **Giai đoạn 3:** Tích hợp toàn hệ thống, kiểm thử luồng dữ liệu khép kín (Đăng nhập $\rightarrow$ Quản lý danh mục/sách/độc giả $\rightarrow$ Mượn/Trả $\rightarrow$ Thống kê & Xuất Excel) và hoàn thiện tài liệu trên Git.
