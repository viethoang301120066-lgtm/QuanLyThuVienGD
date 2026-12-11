using System;
using System.Collections.Generic;
using System.Data;
using DTO;

namespace DAL
{
    public class DocGiaDAL
    {
        private const string SelectSql =
            "SELECT d.*, " +
            " (SELECT COUNT(*) FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
            "  WHERE p.MaDocGia = d.MaDocGia AND ct.NgayTra IS NULL) AS DangMuon, " +
            " (SELECT COUNT(*) FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
            "  WHERE p.MaDocGia = d.MaDocGia AND ct.NgayTra IS NULL AND ISNULL(ct.HanTra, p.HanTra) < CAST(GETDATE() AS DATE)) AS QuaHan " +
            "FROM DocGia d";

        /// <param name="tinhTrang">"" = tất cả, "ConHan", "HetHan", "DangMuon", "QuaHan", "ConHanHoatDong"</param>
        public DataTable Search(string tuKhoa, string tinhTrang)
        {
            var pars = new List<object>();
            string sql = "SELECT * FROM (" + SelectSql + ") x WHERE 1=1" +
                SqlFilter.KeywordClause(tuKhoa, new[] { "MaDocGia", "HoTen", "SoDienThoai", "Email", "DiaChi" }, pars);
            switch (tinhTrang)
            {
                case "ConHan": sql += " AND NgayHetHan >= CAST(GETDATE() AS DATE)"; break;
                case "ConHanHoatDong": sql += " AND TrangThai = 1 AND NgayHetHan >= CAST(GETDATE() AS DATE)"; break;
                case "HetHan": sql += " AND NgayHetHan < CAST(GETDATE() AS DATE)"; break;
                case "DangMuon": sql += " AND DangMuon > 0"; break;
                case "QuaHan": sql += " AND QuaHan > 0"; break;
            }
            return DataProvider.ExecuteQuery(sql + " ORDER BY HoTen", pars.ToArray());
        }

        public DataRow GetById(int ma)
        {
            var dt = DataProvider.ExecuteQuery("SELECT * FROM (" + SelectSql + ") x WHERE MaDocGia = @ma", "@ma", ma);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        private static string TrimOrNull(string s) =>
            string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        // L-01 & N-01: đổi chuỗi rỗng / toàn khoảng trắng thành DBNull và gắn kiểu VARCHAR tường minh cho SĐT/Email
        private static object[] Params(DocGiaDTO d) => new object[]
        {
            "@ten", d.HoTen.Trim(),
            "@ns", (object)d.NgaySinh ?? DBNull.Value,
            "@gt", d.GioiTinh,
            "@dc", (object)TrimOrNull(d.DiaChi) ?? DBNull.Value,
            DataProvider.VarChar("@sdt", TrimOrNull(d.SoDienThoai), 15),
            DataProvider.VarChar("@email", TrimOrNull(d.Email), 100),
            "@nlt", d.NgayLapThe.Date,
            "@nhh", d.NgayHetHan.Date,
            "@tt", d.TrangThai,
            "@ma", d.MaDocGia,
            DataProvider.RowVersionParam("@rv", d.RowVersion)
        };

        public int Insert(DocGiaDTO d) =>
            Convert.ToInt32(DataProvider.ExecuteScalar(
                "INSERT INTO DocGia (HoTen, NgaySinh, GioiTinh, DiaChi, SoDienThoai, Email, NgayLapThe, NgayHetHan, TrangThai) " +
                "OUTPUT INSERTED.MaDocGia VALUES (@ten, @ns, @gt, @dc, @sdt, @email, @nlt, @nhh, @tt)", Params(d)));

        /// <summary>T-10: Kiểm tra RowVersion chống ghi đè đồng thời.</summary>
        public UpdateResult Update(DocGiaDTO d)
        {
            int rows = DataProvider.ExecuteNonQuery(
                "UPDATE DocGia SET HoTen=@ten, NgaySinh=@ns, GioiTinh=@gt, DiaChi=@dc, SoDienThoai=@sdt, Email=@email, " +
                "NgayLapThe=@nlt, NgayHetHan=@nhh, TrangThai=@tt " +
                "WHERE MaDocGia=@ma AND (@rv IS NULL OR RowVersion = @rv)", Params(d));
            if (rows > 0) return UpdateResult.Success;
            return TonTai(d.MaDocGia) ? UpdateResult.ConcurrencyConflict : UpdateResult.NotFound;
        }

        public bool TonTai(int ma) =>
            Convert.ToInt32(DataProvider.ExecuteScalar("SELECT COUNT(*) FROM DocGia WHERE MaDocGia = @ma", "@ma", ma)) > 0;

        public bool DoiTrangThai(int ma, bool trangThai) =>
            DataProvider.ExecuteNonQuery("UPDATE DocGia SET TrangThai = @tt WHERE MaDocGia = @ma", "@tt", trangThai, "@ma", ma) > 0;

        public bool Delete(int ma) =>
            DataProvider.ExecuteNonQuery("DELETE FROM DocGia WHERE MaDocGia = @ma", "@ma", ma) > 0;

        public bool CoPhieuMuon(int ma) =>
            Convert.ToInt32(DataProvider.ExecuteScalar("SELECT COUNT(*) FROM PhieuMuon WHERE MaDocGia = @ma", "@ma", ma)) > 0;

        public bool TrungSoDienThoai(string sdt, int boQuaMa) =>
            !string.IsNullOrWhiteSpace(sdt) &&
            Convert.ToInt32(DataProvider.ExecuteScalar(
                "SELECT COUNT(*) FROM DocGia WHERE SoDienThoai = @sdt AND MaDocGia <> @ma",
                DataProvider.VarChar("@sdt", sdt.Trim(), 15), "@ma", boQuaMa)) > 0;

        public bool GiaHanThe(int maDocGia, int soThang) =>
            DataProvider.ExecuteNonQuery(
                "UPDATE DocGia SET NgayHetHan = DATEADD(MONTH, @thang, CASE WHEN NgayHetHan < CAST(GETDATE() AS DATE) THEN CAST(GETDATE() AS DATE) ELSE NgayHetHan END) " +
                "WHERE MaDocGia = @ma",
                "@thang", soThang, "@ma", maDocGia) > 0;
    }
}
