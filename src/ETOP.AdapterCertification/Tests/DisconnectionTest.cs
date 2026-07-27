using ETOP.AdapterSDK.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterCertification.Tests;

public class DisconnectionTest : IAdapterCertificationTest
{
    public string TestName => "Disconnection";
    public string Description => "Verifies adapter can disconnect gracefully";
    public int Order => 4;

    public async Task<CertificationTestResult> ExecuteAsync(IDeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            using var connection = await adapter.ConnectAsync(configuration, cancellationToken);

            await adapter.DisconnectAsync(cancellationToken);

            stopwatch.Stop();

            return new CertificationTestResult
            {
                Passed = true,
                TestName = TestName,
                Duration = stopwatch.Elapsed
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
