using DONET_Academy.Backend.Extensions;
using DONET_Academy.Backend.Hubs;
using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var mode = builder.Configuration["DatabaseProvider:Mode"] ?? "SqlServer";
var demo = mode == "InMemoryDemo";
if (mode == "Auto")
{
    if (!builder.Environment.IsDevelopment()) throw new InvalidOperationException("Auto chỉ dùng Development.");
    try
    {
        var cs = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("DefaultConnection"))
        {
            InitialCatalog = "master",
            ConnectTimeout = 8
        };
        using var conn=new Microsoft.Data.SqlClient.SqlConnection(cs.ConnectionString);
        conn.Open(); demo=false;
    }
    catch (Microsoft.Data.SqlClient.SqlException ex) { Console.Error.WriteLine($"SQL Server unavailable ({ex.Number}); Development Auto uses InMemoryDemo."); demo=true; }
}
else if (mode is not ("SqlServer" or "Postgres" or "InMemoryDemo")) throw new InvalidOperationException("DatabaseProvider:Mode không hợp lệ.");
if (demo && !builder.Environment.IsDevelopment()) throw new InvalidOperationException("InMemoryDemo chỉ dùng Development.");
builder.Services.AddDbContext<ApplicationDbContext>(o =>
{
    if (demo) o.UseInMemoryDatabase("DONET_TV1");
    else if (mode == "Postgres") PostgresDatabase.Configure(o, builder.Configuration.GetConnectionString("DefaultConnection"));
    else o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Thiếu connection string."));
});
builder.Services.AddIdentityCore<ApplicationUser>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.SignIn.RequireConfirmedEmail = builder.Configuration.GetValue<bool>("Tv1:RequireConfirmedEmail");
    o.Password.RequiredLength = 8;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    o.Lockout.AllowedForNewUsers = true;
}).AddRoles<ApplicationRole>().AddEntityFrameworkStores<ApplicationDbContext>().AddSignInManager().AddDefaultTokenProviders();
builder.Services.AddAuthentication("Tv1Bearer").AddBearerToken("Tv1Bearer", o =>
{
    o.BearerTokenExpiration = TimeSpan.FromHours(3);
});
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddTv1Module();
builder.Services.AddTv2Module();
builder.Services.AddTv3Module();
builder.Services.AddTv4Module();
builder.Services.AddTv5Module();
builder.Services.AddSignalR();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);
builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddFixedWindowLimiter("auth", x => { x.PermitLimit = 30; x.Window = TimeSpan.FromMinutes(1); x.QueueLimit = 0; });
});
var app = builder.Build();
using (var scope = app.Services.CreateScope()) await Tv1Seed.InitializeAsync(scope.ServiceProvider, app.Configuration, app.Environment.IsDevelopment());

if (!demo)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("================================================================================");
    Console.WriteLine($" [DONET BACKEND API] Đã kết nối {(mode == "Postgres" ? "PostgreSQL" : "SQL Server")}.");
    Console.WriteLine(" [Cơ sở dữ liệu] EF Core / migrations.");
    Console.WriteLine("================================================================================");
    Console.ResetColor();
}
else
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("================================================================================");
    Console.WriteLine(" [DONET BACKEND API] CHẾ ĐỘ DEMO IN-MEMORY (RAM) ĐANG HOẠT ĐỘNG");
    Console.WriteLine(" [Thông báo] Không tìm thấy SQL Server (hoặc cấu hình InMemoryDemo).");
    Console.WriteLine("================================================================================");
    Console.ResetColor();
}
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) { app.UseHsts(); app.UseHttpsRedirection(); }
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
// Bearer tokens không được dùng sau khi tài khoản bị khóa/đổi mật khẩu.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var users = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var service = context.RequestServices.GetRequiredService<AccountService>();
        var user = await users.GetUserAsync(context.User);
        var stamp = context.User.FindFirst("AspNet.Identity.SecurityStamp")?.Value;
        var person = user == null ? null : await service.LoadPersonAsync(user);
        if (user == null || person?.TaiKhoan?.TrangThai != true || stamp == null || stamp != user.SecurityStamp ||
            context.User.FindFirst("donet:user")?.Value != person.MaNguoiDung.ToString())
        { context.Response.StatusCode = 401; return; }
    }
    await next();
});
app.UseAuthorization();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/demo"))
    {
        if (!app.Environment.IsDevelopment() || !demo || !app.Configuration.GetValue<bool>("Tv1:SeedDemo")) { context.Response.StatusCode = 503; return; }
        var name = context.User.Identity?.Name;
        if (!context.User.IsInRole("Admin") && name != "an.student@donet.academy" && name != "binh.teacher@donet.academy") { context.Response.StatusCode = 403; return; }
    }
    await next();
});
app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications", o => o.CloseOnAuthenticationExpiration = true).RequireAuthorization();
app.Run();
