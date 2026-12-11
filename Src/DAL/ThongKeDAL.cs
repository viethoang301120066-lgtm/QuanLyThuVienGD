using System.Data;

namespace DAL
{
    public class ThongKeDAL
    {
        /// <summary>Một dòng gồm các số liệu tổng quan cho Dashboard (tính hạn theo từng cuốn).</summary>
        public DataRow GetTongQuan() =>
            DataProvider.ExecuteQuery(
                "SELECT " +
                " (SELECT COUNT(*) FROM Sach) AS DauSach, " +
                " (SELECT ISNULL(SUM(SoLuong),0) FROM Sach) AS TongCuon, " +
                " (SELECT COUNT(*) FROM DocGia) AS DocGia, " +
                " (SELECT COUNT(*) FROM ChiTietPhieuMuon WHERE NgayTra IS NULL) AS DangMuon, " +
                " (SELECT COUNT(*) FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                "   WHERE ct.NgayTra IS NULL AND ISNULL(ct.HanTra, p.HanTra) < CAST(GETDATE() AS DATE)) AS QuaHan, " +
                " (SELECT COUNT(*) FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                "   WHERE ct.NgayTra IS NULL AND ISNULL(ct.HanTra, p.HanTra) BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, 3, CAST(GETDATE() AS DATE))) AS SapDenHan, " +
                " (SELECT ISNULL(SUM(TienPhat + TienBoiThuong),0) FROM ChiTietPhieuMuon) AS TongTienPhat").Rows[0];

        /// <summary>
        /// T-02: Trả về Năm và Tháng dạng số nguyên (không phụ thuộc culture/FORMAT) cho 6 tháng gần nhất.
        /// </summary>
        public DataTable MuonTheoThang() =>
            DataProvider.ExecuteQuery(
                "SELECT YEAR(p.NgayMuon) AS Nam, MONTH(p.NgayMuon) AS Thang, COUNT(*) AS SoLuot " +
                "FROM PhieuMuon p JOIN ChiTietPhieuMuon ct ON ct.MaPhieu = p.MaPhieu " +
                "WHERE p.NgayMuon >= DATEADD(MONTH, -5, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)) " +
                "GROUP BY YEAR(p.NgayMuon), MONTH(p.NgayMuon) " +
                "ORDER BY YEAR(p.NgayMuon), MONTH(p.NgayMuon)");

        /// <summary>Thống kê tiền phạt & bồi thường theo tháng (6 tháng gần nhất).</summary>
        public DataTable TienPhatTheoThang() =>
            DataProvider.ExecuteQuery(
                "SELECT YEAR(ct.NgayTra) AS Nam, MONTH(ct.NgayTra) AS Thang, " +
                "       ISNULL(SUM(ct.TienPhat + ct.TienBoiThuong), 0) AS TongTien " +
                "FROM ChiTietPhieuMuon ct " +
                "WHERE ct.NgayTra IS NOT NULL AND ct.NgayTra >= DATEADD(MONTH, -5, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)) " +
                "GROUP BY YEAR(ct.NgayTra), MONTH(ct.NgayTra) " +
                "ORDER BY YEAR(ct.NgayTra), MONTH(ct.NgayTra)");

        /// <summary>T-13: Nhóm theo MaSach, TenSach, TenTacGia tránh gộp nhầm đầu sách trùng tên.</summary>
        public DataTable TopSachMuon(int top) =>
            DataProvider.ExecuteQuery(
                "SELECT TOP (@top) s.MaSach, s.TenSach, tg.TenTacGia, COUNT(*) AS SoLuot " +
                "FROM ChiTietPhieuMuon ct " +
                "JOIN Sach s ON s.MaSach = ct.MaSach " +
                "JOIN TacGia tg ON tg.MaTacGia = s.MaTacGia " +
                "GROUP BY s.MaSach, s.TenSach, tg.TenTacGia " +
                "ORDER BY SoLuot DESC, s.TenSach", "@top", top);

        /// <summary>Thống kê độc giả mượn nhiều nhất.</summary>
        public DataTable DocGiaMuonNhieu(int top) =>
            DataProvider.ExecuteQuery(
                "SELECT TOP (@top) d.MaDocGia, d.HoTen, COUNT(*) AS SoLuot " +
                "FROM PhieuMuon p JOIN ChiTietPhieuMuon ct ON ct.MaPhieu = p.MaPhieu " +
                "JOIN DocGia d ON d.MaDocGia = p.MaDocGia " +
                "GROUP BY d.MaDocGia, d.HoTen ORDER BY SoLuot DESC, d.HoTen", "@top", top);

        /// <summary>Danh sách đầu sách sắp hết (số lượng còn <= ngưỡng).</summary>
        public DataTable SachSapHet(int nguong = 2) =>
            DataProvider.ExecuteQuery(
                "SELECT MaSach, TenSach, TenTacGia, SoLuong, SoLuongCon FROM vw_Sach " +
                "WHERE TrangThai = 1 AND SoLuongCon <= @n ORDER BY SoLuongCon ASC, TenSach", "@n", nguong);

        public DataTable SachTheoTheLoai() =>
            DataProvider.ExecuteQuery(
                "SELECT tl.TenTheLoai, ISNULL(SUM(s.SoLuong),0) AS SoCuon " +
                "FROM TheLoai tl LEFT JOIN Sach s ON s.MaTheLoai = tl.MaTheLoai " +
                "GROUP BY tl.TenTheLoai ORDER BY SoCuon DESC");
    }
}
