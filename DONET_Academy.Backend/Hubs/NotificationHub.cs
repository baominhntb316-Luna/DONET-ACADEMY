using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using DONET_Academy.Backend.Services;

namespace DONET_Academy.Backend.Hubs;

[Authorize]
public sealed class NotificationHub(ICurrentUserService current) : Hub
{
    public static string UserGroup(int id) => $"user:{id}";
    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(current.GetCurrentUserId()));
        await base.OnConnectedAsync();
    }
}
