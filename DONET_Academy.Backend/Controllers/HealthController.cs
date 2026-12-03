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
    public ActionResult<HealthStatusDto> Get()
    {
        var dbMode = db.Database.IsRelational() ? "SqlServer" : "InMemoryDemo";
        return Ok(new HealthStatusDto("Healthy", env.EnvironmentName, dbMode, DateTime.UtcNow));
    }
}
