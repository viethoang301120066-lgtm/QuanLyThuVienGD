using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BLL;
using DTO;

namespace GUI
{
    /// <summary>
    /// Hộp thoại xác nhận trả sách: cho phép ghi nhận tình trạng từng cuốn (Bình thường / Hỏng / Mất),
    /// tiền bồi thường (tự gợi ý theo giá bìa) và trạng thái thu tiền phạt (trang 11–12 báo cáo nâng cấp).
    /// </summary>
    public class frmXacNhanTraSach : Form
    {
        private readonly IList<TraSachItemDTO> _items;
        private readonly DateTime _serverToday;
        private readonly DataGridView dgv = new DataGridView();
        private readonly CheckBox chkDaThu = new CheckBox();
        private readonly Label lblTong = new Label();
        private readonly Button btnXacNhan = new Button();
        private readonly Button btnHuy = new Button();

        private static readonly string[] DanhSachTrangThai = { "Bình thường", "Hỏng", "Mất" };

        public frmXacNhanTraSach(IList<TraSachItemDTO> items, DateTime serverToday)
        {
            _items = items;
            _serverToday = serverToday;

            SuspendLayout();
            Text = "Xác nhận trả sách & tình trạng sách";
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(780, 420);

            int soDocGia = items.Select(x => x.MaDocGia).Distinct().Count();
            var lblInfo = new Label
            {
                Text = soDocGia > 1
                    ? $"Đang trả {items.Count} cuốn sách thuộc {soDocGia} độc giả khác nhau (hệ thống sẽ in biên lai riêng cho từng độc giả)."
                    : $"Độc giả: {items[0].TenDocGia} — Trả {items.Count} cuốn sách. Có thể đổi tình trạng thành Hỏng / Mất nếu cần.",
                Location = new Point(16, 14),
                Size = new Size(748, 28),
                ForeColor = Color.FromArgb(31, 41, 55)
            };
            Controls.Add(lblInfo);

            dgv.Location = new Point(16, 48);
            dgv.Size = new Size(748, 240);
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.RowHeadersVisible = false;
            dgv.BackgroundColor = Color.White;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = UI.MauChinh;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            dgv.ColumnHeadersHeight = 32;
            dgv.RowTemplate.Height = 30;
            dgv.TabIndex = 1;

            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaPhieu", HeaderText = "Phiếu", ReadOnly = true, FillWeight = 45 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "TenDocGia", HeaderText = "Độc giả", ReadOnly = true, FillWeight = 120 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "TenSach", HeaderText = "Tên sách", ReadOnly = true, FillWeight = 175 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Phat", HeaderText = "Phạt quá hạn", ReadOnly = true, FillWeight = 85 });
            var colTT = new DataGridViewComboBoxColumn
            {
                Name = "TrangThai",
                HeaderText = "Tình trạng",
                DataSource = DanhSachTrangThai,
                FillWeight = 95,
                FlatStyle = FlatStyle.Flat
            };
            dgv.Columns.Add(colTT);
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "BoiThuong", HeaderText = "Bồi thường (đ)", ReadOnly = false, FillWeight = 95 });

            foreach (var it in items)
            {
                decimal phat = MuonTraBLL.TinhTienPhat(it.HanTra, serverToday, it.GiaBia);
                dgv.Rows.Add(it.MaPhieu, it.TenDocGia, it.TenSach, UI.Tien(phat), "Bình thường", "0");
            }
            dgv.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgv.IsCurrentCellDirty && dgv.CurrentCell is DataGridViewComboBoxCell)
                    dgv.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            dgv.CellValueChanged += Dgv_CellValueChanged;
            Controls.Add(dgv);

            chkDaThu.Text = "Xác nhận đã thu đủ tiền phạt & tiền bồi thường từ độc giả";
            chkDaThu.Checked = true;
            chkDaThu.AutoSize = true;
            chkDaThu.Location = new Point(16, 300);
            chkDaThu.TabIndex = 2;
            Controls.Add(chkDaThu);

            lblTong.Location = new Point(16, 330);
            lblTong.Size = new Size(748, 26);
            lblTong.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            lblTong.ForeColor = Color.FromArgb(185, 28, 28);
            Controls.Add(lblTong);

            btnXacNhan.Text = "Xác nhận trả sách";
            btnXacNhan.Location = new Point(496, 366);
            btnXacNhan.Size = new Size(154, 38);
            btnXacNhan.FlatStyle = FlatStyle.Flat;
            btnXacNhan.BackColor = Color.FromArgb(16, 185, 129);
            btnXacNhan.ForeColor = Color.White;
            btnXacNhan.UseVisualStyleBackColor = false;
            btnXacNhan.Cursor = Cursors.Hand;
            btnXacNhan.TabIndex = 3;
            btnXacNhan.Click += BtnXacNhan_Click;
            Controls.Add(btnXacNhan);

            btnHuy.Text = "Hủy";
            btnHuy.Location = new Point(660, 366);
            btnHuy.Size = new Size(104, 38);
            btnHuy.FlatStyle = FlatStyle.Flat;
            btnHuy.BackColor = Color.White;
            btnHuy.Cursor = Cursors.Hand;
            btnHuy.TabIndex = 4;
            btnHuy.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnHuy);

            AcceptButton = btnXacNhan;
            CancelButton = btnHuy;

            ResumeLayout(false);
            PerformLayout();

            CapNhatTong();
        }

        private void Dgv_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (e.ColumnIndex == dgv.Columns["TrangThai"].Index)
            {
                string tt = Convert.ToString(dgv.Rows[e.RowIndex].Cells["TrangThai"].Value);
                decimal giaBia = _items[e.RowIndex].GiaBia;
                decimal goiY = tt == "Mất" ? giaBia : (tt == "Hỏng" ? Math.Round(giaBia * 0.5m, 0) : 0);
                dgv.Rows[e.RowIndex].Cells["BoiThuong"].Value = goiY.ToString("0");
            }
            CapNhatTong();
        }

        private void CapNhatTong()
        {
            decimal tongPhat = 0, tongBT = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                tongPhat += MuonTraBLL.TinhTienPhat(_items[i].HanTra, _serverToday, _items[i].GiaBia);
                if (decimal.TryParse(Convert.ToString(dgv.Rows[i].Cells["BoiThuong"].Value)?.Replace(".", "").Replace(",", ""), out decimal bt) && bt > 0)
                    tongBT += bt;
            }
            lblTong.Text = $"Tổng tiền phạt quá hạn: {UI.Tien(tongPhat)} đ   |   Tiền bồi thường: {UI.Tien(tongBT)} đ   |   Tổng cộng: {UI.Tien(tongPhat + tongBT)} VNĐ";
        }

        private void BtnXacNhan_Click(object sender, EventArgs e)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                string ttText = Convert.ToString(dgv.Rows[i].Cells["TrangThai"].Value);
                _items[i].TrangThaiTra = ttText == "Mất" ? "Mat" : (ttText == "Hỏng" ? "Hong" : "BinhThuong");
                string btStr = Convert.ToString(dgv.Rows[i].Cells["BoiThuong"].Value)?.Replace(".", "").Replace(",", "").Trim() ?? "0";
                if (!decimal.TryParse(btStr, out decimal bt) || bt < 0)
                {
                    UI.Warn($"Tiền bồi thường ở dòng {i + 1} không hợp lệ.");
                    return;
                }
                _items[i].TienBoiThuong = bt;
                _items[i].DaThuPhat = chkDaThu.Checked;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
