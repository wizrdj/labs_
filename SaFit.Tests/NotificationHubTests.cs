using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaFit.API.Realtime;
using SaFit.Application.Interfaces;

namespace SaFit.Tests;

public sealed class NotificationHubTests
{
    private static NotificationHub CreateHub(Guid userId, string connectionId,
        out Mock<IGroupManager> groups)
    {
        groups = new Mock<IGroupManager>();
        groups.Setup(x => x.AddToGroupAsync(connectionId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        groups.Setup(x => x.RemoveFromGroupAsync(connectionId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }, "Test"));

        var context = new Mock<HubCallerContext>();
        context.SetupGet(x => x.ConnectionId).Returns(connectionId);
        context.SetupGet(x => x.User).Returns(principal);

        var hub = new NotificationHub(
            NullLogger<NotificationHub>.Instance,
            Mock.Of<IAppDbContext>());
        hub.Context = context.Object;
        hub.Groups = groups.Object;
        hub.Clients = Mock.Of<IHubCallerClients<INotificationClient>>();
        return hub;
    }

    [Fact]
    public async Task JoinGroup_adds_connection_and_exposes_own_group_members()
    {
        var userId = Guid.NewGuid();
        var hub = CreateHub(userId, Guid.NewGuid().ToString(), out var groups);
        var group = $"user_{userId}";

        await hub.JoinGroup(group);

        groups.Verify(x => x.AddToGroupAsync(hub.Context.ConnectionId, group,
            It.IsAny<CancellationToken>()), Times.Once);
        (await hub.GetGroupMembers(group)).Should().ContainSingle().Which.Should().Be(userId);
    }

    [Fact]
    public async Task JoinGroup_rejects_another_users_private_group()
    {
        var hub = CreateHub(Guid.NewGuid(), Guid.NewGuid().ToString(), out _);
        var foreignGroup = $"user_{Guid.NewGuid()}";

        var act = () => hub.JoinGroup(foreignGroup);

        await act.Should().ThrowAsync<HubException>();
    }

    [Fact]
    public async Task LeaveGroup_removes_connection_from_membership()
    {
        var userId = Guid.NewGuid();
        var hub = CreateHub(userId, Guid.NewGuid().ToString(), out var groups);
        var group = $"wardrobe_{userId}";
        await hub.JoinGroup(group);

        await hub.LeaveGroup(group);

        groups.Verify(x => x.RemoveFromGroupAsync(hub.Context.ConnectionId, group,
            It.IsAny<CancellationToken>()), Times.Once);
        (await hub.GetGroupMembers(group)).Should().BeEmpty();
    }

    [Fact]
    public async Task GetGroupMembers_rejects_inspection_of_foreign_group()
    {
        var hub = CreateHub(Guid.NewGuid(), Guid.NewGuid().ToString(), out _);

        var act = () => hub.GetGroupMembers($"user_{Guid.NewGuid()}");

        await act.Should().ThrowAsync<HubException>();
    }
}
