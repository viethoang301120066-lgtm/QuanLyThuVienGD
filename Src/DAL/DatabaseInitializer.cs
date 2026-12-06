using System;
using System.Data.SqlClient;
using System.Text.RegularExpressions;

namespace DAL
{
    /// <summary>
    /// Tự động kiểm tra và tạo cơ sở dữ liệu QuanLyThuVien kèm bảng và dữ liệu mẫu nếu chưa tồn tại.
    /// Giúp dự án chạy ngay trên bất kỳ máy nào mà không cần tạo CSDL thủ công.
    /// </summary>
    public static class DatabaseInitializer
    {
        private static bool _initialized = false;
        private static readonly object _lock = new object();

        private static readonly string[] FallbackSources = new[]
        {
            @".\SQLEXPRESS",
            @".",
            @"localhost",
            @"(localdb)\MSSQLLocalDB"
        };

        private const string SchemaAndSeedScript = @"
IF OBJECT_ID(N'TaiKhoan', N'U') IS NULL
BEGIN
    CREATE TABLE TaiKhoan (
        TenDangNhap  VARCHAR(50)   PRIMARY KEY,
        MatKhau      VARCHAR(64)   NOT NULL,
        HoTen        NVARCHAR(100) NOT NULL,
        VaiTro       NVARCHAR(20)  NOT NULL DEFAULT N'ThuThu'
                     CHECK (VaiTro IN (N'Admin', N'ThuThu'))
    );
END
GO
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
IF OBJECT_ID(N'Sach', N'U') IS NULL
BEGIN
    CREATE TABLE Sach (
        MaSach    INT IDENTITY(1,1) PRIMARY KEY,
        TenSach   NVARCHAR(200) NOT NULL,
        MaTheLoai INT NOT NULL REFERENCES TheLoai(MaTheLoai),
        MaTacGia  INT NOT NULL REFERENCES TacGia(MaTacGia),
        MaNXB     INT NOT NULL REFERENCES NhaXuatBan(MaNXB),
        NamXB     INT NOT NULL,
        SoLuong   INT NOT NULL CHECK (SoLuong >= 0)
    );
END
GO
IF OBJECT_ID(N'DocGia', N'U') IS NULL
BEGIN
    CREATE TABLE DocGia (
        MaDocGia    INT IDENTITY(1,1) PRIMARY KEY,
        HoTen       NVARCHAR(100) NOT NULL,
        NgaySinh    DATE NULL,
        GioiTinh    NVARCHAR(5)   NOT NULL DEFAULT N'Nam',
        DiaChi      NVARCHAR(200) NULL,
        SoDienThoai VARCHAR(15)   NULL,
        Email       VARCHAR(100)  NULL,
        NgayLapThe  DATE NOT NULL DEFAULT GETDATE(),
        NgayHetHan  DATE NOT NULL
    );
END
GO
IF OBJECT_ID(N'PhieuMuon', N'U') IS NULL
BEGIN
    CREATE TABLE PhieuMuon (
        MaPhieu     INT IDENTITY(1,1) PRIMARY KEY,
        MaDocGia    INT NOT NULL REFERENCES DocGia(MaDocGia),
        TenDangNhap VARCHAR(50) NOT NULL REFERENCES TaiKhoan(TenDangNhap),
        NgayMuon    DATE NOT NULL DEFAULT GETDATE(),
        HanTra      DATE NOT NULL
    );
END
GO
IF OBJECT_ID(N'ChiTietPhieuMuon', N'U') IS NULL
BEGIN
    CREATE TABLE ChiTietPhieuMuon (
        MaPhieu  INT NOT NULL REFERENCES PhieuMuon(MaPhieu),
        MaSach   INT NOT NULL REFERENCES Sach(MaSach),
        NgayTra  DATE NULL,
        TienPhat DECIMAL(18,0) NOT NULL DEFAULT 0,
        PRIMARY KEY (MaPhieu, MaSach)
    );
END
GO
IF OBJECT_ID(N'vw_Sach', N'V') IS NULL
BEGIN
    EXEC(N'CREATE VIEW vw_Sach AS
    SELECT s.MaSach, s.TenSach, s.MaTheLoai, tl.TenTheLoai, s.MaTacGia, tg.TenTacGia,
           s.MaNXB, n.TenNXB, s.NamXB, s.SoLuong,
           s.SoLuong - (SELECT COUNT(*) FROM ChiTietPhieuMuon ct
                        WHERE ct.MaSach = s.MaSach AND ct.NgayTra IS NULL) AS SoLuongCon
    FROM Sach s
    JOIN TheLoai tl   ON tl.MaTheLoai = s.MaTheLoai
    JOIN TacGia tg    ON tg.MaTacGia  = s.MaTacGia
    JOIN NhaXuatBan n ON n.MaNXB      = s.MaNXB;');
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Sach_MaTheLoai')
    CREATE NONCLUSTERED INDEX IX_Sach_MaTheLoai ON Sach(MaTheLoai);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Sach_MaTacGia')
    CREATE NONCLUSTERED INDEX IX_Sach_MaTacGia ON Sach(MaTacGia);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Sach_MaNXB')
    CREATE NONCLUSTERED INDEX IX_Sach_MaNXB ON Sach(MaNXB);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhieuMuon_MaDocGia')
    CREATE NONCLUSTERED INDEX IX_PhieuMuon_MaDocGia ON PhieuMuon(MaDocGia);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhieuMuon_NgayMuon')
    CREATE NONCLUSTERED INDEX IX_PhieuMuon_NgayMuon ON PhieuMuon(NgayMuon);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChiTietPhieuMuon_MaSach_NgayTra')
    CREATE NONCLUSTERED INDEX IX_ChiTietPhieuMuon_MaSach_NgayTra ON ChiTietPhieuMuon(MaSach, NgayTra);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DocGia_SoDienThoai')
    CREATE UNIQUE NONCLUSTERED INDEX IX_DocGia_SoDienThoai ON DocGia(SoDienThoai) WHERE SoDienThoai IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM TaiKhoan WHERE TenDangNhap = 'admin')
BEGIN
    INSERT INTO TaiKhoan VALUES
    ('admin',  '8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Quản trị viên', N'Admin'),
    ('thuthu', '8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Nguyễn Thị Thủ Thư', N'ThuThu');

    INSERT INTO TheLoai (TenTheLoai) VALUES
    (N'Công nghệ thông tin'), (N'Văn học'), (N'Kinh tế'), (N'Khoa học'), (N'Kỹ năng sống'), (N'Lịch sử - Địa lý');
    INSERT INTO TacGia (TenTacGia) VALUES
    (N'Nguyễn Nhật Ánh'), (N'Robert C. Martin'), (N'Dale Carnegie'), (N'Stephen Hawking'), (N'Phạm Hữu Khang'), (N'Yuval Noah Harari');
    INSERT INTO NhaXuatBan (TenNXB) VALUES
    (N'NXB Trẻ'), (N'NXB Giáo dục'), (N'NXB Tổng hợp TP.HCM'), (N'Prentice Hall'), (N'NXB Lao động'), (N'NXB Thế Giới');

    INSERT INTO Sach (TenSach, MaTheLoai, MaTacGia, MaNXB, NamXB, SoLuong) VALUES
    (N'Mắt biếc',                         2, 1, 1, 2019, 5),
    (N'Cho tôi xin một vé đi tuổi thơ',   2, 1, 1, 2018, 4),
    (N'Clean Code',                       1, 2, 4, 2008, 3),
    (N'Clean Architecture',               1, 2, 4, 2017, 2),
    (N'Đắc nhân tâm',                     5, 3, 3, 2020, 6),
    (N'Lược sử thời gian',                4, 4, 3, 2016, 3),
    (N'Lập trình C# từ cơ bản đến nâng cao', 1, 5, 5, 2021, 4),
    (N'Lập trình SQL Server',             1, 5, 5, 2019, 2),
    (N'Sapiens: Lược sử loài người',      6, 6, 6, 2017, 5),
    (N'Quẳng gánh lo đi và vui sống',     5, 3, 3, 2021, 4);

    INSERT INTO DocGia (HoTen, NgaySinh, GioiTinh, DiaChi, SoDienThoai, Email, NgayLapThe, NgayHetHan) VALUES
    (N'Trần Văn An',   '2003-05-12', N'Nam', N'Quận 1, TP.HCM',  '0901234567', 'an@gmail.com',   DATEADD(MONTH,-6,GETDATE()), DATEADD(MONTH, 6,GETDATE())),
    (N'Lê Thị Bình',   '2004-08-20', N'Nữ',  N'Thủ Đức, TP.HCM', '0912345678', 'binh@gmail.com', DATEADD(MONTH,-3,GETDATE()), DATEADD(MONTH, 9,GETDATE())),
    (N'Phạm Minh Cường','2002-01-03', N'Nam', N'Quận 7, TP.HCM', '0987654321', 'cuong@gmail.com',DATEADD(YEAR,-2,GETDATE()),  DATEADD(DAY,-10,GETDATE())),
    (N'Võ Thu Dung',   '2003-11-30', N'Nữ',  N'Bình Thạnh, TP.HCM','0934567890','dung@gmail.com',DATEADD(MONTH,-1,GETDATE()), DATEADD(MONTH,11,GETDATE())),
    (N'Hoàng Văn Em',  '2001-07-15', N'Nam', N'Tân Bình, TP.HCM', '0978111222', 'em@gmail.com',   DATEADD(MONTH,-4,GETDATE()), DATEADD(MONTH, 8,GETDATE())),
    (N'Nguyễn Mai Phương','2005-02-18',N'Nữ',N'Quận 3, TP.HCM',  '0966333444', 'phuong@gmail.com',DATEADD(MONTH,-2,GETDATE()), DATEADD(MONTH, 10,GETDATE()));

    INSERT INTO PhieuMuon (MaDocGia, TenDangNhap, NgayMuon, HanTra) VALUES
    (1, 'thuthu', DATEADD(MONTH,-5,GETDATE()), DATEADD(DAY,14,DATEADD(MONTH,-5,GETDATE()))),
    (2, 'thuthu', DATEADD(MONTH,-4,GETDATE()), DATEADD(DAY,14,DATEADD(MONTH,-4,GETDATE()))),
    (5, 'admin',  DATEADD(MONTH,-3,GETDATE()), DATEADD(DAY,14,DATEADD(MONTH,-3,GETDATE()))),
    (1, 'thuthu', DATEADD(MONTH,-2,GETDATE()), DATEADD(DAY,14,DATEADD(MONTH,-2,GETDATE()))),
    (2, 'thuthu', DATEADD(DAY,-20,GETDATE()),  DATEADD(DAY,-6,GETDATE())),
    (4, 'admin',  DATEADD(DAY,-3,GETDATE()),   DATEADD(DAY,11,GETDATE())),
    (6, 'thuthu', DATEADD(DAY,-1,GETDATE()),   DATEADD(DAY,13,GETDATE()));

    INSERT INTO ChiTietPhieuMuon (MaPhieu, MaSach, NgayTra, TienPhat) VALUES
    (1, 3, DATEADD(DAY,10,DATEADD(MONTH,-5,GETDATE())), 0),
    (1, 5, DATEADD(DAY,12,DATEADD(MONTH,-5,GETDATE())), 0),
    (2, 1, DATEADD(DAY,13,DATEADD(MONTH,-4,GETDATE())), 0),
    (2, 6, DATEADD(DAY,16,DATEADD(MONTH,-4,GETDATE())), 10000),
    (3, 9, DATEADD(DAY,11,DATEADD(MONTH,-3,GETDATE())), 0),
    (4, 5, DATEADD(DAY,14,DATEADD(MONTH,-2,GETDATE())), 0),
    (5, 1, NULL, 0),
    (5, 7, NULL, 0),
    (6, 5, NULL, 0),
    (7, 9, NULL, 0),
    (7, 10, NULL, 0);
END
";

        public static void EnsureDatabase()
        {
            if (_initialized) return;
            lock (_lock)
            {
                if (_initialized) return;

                // 1. Thử kiểm tra CSDL hiện tại xem đã hoạt động chưa
                try
                {
                    using (var conn = new SqlConnection(DataProvider.ConnectionString))
                    {
                        conn.Open();
                        using (var cmd = new SqlCommand("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'TaiKhoan'", conn))
                        {
                            var res = cmd.ExecuteScalar();
                            if (res != null && Convert.ToInt32(res) > 0)
                            {
                                _initialized = true;
                                return;
                            }
                        }
                    }
                }
                catch
                {
                    // CSDL chưa tồn tại hoặc server cần tìm lại, chuyển sang bước tự tạo
                }

                // 2. Tìm server SQL kết nối được và tự tạo CSDL
                TryInitialize();
                _initialized = true;
            }
        }

        private static void TryInitialize()
        {
            var builder = new SqlConnectionStringBuilder(DataProvider.ConnectionString);
            string configuredSource = builder.DataSource;

            // Danh sách các Data Source cần thử lần lượt
            var sources = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrWhiteSpace(configuredSource))
                sources.Add(configuredSource);
            foreach (var fb in FallbackSources)
            {
                if (!sources.Exists(s => string.Equals(s, fb, StringComparison.OrdinalIgnoreCase)))
                    sources.Add(fb);
            }

            foreach (var src in sources)
            {
                try
                {
                    builder.DataSource = src;
                    builder.InitialCatalog = "master";
                    builder.ConnectTimeout = 3;

                    using (var conn = new SqlConnection(builder.ConnectionString))
                    {
                        conn.Open();

                        // Tạo CSDL QuanLyThuVien nếu chưa có
                        using (var cmd = new SqlCommand(@"
IF DB_ID(N'QuanLyThuVien') IS NULL
BEGIN
    CREATE DATABASE QuanLyThuVien;
END", conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // Kết nối vào QuanLyThuVien để tạo bảng và dữ liệu mẫu
                    builder.InitialCatalog = "QuanLyThuVien";
                    builder.ConnectTimeout = 15;
                    using (var conn = new SqlConnection(builder.ConnectionString))
                    {
                        conn.Open();
                        ExecuteScriptBatches(conn, SchemaAndSeedScript);
                    }

                    // Lưu lại chuỗi kết nối chuẩn đang hoạt động
                    DataProvider.ConnectionString = builder.ConnectionString;
                    return;
                }
                catch
                {
                    // Thử server tiếp theo
                }
            }
        }

        private static void ExecuteScriptBatches(SqlConnection conn, string script)
        {
            var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            foreach (var b in batches)
            {
                string sql = b.Trim();
                if (string.IsNullOrWhiteSpace(sql)) continue;
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
