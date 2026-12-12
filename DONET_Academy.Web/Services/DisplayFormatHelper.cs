using DONET_Academy.Core.Enums;

namespace DONET_Academy.Web.Services;

/// <summary>
/// Chuẩn hóa hiển thị thời gian theo buổi trong ngày (Sáng/Chiều/Tối, UTC+7)
/// và chuyển mã trạng thái hệ thống sang tiếng Việt tự nhiên cho giao diện người dùng.
/// </summary>
public static class DisplayFormatHelper
{
    public static DateTime ToVnTime(DateTime dt) =>
        dt.Kind == DateTimeKind.Local
            ? dt.ToUniversalTime().AddHours(7)
            : DateTime.SpecifyKind(dt, DateTimeKind.Utc).AddHours(7);

    public static string BuoiTrongNgay(DateTime vnTime) => vnTime.Hour switch
    {
        < 12 => "Sáng",
        < 18 => "Chiều",
        _ => "Tối"
    };

    /// <summary>
    /// Ví dụ: "Sáng 08:30" hoặc "Tối 20:00".
    /// </summary>
    public static string FormatVnTimePeriod(DateTime utcTime)
    {
        var vn = ToVnTime(utcTime);
        return $"{BuoiTrongNgay(vn)} {vn:HH:mm}";
    }

    /// <summary>
    /// Ví dụ: "Sáng 08:30:15" hoặc "Tối 20:00:05".
    /// </summary>
    public static string FormatVnTimePeriodSeconds(DateTime utcTime)
    {
        var vn = ToVnTime(utcTime);
        return $"{BuoiTrongNgay(vn)} {vn:HH:mm:ss}";
    }

    /// <summary>
    /// Ví dụ: "09/12/2026 · Sáng 02:00".
    /// </summary>
    public static string FormatVnDateTime(DateTime utcTime, bool includeYear = true)
    {
        var vn = ToVnTime(utcTime);
        var dateStr = includeYear ? vn.ToString("dd/MM/yyyy") : vn.ToString("dd/MM");
        return $"{dateStr} · {BuoiTrongNgay(vn)} {vn:HH:mm}";
    }

    /// <summary>
    /// Ví dụ: "Sáng 02:00:10 · 09/12/2026".
    /// </summary>
    public static string FormatVnTimeSecondsDate(DateTime utcTime)
    {
        var vn = ToVnTime(utcTime);
        return $"{BuoiTrongNgay(vn)} {vn:HH:mm:ss} · {vn:dd/MM/yyyy}";
    }

    /// <summary>
    /// Ví dụ: "09/12/2026".
    /// </summary>
    public static string FormatVnDate(DateTime utcTime) => ToVnTime(utcTime).ToString("dd/MM/yyyy");

    /// <summary>
    /// Hiển thị khoảng thời gian buổi học rõ Sáng/Chiều/Tối:
    /// - Cùng ngày &amp; cùng buổi: "09/12/2026 · Sáng 02:00 – 03:30"
    /// - Cùng ngày &amp; khác buổi: "09/12/2026 · Sáng 11:30 – Chiều 13:00"
    /// - Khác ngày: "08/12/2026 · Tối 23:30 – 09/12/2026 · Sáng 01:00"
    /// </summary>
    public static string FormatSessionRange(DateTime startUtc, DateTime endUtc)
    {
        var s = ToVnTime(startUtc);
        var e = ToVnTime(endUtc);
        var pStart = BuoiTrongNgay(s);
        var pEnd = BuoiTrongNgay(e);

        if (s.Date == e.Date)
        {
            return pStart == pEnd
                ? $"{s:dd/MM/yyyy} · {pStart} {s:HH:mm} – {e:HH:mm}"
                : $"{s:dd/MM/yyyy} · {pStart} {s:HH:mm} – {pEnd} {e:HH:mm}";
        }

        return $"{s:dd/MM/yyyy} · {pStart} {s:HH:mm} – {e:dd/MM/yyyy} · {pEnd} {e:HH:mm}";
    }

    /// <summary>
    /// Chuyển mã trạng thái sang tiếng Việt có dấu, có khoảng trắng tự nhiên.
    /// </summary>
    public static string StatusText(string? code) => code?.Trim() switch
    {
        null or "" => "—",
        "Trong" => "Còn trống",
        "DaDat" => "Đã đặt",
        "DangHoc" => "Đang học",
        "DangDienRa" => "Đang diễn ra",
        "ChuaDienRa" => "Chưa diễn ra",
        "HoanThanh" => "Hoàn thành",
        "DaHoanThanh" => "Đã hoàn thành",
        "DaHuy" => "Đã hủy",
        "VangMat" => "Vắng mặt",
        "ChoXacNhan" => "Chờ xác nhận",
        "ChoDuyet" => "Chờ duyệt",
        "DaDuyet" => "Đã duyệt",
        "TuChoi" => "Từ chối",
        "ChoXuLy" => "Chờ xử lý",
        "DaXuLy" => "Đã xử lý",
        "DaChuyenTien" => "Đã chuyển tiền",
        "DangXuLy" => "Đang xử lý",
        "ThanhCong" => "Thành công",
        "ThatBai" => "Thất bại",
        "BiKhoa" => "Bị khóa",
        "HoatDong" => "Hoạt động",
        _ => code
    };

    /// <summary>
    /// Chuyển loại đối tượng báo cáo vi phạm sang tiếng Việt có dấu.
    /// </summary>
    public static string TargetTypeText(string? code) => code?.Trim() switch
    {
        null or "" => "—",
        "BaiDang" => "Bài đăng",
        "BinhLuan" => "Bình luận",
        "NguoiDung" => "Người dùng",
        _ => code
    };

    /// <summary>
    /// Chuyển tên vai trò hệ thống sang tiếng Việt có dấu.
    /// </summary>
    public static string RoleText(string? role) => role?.Trim() switch
    {
        null or "" => "—",
        "Admin" => "Quản trị",
        "GiaoVien" => "Giáo viên",
        "HocSinh" => "Học sinh",
        _ => role
    };

    /// <summary>
    /// Chuyển loại giao dịch ví sang tiếng Việt có dấu, tránh thuật ngữ nội bộ.
    /// </summary>
    public static string TransactionTypeText(LoaiGiaoDichVi type) => type switch
    {
        LoaiGiaoDichVi.NapTien => "Nạp tiền vào ví",
        LoaiGiaoDichVi.ThanhToanKhoaHoc => "Thanh toán khóa học",
        LoaiGiaoDichVi.TamGiuDatLich => "Tạm giữ đặt lịch",
        LoaiGiaoDichVi.QuyetToanDoanhThu => "Chi trả doanh thu giảng dạy",
        LoaiGiaoDichVi.RutTien => "Rút tiền về ngân hàng",
        LoaiGiaoDichVi.HoanTienHuyLich => "Hoàn tiền hủy lịch",
        LoaiGiaoDichVi.ThanhToanPremium => "Thanh toán gói Premium",
        _ => type.ToString()
    };

    /// <summary>
    /// Overload nhận chuỗi mã loại giao dịch ví.
    /// </summary>
    public static string TransactionTypeText(string? type)
    {
        if (string.IsNullOrWhiteSpace(type)) return "—";
        return Enum.TryParse<LoaiGiaoDichVi>(type.Trim(), out var parsed)
            ? TransactionTypeText(parsed)
            : type;
    }

    /// <summary>
    /// Chuyển mã phương thức thanh toán sang nhãn tiếng Việt dễ hiểu.
    /// </summary>
    public static string PaymentMethodText(string? method)
    {
        if (string.IsNullOrWhiteSpace(method)) return "—";
        var parts = method.Trim().Split('|', StringSplitOptions.TrimEntries);
        var label = parts[0] switch
        {
            "VietQR-Demo" or "VietQR" => "VietQR mô phỏng",
            "ViNoiBo" or "INTERNAL_WALLET" => "Ví nội bộ DONET",
            "VNPAY_QR" => "VNPAY QR",
            "VNPAY_ATM" => "VNPAY ATM nội địa",
            "CARD_INTL" => "Thẻ quốc tế",
            "MOMO" => "Ví MoMo",
            _ => parts[0]
        };

        if (parts.Length > 1)
        {
            var purpose = parts[1] switch
            {
                "topup" => "Nạp ví",
                "course" => "Mua khóa học",
                "premium" => "Nâng cấp tài khoản",
                _ => null
            };
            if (purpose != null) return $"{label} ({purpose})";
        }

        return label;
    }
}
