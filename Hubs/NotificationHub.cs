using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace TeamTasks.Api.Hubs;

[Authorize]
public class NotificationHub : Hub
{

}


