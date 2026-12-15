using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AIBookReader.Api.Hubs;

[Authorize]
public sealed class NotificationHub : Hub
{
    public Task JoinAdminQueue() =>
        Groups.AddToGroupAsync(Context.ConnectionId, "admin:queue");

    public Task JoinBook(Guid bookId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"book:{bookId}");

    public Task LeaveBook(Guid bookId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"book:{bookId}");

    public Task JoinChapter(Guid chapterId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"chapter:{chapterId}");

    public Task LeaveChapter(Guid chapterId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"chapter:{chapterId}");
}