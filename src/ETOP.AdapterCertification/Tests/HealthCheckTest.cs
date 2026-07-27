using ETOP.AdapterSDK.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterCertification.Tests;

public class HealthCheckTest : IAdapterCertificationTest
{
    public string TestName => "HealthCheck";
    public string Description => "Verifies adapter responds to health checks";
    public int Order => 2;

    public async Task<CertificationTestResult> ExecuteAsync(IDeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            using var connection = await adapter.ConnectAsync(configuration, cancellationToken);

            var health = await adapter.CheckHealthAsync(cancellationToken);

            stopwatch.Stop();

            var passed = health.Status == HealthStatus.Healthy;

            return new CertificationTestResult
            {
                Passed = passed,
                TestName = TestName,
                ErrorMessage = passed ? null : $"Health status: {health.Status} - {health.Message}",
                Duration = stopwatch.Elapsed,
                Metrics = new Dictionary<string, object>
                {
                    ["HealthStatus"] = health.Status.ToString(),
                    ["Message"] = health.Message ?? "OK"
                }
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new CertificationTestResult
            {
                Passed = false,
                TestName = TestName,
                ErrorMessage = ex.Message,
                Duration = stopwatch.Elapsed
            };
        }
    }
}
