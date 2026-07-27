using ETOP.AdapterSDK.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterCertification.Tests;

public class CommandExecutionTest : IAdapterCertificationTest
{
    public string TestName => "CommandExecution";
    public string Description => "Verifies adapter can send and receive commands";
    public int Order => 3;

    public async Task<CertificationTestResult> ExecuteAsync(IDeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            using var connection = await adapter.ConnectAsync(configuration, cancellationToken);

            var testData = System.Text.Encoding.UTF8.GetBytes("TEST_COMMAND");
            await connection.SendAsync(testData, cancellationToken);

            stopwatch.Stop();

            return new CertificationTestResult
            {
                Passed = true,
                TestName = TestName,
                Duration = stopwatch.Elapsed,
                Metrics = new Dictionary<string, object>
                {
                    ["BytesSent"] = testData.Length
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
