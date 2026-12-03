using System.Text.Json;
using System.Text.RegularExpressions;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Controllers;

[Authorize, Route("tv3/data")]
public sealed class Tv3DataController(BackendApiClient api) : Controller
{
    [HttpGet("{**path}")]
    public Task<IActionResult> Read(string path) => Relay(path,HttpMethod.Get,null);

    [HttpPost("{**path}"), ValidateAntiForgeryToken]
    public Task<IActionResult> Write(string path,[FromBody] JsonElement body, [FromQuery] bool update=false)
        => Relay(path,update ? HttpMethod.Put : HttpMethod.Post,body);

    private async Task<IActionResult> Relay(string path,HttpMethod method,object? body)
    {
        if(!Regex.IsMatch(path,@"\A[a-z0-9-]+(/[a-z0-9-]+)*\z")) return BadRequest();
        var result=await api.SendAsync<JsonElement>(method,"api/tv3/"+path,body);
        return result.Success ? Json(result.Value) : StatusCode((int)result.Status,new {message=result.Error});
    }
}
