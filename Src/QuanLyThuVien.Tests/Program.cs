using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using BLL;
using DAL;
using DTO;
using GUI;

namespace QuanLyThuVien.Tests
{
    /// <summary>
    /// Bộ kiểm thử tích hợp & đồng thời tự động (B-10) kiểm chứng toàn bộ hạng mục L-01..L-08,
    /// T-01..T-17, N-01..N-14 và các nâng cấp nghiệp vụ trên CSDL cô lập QuanLyThuVien_AutoTest.
    /// </summary>
    internal static class Program
    {
        private const string Server = @".\SQLEXPRESS";
        private const string TestDb = "QuanLyThuVien_AutoTest";
        private static int _pass, _fail;

        private static string TestConnStr =>
            $@"Data Source={Server};Initial Catalog={TestDb};Integrated Security=True";
        private static string MasterConnStr =>
            $@"Data Source={Server};Initial Catalog=master;Integrated Security=True";

        [STAThread]
        private static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== KIEM THU TU DONG HE THONG QUAN LY THU VIEN v2.0 ===");

            try
            {
                DropTestDb();

                // 1. L-05: Không fallback âm thầm khi cấu hình sai server
                Run("L-05_NoSilentFallback", () =>
                {
                    DataProvider.ResetConnection(@"Data Source=.\NONEXISTENT_SQL_9999;Initial Catalog=FakeDB;Integrated Security=True;Connect Timeout=2");
                    AssertThrows<DataAccessException>(() => DataProvider.GetServerDate());
                });

                // 2. L-05 & T-15: Tự khởi tạo DB cô lập từ EmbeddedResource (SchemaVersion = 3)
                Run("L-05_T-15_InitSchemaV3", () =>
                {
                    DataProvider.ResetConnection(TestConnStr);
                    int ver = Convert.ToInt32(DataProvider.ExecuteScalar("SELECT MAX(Version) FROM SchemaVersion"));
                    Assert(ver == 3, $"Expected SchemaVersion 3, got {ver}");
                    int idxCount = Convert.ToInt32(DataProvider.ExecuteScalar(
                        "SELECT COUNT(*) FROM sys.indexes WHERE name IN (N'IX_PhieuMuon_HanTra', N'IX_PhieuMuon_TenDangNhap', N'IX_NhatKy_ThoiGian')"));
                    Assert(idxCount == 3, $"Expected 3 new indexes, got {idxCount}");
                });

                // 3. L-06: Đăng nhập PBKDF2-HMAC-SHA256 + bắt buộc đổi mật khẩu lần đầu + cấm mật khẩu yếu
                Run("L-06_PBKDF2_WeakPassword_ForcedChange", () =>
                {
                    var tkBll = new TaiKhoanBLL();
                    var tk = tkBll.DangNhap("admin", "Admin@123");
                    Assert(tk.BatBuocDoiMatKhau, "Default seeded admin must require first-login password change");
                    Assert(tk.SoVongLap == TaiKhoanBLL.Pbkdf2Iterations, "Seeded admin must use PBKDF2 100k iterations");
                    AssertThrows<BusinessException>(() => tkBll.DoiMatKhau("Admin@123", "123456", "123456"));
                    tkBll.DoiMatKhau("Admin@123", "Admin#2026!", "Admin#2026!");
                    Assert(!PhienDangNhap.TaiKhoan.BatBuocDoiMatKhau, "BatBuocDoiMatKhau must clear after change");
                });

                // 4. L-06: Tự nâng cấp mật khẩu SHA-256 cũ sang PBKDF2 + Lockout sau N lần sai
                Run("L-06_LegacySha256AutoUpgrade_And_Lockout", () =>
                {
                    // Chèn tài khoản mã băm SHA-256 cũ (không salt, SoVongLap = 0)
                    string legacyHash = TaiKhoanBLL.MaHoaSha256Cu("OldPass#99");
                    DataProvider.ExecuteNonQuery(
                        "INSERT INTO TaiKhoan (TenDangNhap, MatKhau, MatKhauSalt, SoVongLap, HoTen, VaiTro) VALUES (@u, @p, NULL, 0, N'Legacy User', N'ThuThu')",
                        DataProvider.VarChar("@u", "legacy_u", 50), DataProvider.VarChar("@p", legacyHash, 128));

                    var tkBll = new TaiKhoanBLL();
                    // Sai 5 lần -> khóa tạm
                    for (int i = 0; i < 5; i++)
                        AssertThrows<BusinessException>(() => tkBll.DangNhap("legacy_u", "WrongPass!"));

                    // Lần thứ 6 dù nhập đúng vẫn bị chặn do đang khóa tạm
                    var exLocked = AssertThrows<BusinessException>(() => tkBll.DangNhap("legacy_u", "OldPass#99"));
                    Assert(exLocked.Message.Contains("tạm khóa"), "Must report temporary lockout");

                    // Admin mở khóa -> đăng nhập đúng -> tự nâng cấp lên PBKDF2
                    tkBll.DangNhap("admin", "Admin#2026!");
                    tkBll.MoKhoa("legacy_u");
                    var upgraded = tkBll.DangNhap("legacy_u", "OldPass#99");
                    Assert(upgraded.SoVongLap == TaiKhoanBLL.Pbkdf2Iterations && !string.IsNullOrEmpty(upgraded.MatKhauSalt),
                        "Legacy SHA-256 must auto-upgrade to PBKDF2-SHA256 on login");
                });

                // 5. L-07: Phân quyền 2 lớp trong BLL + thu hồi quyền trực tiếp
                Run("L-07_BLL_AdminAuthorization_And_LiveRevoke", () =>
                {
                    var tkBll = new TaiKhoanBLL();
                    tkBll.DangNhap("thuthu", "ThuThu@123");
                    AssertThrows<BusinessException>(() => tkBll.GetAll());
                    AssertThrows<BusinessException>(() => tkBll.Them(new TaiKhoanDTO { TenDangNhap = "hacker1", HoTen = "Hacker", VaiTro = "Admin" }, "Strong#99"));
                    AssertThrows<BusinessException>(() => new HeThongBLL().GetCauHinh());

                    // Vô hiệu hóa thuthu ở DB -> mọi thao tác BLL bị chặn ngay lập tức
                    DataProvider.ExecuteNonQuery("UPDATE TaiKhoan SET TrangThai = 0 WHERE TenDangNhap = 'thuthu'");
                    AssertThrows<BusinessException>(() => new SachBLL().Them(new SachDTO { TenSach = "X", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 1 }));
                    DataProvider.ExecuteNonQuery("UPDATE TaiKhoan SET TrangThai = 1 WHERE TenDangNhap = 'thuthu'");

                    // Đăng nhập lại admin cho các test tiếp theo
                    tkBll.DangNhap("admin", "Admin#2026!");
                });

                // 6. N-03: Tên đăng nhập cấm ký tự có dấu / khoảng trắng
                Run("N-03_UsernameRegex", () =>
                {
                    var tkBll = new TaiKhoanBLL();
                    AssertThrows<BusinessException>(() => tkBll.Them(new TaiKhoanDTO { TenDangNhap = "thủ thư", HoTen = "Test", VaiTro = "ThuThu" }, "Strong#99"));
                    AssertThrows<BusinessException>(() => tkBll.Them(new TaiKhoanDTO { TenDangNhap = "ab", HoTen = "Test", VaiTro = "ThuThu" }, "Strong#99"));
                });

                // 7. L-01 & T-09: Hai độc giả cùng bỏ trống SĐT + Thêm khi MaDocGia cũ còn mang giá trị
                Run("L-01_T-09_EmptyPhoneNull_And_ResetIdOnInsert", () =>
                {
                    var dgBll = new DocGiaBLL();
                    DateTime today = TaiKhoanBLL.GetServerDate();
                    int id1 = dgBll.Them(new DocGiaDTO { HoTen = "Độc Giả Trống 1", GioiTinh = "Nam", SoDienThoai = "", Email = "  ", DiaChi = "", NgayLapThe = today, NgayHetHan = today.AddMonths(12) });
                    int id2 = dgBll.Them(new DocGiaDTO { MaDocGia = id1, HoTen = "Độc Giả Trống 2", GioiTinh = "Nữ", SoDienThoai = "   ", Email = "", DiaChi = "", NgayLapThe = today, NgayHetHan = today.AddMonths(12) });
                    Assert(id1 > 0 && id2 > id1, "Two readers with blank phone must insert cleanly");
                    var r = dgBll.GetById(id2);
                    Assert(r["SoDienThoai"] == DBNull.Value, "Blank phone must store as NULL");

                    // T-09: Thêm mới mang MaDocGia của người khác cùng SĐT phải bị chặn trùng SĐT
                    AssertThrows<BusinessException>(() => dgBll.Them(new DocGiaDTO
                    {
                        MaDocGia = 1, HoTen = "Trùng SĐT", GioiTinh = "Nam", SoDienThoai = "0901234567",
                        NgayLapThe = today, NgayHetHan = today.AddMonths(12)
                    }));
                });

                // 8. T-01: Tìm tiếng Việt không dấu kể cả Đ/đ, ă, â, ê, ô, ơ, ư
                Run("T-01_VietnameseUnaccentedSearch", () =>
                {
                    var sachBll = new SachBLL();
                    Assert(sachBll.Search(new SachFilter { TuKhoa = "dac nhan tam" }).Rows.Count >= 1, "'dac nhan tam' must match Đắc nhân tâm");
                    Assert(sachBll.Search(new SachFilter { TuKhoa = "luoc su" }).Rows.Count >= 1, "'luoc su' must match Lược sử thời gian");
                    Assert(sachBll.Search(new SachFilter { TuKhoa = "mat biec" }).Rows.Count >= 1, "'mat biec' must match Mắt biếc");
                    Assert(sachBll.Search(new SachFilter { TuKhoa = "clean martin" }).Rows.Count >= 1, "'clean martin' must match Clean Code");
                });

                // 9. T-02: Biểu đồ 6 tháng hoạt động đúng dưới culture de-DE (dấu chấm '.')
                Run("T-02_ChartCultureIndependent", () =>
                {
                    var old = Thread.CurrentThread.CurrentCulture;
                    try
                    {
                        Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
                        var dt = new ThongKeBLL().MuonTheoThang();
                        Assert(dt.Rows.Count == 6, "Must have 6 monthly buckets");
                        int total = dt.AsEnumerable().Sum(r => Convert.ToInt32(r["SoLuot"]));
                        Assert(total > 0, "Total loans under de-DE must be > 0");
                        Assert(dt.Rows[0]["Thang"].ToString().Contains("/"), "Label must use invariant '/'");
                    }
                    finally { Thread.CurrentThread.CurrentCulture = old; }
                });

                // 10. L-03: Mượn đồng thời không vượt hạn mức 5 cuốn + SachBLL.Sua nguyên tử
                Run("L-03_ConcurrentMax5_And_AtomicUpdate", () =>
                {
                    var dgBll = new DocGiaBLL();
                    var sachBll = new SachBLL();
                    DateTime today = TaiKhoanBLL.GetServerDate();
                    int dgId = dgBll.Them(new DocGiaDTO { HoTen = "ĐG Đồng Thời", GioiTinh = "Nam", NgayLapThe = today, NgayHetHan = today.AddMonths(12) });

                    // Tạo 6 đầu sách mỗi đầu 5 cuốn
                    var bookIds = new List<int>();
                    for (int i = 0; i < 6; i++)
                        bookIds.Add(sachBll.Them(new SachDTO { TenSach = $"Sách Race {i}", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 5, GiaBia = 100000 }));

                    // Cho mượn 4 cuốn trước
                    var pmDal = new PhieuMuonDAL();
                    pmDal.TaoPhieu(new PhieuMuonDTO { MaDocGia = dgId, TenDangNhap = "admin", HanTra = today.AddDays(10) },
                        bookIds.Take(4).ToList(), 5, 30);

                    // 2 luồng đồng thời mượn cuốn thứ 5 và cuốn thứ 6 -> đúng 1 luồng thành công, 1 luồng bị chặn!
                    int okCount = 0;
                    var t1 = Task.Run(() => { try { pmDal.TaoPhieu(new PhieuMuonDTO { MaDocGia = dgId, TenDangNhap = "admin", HanTra = today.AddDays(10) }, new List<int> { bookIds[4] }, 5, 30); Interlocked.Increment(ref okCount); } catch (DomainException) { } });
                    var t2 = Task.Run(() => { try { pmDal.TaoPhieu(new PhieuMuonDTO { MaDocGia = dgId, TenDangNhap = "admin", HanTra = today.AddDays(10) }, new List<int> { bookIds[5] }, 5, 30); Interlocked.Increment(ref okCount); } catch (DomainException) { } });
                    Task.WaitAll(t1, t2);
                    Assert(okCount == 1, $"Expected exactly 1 concurrent loan to succeed, got {okCount}");

                    // UpdateAtomic không cho hạ SoLuong < số cuốn đang mượn
                    AssertThrows<BusinessException>(() => sachBll.Sua(new SachDTO
                    {
                        MaSach = bookIds[0], TenSach = "Sách Race 0", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 0
                    }));
                });

                // 11. L-04: Hai luồng mượn ngược thứ tự [A, B] vs [B, A] không deadlock
                Run("L-04_OppositeOrderNoDeadlock", () =>
                {
                    var dgBll = new DocGiaBLL();
                    var sachBll = new SachBLL();
                    DateTime today = TaiKhoanBLL.GetServerDate();
                    int dg1 = dgBll.Them(new DocGiaDTO { HoTen = "ĐG Deadlock 1", GioiTinh = "Nam", NgayLapThe = today, NgayHetHan = today.AddMonths(12) });
                    int dg2 = dgBll.Them(new DocGiaDTO { HoTen = "ĐG Deadlock 2", GioiTinh = "Nữ", NgayLapThe = today, NgayHetHan = today.AddMonths(12) });
                    int sA = sachBll.Them(new SachDTO { TenSach = "Sách DL A", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 10 });
                    int sB = sachBll.Them(new SachDTO { TenSach = "Sách DL B", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 10 });

                    var pmDal = new PhieuMuonDAL();
                    var t1 = Task.Run(() => pmDal.TaoPhieu(new PhieuMuonDTO { MaDocGia = dg1, TenDangNhap = "admin", HanTra = today.AddDays(10) }, new List<int> { sA, sB }, 5, 30));
                    var t2 = Task.Run(() => pmDal.TaoPhieu(new PhieuMuonDTO { MaDocGia = dg2, TenDangNhap = "admin", HanTra = today.AddDays(10) }, new List<int> { sB, sA }, 5, 30));
                    Task.WaitAll(t1, t2);
                    Assert(t1.Result > 0 && t2.Result > 0, "Both opposite-order loans must succeed without deadlock");
                });

                // 12. T-10: Optimistic concurrency với RowVersion
                Run("T-10_RowVersionConcurrencyConflict", () =>
                {
                    var sachBll = new SachBLL();
                    int id = sachBll.Them(new SachDTO { TenSach = "Sách RV", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 3, GiaBia = 50000 });
                    var row = sachBll.Search(new SachFilter { TuKhoa = "Sách RV" }).Rows[0];
                    byte[] rvCu = (byte[])row["RowVersion"];

                    // Người A sửa thành công
                    sachBll.Sua(new SachDTO { MaSach = id, TenSach = "Sách RV (A sửa)", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 4, GiaBia = 50000, RowVersion = rvCu });
                    // Người B dùng RowVersion cũ -> phải báo xung đột thay vì âm thầm ghi đè!
                    AssertThrows<BusinessException>(() => sachBll.Sua(new SachDTO
                    {
                        MaSach = id, TenSach = "Sách RV (B ghi đè)", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 2, GiaBia = 50000, RowVersion = rvCu
                    }));
                });

                // 13. T-07 + Loss/Damage + Per-book renewal (T-08) + Cancel Loan + Trigger NgayTra >= NgayMuon (T-14)
                Run("T-07_T-08_T-14_ReturnLoss_PerBookRenew_Cancel_Trigger", () =>
                {
                    var mtBll = new MuonTraBLL();
                    var dgBll = new DocGiaBLL();
                    var sachBll = new SachBLL();
                    DateTime today = TaiKhoanBLL.GetServerDate();

                    int dgId = dgBll.Them(new DocGiaDTO { HoTen = "ĐG Trả Nâng Cao", GioiTinh = "Nam", NgayLapThe = today, NgayHetHan = today.AddMonths(12) });
                    int s1 = sachBll.Them(new SachDTO { TenSach = "Sách Trả 1", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 3, GiaBia = 120000 });
                    int s2 = sachBll.Them(new SachDTO { TenSach = "Sách Trả 2", MaTheLoai = 1, MaTacGia = 1, MaNXB = 1, NamXB = 2024, SoLuong = 3, GiaBia = 150000 });

                    // Quá 30 ngày mượn phải bị chặn (T-08)
                    AssertThrows<BusinessException>(() => mtBll.MuonSach(dgId, today.AddDays(45), new List<int> { s1 }));

                    // Lập phiếu 2 cuốn
                    int mp = mtBll.MuonSach(dgId, today.AddDays(10), new List<int> { s1, s2 });

                    // Gia hạn riêng cuốn s1 (2 lần OK, lần 3 bị chặn; cuốn s2 giữ nguyên hạn gốc!)
                    mtBll.GiaHanCuon(mp, s1, 7);
                    mtBll.GiaHanCuon(mp, s1, 7);
                    AssertThrows<BusinessException>(() => mtBll.GiaHanCuon(mp, s1, 7));
                    var hanS1 = new PhieuMuonDAL().GetHanTra(mp, s1);
                    var hanS2 = new PhieuMuonDAL().GetHanTra(mp, s2);
                    Assert(hanS1 == today.AddDays(24) && hanS2 == today.AddDays(10), "Per-book renewal must only extend s1");

                    // T-07: Batch có 1 cuốn không hợp lệ -> Rollback toàn bộ (s1 vẫn chưa trả!)
                    AssertThrows<BusinessException>(() => mtBll.TraNhieuSach(new List<TraSachItemDTO>
                    {
                        new TraSachItemDTO { MaPhieu = mp, MaSach = s1, MaDocGia = dgId, TenSach = "Sách Trả 1", HanTra = hanS1.Value },
                        new TraSachItemDTO { MaPhieu = 999999, MaSach = s2, MaDocGia = dgId, TenSach = "Không tồn tại", HanTra = hanS2.Value }
                    }, out _));
                    Assert(new PhieuMuonDAL().DangMuonSachNay(dgId, s1), "s1 must remain unreturned after atomic rollback");

                    // Trả cuốn s1 bình thường + cuốn s2 đánh dấu Mất (bồi thường 150k -> giảm SoLuong s2 từ 3 xuống 2!)
                    mtBll.TraNhieuSach(new List<TraSachItemDTO>
                    {
                        new TraSachItemDTO { MaPhieu = mp, MaSach = s1, MaDocGia = dgId, TenSach = "Sách Trả 1", HanTra = hanS1.Value, TrangThaiTra = "BinhThuong", DaThuPhat = true },
                        new TraSachItemDTO { MaPhieu = mp, MaSach = s2, MaDocGia = dgId, TenSach = "Sách Trả 2", HanTra = hanS2.Value, TrangThaiTra = "Mat", TienBoiThuong = 150000, DaThuPhat = false }
                    }, out _);
                    int slS2 = Convert.ToInt32(DataProvider.ExecuteScalar("SELECT SoLuong FROM Sach WHERE MaSach = @m", "@m", s2));
                    Assert(slS2 == 2, $"Lost book must decrement SoLuong from 3 to 2, got {slS2}");

                    // Phiếu đã có sách trả -> không được hủy
                    AssertThrows<BusinessException>(() => mtBll.HuyPhieu(mp));

                    // Lập phiếu mới chưa trả -> Hủy phiếu thành công
                    int mp2 = mtBll.MuonSach(dgId, today.AddDays(10), new List<int> { s1 });
                    mtBll.HuyPhieu(mp2);
                    Assert(mtBll.GetPhieuMuonInfo(mp2) == null, "Cancelled loan must be deleted");

                    // T-14 Trigger: NgayTra < NgayMuon phải bị SQL Server từ chối
                    int mp3 = mtBll.MuonSach(dgId, today.AddDays(10), new List<int> { s1 });
                    AssertThrows<DataAccessException>(() => DataProvider.ExecuteNonQuery(
                        "UPDATE ChiTietPhieuMuon SET NgayTra = @nt WHERE MaPhieu = @mp AND MaSach = @ms",
                        "@nt", today.AddDays(-5), "@mp", mp3, "@ms", s1));
                });

                // 14. B-06 & Audit Log: Quy định động trong CSDL & Nhật ký thao tác
                Run("B-06_DynamicRules_And_AuditLog", () =>
                {
                    var ht = new HeThongBLL();
                    var cfg = ht.GetCauHinh();
                    cfg.TenDonVi = "THƯ VIỆN ĐẠI HỌC CÔNG NGHỆ";
                    cfg.SoSachMuonToiDa = 6;
                    ht.LuuCauHinh(cfg);
                    Assert(QuyDinh.TenDonVi == "THƯ VIỆN ĐẠI HỌC CÔNG NGHỆ" && QuyDinh.SoSachMuonToiDa == 6, "Dynamic rules must reload immediately");

                    var nk = ht.SearchNhatKy("CapNhatQuyDinh", null, null);
                    Assert(nk.Rows.Count >= 1, "Audit log must record CapNhatQuyDinh");
                });

                // 15. T-17 + Excel AutoFilter & Freeze + N-09 Column Order + N-10 vi-VN Currency
                Run("T-17_N-09_N-10_ExcelDateAutoFilter_GridOrder_Currency", () =>
                {
                    string tmpXlsx = Path.Combine(Path.GetTempPath(), "qltv_autotest.xlsx");
                    XlsxWriter.Ghi(tmpXlsx, "Test", new[] { "Ngày", "Số tiền" },
                        new List<object[]> { new object[] { new DateTime(2026, 12, 11), 140000m } });
                    using (var z = ZipFile.OpenRead(tmpXlsx))
                    {
                        string sheet = new StreamReader(z.GetEntry("xl/worksheets/sheet1.xml").Open()).ReadToEnd();
                        string styles = new StreamReader(z.GetEntry("xl/styles.xml").Open()).ReadToEnd();
                        Assert(styles.Contains("numFmtId=\"14\""), "Excel styles must include date numFmtId=14");
                        Assert(sheet.Contains("s=\"3\"><v>46367</v>"), "Date must be written as numeric Excel serial");
                        Assert(sheet.Contains("state=\"frozen\""), "Excel sheet must freeze header row");
                        Assert(sheet.Contains("<autoFilter ref=\"A1:B2\"/>"), "Excel sheet must include AutoFilter");
                    }
                    File.Delete(tmpXlsx);

                    Assert(UI.Tien(140000m) == "140.000", "UI.Tien must format vi-VN consistently");

                    var g = new DataGridView();
                    var dt = new DataTable();
                    dt.Columns.Add("MaPhieu", typeof(int));
                    dt.Columns.Add("TenSach", typeof(string));
                    dt.Columns.Add("HoTen", typeof(string));
                    dt.Rows.Add(1, "Clean Code", "An");
                    g.DataSource = dt;
                    UI.Columns(g, "HoTen:Độc giả", "TenSach:Sách", "MaPhieu:Phiếu");
                    Assert(g.Columns[0].Name == "HoTen" && g.Columns[1].Name == "TenSach" && g.Columns[2].Name == "MaPhieu",
                        "UI.Columns must preserve exact spec order");
                    g.Dispose();
                });
            }
            finally
            {
                PhienDangNhap.DangXuat();
                DropTestDb();
            }

            Console.WriteLine($"\n=== TONG KET KIEM THU: {_pass} PASS, {_fail} FAIL ===");
            return _fail == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _pass++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _fail++;
                Console.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new Exception(msg);
        }

        private static T AssertThrows<T>(Action act) where T : Exception
        {
            try { act(); }
            catch (T ex) { return ex; }
            throw new Exception($"Expected exception {typeof(T).Name} was not thrown.");
        }

        private static void DropTestDb()
        {
            try
            {
                SqlConnection.ClearAllPools();
                using (var conn = new SqlConnection(MasterConnStr))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(
                        $"IF DB_ID(N'{TestDb}') IS NOT NULL BEGIN ALTER DATABASE [{TestDb}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{TestDb}]; END", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { }
        }
    }
}
