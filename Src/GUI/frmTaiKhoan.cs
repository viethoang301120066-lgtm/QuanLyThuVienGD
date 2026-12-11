using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using BLL;
using DTO;

namespace GUI
{
    /// <summary>Quản lý tài khoản (chỉ Admin) — hỗ trợ PBKDF2, khóa/mở khóa, RowVersion (L-06, L-07, T-10).</summary>
    public partial class frmTaiKhoan : Form
    {
        private readonly TaiKhoanBLL _bll = new TaiKhoanBLL();
        private bool _dangNapLuoi;
        private byte[] _currentRowVersion;
        private bool _currentTrangThai = true;

        /// <summary>N-13: Thông báo cho frmMain cập nhật lại nhãn Xin chào khi Admin đổi họ tên mình.</summary>
        public event Action CapNhatPhien;

        public frmTaiKhoan()
        {
            InitializeComponent();
            UI.StyleGrid(dgvTaiKhoan);
            // T-05: giới hạn độ dài nhập
            txtTenDangNhap.MaxLength = QuyDinh.MaxLenTenDangNhap;
            txtHoTen.MaxLength = QuyDinh.MaxLenHoTen;
            txtMatKhau.MaxLength = QuyDinh.MaxLenMatKhau;
            dgvTaiKhoan.CellClick += (s, ev) => { if (ev.RowIndex >= 0) NapDongHienTai(); };
            dgvTaiKhoan.DataBindingComplete += (s, ev) =>
            {
                foreach (DataGridViewRow r in dgvTaiKhoan.Rows)
                {
                    string tt = Convert.ToString(r.Cells["TrangThaiHienThi"].Value);
                    if (tt == "Vô hiệu hóa") r.DefaultCellStyle.ForeColor = Color.Gray;
                    else if (tt == "Tạm khóa") r.DefaultCellStyle.BackColor = UI.MauCanhBao;
                }
            };
        }

        private void frmTaiKhoan_Load(object sender, EventArgs e)
        {
            cbVaiTro.Items.AddRange(new object[] { "ThuThu", "Admin" });
            cbVaiTro.SelectedIndex = 0;
            TaiDanhSach(true);
        }

        private void TaiDanhSach(bool napDongDau = false)
        {
            UI.Try(() =>
            {
                _dangNapLuoi = true;
                try
                {
                    dgvTaiKhoan.DataSource = _bll.GetAll();
                    UI.Columns(dgvTaiKhoan, "TenDangNhap:Tên đăng nhập", "HoTen:Họ tên", "VaiTro:Vai trò",
                        "TrangThaiHienThi:Trạng thái", "KhoaDen:Tạm khóa đến");
                    dgvTaiKhoan.Columns["KhoaDen"].DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                }
                finally
                {
                    _dangNapLuoi = false;
                }
                if (napDongDau && dgvTaiKhoan.Rows.Count > 0) NapDongHienTai();
            });
        }

        private void NapDongHienTai()
        {
            if (dgvTaiKhoan.CurrentRow == null) return;
            var r = ((DataRowView)dgvTaiKhoan.CurrentRow.DataBoundItem).Row;
            txtTenDangNhap.Text = r["TenDangNhap"].ToString();
            txtTenDangNhap.ReadOnly = true;          // khóa chính, không cho sửa
            txtHoTen.Text = r["HoTen"].ToString();
            cbVaiTro.SelectedItem = r["VaiTro"].ToString();
            _currentTrangThai = Convert.ToBoolean(r["TrangThai"]);
            _currentRowVersion = r["RowVersion"] as byte[];
            btnKhoaMo.Text = _currentTrangThai ? "Khóa / Vô hiệu" : "Mở khóa";
            txtMatKhau.Clear();
        }

        private void dgvTaiKhoan_SelectionChanged(object sender, EventArgs e)
        {
            if (_dangNapLuoi) return;
            NapDongHienTai();
        }

        private TaiKhoanDTO DocForm() => new TaiKhoanDTO
        {
            TenDangNhap = txtTenDangNhap.Text.Trim(),
            HoTen = txtHoTen.Text.Trim(),
            VaiTro = cbVaiTro.Text,
            TrangThai = _currentTrangThai,
            RowVersion = _currentRowVersion
        };

        private void btnThem_Click(object sender, EventArgs e)
        {
            if (UI.Try(() => _bll.Them(DocForm(), txtMatKhau.Text)))
            {
                UI.Info("Đã thêm tài khoản (tài khoản mới sẽ bắt buộc đổi mật khẩu ở lần đăng nhập đầu).");
                TaiDanhSach(true);
            }
        }

        private void btnSua_Click(object sender, EventArgs e)
        {
            if (!txtTenDangNhap.ReadOnly) { UI.Warn("Hãy chọn tài khoản cần sửa."); return; }
            if (UI.Try(() => _bll.Sua(DocForm())))
            {
                CapNhatPhien?.Invoke();
                UI.Info("Đã cập nhật.");
                TaiDanhSach(true);
            }
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {
            if (!txtTenDangNhap.ReadOnly) { UI.Warn("Hãy chọn tài khoản cần xóa."); return; }
            if (!UI.Confirm($"Xóa tài khoản \"{txtTenDangNhap.Text}\"?")) return;
            if (UI.Try(() => _bll.Xoa(txtTenDangNhap.Text))) { TaiDanhSach(); btnLamMoi_Click(null, null); }
        }

        private void btnKhoaMo_Click(object sender, EventArgs e)
        {
            if (!txtTenDangNhap.ReadOnly) { UI.Warn("Hãy chọn tài khoản cần khóa/mở khóa."); return; }
            bool trangThaiMoi = !_currentTrangThai;
            string hanhDong = trangThaiMoi ? "kích hoạt / mở khóa" : "vô hiệu hóa";
            if (!UI.Confirm($"Bạn có muốn {hanhDong} tài khoản \"{txtTenDangNhap.Text}\"?")) return;
            if (UI.Try(() => _bll.DoiTrangThai(txtTenDangNhap.Text, trangThaiMoi)))
            {
                UI.Info($"Đã {hanhDong} tài khoản thành công.");
                TaiDanhSach(true);
            }
        }

        private void btnDatLaiMK_Click(object sender, EventArgs e)
        {
            if (!txtTenDangNhap.ReadOnly) { UI.Warn("Hãy chọn tài khoản."); return; }
            if (UI.Try(() => _bll.DatLaiMatKhau(txtTenDangNhap.Text, txtMatKhau.Text)))
            {
                UI.Info("Đã đặt lại mật khẩu (người dùng sẽ bắt buộc đổi ở lần đăng nhập tiếp theo).");
                txtMatKhau.Clear();
                TaiDanhSach(true);
            }
        }

        private void btnLamMoi_Click(object sender, EventArgs e)
        {
            _dangNapLuoi = true;
            dgvTaiKhoan.ClearSelection();
            _dangNapLuoi = false;
            _currentRowVersion = null;
            _currentTrangThai = true;
            btnKhoaMo.Text = "Khóa / Vô hiệu";
            txtTenDangNhap.ReadOnly = false;
            txtTenDangNhap.Clear();
            txtHoTen.Clear();
            txtMatKhau.Clear();
            cbVaiTro.SelectedIndex = 0;
            txtTenDangNhap.Focus();
        }
    }
}
