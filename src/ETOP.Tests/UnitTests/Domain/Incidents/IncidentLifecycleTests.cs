using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain.Incidents;

public class IncidentLifecycleTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _deviceId = Guid.NewGuid();

    [Fact]
    public void Create_ShouldSetOpenStatus()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Description", "High", "RULE_1");

        incident.Status.Should().Be(IncidentStatus.Open);
        incident.TenantId.Should().Be(_tenantId);
        incident.DeviceId.Should().Be(_deviceId);
        incident.Title.Should().Be("Test");
        incident.Severity.Should().Be("High");
        incident.RuleId.Should().Be("RULE_1");
        incident.AcknowledgedAt.Should().BeNull();
        incident.ResolvedAt.Should().BeNull();
    }

    [Fact]
    public void Acknowledge_FromOpen_ShouldSucceed()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "High");

        incident.Acknowledge();

        incident.Status.Should().Be(IncidentStatus.Acknowledged);
        incident.AcknowledgedAt.Should().NotBeNull();
    }

    [Fact]
    public void Acknowledge_FromNonOpen_ShouldThrow()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "High");
        incident.Acknowledge();

        var act = () => incident.Acknowledge();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot acknowledge*");
    }

    [Fact]
    public void StartInvestigation_FromAcknowledged_ShouldSucceed()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "High");
        incident.Acknowledge();

        incident.StartInvestigation();

        incident.Status.Should().Be(IncidentStatus.Investigating);
    }

    [Fact]
    public void StartInvestigation_FromNonAcknowledged_ShouldThrow()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "High");

        var act = () => incident.StartInvestigation();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot start investigation*");
    }

    [Fact]
    public void Resolve_FromOpen_ShouldSucceed()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "High");

        incident.Resolve("Fixed");

        incident.Status.Should().Be(IncidentStatus.Resolved);
        incident.ResolvedAt.Should().NotBeNull();
        incident.Resolution.Should().Be("Fixed");
    }

    [Fact]
    public void Resolve_FromAcknowledged_ShouldSucceed()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "High");
        incident.Acknowledge();

        incident.Resolve();

        incident.Status.Should().Be(IncidentStatus.Resolved);
    }

    [Fact]
    public void Resolve_FromResolved_ShouldThrow()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "High");
        incident.Resolve();

        var act = () => incident.Resolve();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot resolve*");
    }

    [Fact]
    public void Close_FromResolved_ShouldSucceed()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "High");
        incident.Resolve();

        incident.Close();

        incident.Status.Should().Be(IncidentStatus.Closed);
    }

    [Fact]
    public void Close_FromNonResolved_ShouldThrow()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "High");

        var act = () => incident.Close();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot close*");
    }

    [Fact]
    public void FullLifecycle_Open_Acknowledge_Investigate_Resolve_Close()
    {
        var incident = new Incident(_tenantId, _deviceId, "Test", "Desc", "Critical");

        incident.Status.Should().Be(IncidentStatus.Open);

        incident.Acknowledge();
        incident.Status.Should().Be(IncidentStatus.Acknowledged);

        incident.StartInvestigation();
        incident.Status.Should().Be(IncidentStatus.Investigating);

        incident.Resolve("Root cause fixed");
        incident.Status.Should().Be(IncidentStatus.Resolved);

        incident.Close();
        incident.Status.Should().Be(IncidentStatus.Closed);
    }
}
