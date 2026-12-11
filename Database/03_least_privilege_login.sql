/* =========================================================================
   03_least_privilege_login.sql — Tạo tài khoản SQL quyền tối thiểu cho LAN
   (L-07 & B-09: Tài khoản ứng dụng chỉ có quyền đọc/ghi dữ liệu, KHÔNG có
   quyền CREATE/DROP DATABASE hay ALTER SCHEMA; đồng thời đặt
   AutoCreateDatabase=false trong GUI/App.config ở các máy trạm).

   HƯỚNG DẪN:
   1. Chạy bằng tài khoản quản trị (sa / sysadmin) trên máy chủ SQL Server.
   2. Đổi mật khẩu mạnh trước khi triển khai thực tế.
   3. Bật giao thức TCP/IP (cổng 1433) trong SQL Server Configuration Manager
      và mở Firewall TCP 1433 trên máy chủ.
   ========================================================================= */

USE master;
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'qltv_app')
BEGIN
    CREATE LOGIN [qltv_app]
    WITH PASSWORD = N'ChangeMe_Strong#2026!',
         DEFAULT_DATABASE = [QuanLyThuVien],
         CHECK_EXPIRATION = OFF,
         CHECK_POLICY = ON;
END
GO

USE QuanLyThuVien;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'qltv_app')
BEGIN
    CREATE USER [qltv_app] FOR LOGIN [qltv_app];
END
GO

-- Chỉ cấp quyền đọc và ghi dữ liệu nghiệp vụ (KHÔNG cấp db_owner / db_ddladmin)
ALTER ROLE db_datareader ADD MEMBER [qltv_app];
ALTER ROLE db_datawriter ADD MEMBER [qltv_app];
GO

PRINT N'Đã cấu hình tài khoản SQL quyền tối thiểu [qltv_app] cho QuanLyThuVien.';
GO
