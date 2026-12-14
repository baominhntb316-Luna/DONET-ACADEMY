using System.ComponentModel.DataAnnotations;

namespace DONET_Academy.Core.Contracts;

// ========================================================
// TV4 (MINH) — HỢP ĐỒNG DTO GIA SƯ 1-1, HỦY 48H, ĐÁNH GIÁ & CỘNG ĐỒNG
// ========================================================

public sealed record Tv4ServiceResult<T>(bool Success, T? Data, string Message, int StatusCode = 200)
{
    public static Tv4ServiceResult<T> Ok(T data, string message = "", int statusCode = 200) => new(true, data, message, statusCode);
    public static Tv4ServiceResult<T> Fail(string message, int statusCode = 400) => new(false, default, message, statusCode);
}

// --- Module 5: Lịch rảnh & Đặt lịch ---
public sealed record TutorSubjectRateDto(int MaMonHoc, string TenMonHoc, decimal GiaTienMoiGio, string? TrinhDo);

public sealed record SlotDto(
    int MaLichRanh,
    int MaHoSoGiaoVien,
    string TenGiaoVien,
    int MaMonHoc,
    string TenMonHoc,
    DateTime ThoiGianBatDau,
    DateTime ThoiGianKetThuc,
    decimal GiaTien,
    string TrangThai,
    string? RowVersionBase64,
    string? TenHocSinhDat = null,
    bool CoViPhamHoacVangMat = false,
    string? NhanTrangThaiDong = null);

public sealed record TutorListItemDto(
    int MaHoSoGiaoVien,
    string HoTen,
    string? GioiThieu,
    string? BangCapChungChi,
    int SoNamKinhNghiem,
    double DanhGiaTB,
    int TongDanhGia,
    List<TutorSubjectRateDto> MonDays,
    List<SlotDto> LichRanhs);

public sealed record TeacherSchedulePageDto(
    List<SlotDto> Slots,
    List<LookupDto> ApprovedSubjects);

public sealed record CreateSlotRequest(
    [Required] int MaMonHoc,
    [Required] DateTime ThoiGianBatDau,
    [Required] DateTime ThoiGianKetThuc,
    [Range(50000, 100000000)] decimal GiaTien);

public sealed record UpdateSlotRequest(
    [Required] int MaMonHoc,
    [Required] DateTime ThoiGianBatDau,
    [Required] DateTime ThoiGianKetThuc,
    [Range(50000, 100000000)] decimal GiaTien,
    string? RowVersionBase64);

public sealed record CancelPolicyDto(
    int MaChinhSachHuy,
    string TenChinhSach,
    int SoGioTruocBuoiHoc,
    double TiLeHoanTien,
    string? MoTa,
    DateTime HieuLucTu,
    bool TrangThai);

public sealed record UpdateCancelPolicyRequest(
    [Required, StringLength(100)] string TenChinhSach,
    [Range(1, 720)] int SoGioTruocBuoiHoc,
    [Range(0.0, 1.0)] double TiLeHoanTien,
    [StringLength(250)] string? MoTa);

public sealed record BookingConfirmDto(
    SlotDto Slot,
    CancelPolicyDto Policy);

public sealed record CreateBookingRequest(
    [Required] int MaLichRanh,
    string? RowVersionBase64);

public sealed record BookingDto(
    int MaDatLich,
    int MaLichRanh,
    int MaHoSoHocSinh,
    string TenHocSinh,
    int MaHoSoGiaoVien,
    string TenGiaoVien,
    string TenMonHoc,
    DateTime ThoiGianBatDau,
    DateTime ThoiGianKetThuc,
    decimal GiaTien,
    DateTime ThoiGianDat,
    string TrangThai,
    int? MaPhienHoc,
    string? MaPhong,
    string? LinkPhongHoc,
    string? TrangThaiPhien,
    bool DaHoanThanhNghiemThu,
    bool DaCoYeuCauHuy,
    string? TrangThaiYeuCauHuy,
    bool DaDanhGia,
    int SoGioBaoTruocHuy,
    double TiLeHoanDungHan,
    bool CoViPhamHoacVangMat = false,
    string? NhanTrangThaiDong = null,
    bool CoTheDanhGia = false);

// --- Module 6: Phiên học 1-1 ---
public sealed record SessionDto(
    int MaPhienHoc,
    int MaDatLich,
    string MaPhong,
    string LinkPhongHoc,
    string TenMonHoc,
    string TenHocSinh,
    string TenGiaoVien,
    DateTime ThoiGianBatDau,
    DateTime ThoiGianKetThuc,
    decimal GiaTien,
    DateTime? GioVaoHocSinh,
    DateTime? GioVaoGiaoVien,
    DateTime? BatDauThucTe,
    DateTime? KetThucThucTe,
    string TrangThai,
    bool DaHoanThanhNghiemThu,
    string? GhiChuBuoiHoc,
    bool HocSinhDaRoiPhong = false,
    DateTime? ThoiGianRoiPhongHocSinh = null,
    bool GiaoVienDaRoiPhong = false,
    DateTime? ThoiGianRoiPhongGiaoVien = null,
    bool HocSinhTamMatKetNoi = false,
    bool GiaoVienTamMatKetNoi = false,
    bool DaCoYeuCauHuy = false,
    string? TrangThaiYeuCauHuy = null,
    double TiLeSanNhan = 0.20,
    string? TrangThaiDatLich = null,
    int ThoiGianDaRoiHocSinhGiay = 0,
    int ThoiGianDaRoiGiaoVienGiay = 0,
    bool CoViPhamHoacVangMat = false,
    string? NhanTrangThaiDong = null,
    bool CoTheDanhGia = false);

public sealed record CompleteSessionRequest([StringLength(500)] string? GhiChuBuoiHoc);

// --- Module 7: Hủy buổi & Hoàn tiền 48h ---
public sealed record CreateCancellationRequest(
    [Required] int MaDatLich,
    [Required, StringLength(500, MinimumLength = 5)] string LyDoHuy);

public sealed record CancellationDto(
    int MaYeuCauHuy,
    int MaDatLich,
    string TenMonHoc,
    string TenHocSinh,
    string TenGiaoVien,
    string TenNguoiHuy,
    DateTime ThoiGianBatDauBuoiHoc,
    DateTime ThoiGianHuy,
    string? LyDoHuy,
    decimal GiaBuoiHoc,
    decimal SoTienDuocHoan,
    bool DungHan,
    string TrangThai,
    bool DaHoanTien,
    DateTime? NgayHoanTien,
    int SoGioTruocBuoiHoc = 48,
    double TiLeHoanChinhSach = 1.0,
    string? TenChinhSachHuy = null,
    int? MaPhienHoc = null);

public sealed record ReviewCancellationRequest(bool Approve, [StringLength(500)] string? GhiChu);

// --- Module 8: Đánh giá ---
public sealed record CreateReviewRequest(
    [Required] int MaDatLich,
    [Range(1, 5)] int SoSao,
    [StringLength(1000)] string? BinhLuan);

public sealed record ReviewDto(
    int MaDanhGia,
    int MaDatLich,
    string TenHocSinh,
    string TenMonHoc,
    int SoSao,
    string? BinhLuan,
    DateTime NgayDanhGia,
    int MaHoSoGiaoVien = 0,
    string TenGiaoVien = "",
    int MaHoSoHocSinh = 0,
    DateTime? ThoiGianBatDau = null);

// --- Module 16: Cộng đồng & Kiểm duyệt Vi phạm ---
public sealed record CommentDto(
    int MaBinhLuan,
    int MaBaiDang,
    int MaNguoiDung,
    string TenNguoiDung,
    string NoiDung,
    DateTime NgayBinhLuan,
    bool LaCuaToi);

public sealed record PostListItemDto(
    int MaBaiDang,
    int MaNguoiDung,
    string TenTacGia,
    string TieuDe,
    string NoiDungTomTat,
    DateTime NgayDang,
    int LuotXem,
    int DiemVote,
    int SoBinhLuan,
    int UserVote,
    bool LaCuaToi);

public sealed record PostDetailDto(
    int MaBaiDang,
    int MaNguoiDung,
    string TenTacGia,
    string TieuDe,
    string NoiDung,
    DateTime NgayDang,
    int LuotXem,
    int DiemVote,
    int UserVote,
    bool LaCuaToi,
    List<CommentDto> BinhLuans);

public sealed record CreatePostRequest(
    [Required, StringLength(250, MinimumLength = 5)] string TieuDe,
    [Required, StringLength(5000, MinimumLength = 10)] string NoiDung);

public sealed record UpdatePostRequest(
    [Required, StringLength(250, MinimumLength = 5)] string TieuDe,
    [Required, StringLength(5000, MinimumLength = 10)] string NoiDung);

public sealed record CreateCommentRequest(
    [Required, StringLength(2000, MinimumLength = 2)] string NoiDung);

public sealed record VoteRequest([Range(-1, 1)] int DiemVote);

public sealed record VoteResultDto(int MaBaiDang, int DiemVote, int UserVote);

public sealed record CreateReportRequest(
    [Required, StringLength(50)] string LoaiDoiTuong,
    [Required] int MaDoiTuong,
    [Required, StringLength(500, MinimumLength = 5)] string LyDo);

public sealed record ReportDto(
    int MaBaoCao,
    string TenNguoiBaoCao,
    string LoaiDoiTuong,
    int MaDoiTuong,
    string? NoiDungTrichDan,
    string LyDo,
    string TrangThai,
    string? GhiChuXuLy,
    DateTime NgayTao);

public sealed record ResolveReportRequest(bool HideContent, [StringLength(500)] string? GhiChuXuLy);
