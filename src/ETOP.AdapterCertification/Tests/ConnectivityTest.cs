using ETOP.AdapterSDK.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterCertification.Tests;

public class ConnectivityTest : IAdapterCertificationTest
{
    public string TestName => "Connectivity";
    public string Description => "Verifies adapter can establish a connection";
    public int Order => 1;

    public async Task<CertificationTestResult> ExecuteAsync(IDeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            using var connection = await adapter.ConnectAsync(configuration, cancellationToken);

            stopwatch.Stop();

            var passed = connection != null && connection.IsConnected;

            return new CertificationTestResult
            {
                Passed = passed,
                TestName = TestName,
                ErrorMessage = passed ? null : "Connection not established",
                Duration = stopwatch.Elapsed,
                Metrics = new Dictionary<string, object>
                {
                    ["ConnectionId"] = connection?.ConnectionId ?? "N/A",
                    ["Endpoint"] = connection?.Endpoint ?? "N/A"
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
