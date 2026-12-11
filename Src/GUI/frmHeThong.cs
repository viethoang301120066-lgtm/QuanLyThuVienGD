using System;
using System.Drawing;
using System.Windows.Forms;
using BLL;
using DTO;

namespace GUI
{
    /// <summary>
    /// Quản trị hệ thống (chỉ Admin):
    ///  - Tab 1: Quy định thư viện động (lưu bảng CauHinhQuyDinh — B-06, N-05)
    ///  - Tab 2: Nhật ký thao tác (Audit Log — trang 12)
    ///  - Tab 3: Sao lưu, phục hồi & cấu hình kết nối CSDL (trang 13–14)
    /// </summary>
    public class frmHeThong : Form
    {
        private readonly HeThongBLL _bll = new HeThongBLL();
        private readonly TabControl tab = new TabControl { Dock = DockStyle.Fill };

        // Tab 1: Quy định
        private readonly TextBox txtTenDonVi = new TextBox { MaxLength = 200 };
        private readonly TextBox txtDiaChiDonVi = new TextBox { MaxLength = 200 };
        private readonly NumericUpDown numSachToiDa = new NumericUpDown { Minimum = 1, Maximum = 50 };
        private readonly NumericUpDown numNgayMacDinh = new NumericUpDown { Minimum = 1, Maximum = 365 };
        private readonly NumericUpDown numNgayToiDa = new NumericUpDown { Minimum = 1, Maximum = 365 };
        private readonly NumericUpDown numNgayGiaHan = new NumericUpDown { Minimum = 1, Maximum = 90 };
        private readonly NumericUpDown numLanGiaHan = new NumericUpDown { Minimum = 0, Maximum = 20 };
        private readonly NumericUpDown numTienPhat = new NumericUpDown { Minimum = 0, Maximum = 1000000, Increment = 1000, ThousandsSeparator = true };
        private readonly NumericUpDown numHanThe = new NumericUpDown { Minimum = 1, Maximum = 120 };
        private readonly NumericUpDown numSaiToiDa = new NumericUpDown { Minimum = 3, Maximum = 20 };
        private readonly NumericUpDown numPhutKhoa = new NumericUpDown { Minimum = 1, Maximum = 1440 };

        // Tab 2: Nhật ký
        private readonly TextBox txtTimNK = new TextBox { MaxLength = 100 };
        private readonly DateTimePicker dtpTuNgay = new DateTimePicker { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
        private readonly DateTimePicker dtpDenNgay = new DateTimePicker { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
        private readonly DataGridView dgvNhatKy = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label lblTongNK = new Label { Dock = DockStyle.Fill, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft };

        // Tab 3: Sao lưu & Phục hồi
        private readonly TextBox txtDuongDanBak = new TextBox { ReadOnly = true };

        public frmHeThong()
        {
            SuspendLayout();
            Text = "Hệ thống";
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.White;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1000, 640);

            tab.TabPages.Add(TaoTabQuyDinh());
            tab.TabPages.Add(TaoTabNhatKy());
            tab.TabPages.Add(TaoTabSaoLuu());
            Controls.Add(tab);

            ResumeLayout(false);
            PerformLayout();

            Load += (s, e) =>
            {
                NapCauHinh();
                TaiNhatKy();
            };
        }

        private TabPage TaoTabQuyDinh()
        {
            var page = new TabPage("Quy định thư viện")
            {
                BackColor = Color.White,
                Padding = new Padding(16),
                AutoScroll = true
            };
            var grp = new GroupBox
            {
                Text = "Tham số nghiệp vụ và thông tin đơn vị (lưu trực tiếp trong CSDL)",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(14, 12, 14, 14)
            };

            // TableLayoutPanel tự đo kích thước nhãn theo mọi mức DPI (100%/125%/150%/175%) nên không bao giờ tràn/đè chữ
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 6,
                RowCount = 8,
                Padding = new Padding(4, 6, 4, 4)
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Cột 0: nhãn trái
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125)); // Cột 1: ô số trái
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));  // Cột 2: khoảng trống giữa 2 cột
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Cột 3: nhãn phải
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145)); // Cột 4: ô số phải
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); // Cột 5: khoảng đệm phải (giữ cột 4 không bị kéo dài)
            for (int i = 0; i < 8; i++)
                tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            AddWideTextRow(tlp, 0, "Tên đơn vị (in trên phiếu)", txtTenDonVi, 1);
            AddWideTextRow(tlp, 1, "Dòng phụ / Địa chỉ đơn vị", txtDiaChiDonVi, 2);

            AddNumCell(tlp, 2, 0, "Số sách mượn tối đa / độc giả", numSachToiDa, 3);
            AddNumCell(tlp, 3, 0, "Số ngày mượn mặc định", numNgayMacDinh, 4);
            AddNumCell(tlp, 4, 0, "Số ngày mượn tối đa / phiếu", numNgayToiDa, 5);
            AddNumCell(tlp, 5, 0, "Số ngày cộng thêm khi gia hạn", numNgayGiaHan, 6);
            AddNumCell(tlp, 6, 0, "Số lần gia hạn tối đa", numLanGiaHan, 7);

            AddNumCell(tlp, 2, 3, "Tiền phạt quá hạn (đ/ngày/cuốn)", numTienPhat, 8);
            AddNumCell(tlp, 3, 3, "Thời hạn thẻ độc giả (tháng)", numHanThe, 9);
            AddNumCell(tlp, 4, 3, "Số lần nhập sai MK trước khi khóa", numSaiToiDa, 10);
            AddNumCell(tlp, 5, 3, "Thời gian khóa tạm tài khoản (phút)", numPhutKhoa, 11);

            var flpBtns = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 14, 0, 2)
            };

            var btnLuu = new Button
            {
                Text = "Lưu quy định",
                Size = new Size(150, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = UI.MauChinh,
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 12, 0),
                TabIndex = 12
            };
            btnLuu.Click += (s, e) => LuuCauHinh();

            var btnTaiLai = new Button
            {
                Text = "Tải lại",
                Size = new Size(110, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Margin = new Padding(0),
                TabIndex = 13
            };
            btnTaiLai.Click += (s, e) => NapCauHinh();

            flpBtns.Controls.Add(btnLuu);
            flpBtns.Controls.Add(btnTaiLai);
            tlp.Controls.Add(flpBtns, 0, 7);
            tlp.SetColumnSpan(flpBtns, 5);

            grp.Controls.Add(tlp);
            page.Controls.Add(grp);
            return page;
        }

        private static Label MakeFieldLabel(string text) => new Label
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 8, 14, 8)
        };

        private static void AddWideTextRow(TableLayoutPanel tlp, int row, string text, TextBox tb, int tabIndex)
        {
            tlp.Controls.Add(MakeFieldLabel(text), 0, row);
            tb.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            tb.Margin = new Padding(0, 5, 0, 5);
            tb.TabIndex = tabIndex;
            tlp.Controls.Add(tb, 1, row);
            tlp.SetColumnSpan(tb, 4);
        }

        private static void AddNumCell(TableLayoutPanel tlp, int row, int col, string text, NumericUpDown num, int tabIndex)
        {
            tlp.Controls.Add(MakeFieldLabel(text), col, row);
            num.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            num.Margin = new Padding(0, 5, 0, 5);
            num.TabIndex = tabIndex;
            tlp.Controls.Add(num, col + 1, row);
        }

        private TabPage TaoTabNhatKy()
        {
            var page = new TabPage("Nhật ký thao tác") { BackColor = Color.White, Padding = new Padding(8) };

            var pnlTop = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(2, 6, 2, 8)
            };
            pnlTop.Controls.Add(new Label { Text = "Tìm kiếm", AutoSize = true, Margin = new Padding(2, 8, 6, 4) });
            txtTimNK.Size = new Size(220, 28);
            txtTimNK.Margin = new Padding(0, 4, 14, 4);
            txtTimNK.TabIndex = 1;
            pnlTop.Controls.Add(txtTimNK);

            pnlTop.Controls.Add(new Label { Text = "Từ ngày", AutoSize = true, Margin = new Padding(0, 8, 6, 4) });
            dtpTuNgay.Size = new Size(140, 28);
            dtpTuNgay.Margin = new Padding(0, 4, 14, 4);
            dtpTuNgay.TabIndex = 2;
            pnlTop.Controls.Add(dtpTuNgay);

            pnlTop.Controls.Add(new Label { Text = "Đến", AutoSize = true, Margin = new Padding(0, 8, 6, 4) });
            dtpDenNgay.Size = new Size(140, 28);
            dtpDenNgay.Margin = new Padding(0, 4, 14, 4);
            dtpDenNgay.TabIndex = 3;
            pnlTop.Controls.Add(dtpDenNgay);

            var btnLoc = new Button
            {
                Text = "Lọc nhật ký",
                Size = new Size(120, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = UI.MauChinh,
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 2, 0, 4),
                TabIndex = 4
            };
            btnLoc.Click += (s, e) => TaiNhatKy();
            pnlTop.Controls.Add(btnLoc);

            var pnlBot = new Panel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(0, 4, 0, 4) };
            var btnXuat = new Button
            {
                Text = "Xuất Excel",
                Dock = DockStyle.Right,
                Width = 120,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(21, 128, 61),
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand,
                TabIndex = 5
            };
            btnXuat.Click += (s, e) => XuatFile.XuatExcel(dgvNhatKy, "Nhật ký thao tác");
            pnlBot.Controls.Add(lblTongNK);
            pnlBot.Controls.Add(btnXuat);

            UI.StyleGrid(dgvNhatKy);
            page.Controls.Add(dgvNhatKy);
            page.Controls.Add(pnlBot);
            page.Controls.Add(pnlTop);
            return page;
        }

        private TabPage TaoTabSaoLuu()
        {
            var page = new TabPage("Sao lưu & Kết nối")
            {
                BackColor = Color.White,
                Padding = new Padding(16),
                AutoScroll = true
            };

            var grpBak = new GroupBox
            {
                Text = "Sao lưu và phục hồi cơ sở dữ liệu (SQL Server .bak)",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(14, 10, 14, 14)
            };

            var tlpBak = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 3,
                Padding = new Padding(4, 4, 4, 4)
            };
            tlpBak.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpBak.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 520));
            tlpBak.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int i = 0; i < 3; i++) tlpBak.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblServer = new Label
            {
                Text = $"CSDL hiện tại: {TaiKhoanBLL.GetServerInfo()}",
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = UI.MauChinh,
                Margin = new Padding(0, 4, 0, 10)
            };
            tlpBak.Controls.Add(lblServer, 0, 0);
            tlpBak.SetColumnSpan(lblServer, 3);

            tlpBak.Controls.Add(MakeFieldLabel("Tệp sao lưu (.bak)"), 0, 1);
            txtDuongDanBak.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            txtDuongDanBak.Margin = new Padding(0, 5, 0, 5);
            tlpBak.Controls.Add(txtDuongDanBak, 1, 1);

            var flpBak = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 10, 0, 2)
            };
            var btnSaoLuu = new Button
            {
                Text = "Sao lưu CSDL...",
                Size = new Size(165, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 12, 0),
                TabIndex = 1
            };
            btnSaoLuu.Click += BtnSaoLuu_Click;

            var btnPhucHoi = new Button
            {
                Text = "Phục hồi từ .bak...",
                Size = new Size(175, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(239, 68, 68),
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand,
                Margin = new Padding(0),
                TabIndex = 2
            };
            btnPhucHoi.Click += BtnPhucHoi_Click;
            flpBak.Controls.Add(btnSaoLuu);
            flpBak.Controls.Add(btnPhucHoi);
            tlpBak.Controls.Add(flpBak, 1, 2);
            grpBak.Controls.Add(tlpBak);

            var spacer = new Panel { Dock = DockStyle.Top, Height = 12 };

            var grpConn = new GroupBox
            {
                Text = "Cấu hình kết nối máy chủ SQL Server (Cục bộ / Mạng LAN)",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(18, 16, 18, 16)
            };
            var btnCauHinh = new Button
            {
                Text = "Mở màn hình Cấu hình CSDL...",
                Size = new Size(265, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = UI.MauChinh,
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand,
                Margin = new Padding(0),
                TabIndex = 3
            };
            btnCauHinh.Click += (s, e) =>
            {
                using (var f = new frmCauHinhKetNoi()) f.ShowDialog(this);
            };
            var flpConn = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 6, 0, 2)
            };
            flpConn.Controls.Add(btnCauHinh);
            grpConn.Controls.Add(flpConn);

            page.Controls.Add(grpConn);
            page.Controls.Add(spacer);
            page.Controls.Add(grpBak);
            return page;
        }

        private void NapCauHinh()
        {
            UI.Try(() =>
            {
                var c = _bll.GetCauHinh();
                txtTenDonVi.Text = c.TenDonVi;
                txtDiaChiDonVi.Text = c.DiaChiDonVi;
                numSachToiDa.Value = Clamp(numSachToiDa, c.SoSachMuonToiDa);
                numNgayMacDinh.Value = Clamp(numNgayMacDinh, c.SoNgayMuonMacDinh);
                numNgayToiDa.Value = Clamp(numNgayToiDa, c.SoNgayMuonToiDa);
                numNgayGiaHan.Value = Clamp(numNgayGiaHan, c.SoNgayGiaHan);
                numLanGiaHan.Value = Clamp(numLanGiaHan, c.SoLanGiaHanToiDa);
                numTienPhat.Value = Clamp(numTienPhat, c.TienPhatMoiNgay);
                numHanThe.Value = Clamp(numHanThe, c.ThoiHanTheThang);
                numSaiToiDa.Value = Clamp(numSaiToiDa, c.SoLanSaiToiDa);
                numPhutKhoa.Value = Clamp(numPhutKhoa, c.PhutKhoaTaiKhoan);
            });
        }

        private static decimal Clamp(NumericUpDown n, decimal v) => Math.Max(n.Minimum, Math.Min(n.Maximum, v));

        private void LuuCauHinh()
        {
            var c = new CauHinhQuyDinhDTO
            {
                TenDonVi = txtTenDonVi.Text,
                DiaChiDonVi = txtDiaChiDonVi.Text,
                SoSachMuonToiDa = (int)numSachToiDa.Value,
                SoNgayMuonMacDinh = (int)numNgayMacDinh.Value,
                SoNgayMuonToiDa = (int)numNgayToiDa.Value,
                SoNgayGiaHan = (int)numNgayGiaHan.Value,
                SoLanGiaHanToiDa = (int)numLanGiaHan.Value,
                TienPhatMoiNgay = numTienPhat.Value,
                ThoiHanTheThang = (int)numHanThe.Value,
                SoLanSaiToiDa = (int)numSaiToiDa.Value,
                PhutKhoaTaiKhoan = (int)numPhutKhoa.Value
            };
            if (UI.Try(() => _bll.LuuCauHinh(c)))
            {
                UI.Info("Đã lưu quy định thư viện thành công. Thay đổi có hiệu lực ngay lập tức.");
                TaiNhatKy();
            }
        }

        private void TaiNhatKy()
        {
            UI.Try(() =>
            {
                DateTime? tu = dtpTuNgay.Checked ? dtpTuNgay.Value.Date : (DateTime?)null;
                DateTime? den = dtpDenNgay.Checked ? dtpDenNgay.Value.Date : (DateTime?)null;
                dgvNhatKy.DataSource = _bll.SearchNhatKy(txtTimNK.Text, tu, den);
                UI.Columns(dgvNhatKy, "MaNhatKy:Mã", "ThoiGian:Thời gian", "TenDangNhap:Tài khoản",
                    "HanhDong:Hành động", "BangDuLieu:Bảng", "MaBanGhi:Bản ghi", "ChiTiet:Chi tiết");
                dgvNhatKy.Columns["ThoiGian"].DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                dgvNhatKy.Columns["MaNhatKy"].FillWeight = 45;
                dgvNhatKy.Columns["ThoiGian"].FillWeight = 120;
                dgvNhatKy.Columns["TenDangNhap"].FillWeight = 85;
                dgvNhatKy.Columns["HanhDong"].FillWeight = 110;
                dgvNhatKy.Columns["BangDuLieu"].FillWeight = 90;
                dgvNhatKy.Columns["MaBanGhi"].FillWeight = 65;
                dgvNhatKy.Columns["ChiTiet"].FillWeight = 230;
                lblTongNK.Text = $"  Hiển thị {dgvNhatKy.Rows.Count} dòng nhật ký gần nhất.";
            });
        }

        private void BtnSaoLuu_Click(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "SQL Server Backup (*.bak)|*.bak",
                FileName = $"QuanLyThuVien_{DateTime.Now:yyyyMMdd_HHmm}.bak"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                txtDuongDanBak.Text = dlg.FileName;
                if (UI.Try(() => _bll.SaoLuuCSDL(dlg.FileName)))
                {
                    UI.Info($"Sao lưu CSDL thành công ra tệp:\n{dlg.FileName}");
                    TaiNhatKy();
                }
            }
        }

        private void BtnPhucHoi_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog { Filter = "SQL Server Backup (*.bak)|*.bak" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (!UI.Confirm($"CẢNH BÁO: Phục hồi từ tệp:\n{dlg.FileName}\nsẽ GHI ĐÈ toàn bộ dữ liệu hiện tại.\n\nBạn có chắc chắn muốn tiếp tục?"))
                    return;
                txtDuongDanBak.Text = dlg.FileName;
                if (UI.Try(() => _bll.PhucHoiCSDL(dlg.FileName)))
                {
                    UI.Info("Phục hồi cơ sở dữ liệu thành công.");
                    NapCauHinh();
                    TaiNhatKy();
                }
            }
        }
    }
}
