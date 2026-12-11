using System;
using System.Windows.Forms;
using BLL;

namespace GUI
{
    public partial class frmDangNhap : Form
    {
        private readonly TaiKhoanBLL _bll = new TaiKhoanBLL();

        public frmDangNhap()
        {
            InitializeComponent();
            // T-05: giới hạn độ dài nhập
            txtTenDangNhap.MaxLength = QuyDinh.MaxLenTenDangNhap;
            txtMatKhau.MaxLength = QuyDinh.MaxLenMatKhau;
            // L-06 & B-11: không điền sẵn tài khoản mặc định, focus vào ô Tên đăng nhập
            Shown += (s, e) => txtTenDangNhap.Focus();
        }

        private void btnDangNhap_Click(object sender, EventArgs e)
        {
            UI.Try(() =>
            {
                var tk = _bll.DangNhap(txtTenDangNhap.Text, txtMatKhau.Text);
                // L-06: Bắt buộc đổi mật khẩu ở lần đăng nhập đầu tiên / sau khi Admin đặt lại mật khẩu
                if (tk.BatBuocDoiMatKhau)
                {
                    UI.Info("Vì lý do bảo mật, bạn cần đổi mật khẩu mới trước khi sử dụng hệ thống.");
                    using (var fDoi = new frmDoiMatKhau(batBuoc: true))
                    {
                        if (fDoi.ShowDialog(this) != DialogResult.OK)
                        {
                            PhienDangNhap.DangXuat();
                            txtMatKhau.Clear();
                            txtMatKhau.Focus();
                            return;
                        }
                    }
                }
                DialogResult = DialogResult.OK;
            });
        }

        private void chkHienMatKhau_CheckedChanged(object sender, EventArgs e)
        {
            txtMatKhau.UseSystemPasswordChar = !chkHienMatKhau.Checked;
        }

        private void lnkCauHinh_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using (var f = new frmCauHinhKetNoi())
                f.ShowDialog(this);
        }

        private void btnThoat_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }
    }
}
