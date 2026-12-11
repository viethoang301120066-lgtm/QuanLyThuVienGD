using System;
using System.Data;
using DTO;

namespace DAL
{
    public class TaiKhoanDAL
    {
        private static TaiKhoanDTO Map(DataRow r) => new TaiKhoanDTO
        {
            TenDangNhap = r["TenDangNhap"].ToString(),
            MatKhau = r["MatKhau"].ToString(),
            MatKhauSalt = r["MatKhauSalt"] == DBNull.Value ? null : r["MatKhauSalt"].ToString(),
            SoVongLap = Convert.ToInt32(r["SoVongLap"]),
            HoTen = r["HoTen"].ToString(),
            VaiTro = r["VaiTro"].ToString(),
            SoLanSai = Convert.ToInt32(r["SoLanSai"]),
            KhoaDen = r["KhoaDen"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["KhoaDen"]),
            BatBuocDoiMatKhau = Convert.ToBoolean(r["BatBuocDoiMatKhau"]),
            TrangThai = Convert.ToBoolean(r["TrangThai"]),
            RowVersion = r["RowVersion"] as byte[]
        };

        /// <summary>L-06 & L-07 & N-01: Lấy đầy đủ thông tin tài khoản theo TenDangNhap (VARCHAR) để xác thực PBKDF2 và kiểm tra quyền trực tiếp.</summary>
        public TaiKhoanDTO GetByTenDangNhap(string tenDangNhap)
        {
            var dt = DataProvider.ExecuteQuery(
                "SELECT TenDangNhap, MatKhau, MatKhauSalt, SoVongLap, HoTen, VaiTro, SoLanSai, KhoaDen, BatBuocDoiMatKhau, TrangThai, RowVersion " +
                "FROM TaiKhoan WHERE TenDangNhap = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50));
            return dt.Rows.Count == 0 ? null : Map(dt.Rows[0]);
        }

        public DataTable GetAll() =>
            DataProvider.ExecuteQuery(
                "SELECT TenDangNhap, HoTen, VaiTro, TrangThai, " +
                "  CASE WHEN TrangThai = 0 THEN N'Vô hiệu hóa' " +
                "       WHEN KhoaDen IS NOT NULL AND KhoaDen > GETDATE() THEN N'Tạm khóa' " +
                "       ELSE N'Hoạt động' END AS TrangThaiHienThi, " +
                "  KhoaDen, BatBuocDoiMatKhau, RowVersion " +
                "FROM TaiKhoan ORDER BY TenDangNhap");

        public bool TonTai(string tenDangNhap) =>
            Convert.ToInt32(DataProvider.ExecuteScalar(
                "SELECT COUNT(*) FROM TaiKhoan WHERE TenDangNhap = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50))) > 0;

        public bool Insert(TaiKhoanDTO tk) =>
            DataProvider.ExecuteNonQuery(
                "INSERT INTO TaiKhoan (TenDangNhap, MatKhau, MatKhauSalt, SoVongLap, HoTen, VaiTro, BatBuocDoiMatKhau, TrangThai) " +
                "VALUES (@u, @p, @salt, @iter, @h, @v, @batBuoc, @tt)",
                DataProvider.VarChar("@u", tk.TenDangNhap, 50),
                DataProvider.VarChar("@p", tk.MatKhau, 128),
                DataProvider.VarChar("@salt", tk.MatKhauSalt, 64),
                "@iter", tk.SoVongLap,
                "@h", tk.HoTen,
                "@v", tk.VaiTro,
                "@batBuoc", tk.BatBuocDoiMatKhau,
                "@tt", tk.TrangThai) > 0;

        /// <summary>T-10: Cập nhật có kiểm tra RowVersion chống ghi đè đồng thời.</summary>
        public UpdateResult Update(TaiKhoanDTO tk)
        {
            int rows = DataProvider.ExecuteNonQuery(
                "UPDATE TaiKhoan SET HoTen = @h, VaiTro = @v, TrangThai = @tt " +
                "WHERE TenDangNhap = @u AND (@rv IS NULL OR RowVersion = @rv)",
                DataProvider.VarChar("@u", tk.TenDangNhap, 50),
                "@h", tk.HoTen,
                "@v", tk.VaiTro,
                "@tt", tk.TrangThai,
                DataProvider.RowVersionParam("@rv", tk.RowVersion));
            if (rows > 0) return UpdateResult.Success;
            return TonTai(tk.TenDangNhap) ? UpdateResult.ConcurrencyConflict : UpdateResult.NotFound;
        }

        public bool Delete(string tenDangNhap) =>
            DataProvider.ExecuteNonQuery(
                "DELETE FROM TaiKhoan WHERE TenDangNhap = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50)) > 0;

        public bool CoPhieuMuon(string tenDangNhap) =>
            Convert.ToInt32(DataProvider.ExecuteScalar(
                "SELECT COUNT(*) FROM PhieuMuon WHERE TenDangNhap = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50))) > 0 ||
            Convert.ToInt32(DataProvider.ExecuteScalar(
                "SELECT COUNT(*) FROM ChiTietPhieuMuon WHERE NguoiNhanTra = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50))) > 0;

        public bool CapNhatMatKhau(string tenDangNhap, string matKhauHash, string salt, int soVongLap, bool batBuocDoi) =>
            DataProvider.ExecuteNonQuery(
                "UPDATE TaiKhoan SET MatKhau = @p, MatKhauSalt = @salt, SoVongLap = @iter, " +
                "BatBuocDoiMatKhau = @batBuoc, SoLanSai = 0, KhoaDen = NULL WHERE TenDangNhap = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50),
                DataProvider.VarChar("@p", matKhauHash, 128),
                DataProvider.VarChar("@salt", salt, 64),
                "@iter", soVongLap,
                "@batBuoc", batBuocDoi) > 0;

        public void GhiNhanDangNhapThanhCong(string tenDangNhap)
        {
            DataProvider.ExecuteNonQuery(
                "UPDATE TaiKhoan SET SoLanSai = 0, KhoaDen = NULL WHERE TenDangNhap = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50));
        }

        /// <summary>L-06: Tăng bộ đếm sai; khi đạt maxSai thì khóa tạm phutKhoa phút theo đồng hồ SQL Server.</summary>
        public void GhiNhanDangNhapSai(string tenDangNhap, int maxSai, int phutKhoa)
        {
            DataProvider.ExecuteNonQuery(
                "UPDATE TaiKhoan SET " +
                "  SoLanSai = SoLanSai + 1, " +
                "  KhoaDen = CASE WHEN SoLanSai + 1 >= @maxSai THEN DATEADD(MINUTE, @phut, GETDATE()) ELSE KhoaDen END " +
                "WHERE TenDangNhap = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50),
                "@maxSai", maxSai,
                "@phut", phutKhoa);
        }

        public bool DoiTrangThai(string tenDangNhap, bool trangThai) =>
            DataProvider.ExecuteNonQuery(
                "UPDATE TaiKhoan SET TrangThai = @tt, SoLanSai = 0, KhoaDen = NULL WHERE TenDangNhap = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50),
                "@tt", trangThai) > 0;

        public bool MoKhoa(string tenDangNhap) =>
            DataProvider.ExecuteNonQuery(
                "UPDATE TaiKhoan SET SoLanSai = 0, KhoaDen = NULL, TrangThai = 1 WHERE TenDangNhap = @u",
                DataProvider.VarChar("@u", tenDangNhap, 50)) > 0;
    }
}
