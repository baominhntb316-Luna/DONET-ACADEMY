using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DONET_Academy.Core.Contracts;

/// <summary>
/// Luật nhập liệu tài khoản dùng chung cho đăng ký, đăng nhập và hồ sơ (Backend kiểm tra, Web chỉ gợi ý).
/// </summary>
public static class Tv1Validation
{
    // Số di động Việt Nam: 10 chữ số, đầu 03/05/07/08/09.
    private static readonly Regex VnMobile = new(@"^0[35789][0-9]{8}$", RegexOptions.CultureInvariant);
    private static readonly Regex PersonName = new(@"^[\p{L}\p{M}][\p{L}\p{M} .'\-]*$", RegexOptions.CultureInvariant);

    public const string PhoneMessage = "Số điện thoại phải gồm 10 chữ số, bắt đầu bằng 03, 05, 07, 08 hoặc 09 (VD: 0912345678).";
    public const string PhoneInUseMessage = "Số điện thoại này đã được dùng cho tài khoản khác.";
    public const string NameMessage = "Họ tên chỉ gồm chữ cái, khoảng trắng và các dấu . ' - (từ 2 đến 150 ký tự).";
    public const string BirthDateMessage = "Ngày sinh phải cho tuổi từ 5 đến 100.";
    public const string GenderMessage = "Giới tính chỉ nhận Nam, Nữ hoặc Khác.";
    public static readonly string[] Genders = ["Nam", "Nữ", "Khác"];

    /// <summary>Trả về số chuẩn dạng 0xxxxxxxxx, hoặc null nếu không phải số di động Việt Nam hợp lệ.
    /// Chấp nhận dấu cách, dấu chấm, gạch ngang, ngoặc và tiền tố +84.</summary>
    public static string? NormalizePhone(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var s = input.Trim();
        if (s.Length > 20 || s.Any(c => !(char.IsAsciiDigit(c) || c is ' ' or '.' or '-' or '(' or ')' or '+'))) return null;
        if (s.LastIndexOf('+') > 0) return null;
        var digits = new string(s.Where(char.IsAsciiDigit).ToArray());
        if (s.StartsWith('+'))
        {
            if (!digits.StartsWith("84", StringComparison.Ordinal)) return null;
            digits = "0" + digits[2..];
        }
        else if (digits.Length == 11 && digits.StartsWith("84", StringComparison.Ordinal))
            digits = "0" + digits[2..];
        return VnMobile.IsMatch(digits) ? digits : null;
    }

    /// <summary>Gộp khoảng trắng thừa; trả về null nếu họ tên có số, ký tự đặc biệt hoặc độ dài không hợp lệ.</summary>
    public static string? NormalizeName(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var s = string.Join(' ', input.Normalize(NormalizationForm.FormC).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return s.Length is >= 2 and <= 150 && s.Count(char.IsLetter) >= 2 && PersonName.IsMatch(s) ? s : null;
    }

    public static bool IsValidBirthDate(DateTime? birthDate, DateTime todayUtc) =>
        birthDate is null ||
        (birthDate.Value.Date <= todayUtc.Date.AddYears(-5) && birthDate.Value.Date >= todayUtc.Date.AddYears(-100));

    /// <summary>Bỏ trống = null; ngoài ra chỉ nhận Nam / Nữ / Khác (không phân biệt hoa thường).</summary>
    public static bool TryNormalizeGender(string? input, out string? gender)
    {
        gender = null;
        if (string.IsNullOrWhiteSpace(input)) return true;
        var s = input.Trim().Normalize(NormalizationForm.FormC);
        gender = Genders.FirstOrDefault(g => string.Equals(g, s, StringComparison.OrdinalIgnoreCase));
        return gender != null;
    }
}

/// <summary>Luật nhập tài khoản ngân hàng nhận tiền của giáo viên.</summary>
public static class Tv5Validation
{
    public const string BankAccountMessage = "Số tài khoản chỉ gồm chữ số, dài từ 6 đến 19 số.";
    public const string BankOwnerMessage = "Tên chủ tài khoản chỉ gồm chữ cái và khoảng trắng (từ 2 đến 150 ký tự).";
    public const string BankNameMessage = "Tên ngân hàng phải từ 2 đến 100 ký tự.";

    /// <summary>Bỏ dấu cách / chấm / gạch; null nếu không phải 6–19 chữ số.</summary>
    public static string? NormalizeBankAccount(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var s = input.Trim();
        if (s.Any(c => !(char.IsAsciiDigit(c) || c is ' ' or '.' or '-'))) return null;
        var digits = new string(s.Where(char.IsAsciiDigit).ToArray());
        return digits.Length is >= 6 and <= 19 ? digits : null;
    }

    /// <summary>Tên chủ tài khoản kiểu ngân hàng: in hoa, không dấu ("Nguyễn Văn Bình" → "NGUYEN VAN BINH").</summary>
    public static string? NormalizeBankOwner(string? input)
    {
        var name = Tv1Validation.NormalizeName(input);
        if (name == null || name.Any(c => c is '.' or '\'' or '-')) return null;
        var decomposed = name.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var plain = new string(decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        return plain.Normalize(NormalizationForm.FormC).ToUpperInvariant();
    }
}
