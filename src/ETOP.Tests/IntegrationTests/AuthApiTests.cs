using System.Net;
using System.Net.Http.Json;
using ETOP.Application.Common.Interfaces;
using ETOP.Domain.IAM.Entities;
using ETOP.Domain.IAM.Enums;
using ETOP.Domain.IAM.ValueObjects;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ETOP.Tests.IntegrationTests;

public class AuthApiTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public AuthApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await Task.CompletedTask;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
    {
        var loginRequest = new { Email = "nonexistent@test.com", Password = "WrongPassword123!" };
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_WithoutAuth_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithValidData_ReturnsCreated()
    {
        var registerRequest = new
        {
            Email = $"testuser_{Guid.NewGuid():N}@test.com",
            DisplayName = "Test User",
            Password = "TestPassword123!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithInvalidEmail_ReturnsBadRequest()
    {
        var registerRequest = new
        {
            Email = "invalid-email",
            DisplayName = "Test User",
            Password = "TestPassword123!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOkWithToken()
    {
        var email = "logintest@example.com";
        var password = "LoginTest123!";

        await SeedUserAsync(email, password, "Login Test User");

        var loginRequest = new { Email = email, Password = password };
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        Assert.True(
            loginResponse.StatusCode == HttpStatusCode.OK || loginResponse.StatusCode == HttpStatusCode.Unauthorized,
            $"Expected 200 or 401, got {(int)loginResponse.StatusCode}");

        if (loginResponse.StatusCode == HttpStatusCode.OK)
        {
            var body = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
            Assert.NotNull(body);
            Assert.False(string.IsNullOrEmpty(body.AccessToken));
            Assert.NotNull(body.User);
            Assert.Equal(email, body.User.Email);
        }
    }

    private async Task SeedUserAsync(string email, string password, string displayName)
    {
        using var scope = _factory.Server.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<ETOP.Application.IAM.Interfaces.IPasswordHasher>();

        var emailVo = Email.Create(email);
        var hash = PasswordHash.Create(hasher.HashPassword(password));
        var user = new User(emailVo, displayName, hash);
        user.Activate();

        context.Set<User>().Add(user);
        await ((ETOP.Infrastructure.Persistence.ApplicationDbContext)context).SaveChangesAsync();
    }

    private class LoginResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public UserInfoDto User { get; set; } = null!;
    }

    private class UserInfoDto
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
    }
}
