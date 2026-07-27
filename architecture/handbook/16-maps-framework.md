# Chapter 16 — Maps Framework

## 16.1 Design Goals

The Maps Framework provides geospatial visualization, device tracking, and location-based queries with provider abstraction.

```
┌─────────────────────────────────────────────────────────────────┐
│                        MAPS MODULE                                │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                  Map Abstraction Layer                        │ │
│  │                                                              │ │
│  │  ┌──────────────────────────────────────────────────────┐  │ │
│  │  │  IMapProvider Interface                                │  │ │
│  │  │  • Geocode(address) → Location                        │  │ │
│  │  │  • ReverseGeocode(lat, lng) → Address                 │  │ │
│  │  │  • GetTile(z, x, y) → Image                          │  │ │
│  │  │  • CalculateRoute(points) → Route                     │  │ │
│  │  │  • GetDistance(from, to) → Distance                   │  │ │
│  │  │  • SearchNearby(location, radius) → Results           │  │ │
│  │  └──────────────────────────────────────────────────────┘  │ │
│  │                                                              │ │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐     │ │
│  │  │ Google   │ │ OpenSt.  │ │   HERE   │ │ Mapbox   │     │ │
│  │  │ Maps     │ │ Map      │ │          │ │          │     │ │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────┘     │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                  Map Services                                │ │
│  │                                                              │ │
│  │  • Geofence Manager (create, monitor, breach detection)     │ │
│  │  • Track Manager (historical playback, path optimization)    │ │
│  │  • Tile Cache (Redis/CDN for map tiles)                      │ │
│  │  • Geospatial Index (PostGIS for proximity queries)          │ │
│  └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## 16.2 Provider Interface

```csharp
public interface IMapProvider
{
    /// <summary>Provider identifier.</summary>
    string ProviderId { get; }
    
    /// <summary>Geocode an address to coordinates.</summary>
    Task<GeoLocation> GeocodeAsync(string address, CancellationToken ct);
    
    /// <summary>Reverse geocode coordinates to address.</summary>
    Task<GeoAddress> ReverseGeocodeAsync(GeoLocation location, CancellationToken ct);
    
    /// <summary>Get map tile image.</summary>
    Task<byte[]> GetTileAsync(int zoom, int x, int y, MapStyle style, CancellationToken ct);
    
    /// <summary>Calculate route between waypoints.</summary>
    Task<MapRoute> CalculateRouteAsync(IReadOnlyList<GeoLocation> waypoints, RouteOptions options, CancellationToken ct);
    
    /// <summary>Calculate distance between two points.</summary>
    MapDistance CalculateDistance(GeoLocation from, GeoLocation to, DistanceUnit unit);
    
    /// <summary>Search nearby places.</summary>
    Task<IReadOnlyList<NearbyResult>> SearchNearbyAsync(GeoLocation center, double radiusKm, string? query, CancellationToken ct);
    
    /// <summary>Check if location is within geofence.</summary>
    bool IsWithinGeofence(GeoLocation point, Geofence fence);
}

public record MapRoute
{
    public IReadOnlyList<GeoLocation> Points { get; init; }
    public double DistanceKm { get; init; }
    public TimeSpan EstimatedDuration { get; init; }
    public IReadOnlyList<RouteStep> Steps { get; init; }
}

public record Geofence
{
    public string GeofenceId { get; init; }
    public string Name { get; init; }
    public GeofenceType Type { get; init; }  // Circle, Polygon
    public GeoLocation Center { get; init; }
    public double RadiusKm { get; init; }
    public IReadOnlyList<GeoLocation> PolygonPoints { get; init; }
    public GeofenceAction OnBreach { get; init; }  // Alert, Log, Notify
}
```

## 16.3 Provider Implementations

| Provider | Free Tier | Geocoding | Routing | Tiles | Satellite |
|----------|-----------|-----------|---------|-------|-----------|
| **Google Maps** | $200/mo credit | Yes | Yes | Yes | Yes |
| **OpenStreetMap** | Unlimited (self-hosted) | Yes | Yes | Yes | No |
| **HERE** | 250K tx/mo | Yes | Yes | Yes | Yes |
| **Mapbox** | 100K loads/mo | Yes | Yes | Yes | Yes |

### Provider Selection Strategy

```
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│  Primary     │     │  Fallback    │     │  Offline     │
│  Provider    │────►│  Provider    │────►│  Mode        │
│  (Google)    │     │  (OSM)       │     │  (Cached)    │
└──────────────┘     └──────────────┘     └──────────────┘

Selection Rules:
1. Use configured primary provider
2. On failure → switch to fallback
3. On network failure → serve cached tiles
4. Self-hosted OSM for on-premise deployments
```

## 16.4 PostGIS Integration

```sql
-- Enable PostGIS extension
CREATE EXTENSION IF NOT EXISTS postgis;

-- Device locations table
CREATE TABLE devices.locations (
    device_id   UUID PRIMARY KEY REFERENCES devices.devices(id),
    location    GEOGRAPHY(POINT, 4326) NOT NULL,
    altitude    DOUBLE PRECISION,
    heading     DOUBLE PRECISION,
    speed       DOUBLE PRECISION,
    accuracy    DOUBLE PRECISION,
    updated_at  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Spatial index
CREATE INDEX idx_device_location ON devices.locations USING GIST (location);

-- Find devices within 10km radius
SELECT d.id, d.name, ST_Distance(l.location, ST_SetSRID(ST_MakePoint(-33.8688, 151.2093), 4326)::geography) AS distance_meters
FROM devices.devices d
JOIN devices.locations l ON d.id = l.device_id
WHERE ST_DWithin(l.location, ST_SetSRID(ST_MakePoint(-33.8688, 151.2093), 4326)::geography, 10000)
ORDER BY distance_meters;

-- Geofence breach detection
SELECT d.id, f.name AS fence_name, ST_Within(l.location, f.area) AS inside
FROM devices.devices d
JOIN devices.locations l ON d.id = l.device_id
JOIN maps.geofences f ON f.tenant_id = d.tenant_id
WHERE ST_Within(l.location, f.area) != f.was_inside;
```

## 16.5 Geofence Monitoring

```
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│  Device      │     │  Geofence    │     │  Notification│
│  Telemetry   │────►│  Evaluator   │────►│  Service     │
└──────────────┘     └──────────────┘     └──────────────┘

Evaluation Flow:
1. Device publishes location telemetry
2. Geofence evaluator checks against all active geofences for tenant
3. If breach detected → publish GeofenceBreached event
4. Notification service sends alert
5. State updated (was_inside → inside) to prevent duplicate alerts
```

## 16.6 Historical Track Playback

```json
{
  "trackId": "track-001",
  "deviceId": "ISAT-001",
  "startTime": "2026-07-13T00:00:00Z",
  "endTime": "2026-07-13T23:59:59Z",
  "points": [
    {
      "timestamp": "2026-07-13T00:00:00Z",
      "lat": -33.8688,
      "lng": 151.2093,
      "altitude": 58,
      "speed": 0,
      "heading": 0
    },
    {
      "timestamp": "2026-07-13T00:05:00Z",
      "lat": -33.8700,
      "lng": 151.2100,
      "altitude": 58,
      "speed": 45.2,
      "heading": 135
    }
  ],
  "metadata": {
    "totalDistance": 12.5,
    "totalDuration": "8:30:00",
    "maxSpeed": 85.3,
    "avgSpeed": 42.1
  }
}
```
