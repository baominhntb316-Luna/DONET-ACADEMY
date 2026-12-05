using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Net.Http.Headers;
using System.Net.Http.Json;

var builder = WebApplication.CreateBuilder(args);
var backend = builder.Configuration["Backend:BaseUrl"] ?? "http://localhost:5129/";
if (!Uri.TryCreate(backend, UriKind.Absolute, out var endpoint) || (!builder.Environment.IsDevelopment() && endpoint.Scheme != "https"))
    throw new InvalidOperationException("Backend:BaseUrl phải là URL hợp lệ (HTTPS ở production).");
builder.Services.AddHttpClient("Backend", c => { c.BaseAddress = new Uri(backend.TrimEnd('/') + "/"); c.Timeout = TimeSpan.FromSeconds(20); });
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<BackendApiClient>();
builder.Services.AddScoped<Tv1ApiClient>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/Denied";
    o.Cookie.Name = "Donet.Frontend.Auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.SlidingExpiration = true;
    o.ExpireTimeSpan = TimeSpan.FromHours(3);
    o.Events.OnValidatePrincipal = async ctx =>
    {
        var token = ctx.Properties.GetTokenValue("access_token");
        if (string.IsNullOrEmpty(token)) { ctx.RejectPrincipal(); return; }
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var res = await ctx.HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient("Backend").SendAsync(req);
            if (!res.IsSuccessStatusCode) { ctx.RejectPrincipal(); return; }
            var me = await res.Content.ReadFromJsonAsync<CurrentUserDto>();
            if (me == null || ctx.Principal?.IsInRole(me.Role) != true) ctx.RejectPrincipal();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) { ctx.RejectPrincipal(); }
    };
    o.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.Redirect(ctx.Request.Path.StartsWithSegments("/Admin") ? "/Admin/Account/Login" : "/Account/Login");
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o => o.IdleTimeout = TimeSpan.FromHours(3));
var app = builder.Build();
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); app.UseHttpsRedirection(); }
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
// Chặn các màn hình còn gắn [LegacyDemoOnly] ở Production; khi từng thành viên hoàn tất API thật chỉ cần bỏ attribute trên Controller của mình.
app.Use(async (context, next) =>
{
    var legacyAttr = context.GetEndpoint()?.Metadata.GetMetadata<LegacyDemoOnlyAttribute>();
    if (legacyAttr != null)
    {
        if (context.User.Identity?.IsAuthenticated != true) { await context.ChallengeAsync(); return; }
        if (!context.User.IsInRole(legacyAttr.RequiredRole)) { await context.ForbidAsync(); return; }
        if (!app.Environment.IsDevelopment())
        {
            context.Response.StatusCode = 503;
            await context.Response.WriteAsync("Module này chưa chuyển sang Backend API thật.");
            return;
        }
    }
    await next();
});
app.MapAreaControllerRoute("admin_root", "Admin", "Admin", new { controller = "Account", action = "Login" });
app.MapControllerRoute("areas", "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
