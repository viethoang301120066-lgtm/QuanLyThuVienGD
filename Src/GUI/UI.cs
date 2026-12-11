using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using BLL;
using DTO;

namespace GUI
{
    /// <summary>Các hàm tiện ích giao diện dùng chung (T-04, N-08, N-09, N-10).</summary>
    public static class UI
    {
        public static readonly Color MauChinh = Color.FromArgb(37, 99, 235);
        public static readonly Color MauNen = Color.FromArgb(243, 244, 246);
        public static readonly Color MauCanhBao = Color.FromArgb(254, 226, 226);
        public static readonly CultureInfo CultureVN = CultureInfo.GetCultureInfo("vi-VN");

        /// <summary>N-10: Định dạng tiền tệ thống nhất theo chuẩn vi-VN (ví dụ: 10.000).</summary>
        public static string Tien(decimal soTien) => soTien.ToString("#,##0", CultureVN);

        public static void Info(string msg) =>
            MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Warn(string msg) =>
            MessageBox.Show(msg, "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static bool Confirm(string msg) =>
            MessageBox.Show(msg, "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        /// <summary>
        /// T-04: Chạy thao tác, tự phân loại lỗi nghiệp vụ (BusinessException / DomainException)
        /// và lỗi CSDL đã được dịch mã ở tầng DAL (DataAccessException) mà không phụ thuộc SqlClient.
        /// </summary>
        public static bool Try(Action action)
        {
            try { action(); return true; }
            catch (BusinessException ex) { Warn(ex.Message); }
            catch (DomainException ex) { Warn(ex.Message); }
            catch (DataAccessException ex)
            {
                MessageBox.Show(ex.Message,
                    ex.IsConnectionError ? "Lỗi kết nối CSDL" : "Lỗi cơ sở dữ liệu",
                    MessageBoxButtons.OK,
                    ex.IsConnectionError ? MessageBoxIcon.Error : MessageBoxIcon.Warning);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            return false;
        }

        public static void StyleGrid(DataGridView g)
        {
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.RowHeadersVisible = false;
            g.ShowCellToolTips = true;   // N-08: hiển thị tooltip khi chữ trong ô bị rút gọn
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = MauChinh;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            float dpiScale = g.DeviceDpi > 0 ? g.DeviceDpi / 96f : 1f;
            g.ColumnHeadersHeight = Math.Max(34, (int)Math.Round(34f * dpiScale));
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.RowTemplate.Height = Math.Max(30, (int)Math.Round(30f * dpiScale));
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 251);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(191, 219, 254);
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
        }

        /// <summary>
        /// N-09: Tạo cột tường minh theo ĐÚNG thứ tự spec ("TenCot:Tiêu đề") với AutoGenerateColumns = false,
        /// khắc phục triệt để lỗi WinForms bị đẩy cột về cuối khi đặt DisplayIndex trước lúc hiện lưới.
        /// </summary>
        public static void Columns(DataGridView g, params string[] spec)
        {
            var dt = g.DataSource as DataTable;
            g.AutoGenerateColumns = false;
            g.Columns.Clear();

            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < spec.Length; i++)
            {
                var p = spec[i].Split(':');
                string name = p[0];
                string header = p.Length > 1 ? p[1] : name;
                used.Add(name);

                var col = new DataGridViewTextBoxColumn
                {
                    Name = name,
                    DataPropertyName = name,
                    HeaderText = header,
                    Visible = true,
                    SortMode = DataGridViewColumnSortMode.Automatic
                };

                Type dataType = dt != null && dt.Columns.Contains(name) ? dt.Columns[name].DataType : null;
                if (dataType == typeof(DateTime))
                {
                    col.DefaultCellStyle.Format = "dd/MM/yyyy";
                    col.DefaultCellStyle.FormatProvider = CultureVN;
                }
                else if (dataType == typeof(decimal) || dataType == typeof(double))
                {
                    col.DefaultCellStyle.Format = "#,##0";
                    col.DefaultCellStyle.FormatProvider = CultureVN;
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                g.Columns.Add(col);
            }

            // Giữ các cột còn lại ở trạng thái ẩn để tương thích nếu có mã đọc Cells theo tên
            if (dt != null)
            {
                foreach (DataColumn dc in dt.Columns)
                {
                    if (used.Contains(dc.ColumnName)) continue;
                    g.Columns.Add(new DataGridViewTextBoxColumn
                    {
                        Name = dc.ColumnName,
                        DataPropertyName = dc.ColumnName,
                        Visible = false
                    });
                }
            }
        }

        /// <summary>Đổ dữ liệu danh mục (cột Ma, Ten) vào ComboBox; có thể thêm dòng "Tất cả" (Ma = 0).</summary>
        public static void BindCombo(ComboBox cb, DataTable dt, string dongDau = null)
        {
            if (dongDau != null)
            {
                var r = dt.NewRow();
                r["Ma"] = 0;
                r["Ten"] = dongDau;
                dt.Rows.InsertAt(r, 0);
            }
            cb.DisplayMember = "Ten";
            cb.ValueMember = "Ma";
            cb.DataSource = dt;
        }

        /// <summary>Lấy giá trị đã chọn; 0 hoặc chưa chọn → null.</summary>
        public static int? SelectedId(ComboBox cb)
        {
            if (cb.SelectedValue == null || cb.SelectedValue is DataRowView) return null;
            int v = Convert.ToInt32(cb.SelectedValue);
            return v == 0 ? (int?)null : v;
        }
    }
}
