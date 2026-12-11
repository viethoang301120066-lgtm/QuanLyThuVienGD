using System;
using System.Data;
using System.Windows.Forms;
using BLL;
using DTO;

namespace GUI
{
    public partial class frmSach : Form
    {
        private readonly SachBLL _bll = new SachBLL();
        private bool _dangTai = true;     // chặn sự kiện lọc khi đang khởi tạo combobox
        private bool _dangNapLuoi;        // N-12: tránh nạp lại lưới ghi đè ô đang soạn
        private byte[] _currentRowVersion;

        public frmSach()
        {
            InitializeComponent();
            UI.StyleGrid(dgvSach);
            // T-05: giới hạn độ dài nhập khớp CSDL
            txtTenSach.MaxLength = QuyDinh.MaxLenTenSach;
            txtTimKiem.MaxLength = 200;
            dgvSach.CellClick += (s, ev) => { if (ev.RowIndex >= 0) NapDongHienTai(); };
        }

        private void frmSach_Load(object sender, EventArgs e)
        {
            UI.Try(() =>
            {
                var tl = new DanhMucBLL(LoaiDanhMuc.TheLoai);
                var tg = new DanhMucBLL(LoaiDanhMuc.TacGia);
                var nxb = new DanhMucBLL(LoaiDanhMuc.NhaXuatBan);
                UI.BindCombo(cbTheLoai, tl.Search());
                UI.BindCombo(cbTacGia, tg.Search());
                UI.BindCombo(cbNXB, nxb.Search());
                UI.BindCombo(cbLocTheLoai, tl.Search(), "-- Mọi thể loại --");
                UI.BindCombo(cbLocTacGia, tg.Search(), "-- Mọi tác giả --");
                UI.BindCombo(cbLocNXB, nxb.Search(), "-- Mọi NXB --");
                cbTinhTrang.Items.AddRange(new object[] { "Tất cả", "Còn sách", "Hết sách" });
                cbTinhTrang.SelectedIndex = 0;

                // T-12 & T-03: Minimum = 1000 khớp BLL, Maximum = năm hiện tại máy chủ
                int namHienTai = TaiKhoanBLL.GetServerDate().Year;
                numNamXB.Minimum = QuyDinh.NamXuatBanToiThieu;
                numNamXB.Maximum = namHienTai;
                numNamXB.Value = namHienTai;
            });
            _dangTai = false;
            TaiDanhSach(napDongDau: true);
            txtTimKiem.TextChanged += (s, ev) => { tmrTimKiem.Stop(); tmrTimKiem.Start(); };
        }

        // ---------------- Lọc ----------------
        private SachFilter LayBoLoc() => new SachFilter
        {
            TuKhoa = txtTimKiem.Text,
            MaTheLoai = UI.SelectedId(cbLocTheLoai),
            MaTacGia = UI.SelectedId(cbLocTacGia),
            MaNXB = UI.SelectedId(cbLocNXB),
            NamTu = numNamTu.Value > 0 ? (int?)numNamTu.Value : null,
            NamDen = numNamDen.Value > 0 ? (int?)numNamDen.Value : null,
            ConSach = cbTinhTrang.SelectedIndex == 1 ? true : cbTinhTrang.SelectedIndex == 2 ? false : (bool?)null
        };

        private void TaiDanhSach(int chonMa = 0, bool napDongDau = false)
        {
            if (_dangTai) return;
            UI.Try(() =>
            {
                _dangNapLuoi = true;
                try
                {
                    dgvSach.DataSource = _bll.Search(LayBoLoc());
                    UI.Columns(dgvSach, "MaSach:Mã", "TenSach:Tên sách", "TenTheLoai:Thể loại", "TenTacGia:Tác giả",
                        "TenNXB:Nhà XB", "NamXB:Năm", "GiaBia:Giá bìa", "SoLuong:Tổng", "SoLuongCon:Còn");
                    dgvSach.Columns["MaSach"].FillWeight = 42;
                    dgvSach.Columns["TenSach"].FillWeight = 210;
                    dgvSach.Columns["TenTheLoai"].FillWeight = 115;
                    dgvSach.Columns["TenTacGia"].FillWeight = 115;
                    dgvSach.Columns["TenNXB"].FillWeight = 110;
                    dgvSach.Columns["NamXB"].FillWeight = 52;
                    dgvSach.Columns["GiaBia"].FillWeight = 85;
                    dgvSach.Columns["SoLuong"].FillWeight = 50;
                    dgvSach.Columns["SoLuongCon"].FillWeight = 50;
                    lblKetQua.Text = $"  Tìm thấy {dgvSach.Rows.Count} đầu sách. (Dòng đỏ = hết sách)";

                    if (chonMa > 0)
                    {
                        foreach (DataGridViewRow r in dgvSach.Rows)
                        {
                            if (Convert.ToInt32(r.Cells["MaSach"].Value) == chonMa)
                            {
                                r.Selected = true;
                                dgvSach.CurrentCell = r.Cells["TenSach"];
                                break;
                            }
                        }
                    }
                }
                finally
                {
                    _dangNapLuoi = false;
                }

                if (chonMa > 0 || (napDongDau && dgvSach.Rows.Count > 0))
                    NapDongHienTai();
            });
        }

        private void tmrTimKiem_Tick(object sender, EventArgs e)
        {
            tmrTimKiem.Stop();
            TaiDanhSach();
        }

        private void BoLoc_Changed(object sender, EventArgs e) => TaiDanhSach();

        private void btnXoaLoc_Click(object sender, EventArgs e)
        {
            _dangTai = true;
            txtTimKiem.Clear();
            cbLocTheLoai.SelectedIndex = cbLocTacGia.SelectedIndex = cbLocNXB.SelectedIndex = 0;
            numNamTu.Value = numNamDen.Value = 0;
            cbTinhTrang.SelectedIndex = 0;
            _dangTai = false;
            tmrTimKiem.Stop();
            TaiDanhSach();
        }

        private void dgvSach_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            foreach (DataGridViewRow r in dgvSach.Rows)
                if (Convert.ToInt32(r.Cells["SoLuongCon"].Value) <= 0)
                    r.DefaultCellStyle.BackColor = UI.MauCanhBao;
        }

        // ---------------- CRUD ----------------
        private void NapDongHienTai()
        {
            if (dgvSach.CurrentRow == null) return;
            var r = ((DataRowView)dgvSach.CurrentRow.DataBoundItem).Row;
            txtMaSach.Text = r["MaSach"].ToString();
            txtTenSach.Text = r["TenSach"].ToString();
            cbTheLoai.SelectedValue = r["MaTheLoai"];
            cbTacGia.SelectedValue = r["MaTacGia"];
            cbNXB.SelectedValue = r["MaNXB"];
            _currentRowVersion = r.Table.Columns.Contains("RowVersion") ? r["RowVersion"] as byte[] : null;

            // T-12: không âm thầm ép năm xuất bản nếu ngoài khoảng hợp lệ
            decimal nam = Convert.ToDecimal(r["NamXB"]);
            if (nam < numNamXB.Minimum || nam > numNamXB.Maximum)
            {
                UI.Warn($"Năm xuất bản của sách ({nam}) nằm ngoài khoảng cho phép ({numNamXB.Minimum}–{numNamXB.Maximum}).");
                numNamXB.Value = Math.Max(numNamXB.Minimum, Math.Min(numNamXB.Maximum, nam));
            }
            else numNamXB.Value = nam;

            decimal sl = Convert.ToDecimal(r["SoLuong"]);
            numSoLuong.Value = Math.Max(numSoLuong.Minimum, Math.Min(numSoLuong.Maximum, sl));

            decimal gia = r.Table.Columns.Contains("GiaBia") && r["GiaBia"] != DBNull.Value ? Convert.ToDecimal(r["GiaBia"]) : 0;
            numGiaBia.Value = Math.Max(numGiaBia.Minimum, Math.Min(numGiaBia.Maximum, gia));
        }

        private void dgvSach_SelectionChanged(object sender, EventArgs e)
        {
            if (_dangNapLuoi) return;
            NapDongHienTai();
        }

        private SachDTO DocForm() => new SachDTO
        {
            MaSach = int.TryParse(txtMaSach.Text, out int ma) ? ma : 0,
            TenSach = txtTenSach.Text,
            MaTheLoai = UI.SelectedId(cbTheLoai) ?? 0,
            MaTacGia = UI.SelectedId(cbTacGia) ?? 0,
            MaNXB = UI.SelectedId(cbNXB) ?? 0,
            NamXB = (int)numNamXB.Value,
            SoLuong = (int)numSoLuong.Value,
            GiaBia = numGiaBia.Value,
            TrangThai = true,
            RowVersion = _currentRowVersion
        };

        private void btnThem_Click(object sender, EventArgs e)
        {
            int newId = 0;
            if (UI.Try(() => newId = _bll.Them(DocForm())))
            {
                UI.Info("Đã thêm sách mới thành công.");
                TaiDanhSach(newId);
            }
        }

        private void btnSua_Click(object sender, EventArgs e)
        {
            if (txtMaSach.Text == "") { UI.Warn("Hãy chọn sách cần sửa."); return; }
            int ma = int.Parse(txtMaSach.Text);
            if (UI.Try(() => _bll.Sua(DocForm())))
            {
                UI.Info("Đã cập nhật thông tin sách.");
                TaiDanhSach(ma);
            }
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {
            if (txtMaSach.Text == "") { UI.Warn("Hãy chọn sách cần xóa."); return; }
            if (!UI.Confirm($"Xóa sách \"{txtTenSach.Text}\"?")) return;
            if (UI.Try(() => _bll.Xoa(int.Parse(txtMaSach.Text))))
            {
                TaiDanhSach();
                btnLamMoi_Click(null, null);
            }
        }

        private void btnLamMoi_Click(object sender, EventArgs e)
        {
            _dangNapLuoi = true;
            dgvSach.ClearSelection();
            _dangNapLuoi = false;
            _currentRowVersion = null;
            txtMaSach.Clear();
            txtTenSach.Clear();
            numSoLuong.Value = 1;
            numGiaBia.Value = 0;
            numNamXB.Value = numNamXB.Maximum;
            txtTenSach.Focus();
        }

        private void btnXuatExcel_Click(object sender, EventArgs e) => XuatFile.XuatExcel(dgvSach, "Danh sách sách");
        private void btnIn_Click(object sender, EventArgs e) => XuatFile.InBang(dgvSach, "Danh sách sách");
    }
}
