using System;
using System.Data;
using System.Windows.Forms;
using BLL;

namespace GUI
{
    public partial class frmTraSach : Form
    {
        private readonly MuonTraBLL _bll = new MuonTraBLL();

        public frmTraSach()
        {
            InitializeComponent();
            UI.StyleGrid(dgvDangMuon);
            UI.StyleGrid(dgvLichSu);
            dgvDangMuon.MultiSelect = true;   // cho phép trả nhiều cuốn một lúc
        }

        private void frmTraSach_Load(object sender, EventArgs e)
        {
            TaiDangMuon();
            TaiLichSu();
            txtTimKiem.TextChanged += (s, ev) => { tmrTimKiem.Stop(); tmrTimKiem.Start(); };
            txtTimLichSu.TextChanged += (s, ev) => { tmrTimKiem.Stop(); tmrTimKiem.Start(); };
        }

        private void TaiDangMuon()
        {
            UI.Try(() =>
            {
                dgvDangMuon.DataSource = _bll.GetDangMuon(txtTimKiem.Text, chkQuaHan.Checked);
                UI.Columns(dgvDangMuon, "MaPhieu:Phiếu", "HoTen:Độc giả", "SoDienThoai:SĐT", "TenSach:Tên sách",
                    "NgayMuon:Ngày mượn", "HanTra:Hạn trả", "SoNgayTre:Trễ (ngày)");
                dgvDangMuon.Columns["TenSach"].FillWeight = 200;
            });
        }

        private void TaiLichSu()
        {
            UI.Try(() =>
            {
                dgvLichSu.DataSource = _bll.GetLichSu(txtTimLichSu.Text);
                UI.Columns(dgvLichSu, "MaPhieu:Phiếu", "HoTen:Độc giả", "TenSach:Tên sách", "NgayMuon:Ngày mượn",
                    "HanTra:Hạn trả", "NgayTra:Ngày trả", "TienPhat:Tiền phạt");
                dgvLichSu.Columns["TenSach"].FillWeight = 200;
                decimal tong = 0;
                foreach (DataRow r in ((DataTable)dgvLichSu.DataSource).Rows) tong += (decimal)r["TienPhat"];
                lblKetQuaLS.Text = $"  {dgvLichSu.Rows.Count} lượt trả, tổng tiền phạt: {tong:#,##0} đ";
            });
        }

        private void tmrTimKiem_Tick(object sender, EventArgs e)
        {
            tmrTimKiem.Stop();
            if (tabMain.SelectedTab == tabDangMuon) TaiDangMuon(); else TaiLichSu();
        }

        private void chkQuaHan_CheckedChanged(object sender, EventArgs e) => TaiDangMuon();

        private void dgvDangMuon_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            foreach (DataGridViewRow r in dgvDangMuon.Rows)
                if (Convert.ToInt32(r.Cells["SoNgayTre"].Value) > 0)
                    r.DefaultCellStyle.BackColor = UI.MauCanhBao;
        }

        private void btnTraSach_Click(object sender, EventArgs e)
        {
            if (dgvDangMuon.SelectedRows.Count == 0) { UI.Warn("Hãy chọn sách cần trả."); return; }

            // Xem trước tiền phạt để thủ thư xác nhận
            decimal duKien = 0;
            foreach (DataGridViewRow row in dgvDangMuon.SelectedRows)
                duKien += MuonTraBLL.TinhTienPhat((DateTime)row.Cells["HanTra"].Value, DateTime.Today);
            if (!UI.Confirm($"Trả {dgvDangMuon.SelectedRows.Count} cuốn sách đã chọn?\nTổng tiền phạt: {duKien:#,##0} VNĐ")) return;

            decimal tongPhat = 0;
            int soCuon = 0;
            string tenDocGia = "";
            var dsSachTra = new System.Collections.Generic.List<string>();

            UI.Try(() =>
            {
                foreach (DataGridViewRow row in dgvDangMuon.SelectedRows)
                {
                    var r = ((DataRowView)row.DataBoundItem).Row;
                    tenDocGia = r["HoTen"].ToString();
                    dsSachTra.Add(r["TenSach"].ToString());
                    tongPhat += _bll.TraSach((int)r["MaPhieu"], (int)r["MaSach"]);
                    soCuon++;
                }
            });

            if (soCuon > 0)
            {
                UI.Info($"Đã trả thành công {soCuon} cuốn sách." + (tongPhat > 0 ? $"\nTổng thu tiền phạt: {tongPhat:#,##0} VNĐ" : ""));
                if (UI.Confirm("In biên lai trả sách / thu tiền phạt cho độc giả?"))
                    XuatFile.InPhieuTra(tenDocGia, DateTime.Now, dsSachTra, tongPhat);
            }

            TaiDangMuon();
            TaiLichSu();
        }

        private void btnGiaHan_Click(object sender, EventArgs e)
        {
            if (dgvDangMuon.SelectedRows.Count == 0) { UI.Warn("Hãy chọn sách cần gia hạn mượn."); return; }

            int daGiaHan = 0;
            UI.Try(() =>
            {
                var dsMaPhieu = new System.Collections.Generic.HashSet<int>();
                foreach (DataGridViewRow row in dgvDangMuon.SelectedRows)
                {
                    var r = ((DataRowView)row.DataBoundItem).Row;
                    dsMaPhieu.Add((int)r["MaPhieu"]);
                }

                if (!UI.Confirm($"Gia hạn thêm 7 ngày cho {dsMaPhieu.Count} phiếu mượn tương ứng?")) return;

                foreach (int maPhieu in dsMaPhieu)
                {
                    _bll.GiaHanMuon(maPhieu, 7);
                    daGiaHan++;
                }
            });

            if (daGiaHan > 0)
            {
                UI.Info($"Đã gia hạn thành công {daGiaHan} phiếu mượn (thêm 7 ngày).");
                TaiDangMuon();
            }
        }

        private string TieuDeDangMuon => chkQuaHan.Checked ? "Sách quá hạn" : "Sách đang mượn";
        private void btnXuatExcel_Click(object sender, EventArgs e) => XuatFile.XuatExcel(dgvDangMuon, TieuDeDangMuon);
        private void btnIn_Click(object sender, EventArgs e) => XuatFile.InBang(dgvDangMuon, TieuDeDangMuon);
        private void btnXuatExcelLS_Click(object sender, EventArgs e) => XuatFile.XuatExcel(dgvLichSu, "Lịch sử trả sách");
        private void btnInLS_Click(object sender, EventArgs e) => XuatFile.InBang(dgvLichSu, "Lịch sử trả sách");
    }
}
