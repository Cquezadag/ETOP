using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.AdapterSDK.Interfaces;

public interface IAdapterTemplate
{
    string TemplateName { get; }
    string Description { get; }
    string Author { get; }
    string Version { get; }
    IReadOnlyList<string> RequiredNuGetPackages { get; }
    IReadOnlyList<string> RequiredConnectionTypes { get; }
    AdapterCapabilities DefaultCapabilities { get; }
    IReadOnlyList<CommandDefinition> DefaultCommands { get; }
    IReadOnlyList<TelemetryStreamDefinition> DefaultTelemetryStreams { get; }
    string GenerateAdapterCode(string adapterId, string className);
    string GenerateManifestCode(string adapterId);
}
