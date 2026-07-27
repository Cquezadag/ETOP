using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface IConfigValidator
{
    Task<ConfigValidationResult> ValidateAsync(AdapterConfiguration configuration, string adapterId, CancellationToken cancellationToken = default);
    Task<ConfigValidationResult> ValidateJsonAsync(string jsonConfiguration, string adapterId, CancellationToken cancellationToken = default);
    IReadOnlyList<string> GetRequiredFields(string adapterId);
}

public record ConfigValidationResult
{
    public bool IsValid { get; init; }
    public string AdapterId { get; init; } = string.Empty;
    public IReadOnlyList<ConfigValidationError> Errors { get; init; } = Array.Empty<ConfigValidationError>();
    public IReadOnlyList<ConfigValidationWarning> Warnings { get; init; } = Array.Empty<ConfigValidationWarning>();
}

public record ConfigValidationError
{
    public string Field { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? Code { get; init; }
}

public record ConfigValidationWarning
{
    public string Field { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}
