using ETOP.AdapterSDK.Base;
using ETOP.AdapterSDK.Interfaces;
using ETOP.AdapterCertification.Tests;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ETOP.AdapterCertification;

public class AdapterCertifier
{
    private readonly List<IAdapterCertificationTest> _tests = new();
    private readonly ILogger<AdapterCertifier> _logger;

    public AdapterCertifier(ILogger<AdapterCertifier> logger)
    {
        _logger = logger;
        RegisterDefaultTests();
    }

    public void RegisterTest(IAdapterCertificationTest test)
    {
        _tests.Add(test);
        _logger.LogInformation("Registered certification test: {TestName}", test.TestName);
    }

    public async Task<CertificationReport> CertifyAsync(IDeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting certification for adapter {AdapterId} v{Version}",
            adapter.AdapterId, adapter.Version);

        var results = new List<CertificationTestResult>();
        var sortedTests = _tests.OrderBy(t => t.Order).ToList();

        foreach (var test in sortedTests)
        {
            _logger.LogInformation("Running test: {TestName}", test.TestName);

            try
            {
                var result = await test.ExecuteAsync(adapter, configuration, cancellationToken);
                results.Add(result);

                _logger.LogInformation("Test {TestName}: {Status}",
                    test.TestName, result.Passed ? "PASSED" : "FAILED");
            }
            catch (Exception ex)
            {
                results.Add(new CertificationTestResult
                {
                    Passed = false,
                    TestName = test.TestName,
                    ErrorMessage = ex.Message,
                    Duration = TimeSpan.Zero
                });

                _logger.LogError(ex, "Test {TestName} threw exception", test.TestName);
            }
        }

        var passedTests = results.Count(r => r.Passed);
        var failedTests = results.Count(r => !r.Passed);
        var isCertified = failedTests == 0;

        var report = new CertificationReport
        {
            AdapterId = adapter.AdapterId,
            Version = adapter.Version,
            CertifiedAt = DateTime.UtcNow,
            IsCertified = isCertified,
            TestResults = results,
            TotalTests = results.Count,
            PassedTests = passedTests,
            FailedTests = failedTests
        };

        _logger.LogInformation("Certification {Status} for adapter {AdapterId}: {Passed}/{Total} tests passed",
            isCertified ? "PASSED" : "FAILED", adapter.AdapterId, passedTests, results.Count);

        return report;
    }

    private void RegisterDefaultTests()
    {
        _tests.Add(new ConnectivityTest());
        _tests.Add(new HealthCheckTest());
        _tests.Add(new CommandExecutionTest());
        _tests.Add(new DisconnectionTest());
        _tests.Add(new ReconnectionTest());
        _tests.Add(new ErrorHandlingTest());
        _tests.Add(new MetadataTest());
    }
}
