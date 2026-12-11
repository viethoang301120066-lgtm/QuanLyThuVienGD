using System;
using System.Collections.Generic;
using System.Linq;

namespace DAL
{
    /// <summary>
    /// Hỗ trợ tìm kiếm thông minh (T-01):
    ///  - Không phân biệt hoa/thường và toàn bộ dấu tiếng Việt kể cả Đ/đ, ă/â/ê/ô/ơ/ư
    ///    ("dac nhan tam" -> "Đắc nhân tâm", "mat biec" -> "Mắt biếc", "luoc su" -> "Lược sử thời gian").
    ///  - Nhiều từ khóa: mỗi từ phải xuất hiện ở ít nhất một cột (thứ tự tự do).
    ///  - Thoát các ký tự đại diện LIKE ([ , % , _) an toàn.
    /// </summary>
    internal static class SqlFilter
    {
        private static string EscapeLike(string s) =>
            s.Replace("[", "[[]")
             .Replace("%", "[%]")
             .Replace("_", "[_]");

        private static string NormalizeD(string s) =>
            s.Replace('\u0110', 'D').Replace('\u0111', 'd');

        public static string KeywordClause(string tuKhoa, string[] columns, List<object> pars)
        {
            if (string.IsNullOrWhiteSpace(tuKhoa)) return "";
            var words = tuKhoa.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var parts = new List<string>();
            foreach (var w in words)
            {
                string p = "@kw" + parts.Count;
                pars.Add(p);
                pars.Add("%" + EscapeLike(NormalizeD(w)) + "%");
                parts.Add("(" + string.Join(" OR ",
                    columns.Select(c =>
                        $"REPLACE(REPLACE(CAST({c} AS NVARCHAR(200)), NCHAR(272), N'D'), NCHAR(273), N'd') COLLATE Latin1_General_100_CI_AI LIKE {p}")) + ")");
            }
            return " AND " + string.Join(" AND ", parts);
        }
    }
}
