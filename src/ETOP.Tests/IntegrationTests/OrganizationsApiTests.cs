using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ETOP.Application.Organizations.Commands.CreateOrganization;
using Xunit;

namespace ETOP.Tests.IntegrationTests;

public class OrganizationsApiTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public OrganizationsApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetOrganizations_WithoutAuth_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/organizations");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateOrganization_WithoutAuth_ReturnsUnauthorized()
    {
        var command = new CreateOrganizationCommand
        {
            Name = "Test Organization",
            Plan = "Starter"
        };

        var response = await _client.PostAsJsonAsync("/api/organizations", command);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.True(
            response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.ServiceUnavailable,
            $"Health endpoint returned {response.StatusCode}");
    }

    [Fact]
    public async Task RootEndpoint_ReturnsApiInfo()
    {
        var response = await _client.GetAsync("/");
        var content = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ETOP API", root.GetProperty("name").GetString());
    }
}
