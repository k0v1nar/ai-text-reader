using AIBookReader.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;

namespace AIBookReader.Tests.Helpers;

internal sealed class HubMock
{
    public IHubContext<NotificationHub> Context { get; }
    public IClientsWrapper Clients { get; }

    public HubMock()
    {
        var clients = Substitute.For<IHubClients>();
        var adminProxy = Substitute.For<IClientProxy>();
        var chapterProxy = Substitute.For<IClientProxy>();
        var bookProxy = Substitute.For<IClientProxy>();

        clients.Group("admin:queue").Returns(adminProxy);
        clients.Group(Arg.Is<string>(s => s.StartsWith("chapter:"))).Returns(chapterProxy);
        clients.Group(Arg.Is<string>(s => s.StartsWith("book:"))).Returns(bookProxy);

        var hub = Substitute.For<IHubContext<NotificationHub>>();
        hub.Clients.Returns(clients);

        Context = hub;
        Clients = new IClientsWrapper(adminProxy, chapterProxy, bookProxy);
    }

    public sealed record IClientsWrapper(
        IClientProxy Admin,
        IClientProxy Chapter,
        IClientProxy Book);
}