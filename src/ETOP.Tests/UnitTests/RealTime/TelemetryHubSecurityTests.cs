using System.Security.Claims;
using ETOP.Application.RealTime.Interfaces;
using ETOP.RealTime.Hubs;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ETOP.Tests.UnitTests.RealTime;

public class TelemetryHubSecurityTests
{
    private readonly Mock<IDeviceAccessValidator> _accessValidatorMock;
    private readonly TelemetryHub _hub;

    public TelemetryHubSecurityTests()
    {
        _accessValidatorMock = new Mock<IDeviceAccessValidator>();
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<TelemetryHub>.Instance;
        _hub = new TelemetryHub(_accessValidatorMock.Object, logger);
    }

    private void SetupHubContext(Guid tenantId, Guid userId)
    {
        var claims = new List<Claim>
        {
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        var httpContext = new DefaultHttpContext { User = principal };
        var hubContext = new HubCallerContextMock(httpContext);
        _hub.Context = hubContext;
    }

    [Fact]
    public async Task SubscribeDevice_ShouldAddToGroup_WhenAccessValid()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();

        SetupHubContext(tenantId, userId);
        _accessValidatorMock.Setup(v => v.ValidateAccessAsync(tenantId, deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var groupsMock = new Mock<IGroupManager>();
        _hub.Groups = groupsMock.Object;

        await _hub.SubscribeDevice(deviceId);

        groupsMock.Verify(g => g.AddToGroupAsync(
            It.IsAny<string>(),
            $"tenant-{tenantId}-device-{deviceId}",
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SubscribeDevice_ShouldThrow_WhenAccessDenied()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();

        SetupHubContext(tenantId, userId);
        _accessValidatorMock.Setup(v => v.ValidateAccessAsync(tenantId, deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = () => _hub.SubscribeDevice(deviceId);
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage($"*{deviceId}*{tenantId}*");
    }

    [Fact]
    public async Task SubscribeDevice_ShouldThrow_WhenNoTenantClaim()
    {
        var userId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext { User = principal };
        _hub.Context = new HubCallerContextMock(httpContext);

        var act = () => _hub.SubscribeDevice(deviceId);
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Missing tenant claim*");
    }

    [Fact]
    public async Task UnsubscribeDevice_ShouldRemoveFromGroup()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();

        SetupHubContext(tenantId, userId);

        var groupsMock = new Mock<IGroupManager>();
        _hub.Groups = groupsMock.Object;

        await _hub.UnsubscribeDevice(deviceId);

        groupsMock.Verify(g => g.RemoveFromGroupAsync(
            It.IsAny<string>(),
            $"tenant-{tenantId}-device-{deviceId}",
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}

internal class HubCallerContextMock : HubCallerContext
{
    private readonly HttpContext _httpContext;

    public HubCallerContextMock(HttpContext httpContext)
    {
        _httpContext = httpContext;
    }

    public override ClaimsPrincipal User => _httpContext.User;
    public override string ConnectionId => Guid.NewGuid().ToString();
    public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
    public override IFeatureCollection Features { get; } = new FeatureCollection();
    public override CancellationToken ConnectionAborted => CancellationToken.None;
    public override string? UserIdentifier => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public override void Abort()
    {
    }
}
