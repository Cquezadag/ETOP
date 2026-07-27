using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.ValueObjects;

public class GeoLocation : ValueObject
{
    public double Latitude { get; }
    public double Longitude { get; }
    public double? Altitude { get; }
    public double? Accuracy { get; }

    private GeoLocation() { }

    public GeoLocation(double latitude, double longitude, double? altitude = null, double? accuracy = null)
    {
        if (latitude < -90 || latitude > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90");
        if (longitude < -180 || longitude > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180");

        Latitude = latitude;
        Longitude = longitude;
        Altitude = altitude;
        Accuracy = accuracy;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Latitude;
        yield return Longitude;
        yield return (object)(Altitude ?? 0);
        yield return (object)(Accuracy ?? 0);
    }
}
