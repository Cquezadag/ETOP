using ETOP.Domain.Maps;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ETOP.API.Controllers;

[ApiController]
[Route("api/map-settings")]
[Authorize]
public class MapSettingsController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private static MapConfiguration _currentConfig = new();

    public MapSettingsController(IConfiguration configuration, IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var config = new MapConfiguration
        {
            Provider = _configuration["MapConfiguration:Provider"] ?? "carto-dark",
            GoogleMapsApiKey = _configuration["MapConfiguration:GoogleMapsApiKey"],
            DefaultLat = double.TryParse(_configuration["MapConfiguration:DefaultLat"], out var lat) ? lat : 0,
            DefaultLng = double.TryParse(_configuration["MapConfiguration:DefaultLng"], out var lng) ? lng : 0,
            DefaultZoom = int.TryParse(_configuration["MapConfiguration:DefaultZoom"], out var zoom) ? zoom : 2,
            TileStyle = _configuration["MapConfiguration:TileStyle"] ?? "roadmap"
        };

        return Ok(config);
    }

    [HttpPut]
    public IActionResult Update([FromBody] MapConfiguration config)
    {
        _currentConfig = config;
        return Ok(new { message = "Map configuration updated. Restart the application to apply changes to appsettings.json, or use the frontend localStorage for immediate effect." });
    }

    [HttpPost("test")]
    public IActionResult TestApiKey([FromBody] TestApiKeyRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ApiKey))
        {
            return BadRequest(new { valid = false, message = "API key is required" });
        }

        if (!request.ApiKey.StartsWith("AIza"))
        {
            return Ok(new { valid = false, message = "Invalid Google Maps API key format. Key should start with 'AIza'" });
        }

        return Ok(new { valid = true, message = "API key format is valid. Test a map tile to confirm it works." });
    }
}

public class TestApiKeyRequest
{
    public string ApiKey { get; set; } = string.Empty;
}
