using System.Text;
using ETOP.Application;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.Alerting.Extensions;
using ETOP.Infrastructure;
using ETOP.Infrastructure.Persistence;
using ETOP.RealTime.Extensions;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ETOP.Infrastructure.Middleware;
using ETOP.API.Middleware;
using AspNetCoreRateLimit;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Rate Limiting
builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
builder.Services.Configure<IpRateLimitPolicy>(builder.Configuration.GetSection("IpRateLimitPolicies"));
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

// Application & Infrastructure
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// RealTime (SignalR)
builder.Services.AddRealTime();

// Alerting
builder.Services.AddAlerting();

// Authentication — Validate JWT key configuration
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    Log.Fatal("FATAL: Jwt:Key is not configured. Set the Jwt__Key environment variable (minimum 32 characters). Example: Jwt__Key=YourSuperSecretKeyAtLeast32Chars!");
    throw new InvalidOperationException(
        "JWT signing key is not configured. " +
        "Set the 'Jwt:Key' configuration value or 'Jwt__Key' environment variable. " +
        "Minimum 32 characters required. Example: Jwt__Key=YourSuperSecretKeyAtLeast32Chars!");
}
if (jwtKey.Length < 32)
{
    Log.Fatal("FATAL: Jwt:Key is too short ({Length} chars). Minimum 32 characters required.", jwtKey.Length);
    throw new InvalidOperationException(
        $"JWT signing key is too short ({jwtKey.Length} characters). " +
        "Minimum 32 characters required for HMAC-SHA256 security.");
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"].FirstOrDefault() ?? context.Request.Query["token"].FirstOrDefault();
                var path = context.HttpContext.Request.Path.Value;
                
                if (string.IsNullOrEmpty(accessToken) && path != null && path.StartsWith("/api/recordings/") && path.Contains("/audio/"))
                {
                    var segments = path.Split('/');
                    if (segments.Length >= 6 && segments[4] == "audio")
                    {
                        accessToken = segments[5];
                    }
                }

                if (!string.IsNullOrEmpty(accessToken) && 
                    (path != null && (path.StartsWith("/hubs") || path.StartsWith("/api/recordings"))))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization(options =>
{
    var allPermissions = new[]
    {
        "platform:admin",
        "org:read", "org:update", "org:delete",
        "tenant:read", "tenant:create", "tenant:update", "tenant:delete",
        "user:read", "user:create", "user:update", "user:delete",
        "role:read", "role:create", "role:update", "role:delete",
        "device:read", "device:create", "device:update", "device:delete", "device:command",
        "alarm:read", "alarm:acknowledge", "alarm:resolve",
        "telemetry:read", "telemetry:ingest",
        "workflow:read", "workflow:create", "workflow:execute",
        "report:read", "report:create",
        "config:read", "config:update"
    };

    foreach (var permission in allPermissions)
    {
        options.AddPolicy($"permission:{permission}", policy =>
            policy.Requirements.Add(new ETOP.Infrastructure.Authorization.PermissionRequirement(permission)));
    }
});

builder.Services.AddSingleton<IAuthorizationHandler, ETOP.Infrastructure.Authorization.PermissionAuthorizationHandler>();

// Notification Configuration Validation
var smtpHost = builder.Configuration["Notifications:Email:SmtpHost"];
var smtpPort = builder.Configuration.GetValue<int>("Notifications:Email:SmtpPort");
var smtpUser = builder.Configuration["Notifications:Email:SmtpUser"];
var smtpPassword = builder.Configuration["Notifications:Email:SmtpPassword"];
var fromAddress = builder.Configuration["Notifications:Email:FromAddress"];

if (!string.IsNullOrEmpty(smtpHost) && !string.IsNullOrEmpty(smtpUser) && string.IsNullOrEmpty(smtpPassword))
{
    Log.Warning("WARNING: SMTP user configured but password is missing. Email notifications will fail. " +
                "Set Notifications__Email__SmtpPassword or Notifications:Email:SmtpPassword in configuration.");
}

if (string.IsNullOrEmpty(smtpHost) || smtpPort == 0)
{
    Log.Information("INFO: Email notifications disabled. Configure Notifications:Email:SmtpHost and Notifications:Email:SmtpPort to enable.");
}

var webhookUrl = builder.Configuration["Notifications:Webhook:Url"];
if (string.IsNullOrEmpty(webhookUrl))
{
    Log.Information("INFO: Webhook notifications disabled. Configure Notifications:Webhook:Url to enable.");
}

var slackWebhookUrl = builder.Configuration["Notifications:Slack:WebhookUrl"];
if (string.IsNullOrEmpty(slackWebhookUrl))
{
    Log.Information("INFO: Slack notifications disabled. Configure Notifications:Slack:WebhookUrl to enable.");
}

// Controllers
builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Fix encoding issues (tildes) by not escaping non-ASCII characters
    options.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ETOP API",
        Version = "v1",
        Description = "Enterprise Telecom Observability, Automation & Intelligence Platform",
        Contact = new OpenApiContact
        {
            Name = "ETOP Team",
            Email = "team@etop.io"
        }
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Health Checks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Host=localhost;Database=etop;Username=postgres;Password=postgres", name: "postgresql")
    .AddRedis(builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379", name: "redis", failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded);

builder.Services.AddHealthChecksUI(opt =>
{
    opt.SetEvaluationTimeInSeconds(30);
    opt.MaximumHistoryEntriesPerEndpoint(50);
    opt.AddHealthCheckEndpoint("ETOP API", "/health");
}).AddInMemoryStorage();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("ETOP", policy =>
    {
        policy.WithOrigins(
                builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                ?? new[] { "http://localhost:3000" })
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials()
              .WithExposedHeaders("X-Pagination");
    });
});

var app = builder.Build();

// HTTPS Redirection (skip in Testing environment)
if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

// Initialize database and seed data (skip in Testing environment for integration tests)
if (!app.Environment.IsEnvironment("Testing"))
{
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.Database.Migrate();
        SeedData.Initialize(context);
    }
}

// Register and start MockAdapter at startup
{
    using var scope = app.Services.CreateScope();
    var registry = scope.ServiceProvider.GetRequiredService<IAdapterRegistry>();
    var lifecycleManager = scope.ServiceProvider.GetRequiredService<ILifecycleManager>();
    var adapterHost = scope.ServiceProvider.GetRequiredService<IAdapterHost>();
    var mockAdapterEntity = new ETOP.Domain.Devices.Entities.DeviceAdapter(
        "mock-adapter",
        "Mock Device Adapter",
        "1.0.0",
        "ETOP",
        new[] { "mock-device", "mock-sensor", "mock-gateway", "isatdock-100", "satellite-terminal" },
        new AdapterCapabilities(
            supportsRealTimeTelemetry: true,
            supportsCommandExecution: true,
            supportsFirmwareUpdate: false,
            supportsRemoteConfig: true,
            supportsDeviceDiscovery: false,
            supportsBulkOps: false,
            protocols: new[] { "TCP", "REST" }));
    var config = new AdapterConfiguration("mock-adapter", Guid.Empty, "mock://localhost");
    await registry.RegisterAdapterAsync(mockAdapterEntity, config);
    await lifecycleManager.RegisterAdapterAsync("mock-adapter", AdapterStatus.Connected);

    var mockAdapter = new ETOP.MockAdapter.MockDeviceAdapter();
    await adapterHost.RegisterAdapterInstanceAsync("mock-adapter", mockAdapter);
    Log.Information("MockAdapter registered and started successfully");

    // Register IsatPhoneAdapter (USB/Serial AT commands)
    var isatPhonePort = builder.Configuration["Adapters:IsatPhone:ComPort"];
    if (!string.IsNullOrEmpty(isatPhonePort))
    {
        var isatPhoneAdapterEntity = new ETOP.Domain.Devices.Entities.DeviceAdapter(
            "isatphone-adapter",
            "Beam IsatDock 2 + IsatPhone 2",
            "1.0.0",
            "Beam",
            new[] { "isatphone-2", "isatdock-2", "isatdock-2-pro", "beam-isatdock" },
            new AdapterCapabilities(
                supportsRealTimeTelemetry: true,
                supportsCommandExecution: true,
                supportsFirmwareUpdate: false,
                supportsRemoteConfig: false,
                supportsDeviceDiscovery: true,
                supportsBulkOps: false,
                protocols: new[] { "Serial", "AT" }));
        var isatPhoneConfig = new AdapterConfiguration("isatphone-adapter", Guid.Empty, isatPhonePort);
        await registry.RegisterAdapterAsync(isatPhoneAdapterEntity, isatPhoneConfig);
        await lifecycleManager.RegisterAdapterAsync("isatphone-adapter", AdapterStatus.Connected);

        var isatPhoneAdapter = new ETOP.IsatPhoneAdapter.IsatPhoneAdapter();
        await adapterHost.RegisterAdapterInstanceAsync("isatphone-adapter", isatPhoneAdapter);
        Log.Information("IsatPhoneAdapter registered on COM port {ComPort}", isatPhonePort);
    }
    else
    {
        Log.Information("IsatPhoneAdapter disabled. Configure Adapters:IsatPhone:ComPort to enable.");
    }
}

// WebSocket support for audio streaming
app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});

// Audio stream WebSocket middleware
app.UseMiddleware<AudioStreamMiddleware>();

// Rate Limiting
app.UseIpRateLimiting();

// Request logging
app.UseMiddleware<RequestLoggingMiddleware>();

// Global exception handling
app.UseInfrastructure();

// Security headers (before Swagger and CORS)
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append("Content-Security-Policy",
        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; connect-src 'self' wss: ws:");
    await next();
});

// Swagger (only in non-production)
if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "ETOP API v1");
        c.RoutePrefix = "swagger";
    });
}

// CORS
app.UseCors("ETOP");

// Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// Health Checks
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
app.MapHealthChecksUI(options =>
{
    options.UIPath = "/health-ui";
}).RequireAuthorization();

// Controllers
app.MapControllers();

// SignalR Hubs
app.MapRealTimeEndpoints();

// Metrics endpoint
app.UseMiddleware<MetricsMiddleware>();
MetricsMiddleware.MapMetricsEndpoint(app);

// Root endpoint
app.MapGet("/", () => Results.Ok(new
{
    name = "ETOP API",
    version = "0.8.0",
    status = "running",
    health = "/health"
}));

app.Run();

// Make Program accessible for integration tests
public partial class Program { }
