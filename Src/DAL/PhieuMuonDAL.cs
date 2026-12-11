using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading;
using DTO;

namespace DAL
{
    public class PhieuMuonDAL
    {
        /// <summary>
        /// L-03 & L-04 & T-03 & N-04:
        /// Tạo phiếu + chi tiết trong một SqlTransaction duy nhất:
        ///  - Khóa dòng DocGia (WITH UPDLOCK) để kiểm tra lại trạng thái, hạn thẻ, quá hạn, hạn mức tối đa và mượn trùng.
        ///  - Sắp xếp dsMaSach tăng dần trước khi khóa từng dòng Sach (WITH UPDLOCK) nhằm tránh deadlock.
        ///  - Tự động thử lại tối đa 2 lần nếu gặp SqlException 1205 (deadlock).
        ///  - Thống nhất sử dụng ngày của SQL Server (CAST(GETDATE() AS DATE)).
        /// </summary>
        public int TaoPhieu(PhieuMuonDTO p, List<int> dsMaSach, int soSachMuonToiDa, int soNgayMuonToiDa)
        {
            if (dsMaSach == null || dsMaSach.Count == 0)
                throw new DomainException("Chưa chọn sách nào.");

            // L-04: Khóa sách theo thứ tự MaSach tăng dần cố định để ngăn deadlock vòng tròn
            var sortedBookIds = dsMaSach.OrderBy(id => id).ToList();

            const int maxRetries = 2;
            for (int attempt = 0; attempt <= maxRetries; attempt++)
            {
                try
                {
                    return TaoPhieuInternal(p, sortedBookIds, soSachMuonToiDa, soNgayMuonToiDa);
                }
                catch (SqlException ex) when (ex.Number == 1205 && attempt < maxRetries)
                {
                    Thread.Sleep(100 * (attempt + 1));
                }
                catch (SqlException ex)
                {
                    throw DataProvider.TranslateSqlException(ex);
                }
            }
            throw new DataAccessException("Hệ thống đang bận do có giao dịch đồng thời (deadlock). Vui lòng thử lại.", false, 1205);
        }

        private static int TaoPhieuInternal(PhieuMuonDTO p, List<int> sortedBookIds, int soSachMuonToiDa, int soNgayMuonToiDa)
        {
            using (var conn = DataProvider.GetConnection())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        var cmd = conn.CreateCommand();
                        cmd.Transaction = tran;

                        // 1. Lấy ngày máy chủ & khóa dòng Độc giả (UPDLOCK)
                        cmd.CommandText =
                            "SELECT CAST(GETDATE() AS DATE) AS ServerToday, NgayHetHan, TrangThai " +
                            "FROM DocGia WITH (UPDLOCK) WHERE MaDocGia = @dg";
                        DataProvider.AddTypedParameter(cmd, "@dg", p.MaDocGia);
                        DateTime serverToday, ngayHetHan;
                        bool dgHoatDong;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read())
                                throw new DomainException("Độc giả không tồn tại hoặc đã bị xóa.");
                            serverToday = rd.GetDateTime(0).Date;
                            ngayHetHan = rd.GetDateTime(1).Date;
                            dgHoatDong = rd.GetBoolean(2);
                        }

                        if (!dgHoatDong)
                            throw new DomainException("Thẻ độc giả đang bị vô hiệu hóa, không thể lập phiếu mượn.");
                        if (ngayHetHan < serverToday)
                            throw new DomainException("Thẻ độc giả đã hết hạn.");
                        if (p.HanTra.Date <= serverToday)
                            throw new DomainException("Hạn trả phải sau ngày hôm nay.");
                        if (p.HanTra.Date > ngayHetHan)
                            throw new DomainException($"Hạn trả ({p.HanTra:dd/MM/yyyy}) không được vượt quá ngày hết hạn thẻ ({ngayHetHan:dd/MM/yyyy}).");
                        if (p.HanTra.Date > serverToday.AddDays(soNgayMuonToiDa))
                            throw new DomainException($"Thời hạn mượn tối đa là {soNgayMuonToiDa} ngày (đến {serverToday.AddDays(soNgayMuonToiDa):dd/MM/yyyy}).");

                        // 2. Kiểm tra lại số sách đang mượn & quá hạn ngay trong transaction
                        cmd.Parameters.Clear();
                        cmd.CommandText =
                            "SELECT " +
                            "  COUNT(*) AS DangMuon, " +
                            "  ISNULL(SUM(CASE WHEN ISNULL(ct.HanTra, pm.HanTra) < @today THEN 1 ELSE 0 END), 0) AS QuaHan " +
                            "FROM ChiTietPhieuMuon ct JOIN PhieuMuon pm ON pm.MaPhieu = ct.MaPhieu " +
                            "WHERE pm.MaDocGia = @dg AND ct.NgayTra IS NULL";
                        DataProvider.AddTypedParameter(cmd, "@dg", p.MaDocGia);
                        DataProvider.AddTypedParameter(cmd, "@today", serverToday);
                        int dangMuon, quaHan;
                        using (var rd = cmd.ExecuteReader())
                        {
                            rd.Read();
                            dangMuon = rd.GetInt32(0);
                            quaHan = rd.GetInt32(1);
                        }

                        if (quaHan > 0)
                            throw new DomainException("Độc giả đang có sách quá hạn chưa trả.");
                        if (dangMuon + sortedBookIds.Count > soSachMuonToiDa)
                            throw new DomainException(
                                $"Mỗi độc giả mượn tối đa {soSachMuonToiDa} cuốn (hiện đang mượn {dangMuon} cuốn).");

                        // 3. Khóa từng đầu sách theo thứ tự tăng dần, kiểm tra trạng thái, trùng đầu sách & tồn kho
                        foreach (int maSach in sortedBookIds)
                        {
                            cmd.Parameters.Clear();
                            cmd.CommandText =
                                "SELECT s.TenSach, s.TrangThai, " +
                                "  s.SoLuong - (SELECT COUNT(*) FROM ChiTietPhieuMuon ct WHERE ct.MaSach = s.MaSach AND ct.NgayTra IS NULL) AS Con, " +
                                "  (SELECT COUNT(*) FROM ChiTietPhieuMuon ct JOIN PhieuMuon pm ON pm.MaPhieu = ct.MaPhieu " +
                                "   WHERE pm.MaDocGia = @dg AND ct.MaSach = s.MaSach AND ct.NgayTra IS NULL) AS DangGiu " +
                                "FROM Sach s WITH (UPDLOCK) WHERE s.MaSach = @ms";
                            DataProvider.AddTypedParameter(cmd, "@dg", p.MaDocGia);
                            DataProvider.AddTypedParameter(cmd, "@ms", maSach);
                            using (var rd = cmd.ExecuteReader())
                            {
                                if (!rd.Read())
                                    throw new DomainException($"Sách mã {maSach} không còn tồn tại trong hệ thống.");
                                string tenSach = rd.GetString(0);
                                bool sachHoatDong = rd.GetBoolean(1);
                                int con = rd.GetInt32(2);
                                int dangGiu = rd.GetInt32(3);
                                if (!sachHoatDong)
                                    throw new DomainException($"Sách \"{tenSach}\" hiện đã ngừng lưu hành.");
                                if (dangGiu > 0)
                                    throw new DomainException($"Độc giả đang mượn cuốn \"{tenSach}\" chưa trả.");
                                if (con <= 0)
                                    throw new DomainException($"Sách \"{tenSach}\" hiện đã hết cuốn khả dụng.");
                            }
                        }

                        // 4. Ghi PhieuMuon & ChiTietPhieuMuon (lưu cả HanTra từng cuốn để hỗ trợ gia hạn từng cuốn)
                        cmd.Parameters.Clear();
                        cmd.CommandText =
                            "INSERT INTO PhieuMuon (MaDocGia, TenDangNhap, NgayMuon, HanTra, SoLanGiaHan) " +
                            "OUTPUT INSERTED.MaPhieu VALUES (@dg, @tk, @nm, @ht, 0)";
                        DataProvider.AddTypedParameter(cmd, "@dg", p.MaDocGia);
                        cmd.Parameters.Add(DataProvider.VarChar("@tk", p.TenDangNhap, 50));
                        DataProvider.AddTypedParameter(cmd, "@nm", serverToday);
                        DataProvider.AddTypedParameter(cmd, "@ht", p.HanTra.Date);
                        int maPhieu = Convert.ToInt32(cmd.ExecuteScalar());

                        foreach (int maSach in sortedBookIds)
                        {
                            cmd.Parameters.Clear();
                            cmd.CommandText = "INSERT INTO ChiTietPhieuMuon (MaPhieu, MaSach, HanTra, SoLanGiaHan) VALUES (@mp, @ms, @ht, 0)";
                            DataProvider.AddTypedParameter(cmd, "@mp", maPhieu);
                            DataProvider.AddTypedParameter(cmd, "@ms", maSach);
                            DataProvider.AddTypedParameter(cmd, "@ht", p.HanTra.Date);
                            cmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                        return maPhieu;
                    }
                    catch
                    {
                        try { tran.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>Danh sách sách đang được mượn (chưa trả). tinhTrang: "" | "QuaHan" | "SapDenHan".</summary>
        public DataTable GetDangMuon(string tuKhoa, string tinhTrang = "")
        {
            var pars = new List<object>();
            string sql =
                "SELECT ct.MaPhieu, ct.MaSach, s.TenSach, s.GiaBia, d.MaDocGia, d.HoTen, d.SoDienThoai, p.NgayMuon, " +
                "       ISNULL(ct.HanTra, p.HanTra) AS HanTra, " +
                "       CASE WHEN ct.SoLanGiaHan > p.SoLanGiaHan THEN ct.SoLanGiaHan ELSE p.SoLanGiaHan END AS SoLanGiaHan, " +
                "       CASE WHEN DATEDIFF(DAY, ISNULL(ct.HanTra, p.HanTra), CAST(GETDATE() AS DATE)) > 0 " +
                "            THEN DATEDIFF(DAY, ISNULL(ct.HanTra, p.HanTra), CAST(GETDATE() AS DATE)) ELSE 0 END AS SoNgayTre " +
                "FROM ChiTietPhieuMuon ct " +
                "JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                "JOIN Sach s ON s.MaSach = ct.MaSach " +
                "JOIN DocGia d ON d.MaDocGia = p.MaDocGia " +
                "WHERE ct.NgayTra IS NULL" +
                SqlFilter.KeywordClause(tuKhoa,
                    new[] { "ct.MaPhieu", "s.TenSach", "d.MaDocGia", "d.HoTen", "d.SoDienThoai" }, pars);

            if (tinhTrang == "QuaHan")
                sql += " AND ISNULL(ct.HanTra, p.HanTra) < CAST(GETDATE() AS DATE)";
            else if (tinhTrang == "SapDenHan")
                sql += " AND ISNULL(ct.HanTra, p.HanTra) BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, 3, CAST(GETDATE() AS DATE))";

            return DataProvider.ExecuteQuery(sql + " ORDER BY ISNULL(ct.HanTra, p.HanTra)", pars.ToArray());
        }

        /// <summary>Lịch sử mượn trả (đã trả), kèm trạng thái trả, tiền bồi thường và thủ thư nhận trả.</summary>
        public DataTable GetLichSu(string tuKhoa)
        {
            var pars = new List<object>();
            string sql =
                "SELECT ct.MaPhieu, s.TenSach, d.HoTen, p.NgayMuon, ISNULL(ct.HanTra, p.HanTra) AS HanTra, " +
                "       ct.NgayTra, ct.TienPhat, ct.TienBoiThuong, " +
                "       CASE ct.TrangThaiTra WHEN N'Hong' THEN N'Hỏng' WHEN N'Mat' THEN N'Mất' ELSE N'Bình thường' END AS TrangThaiTra, " +
                "       CASE WHEN ct.DaThuPhat = 1 THEN N'Đã thu' ELSE N'Chưa thu' END AS TinhTrangThu, " +
                "       ISNULL(tk.HoTen, ISNULL(ct.NguoiNhanTra, N'')) AS NguoiNhanTra " +
                "FROM ChiTietPhieuMuon ct " +
                "JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                "JOIN Sach s ON s.MaSach = ct.MaSach " +
                "JOIN DocGia d ON d.MaDocGia = p.MaDocGia " +
                "LEFT JOIN TaiKhoan tk ON tk.TenDangNhap = ct.NguoiNhanTra " +
                "WHERE ct.NgayTra IS NOT NULL" +
                SqlFilter.KeywordClause(tuKhoa, new[] { "ct.MaPhieu", "s.TenSach", "d.HoTen" }, pars);
            return DataProvider.ExecuteQuery(sql + " ORDER BY ct.NgayTra DESC, ct.MaPhieu DESC", pars.ToArray());
        }

        public DateTime? GetHanTra(int maPhieu, int maSach = 0)
        {
            if (maSach > 0)
            {
                return DataProvider.ExecuteScalar(
                    "SELECT ISNULL(ct.HanTra, p.HanTra) FROM ChiTietPhieuMuon ct " +
                    "JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu WHERE ct.MaPhieu = @mp AND ct.MaSach = @ms",
                    "@mp", maPhieu, "@ms", maSach) as DateTime?;
            }
            return DataProvider.ExecuteScalar("SELECT HanTra FROM PhieuMuon WHERE MaPhieu = @mp", "@mp", maPhieu) as DateTime?;
        }

        public bool TraSach(int maPhieu, int maSach, DateTime ngayTra, decimal tienPhat, string nguoiNhanTra = null) =>
            DataProvider.ExecuteNonQuery(
                "UPDATE ChiTietPhieuMuon SET NgayTra = @nt, TienPhat = @tp, TrangThaiTra = N'BinhThuong', DaThuPhat = 1, NguoiNhanTra = @nv " +
                "WHERE MaPhieu = @mp AND MaSach = @ms AND NgayTra IS NULL",
                "@nt", ngayTra.Date, "@tp", tienPhat, DataProvider.VarChar("@nv", nguoiNhanTra, 50),
                "@mp", maPhieu, "@ms", maSach) > 0;

        /// <summary>
        /// T-07, T-03 & Nâng cấp (Sách hỏng/mất, người nhận trả, trần phạt theo giá bìa, trạng thái thu):
        /// Trả nhiều cuốn sách nguyên tử trong 1 SqlTransaction theo ngày máy chủ.
        /// Nếu sách bị đánh dấu Mất (Mat), tự động giảm Sach.SoLuong đi 1 ngay trong cùng transaction.
        /// </summary>
        public Dictionary<string, KetQuaTraSachDTO> TraNhieuSach(
            IList<TraSachItemDTO> items, decimal tienPhatMoiNgay, string nguoiNhanTra, out DateTime serverToday)
        {
            if (items == null || items.Count == 0)
                throw new DomainException("Chưa chọn sách cần trả.");

            try
            {
                using (var conn = DataProvider.GetConnection())
                {
                    conn.Open();
                    using (var tran = conn.BeginTransaction())
                    {
                        try
                        {
                            var cmd = conn.CreateCommand();
                            cmd.Transaction = tran;
                            cmd.CommandText = "SELECT CAST(GETDATE() AS DATE)";
                            serverToday = Convert.ToDateTime(cmd.ExecuteScalar()).Date;

                            var ketQua = new Dictionary<string, KetQuaTraSachDTO>();
                            foreach (var item in items)
                            {
                                string trangThai = string.IsNullOrWhiteSpace(item.TrangThaiTra) ? "BinhThuong" : item.TrangThaiTra;
                                if (trangThai != "BinhThuong" && trangThai != "Hong" && trangThai != "Mat")
                                    throw new DomainException("Trạng thái trả sách không hợp lệ.");
                                if (item.TienBoiThuong < 0)
                                    throw new DomainException("Tiền bồi thường không được âm.");

                                cmd.Parameters.Clear();
                                cmd.CommandText =
                                    "SELECT ISNULL(ct.HanTra, p.HanTra) AS HanTra, s.GiaBia " +
                                    "FROM ChiTietPhieuMuon ct " +
                                    "JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                                    "JOIN Sach s ON s.MaSach = ct.MaSach " +
                                    "WHERE ct.MaPhieu = @mp AND ct.MaSach = @ms AND ct.NgayTra IS NULL";
                                DataProvider.AddTypedParameter(cmd, "@mp", item.MaPhieu);
                                DataProvider.AddTypedParameter(cmd, "@ms", item.MaSach);
                                DateTime hanTra;
                                decimal giaBia;
                                using (var rd = cmd.ExecuteReader())
                                {
                                    if (!rd.Read())
                                        throw new DomainException($"Sách \"{item.TenSach}\" (phiếu {item.MaPhieu}) không tồn tại hoặc đã được trả trước đó.");
                                    hanTra = rd.GetDateTime(0).Date;
                                    giaBia = rd.GetDecimal(1);
                                }

                                int soNgayTre = Math.Max(0, (serverToday - hanTra).Days);
                                decimal phat = soNgayTre * tienPhatMoiNgay;
                                // Áp dụng trần phạt tối đa bằng giá bìa (nếu đầu sách đã khai báo giá bìa > 0)
                                if (giaBia > 0 && phat > giaBia) phat = giaBia;

                                cmd.Parameters.Clear();
                                cmd.CommandText =
                                    "UPDATE ChiTietPhieuMuon " +
                                    "SET NgayTra = @nt, TienPhat = @tp, TrangThaiTra = @tt, TienBoiThuong = @bt, " +
                                    "    DaThuPhat = @dathu, NguoiNhanTra = @nv " +
                                    "WHERE MaPhieu = @mp AND MaSach = @ms AND NgayTra IS NULL";
                                DataProvider.AddTypedParameter(cmd, "@nt", serverToday);
                                DataProvider.AddTypedParameter(cmd, "@tp", phat);
                                DataProvider.AddTypedParameter(cmd, "@tt", trangThai);
                                DataProvider.AddTypedParameter(cmd, "@bt", item.TienBoiThuong);
                                DataProvider.AddTypedParameter(cmd, "@dathu", item.DaThuPhat);
                                cmd.Parameters.Add(DataProvider.VarChar("@nv", nguoiNhanTra, 50));
                                DataProvider.AddTypedParameter(cmd, "@mp", item.MaPhieu);
                                DataProvider.AddTypedParameter(cmd, "@ms", item.MaSach);
                                if (cmd.ExecuteNonQuery() == 0)
                                    throw new DomainException($"Sách \"{item.TenSach}\" (phiếu {item.MaPhieu}) đã được trả trước đó.");

                                // Nếu mất sách -> trừ 1 khỏi tổng số lượng kho (SoLuong)
                                if (trangThai == "Mat")
                                {
                                    cmd.Parameters.Clear();
                                    cmd.CommandText =
                                        "UPDATE Sach SET SoLuong = CASE WHEN SoLuong > 0 THEN SoLuong - 1 ELSE 0 END WHERE MaSach = @ms";
                                    DataProvider.AddTypedParameter(cmd, "@ms", item.MaSach);
                                    cmd.ExecuteNonQuery();
                                }

                                ketQua[$"{item.MaPhieu}:{item.MaSach}"] = new KetQuaTraSachDTO
                                {
                                    MaPhieu = item.MaPhieu,
                                    MaSach = item.MaSach,
                                    TienPhat = phat,
                                    TienBoiThuong = item.TienBoiThuong,
                                    TrangThaiTra = trangThai,
                                    DaThuPhat = item.DaThuPhat
                                };
                            }

                            tran.Commit();
                            return ketQua;
                        }
                        catch
                        {
                            try { tran.Rollback(); } catch { }
                            throw;
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                throw DataProvider.TranslateSqlException(ex);
            }
        }

        public bool DangMuonSachNay(int maDocGia, int maSach) =>
            Convert.ToInt32(DataProvider.ExecuteScalar(
                "SELECT COUNT(*) FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                "WHERE p.MaDocGia = @dg AND ct.MaSach = @ms AND ct.NgayTra IS NULL",
                "@dg", maDocGia, "@ms", maSach)) > 0;

        /// <summary>T-08: Lấy thông tin gia hạn cho từng cuốn sách cụ thể (hoặc cả phiếu nếu maSach == 0).</summary>
        public DataRow GetPhieuGiaHanInfo(int maPhieu, int maSach = 0)
        {
            if (maSach > 0)
            {
                var dtBook = DataProvider.ExecuteQuery(
                    "SELECT p.MaPhieu, ct.MaSach, ISNULL(ct.HanTra, p.HanTra) AS HanTra, " +
                    "       CASE WHEN ct.SoLanGiaHan > p.SoLanGiaHan THEN ct.SoLanGiaHan ELSE p.SoLanGiaHan END AS SoLanGiaHan, " +
                    "       d.MaDocGia, d.NgayHetHan, CAST(GETDATE() AS DATE) AS ServerToday, " +
                    "       (SELECT COUNT(*) FROM ChiTietPhieuMuon ct2 JOIN PhieuMuon p2 ON p2.MaPhieu = ct2.MaPhieu " +
                    "        WHERE p2.MaDocGia = d.MaDocGia AND ct2.NgayTra IS NULL AND ISNULL(ct2.HanTra, p2.HanTra) < CAST(GETDATE() AS DATE)) AS QuaHanDocGia " +
                    "FROM ChiTietPhieuMuon ct " +
                    "JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                    "JOIN DocGia d ON d.MaDocGia = p.MaDocGia " +
                    "WHERE ct.MaPhieu = @mp AND ct.MaSach = @ms AND ct.NgayTra IS NULL",
                    "@mp", maPhieu, "@ms", maSach);
                return dtBook.Rows.Count > 0 ? dtBook.Rows[0] : null;
            }

            var dt = DataProvider.ExecuteQuery(
                "SELECT p.MaPhieu, p.HanTra, p.SoLanGiaHan, d.MaDocGia, d.NgayHetHan, " +
                "       CAST(GETDATE() AS DATE) AS ServerToday, " +
                "       (SELECT COUNT(*) FROM ChiTietPhieuMuon ct2 JOIN PhieuMuon p2 ON p2.MaPhieu = ct2.MaPhieu " +
                "        WHERE p2.MaDocGia = d.MaDocGia AND ct2.NgayTra IS NULL AND ISNULL(ct2.HanTra, p2.HanTra) < CAST(GETDATE() AS DATE)) AS QuaHanDocGia " +
                "FROM PhieuMuon p JOIN DocGia d ON d.MaDocGia = p.MaDocGia " +
                "WHERE p.MaPhieu = @mp",
                "@mp", maPhieu);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        /// <summary>T-08: Gia hạn riêng cho từng cuốn sách đã chọn (không tự động kéo cả các cuốn khác trong phiếu).</summary>
        public bool GiaHanCuon(int maPhieu, int maSach, int soNgay, int soLanGiaHanToiDa) =>
            DataProvider.ExecuteNonQuery(
                "UPDATE ct " +
                "SET ct.HanTra = DATEADD(DAY, @ngay, ISNULL(ct.HanTra, p.HanTra)), " +
                "    ct.SoLanGiaHan = (CASE WHEN ct.SoLanGiaHan > p.SoLanGiaHan THEN ct.SoLanGiaHan ELSE p.SoLanGiaHan END) + 1 " +
                "FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                "WHERE ct.MaPhieu = @mp AND ct.MaSach = @ms AND ct.NgayTra IS NULL " +
                "  AND (CASE WHEN ct.SoLanGiaHan > p.SoLanGiaHan THEN ct.SoLanGiaHan ELSE p.SoLanGiaHan END) < @maxLan " +
                "  AND ISNULL(ct.HanTra, p.HanTra) >= CAST(GETDATE() AS DATE)",
                "@ngay", soNgay, "@mp", maPhieu, "@ms", maSach, "@maxLan", soLanGiaHanToiDa) > 0;

        /// <summary>Gia hạn toàn phiếu (tương thích ngược với các luồng gọi cũ).</summary>
        public bool GiaHanMuon(int maPhieu, int soNgay, int soLanGiaHanToiDa)
        {
            int rows = DataProvider.ExecuteNonQuery(
                "UPDATE PhieuMuon SET HanTra = DATEADD(DAY, @ngay, HanTra), SoLanGiaHan = SoLanGiaHan + 1 " +
                "WHERE MaPhieu = @mp AND SoLanGiaHan < @maxLan AND HanTra >= CAST(GETDATE() AS DATE)",
                "@ngay", soNgay, "@mp", maPhieu, "@maxLan", soLanGiaHanToiDa);
            if (rows > 0)
            {
                DataProvider.ExecuteNonQuery(
                    "UPDATE ct SET ct.HanTra = DATEADD(DAY, @ngay, ISNULL(ct.HanTra, p.HanTra)), ct.SoLanGiaHan = ct.SoLanGiaHan + 1 " +
                    "FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                    "WHERE ct.MaPhieu = @mp AND ct.NgayTra IS NULL",
                    "@ngay", soNgay, "@mp", maPhieu);
            }
            return rows > 0;
        }

        /// <summary>Hủy phiếu mượn nhập nhầm khi chưa có bất kỳ cuốn nào được trả (trong 1 transaction).</summary>
        public void HuyPhieu(int maPhieu)
        {
            try
            {
                using (var conn = DataProvider.GetConnection())
                {
                    conn.Open();
                    using (var tran = conn.BeginTransaction())
                    {
                        try
                        {
                            var cmd = conn.CreateCommand();
                            cmd.Transaction = tran;
                            cmd.CommandText = "SELECT COUNT(*) FROM PhieuMuon WITH (UPDLOCK) WHERE MaPhieu = @mp";
                            DataProvider.AddTypedParameter(cmd, "@mp", maPhieu);
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                                throw new DomainException($"Không tìm thấy phiếu mượn số {maPhieu}.");

                            cmd.Parameters.Clear();
                            cmd.CommandText = "SELECT COUNT(*) FROM ChiTietPhieuMuon WHERE MaPhieu = @mp AND NgayTra IS NOT NULL";
                            DataProvider.AddTypedParameter(cmd, "@mp", maPhieu);
                            if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                                throw new DomainException("Phiếu mượn đã có sách được trả, không thể hủy.");

                            cmd.Parameters.Clear();
                            cmd.CommandText = "DELETE FROM ChiTietPhieuMuon WHERE MaPhieu = @mp";
                            DataProvider.AddTypedParameter(cmd, "@mp", maPhieu);
                            cmd.ExecuteNonQuery();

                            cmd.Parameters.Clear();
                            cmd.CommandText = "DELETE FROM PhieuMuon WHERE MaPhieu = @mp";
                            DataProvider.AddTypedParameter(cmd, "@mp", maPhieu);
                            cmd.ExecuteNonQuery();

                            tran.Commit();
                        }
                        catch
                        {
                            try { tran.Rollback(); } catch { }
                            throw;
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                throw DataProvider.TranslateSqlException(ex);
            }
        }

        public DataRow GetPhieuMuonInfo(int maPhieu)
        {
            var dt = DataProvider.ExecuteQuery(
                "SELECT p.MaPhieu, p.NgayMuon, p.HanTra, d.MaDocGia, d.HoTen AS TenDocGia, d.SoDienThoai, tk.HoTen AS ThuThu " +
                "FROM PhieuMuon p JOIN DocGia d ON d.MaDocGia = p.MaDocGia " +
                "LEFT JOIN TaiKhoan tk ON tk.TenDangNhap = p.TenDangNhap " +
                "WHERE p.MaPhieu = @mp", "@mp", maPhieu);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        /// <summary>N-05: Lấy danh sách sách thuộc một phiếu để in lại phiếu mượn chính xác.</summary>
        public DataTable GetChiTietPhieuMuon(int maPhieu) =>
            DataProvider.ExecuteQuery(
                "SELECT ct.MaSach, s.TenSach, ISNULL(ct.HanTra, p.HanTra) AS HanTra " +
                "FROM ChiTietPhieuMuon ct JOIN PhieuMuon p ON p.MaPhieu = ct.MaPhieu " +
                "JOIN Sach s ON s.MaSach = ct.MaSach WHERE ct.MaPhieu = @mp ORDER BY ct.MaSach",
                "@mp", maPhieu);
    }
}
