using System;
using System.Collections.Generic;
using System.Data;
using DTO;

namespace DAL
{
    public class SachDAL
    {
        public DataTable Search(SachFilter f)
        {
            var pars = new List<object>();
            string sql = "SELECT * FROM vw_Sach WHERE 1=1" +
                SqlFilter.KeywordClause(f.TuKhoa,
                    new[] { "MaSach", "TenSach", "TenTheLoai", "TenTacGia", "TenNXB", "NamXB" }, pars);

            if (f.MaTheLoai.HasValue) { sql += " AND MaTheLoai = @tl"; pars.Add("@tl"); pars.Add(f.MaTheLoai.Value); }
            if (f.MaTacGia.HasValue) { sql += " AND MaTacGia = @tg"; pars.Add("@tg"); pars.Add(f.MaTacGia.Value); }
            if (f.MaNXB.HasValue) { sql += " AND MaNXB = @nxb"; pars.Add("@nxb"); pars.Add(f.MaNXB.Value); }
            if (f.NamTu.HasValue) { sql += " AND NamXB >= @nt"; pars.Add("@nt"); pars.Add(f.NamTu.Value); }
            if (f.NamDen.HasValue) { sql += " AND NamXB <= @nd"; pars.Add("@nd"); pars.Add(f.NamDen.Value); }
            if (f.ConSach == true) sql += " AND SoLuongCon > 0";
            if (f.ConSach == false) sql += " AND SoLuongCon <= 0";
            if (f.ChiHoatDong) sql += " AND TrangThai = 1";

            return DataProvider.ExecuteQuery(sql + " ORDER BY TenSach", pars.ToArray());
        }

        public int Insert(SachDTO s) =>
            Convert.ToInt32(DataProvider.ExecuteScalar(
                "INSERT INTO Sach (TenSach, MaTheLoai, MaTacGia, MaNXB, NamXB, SoLuong, GiaBia, TrangThai) " +
                "OUTPUT INSERTED.MaSach VALUES (@ten, @tl, @tg, @nxb, @nam, @sl, @gia, @tt)",
                "@ten", s.TenSach, "@tl", s.MaTheLoai, "@tg", s.MaTacGia, "@nxb", s.MaNXB,
                "@nam", s.NamXB, "@sl", s.SoLuong, "@gia", s.GiaBia, "@tt", s.TrangThai));

        /// <summary>
        /// L-03 & T-10: Cập nhật nguyên tử một câu lệnh:
        /// - Đảm bảo SoLuong >= số cuốn đang mượn ngay cả khi có phiếu mượn lập đồng thời.
        /// - Kiểm tra RowVersion (nếu cung cấp) để ngăn ghi đè im lặng khi hai người cùng sửa.
        /// </summary>
        public UpdateResult UpdateAtomic(SachDTO s)
        {
            int rows = DataProvider.ExecuteNonQuery(
                "UPDATE Sach SET TenSach=@ten, MaTheLoai=@tl, MaTacGia=@tg, MaNXB=@nxb, NamXB=@nam, " +
                "SoLuong=@sl, GiaBia=@gia, TrangThai=@tt " +
                "WHERE MaSach=@ma " +
                "  AND (@rv IS NULL OR RowVersion = @rv) " +
                "  AND @sl >= (SELECT COUNT(*) FROM ChiTietPhieuMuon WHERE MaSach=@ma AND NgayTra IS NULL)",
                "@ten", s.TenSach, "@tl", s.MaTheLoai, "@tg", s.MaTacGia, "@nxb", s.MaNXB,
                "@nam", s.NamXB, "@sl", s.SoLuong, "@gia", s.GiaBia, "@tt", s.TrangThai,
                "@ma", s.MaSach, DataProvider.RowVersionParam("@rv", s.RowVersion));

            if (rows > 0) return UpdateResult.Success;
            if (!TonTai(s.MaSach)) return UpdateResult.NotFound;
            if (s.SoLuong < SoCuonDangMuon(s.MaSach)) return UpdateResult.InsufficientStock;
            return UpdateResult.ConcurrencyConflict;
        }

        public bool DoiTrangThai(int maSach, bool trangThai) =>
            DataProvider.ExecuteNonQuery(
                "UPDATE Sach SET TrangThai = @tt WHERE MaSach = @ma",
                "@tt", trangThai, "@ma", maSach) > 0;

        public bool TonTai(int maSach) =>
            Convert.ToInt32(DataProvider.ExecuteScalar("SELECT COUNT(*) FROM Sach WHERE MaSach = @ma", "@ma", maSach)) > 0;

        public bool Delete(int maSach) =>
            DataProvider.ExecuteNonQuery("DELETE FROM Sach WHERE MaSach = @ma", "@ma", maSach) > 0;

        public int SoCuonDangMuon(int maSach) =>
            Convert.ToInt32(DataProvider.ExecuteScalar(
                "SELECT COUNT(*) FROM ChiTietPhieuMuon WHERE MaSach = @ma AND NgayTra IS NULL", "@ma", maSach));

        public bool CoLichSuMuon(int maSach) =>
            Convert.ToInt32(DataProvider.ExecuteScalar("SELECT COUNT(*) FROM ChiTietPhieuMuon WHERE MaSach = @ma", "@ma", maSach)) > 0;

        /// <summary>T-06: Kiểm tra null an toàn; trả về -1 nếu sách không còn tồn tại.</summary>
        public int SoLuongCon(int maSach)
        {
            object res = DataProvider.ExecuteScalar("SELECT SoLuongCon FROM vw_Sach WHERE MaSach = @ma", "@ma", maSach);
            if (res == null || res == DBNull.Value) return -1;
            return Convert.ToInt32(res);
        }
    }
}
