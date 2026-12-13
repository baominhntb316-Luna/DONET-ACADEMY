using System.Collections.Concurrent;
using System.Data;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>
/// Dịch vụ Checkout thanh toán Demo/Sandbox (VNPAY QR/ATM, Thẻ quốc tế, MoMo, Ví nội bộ).
/// Tách biệt khỏi WalletService, dùng các bảng hiện có trong ApplicationDbContext.
/// </summary>
public sealed class PaymentCheckoutService : IPaymentCheckoutService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;
    private readonly INotificationService? _notifications;

    /// <param name="notifications">Tùy chọn (test khởi tạo trực tiếp không cần): báo "Đăng ký khóa học thành công" như luồng mua bằng ví của TV2.</param>
    public PaymentCheckoutService(ApplicationDbContext db, IConfiguration config, INotificationService? notifications = null)
    {
        _db = db;
        _config = config;
        _notifications = notifications;
    }

    /// <summary>
    /// Khóa đang mở bán — CÙNG luật với CourseService (TV2): đã phát hành, môn chưa bị Admin ẩn, có ít nhất 1 bài học.
    /// Kiểm tra cả lúc tạo phiên lẫn lúc xác nhận thanh toán (trong lúc chờ, Admin có thể ngừng phát hành / ẩn môn / xóa bài).
    /// </summary>
    private Task<KhoaHocTriThuc?> FindCourseOnSaleAsync(int maKhoaHoc, CancellationToken ct) =>
        _db.KhoaHocTriThucs.AsNoTracking().FirstOrDefaultAsync(k => k.MaKhoaHoc == maKhoaHoc && k.DaPhatHanh &&
            k.MonHoc != null && k.MonHoc.TrangThai && k.ChuongHocs.Any(c => c.BaiHocs.Any()), ct);

    private async Task NotifyCourseEnrolledAsync(int maHoSoHocSinh, int? maKhoaHoc, decimal amount, string methodName)
    {
        if (_notifications == null || maKhoaHoc == null) return;
        try
        {
            var row = await _db.HoSoHocSinhs.AsNoTracking().Where(h => h.MaHoSoHocSinh == maHoSoHocSinh)
                .Select(h => new { h.MaNguoiDung, Ten = _db.KhoaHocTriThucs.Where(k => k.MaKhoaHoc == maKhoaHoc).Select(k => k.TenKhoaHoc).FirstOrDefault() })
                .FirstOrDefaultAsync();
            if (row == null) return;
            await _notifications.TaoThongBaoAsync(row.MaNguoiDung, "Đăng ký khóa học thành công",
                $"Bạn đã mua khóa \"{row.Ten}\" với giá {amount:N0}đ qua {methodName}. Chúc bạn học tốt!");
        }
        catch
        {
            // Thông báo là phần phụ: lỗi gửi thông báo không làm hỏng giao dịch đã hoàn tất.
        }
    }

    private static SemaphoreSlim GetLock(int maViTien) =>
        WalletConcurrencyLocks.GetWalletLock(maViTien);

    private bool IsSandboxKeyConfigured() =>
        !string.IsNullOrWhiteSpace(_config["Tv5:VnpayTmnCode"])
        || !string.IsNullOrWhiteSpace(_config["Tv5:MoMoPartnerCode"])
        || !string.IsNullOrWhiteSpace(_config["Tv5:StripeSecretKey"]);

    private bool IsSandboxEnabled() =>
        _config.GetValue<bool>("Tv5:EnableSandboxPayment")
        || _config.GetValue<bool>("Tv1:SeedDemo")
        || IsSandboxKeyConfigured()
        || !_db.Database.IsRelational();

    private static string EncodeMethod(string paymentMethod, string orderType, int? itemId) =>
        $"{paymentMethod}|{orderType}|{itemId ?? 0}";

    private static (string PaymentMethod, string OrderType, int? ItemId) DecodeMethod(string? phuongThuc)
    {
        if (string.IsNullOrWhiteSpace(phuongThuc))
            return (PaymentMethods.VnpayQr, CheckoutOrderTypes.Topup, null);

        var parts = phuongThuc.Split('|', StringSplitOptions.TrimEntries);
        var method = parts.Length > 0 && PaymentMethods.IsValid(parts[0]) ? parts[0] : PaymentMethods.VnpayQr;
        var type = parts.Length > 1 && CheckoutOrderTypes.IsValid(parts[1]) ? parts[1] : CheckoutOrderTypes.Topup;
        int? itemId = parts.Length > 2 && int.TryParse(parts[2], out var id) && id > 0 ? id : null;
        return (method, type, itemId);
    }

    private static string? MaskCard(string? cardNumber)
    {
        if (string.IsNullOrWhiteSpace(cardNumber)) return null;
        var digits = new string(cardNumber.Where(char.IsDigit).ToArray());
        if (digits.Length < 4) return null;
        return $"**** **** **** {digits[^4..]}";
    }

    private static bool ValidateCard(CreateCheckoutRequest req, out string error)
    {
        var raw = (req.CardNumber ?? "").Trim();
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.Length < 13 || digits.Length > 19 || raw.Any(ch => !char.IsDigit(ch) && ch != ' ' && ch != '-'))
        {
            error = "Số thẻ quốc tế test phải từ 13 đến 19 chữ số.";
            return false;
        }
        if (!LuhnHopLe(digits))
        {
            error = "Số thẻ không hợp lệ (sai số kiểm tra). Thẻ test: 4242 4242 4242 4242.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(req.CardExpiry) || !System.Text.RegularExpressions.Regex.IsMatch(req.CardExpiry.Trim(), @"^(0[1-9]|1[0-2])\/\d{2}$"))
        {
            error = "Ngày hết hạn thẻ phải đúng định dạng MM/YY (VD: 12/28).";
            return false;
        }
        // Thẻ dùng được đến hết tháng ghi trên thẻ (giờ Việt Nam).
        var exp = req.CardExpiry.Trim();
        var thangHetHan = new DateTime(2000 + int.Parse(exp[3..]), int.Parse(exp[..2]), 1);
        var homNay = DateTime.UtcNow.AddHours(7);
        if (thangHetHan < new DateTime(homNay.Year, homNay.Month, 1))
        {
            error = "Thẻ đã hết hạn.";
            return false;
        }

        var cvv = (req.CardCvv ?? "").Trim();
        if (cvv.Length < 3 || cvv.Length > 4 || !cvv.All(char.IsDigit))
        {
            error = "Mã bảo mật CVV phải gồm 3–4 chữ số.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    /// <summary>Thuật toán Luhn — mọi số thẻ Visa/Mastercard thật và thẻ test đều thỏa.</summary>
    private static bool LuhnHopLe(string digits)
    {
        int sum = 0;
        bool nhanDoi = false;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int d = digits[i] - '0';
            if (nhanDoi) { d *= 2; if (d > 9) d -= 9; }
            sum += d;
            nhanDoi = !nhanDoi;
        }
        return sum % 10 == 0;
    }

    private async Task<ViTien?> EnsureWalletAsync(int maNguoiDung, CancellationToken ct)
    {
        var wallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaNguoiDung == maNguoiDung, ct);
        if (wallet != null) return wallet;

        var initGate = WalletConcurrencyLocks.GetUserInitLock(maNguoiDung);
        await initGate.WaitAsync(ct);
        try
        {
            wallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaNguoiDung == maNguoiDung, ct);
            if (wallet != null) return wallet;

            if (!await _db.NguoiDungs.AnyAsync(n => n.MaNguoiDung == maNguoiDung, ct))
                return null;

            wallet = new ViTien
            {
                MaNguoiDung = maNguoiDung,
                SoDuKhaDung = 0,
                SoDuDongBang = 0,
                NgayCapNhat = DateTime.UtcNow
            };
            _db.ViTiens.Add(wallet);
            await _db.SaveChangesAsync(ct);
            return wallet;
        }
        finally
        {
            initGate.Release();
        }
    }

    private async Task<(bool Ok, string Error, decimal Amount, string Title, string Description, bool AlreadyOwned)> ResolveServerOrderAsync(
        int maHoSoHocSinh,
        string orderType,
        int? itemId,
        decimal? topupAmount,
        CancellationToken ct)
    {
        if (orderType == CheckoutOrderTypes.Topup)
        {
            var amount = topupAmount ?? 0;
            if (amount < 10000 || amount > 100000000 || amount != decimal.Truncate(amount))
                return (false, "Số tiền nạp ví phải từ 10.000 VNĐ đến 100.000.000 VNĐ (số nguyên).", 0, "", "", false);

            return (true, string.Empty, amount, $"Nạp tiền vào ví DONET ({amount:N0} đ)", "Nạp số dư khả dụng để học khóa học và đặt gia sư 1-1.", false);
        }

        if (orderType == CheckoutOrderTypes.Course)
        {
            if (!itemId.HasValue || itemId <= 0)
                return (false, "Thiếu mã khóa học cần thanh toán.", 0, "", "", false);

            var course = await FindCourseOnSaleAsync(itemId.Value, ct);
            if (course == null)
                return (false, "Không tìm thấy khóa học, khóa học đã ngừng mở bán hoặc chưa có bài học.", 0, "", "", false);

            if (course.GiaTien <= 0)
                return (false, "Khóa học miễn phí, bạn có thể ghi danh trực tiếp không cần thanh toán.", 0, "", "", false);

            // Không lọc TrangThai: unique index (học sinh, khóa) chặn mọi đăng ký thứ hai — giống CourseService.
            bool owned = await _db.DangKyKhoaHocs.AsNoTracking()
                .AnyAsync(d => d.MaHoSoHocSinh == maHoSoHocSinh && d.MaKhoaHoc == course.MaKhoaHoc, ct);

            return (true, string.Empty, course.GiaTien, $"Khóa học: {course.TenKhoaHoc}", course.MoTa ?? "Khóa học tri thức DONET Academy", owned);
        }

        if (orderType == CheckoutOrderTypes.Premium)
        {
            if (!itemId.HasValue || itemId <= 0)
                return (false, "Thiếu mã gói Premium cần thanh toán.", 0, "", "", false);

            var pkg = await _db.GoiPremiums.AsNoTracking().FirstOrDefaultAsync(p => p.MaGoiPremium == itemId.Value, ct);
            if (pkg == null || pkg.GiaThang <= 0)
                return (false, "Không tìm thấy gói Premium hợp lệ.", 0, "", "", false);

            var student = await _db.HoSoHocSinhs.AsNoTracking().FirstOrDefaultAsync(h => h.MaHoSoHocSinh == maHoSoHocSinh, ct);
            bool activeSame = student != null && student.MaGoiPremium == pkg.MaGoiPremium && student.NgayHetHanPremium > DateTime.UtcNow;

            return (true, string.Empty, pkg.GiaThang, $"Gói Premium: {pkg.TenGoi} ({pkg.SoNgay} ngày)", pkg.MoTa ?? "Mở khóa quyền lợi học tập DONET Premium", activeSame);
        }

        return (false, "Loại đơn thanh toán không hợp lệ.", 0, "", "", false);
    }

    private async Task<string> ResolveOrderTitleAsync(string orderType, int? itemId, decimal amount, CancellationToken ct)
    {
        if (orderType == CheckoutOrderTypes.Course && itemId.HasValue)
        {
            var name = await _db.KhoaHocTriThucs.AsNoTracking().Where(k => k.MaKhoaHoc == itemId.Value).Select(k => k.TenKhoaHoc).FirstOrDefaultAsync(ct);
            return name != null ? $"Khóa học: {name}" : $"Khóa học #{itemId.Value}";
        }
        if (orderType == CheckoutOrderTypes.Premium && itemId.HasValue)
        {
            var name = await _db.GoiPremiums.AsNoTracking().Where(p => p.MaGoiPremium == itemId.Value).Select(p => p.TenGoi).FirstOrDefaultAsync(ct);
            return name != null ? $"Gói Premium: {name}" : $"Gói Premium #{itemId.Value}";
        }
        return $"Nạp tiền vào ví DONET ({amount:N0} đ)";
    }

    private static bool IsConcurrencyOrDeadlock(Exception ex)
    {
        if (ex is DbUpdateConcurrencyException) return true;
        var baseEx = ex.GetBaseException();
        // 1205/40001/40P01: deadlock, xung đột serializable. 2601/2627/23505: trùng unique index — vd. học sinh vừa mua
        // cùng khóa bằng ví (TV2) ở tab khác → báo tải lại thay vì lỗi 500.
        return baseEx is Microsoft.Data.SqlClient.SqlException { Number: 1205 or 2601 or 2627 }
            or Npgsql.PostgresException { SqlState: "40001" or "40P01" or "23505" };
    }

    public async Task<CheckoutSummaryDto?> GetCheckoutSummaryAsync(
        int maNguoiDung,
        int maHoSoHocSinh,
        string orderType,
        int? itemId,
        decimal? topupAmount,
        CancellationToken ct = default)
    {
        if (!CheckoutOrderTypes.IsValid(orderType)) return null;
        var resolved = await ResolveServerOrderAsync(maHoSoHocSinh, orderType, itemId, topupAmount, ct);
        if (!resolved.Ok) return null;

        var wallet = await EnsureWalletAsync(maNguoiDung, ct);
        return new CheckoutSummaryDto(
            orderType,
            itemId,
            resolved.Title,
            resolved.Description,
            resolved.Amount,
            wallet?.SoDuKhaDung ?? 0,
            IsSandboxEnabled(),
            IsSandboxKeyConfigured(),
            resolved.AlreadyOwned);
    }

    public async Task<CheckoutSessionDto> CreateCheckoutAsync(
        int maNguoiDung,
        int maHoSoHocSinh,
        CreateCheckoutRequest request,
        CancellationToken ct = default)
    {
        if (!CheckoutOrderTypes.IsValid(request.OrderType))
            return FailedSession("Loại đơn hàng không hợp lệ.", request);

        if (!PaymentMethods.IsValid(request.PaymentMethod))
            return FailedSession("Phương thức thanh toán không hợp lệ.", request);

        if (request.OrderType == CheckoutOrderTypes.Topup && request.PaymentMethod == PaymentMethods.InternalWallet)
            return FailedSession("Không thể dùng Ví nội bộ để nạp tiền vào chính Ví nội bộ.", request);

        if (request.PaymentMethod == PaymentMethods.CardIntl && !ValidateCard(request, out var cardError))
            return FailedSession(cardError, request);

        if (PaymentMethods.IsExternal(request.PaymentMethod) && !IsSandboxEnabled())
            return FailedSession("Cổng thanh toán Sandbox đang tắt (Tv5:EnableSandboxPayment=false).", request);

        var resolved = await ResolveServerOrderAsync(maHoSoHocSinh, request.OrderType, request.ItemId, request.TopupAmount, ct);
        if (!resolved.Ok)
            return FailedSession(resolved.Error, request);

        var wallet = await EnsureWalletAsync(maNguoiDung, ct);
        if (wallet == null)
            return FailedSession("Không tìm thấy ví người dùng.", request);

        // Kiểm tra idempotency trước khi kiểm tra AlreadyOwned để retry cùng RequestId trả về thành công
        if (request.PaymentMethod == PaymentMethods.InternalWallet && request.RequestId != Guid.Empty)
        {
            var reqTagPre = $"[Req:{request.RequestId:N}]";
            var existingPre = await _db.GiaoDichVis.AsNoTracking()
                .FirstOrDefaultAsync(g => g.MaViTien == wallet.MaViTien && g.MoTa != null && g.MoTa.Contains(reqTagPre), ct);
            if (existingPre != null)
            {
                return new CheckoutSessionDto(
                    true,
                    "Giao dịch Ví nội bộ đã được xử lý trước đó (Idempotent).",
                    true,
                    false,
                    $"WALLET-{existingPre.MaGiaoDichVi}",
                    request.OrderType,
                    request.ItemId,
                    resolved.Title,
                    PaymentMethods.InternalWallet,
                    PaymentMethods.DisplayName(PaymentMethods.InternalWallet),
                    resolved.Amount,
                    TrangThaiGiaoDich.ThanhCong.ToString(),
                    wallet.SoDuKhaDung,
                    null,
                    null,
                    existingPre.NgayTao);
            }
        }

        if (request.OrderType == CheckoutOrderTypes.Course && resolved.AlreadyOwned)
            return FailedSession("Bạn đã sở hữu khóa học này rồi.", request);

        if (request.PaymentMethod != PaymentMethods.InternalWallet)
        {
            var code = $"PAY{Guid.NewGuid():N}"[..27];
            var gdtt = new GiaoDichThanhToan
            {
                MaViTien = wallet.MaViTien,
                MaGiaoDichNgoai = code,
                PhuongThuc = EncodeMethod(request.PaymentMethod, request.OrderType, request.ItemId),
                SoTien = resolved.Amount,
                NgayTao = DateTime.UtcNow,
                TrangThai = TrangThaiGiaoDich.DangXuLy
            };
            _db.GiaoDichThanhToans.Add(gdtt);
            await _db.SaveChangesAsync(ct);

            var qrContent = request.PaymentMethod is PaymentMethods.VnpayQr or PaymentMethods.VnpayAtm or PaymentMethods.MoMo
                ? $"DONET|{request.PaymentMethod}|{code}|{resolved.Amount:0}|{resolved.Title}"
                : null;

            return new CheckoutSessionDto(
                true,
                "Đã tạo phiên thanh toán Demo/Sandbox. Vui lòng xác nhận kết quả.",
                false,
                false,
                code,
                request.OrderType,
                request.ItemId,
                resolved.Title,
                request.PaymentMethod,
                PaymentMethods.DisplayName(request.PaymentMethod),
                resolved.Amount,
                TrangThaiGiaoDich.DangXuLy.ToString(),
                wallet.SoDuKhaDung,
                MaskCard(request.CardNumber),
                qrContent,
                gdtt.NgayTao);
        }

        // Thanh toán ngay bằng Ví nội bộ (ViTien) trong Transaction + Concurrency Lock
        var reqId = request.RequestId == Guid.Empty ? Guid.NewGuid() : request.RequestId;
        var reqTag = $"[Req:{reqId:N}]";
        var gate = GetLock(wallet.MaViTien);
        await gate.WaitAsync(ct);
        try
        {
            bool relational = _db.Database.IsRelational();
            await using var tx = relational ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
            try
            {
                var existingLedger = await _db.GiaoDichVis
                    .FirstOrDefaultAsync(g => g.MaViTien == wallet.MaViTien && g.MoTa != null && g.MoTa.Contains(reqTag), ct);
                if (existingLedger != null)
                {
                    await _db.Entry(wallet).ReloadAsync(ct);
                    return new CheckoutSessionDto(
                        true,
                        "Giao dịch Ví nội bộ đã được xử lý trước đó (Idempotent).",
                        true,
                        false,
                        $"WALLET-{existingLedger.MaGiaoDichVi}",
                        request.OrderType,
                        request.ItemId,
                        resolved.Title,
                        PaymentMethods.InternalWallet,
                        PaymentMethods.DisplayName(PaymentMethods.InternalWallet),
                        resolved.Amount,
                        TrangThaiGiaoDich.ThanhCong.ToString(),
                        wallet.SoDuKhaDung,
                        null,
                        null,
                        existingLedger.NgayTao);
                }

                await _db.Entry(wallet).ReloadAsync(ct);
                if (wallet.SoDuKhaDung < resolved.Amount)
                {
                    if (tx != null) await tx.RollbackAsync(ct);
                    return FailedSession($"Số dư ví không đủ (hiện có {wallet.SoDuKhaDung:N0} đ, cần {resolved.Amount:N0} đ).", request);
                }

                var before = wallet.SoDuKhaDung;
                wallet.SoDuKhaDung = before - resolved.Amount;
                wallet.NgayCapNhat = DateTime.UtcNow;
                if (!relational) wallet.RowVersion = Guid.NewGuid().ToByteArray().Take(8).ToArray();

                var ledgerType = request.OrderType == CheckoutOrderTypes.Premium
                    ? LoaiGiaoDichVi.ThanhToanPremium
                    : LoaiGiaoDichVi.ThanhToanKhoaHoc;

                var ledger = new GiaoDichVi
                {
                    MaViTien = wallet.MaViTien,
                    SoTien = -resolved.Amount,
                    SoDuTruoc = before,
                    SoDuSau = wallet.SoDuKhaDung,
                    LoaiGiaoDich = ledgerType,
                    MoTa = $"Thanh toán {resolved.Title} qua Ví nội bộ {reqTag}",
                    NgayTao = DateTime.UtcNow,
                    TrangThai = TrangThaiGiaoDich.ThanhCong
                };
                _db.GiaoDichVis.Add(ledger);

                var fulfillError = await FulfillOrderAsync(maHoSoHocSinh, request.OrderType, request.ItemId, resolved.Amount, request.ReplaceExistingPremium, relational, ct);
                if (fulfillError != null)
                {
                    if (tx != null) await tx.RollbackAsync(ct);
                    return FailedSession(fulfillError, request);
                }

                var code = $"WAL{Guid.NewGuid():N}"[..27];
                _db.GiaoDichThanhToans.Add(new GiaoDichThanhToan
                {
                    MaViTien = wallet.MaViTien,
                    MaGiaoDichNgoai = code,
                    PhuongThuc = EncodeMethod(PaymentMethods.InternalWallet, request.OrderType, request.ItemId),
                    SoTien = resolved.Amount,
                    NgayTao = DateTime.UtcNow,
                    TrangThai = TrangThaiGiaoDich.ThanhCong
                });

                await _db.SaveChangesAsync(ct);
                if (tx != null) await tx.CommitAsync(ct);
                if (request.OrderType == CheckoutOrderTypes.Course)
                    await NotifyCourseEnrolledAsync(maHoSoHocSinh, request.ItemId, resolved.Amount, PaymentMethods.DisplayName(PaymentMethods.InternalWallet));

                return new CheckoutSessionDto(
                    true,
                    $"Thanh toán thành công {resolved.Amount:N0} đ bằng Ví nội bộ!",
                    true,
                    false,
                    code,
                    request.OrderType,
                    request.ItemId,
                    resolved.Title,
                    PaymentMethods.InternalWallet,
                    PaymentMethods.DisplayName(PaymentMethods.InternalWallet),
                    resolved.Amount,
                    TrangThaiGiaoDich.ThanhCong.ToString(),
                    wallet.SoDuKhaDung,
                    null,
                    null,
                    DateTime.UtcNow);
            }
            catch (Exception ex) when (IsConcurrencyOrDeadlock(ex))
            {
                if (tx != null) await tx.RollbackAsync(ct);
                return new CheckoutSessionDto(
                    false,
                    "Phát hiện giao dịch đồng thời trên ví. Vui lòng thử lại.",
                    false,
                    true,
                    string.Empty,
                    request.OrderType,
                    request.ItemId,
                    resolved.Title,
                    request.PaymentMethod,
                    PaymentMethods.DisplayName(request.PaymentMethod),
                    resolved.Amount,
                    "Conflict",
                    wallet.SoDuKhaDung,
                    null,
                    null,
                    DateTime.UtcNow);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<CheckoutSessionDto?> GetSessionAsync(int maNguoiDung, string transactionCode, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(transactionCode)) return null;

        var gdtt = await _db.GiaoDichThanhToans
            .Include(g => g.ViTien)
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.MaGiaoDichNgoai == transactionCode && g.ViTien != null && g.ViTien.MaNguoiDung == maNguoiDung, ct);

        if (gdtt == null) return null;

        var (method, orderType, itemId) = DecodeMethod(gdtt.PhuongThuc);
        var title = await ResolveOrderTitleAsync(orderType, itemId, gdtt.SoTien, ct);
        var qrContent = method is PaymentMethods.VnpayQr or PaymentMethods.VnpayAtm or PaymentMethods.MoMo
            ? $"DONET|{method}|{gdtt.MaGiaoDichNgoai}|{gdtt.SoTien:0}|{title}"
            : null;

        return new CheckoutSessionDto(
            gdtt.TrangThai == TrangThaiGiaoDich.ThanhCong,
            gdtt.TrangThai switch
            {
                TrangThaiGiaoDich.ThanhCong => "Giao dịch đã hoàn tất.",
                TrangThaiGiaoDich.ThatBai => "Giao dịch đã thất bại (mô phỏng).",
                _ => "Đang chờ xác nhận thanh toán Demo/Sandbox."
            },
            gdtt.TrangThai == TrangThaiGiaoDich.ThanhCong,
            false,
            gdtt.MaGiaoDichNgoai,
            orderType,
            itemId,
            title,
            method,
            PaymentMethods.DisplayName(method),
            gdtt.SoTien,
            gdtt.TrangThai.ToString(),
            gdtt.ViTien?.SoDuKhaDung ?? 0,
            method == PaymentMethods.CardIntl ? "**** **** **** 4242" : null,
            qrContent,
            gdtt.NgayTao);
    }

    public async Task<CheckoutResultDto> ConfirmDemoAsync(
        int maNguoiDung,
        int maHoSoHocSinh,
        ConfirmCheckoutDemoRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.TransactionCode))
            return FailedResult("Thiếu mã giao dịch tham chiếu.", request.TransactionCode);

        var gdtt = await _db.GiaoDichThanhToans
            .Include(g => g.ViTien)
            .FirstOrDefaultAsync(g => g.MaGiaoDichNgoai == request.TransactionCode && g.ViTien != null && g.ViTien.MaNguoiDung == maNguoiDung, ct);

        if (gdtt == null)
            return FailedResult("Không tìm thấy giao dịch thanh toán của bạn.", request.TransactionCode);

        var (method, orderType, itemId) = DecodeMethod(gdtt.PhuongThuc);
        var title = await ResolveOrderTitleAsync(orderType, itemId, gdtt.SoTien, ct);

        if (!IsSandboxEnabled())
            return new CheckoutResultDto(false, false, false, "Cổng thanh toán Sandbox đang tắt.", gdtt.MaGiaoDichNgoai, orderType, itemId, title, method, PaymentMethods.DisplayName(method), gdtt.SoTien, gdtt.TrangThai.ToString(), gdtt.ViTien?.SoDuKhaDung ?? 0, null);

        var gate = GetLock(gdtt.MaViTien);
        await gate.WaitAsync(ct);
        try
        {
            bool relational = _db.Database.IsRelational();
            await using var tx = relational ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
            try
            {
                await _db.Entry(gdtt).ReloadAsync(ct);
                var wallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaViTien == gdtt.MaViTien, ct);
                if (wallet == null)
                    return FailedResult("Không tìm thấy ví tiền.", gdtt.MaGiaoDichNgoai);
                await _db.Entry(wallet).ReloadAsync(ct);

                var keyTag = $"[Key:{gdtt.MaGiaoDichNgoai}]";

                // Idempotency: Đã hoàn tất trước đó -> không cộng/trừ hay kích hoạt lần 2
                var existingLedger = await _db.GiaoDichVis
                    .FirstOrDefaultAsync(g => g.MaViTien == wallet.MaViTien && g.MoTa != null && g.MoTa.Contains(keyTag), ct);

                if (gdtt.TrangThai == TrangThaiGiaoDich.ThanhCong || existingLedger != null)
                {
                    if (tx != null) await tx.CommitAsync(ct);
                    return new CheckoutResultDto(
                        true,
                        false,
                        true,
                        "Giao dịch đã được xác nhận trước đó (Idempotent — không xử lý trùng).",
                        gdtt.MaGiaoDichNgoai,
                        orderType,
                        itemId,
                        title,
                        method,
                        PaymentMethods.DisplayName(method),
                        gdtt.SoTien,
                        TrangThaiGiaoDich.ThanhCong.ToString(),
                        wallet.SoDuKhaDung,
                        existingLedger?.MaGiaoDichVi);
                }

                // Giao dịch đã thất bại/đã hủy là trạng thái cuối: không cho xác nhận lại thành công (trước đây gửi lại cùng mã
                // với SimulateSuccess=true vẫn cộng tiền / ghi danh). Muốn thanh toán tiếp thì tạo phiên mới.
                if (gdtt.TrangThai == TrangThaiGiaoDich.ThatBai)
                {
                    if (tx != null) await tx.CommitAsync(ct);
                    return new CheckoutResultDto(false, false, false,
                        "Giao dịch này đã thất bại hoặc đã bị hủy, không thể xác nhận lại. Vui lòng tạo giao dịch mới.",
                        gdtt.MaGiaoDichNgoai, orderType, itemId, title, method, PaymentMethods.DisplayName(method), gdtt.SoTien,
                        TrangThaiGiaoDich.ThatBai.ToString(), wallet.SoDuKhaDung, null);
                }

                if (!request.SimulateSuccess)
                {
                    gdtt.TrangThai = TrangThaiGiaoDich.ThatBai;
                    await _db.SaveChangesAsync(ct);
                    if (tx != null) await tx.CommitAsync(ct);

                    var reason = string.IsNullOrWhiteSpace(request.FailureReason)
                        ? "Thanh toán thất bại (mô phỏng từ cổng Sandbox)."
                        : request.FailureReason.Trim();

                    return new CheckoutResultDto(
                        false,
                        false,
                        false,
                        reason,
                        gdtt.MaGiaoDichNgoai,
                        orderType,
                        itemId,
                        title,
                        method,
                        PaymentMethods.DisplayName(method),
                        gdtt.SoTien,
                        TrangThaiGiaoDich.ThatBai.ToString(),
                        wallet.SoDuKhaDung,
                        null);
                }

                gdtt.TrangThai = TrangThaiGiaoDich.ThanhCong;
                var before = wallet.SoDuKhaDung;
                decimal ledgerAmount;
                LoaiGiaoDichVi ledgerType;

                if (orderType == CheckoutOrderTypes.Topup)
                {
                    wallet.SoDuKhaDung = before + gdtt.SoTien;
                    wallet.NgayCapNhat = DateTime.UtcNow;
                    if (!relational) wallet.RowVersion = Guid.NewGuid().ToByteArray().Take(8).ToArray();
                    ledgerAmount = gdtt.SoTien;
                    ledgerType = LoaiGiaoDichVi.NapTien;
                }
                else
                {
                    // Thanh toán trực tiếp qua cổng ngoài cho Khóa học / Premium (không trừ ví nội bộ)
                    var fulfillError = await FulfillOrderAsync(maHoSoHocSinh, orderType, itemId, gdtt.SoTien, true, relational, ct);
                    if (fulfillError != null)
                    {
                        // Không giao được hàng (đã sở hữu khóa, khóa vừa ngừng mở bán...) → hủy giao dịch thay vì để treo
                        // "Đang xử lý" mãi; FulfillOrderAsync báo lỗi trước khi thay đổi dữ liệu nên chỉ cần đổi trạng thái.
                        gdtt.TrangThai = TrangThaiGiaoDich.ThatBai;
                        await _db.SaveChangesAsync(ct);
                        if (tx != null) await tx.CommitAsync(ct);
                        return new CheckoutResultDto(false, false, false, fulfillError + " Giao dịch đã được hủy, không ghi nhận thanh toán.",
                            gdtt.MaGiaoDichNgoai, orderType, itemId, title, method, PaymentMethods.DisplayName(method), gdtt.SoTien,
                            TrangThaiGiaoDich.ThatBai.ToString(), wallet.SoDuKhaDung, null);
                    }
                    ledgerAmount = -gdtt.SoTien;
                    ledgerType = orderType == CheckoutOrderTypes.Premium
                        ? LoaiGiaoDichVi.ThanhToanPremium
                        : LoaiGiaoDichVi.ThanhToanKhoaHoc;
                }

                var ledger = new GiaoDichVi
                {
                    MaViTien = wallet.MaViTien,
                    SoTien = ledgerAmount,
                    SoDuTruoc = before,
                    SoDuSau = wallet.SoDuKhaDung,
                    LoaiGiaoDich = ledgerType,
                    // Mua khóa/Premium qua cổng ngoài không trừ ví: ghi rõ để lịch sử ví không hiểu nhầm là bị trừ số dư
                    // (vẫn giữ loại ThanhToanKhoaHoc/ThanhToanPremium và số tiền âm để báo cáo doanh thu TV5 tính đúng).
                    MoTa = orderType == CheckoutOrderTypes.Topup
                        ? $"Thanh toán {title} qua {PaymentMethods.DisplayName(method)} {keyTag}"
                        : $"Thanh toán {title} trực tiếp qua {PaymentMethods.DisplayName(method)} (không trừ số dư ví) {keyTag}",
                    NgayTao = DateTime.UtcNow,
                    TrangThai = TrangThaiGiaoDich.ThanhCong
                };
                _db.GiaoDichVis.Add(ledger);

                await _db.SaveChangesAsync(ct);
                if (tx != null) await tx.CommitAsync(ct);
                if (orderType == CheckoutOrderTypes.Course)
                    await NotifyCourseEnrolledAsync(maHoSoHocSinh, itemId, gdtt.SoTien, PaymentMethods.DisplayName(method));

                return new CheckoutResultDto(
                    true,
                    false,
                    false,
                    $"Xác nhận thanh toán thành công {gdtt.SoTien:N0} đ qua {PaymentMethods.DisplayName(method)}!",
                    gdtt.MaGiaoDichNgoai,
                    orderType,
                    itemId,
                    title,
                    method,
                    PaymentMethods.DisplayName(method),
                    gdtt.SoTien,
                    TrangThaiGiaoDich.ThanhCong.ToString(),
                    wallet.SoDuKhaDung,
                    ledger.MaGiaoDichVi);
            }
            catch (Exception ex) when (IsConcurrencyOrDeadlock(ex))
            {
                if (tx != null) await tx.RollbackAsync(ct);
                return new CheckoutResultDto(
                    false,
                    true,
                    false,
                    "Xung đột giao dịch đồng thời (409 Conflict). Vui lòng tải lại trang.",
                    gdtt.MaGiaoDichNgoai,
                    orderType,
                    itemId,
                    title,
                    method,
                    PaymentMethods.DisplayName(method),
                    gdtt.SoTien,
                    "Conflict",
                    gdtt.ViTien?.SoDuKhaDung ?? 0,
                    null);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<string?> FulfillOrderAsync(
        int maHoSoHocSinh,
        string orderType,
        int? itemId,
        decimal paidAmount,
        bool replaceExistingPremium,
        bool relational,
        CancellationToken ct)
    {
        if (orderType == CheckoutOrderTypes.Course && itemId.HasValue)
        {
            bool existed = await _db.DangKyKhoaHocs
                .AnyAsync(d => d.MaHoSoHocSinh == maHoSoHocSinh && d.MaKhoaHoc == itemId.Value, ct);
            if (existed) return "Bạn đã đăng ký khóa học này rồi.";
            // Kiểm tra lại lúc giao hàng: phiên thanh toán có thể được xác nhận sau khi Admin ngừng phát hành / ẩn môn / xóa bài.
            if (await FindCourseOnSaleAsync(itemId.Value, ct) == null)
                return "Khóa học vừa ngừng mở bán hoặc chưa có bài học.";

            _db.DangKyKhoaHocs.Add(new DangKyKhoaHoc
            {
                MaHoSoHocSinh = maHoSoHocSinh,
                MaKhoaHoc = itemId.Value,
                SoTienThanhToan = paidAmount,
                NgayDangKy = DateTime.UtcNow,
                TrangThai = true
            });
            return null;
        }

        if (orderType == CheckoutOrderTypes.Premium && itemId.HasValue)
        {
            var pkg = await _db.GoiPremiums.FindAsync([itemId.Value], ct);
            var student = await _db.HoSoHocSinhs.FindAsync([maHoSoHocSinh], ct);
            if (pkg == null || student == null) return "Không tìm thấy gói Premium hoặc hồ sơ học sinh.";

            var now = DateTime.UtcNow;
            bool active = student.MaGoiPremium.HasValue && student.NgayHetHanPremium > now;
            bool switching = active && student.MaGoiPremium != pkg.MaGoiPremium;
            if (switching && !replaceExistingPremium)
                return "Bạn đang có gói Premium khác còn hạn. Vui lòng xác nhận thay thế gói.";

            var start = active && !switching ? student.NgayHetHanPremium!.Value : now;
            student.MaGoiPremium = pkg.MaGoiPremium;
            student.NgayHetHanPremium = start.AddDays(pkg.SoNgay);
            if (!relational) student.RowVersion = Guid.NewGuid().ToByteArray().Take(8).ToArray();
            return null;
        }

        return null;
    }

    private static CheckoutSessionDto FailedSession(string message, CreateCheckoutRequest req) =>
        new(false, message, false, false, string.Empty, req.OrderType, req.ItemId, string.Empty,
            req.PaymentMethod, PaymentMethods.DisplayName(req.PaymentMethod), req.TopupAmount ?? 0,
            "Failed", 0, null, null, DateTime.UtcNow);

    private static CheckoutResultDto FailedResult(string message, string code) =>
        new(false, false, false, message, code, CheckoutOrderTypes.Topup, null, string.Empty,
            PaymentMethods.VnpayQr, PaymentMethods.DisplayName(PaymentMethods.VnpayQr), 0, "Failed", 0, null);
}
