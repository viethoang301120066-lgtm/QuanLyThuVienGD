using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BLL;
using DTO;

namespace GUI
{
    public partial class frmMuonSach : Form
    {
        private readonly MuonTraBLL _muonTra = new MuonTraBLL();
        private readonly DocGiaBLL _docGia = new DocGiaBLL();
        private readonly SachBLL _sach = new SachBLL();
        private readonly Timer _tmrTimDG = new Timer { Interval = 250 };
        private bool _dangNapDocGia;

        /// <summary>Một cuốn sách trong danh sách chuẩn bị mượn.</summary>
        private class SachChon
        {
            public int Ma { get; set; }
            public string Ten { get; set; }
            public override string ToString() => $"[{Ma}] {Ten}";
        }

        public frmMuonSach()
        {
            InitializeComponent();
            UI.StyleGrid(dgvSach);
            txtTimDocGia.MaxLength = 100;
            txtTimSach.MaxLength = 200;
            _tmrTimDG.Tick += (s, ev) => { _tmrTimDG.Stop(); TaiDocGia(txtTimDocGia.Text); };
            Disposed += (s, ev) => _tmrTimDG.Dispose();
        }

        private void frmMuonSach_Load(object sender, EventArgs e)
        {
            UI.Try(() =>
            {
                DateTime serverToday = TaiKhoanBLL.GetServerDate();
                dtpHanTra.MinDate = serverToday.AddDays(1);
                dtpHanTra.MaxDate = serverToday.AddDays(QuyDinh.SoNgayMuonToiDa);
                dtpHanTra.Value = serverToday.AddDays(QuyDinh.SoNgayMuonMacDinh);
            });
            TaiDocGia("");
            TaiSach();
            txtTimDocGia.TextChanged += (s, ev) => { _tmrTimDG.Stop(); _tmrTimDG.Start(); };
            txtTimSach.TextChanged += (s, ev) => { tmrTimKiem.Stop(); tmrTimKiem.Start(); };
            lstSachMuon.DoubleClick += (s, ev) => btnBoChon_Click(null, null);
            lstSachMuon.KeyDown += (s, ev) => { if (ev.KeyCode == Keys.Delete) btnBoChon_Click(null, null); };
        }

        /// <summary>T-16: Lọc độc giả còn hạn đang hoạt động theo tên không dấu / mã / SĐT qua DocGiaBLL.Search.</summary>
        private void TaiDocGia(string tuKhoa)
        {
            UI.Try(() =>
            {
                _dangNapDocGia = true;
                try
                {
                    var dt = new DataTable();
                    dt.Columns.Add("Ma", typeof(int));
                    dt.Columns.Add("Ten", typeof(string));
                    foreach (DataRow r in _docGia.Search(tuKhoa ?? "", "ConHanHoatDong").Rows)
                        dt.Rows.Add(r["MaDocGia"], $"{r["MaDocGia"]} - {r["HoTen"]} - {r["SoDienThoai"]}");
                    UI.BindCombo(cbDocGia, dt);
                    cbDocGia.SelectedIndex = !string.IsNullOrWhiteSpace(tuKhoa) && dt.Rows.Count > 0 ? 0 : -1;
                }
                finally
                {
                    _dangNapDocGia = false;
                }
                CapNhatThongTinDocGia();
            });
        }

        private void TaiSach()
        {
            UI.Try(() =>
            {
                dgvSach.DataSource = _sach.Search(new SachFilter { TuKhoa = txtTimSach.Text, ChiHoatDong = true });
                UI.Columns(dgvSach, "MaSach:Mã", "TenSach:Tên sách", "TenTacGia:Tác giả", "SoLuongCon:Còn");
                dgvSach.Columns["MaSach"].FillWeight = 45;
                dgvSach.Columns["TenSach"].FillWeight = 230;
                dgvSach.Columns["TenTacGia"].FillWeight = 130;
                dgvSach.Columns["SoLuongCon"].FillWeight = 55;
            });
        }

        private void tmrTimKiem_Tick(object sender, EventArgs e)
        {
            tmrTimKiem.Stop();
            TaiSach();
        }

        private void dgvSach_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            foreach (DataGridViewRow r in dgvSach.Rows)
                if (Convert.ToInt32(r.Cells["SoLuongCon"].Value) <= 0)
                    r.DefaultCellStyle.ForeColor = Color.Silver;
        }

        private void cbDocGia_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_dangNapDocGia) return;
            CapNhatThongTinDocGia();
        }

        private void CapNhatThongTinDocGia()
        {
            int? ma = cbDocGia.SelectedIndex >= 0 ? UI.SelectedId(cbDocGia) : null;
            if (ma == null)
            {
                lblThongTinDG.Text = "Gõ tên (không dấu) / mã / SĐT vào ô Tìm ĐG để lọc nhanh độc giả còn hạn.";
                lblThongTinDG.ForeColor = Color.FromArgb(55, 65, 81);
                return;
            }
            UI.Try(() =>
            {
                var r = _docGia.GetById(ma.Value);
                if (r == null) return;
                int dangMuon = (int)r["DangMuon"], quaHan = (int)r["QuaHan"];
                DateTime hetHan = ((DateTime)r["NgayHetHan"]).Date;
                lblThongTinDG.Text = $"Thẻ hết hạn: {hetHan:dd/MM/yyyy}   |   " +
                                     $"Đang mượn: {dangMuon}/{QuyDinh.SoSachMuonToiDa}   |   Quá hạn: {quaHan}" +
                                     (quaHan > 0 ? "   -> KHÔNG ĐƯỢC MƯỢN" : "");
                lblThongTinDG.ForeColor = quaHan > 0 || dangMuon >= QuyDinh.SoSachMuonToiDa
                    ? Color.FromArgb(185, 28, 28) : Color.FromArgb(21, 128, 61);
            });
        }

        /// <summary>T-06: Bọc toàn bộ ThemSachDangChon trong UI.Try để bắt lỗi CSDL an toàn.</summary>
        private void ThemSachDangChon()
        {
            UI.Try(() =>
            {
                if (dgvSach.CurrentRow == null) return;
                var r = ((DataRowView)dgvSach.CurrentRow.DataBoundItem).Row;
                int ma = (int)r["MaSach"];
                if (Convert.ToInt32(r["SoLuongCon"]) <= 0) { UI.Warn("Sách này đã hết."); return; }
                if (lstSachMuon.Items.Cast<SachChon>().Any(s => s.Ma == ma)) { UI.Warn("Sách đã có trong danh sách chuẩn bị mượn."); return; }

                int? maDocGia = cbDocGia.SelectedIndex >= 0 ? UI.SelectedId(cbDocGia) : null;
                if (maDocGia.HasValue)
                {
                    var dg = _docGia.GetById(maDocGia.Value);
                    if (dg != null)
                    {
                        int dangMuon = (int)dg["DangMuon"];
                        if (dangMuon + lstSachMuon.Items.Count >= QuyDinh.SoSachMuonToiDa)
                        {
                            UI.Warn($"Độc giả đã mượn {dangMuon} cuốn, chỉ được mượn thêm tối đa {QuyDinh.SoSachMuonToiDa - dangMuon} cuốn.");
                            return;
                        }
                    }
                }
                else if (lstSachMuon.Items.Count >= QuyDinh.SoSachMuonToiDa)
                {
                    UI.Warn($"Tối đa mỗi phiếu chỉ được mượn {QuyDinh.SoSachMuonToiDa} cuốn.");
                    return;
                }

                lstSachMuon.Items.Add(new SachChon { Ma = ma, Ten = r["TenSach"].ToString() });
                CapNhatSoLuong();
            });
        }

        private void CapNhatSoLuong() => lblSoLuong.Text = $"{lstSachMuon.Items.Count}/{QuyDinh.SoSachMuonToiDa} cuốn";

        private void dgvSach_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) ThemSachDangChon();
        }

        private void btnThemSach_Click(object sender, EventArgs e) => ThemSachDangChon();

        private void btnBoChon_Click(object sender, EventArgs e)
        {
            if (lstSachMuon.SelectedItem != null) lstSachMuon.Items.Remove(lstSachMuon.SelectedItem);
            CapNhatSoLuong();
        }

        private void btnLapPhieu_Click(object sender, EventArgs e)
        {
            int? maDocGia = cbDocGia.SelectedIndex >= 0 ? UI.SelectedId(cbDocGia) : null;
            var ds = lstSachMuon.Items.Cast<SachChon>().Select(s => s.Ma).ToList();
            int maPhieu = 0;
            DateTime ngayMuonServer = DateTime.Today;
            if (!UI.Try(() =>
            {
                ngayMuonServer = TaiKhoanBLL.GetServerDate();
                maPhieu = _muonTra.MuonSach(maDocGia ?? 0, dtpHanTra.Value, ds);
            })) return;

            UI.Info($"Lập phiếu mượn số {maPhieu} thành công.\nHạn trả: {dtpHanTra.Value:dd/MM/yyyy}");
            if (UI.Confirm("In phiếu mượn?"))
                XuatFile.InPhieuMuon(maPhieu, cbDocGia.Text, ngayMuonServer, dtpHanTra.Value,
                    lstSachMuon.Items.Cast<SachChon>().Select(s => s.ToString()).ToList());
            lstSachMuon.Items.Clear();
            CapNhatSoLuong();
            TaiSach();
            TaiDocGia(txtTimDocGia.Text);
        }
    }
}
