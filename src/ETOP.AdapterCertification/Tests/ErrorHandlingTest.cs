using ETOP.AdapterSDK.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterCertification.Tests;

public class ErrorHandlingTest : IAdapterCertificationTest
{
    public string TestName => "ErrorHandling";
    public string Description => "Verifies adapter handles errors gracefully";
    public int Order => 6;

    public async Task<CertificationTestResult> ExecuteAsync(IDeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            using var connection = await adapter.ConnectAsync(configuration, cancellationToken);

            var health = await adapter.CheckHealthAsync(cancellationToken);

            await adapter.DisconnectAsync(cancellationToken);

            var healthAfterDisconnect = await adapter.CheckHealthAsync(cancellationToken);

            stopwatch.Stop();

            var passed = healthAfterDisconnect.Status == HealthStatus.Unhealthy;

            return new CertificationTestResult
            {
                Passed = passed,
                TestName = TestName,
                ErrorMessage = passed ? null : "Adapter did not report unhealthy after disconnect",
                Duration = stopwatch.Elapsed,
                Metrics = new Dictionary<string, object>
                {
                    ["HealthBeforeDisconnect"] = health.Status.ToString(),
                    ["HealthAfterDisconnect"] = healthAfterDisconnect.Status.ToString()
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
