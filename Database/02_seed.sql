/* =========================================================================
   02_seed.sql — Nạp dữ liệu mẫu ban đầu (chỉ chạy khi bảng TaiKhoan rỗng)
   Mật khẩu khởi tạo dùng PBKDF2-HMAC-SHA256 (100.000 vòng, salt 16 byte riêng)
   và bật cờ BatBuocDoiMatKhau = 1 để bắt buộc đổi mật khẩu ở lần đăng nhập đầu.
   ========================================================================= */

IF NOT EXISTS (SELECT 1 FROM TaiKhoan)
BEGIN
    -- Mật khẩu khởi tạo demo (bắt buộc đổi ngay lần đầu đăng nhập):
    --   admin  / Admin@123
    --   thuthu / ThuThu@123
    INSERT INTO TaiKhoan (TenDangNhap, MatKhau, MatKhauSalt, SoVongLap, HoTen, VaiTro, BatBuocDoiMatKhau, TrangThai) VALUES
    ('admin',  'wEpCK/J75qaDTrjtoVmTGxMFFfArgrfLvM+TW4PHE70=', 'obLD1OX2BxgpOktcbX6PkA==', 100000, N'Quản trị viên',     N'Admin',  1, 1),
    ('thuthu', 'AHeVY0PInrWrgYuqd7a8SXWryzW1Iw8t8VP/k27QRUI=', 'ECEyQ1RldoeYqbrL3O3+Dw==', 100000, N'Nguyễn Thị Thủ Thư', N'ThuThu', 1, 1);

    INSERT INTO TheLoai (TenTheLoai) VALUES
    (N'Công nghệ thông tin'), (N'Văn học'), (N'Kinh tế'), (N'Khoa học'), (N'Kỹ năng sống'), (N'Lịch sử - Địa lý');

    INSERT INTO TacGia (TenTacGia) VALUES
    (N'Nguyễn Nhật Ánh'), (N'Robert C. Martin'), (N'Dale Carnegie'), (N'Stephen Hawking'), (N'Phạm Hữu Khang'), (N'Yuval Noah Harari');

    INSERT INTO NhaXuatBan (TenNXB) VALUES
    (N'NXB Trẻ'), (N'NXB Giáo dục'), (N'NXB Tổng hợp TP.HCM'), (N'Prentice Hall'), (N'NXB Lao động'), (N'NXB Thế Giới');

    INSERT INTO Sach (TenSach, MaTheLoai, MaTacGia, MaNXB, NamXB, SoLuong, GiaBia) VALUES
    (N'Mắt biếc',                            2, 1, 1, 2019, 5, 110000),
    (N'Cho tôi xin một vé đi tuổi thơ',      2, 1, 1, 2018, 4,  85000),
    (N'Clean Code',                          1, 2, 4, 2008, 3, 280000),
    (N'Clean Architecture',                  1, 2, 4, 2017, 2, 260000),
    (N'Đắc nhân tâm',                        5, 3, 3, 2020, 6,  95000),
    (N'Lược sử thời gian',                   4, 4, 3, 2016, 3, 135000),
    (N'Lập trình C# từ cơ bản đến nâng cao', 1, 5, 5, 2021, 4, 185000),
    (N'Lập trình SQL Server',                1, 5, 5, 2019, 2, 165000),
    (N'Sapiens: Lược sử loài người',         6, 6, 6, 2017, 5, 210000),
    (N'Quẳng gánh lo đi và vui sống',        5, 3, 3, 2021, 4,  90000);

    INSERT INTO DocGia (HoTen, NgaySinh, GioiTinh, DiaChi, SoDienThoai, Email, NgayLapThe, NgayHetHan) VALUES
    (N'Trần Văn An',       '2003-05-12', N'Nam', N'Quận 1, TP.HCM',      '0901234567', 'an@gmail.com',     DATEADD(MONTH,-6,GETDATE()), DATEADD(MONTH, 6,GETDATE())),
    (N'Lê Thị Bình',       '2004-08-20', N'Nữ',  N'Thủ Đức, TP.HCM',     '0912345678', 'binh@gmail.com',   DATEADD(MONTH,-3,GETDATE()), DATEADD(MONTH, 9,GETDATE())),
    (N'Phạm Minh Cường',   '2002-01-03', N'Nam', N'Quận 7, TP.HCM',      '0987654321', 'cuong@gmail.com',  DATEADD(YEAR,-2,GETDATE()),  DATEADD(DAY,-10,GETDATE())),
    (N'Võ Thu Dung',       '2003-11-30', N'Nữ',  N'Bình Thạnh, TP.HCM',  '0934567890', 'dung@gmail.com',   DATEADD(MONTH,-1,GETDATE()), DATEADD(MONTH,11,GETDATE())),
    (N'Hoàng Văn Em',      '2001-07-15', N'Nam', N'Tân Bình, TP.HCM',    '0978111222', 'em@gmail.com',     DATEADD(MONTH,-4,GETDATE()), DATEADD(MONTH, 8,GETDATE())),
    (N'Nguyễn Mai Phương', '2005-02-18', N'Nữ',  N'Quận 3, TP.HCM',      '0966333444', 'phuong@gmail.com', DATEADD(MONTH,-2,GETDATE()), DATEADD(MONTH,10,GETDATE()));

    -- Dữ liệu mượn trải đều trong 6 tháng gần nhất
    INSERT INTO PhieuMuon (MaDocGia, TenDangNhap, NgayMuon, HanTra) VALUES
    (1, 'thuthu', DATEADD(MONTH,-5,GETDATE()), DATEADD(DAY,14,DATEADD(MONTH,-5,GETDATE()))),
    (2, 'thuthu', DATEADD(MONTH,-4,GETDATE()), DATEADD(DAY,14,DATEADD(MONTH,-4,GETDATE()))),
    (5, 'admin',  DATEADD(MONTH,-3,GETDATE()), DATEADD(DAY,14,DATEADD(MONTH,-3,GETDATE()))),
    (1, 'thuthu', DATEADD(MONTH,-2,GETDATE()), DATEADD(DAY,14,DATEADD(MONTH,-2,GETDATE()))),
    (2, 'thuthu', DATEADD(DAY,-20,GETDATE()),  DATEADD(DAY,-6,GETDATE())),
    (4, 'admin',  DATEADD(DAY,-3,GETDATE()),   DATEADD(DAY,11,GETDATE())),
    (6, 'thuthu', DATEADD(DAY,-1,GETDATE()),   DATEADD(DAY,13,GETDATE()));

    INSERT INTO ChiTietPhieuMuon (MaPhieu, MaSach, HanTra, NgayTra, TienPhat, TrangThaiTra, NguoiNhanTra) VALUES
    (1, 3,  DATEADD(DAY,14,DATEADD(MONTH,-5,GETDATE())), DATEADD(DAY,10,DATEADD(MONTH,-5,GETDATE())), 0,     N'BinhThuong', 'thuthu'),
    (1, 5,  DATEADD(DAY,14,DATEADD(MONTH,-5,GETDATE())), DATEADD(DAY,12,DATEADD(MONTH,-5,GETDATE())), 0,     N'BinhThuong', 'thuthu'),
    (2, 1,  DATEADD(DAY,14,DATEADD(MONTH,-4,GETDATE())), DATEADD(DAY,13,DATEADD(MONTH,-4,GETDATE())), 0,     N'BinhThuong', 'thuthu'),
    (2, 6,  DATEADD(DAY,14,DATEADD(MONTH,-4,GETDATE())), DATEADD(DAY,16,DATEADD(MONTH,-4,GETDATE())), 10000, N'BinhThuong', 'thuthu'),
    (3, 9,  DATEADD(DAY,14,DATEADD(MONTH,-3,GETDATE())), DATEADD(DAY,11,DATEADD(MONTH,-3,GETDATE())), 0,     N'BinhThuong', 'admin'),
    (4, 5,  DATEADD(DAY,14,DATEADD(MONTH,-2,GETDATE())), DATEADD(DAY,14,DATEADD(MONTH,-2,GETDATE())), 0,     N'BinhThuong', 'thuthu'),
    (5, 1,  DATEADD(DAY,-6,GETDATE()),  NULL, 0, NULL, NULL),
    (5, 7,  DATEADD(DAY,-6,GETDATE()),  NULL, 0, NULL, NULL),
    (6, 5,  DATEADD(DAY,11,GETDATE()),  NULL, 0, NULL, NULL),
    (7, 9,  DATEADD(DAY,13,GETDATE()),  NULL, 0, NULL, NULL),
    (7, 10, DATEADD(DAY,13,GETDATE()),  NULL, 0, NULL, NULL);
END
GO
