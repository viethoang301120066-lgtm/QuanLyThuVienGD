using System;
using System.Windows.Forms;
using BLL;

namespace GUI
{
    public partial class frmDoiMatKhau : Form
    {
        private readonly TaiKhoanBLL _bll = new TaiKhoanBLL();

        public frmDoiMatKhau(bool batBuoc = false)
        {
            InitializeComponent();
            // T-05: giới hạn độ dài nhập
            txtMatKhauCu.MaxLength = QuyDinh.MaxLenMatKhau;
            txtMatKhauMoi.MaxLength = QuyDinh.MaxLenMatKhau;
            txtXacNhan.MaxLength = QuyDinh.MaxLenMatKhau;
            // N-14: TabIndex tuần tự
            txtMatKhauCu.TabIndex = 1;
            txtMatKhauMoi.TabIndex = 2;
            txtXacNhan.TabIndex = 3;
            btnLuu.TabIndex = 4;
            btnHuy.TabIndex = 5;

            if (batBuoc)
            {
                Text = "Đổi mật khẩu (Bắt buộc lần đầu)";
                btnHuy.Text = "Đăng xuất";
            }
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (UI.Try(() => _bll.DoiMatKhau(txtMatKhauCu.Text, txtMatKhauMoi.Text, txtXacNhan.Text)))
            {
                UI.Info("Đổi mật khẩu thành công.");
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
