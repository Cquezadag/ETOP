namespace ETOP.Domain.Maps;

public class MapConfiguration
{
    public string Provider { get; set; } = "carto-dark";
    public string? GoogleMapsApiKey { get; set; }
    public double DefaultLat { get; set; } = 0;
    public double DefaultLng { get; set; } = 0;
    public int DefaultZoom { get; set; } = 2;
    public string TileStyle { get; set; } = "roadmap";
}
