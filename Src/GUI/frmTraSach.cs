using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BLL;
using DTO;

namespace GUI
{
    public partial class frmTraSach : Form
    {
        private readonly MuonTraBLL _bll = new MuonTraBLL();
        private static readonly string[] MaLocTinhTrang = { "", "SapDenHan", "QuaHan" };

        public frmTraSach()
        {
            InitializeComponent();
            UI.StyleGrid(dgvDangMuon);
            UI.StyleGrid(dgvLichSu);
            dgvDangMuon.MultiSelect = true;   // cho phép trả nhiều cuốn một lúc
            // T-05 & T-08: giới hạn nhập & lấy số ngày gia hạn từ QuyDinh động
            txtTimKiem.MaxLength = 200;
            txtTimLichSu.MaxLength = 200;
            btnGiaHan.Text = $"Gia hạn (+{QuyDinh.SoNgayGiaHan} ngày)";
            cbLocTinhTrang.Items.AddRange(new object[] { "Tất cả đang mượn", "Sắp đến hạn (3 ngày)", "Chỉ sách quá hạn" });
            cbLocTinhTrang.SelectedIndex = 0;
        }

        private void frmTraSach_Load(object sender, EventArgs e)
        {
            tabMain.SelectedTab = tabDangMuon;   // N-09: mở mặc định tab Sách đang mượn
            TaiDangMuon();
            TaiLichSu();
            txtTimKiem.TextChanged += (s, ev) => { tmrTimKiem.Stop(); tmrTimKiem.Start(); };
            txtTimLichSu.TextChanged += (s, ev) => { tmrTimKiem.Stop(); tmrTimKiem.Start(); };
        }

        private string TinhTrangLoc => MaLocTinhTrang[Math.Max(0, cbLocTinhTrang.SelectedIndex)];

        private void TaiDangMuon()
        {
            UI.Try(() =>
            {
                btnGiaHan.Text = $"Gia hạn (+{QuyDinh.SoNgayGiaHan} ngày)";
                dgvDangMuon.DataSource = _bll.GetDangMuon(txtTimKiem.Text, TinhTrangLoc);
                UI.Columns(dgvDangMuon, "MaPhieu:Phiếu", "HoTen:Độc giả", "SoDienThoai:SĐT", "TenSach:Tên sách",
                    "NgayMuon:Ngày mượn", "HanTra:Hạn trả", "SoLanGiaHan:Gia hạn", "SoNgayTre:Trễ (ngày)");
                dgvDangMuon.Columns["MaPhieu"].FillWeight = 50;
                dgvDangMuon.Columns["HoTen"].FillWeight = 135;
                dgvDangMuon.Columns["SoDienThoai"].FillWeight = 95;
                dgvDangMuon.Columns["TenSach"].FillWeight = 200;
                dgvDangMuon.Columns["NgayMuon"].FillWeight = 92;
                dgvDangMuon.Columns["HanTra"].FillWeight = 92;
                dgvDangMuon.Columns["SoLanGiaHan"].FillWeight = 62;
                dgvDangMuon.Columns["SoNgayTre"].FillWeight = 76;
            });
        }

        private void TaiLichSu()
        {
            UI.Try(() =>
            {
                dgvLichSu.DataSource = _bll.GetLichSu(txtTimLichSu.Text);
                UI.Columns(dgvLichSu, "MaPhieu:Phiếu", "HoTen:Độc giả", "TenSach:Tên sách", "NgayMuon:Ngày mượn",
                    "NgayTra:Ngày trả", "TrangThaiTra:Tình trạng", "TienPhat:Tiền phạt", "TienBoiThuong:Bồi thường",
                    "TinhTrangThu:Thu phí", "NguoiNhanTra:Người nhận");
                dgvLichSu.Columns["MaPhieu"].FillWeight = 62;
                dgvLichSu.Columns["HoTen"].FillWeight = 115;
                dgvLichSu.Columns["TenSach"].FillWeight = 158;
                dgvLichSu.Columns["NgayMuon"].FillWeight = 104;
                dgvLichSu.Columns["NgayTra"].FillWeight = 92;
                dgvLichSu.Columns["TrangThaiTra"].FillWeight = 94;
                dgvLichSu.Columns["TienPhat"].FillWeight = 86;
                dgvLichSu.Columns["TienBoiThuong"].FillWeight = 104;
                dgvLichSu.Columns["TinhTrangThu"].FillWeight = 78;
                dgvLichSu.Columns["NguoiNhanTra"].FillWeight = 112;

                decimal tongPhat = 0, tongBT = 0;
                foreach (DataRow r in ((DataTable)dgvLichSu.DataSource).Rows)
                {
                    tongPhat += Convert.ToDecimal(r["TienPhat"]);
                    tongBT += Convert.ToDecimal(r["TienBoiThuong"]);
                }
                lblKetQuaLS.Text = $"  {dgvLichSu.Rows.Count} lượt trả | Tiền phạt: {UI.Tien(tongPhat)} đ | Bồi thường: {UI.Tien(tongBT)} đ";
            });
        }

        private void tmrTimKiem_Tick(object sender, EventArgs e)
        {
            tmrTimKiem.Stop();
            if (tabMain.SelectedTab == tabDangMuon) TaiDangMuon(); else TaiLichSu();
        }

        private void cbLocTinhTrang_SelectedIndexChanged(object sender, EventArgs e) => TaiDangMuon();

        private void dgvDangMuon_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            foreach (DataGridViewRow r in dgvDangMuon.Rows)
                if (Convert.ToInt32(r.Cells["SoNgayTre"].Value) > 0)
                    r.DefaultCellStyle.BackColor = UI.MauCanhBao;
        }

        /// <summary>
        /// L-02, T-03, T-07, N-10 + Sách hỏng/mất & trạng thái thu:
        /// - Xác nhận tình trạng trả (Bình thường / Hỏng / Mất), tiền bồi thường và trạng thái thu.
        /// - Thực thi nguyên tử trong 1 SqlTransaction theo ngày máy chủ.
        /// - Nhóm theo MaDocGia để in đúng biên lai riêng cho từng độc giả.
        /// </summary>
        private void btnTraSach_Click(object sender, EventArgs e)
        {
            if (dgvDangMuon.SelectedRows.Count == 0) { UI.Warn("Hãy chọn sách cần trả."); return; }

            var items = new List<TraSachItemDTO>();
            foreach (DataGridViewRow row in dgvDangMuon.SelectedRows)
            {
                var r = ((DataRowView)row.DataBoundItem).Row;
                items.Add(new TraSachItemDTO
                {
                    MaPhieu = (int)r["MaPhieu"],
                    MaSach = (int)r["MaSach"],
                    MaDocGia = (int)r["MaDocGia"],
                    TenDocGia = r["HoTen"].ToString(),
                    TenSach = r["TenSach"].ToString(),
                    HanTra = ((DateTime)r["HanTra"]).Date,
                    GiaBia = r.Table.Columns.Contains("GiaBia") && r["GiaBia"] != DBNull.Value ? Convert.ToDecimal(r["GiaBia"]) : 0
                });
            }

            DateTime serverToday = DateTime.Today;
            if (!UI.Try(() => serverToday = TaiKhoanBLL.GetServerDate())) return;

            using (var dlg = new frmXacNhanTraSach(items, serverToday))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
            }

            Dictionary<string, KetQuaTraSachDTO> ketQua = null;
            DateTime ngayTraServer = serverToday;
            if (!UI.Try(() => ketQua = _bll.TraNhieuSach(items, out ngayTraServer))) return;

            decimal tongPhat = ketQua.Values.Sum(v => v.TienPhat);
            decimal tongBT = ketQua.Values.Sum(v => v.TienBoiThuong);
            UI.Info($"Đã trả thành công {items.Count} cuốn sách." +
                (tongPhat + tongBT > 0 ? $"\nTiền phạt: {UI.Tien(tongPhat)} đ | Bồi thường: {UI.Tien(tongBT)} đ" : ""));

            // L-02: In biên lai tách biệt cho từng độc giả
            var nhomDocGia = items.GroupBy(x => x.MaDocGia).ToList();
            if (UI.Confirm(nhomDocGia.Count > 1
                ? $"In lần lượt {nhomDocGia.Count} biên lai trả sách riêng cho từng độc giả?"
                : "In biên lai trả sách / thu tiền phạt cho độc giả?"))
            {
                foreach (var nhom in nhomDocGia)
                {
                    string tenDG = nhom.First().TenDocGia;
                    var dsSach = nhom.Select(x =>
                        x.TrangThaiTra == "Mat" ? $"{x.TenSach} [Mất]" :
                        x.TrangThaiTra == "Hong" ? $"{x.TenSach} [Hỏng]" : x.TenSach).ToList();
                    decimal phatDG = nhom.Sum(x => ketQua[$"{x.MaPhieu}:{x.MaSach}"].TienPhat);
                    decimal btDG = nhom.Sum(x => ketQua[$"{x.MaPhieu}:{x.MaSach}"].TienBoiThuong);
                    bool daThu = nhom.All(x => ketQua[$"{x.MaPhieu}:{x.MaSach}"].DaThuPhat);
                    XuatFile.InPhieuTra(tenDG, ngayTraServer, dsSach, phatDG, btDG, daThu);
                }
            }

            TaiDangMuon();
            TaiLichSu();
        }

        /// <summary>T-08: Gia hạn riêng từng cuốn sách đã chọn (không kéo cả các cuốn khác của phiếu).</summary>
        private void btnGiaHan_Click(object sender, EventArgs e)
        {
            if (dgvDangMuon.SelectedRows.Count == 0) { UI.Warn("Hãy chọn cuốn sách cần gia hạn."); return; }

            var dsCuon = new List<Tuple<int, int>>();
            foreach (DataGridViewRow row in dgvDangMuon.SelectedRows)
            {
                var r = ((DataRowView)row.DataBoundItem).Row;
                dsCuon.Add(Tuple.Create((int)r["MaPhieu"], (int)r["MaSach"]));
            }

            if (!UI.Confirm($"Gia hạn thêm {QuyDinh.SoNgayGiaHan} ngày cho {dsCuon.Count} cuốn sách đã chọn?\n" +
                            $"(Tối đa {QuyDinh.SoLanGiaHanToiDa} lần gia hạn/cuốn)")) return;

            int daGiaHan = 0;
            UI.Try(() =>
            {
                foreach (var c in dsCuon)
                {
                    _bll.GiaHanCuon(c.Item1, c.Item2, QuyDinh.SoNgayGiaHan);
                    daGiaHan++;
                }
            });

            if (daGiaHan > 0)
            {
                UI.Info($"Đã gia hạn thành công {daGiaHan} cuốn sách (thêm {QuyDinh.SoNgayGiaHan} ngày).");
                TaiDangMuon();
            }
        }

        /// <summary>N-05: In lại phiếu mượn theo dữ liệu gốc trong CSDL (GetPhieuMuonInfo).</summary>
        private void btnInLai_Click(object sender, EventArgs e)
        {
            if (dgvDangMuon.CurrentRow == null) { UI.Warn("Hãy chọn một dòng thuộc phiếu cần in lại."); return; }
            var row = ((DataRowView)dgvDangMuon.CurrentRow.DataBoundItem).Row;
            int maPhieu = (int)row["MaPhieu"];

            UI.Try(() =>
            {
                var info = _bll.GetPhieuMuonInfo(maPhieu);
                if (info == null) throw new BusinessException($"Không tìm thấy phiếu mượn số {maPhieu}.");
                var ct = _bll.GetChiTietPhieuMuon(maPhieu);
                var dsSach = new List<string>();
                foreach (DataRow r in ct.Rows)
                    dsSach.Add($"[{r["MaSach"]}] {r["TenSach"]} (hạn: {Convert.ToDateTime(r["HanTra"]):dd/MM/yyyy})");

                string docGia = $"{info["MaDocGia"]} - {info["TenDocGia"]} - {info["SoDienThoai"]}";
                XuatFile.InPhieuMuon(
                    maPhieu,
                    docGia,
                    Convert.ToDateTime(info["NgayMuon"]),
                    Convert.ToDateTime(info["HanTra"]),
                    dsSach,
                    Convert.ToString(info["ThuThu"]));
            });
        }

        /// <summary>Hủy phiếu mượn nhập nhầm khi chưa có cuốn nào được trả.</summary>
        private void btnHuyPhieu_Click(object sender, EventArgs e)
        {
            if (dgvDangMuon.CurrentRow == null) { UI.Warn("Hãy chọn dòng thuộc phiếu cần hủy."); return; }
            var row = ((DataRowView)dgvDangMuon.CurrentRow.DataBoundItem).Row;
            int maPhieu = (int)row["MaPhieu"];
            if (!UI.Confirm($"Hủy hoàn toàn phiếu mượn số {maPhieu}?\n(Chỉ thực hiện được khi phiếu chưa có sách nào đã trả)"))
                return;
            if (UI.Try(() => _bll.HuyPhieu(maPhieu)))
            {
                UI.Info($"Đã hủy phiếu mượn số {maPhieu}.");
                TaiDangMuon();
            }
        }

        private string TieuDeDangMuon =>
            TinhTrangLoc == "QuaHan" ? "Sách quá hạn" :
            TinhTrangLoc == "SapDenHan" ? "Sách sắp đến hạn" : "Sách đang mượn";

        private void btnXuatExcel_Click(object sender, EventArgs e) => XuatFile.XuatExcel(dgvDangMuon, TieuDeDangMuon);
        private void btnIn_Click(object sender, EventArgs e) => XuatFile.InBang(dgvDangMuon, TieuDeDangMuon);
        private void btnXuatExcelLS_Click(object sender, EventArgs e) => XuatFile.XuatExcel(dgvLichSu, "Lịch sử trả sách");
        private void btnInLS_Click(object sender, EventArgs e) => XuatFile.InBang(dgvLichSu, "Lịch sử trả sách");
    }
}
