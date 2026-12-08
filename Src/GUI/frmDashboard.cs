using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using BLL;

namespace GUI
{
    public partial class frmDashboard : Form
    {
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
            // 1. Thẻ số liệu
            var r = _thongKe.GetTongQuan();
            flpThe.Controls.Clear();
            flpThe.Controls.Add(TaoThe("Đầu sách", r["DauSach"].ToString(), Color.FromArgb(37, 99, 235)));
            flpThe.Controls.Add(TaoThe("Tổng số cuốn", r["TongCuon"].ToString(), Color.FromArgb(14, 165, 233)));
            flpThe.Controls.Add(TaoThe("Độc giả", r["DocGia"].ToString(), Color.FromArgb(16, 185, 129)));
            flpThe.Controls.Add(TaoThe("Đang mượn", r["DangMuon"].ToString(), Color.FromArgb(245, 158, 11)));
            flpThe.Controls.Add(TaoThe("Quá hạn", r["QuaHan"].ToString(), Color.FromArgb(239, 68, 68)));
            flpThe.Controls.Add(TaoThe("Tiền phạt (đ)", Convert.ToDecimal(r["TongTienPhat"]).ToString("#,##0"),
                Color.FromArgb(139, 92, 246)));

            var btnLamMoi = new Button
            {
                Size = new Size(110, 90),
                BackColor = Color.White,
                ForeColor = UI.MauChinh,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Text = "↻ Làm mới\nsố liệu",
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 0)
            };
            btnLamMoi.FlatAppearance.BorderColor = UI.MauChinh;
            btnLamMoi.Click += (s, ev) => UI.Try(TaiDuLieu);
            flpThe.Controls.Add(btnLamMoi);
            CapNhatKichThuocThe();

            // 2. Biểu đồ cột: lượt mượn theo 6 tháng liên tục
            var sMuon = chartMuon.Series[0];
            sMuon.Points.Clear();
            foreach (DataRow row in _thongKe.MuonTheoThang().Rows)
            {
                int idx = sMuon.Points.AddXY(row["Thang"].ToString(), row["SoLuot"]);
                sMuon.Points[idx].ToolTip = $"{row["Thang"]}: {row["SoLuot"]} lượt mượn";
            }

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

            // 4. Sách quá hạn & top sách
            dgvQuaHan.DataSource = _muonTra.GetDangMuon("", true);
            UI.Columns(dgvQuaHan, "HoTen:Độc giả", "SoDienThoai:SĐT", "TenSach:Sách", "HanTra:Hạn trả", "SoNgayTre:Trễ (ngày)");
            foreach (DataGridViewRow row in dgvQuaHan.Rows)
                row.DefaultCellStyle.BackColor = UI.MauCanhBao;

            dgvTopSach.DataSource = _thongKe.TopSachMuon(5);
            UI.Columns(dgvTopSach, "TenSach:Tên sách", "SoLuot:Lượt mượn");
        }

        private void CapNhatKichThuocThe()
        {
            if (flpThe.Controls.Count == 0) return;
            int tongRong = flpThe.ClientSize.Width;
            int soThe = 6;
            int btnWidth = 110;
            int khoangCach = 8;
            int theWidth = (tongRong - btnWidth - (soThe * khoangCach) - 16) / soThe;
            if (theWidth < 130) theWidth = 130;
            if (theWidth > 185) theWidth = 185;

            foreach (Control c in flpThe.Controls)
            {
                if (c is Panel pnl)
                {
                    pnl.Width = theWidth;
                    pnl.Margin = new Padding(0, 0, khoangCach, 0);
                }
            }
        }

        private static Panel TaoThe(string tieuDe, string giaTri, Color mau)
        {
            var pnl = new Panel { Size = new Size(150, 90), BackColor = mau, Margin = new Padding(0, 0, 8, 0) };
            pnl.Controls.Add(new Label
            {
                Text = giaTri, ForeColor = Color.White, Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                Location = new Point(10, 8), AutoSize = true
            });
            pnl.Controls.Add(new Label
            {
                Text = tieuDe, ForeColor = Color.White, Location = new Point(12, 58), AutoSize = true
            });
            return pnl;
        }
    }
}
