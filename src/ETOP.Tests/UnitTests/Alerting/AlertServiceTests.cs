using ETOP.Alerting.Services;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ETOP.Tests.UnitTests.Alerting;

public class AlertServiceTests : IDisposable
{
    private readonly TestIncidentDbContext _dbContext;
    private readonly AlertService _sut;

    public AlertServiceTests()
    {
        var options = new DbContextOptionsBuilder<TestIncidentDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _dbContext = new TestIncidentDbContext(options);
        var appDbContext = new InMemoryTestDbContext(_dbContext);
        _sut = new AlertService(appDbContext, NullLogger<AlertService>.Instance);
    }

    public void Dispose()
    {
        _dbContext.Database.EnsureDeleted();
        _dbContext.Dispose();
    }

    private async Task SeedIncidentsAsync(Guid tenantId, int count, Guid? deviceId = null)
    {
        for (int i = 0; i < count; i++)
        {
            var incident = new Incident(
                tenantId,
                deviceId ?? Guid.NewGuid(),
                $"Alert {i}",
                $"Description {i}",
                i % 2 == 0 ? "Critical" : "Medium",
                $"RULE_{i}");
            _dbContext.Incidents.Add(incident);
        }
        await _dbContext.SaveChangesAsync();
    }

    private static Incident CreateIncident(Guid tenantId, Guid deviceId, string title, IncidentStatus status, string severity)
    {
        var incident = new Incident(tenantId, deviceId, title, $"Description for {title}", severity);
        switch (status)
        {
            case IncidentStatus.Acknowledged:
                incident.Acknowledge();
                break;
            case IncidentStatus.Investigating:
                incident.Acknowledge();
                incident.StartInvestigation();
                break;
            case IncidentStatus.Resolved:
                incident.Resolve();
                break;
            case IncidentStatus.Closed:
                incident.Resolve();
                incident.Close();
                break;
        }
        return incident;
    }

    [Fact]
    public async Task GetActiveAlertsAsync_ShouldReturnOnlyTenantIncidents()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        await SeedIncidentsAsync(tenantA, 3);
        await SeedIncidentsAsync(tenantB, 2);

        var alertsA = await _sut.GetActiveAlertsAsync(tenantA);
        var alertsB = await _sut.GetActiveAlertsAsync(tenantB);

        alertsA.Should().HaveCount(3);
        alertsA.Should().OnlyContain(a => a.TenantId == tenantA);

        alertsB.Should().HaveCount(2);
        alertsB.Should().OnlyContain(a => a.TenantId == tenantB);
    }

    [Fact]
    public async Task GetActiveAlertsAsync_ShouldExcludeResolvedAndClosed()
    {
        var tenantId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();

        _dbContext.Incidents.AddRange(
            CreateIncident(tenantId, deviceId, "Open", IncidentStatus.Open, "High"),
            CreateIncident(tenantId, deviceId, "Acknowledged", IncidentStatus.Acknowledged, "Medium"),
            CreateIncident(tenantId, deviceId, "Resolved", IncidentStatus.Resolved, "High"),
            CreateIncident(tenantId, deviceId, "Closed", IncidentStatus.Closed, "Low")
        );
        await _dbContext.SaveChangesAsync();

        var alerts = await _sut.GetActiveAlertsAsync(tenantId);

        alerts.Should().HaveCount(2);
        alerts.Should().OnlyContain(a => a.Status == IncidentStatus.Open || a.Status == IncidentStatus.Acknowledged);
    }

    [Fact]
    public async Task GetAlertStatsAsync_ShouldCalculateCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();

        _dbContext.Incidents.AddRange(
            CreateIncident(tenantId, deviceId, "C1", IncidentStatus.Open, "Critical"),
            CreateIncident(tenantId, deviceId, "C2", IncidentStatus.Acknowledged, "Critical"),
            CreateIncident(tenantId, deviceId, "H1", IncidentStatus.Open, "High"),
            CreateIncident(tenantId, deviceId, "M1", IncidentStatus.Open, "Medium"),
            CreateIncident(tenantId, deviceId, "L1", IncidentStatus.Investigating, "Low")
        );
        await _dbContext.SaveChangesAsync();

        var stats = await _sut.GetAlertStatsAsync(tenantId);

        stats.TotalActive.Should().Be(5);
        stats.CriticalCount.Should().Be(2);
        stats.HighCount.Should().Be(1);
        stats.MediumCount.Should().Be(1);
        stats.LowCount.Should().Be(1);
        stats.OpenCount.Should().Be(3);
        stats.AcknowledgedCount.Should().Be(2);
    }

    [Fact]
    public async Task AcknowledgeAlertAsync_ShouldUpdateStatus()
    {
        var tenantId = Guid.NewGuid();
        var incident = CreateIncident(tenantId, Guid.NewGuid(), "Test", IncidentStatus.Open, "High");
        _dbContext.Incidents.Add(incident);
        await _dbContext.SaveChangesAsync();

        await _sut.AcknowledgeAlertAsync(tenantId, incident.Id);

        var updated = await _dbContext.Incidents.FindAsync(incident.Id);
        updated!.Status.Should().Be(IncidentStatus.Acknowledged);
        updated.AcknowledgedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task AcknowledgeAlertAsync_ShouldNotAffectOtherTenants()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var incidentA = CreateIncident(tenantA, Guid.NewGuid(), "A", IncidentStatus.Open, "High");
        var incidentB = CreateIncident(tenantB, Guid.NewGuid(), "B", IncidentStatus.Open, "High");
        _dbContext.Incidents.AddRange(incidentA, incidentB);
        await _dbContext.SaveChangesAsync();

        await _sut.AcknowledgeAlertAsync(tenantA, incidentB.Id);

        var updatedB = await _dbContext.Incidents.FindAsync(incidentB.Id);
        updatedB!.Status.Should().Be(IncidentStatus.Open);
    }

    [Fact]
    public async Task ResolveAlertAsync_ShouldSetResolution()
    {
        var tenantId = Guid.NewGuid();
        var incident = CreateIncident(tenantId, Guid.NewGuid(), "Test", IncidentStatus.Acknowledged, "High");
        _dbContext.Incidents.Add(incident);
        await _dbContext.SaveChangesAsync();

        await _sut.ResolveAlertAsync(tenantId, incident.Id, "Fixed via reboot");

        var updated = await _dbContext.Incidents.FindAsync(incident.Id);
        updated!.Status.Should().Be(IncidentStatus.Resolved);
        updated.ResolvedAt.Should().NotBeNull();
        updated.Resolution.Should().Be("Fixed via reboot");
    }

    [Fact]
    public async Task ResolveAlertAsync_ShouldNotAffectOtherTenants()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var incidentB = CreateIncident(tenantB, Guid.NewGuid(), "B", IncidentStatus.Acknowledged, "High");
        _dbContext.Incidents.Add(incidentB);
        await _dbContext.SaveChangesAsync();

        await _sut.ResolveAlertAsync(tenantA, incidentB.Id, "Fixed");

        var updated = await _dbContext.Incidents.FindAsync(incidentB.Id);
        updated!.Status.Should().Be(IncidentStatus.Acknowledged);
    }

    [Fact]
    public async Task GetAlertsByDeviceAsync_ShouldFilterByDeviceAndTenant()
    {
        var tenantA = Guid.NewGuid();
        var deviceA = Guid.NewGuid();
        var deviceB = Guid.NewGuid();

        _dbContext.Incidents.AddRange(
            CreateIncident(tenantA, deviceA, "A1", IncidentStatus.Open, "High"),
            CreateIncident(tenantA, deviceA, "A2", IncidentStatus.Open, "Medium"),
            CreateIncident(tenantA, deviceB, "B1", IncidentStatus.Open, "Low")
        );
        await _dbContext.SaveChangesAsync();

        var alertsForA = await _sut.GetAlertsByDeviceAsync(tenantA, deviceA);

        alertsForA.Should().HaveCount(2);
        alertsForA.Should().OnlyContain(a => a.DeviceId == deviceA);
    }
}
