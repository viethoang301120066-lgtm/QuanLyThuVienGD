using System;

namespace DTO
{
    /// <summary>Ngoại lệ miền nghiệp vụ dùng chung giữa DAL và BLL (chuyển sang cảnh báo thân thiện ở GUI).</summary>
    public class DomainException : Exception
    {
        public DomainException(string message) : base(message) { }
        public DomainException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>Ngoại lệ tầng truy cập dữ liệu đã được dịch từ mã lỗi SQL Server.</summary>
    public class DataAccessException : Exception
    {
        public bool IsConnectionError { get; }
        public int SqlErrorNumber { get; }

        public DataAccessException(string message, bool isConnectionError = false, int sqlErrorNumber = 0, Exception inner = null)
            : base(message, inner)
        {
            IsConnectionError = isConnectionError;
            SqlErrorNumber = sqlErrorNumber;
        }
    }

    /// <summary>Kết quả cập nhật có kiểm tra đồng thời (RowVersion) và tồn kho (L-03, T-10).</summary>
    public enum UpdateResult
    {
        Success = 1,
        NotFound = 0,
        ConcurrencyConflict = -1,
        InsufficientStock = -2
    }

    public class TaiKhoanDTO
    {
        public string TenDangNhap { get; set; }
        public string MatKhau { get; set; }
        public string MatKhauSalt { get; set; }
        public int SoVongLap { get; set; }
        public string HoTen { get; set; }
        public string VaiTro { get; set; }   // "Admin" | "ThuThu"
        public int SoLanSai { get; set; }
        public DateTime? KhoaDen { get; set; }
        public bool BatBuocDoiMatKhau { get; set; }
        public bool TrangThai { get; set; } = true;
        public byte[] RowVersion { get; set; }
    }

    /// <summary>Dùng chung cho Thể loại / Tác giả / Nhà xuất bản (cùng cấu trúc Mã - Tên).</summary>
    public class DanhMucDTO
    {
        public int Ma { get; set; }
        public string Ten { get; set; }
    }

    public enum LoaiDanhMuc { TheLoai, TacGia, NhaXuatBan }

    public class SachDTO
    {
        public int MaSach { get; set; }
        public string TenSach { get; set; }
        public int MaTheLoai { get; set; }
        public int MaTacGia { get; set; }
        public int MaNXB { get; set; }
        public int NamXB { get; set; }
        public int SoLuong { get; set; }
        public decimal GiaBia { get; set; }
        public bool TrangThai { get; set; } = true;
        public byte[] RowVersion { get; set; }
    }

    /// <summary>Điều kiện lọc sách. Giá trị null = không lọc theo tiêu chí đó.</summary>
    public class SachFilter
    {
        public string TuKhoa { get; set; }
        public int? MaTheLoai { get; set; }
        public int? MaTacGia { get; set; }
        public int? MaNXB { get; set; }
        public int? NamTu { get; set; }
        public int? NamDen { get; set; }
        public bool? ConSach { get; set; }   // true = còn, false = hết
        public bool ChiHoatDong { get; set; } // true = chỉ lấy sách đang hoạt động (dùng khi cho mượn)
    }

    public class DocGiaDTO
    {
        public int MaDocGia { get; set; }
        public string HoTen { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string GioiTinh { get; set; }
        public string DiaChi { get; set; }
        public string SoDienThoai { get; set; }
        public string Email { get; set; }
        public DateTime NgayLapThe { get; set; }
        public DateTime NgayHetHan { get; set; }
        public bool TrangThai { get; set; } = true;
        public byte[] RowVersion { get; set; }
    }

    public class PhieuMuonDTO
    {
        public int MaPhieu { get; set; }
        public int MaDocGia { get; set; }
        public string TenDangNhap { get; set; }
        public DateTime NgayMuon { get; set; }
        public DateTime HanTra { get; set; }
    }

    /// <summary>Thông tin một cuốn sách cần trả trong giao dịch trả nhiều cuốn (hỗ trợ bình thường / hỏng / mất).</summary>
    public class TraSachItemDTO
    {
        public int MaPhieu { get; set; }
        public int MaSach { get; set; }
        public int MaDocGia { get; set; }
        public string TenDocGia { get; set; }
        public string TenSach { get; set; }
        public DateTime HanTra { get; set; }
        public decimal GiaBia { get; set; }
        public string TrangThaiTra { get; set; } = "BinhThuong";  // BinhThuong | Hong | Mat
        public decimal TienBoiThuong { get; set; }
        public bool DaThuPhat { get; set; } = true;
    }

    /// <summary>Kết quả tiền phạt + bồi thường của từng cuốn sau khi trả.</summary>
    public class KetQuaTraSachDTO
    {
        public int MaPhieu { get; set; }
        public int MaSach { get; set; }
        public decimal TienPhat { get; set; }
        public decimal TienBoiThuong { get; set; }
        public string TrangThaiTra { get; set; }
        public bool DaThuPhat { get; set; }
    }

    /// <summary>Cấu hình quy định nghiệp vụ động lưu trong bảng CauHinhQuyDinh (B-06, N-05).</summary>
    public class CauHinhQuyDinhDTO
    {
        public int SoSachMuonToiDa { get; set; } = 5;
        public int SoNgayMuonMacDinh { get; set; } = 14;
        public int SoNgayMuonToiDa { get; set; } = 30;
        public int SoNgayGiaHan { get; set; } = 7;
        public int SoLanGiaHanToiDa { get; set; } = 2;
        public decimal TienPhatMoiNgay { get; set; } = 5000;
        public int ThoiHanTheThang { get; set; } = 12;
        public int SoLanSaiToiDa { get; set; } = 5;
        public int PhutKhoaTaiKhoan { get; set; } = 15;
        public string TenDonVi { get; set; } = "THƯ VIỆN TRƯỜNG ĐẠI HỌC";
        public string DiaChiDonVi { get; set; } = "Hệ thống Quản lý Thư viện (.NET)";
    }
}
