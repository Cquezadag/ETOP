using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class ConfigValidator : IConfigValidator
{
    private readonly ILogger<ConfigValidator> _logger;

    public ConfigValidator(ILogger<ConfigValidator> logger)
    {
        _logger = logger;
    }

    public Task<ConfigValidationResult> ValidateAsync(AdapterConfiguration configuration, string adapterId, CancellationToken cancellationToken = default)
    {
        var errors = new List<ConfigValidationError>();
        var warnings = new List<ConfigValidationWarning>();

        if (configuration == null)
        {
            errors.Add(new ConfigValidationError
            {
                Field = "Configuration",
                Message = "Configuration cannot be null",
                Code = "REQUIRED"
            });
            return Task.FromResult(new ConfigValidationResult
            {
                IsValid = false,
                AdapterId = adapterId,
                Errors = errors
            });
        }

        if (string.IsNullOrWhiteSpace(configuration.ProtocolEndpoint))
        {
            errors.Add(new ConfigValidationError
            {
                Field = "ProtocolEndpoint",
                Message = "ProtocolEndpoint is required",
                Code = "REQUIRED"
            });
        }

        if (configuration.RetryPolicy == null)
        {
            warnings.Add(new ConfigValidationWarning
            {
                Field = "RetryPolicy",
                Message = "No retry policy configured, using defaults"
            });
        }
        else
        {
            if (configuration.RetryPolicy.MaxRetries < 0 || configuration.RetryPolicy.MaxRetries > 10)
            {
                errors.Add(new ConfigValidationError
                {
                    Field = "RetryPolicy.MaxRetries",
                    Message = "MaxRetries must be between 0 and 10",
                    Code = "RANGE"
                });
            }
        }

        if (configuration.TelemetryInterval <= TimeSpan.Zero)
        {
            errors.Add(new ConfigValidationError
            {
                Field = "TelemetryInterval",
                Message = "TelemetryInterval must be greater than zero",
                Code = "RANGE"
            });
        }

        var isValid = !errors.Any();
        _logger.LogDebug("Validated config for adapter {AdapterId}: IsValid={IsValid}, Errors={ErrorCount}, Warnings={WarningCount}",
            adapterId, isValid, errors.Count, warnings.Count);

        return Task.FromResult(new ConfigValidationResult
        {
            IsValid = isValid,
            AdapterId = adapterId,
            Errors = errors,
            Warnings = warnings
        });
    }

    public async Task<ConfigValidationResult> ValidateJsonAsync(string jsonConfiguration, string adapterId, CancellationToken cancellationToken = default)
    {
        try
        {
            var configuration = System.Text.Json.JsonSerializer.Deserialize<AdapterConfiguration>(jsonConfiguration);
            if (configuration == null)
            {
                return new ConfigValidationResult
                {
                    IsValid = false,
                    AdapterId = adapterId,
                    Errors = new List<ConfigValidationError>
                    {
                        new() { Field = "JSON", Message = "Invalid JSON configuration", Code = "INVALID_JSON" }
                    }
                };
            }

            return await ValidateAsync(configuration, adapterId, cancellationToken);
        }
        catch (System.Text.Json.JsonException ex)
        {
            return new ConfigValidationResult
            {
                IsValid = false,
                AdapterId = adapterId,
                Errors = new List<ConfigValidationError>
                {
                    new() { Field = "JSON", Message = $"JSON parse error: {ex.Message}", Code = "PARSE_ERROR" }
                }
            };
        }
    }

    public IReadOnlyList<string> GetRequiredFields(string adapterId)
    {
        return new List<string> { "ProtocolEndpoint" };
    }
}
