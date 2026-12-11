using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using BLL;

namespace GUI
{
    public partial class frmDashboard : Form
    {
        private static readonly Font FontCardValue = new Font("Segoe UI", 18F, FontStyle.Bold);
        private static readonly Font FontCardSub = new Font("Segoe UI", 8.5F);
        private static readonly Font FontBtnRefresh = new Font("Segoe UI", 9.5F, FontStyle.Bold);

        private readonly ThongKeBLL _thongKe = new ThongKeBLL();
        private readonly MuonTraBLL _muonTra = new MuonTraBLL();

        public frmDashboard()
        {
            InitializeComponent();
            UI.StyleGrid(dgvQuaHan);
            UI.StyleGrid(dgvTopSach);
            Resize += (s, e) => CapNhatKichThuocThe();
        }

        private void frmDashboard_Load(object sender, EventArgs e)
        {
            UI.Try(TaiDuLieu);
        }

        private void TaiDuLieu()
        {
            // 1. Thẻ số liệu (N-02: Dispose sạch các control cũ và tái sử dụng Font tĩnh, không rò rỉ GDI handle)
            var r = _thongKe.GetTongQuan();
            while (flpThe.Controls.Count > 0)
            {
                var ctrl = flpThe.Controls[0];
                flpThe.Controls.RemoveAt(0);
                ctrl.Dispose();
            }
            float scale = Math.Max(DeviceDpi / 96f, CurrentAutoScaleDimensions.Height / 96f);
            int cardH = Math.Max(104, (int)Math.Round(102f * scale));
            int btnW = Math.Max(110, (int)Math.Round(110f * scale));
            flpThe.Height = cardH + (int)Math.Round(14f * scale);

            int sapDenHan = Convert.ToInt32(r["SapDenHan"]);
            flpThe.Controls.Add(TaoThe("Đầu sách", r["DauSach"].ToString(), Color.FromArgb(37, 99, 235), cardH));
            flpThe.Controls.Add(TaoThe("Tổng số cuốn", r["TongCuon"].ToString(), Color.FromArgb(14, 165, 233), cardH));
            flpThe.Controls.Add(TaoThe("Độc giả", r["DocGia"].ToString(), Color.FromArgb(16, 185, 129), cardH));
            flpThe.Controls.Add(TaoThe("Đang mượn", r["DangMuon"].ToString(), Color.FromArgb(245, 158, 11), cardH,
                sapDenHan > 0 ? $"Sắp đến hạn: {sapDenHan}" : null));
            flpThe.Controls.Add(TaoThe("Quá hạn", r["QuaHan"].ToString(), Color.FromArgb(239, 68, 68), cardH));
            // N-10: định dạng tiền tệ thống nhất theo chuẩn vi-VN
            flpThe.Controls.Add(TaoThe("Tiền phạt (đ)", UI.Tien(Convert.ToDecimal(r["TongTienPhat"])),
                Color.FromArgb(139, 92, 246), cardH));

            var btnLamMoi = new Button
            {
                Size = new Size(btnW, cardH),
                BackColor = Color.White,
                ForeColor = UI.MauChinh,
                FlatStyle = FlatStyle.Flat,
                Font = FontBtnRefresh,
                Text = "↻ Làm mới\nsố liệu",
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 0),
                TabIndex = 0
            };
            btnLamMoi.FlatAppearance.BorderColor = UI.MauChinh;
            btnLamMoi.Click += (s, ev) => UI.Try(TaiDuLieu);
            flpThe.Controls.Add(btnLamMoi);
            CapNhatKichThuocThe();

            // 2. Biểu đồ cột: lượt mượn theo 6 tháng liên tục (N-11: trục tung chỉ hiện số nguyên)
            var sMuon = chartMuon.Series[0];
            sMuon.Points.Clear();
            int maxLuot = 0;
            foreach (DataRow row in _thongKe.MuonTheoThang().Rows)
            {
                int luot = Convert.ToInt32(row["SoLuot"]);
                if (luot > maxLuot) maxLuot = luot;
                int idx = sMuon.Points.AddXY(row["Thang"].ToString(), luot);
                sMuon.Points[idx].ToolTip = $"{row["Thang"]}: {luot} lượt mượn";
            }
            var axisY = chartMuon.ChartAreas[0].AxisY;
            axisY.Minimum = 0;
            axisY.Interval = maxLuot <= 10 ? 1 : Math.Ceiling(maxLuot / 5.0);
            axisY.LabelStyle.Format = "0";
            axisY.MajorGrid.LineColor = Color.FromArgb(229, 231, 235);

            // 3. Biểu đồ tròn: số cuốn theo thể loại
            var sTL = chartTheLoai.Series[0];
            sTL.Points.Clear();
            sTL["PieLabelStyle"] = "Outside";
            foreach (DataRow row in _thongKe.SachTheoTheLoai().Rows)
            {
                if (Convert.ToInt32(row["SoCuon"]) > 0)
                {
                    int idx = sTL.Points.AddXY(row["TenTheLoai"].ToString(), row["SoCuon"]);
                    sTL.Points[idx].LegendText = $"{row["TenTheLoai"]} ({row["SoCuon"]})";
                }
            }

            // 4. Sách quá hạn & Top 5 sách (N-09 đúng thứ tự cột, T-13 hiển thị kèm Tác giả)
            dgvQuaHan.DataSource = _muonTra.GetDangMuon("", "QuaHan");
            UI.Columns(dgvQuaHan, "HoTen:Độc giả", "SoDienThoai:SĐT", "TenSach:Sách", "HanTra:Hạn trả", "SoNgayTre:Trễ (ngày)");
            dgvQuaHan.Columns["HoTen"].FillWeight = 120;
            dgvQuaHan.Columns["SoDienThoai"].FillWeight = 95;
            dgvQuaHan.Columns["TenSach"].FillWeight = 150;
            dgvQuaHan.Columns["HanTra"].FillWeight = 92;
            dgvQuaHan.Columns["SoNgayTre"].FillWeight = 98;
            foreach (DataGridViewRow row in dgvQuaHan.Rows)
                row.DefaultCellStyle.BackColor = UI.MauCanhBao;

            dgvTopSach.DataSource = _thongKe.TopSachMuon(5);
            UI.Columns(dgvTopSach, "TenSach:Tên sách", "TenTacGia:Tác giả", "SoLuot:Lượt mượn");
            dgvTopSach.Columns["TenSach"].FillWeight = 170;
            dgvTopSach.Columns["TenTacGia"].FillWeight = 120;
            dgvTopSach.Columns["SoLuot"].FillWeight = 70;
        }

        private void CapNhatKichThuocThe()
        {
            if (flpThe.Controls.Count == 0) return;
            float scale = Math.Max(DeviceDpi / 96f, CurrentAutoScaleDimensions.Height / 96f);
            int tongRong = flpThe.ClientSize.Width;
            int soThe = 6;
            int btnWidth = (int)Math.Round(110 * scale);
            int khoangCach = (int)Math.Round(8 * scale);
            int minW = (int)Math.Round(130 * scale);
            int maxW = (int)Math.Round(210 * scale);
            int theWidth = (tongRong - btnWidth - (soThe * khoangCach) - (int)Math.Round(16 * scale)) / soThe;
            if (theWidth < minW) theWidth = minW;
            if (theWidth > maxW) theWidth = maxW;

            foreach (Control c in flpThe.Controls)
            {
                if (c is Panel pnl)
                {
                    pnl.Width = theWidth;
                    pnl.Margin = new Padding(0, 0, khoangCach, 0);
                }
            }
        }

        private static Panel TaoThe(string tieuDe, string giaTri, Color mau, int cardH, string phu = null)
        {
            var pnl = new Panel
            {
                Size = new Size(150, cardH),
                BackColor = mau,
                Margin = new Padding(0, 0, 8, 0),
                Padding = new Padding(10, 6, 8, 6)
            };
            var lblVal = new Label
            {
                Text = giaTri,
                ForeColor = Color.White,
                Font = FontCardValue,
                Dock = DockStyle.Top,
                AutoSize = true,
                UseMnemonic = false
            };
            var lblTitle = new Label
            {
                Text = tieuDe,
                ForeColor = Color.White,
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(0, 4, 0, 0),
                UseMnemonic = false
            };
            if (!string.IsNullOrEmpty(phu))
            {
                var lblSub = new Label
                {
                    Text = phu,
                    ForeColor = Color.FromArgb(255, 247, 237),
                    Font = FontCardSub,
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    UseMnemonic = false
                };
                pnl.Controls.Add(lblSub);
            }
            pnl.Controls.Add(lblTitle);
            pnl.Controls.Add(lblVal);
            return pnl;
        }
    }
}
