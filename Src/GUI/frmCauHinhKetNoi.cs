using System;
using System.Configuration;
using System.Drawing;
using System.Windows.Forms;
using BLL;

namespace GUI
{
    /// <summary>
    /// B-09 & N-06: Màn hình cấu hình kết nối SQL Server trực quan, có nút "Kiểm tra kết nối"
    /// và tùy chọn mã hóa mục connectionStrings bằng DPAPI (DataProtectionConfigurationProvider).
    /// </summary>
    public class frmCauHinhKetNoi : Form
    {
        private readonly TextBox txtServer = new TextBox();
        private readonly TextBox txtDatabase = new TextBox();
        private readonly RadioButton radWinAuth = new RadioButton();
        private readonly RadioButton radSqlAuth = new RadioButton();
        private readonly TextBox txtUser = new TextBox();
        private readonly TextBox txtPassword = new TextBox();
        private readonly CheckBox chkAutoCreate = new CheckBox();
        private readonly CheckBox chkMaHoaDpapi = new CheckBox();
        private readonly Label lblTrangThai = new Label();
        private readonly Button btnKiemTra = new Button();
        private readonly Button btnLuu = new Button();
        private readonly Button btnHuy = new Button();

        public frmCauHinhKetNoi()
        {
            SuspendLayout();
            Text = "Cấu hình kết nối SQL Server";
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(510, 420);

            int y = 20;
            AddRow("Máy chủ (Server)", txtServer, ref y, 0);
            AddRow("Tên CSDL", txtDatabase, ref y, 1);

            radWinAuth.Text = "Windows Authentication (cục bộ / domain)";
            radWinAuth.Location = new Point(30, y);
            radWinAuth.AutoSize = true;
            radWinAuth.Checked = true;
            radWinAuth.TabIndex = 2;
            radWinAuth.CheckedChanged += (s, e) => CapNhatAuth();
            Controls.Add(radWinAuth);
            y += 30;

            radSqlAuth.Text = "SQL Server Authentication (mạng LAN)";
            radSqlAuth.Location = new Point(30, y);
            radSqlAuth.AutoSize = true;
            radSqlAuth.TabIndex = 3;
            radSqlAuth.CheckedChanged += (s, e) => CapNhatAuth();
            Controls.Add(radSqlAuth);
            y += 34;

            AddRow("SQL User", txtUser, ref y, 4);
            txtPassword.UseSystemPasswordChar = true;
            AddRow("SQL Password", txtPassword, ref y, 5);

            chkAutoCreate.Text = "Tự động tạo / nâng cấp CSDL nếu chưa có (tắt khi chạy LAN)";
            chkAutoCreate.Location = new Point(30, y);
            chkAutoCreate.AutoSize = true;
            chkAutoCreate.TabIndex = 6;
            Controls.Add(chkAutoCreate);
            y += 30;

            chkMaHoaDpapi.Text = "Mã hóa chuỗi kết nối trong App.config bằng DPAPI (khuyên dùng)";
            chkMaHoaDpapi.Location = new Point(30, y);
            chkMaHoaDpapi.AutoSize = true;
            chkMaHoaDpapi.TabIndex = 7;
            Controls.Add(chkMaHoaDpapi);
            y += 34;

            lblTrangThai.Location = new Point(30, y);
            lblTrangThai.Size = new Size(450, 44);
            lblTrangThai.ForeColor = Color.DimGray;
            lblTrangThai.Font = new Font("Segoe UI", 9F);
            Controls.Add(lblTrangThai);
            y += 50;

            btnKiemTra.Text = "Kiểm tra kết nối";
            btnKiemTra.Location = new Point(30, y);
            btnKiemTra.Size = new Size(165, 36);
            btnKiemTra.FlatStyle = FlatStyle.Flat;
            btnKiemTra.BackColor = Color.White;
            btnKiemTra.TabIndex = 8;
            btnKiemTra.Click += btnKiemTra_Click;
            Controls.Add(btnKiemTra);

            btnLuu.Text = "Lưu cấu hình";
            btnLuu.Location = new Point(225, y);
            btnLuu.Size = new Size(135, 36);
            btnLuu.FlatStyle = FlatStyle.Flat;
            btnLuu.BackColor = UI.MauChinh;
            btnLuu.ForeColor = Color.White;
            btnLuu.UseVisualStyleBackColor = false;
            btnLuu.TabIndex = 9;
            btnLuu.Click += btnLuu_Click;
            Controls.Add(btnLuu);

            btnHuy.Text = "Đóng";
            btnHuy.Location = new Point(370, y);
            btnHuy.Size = new Size(110, 36);
            btnHuy.FlatStyle = FlatStyle.Flat;
            btnHuy.BackColor = Color.White;
            btnHuy.TabIndex = 10;
            btnHuy.Click += (s, e) => Close();
            Controls.Add(btnHuy);

            AcceptButton = btnLuu;
            CancelButton = btnHuy;

            ResumeLayout(false);
            PerformLayout();

            NapCauHinhHienTai();
        }

        private void AddRow(string labelText, TextBox tb, ref int y, int tabIndex)
        {
            var lbl = new Label { Text = labelText, Location = new Point(30, y + 4), AutoSize = true };
            tb.Location = new Point(175, y);
            tb.Size = new Size(305, 28);
            tb.MaxLength = 150;
            tb.TabIndex = tabIndex;
            Controls.Add(lbl);
            Controls.Add(tb);
            y += 38;
        }

        private void CapNhatAuth()
        {
            bool sql = radSqlAuth.Checked;
            txtUser.Enabled = sql;
            txtPassword.Enabled = sql;
        }

        private void NapCauHinhHienTai()
        {
            string cs = HeThongBLL.GetCurrentConnectionString() ?? "";
            txtServer.Text = DocGiaTri(cs, "Data Source", @".\SQLEXPRESS");
            txtDatabase.Text = DocGiaTri(cs, "Initial Catalog", "QuanLyThuVien");
            string intSec = DocGiaTri(cs, "Integrated Security", "True");
            bool winAuth = intSec.Equals("True", StringComparison.OrdinalIgnoreCase) || intSec.Equals("SSPI", StringComparison.OrdinalIgnoreCase);
            radWinAuth.Checked = winAuth;
            radSqlAuth.Checked = !winAuth;
            txtUser.Text = DocGiaTri(cs, "User ID", "");
            txtPassword.Text = DocGiaTri(cs, "Password", "");

            string autoVal = ConfigurationManager.AppSettings["AutoCreateDatabase"];
            chkAutoCreate.Checked = string.IsNullOrWhiteSpace(autoVal) || !autoVal.Equals("false", StringComparison.OrdinalIgnoreCase);

            try
            {
                var cfg = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                chkMaHoaDpapi.Checked = cfg.ConnectionStrings.SectionInformation.IsProtected;
            }
            catch { }
            CapNhatAuth();
        }

        private static string DocGiaTri(string cs, string key, string macDinh)
        {
            foreach (var part in cs.Split(';'))
            {
                int idx = part.IndexOf('=');
                if (idx <= 0) continue;
                string k = part.Substring(0, idx).Trim();
                if (k.Equals(key, StringComparison.OrdinalIgnoreCase))
                    return part.Substring(idx + 1).Trim();
            }
            return macDinh;
        }

        private string TaoChuoiKetNoi()
        {
            string server = txtServer.Text.Trim();
            string db = txtDatabase.Text.Trim();
            if (string.IsNullOrEmpty(server) || string.IsNullOrEmpty(db))
                throw new BusinessException("Vui lòng nhập đầy đủ tên máy chủ và tên CSDL.");

            if (radWinAuth.Checked)
                return $"Data Source={server};Initial Catalog={db};Integrated Security=True";

            if (string.IsNullOrWhiteSpace(txtUser.Text))
                throw new BusinessException("Vui lòng nhập tên người dùng SQL Server.");
            return $"Data Source={server};Initial Catalog={db};User ID={txtUser.Text.Trim()};Password={txtPassword.Text};Encrypt=False";
        }

        private void btnKiemTra_Click(object sender, EventArgs e)
        {
            UI.Try(() =>
            {
                string cs = TaoChuoiKetNoi();
                Cursor = Cursors.WaitCursor;
                try
                {
                    bool ok = HeThongBLL.TestConnection(cs, out string msg);
                    lblTrangThai.Text = msg;
                    lblTrangThai.ForeColor = ok ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
                }
                finally { Cursor = Cursors.Default; }
            });
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            UI.Try(() =>
            {
                string cs = TaoChuoiKetNoi();
                var cfg = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var setting = cfg.ConnectionStrings.ConnectionStrings["QuanLyThuVien"];
                if (setting == null)
                    cfg.ConnectionStrings.ConnectionStrings.Add(new ConnectionStringSettings("QuanLyThuVien", cs, "System.Data.SqlClient"));
                else
                    setting.ConnectionString = cs;

                if (cfg.AppSettings.Settings["AutoCreateDatabase"] == null)
                    cfg.AppSettings.Settings.Add("AutoCreateDatabase", chkAutoCreate.Checked ? "true" : "false");
                else
                    cfg.AppSettings.Settings["AutoCreateDatabase"].Value = chkAutoCreate.Checked ? "true" : "false";

                if (chkMaHoaDpapi.Checked && !cfg.ConnectionStrings.SectionInformation.IsProtected)
                    cfg.ConnectionStrings.SectionInformation.ProtectSection("DataProtectionConfigurationProvider");
                else if (!chkMaHoaDpapi.Checked && cfg.ConnectionStrings.SectionInformation.IsProtected)
                    cfg.ConnectionStrings.SectionInformation.UnprotectSection();

                cfg.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("connectionStrings");
                ConfigurationManager.RefreshSection("appSettings");
                HeThongBLL.ApDungChuoiKetNoi(cs);

                UI.Info("Đã lưu và áp dụng cấu hình kết nối thành công.");
                DialogResult = DialogResult.OK;
                Close();
            });
        }
    }
}
