using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace GUI
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // T-06: Đăng ký 2 bộ xử lý ngoại lệ toàn cục tránh hộp thoại sập mặc định của .NET
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => XuLyLoiToanCuc(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                if (e.ExceptionObject is Exception ex) XuLyLoiToanCuc(ex);
            };

            // Vòng lặp: đăng nhập -> màn hình chính -> (đăng xuất) -> đăng nhập lại
            while (true)
            {
                using (var login = new frmDangNhap())
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                }
                using (var main = new frmMain())
                {
                    Application.Run(main);
                    if (!main.DangXuat) return;
                }
            }
        }

        private static void XuLyLoiToanCuc(Exception ex)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "QuanLyThuVien");
                Directory.CreateDirectory(dir);
                string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{new string('-', 60)}{Environment.NewLine}";
                File.AppendAllText(Path.Combine(dir, "error.log"), entry, Encoding.UTF8);
            }
            catch { }

            MessageBox.Show(
                "Đã xảy ra lỗi ngoài dự kiến:\n" + ex.Message +
                "\n\nChi tiết kỹ thuật đã được ghi nhận vào tệp nhật ký lỗi (error.log).",
                "Lỗi hệ thống", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
