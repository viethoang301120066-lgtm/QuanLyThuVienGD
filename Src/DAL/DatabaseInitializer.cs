using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using DTO;

namespace DAL
{
    /// <summary>
    /// Khởi tạo và nâng cấp CSDL QuanLyThuVien an toàn trên ĐÚNG máy chủ được cấu hình trong App.config (L-05, T-15).
    /// - Không tự chuyển sang máy chủ khác.
    /// - Không nuốt lỗi; chỉ đặt _initialized = true sau khi hoàn tất thành công.
    /// - Đọc duy nhất từ EmbeddedResource (01_schema.sql, 02_seed.sql), chạy trong SqlTransaction.
    /// </summary>
    public static class DatabaseInitializer
    {
        private const int TargetSchemaVersion = 3;
        private static bool _initialized = false;
        private static readonly object _lock = new object();

        public static void ResetInitializationFlag()
        {
            lock (_lock) { _initialized = false; }
        }

        private static bool AutoCreateEnabled
        {
            get
            {
                string val = ConfigurationManager.AppSettings["AutoCreateDatabase"];
                if (string.IsNullOrWhiteSpace(val)) return true;
                return !string.Equals(val.Trim(), "false", StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void EnsureDatabase()
        {
            if (_initialized) return;
            lock (_lock)
            {
                if (_initialized) return;

                var builder = new SqlConnectionStringBuilder(DataProvider.ConnectionString);
                string targetDb = string.IsNullOrWhiteSpace(builder.InitialCatalog) ? "QuanLyThuVien" : builder.InitialCatalog;

                // 1. Thử kiểm tra CSDL đã tồn tại và đạt phiên bản lược đồ hiện hành chưa
                try
                {
                    using (var conn = new SqlConnection(builder.ConnectionString))
                    {
                        conn.Open();
                        if (IsAtTargetVersion(conn))
                        {
                            _initialized = true;
                            return;
                        }
                        // CSDL đã tồn tại nhưng thiếu bảng hoặc còn ở phiên bản lược đồ cũ -> nâng cấp an toàn
                        if (!AutoCreateEnabled)
                            throw new DataAccessException(
                                $"CSDL [{targetDb}] trên [{builder.DataSource}] chưa đúng phiên bản lược đồ ({TargetSchemaVersion}) " +
                                "và tùy chọn AutoCreateDatabase đang tắt. Hãy chạy Database/01_schema.sql.", true);

                        Log($"Nâng cấp lược đồ CSDL [{targetDb}] trên [{builder.DataSource}] lên v{TargetSchemaVersion}.");
                        ApplyEmbeddedScripts(conn);
                        _initialized = true;
                        return;
                    }
                }
                catch (SqlException ex) when (ex.Number == 4060 || ex.Number == 233)
                {
                    // 4060 = Cannot open database; 233 = Shared Memory đóng pipe khi CSDL đích chưa tồn tại -> kiểm tra lại qua master ở bước 2
                    Log($"Không mở được CSDL [{targetDb}] trên [{builder.DataSource}] (mã {ex.Number}), kiểm tra tồn tại qua master.");
                }
                catch (SqlException ex)
                {
                    Log($"Lỗi kết nối CSDL [{targetDb}] trên [{builder.DataSource}]: {ex.Message}");
                    throw DataProvider.TranslateSqlException(ex);
                }

                // 2. Tạo mới CSDL trên ĐÚNG máy chủ đã cấu hình nếu AutoCreateDatabase = true
                if (!AutoCreateEnabled)
                {
                    throw new DataAccessException(
                        $"CSDL [{targetDb}] chưa tồn tại trên máy chủ [{builder.DataSource}] và AutoCreateDatabase=false.\n" +
                        "Hãy chạy script Database/QuanLyThuVien.sql + 01_schema.sql hoặc bật AutoCreateDatabase=true trong App.config.",
                        true, 4060);
                }

                try
                {
                    var masterBuilder = new SqlConnectionStringBuilder(builder.ConnectionString)
                    {
                        InitialCatalog = "master"
                    };

                    using (var masterConn = new SqlConnection(masterBuilder.ConnectionString))
                    {
                        masterConn.Open();
                        string safeDbName = targetDb.Replace("]", "]]");
                        string createSql = $"IF DB_ID(@db) IS NULL EXEC(N'CREATE DATABASE [{safeDbName}]');";
                        using (var cmd = new SqlCommand(createSql, masterConn))
                        {
                            cmd.Parameters.AddWithValue("@db", targetDb);
                            cmd.ExecuteNonQuery();
                        }
                        Log($"Đã tạo CSDL [{targetDb}] trên [{builder.DataSource}].");

                        // Chuyển thẳng sang CSDL vừa tạo trên cùng kết nối & xóa pool cũ tránh lỗi 4060 cached
                        masterConn.ChangeDatabase(targetDb);
                        ApplyEmbeddedScripts(masterConn);
                    }
                    SqlConnection.ClearAllPools();

                    Log($"Khởi tạo thành công CSDL [{targetDb}] trên [{builder.DataSource}].");
                    _initialized = true;
                }
                catch (SqlException ex)
                {
                    Log($"Khởi tạo CSDL thất bại trên [{builder.DataSource}]: {ex.Message}");
                    throw DataProvider.TranslateSqlException(ex);
                }
            }
        }

        private static bool IsAtTargetVersion(SqlConnection conn)
        {
            const string sql =
                "IF OBJECT_ID(N'SchemaVersion', N'U') IS NOT NULL AND OBJECT_ID(N'TaiKhoan', N'U') IS NOT NULL " +
                "SELECT ISNULL(MAX(Version), 0) FROM SchemaVersion ELSE SELECT 0";
            using (var cmd = new SqlCommand(sql, conn))
            {
                int ver = Convert.ToInt32(cmd.ExecuteScalar());
                return ver >= TargetSchemaVersion;
            }
        }

        private static void ApplyEmbeddedScripts(SqlConnection conn)
        {
            string schemaSql = ReadEmbeddedResource("DAL.Resources.01_schema.sql");
            string seedSql = ReadEmbeddedResource("DAL.Resources.02_seed.sql");

            using (var tran = conn.BeginTransaction())
            {
                try
                {
                    ExecuteScriptBatches(conn, tran, schemaSql);
                    ExecuteScriptBatches(conn, tran, seedSql);
                    tran.Commit();
                }
                catch (Exception ex)
                {
                    try { tran.Rollback(); } catch { }
                    Log($"Lỗi thực thi script khởi tạo (đã Rollback): {ex.Message}");
                    throw;
                }
            }
        }

        private static string ReadEmbeddedResource(string resourceName)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException($"Không tìm thấy tài nguyên lược đồ nhúng: {resourceName}");
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    return reader.ReadToEnd();
            }
        }

        private static void ExecuteScriptBatches(SqlConnection conn, SqlTransaction tran, string script)
        {
            var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            foreach (var b in batches)
            {
                string sql = b.Trim();
                if (string.IsNullOrWhiteSpace(sql)) continue;
                using (var cmd = new SqlCommand(sql, conn, tran))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void Log(string message)
        {
            try
            {
                string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
                Trace.WriteLine(line);
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "QuanLyThuVien");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "db_init.log"), line + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
                // Không để lỗi ghi log làm gián đoạn luồng chính
            }
        }
    }
}
