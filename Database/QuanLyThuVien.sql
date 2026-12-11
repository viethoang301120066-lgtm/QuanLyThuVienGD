/* =========================================================================
   QuanLyThuVien.sql — Tạo CSDL QuanLyThuVien an toàn (KHÔNG xóa CSDL cũ)
   Sau khi chạy script này, chạy tiếp:
     1) Database/01_schema.sql  (tạo bảng, ràng buộc CHECK, View, Index)
     2) Database/02_seed.sql    (nạp dữ liệu mẫu nếu CSDL còn trống)
   Nếu muốn xóa sạch CSDL demo để tạo lại từ đầu, dùng 99_reset_demo.sql.
   ========================================================================= */
USE master;
GO
IF DB_ID(N'QuanLyThuVien') IS NULL
BEGIN
    CREATE DATABASE QuanLyThuVien;
END
GO
USE QuanLyThuVien;
GO
PRINT N'CSDL QuanLyThuVien đã sẵn sàng. Hãy chạy 01_schema.sql và 02_seed.sql (hoặc mở ứng dụng với AutoCreateDatabase=true).';
GO
