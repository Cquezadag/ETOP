namespace ETOP.Domain.Devices.Enums;

public enum TelemetryNormalizationStatus
{
    Valid = 0,
    InvalidSchema = 1,
    OutOfRange = 2,
    Duplicate = 3,
    Expired = 4
}
