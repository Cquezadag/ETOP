using ETOP.Application.Common.Interfaces;
using ETOP.Infrastructure.Persistence;
using ETOP.Infrastructure.Persistence.Interfaces;
using ETOP.Tests.Fixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ETOP.Tests.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove existing DbContext registrations
            var optionsDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (optionsDescriptor != null)
                services.Remove(optionsDescriptor);

            var contextDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(ApplicationDbContext));
            if (contextDescriptor != null)
                services.Remove(contextDescriptor);

            // Add InMemory database
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid().ToString()));

            // Remove Redis
            var redisDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(IRedisConnectionFactory));
            if (redisDescriptor != null)
                services.Remove(redisDescriptor);

            var cacheDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(ICacheService));
            if (cacheDescriptor != null)
                services.Remove(cacheDescriptor);

            services.AddSingleton<ICacheService, InMemoryCacheService>();

            // Remove health checks that require external services (NpgSql, Redis)
            // Health checks are registered as HealthCheckRegistration objects
            // Remove by name pattern to avoid type resolution issues
            var healthCheckDescriptors = services.Where(
                d => d.ServiceType == typeof(IHealthCheck) ||
                     (d.ServiceType == typeof(HealthCheckRegistration)))
                .ToList();

            foreach (var descriptor in healthCheckDescriptors)
            {
                services.Remove(descriptor);
            }

            // Also remove any HealthCheckService that might reference external checks
            var healthServiceDescriptors = services.Where(
                d => d.ServiceType == typeof(HealthCheckService))
                .ToList();
            foreach (var descriptor in healthServiceDescriptors)
            {
                services.Remove(descriptor);
            }

            // Add a no-op health check service for tests
            services.AddHealthChecks();
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();
    }
}
