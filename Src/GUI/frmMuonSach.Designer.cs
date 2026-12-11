namespace GUI
{
    partial class frmMuonSach
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.grpDocGia = new System.Windows.Forms.GroupBox();
            this.lblTimDG = new System.Windows.Forms.Label();
            this.txtTimDocGia = new System.Windows.Forms.TextBox();
            this.lblDocGia = new System.Windows.Forms.Label();
            this.cbDocGia = new System.Windows.Forms.ComboBox();
            this.lblHanTra = new System.Windows.Forms.Label();
            this.dtpHanTra = new System.Windows.Forms.DateTimePicker();
            this.lblThongTinDG = new System.Windows.Forms.Label();
            this.pnlPhai = new System.Windows.Forms.Panel();
            this.grpPhieu = new System.Windows.Forms.GroupBox();
            this.lstSachMuon = new System.Windows.Forms.ListBox();
            this.pnlNutPhieu = new System.Windows.Forms.Panel();
            this.lblSoLuong = new System.Windows.Forms.Label();
            this.btnBoChon = new System.Windows.Forms.Button();
            this.btnLapPhieu = new System.Windows.Forms.Button();
            this.grpChonSach = new System.Windows.Forms.GroupBox();
            this.pnlTim = new System.Windows.Forms.Panel();
            this.lblTim = new System.Windows.Forms.Label();
            this.txtTimSach = new System.Windows.Forms.TextBox();
            this.btnThemSach = new System.Windows.Forms.Button();
            this.dgvSach = new System.Windows.Forms.DataGridView();
            this.tmrTimKiem = new System.Windows.Forms.Timer(this.components);
            this.grpDocGia.SuspendLayout();
            this.pnlPhai.SuspendLayout();
            this.grpPhieu.SuspendLayout();
            this.pnlNutPhieu.SuspendLayout();
            this.grpChonSach.SuspendLayout();
            this.pnlTim.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSach)).BeginInit();
            this.SuspendLayout();
            //
            // grpDocGia
            //
            this.grpDocGia.Name = "grpDocGia";
            this.grpDocGia.TabIndex = 0;
            this.grpDocGia.Dock = System.Windows.Forms.DockStyle.Top;
            this.grpDocGia.Size = new System.Drawing.Size(1000, 110);
            this.grpDocGia.Text = "1. Chọn độc giả";
            this.grpDocGia.BackColor = System.Drawing.Color.White;
            this.grpDocGia.Padding = new System.Windows.Forms.Padding(8);
            this.grpDocGia.Controls.Add(this.lblThongTinDG);
            this.grpDocGia.Controls.Add(this.dtpHanTra);
            this.grpDocGia.Controls.Add(this.lblHanTra);
            this.grpDocGia.Controls.Add(this.cbDocGia);
            this.grpDocGia.Controls.Add(this.lblDocGia);
            this.grpDocGia.Controls.Add(this.txtTimDocGia);
            this.grpDocGia.Controls.Add(this.lblTimDG);
            //
            // lblTimDG
            //
            this.lblTimDG.Name = "lblTimDG";
            this.lblTimDG.AutoSize = true;
            this.lblTimDG.Location = new System.Drawing.Point(15, 33);
            this.lblTimDG.Text = "Tìm ĐG";
            //
            // txtTimDocGia
            //
            this.txtTimDocGia.Name = "txtTimDocGia";
            this.txtTimDocGia.TabIndex = 1;
            this.txtTimDocGia.Location = new System.Drawing.Point(82, 30);
            this.txtTimDocGia.Size = new System.Drawing.Size(200, 30);
            //
            // lblDocGia
            //
            this.lblDocGia.Name = "lblDocGia";
            this.lblDocGia.AutoSize = true;
            this.lblDocGia.Location = new System.Drawing.Point(295, 33);
            this.lblDocGia.Text = "Độc giả";
            //
            // cbDocGia
            //
            this.cbDocGia.Name = "cbDocGia";
            this.cbDocGia.TabIndex = 2;
            this.cbDocGia.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbDocGia.Location = new System.Drawing.Point(365, 30);
            this.cbDocGia.Size = new System.Drawing.Size(340, 31);
            this.cbDocGia.SelectedIndexChanged += new System.EventHandler(this.cbDocGia_SelectedIndexChanged);
            //
            // lblHanTra
            //
            this.lblHanTra.Name = "lblHanTra";
            this.lblHanTra.AutoSize = true;
            this.lblHanTra.Location = new System.Drawing.Point(720, 33);
            this.lblHanTra.Text = "Hạn trả";
            //
            // dtpHanTra
            //
            this.dtpHanTra.Name = "dtpHanTra";
            this.dtpHanTra.TabIndex = 3;
            this.dtpHanTra.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpHanTra.CustomFormat = "dd/MM/yyyy";
            this.dtpHanTra.Location = new System.Drawing.Point(790, 30);
            this.dtpHanTra.Size = new System.Drawing.Size(135, 30);
            //
            // lblThongTinDG
            //
            this.lblThongTinDG.Name = "lblThongTinDG";
            this.lblThongTinDG.AutoSize = true;
            this.lblThongTinDG.Location = new System.Drawing.Point(82, 72);
            this.lblThongTinDG.Text = "";
            this.lblThongTinDG.ForeColor = System.Drawing.Color.FromArgb(55, 65, 81);
            //
            // pnlPhai
            //
            this.pnlPhai.Name = "pnlPhai";
            this.pnlPhai.TabIndex = 2;
            this.pnlPhai.Dock = System.Windows.Forms.DockStyle.Right;
            this.pnlPhai.Size = new System.Drawing.Size(380, 500);
            this.pnlPhai.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.pnlPhai.Controls.Add(this.grpPhieu);
            //
            // grpPhieu
            //
            this.grpPhieu.Name = "grpPhieu";
            this.grpPhieu.TabIndex = 0;
            this.grpPhieu.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpPhieu.Size = new System.Drawing.Size(1000, 400);
            this.grpPhieu.Text = "3. Sách sẽ mượn";
            this.grpPhieu.BackColor = System.Drawing.Color.White;
            this.grpPhieu.Padding = new System.Windows.Forms.Padding(8);
            this.grpPhieu.Controls.Add(this.lstSachMuon);
            this.grpPhieu.Controls.Add(this.pnlNutPhieu);
            //
            // lstSachMuon
            //
            this.lstSachMuon.Name = "lstSachMuon";
            this.lstSachMuon.TabIndex = 1;
            this.lstSachMuon.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lstSachMuon.IntegralHeight = false;
            //
            // pnlNutPhieu
            //
            this.pnlNutPhieu.Name = "pnlNutPhieu";
            this.pnlNutPhieu.TabIndex = 2;
            this.pnlNutPhieu.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlNutPhieu.Size = new System.Drawing.Size(360, 90);
            this.pnlNutPhieu.Controls.Add(this.btnLapPhieu);
            this.pnlNutPhieu.Controls.Add(this.btnBoChon);
            this.pnlNutPhieu.Controls.Add(this.lblSoLuong);
            //
            // lblSoLuong
            //
            this.lblSoLuong.Name = "lblSoLuong";
            this.lblSoLuong.AutoSize = true;
            this.lblSoLuong.Location = new System.Drawing.Point(4, 8);
            this.lblSoLuong.Text = "0 cuốn";
            //
            // btnBoChon
            //
            this.btnBoChon.Name = "btnBoChon";
            this.btnBoChon.TabIndex = 1;
            this.btnBoChon.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnBoChon.Location = new System.Drawing.Point(4, 40);
            this.btnBoChon.Size = new System.Drawing.Size(110, 34);
            this.btnBoChon.Text = "Bỏ chọn";
            this.btnBoChon.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnBoChon.BackColor = System.Drawing.Color.White;
            this.btnBoChon.UseVisualStyleBackColor = false;
            this.btnBoChon.Click += new System.EventHandler(this.btnBoChon_Click);
            //
            // btnLapPhieu
            //
            this.btnLapPhieu.Name = "btnLapPhieu";
            this.btnLapPhieu.TabIndex = 2;
            this.btnLapPhieu.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLapPhieu.Location = new System.Drawing.Point(124, 40);
            this.btnLapPhieu.Size = new System.Drawing.Size(200, 34);
            this.btnLapPhieu.Text = "Lập phiếu mượn";
            this.btnLapPhieu.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnLapPhieu.BackColor = System.Drawing.Color.FromArgb(16, 185, 129);
            this.btnLapPhieu.ForeColor = System.Drawing.Color.White;
            this.btnLapPhieu.UseVisualStyleBackColor = false;
            this.btnLapPhieu.Click += new System.EventHandler(this.btnLapPhieu_Click);
            //
            // grpChonSach
            //
            this.grpChonSach.Name = "grpChonSach";
            this.grpChonSach.TabIndex = 1;
            this.grpChonSach.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpChonSach.Size = new System.Drawing.Size(1000, 500);
            this.grpChonSach.Text = "2. Chọn sách (nhấp đúp để thêm)";
            this.grpChonSach.BackColor = System.Drawing.Color.White;
            this.grpChonSach.Padding = new System.Windows.Forms.Padding(8);
            this.grpChonSach.Controls.Add(this.dgvSach);
            this.grpChonSach.Controls.Add(this.pnlTim);
            //
            // pnlTim
            //
            this.pnlTim.Name = "pnlTim";
            this.pnlTim.TabIndex = 0;
            this.pnlTim.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTim.Size = new System.Drawing.Size(500, 44);
            this.pnlTim.Controls.Add(this.btnThemSach);
            this.pnlTim.Controls.Add(this.txtTimSach);
            this.pnlTim.Controls.Add(this.lblTim);
            //
            // lblTim
            //
            this.lblTim.Name = "lblTim";
            this.lblTim.AutoSize = true;
            this.lblTim.Location = new System.Drawing.Point(4, 10);
            this.lblTim.Text = "Tìm sách";
            //
            // txtTimSach
            //
            this.txtTimSach.Name = "txtTimSach";
            this.txtTimSach.TabIndex = 1;
            this.txtTimSach.Location = new System.Drawing.Point(90, 6);
            this.txtTimSach.Size = new System.Drawing.Size(300, 30);
            //
            // btnThemSach
            //
            this.btnThemSach.Name = "btnThemSach";
            this.btnThemSach.TabIndex = 2;
            this.btnThemSach.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnThemSach.Location = new System.Drawing.Point(400, 4);
            this.btnThemSach.Size = new System.Drawing.Size(110, 34);
            this.btnThemSach.Text = "Thêm >>";
            this.btnThemSach.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnThemSach.BackColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnThemSach.ForeColor = System.Drawing.Color.White;
            this.btnThemSach.UseVisualStyleBackColor = false;
            this.btnThemSach.Click += new System.EventHandler(this.btnThemSach_Click);
            //
            // dgvSach
            //
            this.dgvSach.Name = "dgvSach";
            this.dgvSach.TabIndex = 1;
            this.dgvSach.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvSach.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvSach_CellDoubleClick);
            this.dgvSach.DataBindingComplete += new System.Windows.Forms.DataGridViewBindingCompleteEventHandler(this.dgvSach_DataBindingComplete);
            //
            // tmrTimKiem
            //
            this.tmrTimKiem.Interval = 300;
            this.tmrTimKiem.Tick += new System.EventHandler(this.tmrTimKiem_Tick);
            //
            // frmMuonSach
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(1000, 640);
            this.Controls.Add(this.grpChonSach);
            this.Controls.Add(this.pnlPhai);
            this.Controls.Add(this.grpDocGia);
            this.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.Name = "frmMuonSach";
            this.Text = "Mượn sách";
            this.Load += new System.EventHandler(this.frmMuonSach_Load);
            this.grpDocGia.ResumeLayout(false);
            this.grpDocGia.PerformLayout();
            this.pnlPhai.ResumeLayout(false);
            this.grpPhieu.ResumeLayout(false);
            this.pnlNutPhieu.ResumeLayout(false);
            this.pnlNutPhieu.PerformLayout();
            this.grpChonSach.ResumeLayout(false);
            this.pnlTim.ResumeLayout(false);
            this.pnlTim.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSach)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.GroupBox grpDocGia;
        private System.Windows.Forms.Label lblTimDG;
        private System.Windows.Forms.TextBox txtTimDocGia;
        private System.Windows.Forms.Label lblDocGia;
        private System.Windows.Forms.ComboBox cbDocGia;
        private System.Windows.Forms.Label lblHanTra;
        private System.Windows.Forms.DateTimePicker dtpHanTra;
        private System.Windows.Forms.Label lblThongTinDG;
        private System.Windows.Forms.Panel pnlPhai;
        private System.Windows.Forms.GroupBox grpPhieu;
        private System.Windows.Forms.ListBox lstSachMuon;
        private System.Windows.Forms.Panel pnlNutPhieu;
        private System.Windows.Forms.Label lblSoLuong;
        private System.Windows.Forms.Button btnBoChon;
        private System.Windows.Forms.Button btnLapPhieu;
        private System.Windows.Forms.GroupBox grpChonSach;
        private System.Windows.Forms.Panel pnlTim;
        private System.Windows.Forms.Label lblTim;
        private System.Windows.Forms.TextBox txtTimSach;
        private System.Windows.Forms.Button btnThemSach;
        private System.Windows.Forms.DataGridView dgvSach;
        private System.Windows.Forms.Timer tmrTimKiem;
    }
}
