using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DAL;
using DTO;

namespace BLL
{
    /// <summary>Lỗi nghiệp vụ: GUI chỉ cần bắt và hiển thị Message.</summary>
    public class BusinessException : Exception
    {
        public BusinessException(string message) : base(message) { }
    }

    /// <summary>
    /// Quy định & giới hạn nhập liệu tập trung của thư viện (T-05, T-08, B-06, N-05).
    /// Các tham số nghiệp vụ được đọc động từ bảng CauHinhQuyDinh và tự làm mới khi Admin cập nhật.
    /// </summary>
    public static class QuyDinh
    {
        // Hằng số kỹ thuật khớp lược đồ CSDL (T-05)
        public const int TuoiDocGiaToiThieu = 6;
        public const int NamXuatBanToiThieu = 1000;
        public const int DoDaiMatKhauToiThieu = 6;
        public const int MaxLenTenDangNhap = 50;
        public const int MaxLenHoTen = 100;
        public const int MaxLenTenDanhMuc = 100;
        public const int MaxLenTenSach = 200;
        public const int MaxLenDiaChi = 200;
        public const int MaxLenSoDienThoai = 15;
        public const int MaxLenEmail = 100;
        public const int MaxLenMatKhau = 100;

        private static readonly object _sync = new object();
        private static CauHinhQuyDinhDTO _cache;

        private static CauHinhQuyDinhDTO Current
        {
            get
            {
                if (_cache != null) return _cache;
                lock (_sync)
                {
                    if (_cache == null) _cache = LoadFromDbSafe();
                    return _cache;
                }
            }
        }

        public static void TaiLai()
        {
            lock (_sync) { _cache = LoadFromDbSafe(); }
        }

        public static void XoaCache()
        {
            lock (_sync) { _cache = null; }
        }

        private static CauHinhQuyDinhDTO LoadFromDbSafe()
        {
            var dto = new CauHinhQuyDinhDTO();
            try
            {
                var dict = new HeThongDAL().GetAllQuyDinh();
                if (dict.TryGetValue("SoSachMuonToiDa", out string v) && int.TryParse(v, out int i1) && i1 > 0) dto.SoSachMuonToiDa = i1;
                if (dict.TryGetValue("SoNgayMuonMacDinh", out v) && int.TryParse(v, out int i2) && i2 > 0) dto.SoNgayMuonMacDinh = i2;
                if (dict.TryGetValue("SoNgayMuonToiDa", out v) && int.TryParse(v, out int i3) && i3 > 0) dto.SoNgayMuonToiDa = i3;
                if (dict.TryGetValue("SoNgayGiaHan", out v) && int.TryParse(v, out int i4) && i4 > 0) dto.SoNgayGiaHan = i4;
                if (dict.TryGetValue("SoLanGiaHanToiDa", out v) && int.TryParse(v, out int i5) && i5 >= 0) dto.SoLanGiaHanToiDa = i5;
                if (dict.TryGetValue("TienPhatMoiNgay", out v) && decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal d1) && d1 >= 0) dto.TienPhatMoiNgay = d1;
                if (dict.TryGetValue("ThoiHanTheThang", out v) && int.TryParse(v, out int i6) && i6 > 0) dto.ThoiHanTheThang = i6;
                if (dict.TryGetValue("SoLanSaiToiDa", out v) && int.TryParse(v, out int i7) && i7 > 0) dto.SoLanSaiToiDa = i7;
                if (dict.TryGetValue("PhutKhoaTaiKhoan", out v) && int.TryParse(v, out int i8) && i8 > 0) dto.PhutKhoaTaiKhoan = i8;
                if (dict.TryGetValue("TenDonVi", out v) && !string.IsNullOrWhiteSpace(v)) dto.TenDonVi = v.Trim();
                if (dict.TryGetValue("DiaChiDonVi", out v)) dto.DiaChiDonVi = v.Trim();
            }
            catch
            {
                // Dùng giá trị mặc định nếu CSDL chưa sẵn sàng
            }
            return dto;
        }

        public static int SoSachMuonToiDa => Current.SoSachMuonToiDa;
        public static int SoNgayMuonMacDinh => Current.SoNgayMuonMacDinh;
        public static int SoNgayMuonToiDa => Current.SoNgayMuonToiDa;
        public static int SoNgayGiaHan => Current.SoNgayGiaHan;
        public static int SoLanGiaHanToiDa => Current.SoLanGiaHanToiDa;
        public static decimal TienPhatMoiNgay => Current.TienPhatMoiNgay;
        public static int ThoiHanTheThang => Current.ThoiHanTheThang;
        public static int SoLanSaiToiDa => Current.SoLanSaiToiDa;
        public static int PhutKhoaTaiKhoan => Current.PhutKhoaTaiKhoan;
        public static string TenDonVi => Current.TenDonVi;
        public static string DiaChiDonVi => Current.DiaChiDonVi;

        public static CauHinhQuyDinhDTO BanSaoHienTai()
        {
            var c = Current;
            return new CauHinhQuyDinhDTO
            {
                SoSachMuonToiDa = c.SoSachMuonToiDa,
                SoNgayMuonMacDinh = c.SoNgayMuonMacDinh,
                SoNgayMuonToiDa = c.SoNgayMuonToiDa,
                SoNgayGiaHan = c.SoNgayGiaHan,
                SoLanGiaHanToiDa = c.SoLanGiaHanToiDa,
                TienPhatMoiNgay = c.TienPhatMoiNgay,
                ThoiHanTheThang = c.ThoiHanTheThang,
                SoLanSaiToiDa = c.SoLanSaiToiDa,
                PhutKhoaTaiKhoan = c.PhutKhoaTaiKhoan,
                TenDonVi = c.TenDonVi,
                DiaChiDonVi = c.DiaChiDonVi
            };
        }
    }

    /// <summary>
    /// L-07: Quản lý phiên đăng nhập an toàn (không cho phép gán setter công khai từ GUI)
    /// và đối chiếu lại vai trò + trạng thái trực tiếp từ CSDL khi thực hiện thao tác đặc quyền.
    /// </summary>
    public static class PhienDangNhap
    {
        public static TaiKhoanDTO TaiKhoan { get; private set; }
        public static bool LaAdmin => TaiKhoan != null && TaiKhoan.VaiTro == "Admin";

        internal static void DatPhien(TaiKhoanDTO tk) => TaiKhoan = tk;

        public static void DangXuat() => TaiKhoan = null;

        /// <summary>Kiểm tra phiên đang đăng nhập còn hợp lệ và tài khoản chưa bị vô hiệu hóa trên CSDL.</summary>
        public static TaiKhoanDTO YeuCauDangNhap()
        {
            if (TaiKhoan == null || string.IsNullOrWhiteSpace(TaiKhoan.TenDangNhap))
                throw new BusinessException("Phiên đăng nhập không hợp lệ. Vui lòng đăng nhập lại.");

            var live = new TaiKhoanDAL().GetByTenDangNhap(TaiKhoan.TenDangNhap);
            if (live == null)
            {
                TaiKhoan = null;
                throw new BusinessException("Tài khoản của bạn đã bị xóa khỏi hệ thống. Vui lòng đăng nhập lại.");
            }
            if (!live.TrangThai)
            {
                TaiKhoan = null;
                throw new BusinessException("Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ Quản trị viên.");
            }
            // Đồng bộ vai trò / họ tên mới nhất ngay lập tức (L-07)
            TaiKhoan.HoTen = live.HoTen;
            TaiKhoan.VaiTro = live.VaiTro;
            TaiKhoan.TrangThai = live.TrangThai;
            TaiKhoan.BatBuocDoiMatKhau = live.BatBuocDoiMatKhau;
            return TaiKhoan;
        }

        /// <summary>L-07: Kiểm tra bắt buộc quyền Admin ở tầng BLL (có đối chiếu trực tiếp CSDL).</summary>
        public static TaiKhoanDTO YeuCauAdmin()
        {
            var tk = YeuCauDangNhap();
            if (tk.VaiTro != "Admin")
                throw new BusinessException("Chức năng này chỉ dành cho Quản trị viên (Admin).");
            return tk;
        }
    }

    public class TaiKhoanBLL
    {
        public const int Pbkdf2Iterations = 100000;
        private const int SaltBytes = 16;
        private const int HashBytes = 32;

        private static readonly Regex RegexTenDangNhap = new Regex(@"^[A-Za-z0-9._-]{3,50}$", RegexOptions.Compiled);
        private static readonly HashSet<string> MatKhauYeu = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "123456", "1234567", "12345678", "123456789", "1234567890",
            "000000", "111111", "654321", "password", "password123",
            "admin", "admin123", "thuthu", "thuthu123", "qwerty", "abcdef"
        };

        private readonly TaiKhoanDAL _dal = new TaiKhoanDAL();
        private readonly HeThongDAL _heThong = new HeThongDAL();

        public static string GetServerInfo() => DataProvider.GetServerInfo();
        public static DateTime GetServerDate() => DataProvider.GetServerDate();

        /// <summary>Băm SHA-256 cũ (chỉ giữ để xác thực & tự động nâng cấp tài khoản từ CSDL v1/v2 sang PBKDF2).</summary>
        public static string MaHoaSha256Cu(string matKhau)
        {
            using (var sha = SHA256.Create())
            {
                var sb = new StringBuilder();
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(matKhau ?? "")))
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        /// <summary>L-06: Băm mật khẩu bằng PBKDF2-HMAC-SHA256 (100.000 vòng, salt 16 byte ngẫu nhiên riêng biệt).</summary>
        public static string TaoHashPbkdf2(string matKhau, out string saltBase64, out int iterations)
        {
            byte[] salt = new byte[SaltBytes];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(salt);

            iterations = Pbkdf2Iterations;
            using (var kdf = new Rfc2898DeriveBytes(matKhau, salt, iterations, HashAlgorithmName.SHA256))
            {
                byte[] hash = kdf.GetBytes(HashBytes);
                saltBase64 = Convert.ToBase64String(salt);
                return Convert.ToBase64String(hash);
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static bool KiemTraMatKhau(string matKhauNhap, TaiKhoanDTO tk, out bool canNangCapPbkdf2)
        {
            canNangCapPbkdf2 = false;
            if (tk == null || string.IsNullOrEmpty(tk.MatKhau)) return false;

            // Định dạng mới: PBKDF2-HMAC-SHA256
            if (tk.SoVongLap > 0 && !string.IsNullOrEmpty(tk.MatKhauSalt))
            {
                try
                {
                    byte[] salt = Convert.FromBase64String(tk.MatKhauSalt);
                    byte[] expected = Convert.FromBase64String(tk.MatKhau);
                    using (var kdf = new Rfc2898DeriveBytes(matKhauNhap, salt, tk.SoVongLap, HashAlgorithmName.SHA256))
                    {
                        byte[] actual = kdf.GetBytes(expected.Length);
                        bool ok = FixedTimeEquals(actual, expected);
                        if (ok && tk.SoVongLap < Pbkdf2Iterations) canNangCapPbkdf2 = true;
                        return ok;
                    }
                }
                catch
                {
                    return false;
                }
            }

            // Định dạng cũ (SHA-256 hex) -> khớp thì đánh dấu nâng cấp ngay sang PBKDF2
            byte[] legacyActual = Encoding.ASCII.GetBytes(MaHoaSha256Cu(matKhauNhap));
            byte[] legacyExpected = Encoding.ASCII.GetBytes(tk.MatKhau.ToLowerInvariant());
            bool legacyOk = FixedTimeEquals(legacyActual, legacyExpected);
            if (legacyOk) canNangCapPbkdf2 = true;
            return legacyOk;
        }

        /// <summary>L-06: Kiểm tra độ mạnh mật khẩu (cấm mật khẩu phổ biến dễ đoán như 123456, admin, ...).</summary>
        public static void KiemTraDoManhMatKhau(string matKhau, string tenDangNhap = null)
        {
            if (string.IsNullOrEmpty(matKhau) || matKhau.Length < QuyDinh.DoDaiMatKhauToiThieu)
                throw new BusinessException($"Mật khẩu phải có ít nhất {QuyDinh.DoDaiMatKhauToiThieu} ký tự.");
            if (matKhau.Length > QuyDinh.MaxLenMatKhau)
                throw new BusinessException($"Mật khẩu tối đa {QuyDinh.MaxLenMatKhau} ký tự.");
            if (MatKhauYeu.Contains(matKhau.Trim()))
                throw new BusinessException("Mật khẩu quá yếu hoặc nằm trong danh sách mật khẩu phổ biến (như 123456, admin, password). Hãy chọn mật khẩu khác an toàn hơn.");
            if (!string.IsNullOrWhiteSpace(tenDangNhap) &&
                string.Equals(matKhau.Trim(), tenDangNhap.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new BusinessException("Mật khẩu không được trùng tên đăng nhập.");
        }

        /// <summary>
        /// L-06: Xác thực PBKDF2-HMAC-SHA256, tự nâng cấp SHA-256 cũ, khóa tạm sau N lần sai,
        /// chặn tài khoản bị vô hiệu hóa và thiết lập PhienDangNhap an toàn.
        /// </summary>
        public TaiKhoanDTO DangNhap(string tenDangNhap, string matKhau)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrEmpty(matKhau))
                throw new BusinessException("Vui lòng nhập tên đăng nhập và mật khẩu.");

            string user = tenDangNhap.Trim();
            var tk = _dal.GetByTenDangNhap(user);
            if (tk == null)
            {
                _heThong.GhiNhatKy(user, "DangNhapThatBai", "TaiKhoan", user, "Không tồn tại tài khoản");
                throw new BusinessException("Sai tên đăng nhập hoặc mật khẩu.");
            }

            if (!tk.TrangThai)
            {
                _heThong.GhiNhatKy(user, "DangNhapBiChan", "TaiKhoan", user, "Tài khoản đang bị vô hiệu hóa");
                throw new BusinessException("Tài khoản này đã bị vô hiệu hóa. Vui lòng liên hệ Quản trị viên.");
            }

            DateTime serverNow = DataProvider.GetServerNow();
            if (tk.KhoaDen.HasValue && tk.KhoaDen.Value > serverNow)
            {
                int phutConLai = Math.Max(1, (int)Math.Ceiling((tk.KhoaDen.Value - serverNow).TotalMinutes));
                throw new BusinessException(
                    $"Tài khoản đang bị tạm khóa do nhập sai mật khẩu quá {QuyDinh.SoLanSaiToiDa} lần.\n" +
                    $"Vui lòng thử lại sau khoảng {phutConLai} phút (lúc {tk.KhoaDen.Value:HH:mm dd/MM/yyyy}).");
            }

            if (!KiemTraMatKhau(matKhau, tk, out bool canNangCap))
            {
                int maxSai = QuyDinh.SoLanSaiToiDa;
                int phutKhoa = QuyDinh.PhutKhoaTaiKhoan;
                _dal.GhiNhanDangNhapSai(tk.TenDangNhap, maxSai, phutKhoa);
                int lanSaiMoi = tk.SoLanSai + 1;
                _heThong.GhiNhatKy(tk.TenDangNhap, "DangNhapThatBai", "TaiKhoan", tk.TenDangNhap,
                    $"Sai mật khẩu lần {lanSaiMoi}/{maxSai}");

                if (lanSaiMoi >= maxSai)
                    throw new BusinessException(
                        $"Bạn đã nhập sai mật khẩu {maxSai} lần liên tiếp. Tài khoản đã bị tạm khóa {phutKhoa} phút.");
                throw new BusinessException(
                    $"Sai tên đăng nhập hoặc mật khẩu (còn {maxSai - lanSaiMoi} lần thử trước khi tạm khóa).");
            }

            // Đăng nhập thành công: nâng cấp ngay mã băm SHA-256 cũ -> PBKDF2-HMAC-SHA256
            if (canNangCap)
            {
                string newHash = TaoHashPbkdf2(matKhau, out string newSalt, out int newIter);
                bool yeuCauDoi = tk.BatBuocDoiMatKhau || MatKhauYeu.Contains(matKhau.Trim());
                _dal.CapNhatMatKhau(tk.TenDangNhap, newHash, newSalt, newIter, yeuCauDoi);
                tk.MatKhau = newHash;
                tk.MatKhauSalt = newSalt;
                tk.SoVongLap = newIter;
                tk.BatBuocDoiMatKhau = yeuCauDoi;
            }
            else
            {
                _dal.GhiNhanDangNhapThanhCong(tk.TenDangNhap);
            }

            tk.SoLanSai = 0;
            tk.KhoaDen = null;
            PhienDangNhap.DatPhien(tk);
            QuyDinh.TaiLai();
            _heThong.GhiNhatKy(tk.TenDangNhap, "DangNhap", "TaiKhoan", tk.TenDangNhap,
                canNangCap ? "Đăng nhập thành công (đã tự nâng cấp mật khẩu lên PBKDF2-SHA256)" : "Đăng nhập thành công");
            return tk;
        }

        public DataTable GetAll()
        {
            PhienDangNhap.YeuCauAdmin();
            return _dal.GetAll();
        }

        private static void KiemTra(TaiKhoanDTO tk)
        {
            tk.TenDangNhap = (tk.TenDangNhap ?? "").Trim();
            tk.HoTen = (tk.HoTen ?? "").Trim();
            if (tk.TenDangNhap == "") throw new BusinessException("Tên đăng nhập không được trống.");
            // N-03: Chỉ cho phép ký tự ASCII an toàn cho cột VARCHAR(50), 3-50 ký tự
            if (!RegexTenDangNhap.IsMatch(tk.TenDangNhap))
                throw new BusinessException("Tên đăng nhập dài 3–50 ký tự, chỉ gồm chữ không dấu (A-Z, a-z), chữ số và các ký tự . _ -");
            if (tk.HoTen == "") throw new BusinessException("Họ tên không được trống.");
            if (tk.HoTen.Length > QuyDinh.MaxLenHoTen)
                throw new BusinessException($"Họ tên tối đa {QuyDinh.MaxLenHoTen} ký tự.");
            if (tk.VaiTro != "Admin" && tk.VaiTro != "ThuThu") throw new BusinessException("Vai trò không hợp lệ.");
        }

        public void Them(TaiKhoanDTO tk, string matKhau)
        {
            var admin = PhienDangNhap.YeuCauAdmin();
            KiemTra(tk);
            KiemTraDoManhMatKhau(matKhau, tk.TenDangNhap);
            if (_dal.TonTai(tk.TenDangNhap)) throw new BusinessException("Tên đăng nhập đã tồn tại.");

            tk.MatKhau = TaoHashPbkdf2(matKhau, out string salt, out int iter);
            tk.MatKhauSalt = salt;
            tk.SoVongLap = iter;
            tk.BatBuocDoiMatKhau = true;  // Bắt buộc đổi mật khẩu ở lần đăng nhập đầu tiên
            tk.TrangThai = true;
            _dal.Insert(tk);
            _heThong.GhiNhatKy(admin.TenDangNhap, "Them", "TaiKhoan", tk.TenDangNhap, $"Tạo tài khoản {tk.HoTen} ({tk.VaiTro})");
        }

        public void Sua(TaiKhoanDTO tk)
        {
            var admin = PhienDangNhap.YeuCauAdmin();
            KiemTra(tk);
            if (string.Equals(tk.TenDangNhap, admin.TenDangNhap, StringComparison.OrdinalIgnoreCase))
            {
                if (tk.VaiTro != "Admin")
                    throw new BusinessException("Không thể tự hạ quyền tài khoản đang đăng nhập.");
                if (!tk.TrangThai)
                    throw new BusinessException("Không thể tự vô hiệu hóa tài khoản đang đăng nhập.");
            }

            var res = _dal.Update(tk);
            if (res == UpdateResult.NotFound)
                throw new BusinessException("Tài khoản không còn tồn tại trong hệ thống. Vui lòng tải lại danh sách.");
            if (res == UpdateResult.ConcurrencyConflict)
                throw new BusinessException("Thông tin tài khoản đã bị người khác thay đổi trước đó. Vui lòng tải lại trước khi lưu.");

            if (string.Equals(tk.TenDangNhap, admin.TenDangNhap, StringComparison.OrdinalIgnoreCase))
            {
                PhienDangNhap.TaiKhoan.HoTen = tk.HoTen;
                PhienDangNhap.TaiKhoan.VaiTro = tk.VaiTro;
            }
            _heThong.GhiNhatKy(admin.TenDangNhap, "Sua", "TaiKhoan", tk.TenDangNhap, $"Cập nhật: {tk.HoTen}, vai trò {tk.VaiTro}");
        }

        public void Xoa(string tenDangNhap)
        {
            var admin = PhienDangNhap.YeuCauAdmin();
            if (string.Equals(tenDangNhap, admin.TenDangNhap, StringComparison.OrdinalIgnoreCase))
                throw new BusinessException("Không thể xóa tài khoản đang đăng nhập.");
            if (_dal.CoPhieuMuon(tenDangNhap))
                throw new BusinessException("Tài khoản đã phát sinh phiếu mượn/nhận trả, không thể xóa (hãy dùng chức năng Khóa / Vô hiệu hóa).");
            if (!_dal.Delete(tenDangNhap))
                throw new BusinessException("Tài khoản không còn tồn tại trong hệ thống.");
            _heThong.GhiNhatKy(admin.TenDangNhap, "Xoa", "TaiKhoan", tenDangNhap, "Xóa tài khoản");
        }

        /// <summary>Vô hiệu hóa / kích hoạt lại tài khoản (thay thế cho xóa cứng khi tài khoản đã có phiếu mượn).</summary>
        public void DoiTrangThai(string tenDangNhap, bool hoatDong)
        {
            var admin = PhienDangNhap.YeuCauAdmin();
            if (!hoatDong && string.Equals(tenDangNhap, admin.TenDangNhap, StringComparison.OrdinalIgnoreCase))
                throw new BusinessException("Không thể tự vô hiệu hóa tài khoản đang đăng nhập.");
            if (!_dal.DoiTrangThai(tenDangNhap, hoatDong))
                throw new BusinessException("Tài khoản không còn tồn tại trong hệ thống.");
            _heThong.GhiNhatKy(admin.TenDangNhap, hoatDong ? "KichHoat" : "VoHieuHoa", "TaiKhoan", tenDangNhap,
                hoatDong ? "Kích hoạt / mở khóa tài khoản" : "Vô hiệu hóa tài khoản");
        }

        public void MoKhoa(string tenDangNhap) => DoiTrangThai(tenDangNhap, true);

        public void DatLaiMatKhau(string tenDangNhap, string matKhauMoi)
        {
            var admin = PhienDangNhap.YeuCauAdmin();
            KiemTraDoManhMatKhau(matKhauMoi, tenDangNhap);
            string hash = TaoHashPbkdf2(matKhauMoi, out string salt, out int iter);
            if (!_dal.CapNhatMatKhau(tenDangNhap, hash, salt, iter, batBuocDoi: true))
                throw new BusinessException("Tài khoản không còn tồn tại trong hệ thống.");
            _heThong.GhiNhatKy(admin.TenDangNhap, "DatLaiMatKhau", "TaiKhoan", tenDangNhap, "Đặt lại mật khẩu (bắt buộc đổi khi đăng nhập)");
        }

        public void DoiMatKhau(string matKhauCu, string matKhauMoi, string xacNhan)
        {
            var tkSession = PhienDangNhap.YeuCauDangNhap();
            var dbTk = _dal.GetByTenDangNhap(tkSession.TenDangNhap);
            if (dbTk == null || !KiemTraMatKhau(matKhauCu ?? "", dbTk, out _))
                throw new BusinessException("Mật khẩu cũ không đúng.");
            if (matKhauCu == matKhauMoi)
                throw new BusinessException("Mật khẩu mới không được trùng mật khẩu cũ.");
            KiemTraDoManhMatKhau(matKhauMoi, dbTk.TenDangNhap);
            if (matKhauMoi != xacNhan)
                throw new BusinessException("Xác nhận mật khẩu không khớp.");

            string hash = TaoHashPbkdf2(matKhauMoi, out string salt, out int iter);
            _dal.CapNhatMatKhau(dbTk.TenDangNhap, hash, salt, iter, batBuocDoi: false);
            tkSession.MatKhau = hash;
            tkSession.MatKhauSalt = salt;
            tkSession.SoVongLap = iter;
            tkSession.BatBuocDoiMatKhau = false;
            _heThong.GhiNhatKy(dbTk.TenDangNhap, "DoiMatKhau", "TaiKhoan", dbTk.TenDangNhap, "Người dùng tự đổi mật khẩu");
        }
    }
}
