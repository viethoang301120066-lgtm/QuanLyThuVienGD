using System;
using System.Collections.Generic;
using System.Data;

namespace DAL
{
    /// <summary>Truy cập bảng CauHinhQuyDinh và NhatKy thao tác.</summary>
    public class HeThongDAL
    {
        public Dictionary<string, string> GetAllQuyDinh()
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var dt = DataProvider.ExecuteQuery("SELECT Khoa, GiaTri FROM CauHinhQuyDinh");
            foreach (DataRow r in dt.Rows)
                dict[r["Khoa"].ToString()] = r["GiaTri"].ToString();
            return dict;
        }

        public void SaveQuyDinh(Dictionary<string, string> values)
        {
            foreach (var kv in values)
            {
                DataProvider.ExecuteNonQuery(
                    "IF EXISTS (SELECT 1 FROM CauHinhQuyDinh WHERE Khoa = @k) " +
                    "  UPDATE CauHinhQuyDinh SET GiaTri = @v WHERE Khoa = @k " +
                    "ELSE " +
                    "  INSERT INTO CauHinhQuyDinh (Khoa, GiaTri) VALUES (@k, @v)",
                    DataProvider.VarChar("@k", kv.Key, 50),
                    "@v", kv.Value ?? "");
            }
        }

        public void GhiNhatKy(string tenDangNhap, string hanhDong, string bangDuLieu, string maBanGhi, string chiTiet)
        {
            try
            {
                DataProvider.ExecuteNonQuery(
                    "INSERT INTO NhatKy (TenDangNhap, HanhDong, BangDuLieu, MaBanGhi, ChiTiet) " +
                    "VALUES (@u, @hd, @bang, @ma, @ct)",
                    DataProvider.VarChar("@u", tenDangNhap, 50),
                    "@hd", hanhDong ?? "",
                    "@bang", bangDuLieu ?? "",
                    "@ma", maBanGhi ?? "",
                    "@ct", chiTiet != null && chiTiet.Length > 500 ? chiTiet.Substring(0, 500) : (chiTiet ?? ""));
            }
            catch
            {
                // Không làm gián đoạn thao tác nghiệp vụ chính nếu ghi nhật ký gặp trục trặc phụ
            }
        }

        public DataTable SearchNhatKy(string tuKhoa, DateTime? tuNgay, DateTime? denNgay)
        {
            var pars = new List<object>();
            string sql =
                "SELECT TOP 500 MaNhatKy, ThoiGian, ISNULL(TenDangNhap, '') AS TenDangNhap, HanhDong, BangDuLieu, MaBanGhi, ChiTiet " +
                "FROM NhatKy WHERE 1=1" +
                SqlFilter.KeywordClause(tuKhoa, new[] { "TenDangNhap", "HanhDong", "BangDuLieu", "MaBanGhi", "ChiTiet" }, pars);
            if (tuNgay.HasValue)
            {
                sql += " AND ThoiGian >= @tu";
                pars.Add("@tu");
                pars.Add(tuNgay.Value.Date);
            }
            if (denNgay.HasValue)
            {
                sql += " AND ThoiGian < @den";
                pars.Add("@den");
                pars.Add(denNgay.Value.Date.AddDays(1));
            }
            return DataProvider.ExecuteQuery(sql + " ORDER BY MaNhatKy DESC", pars.ToArray());
        }
    }
}
