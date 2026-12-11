/* =========================================================================
   01_schema.sql — Khởi tạo & nâng cấp an toàn lược đồ CSDL QuanLyThuVien (v3)
   Đặc tính: Idempotent (chạy lại nhiều lần KHÔNG làm mất dữ liệu hiện có).
   Đây là nguồn lược đồ duy nhất (được nhúng EmbeddedResource trong DAL.dll).
   ========================================================================= */

/* ---------- Bảng theo dõi phiên bản lược đồ ---------- */
IF OBJECT_ID(N'SchemaVersion', N'U') IS NULL
BEGIN
    CREATE TABLE SchemaVersion (
        Version     INT           PRIMARY KEY,
        AppliedAt   DATETIME      NOT NULL DEFAULT GETDATE(),
        Description NVARCHAR(200) NOT NULL
    );
END
GO

/* ---------- Tài khoản (L-06 PBKDF2 + Lockout + Forced Change, Soft-disable, T-10 RowVersion) ---------- */
IF OBJECT_ID(N'TaiKhoan', N'U') IS NULL
BEGIN
    CREATE TABLE TaiKhoan (
        TenDangNhap       VARCHAR(50)   PRIMARY KEY,
        MatKhau           VARCHAR(128)  NOT NULL,              -- PBKDF2-HMAC-SHA256 (Base64) hoặc SHA-256 cũ (tự nâng cấp)
        MatKhauSalt       VARCHAR(64)   NULL,                  -- Salt ngẫu nhiên 16 byte (Base64)
        SoVongLap         INT           NOT NULL DEFAULT 0,    -- 0 = SHA-256 cũ; >= 100000 = PBKDF2-HMAC-SHA256
        HoTen             NVARCHAR(100) NOT NULL,
        VaiTro            NVARCHAR(20)  NOT NULL DEFAULT N'ThuThu'
                          CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN (N'Admin', N'ThuThu')),
        SoLanSai          INT           NOT NULL DEFAULT 0,
        KhoaDen           DATETIME      NULL,
        BatBuocDoiMatKhau BIT           NOT NULL DEFAULT 0,
        TrangThai         BIT           NOT NULL DEFAULT 1,    -- 1 = Hoạt động, 0 = Vô hiệu hóa
        RowVersion        ROWVERSION    NOT NULL
    );
END
GO

/* ---------- Danh mục ---------- */
IF OBJECT_ID(N'TheLoai', N'U') IS NULL
BEGIN
    CREATE TABLE TheLoai (
        MaTheLoai  INT IDENTITY(1,1) PRIMARY KEY,
        TenTheLoai NVARCHAR(100) NOT NULL UNIQUE
    );
END
GO

IF OBJECT_ID(N'TacGia', N'U') IS NULL
BEGIN
    CREATE TABLE TacGia (
        MaTacGia  INT IDENTITY(1,1) PRIMARY KEY,
        TenTacGia NVARCHAR(100) NOT NULL UNIQUE
    );
END
GO

IF OBJECT_ID(N'NhaXuatBan', N'U') IS NULL
BEGIN
    CREATE TABLE NhaXuatBan (
        MaNXB  INT IDENTITY(1,1) PRIMARY KEY,
        TenNXB NVARCHAR(100) NOT NULL UNIQUE
    );
END
GO

/* ---------- Sách (GiaBia, TrangThai, RowVersion) ---------- */
IF OBJECT_ID(N'Sach', N'U') IS NULL
BEGIN
    CREATE TABLE Sach (
        MaSach     INT IDENTITY(1,1) PRIMARY KEY,
        TenSach    NVARCHAR(200) NOT NULL,
        MaTheLoai  INT NOT NULL REFERENCES TheLoai(MaTheLoai),
        MaTacGia   INT NOT NULL REFERENCES TacGia(MaTacGia),
        MaNXB      INT NOT NULL REFERENCES NhaXuatBan(MaNXB),
        NamXB      INT NOT NULL CONSTRAINT CK_Sach_NamXB CHECK (NamXB >= 1000 AND NamXB <= 2100),
        SoLuong    INT NOT NULL CONSTRAINT CK_Sach_SoLuong CHECK (SoLuong >= 0),
        GiaBia     DECIMAL(18,0) NOT NULL DEFAULT 0 CONSTRAINT CK_Sach_GiaBia CHECK (GiaBia >= 0),
        TrangThai  BIT NOT NULL DEFAULT 1,
        RowVersion ROWVERSION NOT NULL
    );
END
GO

/* ---------- Độc giả (TrangThai, RowVersion) ---------- */
IF OBJECT_ID(N'DocGia', N'U') IS NULL
BEGIN
    CREATE TABLE DocGia (
        MaDocGia    INT IDENTITY(1,1) PRIMARY KEY,
        HoTen       NVARCHAR(100) NOT NULL,
        NgaySinh    DATE NULL,
        GioiTinh    NVARCHAR(5)   NOT NULL DEFAULT N'Nam'
                    CONSTRAINT CK_DocGia_GioiTinh CHECK (GioiTinh IN (N'Nam', N'Nữ')),
        DiaChi      NVARCHAR(200) NULL,
        SoDienThoai VARCHAR(15)   NULL,
        Email       VARCHAR(100)  NULL,
        NgayLapThe  DATE NOT NULL DEFAULT GETDATE(),
        NgayHetHan  DATE NOT NULL,
        TrangThai   BIT NOT NULL DEFAULT 1,
        RowVersion  ROWVERSION NOT NULL,
        CONSTRAINT CK_DocGia_HanThe CHECK (NgayHetHan > NgayLapThe)
    );
END
GO

/* ---------- Mượn / trả ---------- */
IF OBJECT_ID(N'PhieuMuon', N'U') IS NULL
BEGIN
    CREATE TABLE PhieuMuon (
        MaPhieu     INT IDENTITY(1,1) PRIMARY KEY,
        MaDocGia    INT NOT NULL REFERENCES DocGia(MaDocGia),
        TenDangNhap VARCHAR(50) NOT NULL REFERENCES TaiKhoan(TenDangNhap),
        NgayMuon    DATE NOT NULL DEFAULT GETDATE(),
        HanTra      DATE NOT NULL,
        SoLanGiaHan INT  NOT NULL DEFAULT 0
                    CONSTRAINT CK_PhieuMuon_SoLanGiaHan CHECK (SoLanGiaHan >= 0),
        CONSTRAINT CK_PhieuMuon_HanTra CHECK (HanTra >= NgayMuon)
    );
END
GO

IF OBJECT_ID(N'ChiTietPhieuMuon', N'U') IS NULL
BEGIN
    CREATE TABLE ChiTietPhieuMuon (
        MaPhieu       INT NOT NULL REFERENCES PhieuMuon(MaPhieu),
        MaSach        INT NOT NULL REFERENCES Sach(MaSach),
        HanTra        DATE NULL,                               -- Gia hạn riêng từng cuốn (NULL => dùng PhieuMuon.HanTra)
        SoLanGiaHan   INT NOT NULL DEFAULT 0
                      CONSTRAINT CK_CTPM_SoLanGiaHan CHECK (SoLanGiaHan >= 0),
        NgayTra       DATE NULL,
        TienPhat      DECIMAL(18,0) NOT NULL DEFAULT 0
                      CONSTRAINT CK_ChiTietPhieuMuon_TienPhat CHECK (TienPhat >= 0),
        TrangThaiTra  NVARCHAR(20) NULL
                      CONSTRAINT CK_CTPM_TrangThaiTra CHECK (TrangThaiTra IS NULL OR TrangThaiTra IN (N'BinhThuong', N'Hong', N'Mat')),
        TienBoiThuong DECIMAL(18,0) NOT NULL DEFAULT 0
                      CONSTRAINT CK_CTPM_TienBoiThuong CHECK (TienBoiThuong >= 0),
        DaThuPhat     BIT NOT NULL DEFAULT 1,
        NguoiNhanTra  VARCHAR(50) NULL REFERENCES TaiKhoan(TenDangNhap),
        PRIMARY KEY (MaPhieu, MaSach)
    );
END
GO

/* ---------- Bảng cấu hình quy định động (B-06, N-05) ---------- */
IF OBJECT_ID(N'CauHinhQuyDinh', N'U') IS NULL
BEGIN
    CREATE TABLE CauHinhQuyDinh (
        Khoa   VARCHAR(50)   PRIMARY KEY,
        GiaTri NVARCHAR(200) NOT NULL,
        MoTa   NVARCHAR(200) NULL
    );
END
GO

/* ---------- Bảng nhật ký thao tác (Audit Log) ---------- */
IF OBJECT_ID(N'NhatKy', N'U') IS NULL
BEGIN
    CREATE TABLE NhatKy (
        MaNhatKy    INT IDENTITY(1,1) PRIMARY KEY,
        ThoiGian    DATETIME      NOT NULL DEFAULT GETDATE(),
        TenDangNhap VARCHAR(50)   NULL,
        HanhDong    NVARCHAR(50)  NOT NULL,
        BangDuLieu  NVARCHAR(50)  NOT NULL,
        MaBanGhi    NVARCHAR(50)  NULL,
        ChiTiet     NVARCHAR(500) NULL
    );
END
GO

/* =========================================================================
   Nâng cấp an toàn cho CSDL phiên bản cũ (v1/v2 -> v3)
   ========================================================================= */
-- L-01: chuẩn hóa chuỗi rỗng thành NULL cho SĐT / Email / Địa chỉ
UPDATE DocGia SET SoDienThoai = NULL WHERE LTRIM(RTRIM(ISNULL(SoDienThoai, ''))) = '' AND SoDienThoai IS NOT NULL;
UPDATE DocGia SET Email = NULL       WHERE LTRIM(RTRIM(ISNULL(Email, ''))) = '' AND Email IS NOT NULL;
UPDATE DocGia SET DiaChi = NULL      WHERE LTRIM(RTRIM(ISNULL(DiaChi, N''))) = N'' AND DiaChi IS NOT NULL;
GO

-- L-06 & T-10: mở rộng bảng TaiKhoan
IF COL_LENGTH(N'TaiKhoan', N'MatKhau') < 128
    ALTER TABLE TaiKhoan ALTER COLUMN MatKhau VARCHAR(128) NOT NULL;
IF COL_LENGTH(N'TaiKhoan', N'MatKhauSalt') IS NULL
    ALTER TABLE TaiKhoan ADD MatKhauSalt VARCHAR(64) NULL;
IF COL_LENGTH(N'TaiKhoan', N'SoVongLap') IS NULL
    ALTER TABLE TaiKhoan ADD SoVongLap INT NOT NULL CONSTRAINT DF_TaiKhoan_SoVongLap DEFAULT 0;
IF COL_LENGTH(N'TaiKhoan', N'SoLanSai') IS NULL
    ALTER TABLE TaiKhoan ADD SoLanSai INT NOT NULL CONSTRAINT DF_TaiKhoan_SoLanSai DEFAULT 0;
IF COL_LENGTH(N'TaiKhoan', N'KhoaDen') IS NULL
    ALTER TABLE TaiKhoan ADD KhoaDen DATETIME NULL;
IF COL_LENGTH(N'TaiKhoan', N'BatBuocDoiMatKhau') IS NULL
    ALTER TABLE TaiKhoan ADD BatBuocDoiMatKhau BIT NOT NULL CONSTRAINT DF_TaiKhoan_BatBuocDoiMK DEFAULT 0;
IF COL_LENGTH(N'TaiKhoan', N'TrangThai') IS NULL
    ALTER TABLE TaiKhoan ADD TrangThai BIT NOT NULL CONSTRAINT DF_TaiKhoan_TrangThai DEFAULT 1;
IF COL_LENGTH(N'TaiKhoan', N'RowVersion') IS NULL
    ALTER TABLE TaiKhoan ADD RowVersion ROWVERSION NOT NULL;
GO

-- Sach: GiaBia, TrangThai, RowVersion
IF COL_LENGTH(N'Sach', N'GiaBia') IS NULL
    ALTER TABLE Sach ADD GiaBia DECIMAL(18,0) NOT NULL CONSTRAINT DF_Sach_GiaBia DEFAULT 0;
IF COL_LENGTH(N'Sach', N'TrangThai') IS NULL
    ALTER TABLE Sach ADD TrangThai BIT NOT NULL CONSTRAINT DF_Sach_TrangThai DEFAULT 1;
IF COL_LENGTH(N'Sach', N'RowVersion') IS NULL
    ALTER TABLE Sach ADD RowVersion ROWVERSION NOT NULL;
GO

-- DocGia: TrangThai, RowVersion
IF COL_LENGTH(N'DocGia', N'TrangThai') IS NULL
    ALTER TABLE DocGia ADD TrangThai BIT NOT NULL CONSTRAINT DF_DocGia_TrangThai DEFAULT 1;
IF COL_LENGTH(N'DocGia', N'RowVersion') IS NULL
    ALTER TABLE DocGia ADD RowVersion ROWVERSION NOT NULL;
GO

-- PhieuMuon: SoLanGiaHan
IF COL_LENGTH(N'PhieuMuon', N'SoLanGiaHan') IS NULL
    ALTER TABLE PhieuMuon ADD SoLanGiaHan INT NOT NULL CONSTRAINT DF_PhieuMuon_SoLanGiaHan DEFAULT 0;
GO

-- ChiTietPhieuMuon: HanTra từng cuốn, SoLanGiaHan, TrangThaiTra, TienBoiThuong, DaThuPhat, NguoiNhanTra
IF COL_LENGTH(N'ChiTietPhieuMuon', N'HanTra') IS NULL
    ALTER TABLE ChiTietPhieuMuon ADD HanTra DATE NULL;
IF COL_LENGTH(N'ChiTietPhieuMuon', N'SoLanGiaHan') IS NULL
    ALTER TABLE ChiTietPhieuMuon ADD SoLanGiaHan INT NOT NULL CONSTRAINT DF_CTPM_SoLanGiaHan DEFAULT 0;
IF COL_LENGTH(N'ChiTietPhieuMuon', N'TrangThaiTra') IS NULL
    ALTER TABLE ChiTietPhieuMuon ADD TrangThaiTra NVARCHAR(20) NULL;
IF COL_LENGTH(N'ChiTietPhieuMuon', N'TienBoiThuong') IS NULL
    ALTER TABLE ChiTietPhieuMuon ADD TienBoiThuong DECIMAL(18,0) NOT NULL CONSTRAINT DF_CTPM_TienBoiThuong DEFAULT 0;
IF COL_LENGTH(N'ChiTietPhieuMuon', N'DaThuPhat') IS NULL
    ALTER TABLE ChiTietPhieuMuon ADD DaThuPhat BIT NOT NULL CONSTRAINT DF_CTPM_DaThuPhat DEFAULT 1;
IF COL_LENGTH(N'ChiTietPhieuMuon', N'NguoiNhanTra') IS NULL
    ALTER TABLE ChiTietPhieuMuon ADD NguoiNhanTra VARCHAR(50) NULL REFERENCES TaiKhoan(TenDangNhap);
GO

-- Đồng bộ dữ liệu mặc định cho bản ghi ChiTietPhieuMuon cũ
UPDATE ct SET ct.HanTra = p.HanTra
FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu
WHERE ct.HanTra IS NULL;
UPDATE ChiTietPhieuMuon SET TrangThaiTra = N'BinhThuong'
WHERE NgayTra IS NOT NULL AND TrangThaiTra IS NULL;
UPDATE ct SET ct.NguoiNhanTra = p.TenDangNhap
FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu
WHERE ct.NgayTra IS NOT NULL AND ct.NguoiNhanTra IS NULL;
GO

-- T-14: bổ sung đầy đủ các ràng buộc CHECK
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sach_NamXB')
    ALTER TABLE Sach WITH NOCHECK ADD CONSTRAINT CK_Sach_NamXB CHECK (NamXB >= 1000 AND NamXB <= 2100);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sach_GiaBia')
    ALTER TABLE Sach WITH NOCHECK ADD CONSTRAINT CK_Sach_GiaBia CHECK (GiaBia >= 0);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_DocGia_GioiTinh')
    ALTER TABLE DocGia WITH NOCHECK ADD CONSTRAINT CK_DocGia_GioiTinh CHECK (GioiTinh IN (N'Nam', N'Nữ'));
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_DocGia_HanThe')
    ALTER TABLE DocGia WITH NOCHECK ADD CONSTRAINT CK_DocGia_HanThe CHECK (NgayHetHan > NgayLapThe);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_PhieuMuon_HanTra')
    ALTER TABLE PhieuMuon WITH NOCHECK ADD CONSTRAINT CK_PhieuMuon_HanTra CHECK (HanTra >= NgayMuon);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_PhieuMuon_SoLanGiaHan')
    ALTER TABLE PhieuMuon WITH NOCHECK ADD CONSTRAINT CK_PhieuMuon_SoLanGiaHan CHECK (SoLanGiaHan >= 0);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ChiTietPhieuMuon_TienPhat')
    ALTER TABLE ChiTietPhieuMuon WITH NOCHECK ADD CONSTRAINT CK_ChiTietPhieuMuon_TienPhat CHECK (TienPhat >= 0);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CTPM_SoLanGiaHan')
    ALTER TABLE ChiTietPhieuMuon WITH NOCHECK ADD CONSTRAINT CK_CTPM_SoLanGiaHan CHECK (SoLanGiaHan >= 0);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CTPM_TrangThaiTra')
    ALTER TABLE ChiTietPhieuMuon WITH NOCHECK ADD CONSTRAINT CK_CTPM_TrangThaiTra CHECK (TrangThaiTra IS NULL OR TrangThaiTra IN (N'BinhThuong', N'Hong', N'Mat'));
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CTPM_TienBoiThuong')
    ALTER TABLE ChiTietPhieuMuon WITH NOCHECK ADD CONSTRAINT CK_CTPM_TienBoiThuong CHECK (TienBoiThuong >= 0);
GO

-- T-14: Trigger đảm bảo NgayTra >= PhieuMuon.NgayMuon ở mức CSDL
IF OBJECT_ID(N'TR_ChiTietPhieuMuon_NgayTra', N'TR') IS NOT NULL
    DROP TRIGGER TR_ChiTietPhieuMuon_NgayTra;
GO
CREATE TRIGGER TR_ChiTietPhieuMuon_NgayTra
ON ChiTietPhieuMuon
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN PhieuMuon p ON p.MaPhieu = i.MaPhieu
        WHERE i.NgayTra IS NOT NULL AND i.NgayTra < p.NgayMuon
    )
    BEGIN
        RAISERROR(N'Ngày trả sách không thể nhỏ hơn ngày mượn.', 16, 1);
        ROLLBACK TRANSACTION;
    END
END
GO

/* ---------- Nạp giá trị mặc định cho CauHinhQuyDinh (idempotent) ---------- */
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'SoSachMuonToiDa')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('SoSachMuonToiDa', N'5', N'Số sách tối đa mỗi độc giả được mượn cùng lúc');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'SoNgayMuonMacDinh')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('SoNgayMuonMacDinh', N'14', N'Số ngày mượn mặc định');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'SoNgayMuonToiDa')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('SoNgayMuonToiDa', N'30', N'Số ngày mượn tối đa mỗi phiếu');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'SoNgayGiaHan')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('SoNgayGiaHan', N'7', N'Số ngày cộng thêm mỗi lần gia hạn');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'SoLanGiaHanToiDa')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('SoLanGiaHanToiDa', N'2', N'Số lần gia hạn tối đa');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'TienPhatMoiNgay')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('TienPhatMoiNgay', N'5000', N'Tiền phạt quá hạn mỗi ngày (VNĐ/cuốn)');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'ThoiHanTheThang')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('ThoiHanTheThang', N'12', N'Thời hạn thẻ độc giả (tháng)');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'SoLanSaiToiDa')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('SoLanSaiToiDa', N'5', N'Số lần nhập sai mật khẩu trước khi khóa tạm');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'PhutKhoaTaiKhoan')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('PhutKhoaTaiKhoan', N'15', N'Thời gian khóa tạm tài khoản (phút)');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'TenDonVi')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('TenDonVi', N'THƯ VIỆN TRƯỜNG ĐẠI HỌC', N'Tên đơn vị hiển thị trên phiếu in');
IF NOT EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = 'DiaChiDonVi')
    INSERT INTO CauHinhQuyDinh (Khoa, GiaTri, MoTa) VALUES ('DiaChiDonVi', N'Hệ thống Quản lý Thư viện (.NET)', N'Dòng phụ / địa chỉ đơn vị trên phiếu in');
GO

/* ---------- View tính số lượng còn tự động (cập nhật kèm GiaBia, TrangThai, RowVersion) ---------- */
IF OBJECT_ID(N'vw_Sach', N'V') IS NOT NULL
    DROP VIEW vw_Sach;
GO
CREATE VIEW vw_Sach AS
SELECT s.MaSach, s.TenSach, s.MaTheLoai, tl.TenTheLoai, s.MaTacGia, tg.TenTacGia,
       s.MaNXB, n.TenNXB, s.NamXB, s.SoLuong, s.GiaBia, s.TrangThai, s.RowVersion,
       s.SoLuong - (SELECT COUNT(*) FROM ChiTietPhieuMuon ct
                    WHERE ct.MaSach = s.MaSach AND ct.NgayTra IS NULL) AS SoLuongCon
FROM Sach s
JOIN TheLoai tl   ON tl.MaTheLoai = s.MaTheLoai
JOIN TacGia tg    ON tg.MaTacGia  = s.MaTacGia
JOIN NhaXuatBan n ON n.MaNXB      = s.MaNXB;
GO

/* ---------- Các chỉ mục (Indexes) tối ưu hiệu năng (10 chỉ mục) ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sach_MaTheLoai')
    CREATE NONCLUSTERED INDEX IX_Sach_MaTheLoai ON Sach(MaTheLoai);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sach_MaTacGia')
    CREATE NONCLUSTERED INDEX IX_Sach_MaTacGia ON Sach(MaTacGia);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sach_MaNXB')
    CREATE NONCLUSTERED INDEX IX_Sach_MaNXB ON Sach(MaNXB);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PhieuMuon_MaDocGia')
    CREATE NONCLUSTERED INDEX IX_PhieuMuon_MaDocGia ON PhieuMuon(MaDocGia);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PhieuMuon_TenDangNhap')
    CREATE NONCLUSTERED INDEX IX_PhieuMuon_TenDangNhap ON PhieuMuon(TenDangNhap);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PhieuMuon_NgayMuon')
    CREATE NONCLUSTERED INDEX IX_PhieuMuon_NgayMuon ON PhieuMuon(NgayMuon);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PhieuMuon_HanTra')
    CREATE NONCLUSTERED INDEX IX_PhieuMuon_HanTra ON PhieuMuon(HanTra);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChiTietPhieuMuon_MaSach_NgayTra')
    CREATE NONCLUSTERED INDEX IX_ChiTietPhieuMuon_MaSach_NgayTra ON ChiTietPhieuMuon(MaSach, NgayTra);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DocGia_SoDienThoai')
    CREATE UNIQUE NONCLUSTERED INDEX IX_DocGia_SoDienThoai ON DocGia(SoDienThoai) WHERE SoDienThoai IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NhatKy_ThoiGian')
    CREATE NONCLUSTERED INDEX IX_NhatKy_ThoiGian ON NhatKy(ThoiGian DESC);
GO

IF NOT EXISTS (SELECT 1 FROM SchemaVersion WHERE Version = 2)
    INSERT INTO SchemaVersion (Version, Description) VALUES (2, N'Chuẩn hóa CHECK constraints, SoLanGiaHan, Filtered Unique Phone NULL cleanup');
IF NOT EXISTS (SELECT 1 FROM SchemaVersion WHERE Version = 3)
    INSERT INTO SchemaVersion (Version, Description) VALUES (3, N'Bảo mật PBKDF2/Lockout, RowVersion, TrangThai, CauHinhQuyDinh, NhatKy, sách hỏng/mất, gia hạn từng cuốn');
GO
