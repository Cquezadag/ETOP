using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterSDK.Interfaces;

public interface IAdapterCertificationTest
{
    string TestName { get; }
    string Description { get; }
    int Order { get; }
    Task<CertificationTestResult> ExecuteAsync(IDeviceAdapter adapter, AdapterConfiguration configuration, CancellationToken cancellationToken = default);
}

public record CertificationTestResult
{
    public bool Passed { get; init; }
    public string TestName { get; init; } = string.Empty;
    public string? ErrorMessage { get; init; }
    public TimeSpan Duration { get; init; }
    public IReadOnlyDictionary<string, object> Metrics { get; init; } = new Dictionary<string, object>();
}

public record CertificationReport
{
    public string AdapterId { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public DateTime CertifiedAt { get; init; }
    public bool IsCertified { get; init; }
    public IReadOnlyList<CertificationTestResult> TestResults { get; init; } = Array.Empty<CertificationTestResult>();
    public int TotalTests { get; init; }
    public int PassedTests { get; init; }
    public int FailedTests { get; init; }
}
