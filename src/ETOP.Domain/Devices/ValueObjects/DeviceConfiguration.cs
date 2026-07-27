using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.ValueObjects;

public class DeviceConfiguration : ValueObject
{
    public IReadOnlyDictionary<string, object> Settings { get; } = new Dictionary<string, object>();
    public int SchemaVersion { get; }
    public DateTime LastUpdated { get; }

    private DeviceConfiguration() { }

    public DeviceConfiguration(
        IReadOnlyDictionary<string, object>? settings = null,
        int schemaVersion = 1,
        DateTime lastUpdated = default)
    {
        Settings = settings ?? new Dictionary<string, object>();
        SchemaVersion = schemaVersion;
        LastUpdated = lastUpdated == default ? DateTime.UtcNow : lastUpdated;
    }

    public DeviceConfiguration WithSetting(string key, object value)
    {
        var newSettings = new Dictionary<string, object>(Settings.ToDictionary(x => x.Key, x => x.Value))
        {
            [key] = value
        };
        return new DeviceConfiguration(newSettings, SchemaVersion, DateTime.UtcNow);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return SchemaVersion;
        yield return LastUpdated;
        foreach (var kvp in Settings.OrderBy(x => x.Key))
        {
            yield return kvp.Key;
            yield return kvp.Value.ToString() ?? string.Empty;
        }
    }
}
