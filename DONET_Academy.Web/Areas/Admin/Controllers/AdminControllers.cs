using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;

namespace DONET_Academy.Web.Areas.Admin.Controllers
{
    [Area("Admin"), Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    public class PayoutsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public PayoutsController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var payouts = await _db.LenhRutTiens
                .Include(l => l.HoSoGiaoVien)
                    .ThenInclude(g => g!.NguoiDung)
                .Include(l => l.TaiKhoanNhanTien)
                .ToListAsync();

            return View(payouts);
        }
    }

}
