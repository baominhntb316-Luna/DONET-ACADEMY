using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;

namespace DONET_Academy.Backend.Demo.Admin
{
    [Area("Admin"), Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin"), Route("api/demo/[area]/[controller]/[action]"), NonController]
    public class PayoutsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public PayoutsController(ApplicationDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var payouts = await _db.LenhRutTiens
                .Include(l => l.HoSoGiaoVien)
                    .ThenInclude(g => g!.NguoiDung)
                .Include(l => l.TaiKhoanNhanTien)
                .ToListAsync();

            return Ok(new { model = payouts, data = ViewData.ToDictionary(x => x.Key, x => x.Value) });
        }
    }

}
