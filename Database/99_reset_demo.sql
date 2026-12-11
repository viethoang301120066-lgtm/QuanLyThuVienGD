/* =========================================================================
   99_reset_demo.sql — CẢNH BÁO: XÓA TOÀN BỘ CSDL QuanLyThuVien ĐỂ LÀM MỚI!
   Chỉ chạy trong môi trường phát triển / thử nghiệm.
   Để kích hoạt, hãy gán @ConfirmReset = N'QuanLyThuVien' bên dưới,
   sau đó chạy lại 01_schema.sql và 02_seed.sql.
   ========================================================================= */
USE master;
GO

DECLARE @ConfirmReset NVARCHAR(50) = N'';  -- Đổi thành N'QuanLyThuVien' để xác nhận xóa!

IF @ConfirmReset <> N'QuanLyThuVien'
BEGIN
    RAISERROR(N'ĐÃ HỦY: Hãy gán @ConfirmReset = N''QuanLyThuVien'' nếu bạn chắc chắn muốn XÓA SẠCH CSDL.', 16, 1);
    RETURN;
END

IF DB_ID(N'QuanLyThuVien') IS NOT NULL
BEGIN
    ALTER DATABASE QuanLyThuVien SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QuanLyThuVien;
END
CREATE DATABASE QuanLyThuVien;
PRINT N'Đã làm mới CSDL QuanLyThuVien. Hãy chạy tiếp 01_schema.sql và 02_seed.sql.';
GO
