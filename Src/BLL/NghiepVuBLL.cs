using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using DAL;
using DTO;

namespace BLL
{
    public class DanhMucBLL
    {
        private readonly DanhMucDAL _dal;
        private readonly LoaiDanhMuc _loai;
        private readonly HeThongDAL _heThong = new HeThongDAL();

        public DanhMucBLL(LoaiDanhMuc loai)
        {
            _loai = loai;
            _dal = new DanhMucDAL(loai);
        }

        public DataTable Search(string tuKhoa = "") => _dal.Search(tuKhoa);

        private void KiemTra(DanhMucDTO dm)
        {
            dm.Ten = (dm.Ten ?? "").Trim();
            if (dm.Ten == "") throw new BusinessException("Tên không được để trống.");
            if (dm.Ten.Length > QuyDinh.MaxLenTenDanhMuc)
                throw new BusinessException($"Tên tối đa {QuyDinh.MaxLenTenDanhMuc} ký tự.");
            if (_dal.TrungTen(dm.Ten, dm.Ma)) throw new BusinessException("Tên này đã tồn tại.");
        }

        public void Them(DanhMucDTO dm)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            dm.Ma = 0;
            KiemTra(dm);
            _dal.Insert(dm.Ten);
            _heThong.GhiNhatKy(tk.TenDangNhap, "Them", _loai.ToString(), "", $"Thêm {_loai}: {dm.Ten}");
        }

        public void Sua(DanhMucDTO dm)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            KiemTra(dm);
            if (!_dal.Update(dm))
                throw new BusinessException("Mục danh mục không còn tồn tại trong hệ thống. Vui lòng tải lại.");
            _heThong.GhiNhatKy(tk.TenDangNhap, "Sua", _loai.ToString(), dm.Ma.ToString(), $"Cập nhật tên: {dm.Ten}");
        }

        public void Xoa(int ma)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            if (_dal.DangDuocDung(ma)) throw new BusinessException("Đang có sách thuộc mục này, không thể xóa.");
            if (!_dal.Delete(ma))
                throw new BusinessException("Mục danh mục không còn tồn tại trong hệ thống.");
            _heThong.GhiNhatKy(tk.TenDangNhap, "Xoa", _loai.ToString(), ma.ToString(), "Xóa danh mục");
        }
    }

    public class SachBLL
    {
        private readonly SachDAL _dal = new SachDAL();
        private readonly HeThongDAL _heThong = new HeThongDAL();

        public DataTable Search(SachFilter f) => _dal.Search(f ?? new SachFilter());

        private static void KiemTra(SachDTO s, int namHienTai)
        {
            s.TenSach = (s.TenSach ?? "").Trim();
            if (s.TenSach == "") throw new BusinessException("Tên sách không được để trống.");
            if (s.TenSach.Length > QuyDinh.MaxLenTenSach)
                throw new BusinessException($"Tên sách tối đa {QuyDinh.MaxLenTenSach} ký tự.");
            if (s.MaTheLoai <= 0 || s.MaTacGia <= 0 || s.MaNXB <= 0)
                throw new BusinessException("Vui lòng chọn thể loại, tác giả và nhà xuất bản.");
            if (s.NamXB < QuyDinh.NamXuatBanToiThieu || s.NamXB > namHienTai)
                throw new BusinessException($"Năm xuất bản phải từ {QuyDinh.NamXuatBanToiThieu} đến {namHienTai}.");
            if (s.SoLuong < 0) throw new BusinessException("Số lượng không được âm.");
            if (s.GiaBia < 0) throw new BusinessException("Giá bìa không được âm.");
        }

        public int Them(SachDTO s)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            s.MaSach = 0;
            KiemTra(s, DataProvider.GetServerDate().Year);
            if (s.SoLuong <= 0) throw new BusinessException("Số lượng sách ban đầu phải lớn hơn 0.");
            int id = _dal.Insert(s);
            _heThong.GhiNhatKy(tk.TenDangNhap, "Them", "Sach", id.ToString(), $"Thêm sách \"{s.TenSach}\" (SL: {s.SoLuong}, giá bìa: {s.GiaBia:0})");
            return id;
        }

        /// <summary>L-03 & T-10: Cập nhật nguyên tử một câu lệnh kiểm tra tồn kho và RowVersion.</summary>
        public void Sua(SachDTO s)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            KiemTra(s, DataProvider.GetServerDate().Year);
            var res = _dal.UpdateAtomic(s);
            switch (res)
            {
                case UpdateResult.NotFound:
                    throw new BusinessException("Sách không còn tồn tại trong hệ thống. Vui lòng tải lại danh sách.");
                case UpdateResult.InsufficientStock:
                    int dangMuon = _dal.SoCuonDangMuon(s.MaSach);
                    throw new BusinessException($"Đang có {dangMuon} cuốn được mượn, số lượng không thể nhỏ hơn {dangMuon}.");
                case UpdateResult.ConcurrencyConflict:
                    throw new BusinessException("Thông tin sách đã bị người khác chỉnh sửa trước đó. Vui lòng tải lại danh sách rồi thử lưu lại.");
            }
            _heThong.GhiNhatKy(tk.TenDangNhap, "Sua", "Sach", s.MaSach.ToString(), $"Cập nhật sách \"{s.TenSach}\" (SL: {s.SoLuong}, giá bìa: {s.GiaBia:0})");
        }

        public void Xoa(int maSach)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            if (_dal.CoLichSuMuon(maSach))
                throw new BusinessException("Sách đã có lịch sử mượn, không thể xóa (có thể đặt số lượng = 0 hoặc ngừng lưu hành).");
            if (!_dal.Delete(maSach))
                throw new BusinessException("Sách không còn tồn tại trong hệ thống.");
            _heThong.GhiNhatKy(tk.TenDangNhap, "Xoa", "Sach", maSach.ToString(), "Xóa đầu sách");
        }

        public void DoiTrangThai(int maSach, bool hoatDong)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            if (!_dal.DoiTrangThai(maSach, hoatDong))
                throw new BusinessException("Sách không còn tồn tại trong hệ thống.");
            _heThong.GhiNhatKy(tk.TenDangNhap, hoatDong ? "KichHoat" : "NgungLuuHanh", "Sach", maSach.ToString(),
                hoatDong ? "Mở lại lưu hành sách" : "Ngừng lưu hành sách");
        }
    }

    public class DocGiaBLL
    {
        private readonly DocGiaDAL _dal = new DocGiaDAL();
        private readonly HeThongDAL _heThong = new HeThongDAL();

        public DataTable Search(string tuKhoa, string tinhTrang) => _dal.Search(tuKhoa, tinhTrang);
        public DataRow GetById(int ma) => _dal.GetById(ma);

        private void KiemTra(DocGiaDTO d)
        {
            DateTime serverToday = DataProvider.GetServerDate();
            d.HoTen = (d.HoTen ?? "").Trim();
            d.DiaChi = (d.DiaChi ?? "").Trim();
            d.SoDienThoai = (d.SoDienThoai ?? "").Trim();
            d.Email = (d.Email ?? "").Trim();

            if (d.HoTen == "") throw new BusinessException("Họ tên không được để trống.");
            if (d.HoTen.Length > QuyDinh.MaxLenHoTen)
                throw new BusinessException($"Họ tên tối đa {QuyDinh.MaxLenHoTen} ký tự.");
            if (d.DiaChi.Length > QuyDinh.MaxLenDiaChi)
                throw new BusinessException($"Địa chỉ tối đa {QuyDinh.MaxLenDiaChi} ký tự.");
            if (d.NgaySinh.HasValue && (d.NgaySinh.Value.Year < 1900 || d.NgaySinh.Value.AddYears(QuyDinh.TuoiDocGiaToiThieu) > serverToday))
                throw new BusinessException($"Ngày sinh không hợp lệ (độc giả phải từ {QuyDinh.TuoiDocGiaToiThieu} tuổi trở lên).");
            if (d.GioiTinh != "Nam" && d.GioiTinh != "Nữ")
                throw new BusinessException("Giới tính chỉ được là Nam hoặc Nữ.");

            if (!string.IsNullOrWhiteSpace(d.SoDienThoai))
            {
                if (d.SoDienThoai.Length > QuyDinh.MaxLenSoDienThoai ||
                    !Regex.IsMatch(d.SoDienThoai, @"^0\d{9,10}$"))
                    throw new BusinessException("Số điện thoại không hợp lệ (10-11 số, bắt đầu bằng 0).");
                if (_dal.TrungSoDienThoai(d.SoDienThoai, d.MaDocGia))
                    throw new BusinessException("Số điện thoại này đã được đăng ký bởi độc giả khác.");
            }
            if (!string.IsNullOrWhiteSpace(d.Email))
            {
                if (d.Email.Length > QuyDinh.MaxLenEmail ||
                    !Regex.IsMatch(d.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    throw new BusinessException("Email không hợp lệ.");
            }
            if (d.NgayHetHan.Date <= d.NgayLapThe.Date)
                throw new BusinessException("Ngày hết hạn phải sau ngày lập thẻ.");
        }

        // T-09: đặt MaDocGia = 0 trước khi kiểm tra trùng SĐT
        public int Them(DocGiaDTO d)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            d.MaDocGia = 0;
            KiemTra(d);
            int id = _dal.Insert(d);
            _heThong.GhiNhatKy(tk.TenDangNhap, "Them", "DocGia", id.ToString(), $"Thêm độc giả \"{d.HoTen}\"");
            return id;
        }

        public void Sua(DocGiaDTO d)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            KiemTra(d);
            var res = _dal.Update(d);
            if (res == UpdateResult.NotFound)
                throw new BusinessException("Độc giả không còn tồn tại trong hệ thống. Vui lòng tải lại danh sách.");
            if (res == UpdateResult.ConcurrencyConflict)
                throw new BusinessException("Thông tin độc giả đã bị người khác chỉnh sửa trước đó. Vui lòng tải lại danh sách rồi thử lưu lại.");
            _heThong.GhiNhatKy(tk.TenDangNhap, "Sua", "DocGia", d.MaDocGia.ToString(), $"Cập nhật độc giả \"{d.HoTen}\"");
        }

        public void Xoa(int ma)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            if (_dal.CoPhieuMuon(ma)) throw new BusinessException("Độc giả đã có phiếu mượn, không thể xóa (có thể vô hiệu hóa thẻ).");
            if (!_dal.Delete(ma))
                throw new BusinessException("Độc giả không còn tồn tại trong hệ thống.");
            _heThong.GhiNhatKy(tk.TenDangNhap, "Xoa", "DocGia", ma.ToString(), "Xóa độc giả");
        }

        public void DoiTrangThai(int ma, bool hoatDong)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            if (!_dal.DoiTrangThai(ma, hoatDong))
                throw new BusinessException("Độc giả không còn tồn tại trong hệ thống.");
            _heThong.GhiNhatKy(tk.TenDangNhap, hoatDong ? "KichHoat" : "VoHieuHoa", "DocGia", ma.ToString(),
                hoatDong ? "Mở lại thẻ độc giả" : "Vô hiệu hóa thẻ độc giả");
        }

        public void GiaHanThe(int maDocGia, int? soThang = null)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            int thang = soThang ?? QuyDinh.ThoiHanTheThang;
            if (thang <= 0) throw new BusinessException("Số tháng gia hạn phải lớn hơn 0.");
            if (!_dal.GiaHanThe(maDocGia, thang))
                throw new BusinessException("Không thể gia hạn thẻ (độc giả không tồn tại).");
            _heThong.GhiNhatKy(tk.TenDangNhap, "GiaHanThe", "DocGia", maDocGia.ToString(), $"Gia hạn thẻ +{thang} tháng");
        }
    }

    public class MuonTraBLL
    {
        private readonly PhieuMuonDAL _dal = new PhieuMuonDAL();
        private readonly DocGiaDAL _docGiaDal = new DocGiaDAL();
        private readonly SachDAL _sachDal = new SachDAL();
        private readonly HeThongDAL _heThong = new HeThongDAL();

        public DataTable GetDangMuon(string tuKhoa, bool chiQuaHan) =>
            _dal.GetDangMuon(tuKhoa, chiQuaHan ? "QuaHan" : "");

        public DataTable GetDangMuon(string tuKhoa, string tinhTrang) =>
            _dal.GetDangMuon(tuKhoa, tinhTrang);

        public DataTable GetLichSu(string tuKhoa) => _dal.GetLichSu(tuKhoa);
        public DataRow GetPhieuMuonInfo(int maPhieu) => _dal.GetPhieuMuonInfo(maPhieu);
        public DataTable GetChiTietPhieuMuon(int maPhieu) => _dal.GetChiTietPhieuMuon(maPhieu);

        /// <summary>
        /// L-03, L-04, T-03, T-06, T-08, T-11:
        /// Kiểm tra nhanh ở BLL và kiểm tra lại toàn bộ điều kiện (có khóa UPDLOCK) ngay trong transaction ở DAL.
        /// </summary>
        public int MuonSach(int maDocGia, DateTime hanTra, List<int> dsMaSach)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();

            if (dsMaSach == null || dsMaSach.Count == 0)
                throw new BusinessException("Chưa chọn sách nào.");
            if (new HashSet<int>(dsMaSach).Count != dsMaSach.Count)
                throw new BusinessException("Mỗi đầu sách chỉ được mượn 1 cuốn trong một phiếu.");

            DateTime serverToday = DataProvider.GetServerDate();
            var dg = _docGiaDal.GetById(maDocGia);
            if (dg == null) throw new BusinessException("Vui lòng chọn độc giả.");
            if (!Convert.ToBoolean(dg["TrangThai"]))
                throw new BusinessException("Thẻ độc giả đang bị vô hiệu hóa.");
            var ngayHetHan = ((DateTime)dg["NgayHetHan"]).Date;
            if (ngayHetHan < serverToday) throw new BusinessException("Thẻ độc giả đã hết hạn.");
            if ((int)dg["QuaHan"] > 0) throw new BusinessException("Độc giả đang có sách quá hạn chưa trả.");
            if (hanTra.Date <= serverToday) throw new BusinessException("Hạn trả phải sau ngày hôm nay.");
            if (hanTra.Date > ngayHetHan)
                throw new BusinessException($"Hạn trả ({hanTra:dd/MM/yyyy}) không được vượt quá ngày hết hạn thẻ ({ngayHetHan:dd/MM/yyyy}).");
            if (hanTra.Date > serverToday.AddDays(QuyDinh.SoNgayMuonToiDa))
                throw new BusinessException($"Thời hạn mượn tối đa là {QuyDinh.SoNgayMuonToiDa} ngày (đến {serverToday.AddDays(QuyDinh.SoNgayMuonToiDa):dd/MM/yyyy}).");

            int tong = (int)dg["DangMuon"] + dsMaSach.Count;
            if (tong > QuyDinh.SoSachMuonToiDa)
                throw new BusinessException(
                    $"Mỗi độc giả mượn tối đa {QuyDinh.SoSachMuonToiDa} cuốn (đang mượn {dg["DangMuon"]}).");

            foreach (int ma in dsMaSach)
            {
                if (_dal.DangMuonSachNay(maDocGia, ma))
                    throw new BusinessException($"Độc giả đang mượn 1 cuốn thuộc đầu sách này (mã {ma}) chưa trả.");
                int con = _sachDal.SoLuongCon(ma);
                if (con < 0)
                    throw new BusinessException($"Sách mã {ma} không còn tồn tại trong hệ thống.");
                if (con == 0)
                    throw new BusinessException($"Sách mã {ma} đã hết cuốn khả dụng.");
            }

            try
            {
                int maPhieu = _dal.TaoPhieu(new PhieuMuonDTO
                {
                    MaDocGia = maDocGia,
                    TenDangNhap = tk.TenDangNhap,
                    NgayMuon = serverToday,
                    HanTra = hanTra.Date
                }, dsMaSach, QuyDinh.SoSachMuonToiDa, QuyDinh.SoNgayMuonToiDa);
                _heThong.GhiNhatKy(tk.TenDangNhap, "LapPhieuMuon", "PhieuMuon", maPhieu.ToString(),
                    $"Độc giả #{maDocGia}, {dsMaSach.Count} cuốn, hạn trả {hanTra:dd/MM/yyyy}");
                return maPhieu;
            }
            catch (DomainException ex)
            {
                throw new BusinessException(ex.Message);
            }
        }

        public static decimal TinhTienPhat(DateTime hanTra, DateTime ngayTra, decimal giaBia = 0)
        {
            int tre = (ngayTra.Date - hanTra.Date).Days;
            decimal phat = tre > 0 ? tre * QuyDinh.TienPhatMoiNgay : 0;
            if (giaBia > 0 && phat > giaBia) phat = giaBia;
            return phat;
        }

        /// <summary>Trả một cuốn sách theo ngày máy chủ, trả về tiền phạt.</summary>
        public decimal TraSach(int maPhieu, int maSach)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            DateTime serverToday = DataProvider.GetServerDate();
            var hanTra = _dal.GetHanTra(maPhieu, maSach) ?? throw new BusinessException("Không tìm thấy phiếu mượn.");
            decimal phat = TinhTienPhat(hanTra, serverToday);
            if (!_dal.TraSach(maPhieu, maSach, serverToday, phat, tk.TenDangNhap))
                throw new BusinessException("Sách này đã được trả trước đó.");
            _heThong.GhiNhatKy(tk.TenDangNhap, "TraSach", "ChiTietPhieuMuon", $"{maPhieu}:{maSach}", $"Trả sách, phạt {phat:0}đ");
            return phat;
        }

        /// <summary>T-07 + Nâng cấp: Trả nhiều cuốn nguyên tử (hỗ trợ sách hỏng/mất, bồi thường, người nhận trả, trạng thái thu).</summary>
        public Dictionary<string, KetQuaTraSachDTO> TraNhieuSach(IList<TraSachItemDTO> items, out DateTime serverToday)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            try
            {
                var kq = _dal.TraNhieuSach(items, QuyDinh.TienPhatMoiNgay, tk.TenDangNhap, out serverToday);
                decimal tongPhat = 0, tongBT = 0;
                foreach (var v in kq.Values) { tongPhat += v.TienPhat; tongBT += v.TienBoiThuong; }
                _heThong.GhiNhatKy(tk.TenDangNhap, "TraNhieuSach", "ChiTietPhieuMuon", items.Count.ToString(),
                    $"Trả {items.Count} cuốn, tiền phạt {tongPhat:0}đ, bồi thường {tongBT:0}đ");
                return kq;
            }
            catch (DomainException ex)
            {
                throw new BusinessException(ex.Message);
            }
        }

        /// <summary>T-08: Gia hạn riêng từng cuốn sách đã chọn với đầy đủ ràng buộc số lần, quá hạn và hạn thẻ.</summary>
        public void GiaHanCuon(int maPhieu, int maSach, int? soNgay = null)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            int ngay = soNgay ?? QuyDinh.SoNgayGiaHan;
            if (ngay <= 0) throw new BusinessException("Số ngày gia hạn phải lớn hơn 0.");

            var info = _dal.GetPhieuGiaHanInfo(maPhieu, maSach);
            if (info == null) throw new BusinessException("Không tìm thấy cuốn sách đang mượn để gia hạn.");

            KiemTraDieuKienGiaHan(info, maPhieu, ngay);

            if (!_dal.GiaHanCuon(maPhieu, maSach, ngay, QuyDinh.SoLanGiaHanToiDa))
                throw new BusinessException("Gia hạn thất bại (sách đã quá hạn hoặc đã hết lượt gia hạn).");
            _heThong.GhiNhatKy(tk.TenDangNhap, "GiaHanCuon", "ChiTietPhieuMuon", $"{maPhieu}:{maSach}", $"Gia hạn +{ngay} ngày");
        }

        /// <summary>Gia hạn toàn phiếu mượn (giữ tương thích cho luồng gia hạn cả phiếu).</summary>
        public void GiaHanMuon(int maPhieu, int? soNgay = null)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            int ngay = soNgay ?? QuyDinh.SoNgayGiaHan;
            if (ngay <= 0) throw new BusinessException("Số ngày gia hạn phải lớn hơn 0.");

            var info = _dal.GetPhieuGiaHanInfo(maPhieu);
            if (info == null) throw new BusinessException("Không tìm thấy phiếu mượn.");

            KiemTraDieuKienGiaHan(info, maPhieu, ngay);

            if (!_dal.GiaHanMuon(maPhieu, ngay, QuyDinh.SoLanGiaHanToiDa))
                throw new BusinessException("Gia hạn thất bại (phiếu đã quá hạn hoặc đã hết lượt gia hạn).");
            _heThong.GhiNhatKy(tk.TenDangNhap, "GiaHanPhieu", "PhieuMuon", maPhieu.ToString(), $"Gia hạn +{ngay} ngày");
        }

        private static void KiemTraDieuKienGiaHan(DataRow info, int maPhieu, int ngay)
        {
            DateTime hanTra = ((DateTime)info["HanTra"]).Date;
            DateTime serverToday = ((DateTime)info["ServerToday"]).Date;
            DateTime ngayHetHanThe = ((DateTime)info["NgayHetHan"]).Date;
            int soLanGiaHan = Convert.ToInt32(info["SoLanGiaHan"]);
            int quaHanDocGia = Convert.ToInt32(info["QuaHanDocGia"]);

            if (hanTra < serverToday)
                throw new BusinessException("Sách/phiếu mượn đã quá hạn, không thể gia hạn (vui lòng trả sách và nộp phạt).");
            if (quaHanDocGia > 0)
                throw new BusinessException("Độc giả đang có sách quá hạn ở phiếu khác, không thể gia hạn.");
            if (soLanGiaHan >= QuyDinh.SoLanGiaHanToiDa)
                throw new BusinessException($"Đã đạt giới hạn tối đa {QuyDinh.SoLanGiaHanToiDa} lần gia hạn (phiếu số {maPhieu}).");
            if (hanTra.AddDays(ngay) > ngayHetHanThe)
                throw new BusinessException($"Gia hạn vượt quá ngày hết hạn thẻ độc giả ({ngayHetHanThe:dd/MM/yyyy}).");
        }

        /// <summary>Hủy phiếu mượn nhập nhầm (chỉ cho phép khi chưa có sách nào của phiếu được trả).</summary>
        public void HuyPhieu(int maPhieu)
        {
            var tk = PhienDangNhap.YeuCauDangNhap();
            try
            {
                _dal.HuyPhieu(maPhieu);
                _heThong.GhiNhatKy(tk.TenDangNhap, "HuyPhieu", "PhieuMuon", maPhieu.ToString(), "Hủy phiếu mượn nhập nhầm");
            }
            catch (DomainException ex)
            {
                throw new BusinessException(ex.Message);
            }
        }
    }

    public class ThongKeBLL
    {
        private readonly ThongKeDAL _dal = new ThongKeDAL();
        public DataRow GetTongQuan() => _dal.GetTongQuan();

        /// <summary>T-02 & T-03: Khớp theo (Nam, Thang) dạng số nguyên + ngày máy chủ + InvariantCulture.</summary>
        public DataTable MuonTheoThang()
        {
            var raw = _dal.MuonTheoThang();
            var dt = new DataTable();
            dt.Columns.Add("Thang", typeof(string));
            dt.Columns.Add("SoLuot", typeof(int));

            var map = new Dictionary<int, int>();
            foreach (DataRow r in raw.Rows)
            {
                int key = Convert.ToInt32(r["Nam"]) * 100 + Convert.ToInt32(r["Thang"]);
                map[key] = Convert.ToInt32(r["SoLuot"]);
            }

            DateTime now = DataProvider.GetServerDate();
            for (int i = 5; i >= 0; i--)
            {
                var d = new DateTime(now.Year, now.Month, 1).AddMonths(-i);
                int key = d.Year * 100 + d.Month;
                string label = d.ToString("MM/yyyy", CultureInfo.InvariantCulture);
                dt.Rows.Add(label, map.ContainsKey(key) ? map[key] : 0);
            }
            return dt;
        }

        public DataTable TienPhatTheoThang() => _dal.TienPhatTheoThang();
        public DataTable TopSachMuon(int top = 5) => _dal.TopSachMuon(top);
        public DataTable DocGiaMuonNhieu(int top = 5) => _dal.DocGiaMuonNhieu(top);
        public DataTable SachSapHet(int nguong = 2) => _dal.SachSapHet(nguong);
        public DataTable SachTheoTheLoai() => _dal.SachTheoTheLoai();
    }

    /// <summary>Quản trị hệ thống (chỉ Admin): cấu hình quy định động, nhật ký thao tác, sao lưu/phục hồi, kiểm tra kết nối.</summary>
    public class HeThongBLL
    {
        private readonly HeThongDAL _dal = new HeThongDAL();

        public static string GetCurrentConnectionString() => DataProvider.ConnectionString;
        public static bool TestConnection(string connStr, out string message) => DataProvider.TestConnection(connStr, out message);

        public static void ApDungChuoiKetNoi(string connStr)
        {
            DataProvider.ResetConnection(connStr);
            QuyDinh.XoaCache();
        }

        public CauHinhQuyDinhDTO GetCauHinh()
        {
            PhienDangNhap.YeuCauAdmin();
            QuyDinh.TaiLai();
            return QuyDinh.BanSaoHienTai();
        }

        public void LuuCauHinh(CauHinhQuyDinhDTO c)
        {
            var admin = PhienDangNhap.YeuCauAdmin();
            if (c.SoSachMuonToiDa < 1 || c.SoSachMuonToiDa > 50)
                throw new BusinessException("Số sách mượn tối đa phải từ 1 đến 50.");
            if (c.SoNgayMuonMacDinh < 1 || c.SoNgayMuonMacDinh > c.SoNgayMuonToiDa)
                throw new BusinessException("Số ngày mượn mặc định phải từ 1 và không vượt quá số ngày mượn tối đa.");
            if (c.SoNgayMuonToiDa < 1 || c.SoNgayMuonToiDa > 365)
                throw new BusinessException("Số ngày mượn tối đa phải từ 1 đến 365.");
            if (c.SoNgayGiaHan < 1 || c.SoNgayGiaHan > 90)
                throw new BusinessException("Số ngày mỗi lần gia hạn phải từ 1 đến 90.");
            if (c.SoLanGiaHanToiDa < 0 || c.SoLanGiaHanToiDa > 20)
                throw new BusinessException("Số lần gia hạn tối đa phải từ 0 đến 20.");
            if (c.TienPhatMoiNgay < 0)
                throw new BusinessException("Tiền phạt mỗi ngày không được âm.");
            if (c.ThoiHanTheThang < 1 || c.ThoiHanTheThang > 120)
                throw new BusinessException("Thời hạn thẻ phải từ 1 đến 120 tháng.");
            if (c.SoLanSaiToiDa < 3 || c.SoLanSaiToiDa > 20)
                throw new BusinessException("Số lần nhập sai tối đa phải từ 3 đến 20.");
            if (c.PhutKhoaTaiKhoan < 1 || c.PhutKhoaTaiKhoan > 1440)
                throw new BusinessException("Thời gian khóa tạm phải từ 1 đến 1440 phút.");
            if (string.IsNullOrWhiteSpace(c.TenDonVi))
                throw new BusinessException("Tên đơn vị không được để trống.");

            _dal.SaveQuyDinh(new Dictionary<string, string>
            {
                ["SoSachMuonToiDa"] = c.SoSachMuonToiDa.ToString(CultureInfo.InvariantCulture),
                ["SoNgayMuonMacDinh"] = c.SoNgayMuonMacDinh.ToString(CultureInfo.InvariantCulture),
                ["SoNgayMuonToiDa"] = c.SoNgayMuonToiDa.ToString(CultureInfo.InvariantCulture),
                ["SoNgayGiaHan"] = c.SoNgayGiaHan.ToString(CultureInfo.InvariantCulture),
                ["SoLanGiaHanToiDa"] = c.SoLanGiaHanToiDa.ToString(CultureInfo.InvariantCulture),
                ["TienPhatMoiNgay"] = c.TienPhatMoiNgay.ToString("0", CultureInfo.InvariantCulture),
                ["ThoiHanTheThang"] = c.ThoiHanTheThang.ToString(CultureInfo.InvariantCulture),
                ["SoLanSaiToiDa"] = c.SoLanSaiToiDa.ToString(CultureInfo.InvariantCulture),
                ["PhutKhoaTaiKhoan"] = c.PhutKhoaTaiKhoan.ToString(CultureInfo.InvariantCulture),
                ["TenDonVi"] = c.TenDonVi.Trim(),
                ["DiaChiDonVi"] = (c.DiaChiDonVi ?? "").Trim()
            });
            QuyDinh.TaiLai();
            _dal.GhiNhatKy(admin.TenDangNhap, "CapNhatQuyDinh", "CauHinhQuyDinh", "",
                $"Sách tối đa={c.SoSachMuonToiDa}, Mượn tối đa={c.SoNgayMuonToiDa}d, Phạt={c.TienPhatMoiNgay:0}đ, Đơn vị={c.TenDonVi}");
        }

        public DataTable SearchNhatKy(string tuKhoa, DateTime? tuNgay, DateTime? denNgay)
        {
            PhienDangNhap.YeuCauAdmin();
            return _dal.SearchNhatKy(tuKhoa, tuNgay, denNgay);
        }

        public void SaoLuuCSDL(string filePath)
        {
            var admin = PhienDangNhap.YeuCauAdmin();
            try
            {
                DataProvider.BackupDatabase(filePath);
                _dal.GhiNhatKy(admin.TenDangNhap, "SaoLuuCSDL", "Database", "", $"Sao lưu ra: {filePath}");
            }
            catch (DomainException ex) { throw new BusinessException(ex.Message); }
        }

        public void PhucHoiCSDL(string filePath)
        {
            var admin = PhienDangNhap.YeuCauAdmin();
            try
            {
                DataProvider.RestoreDatabase(filePath);
                QuyDinh.TaiLai();
                _dal.GhiNhatKy(admin.TenDangNhap, "PhucHoiCSDL", "Database", "", $"Phục hồi từ: {filePath}");
            }
            catch (DomainException ex) { throw new BusinessException(ex.Message); }
        }
    }
}
