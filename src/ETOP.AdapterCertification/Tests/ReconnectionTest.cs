using ETOP.AdapterSDK.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterCertification.Tests;

public class ReconnectionTest : IAdapterCertificationTest
{
    public string TestName => "Reconnection";
    public string Description => "Verifies adapter can reconnect after disconnect";
    public int Order => 5;

    public async Task<CertificationTestResult> ExecuteAsync(IDeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            using var connection1 = await adapter.ConnectAsync(configuration, cancellationToken);
            await adapter.DisconnectAsync(cancellationToken);

            using var connection2 = await adapter.ConnectAsync(configuration, cancellationToken);

            stopwatch.Stop();

            var passed = connection2 != null && connection2.IsConnected;

            return new CertificationTestResult
            {
                Passed = passed,
                TestName = TestName,
                ErrorMessage = passed ? null : "Reconnection failed",
                Duration = stopwatch.Elapsed,
                Metrics = new Dictionary<string, object>
                {
                    ["FirstConnectionId"] = connection1?.ConnectionId ?? "N/A",
                    ["SecondConnectionId"] = connection2?.ConnectionId ?? "N/A"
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
