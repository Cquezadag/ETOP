using ETOP.AdapterSDK.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterCertification.Tests;

public class MetadataTest : IAdapterCertificationTest
{
    public string TestName => "Metadata";
    public string Description => "Verifies adapter provides required metadata";
    public int Order => 7;

    public Task<CertificationTestResult> ExecuteAsync(IDeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(adapter.AdapterId))
                errors.Add("AdapterId is empty");

            if (string.IsNullOrWhiteSpace(adapter.DisplayName))
                errors.Add("DisplayName is empty");

            if (string.IsNullOrWhiteSpace(adapter.Version))
                errors.Add("Version is empty");

            if (string.IsNullOrWhiteSpace(adapter.Manufacturer))
                errors.Add("Manufacturer is empty");

            if (adapter.Capabilities == null)
                errors.Add("Capabilities is null");

            if (adapter.SupportedDeviceTypes == null || adapter.SupportedDeviceTypes.Count == 0)
                errors.Add("SupportedDeviceTypes is empty");

            stopwatch.Stop();

            var passed = errors.Count == 0;

            return Task.FromResult(new CertificationTestResult
            {
                Passed = passed,
                TestName = TestName,
                ErrorMessage = passed ? null : string.Join("; ", errors),
                Duration = stopwatch.Elapsed,
                Metrics = new Dictionary<string, object>
                {
                    ["AdapterId"] = adapter.AdapterId,
                    ["DisplayName"] = adapter.DisplayName,
                    ["Version"] = adapter.Version,
                    ["Manufacturer"] = adapter.Manufacturer,
                    ["SupportedDeviceTypes"] = adapter.SupportedDeviceTypes?.Count ?? 0
                }
            });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return Task.FromResult(new CertificationTestResult
            {
                Passed = false,
                TestName = TestName,
                ErrorMessage = ex.Message,
                Duration = stopwatch.Elapsed
            });
        }
    }
}
