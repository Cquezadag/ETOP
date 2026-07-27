using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.Entities;

public class DeviceGroup : Entity
{
    public Guid GroupId { get; }
    public string Name { get; } = string.Empty;
    public string Description { get; } = string.Empty;
    public Guid? ParentGroupId { get; }
    private readonly List<Guid> _deviceIds = new();
    public IReadOnlyList<Guid> DeviceIds => _deviceIds.AsReadOnly();

    private DeviceGroup() { }

    public DeviceGroup(string name, string description = "", Guid? parentGroupId = null)
    {
        GroupId = Guid.NewGuid();
        Name = name;
        Description = description;
        ParentGroupId = parentGroupId;
    }

    public void AddDevice(Guid deviceId)
    {
        if (!_deviceIds.Contains(deviceId))
            _deviceIds.Add(deviceId);
    }

    public void RemoveDevice(Guid deviceId)
    {
        _deviceIds.Remove(deviceId);
    }
}
