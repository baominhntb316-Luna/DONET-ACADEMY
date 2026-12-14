using DONET_Academy.Backend.Controllers;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

static void Assert(bool cond, string msg)
{
    if (!cond) throw new InvalidOperationException("ASSERT FAILED: " + msg);
    Console.WriteLine("[PASS] " + msg);
}

var dbName = "tv5-checkout-" + Guid.NewGuid();
var options = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseInMemoryDatabase(dbName)
    .Options;

var config = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Tv5:EnableSandboxPayment"] = "true"
    })
    .Build();

await using var db = new ApplicationDbContext(options);

// Seed minimal test entities
var nd = new NguoiDung { MaNguoiDung = 10, HoTen = "Học sinh Test Checkout" };
var hs = new HoSoHocSinh { MaHoSoHocSinh = 10, MaNguoiDung = 10 };
var vi = new ViTien { MaViTien = 10, MaNguoiDung = 10, SoDuKhaDung = 200000 };
var mon = new MonHoc { MaMonHoc = 10, TenMonHoc = "Toán 12" };
var khoi = new KhoiLop { MaKhoiLop = 10, TenKhoi = "Lớp 12" };
var kh1 = new KhoaHocTriThuc { MaKhoaHoc = 10, TenKhoaHoc = "Luyện thi ĐH Toán", MaMonHoc = 10, MaKhoiLop = 10, GiaTien = 150000, DaPhatHanh = true };
var kh2 = new KhoaHocTriThuc { MaKhoaHoc = 11, TenKhoaHoc = "Khóa Vật Lý 12", MaMonHoc = 10, MaKhoiLop = 10, GiaTien = 120000, DaPhatHanh = true };
var khExpensive = new KhoaHocTriThuc { MaKhoaHoc = 12, TenKhoaHoc = "Khóa VIP 10M", MaMonHoc = 10, MaKhoiLop = 10, GiaTien = 10000000, DaPhatHanh = true };
var pkg = new GoiPremium { MaGoiPremium = 10, TenGoi = "Premium 30 Ngày", GiaThang = 99000, SoNgay = 30 };

db.NguoiDungs.Add(nd);
db.HoSoHocSinhs.Add(hs);
db.ViTiens.Add(vi);
db.MonHocs.Add(mon);
db.KhoiLops.Add(khoi);
// Khóa chỉ mở bán khi có ít nhất 1 bài học (cùng luật với TV2) → mỗi khóa mẫu có 1 chương, 1 bài.
foreach (var k in new[] { kh1, kh2, khExpensive })
    k.ChuongHocs.Add(new ChuongHoc { TenChuong = "Chương 1", ThuTu = 1, BaiHocs = { new BaiHoc { TieuDe = "Bài 1", ThuTu = 1, ThoiLuongPhut = 10 } } });
db.KhoaHocTriThucs.AddRange(kh1, kh2, khExpensive);
db.GoiPremiums.Add(pkg);
await db.SaveChangesAsync();

var svc = new PaymentCheckoutService(db, config);

// 1. VNPAY QR Topup + Idempotency (gửi trùng xác nhận chỉ cộng 1 lần)
var sVnpayQr = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
{
    OrderType = CheckoutOrderTypes.Topup,
    TopupAmount = 300000,
    PaymentMethod = PaymentMethods.VnpayQr
});
Assert(sVnpayQr.Success && !sVnpayQr.IsImmediateCompleted, "VNPAY QR creates pending session");

var r1 = await svc.ConfirmDemoAsync(10, 10, new ConfirmCheckoutDemoRequest { TransactionCode = sVnpayQr.TransactionCode, SimulateSuccess = true });
Assert(r1.Success && !r1.IsIdempotentReplay && r1.NewWalletBalance == 500000, $"VNPAY QR confirm credits 300k -> {r1.NewWalletBalance:N0}");

var r1Replay = await svc.ConfirmDemoAsync(10, 10, new ConfirmCheckoutDemoRequest { TransactionCode = sVnpayQr.TransactionCode, SimulateSuccess = true });
Assert(r1Replay.Success && r1Replay.IsIdempotentReplay && r1Replay.NewWalletBalance == 500000, $"VNPAY QR replay is idempotent -> stays {r1Replay.NewWalletBalance:N0}");

// 2. VNPAY ATM Course purchase
var sVnpayAtm = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
{
    OrderType = CheckoutOrderTypes.Course,
    ItemId = 10,
    PaymentMethod = PaymentMethods.VnpayAtm
});
Assert(sVnpayAtm.Success, "VNPAY ATM creates pending course session");
var r2 = await svc.ConfirmDemoAsync(10, 10, new ConfirmCheckoutDemoRequest { TransactionCode = sVnpayAtm.TransactionCode, SimulateSuccess = true });
Assert(r2.Success && await db.DangKyKhoaHocs.AnyAsync(d => d.MaHoSoHocSinh == 10 && d.MaKhoaHoc == 10), "VNPAY ATM confirm enrolls course #10");

// 3. International Card (Visa/Mastercard) Premium purchase
var sCard = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
{
    OrderType = CheckoutOrderTypes.Premium,
    ItemId = 10,
    PaymentMethod = PaymentMethods.CardIntl,
    CardNumber = "4242424242424242",
    CardExpiry = "12/28",
    CardCvv = "123"
});
Assert(sCard.Success && sCard.MaskedCard == "**** **** **** 4242", "Intl Card creates pending Premium session with masked card");
var r3 = await svc.ConfirmDemoAsync(10, 10, new ConfirmCheckoutDemoRequest { TransactionCode = sCard.TransactionCode, SimulateSuccess = true });
Assert(r3.Success && (await db.HoSoHocSinhs.FindAsync(10))!.MaGoiPremium == 10, "Intl Card confirm activates Premium #10");

// 4. MoMo Topup + Simulate Failure
var sMomoFail = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
{
    OrderType = CheckoutOrderTypes.Topup,
    TopupAmount = 100000,
    PaymentMethod = PaymentMethods.MoMo
});
var rMomoFail = await svc.ConfirmDemoAsync(10, 10, new ConfirmCheckoutDemoRequest { TransactionCode = sMomoFail.TransactionCode, SimulateSuccess = false });
Assert(!rMomoFail.Success && rMomoFail.Status == TrangThaiGiaoDich.ThatBai.ToString() && rMomoFail.NewWalletBalance == 500000, "MoMo simulated failure keeps balance unchanged");
var rMomoRetry = await svc.ConfirmDemoAsync(10, 10, new ConfirmCheckoutDemoRequest { TransactionCode = sMomoFail.TransactionCode, SimulateSuccess = true });
Assert(!rMomoRetry.Success && rMomoRetry.Status == TrangThaiGiaoDich.ThatBai.ToString() && rMomoRetry.NewWalletBalance == 500000, "Failed transaction cannot be re-confirmed as success");

// Thẻ hết hạn / sai số kiểm tra Luhn bị từ chối
foreach (var (so, han) in new[] { ("4242424242424242", "01/20"), ("4242424242424241", "12/28") })
{
    var bad = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
    { OrderType = CheckoutOrderTypes.Topup, TopupAmount = 100000, PaymentMethod = PaymentMethods.CardIntl, CardNumber = so, CardExpiry = han, CardCvv = "123" });
    Assert(!bad.Success, $"Card {so} {han} is rejected");
}

// MoMo Topup Success
var sMomoOk = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
{
    OrderType = CheckoutOrderTypes.Topup,
    TopupAmount = 100000,
    PaymentMethod = PaymentMethods.MoMo
});
var rMomoOk = await svc.ConfirmDemoAsync(10, 10, new ConfirmCheckoutDemoRequest { TransactionCode = sMomoOk.TransactionCode, SimulateSuccess = true });
Assert(rMomoOk.Success && rMomoOk.NewWalletBalance == 600000, $"MoMo topup credits 100k -> {rMomoOk.NewWalletBalance:N0}");

// 5. Internal Wallet (ViTien) + Overdraft Blocked + Idempotent RequestId
var over = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
{
    OrderType = CheckoutOrderTypes.Course,
    ItemId = 12, // 10,000,000 VND > 600,000 VND
    PaymentMethod = PaymentMethods.InternalWallet
});
Assert(!over.Success, "Internal Wallet overdraft (10M > 600k) is blocked");

var walletReqId = Guid.NewGuid();
var w1 = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
{
    OrderType = CheckoutOrderTypes.Course,
    ItemId = 11, // 120,000 VND
    PaymentMethod = PaymentMethods.InternalWallet,
    RequestId = walletReqId
});
Assert(w1.Success && w1.IsImmediateCompleted && w1.CurrentWalletBalance == 480000, $"Internal Wallet deducts 120k -> {w1.CurrentWalletBalance:N0}");

var w1Replay = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
{
    OrderType = CheckoutOrderTypes.Course,
    ItemId = 11,
    PaymentMethod = PaymentMethods.InternalWallet,
    RequestId = walletReqId
});
Assert(w1Replay.Success && w1Replay.CurrentWalletBalance == 480000, "Internal Wallet same RequestId is idempotent");

// 6. Concurrent Confirmation Race Condition (5 parallel tasks confirming same session)
var sConcurrent = await svc.CreateCheckoutAsync(10, 10, new CreateCheckoutRequest
{
    OrderType = CheckoutOrderTypes.Topup,
    TopupAmount = 200000,
    PaymentMethod = PaymentMethods.VnpayQr
});
var parallelTasks = Enumerable.Range(0, 5)
    .Select(_ => Task.Run(async () =>
    {
        await using var ctx = new ApplicationDbContext(options);
        var localSvc = new PaymentCheckoutService(ctx, config);
        return await localSvc.ConfirmDemoAsync(10, 10, new ConfirmCheckoutDemoRequest { TransactionCode = sConcurrent.TransactionCode, SimulateSuccess = true });
    }))
    .ToArray();

var parallelResults = await Task.WhenAll(parallelTasks);
Assert(parallelResults.All(x => x.Success) && parallelResults.Count(x => !x.IsIdempotentReplay) == 1,
    "Concurrent confirm across 5 parallel requests credits wallet exactly once");

var finalWallet = await db.ViTiens.AsNoTracking().FirstAsync(v => v.MaViTien == 10);
Assert(finalWallet.SoDuKhaDung == 680000, $"Final wallet balance after concurrent topup = {finalWallet.SoDuKhaDung:N0}");

// 7. Verify Controller returns 409 Conflict on IsConflict == true
var conflictCtrl = new PaymentCheckoutController(new ConflictStubCheckoutService(), new StubUser());
var conflictRes = await conflictCtrl.ConfirmDemo(new ConfirmCheckoutDemoRequest { TransactionCode = "TEST", SimulateSuccess = true });
Assert(conflictRes is ConflictObjectResult, "PaymentCheckoutController returns 409 Conflict when concurrency conflict occurs");

Console.WriteLine("\nALL TV5.PAYMENT.CHECKOUT TESTS PASSED!");

sealed class StubUser : ICurrentUserService
{
    public int GetCurrentUserId() => 10;
    public int GetCurrentStudentId() => 10;
    public int GetCurrentTeacherId() => 0;
}

sealed class ConflictStubCheckoutService : IPaymentCheckoutService
{
    public Task<CheckoutSummaryDto?> GetCheckoutSummaryAsync(int maNguoiDung, int maHoSoHocSinh, string orderType, int? itemId, decimal? topupAmount, CancellationToken ct = default)
        => Task.FromResult<CheckoutSummaryDto?>(null);
    public Task<CheckoutSessionDto> CreateCheckoutAsync(int maNguoiDung, int maHoSoHocSinh, CreateCheckoutRequest request, CancellationToken ct = default)
        => Task.FromResult(new CheckoutSessionDto(false, "Conflict", false, true, "", request.OrderType, request.ItemId, "", request.PaymentMethod, "", 0, "Conflict", 0, null, null, DateTime.UtcNow));
    public Task<CheckoutSessionDto?> GetSessionAsync(int maNguoiDung, string transactionCode, CancellationToken ct = default)
        => Task.FromResult<CheckoutSessionDto?>(null);
    public Task<CheckoutResultDto> ConfirmDemoAsync(int maNguoiDung, int maHoSoHocSinh, ConfirmCheckoutDemoRequest request, CancellationToken ct = default)
        => Task.FromResult(new CheckoutResultDto(false, true, false, "409 Conflict", request.TransactionCode, CheckoutOrderTypes.Topup, null, "", PaymentMethods.VnpayQr, "", 0, "Conflict", 0, null));
}
