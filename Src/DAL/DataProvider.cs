using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using DTO;

namespace DAL
{
    /// <summary>
    /// Lớp truy cập CSDL dùng chung (ADO.NET).
    /// Mọi giá trị đầu vào đều dùng SqlParameter có kiểu dữ liệu tường minh (N-01, B-03).
    /// </summary>
    public static class DataProvider
    {
        private static string _connectionString;

        public static string ConnectionString
        {
            get
            {
                if (_connectionString == null)
                    _connectionString = ConfigurationManager.ConnectionStrings["QuanLyThuVien"]?.ConnectionString
                        ?? @"Data Source=.\SQLEXPRESS;Initial Catalog=QuanLyThuVien;Integrated Security=True";
                return _connectionString;
            }
            set => _connectionString = value;
        }

        /// <summary>Tạo SqlParameter tường minh tránh implicit conversion trên cột VARCHAR / DATE (N-01).</summary>
        public static SqlParameter Param(string name, object value, SqlDbType type, int size = 0)
        {
            var p = size > 0 ? new SqlParameter(name, type, size) : new SqlParameter(name, type);
            p.Value = value ?? DBNull.Value;
            return p;
        }

        /// <summary>Tạo SqlParameter VARCHAR cho các cột mã/SĐT/Email/TenDangNhap để dùng Index Seek.</summary>
        public static SqlParameter VarChar(string name, string value, int size) =>
            Param(name, string.IsNullOrEmpty(value) ? (object)DBNull.Value : value, SqlDbType.VarChar, size);

        /// <summary>Tạo SqlParameter BINARY(8) cho cột RowVersion (T-10).</summary>
        public static SqlParameter RowVersionParam(string name, byte[] rv) =>
            Param(name, rv != null && rv.Length == 8 ? (object)rv : DBNull.Value, SqlDbType.Binary, 8);

        /// <summary>Áp dụng chuỗi kết nối mới trong bộ nhớ và đặt lại cờ khởi tạo CSDL.</summary>
        public static void ResetConnection(string newConnectionString)
        {
            _connectionString = newConnectionString;
            SqlConnection.ClearAllPools();
            DatabaseInitializer.ResetInitializationFlag();
        }

        /// <summary>B-09 / N-06: Kiểm tra kết nối đến máy chủ SQL Server với timeout ngắn (5 giây).</summary>
        public static bool TestConnection(string connectionString, out string message)
        {
            try
            {
                var b = new SqlConnectionStringBuilder(connectionString) { ConnectTimeout = 5 };
                using (var conn = new SqlConnection(b.ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("SELECT @@SERVERNAME, DB_NAME(), SERVERPROPERTY('ProductVersion')", conn))
                    using (var rd = cmd.ExecuteReader())
                    {
                        rd.Read();
                        message = $"Kết nối thành công tới [{rd.GetValue(0)}] / CSDL [{rd.GetValue(1)}] (SQL Server {rd.GetValue(2)}).";
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                message = "Kết nối thất bại: " + ex.Message;
                return false;
            }
        }

        /// <summary>Trả về tên máy chủ và tên CSDL đang kết nối để hiển thị trên giao diện (L-05).</summary>
        public static string GetServerInfo()
        {
            try
            {
                var b = new SqlConnectionStringBuilder(ConnectionString);
                return $"{b.DataSource} / {b.InitialCatalog}";
            }
            catch
            {
                return "Chưa xác định";
            }
        }

        public static SqlConnection GetConnection()
        {
            DatabaseInitializer.EnsureDatabase();
            return new SqlConnection(ConnectionString);
        }

        /// <summary>Lấy ngày hiện tại theo đồng hồ SQL Server để đồng bộ giữa các máy trạm (T-03).</summary>
        public static DateTime GetServerDate() =>
            Convert.ToDateTime(ExecuteScalar("SELECT CAST(GETDATE() AS DATE)")).Date;

        /// <summary>Lấy thời điểm hiện tại theo đồng hồ SQL Server.</summary>
        public static DateTime GetServerNow() =>
            Convert.ToDateTime(ExecuteScalar("SELECT GETDATE()"));

        /// <summary>Sao lưu CSDL hiện tại ra file .bak (yêu cầu quyền SQL phù hợp trên máy chủ).</summary>
        public static void BackupDatabase(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new DomainException("Vui lòng chọn đường dẫn lưu tệp sao lưu (.bak).");
            try
            {
                var b = new SqlConnectionStringBuilder(ConnectionString);
                string dbName = b.InitialCatalog;
                string safeDb = dbName.Replace("]", "]]");
                using (var conn = GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand($"BACKUP DATABASE [{safeDb}] TO DISK = @path WITH FORMAT, INIT, NAME = @name", conn))
                    {
                        cmd.CommandTimeout = 180;
                        cmd.Parameters.Add(Param("@path", filePath, SqlDbType.NVarChar, 500));
                        cmd.Parameters.Add(Param("@name", $"QuanLyThuVien Full Backup {DateTime.Now:yyyy-MM-dd HH:mm}", SqlDbType.NVarChar, 128));
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        /// <summary>Phục hồi CSDL từ file .bak (chuyển về master, đặt SINGLE_USER rồi khôi phục MULTI_USER).</summary>
        public static void RestoreDatabase(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new DomainException("Vui lòng chọn tệp sao lưu (.bak) cần phục hồi.");
            try
            {
                var b = new SqlConnectionStringBuilder(ConnectionString);
                string dbName = b.InitialCatalog;
                string safeDb = dbName.Replace("]", "]]");
                var masterBuilder = new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master" };

                SqlConnection.ClearAllPools();
                using (var conn = new SqlConnection(masterBuilder.ConnectionString))
                {
                    conn.Open();
                    string sql =
                        $"ALTER DATABASE [{safeDb}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                        $"RESTORE DATABASE [{safeDb}] FROM DISK = @path WITH REPLACE; " +
                        $"ALTER DATABASE [{safeDb}] SET MULTI_USER;";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.Add(Param("@path", filePath, SqlDbType.NVarChar, 500));
                        cmd.ExecuteNonQuery();
                    }
                }
                SqlConnection.ClearAllPools();
                DatabaseInitializer.ResetInitializationFlag();
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        /// <summary>Dịch mã lỗi SqlException sang thông điệp nghiệp vụ/kỹ thuật rõ ràng (T-04).</summary>
        public static DataAccessException TranslateSqlException(SqlException ex)
        {
            switch (ex.Number)
            {
                case 2601:
                case 2627:
                    return new DataAccessException("Dữ liệu bị trùng lặp (đã tồn tại trong hệ thống).", false, ex.Number, ex);
                case 547:
                    return new DataAccessException("Dữ liệu đang được liên kết hoặc vi phạm ràng buộc toàn vẹn, không thể thực hiện.", false, ex.Number, ex);
                case 8152:
                case 2628:
                    return new DataAccessException("Dữ liệu nhập vượt quá độ dài tối đa cho phép của cơ sở dữ liệu.", false, ex.Number, ex);
                case 50000:
                    return new DataAccessException(ex.Message, false, ex.Number, ex);
                case 1205:
                    return new DataAccessException("Hệ thống đang bận do có giao dịch đồng thời (deadlock). Vui lòng thử lại.", false, ex.Number, ex);
                case -2:
                    return new DataAccessException("Hết thời gian chờ phản hồi từ máy chủ cơ sở dữ liệu. Vui lòng thử lại.", false, ex.Number, ex);
                case 53:
                case -1:
                case 2:
                case 233:
                case 18456:
                case 4060:
                    return new DataAccessException(
                        "Không thể kết nối đến cơ sở dữ liệu SQL Server:\n" + ex.Message +
                        "\n\nKiểm tra dịch vụ SQL Server hoặc bấm 'Cấu hình CSDL...' để kiểm tra chuỗi kết nối.",
                        true, ex.Number, ex);
                default:
                    return new DataAccessException("Lỗi cơ sở dữ liệu (mã " + ex.Number + "): " + ex.Message, false, ex.Number, ex);
            }
        }

        /// <summary>
        /// N-01: Gắn tham số có kiểu tường minh; hỗ trợ nhận trực tiếp SqlParameter hoặc cặp (tên, giá trị).
        /// </summary>
        private static SqlCommand CreateCommand(SqlConnection conn, string sql, object[] parameters)
        {
            var cmd = new SqlCommand(sql, conn);
            if (parameters != null)
            {
                int i = 0;
                while (i < parameters.Length)
                {
                    if (parameters[i] is SqlParameter sp)
                    {
                        cmd.Parameters.Add(sp);
                        i++;
                        continue;
                    }

                    string name = (string)parameters[i];
                    object val = i + 1 < parameters.Length ? parameters[i + 1] : null;
                    i += 2;
                    AddTypedParameter(cmd, name, val);
                }
            }
            return cmd;
        }

        public static void AddTypedParameter(SqlCommand cmd, string name, object val)
        {
            if (val == null || val == DBNull.Value)
            {
                cmd.Parameters.Add(new SqlParameter(name, DBNull.Value));
            }
            else if (val is DateTime dt)
            {
                var p = new SqlParameter(name, dt.TimeOfDay == TimeSpan.Zero ? SqlDbType.Date : SqlDbType.DateTime);
                p.Value = dt;
                cmd.Parameters.Add(p);
            }
            else if (val is int iv)
            {
                var p = new SqlParameter(name, SqlDbType.Int);
                p.Value = iv;
                cmd.Parameters.Add(p);
            }
            else if (val is decimal dv)
            {
                var p = new SqlParameter(name, SqlDbType.Decimal) { Precision = 18, Scale = 0, Value = dv };
                cmd.Parameters.Add(p);
            }
            else if (val is bool bv)
            {
                var p = new SqlParameter(name, SqlDbType.Bit) { Value = bv };
                cmd.Parameters.Add(p);
            }
            else if (val is byte[] bytes)
            {
                var p = new SqlParameter(name, SqlDbType.VarBinary, bytes.Length) { Value = bytes };
                cmd.Parameters.Add(p);
            }
            else if (val is string sv)
            {
                var p = new SqlParameter(name, SqlDbType.NVarChar, Math.Max(1, sv.Length)) { Value = sv };
                cmd.Parameters.Add(p);
            }
            else
            {
                cmd.Parameters.AddWithValue(name, val);
            }
        }

        public static DataTable ExecuteQuery(string sql, params object[] parameters)
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = CreateCommand(conn, sql, parameters))
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public static int ExecuteNonQuery(string sql, params object[] parameters)
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = CreateCommand(conn, sql, parameters))
                {
                    conn.Open();
                    return cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public static object ExecuteScalar(string sql, params object[] parameters)
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = CreateCommand(conn, sql, parameters))
                {
                    conn.Open();
                    return cmd.ExecuteScalar();
                }
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }
    }
}
