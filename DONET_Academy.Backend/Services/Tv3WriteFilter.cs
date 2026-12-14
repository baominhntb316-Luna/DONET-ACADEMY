using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DONET_Academy.Backend.Services;

// Keep score, mission progress and reward changes in the same unit of work.
public sealed class Tv3WriteFilter(Tv3Transaction transaction, ICurrentUserService current,
    ILogger<Tv3WriteFilter> logger) : IAsyncActionFilter
{
    private static readonly object ReceivedAt = new();
    internal static DateTime ReceivedUtc(HttpContext context) => (DateTime)context.Items[ReceivedAt]!;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (HttpMethods.IsGet(context.HttpContext.Request.Method)) { await next(); return; }
        context.HttpContext.Items[ReceivedAt] = DateTime.UtcNow;
        var ct = context.HttpContext.RequestAborted;
        var user = context.HttpContext.User;
        var studentWrite = user.IsInRole("HocSinh") && !user.IsInRole("GiaoVien") && !user.IsInRole("Admin");
        try
        {
            await transaction.RunAsync(studentWrite ? current.GetCurrentStudentId() : null, async () =>
            {
                var finished = await next();
                return finished.Exception == null && finished.Result is OkObjectResult or OkResult;
            }, ct);
        }
        catch (Exception error) when (error is SqlException { Number: 51000 } or Npgsql.PostgresException { SqlState: "55P03" })
        {
            logger.LogWarning(error, "TV3 write lock unavailable for {Action}. Trace {TraceId}",
                context.ActionDescriptor.DisplayName, context.HttpContext.TraceIdentifier);
            context.Result = new ObjectResult("Hệ thống đang bận. Vui lòng thử lại.")
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
            return;
        }
    }
}

public sealed class Tv3Transaction(ApplicationDbContext db)
{
    private static readonly SemaphoreSlim DemoGate = new(1);
    public async Task RunAsync(int? student, Func<Task<bool>> write, CancellationToken ct)
    {
        if (!db.Database.IsRelational())
        {
            await DemoGate.WaitAsync(ct);
            try { await write(); } finally { DemoGate.Release(); }
            return;
        }
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout = '15s'", ct);
            if (student is int id)
            {
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock_shared(815722, 0)", ct);
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(815723, {id})", ct);
            }
            else
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(815722, 0)", ct);
        }
        else
        {
            await LockAsync("TV3:write", student.HasValue ? "Shared" : "Exclusive", ct);
            if (student.HasValue) await LockAsync($"TV3:student:{student}", "Exclusive", ct);
        }
        if (await write()) await transaction.CommitAsync(ct);
    }

    private Task<int> LockAsync(string resource, string mode, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode={mode},
                @LockOwner='Transaction', @LockTimeout=15000;
            IF @result < 0 THROW 51000, 'TV3 lock unavailable', 1;
            """, ct);
}
