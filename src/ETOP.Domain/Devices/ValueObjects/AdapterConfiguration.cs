using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.ValueObjects;

public class AdapterConfiguration : ValueObject
{
    public string AdapterId { get; } = string.Empty;
    public Guid TenantId { get; }
    public IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>();
    public string ProtocolEndpoint { get; } = string.Empty;
    public AuthenticationConfig? Authentication { get; }
    public RetryPolicy RetryPolicy { get; } = new();
    public TimeSpan TelemetryInterval { get; }

    private AdapterConfiguration() { }

    public AdapterConfiguration(
        string adapterId,
        Guid tenantId,
        string protocolEndpoint,
        IReadOnlyDictionary<string, string>? settings = null,
        AuthenticationConfig? authentication = null,
        RetryPolicy? retryPolicy = null,
        TimeSpan? telemetryInterval = null)
    {
        AdapterId = adapterId;
        TenantId = tenantId;
        ProtocolEndpoint = protocolEndpoint;
        Settings = settings ?? new Dictionary<string, string>();
        Authentication = authentication;
        RetryPolicy = retryPolicy ?? new RetryPolicy();
        TelemetryInterval = telemetryInterval ?? TimeSpan.FromSeconds(30);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return AdapterId;
        yield return TenantId;
        yield return ProtocolEndpoint;
        yield return RetryPolicy;
        yield return TelemetryInterval;
    }
}

public class AuthenticationConfig : ValueObject
{
    public string AuthType { get; } = string.Empty;
    public IReadOnlyDictionary<string, string> Credentials { get; } = new Dictionary<string, string>();
    public string? TokenEndpoint { get; }
    public string? RefreshToken { get; }

    private AuthenticationConfig() { }

    public AuthenticationConfig(
        string authType,
        IReadOnlyDictionary<string, string>? credentials = null,
        string? tokenEndpoint = null,
        string? refreshToken = null)
    {
        AuthType = authType;
        Credentials = credentials ?? new Dictionary<string, string>();
        TokenEndpoint = tokenEndpoint;
        RefreshToken = refreshToken;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return AuthType;
        yield return TokenEndpoint ?? string.Empty;
    }
}
