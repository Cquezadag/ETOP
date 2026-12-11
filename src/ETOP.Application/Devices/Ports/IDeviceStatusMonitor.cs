namespace ETOP.Application.Devices.Ports;

/// <summary>
/// Marker contract for the background service that marks never-seen
/// Online devices as Offline. Offline detection for devices with
/// LastSeenAt lives in DeviceOfflineDetector (ETOP.Alerting).
/// </summary>
public interface IDeviceStatusMonitor
{
}
