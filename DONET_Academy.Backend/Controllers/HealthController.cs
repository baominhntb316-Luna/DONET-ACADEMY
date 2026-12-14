using DONET_Academy.Core.Contracts;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/health"), AllowAnonymous]
public sealed class HealthController(ApplicationDbContext db, IHostEnvironment env) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<HealthStatusDto>> Get(CancellationToken ct)
    {
        var dbMode = db.Database.IsNpgsql() ? "Postgres" : db.Database.IsSqlServer() ? "SqlServer" : "InMemoryDemo";
        if (!await db.Database.CanConnectAsync(ct)) return StatusCode(503, new HealthStatusDto("Unhealthy", env.EnvironmentName, dbMode, DateTime.UtcNow));
        return Ok(new HealthStatusDto("Healthy", env.EnvironmentName, dbMode, DateTime.UtcNow));
    }
}
