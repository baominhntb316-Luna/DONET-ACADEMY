using DONET_Academy.Core.Entities;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

var options = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
await using var db = new ApplicationDbContext(options);
var activity = new ExamActivityService(db);
const int student = 1;
async Task Check(bool expected, string scenario)
{
    if (await activity.DangLamBaiThiAsync(student) != expected)
        throw new InvalidOperationException(scenario);
}

await Check(false, "No attempt");
var future = DateTime.UtcNow.AddMinutes(10);
var practice = new BaiLam { MaHoSoHocSinh = student, Paper = "{}", ExpiresUtc = future };
var assignment = new BaiLam { MaHoSoHocSinh = student, AssignmentId = 8, Paper = "{}", ExpiresUtc = future };
db.BaiLams.AddRange(practice, assignment);
await db.SaveChangesAsync();
await Check(true, "Open practice and assignment");
if (await activity.DangLamBaiThiAsync(2)) throw new InvalidOperationException("Student isolation");
practice.DaNop = true;
await db.SaveChangesAsync();
await Check(true, "Another attempt remains open");
assignment.ExpiresUtc = DateTime.UtcNow.AddSeconds(-1);
await db.SaveChangesAsync();
await Check(false, "Time elapsed before the background job marks the attempt");
assignment.ExpiresUtc = future;
assignment.Expired = true;
await db.SaveChangesAsync();
await Check(false, "Explicitly expired");
assignment.Expired = false;
assignment.ExpiresUtc = null;
await db.SaveChangesAsync();
await Check(false, "Untimed legacy attempt");
Console.WriteLine("PASS TV3 active timed exam status");
