using DONET_Academy.Core.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR.Client;
using System.Threading.Channels;

namespace DONET_Academy.Web.Controllers;

// Frontend BFF proxy: token chỉ tồn tại phía server; trình duyệt nhận event không chứa dữ liệu nhạy cảm.
[Authorize, Route("Account/NotificationStream")]
public sealed class NotificationStreamController(IConfiguration config, ILogger<NotificationStreamController> logger) : Controller
{
    [HttpGet]
    public async Task Get()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token)) { Response.StatusCode=401; return; }
        var root = config["Backend:BaseUrl"] ?? "http://localhost:5129/";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromMinutes(2)); // reconnect thường xuyên để xác thực lại trạng thái tài khoản
        var ct=timeout.Token;
        var channel=Channel.CreateBounded<bool>(1);
        await using var connection=new HubConnectionBuilder().WithUrl(root.TrimEnd('/')+"/hubs/notifications",options=>{
            options.AccessTokenProvider=()=>Task.FromResult<string?>(token);
        }).Build();
        connection.On<NotificationDto>("NotificationReceived",_=>{channel.Writer.TryWrite(true);});
        connection.Closed += _=>{channel.Writer.TryComplete();return Task.CompletedTask;};
        try
        {
            await connection.StartAsync(ct);
            Response.ContentType="text/event-stream";
            Response.Headers.CacheControl="no-cache";
            Response.Headers["X-Accel-Buffering"]="no";
            await Response.WriteAsync("data: connected\n\n",ct);
            await Response.Body.FlushAsync(ct);
            await foreach(var _ in channel.Reader.ReadAllAsync(ct))
            {
                await Response.WriteAsync("data: refresh\n\n",ct);
                await Response.Body.FlushAsync(ct);
            }
        }
        catch(OperationCanceledException) when(ct.IsCancellationRequested) {}
        catch(Exception ex){logger.LogWarning(ex,"Notification stream disconnected."); if(!Response.HasStarted)Response.StatusCode=503;}
    }
}
