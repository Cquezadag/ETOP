# Chapter 9 — Plugin Framework

> **v2.0 Change**: Removed `IServiceProvider Services` from `IPluginContext` — plugins access platform services through explicit, permission-checked interfaces only (ADR-010). Process-level sandbox deferred to Phase 3; Phase 1 defines IPC contract only.

## 9.1 Design Goals

The Plugin Framework enables extending ETOP with new modules, adapters, workflows, UI components, and AI providers — **without recompiling the core platform**.

Key principles:
- Plugins are first-class citizens
- Plugins run in isolation (sandbox)
- Plugins have explicit permissions
- Plugins can be installed from a marketplace
- Plugins can extend UI, API, adapters, and workflows

## 9.2 Plugin Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                      ETOP PLATFORM                               │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                    Plugin Host                                │ │
│  │                                                               │ │
│  │  ┌──────────────────────────────────────────────────────┐   │ │
│  │  │  Plugin Sandbox (AssemblyLoadContext)                  │   │ │
│  │  │                                                        │   │ │
│  │  │  ┌──────────┐  ┌──────────┐  ┌──────────┐           │   │ │
│  │  │  │ Plugin A │  │ Plugin B │  │ Plugin C │           │   │ │
│  │  │  │(IsatPhone│  │(Custom   │  │(Slack    │           │   │ │
│  │  │  │ Adapter) │  │ Report)  │  │ Notify)  │           │   │ │
│  │  │  └──────────┘  └──────────┘  └──────────┘           │   │ │
│  │  └──────────────────────────────────────────────────────┘   │ │
│  │                                                               │ │
│  │  ┌──────────────────────────────────────────────────────┐   │ │
│  │  │  Plugin Services                                       │   │ │
│  │  │  • Manifest Validator                                  │   │ │
│  │  │  • Permission Evaluator                                │   │ │
│  │  │  • Event Router                                        │   │ │
│  │  │  • API Gateway                                         │   │ │
│  │  │  • UI Extension Manager                                │   │ │
│  │  └──────────────────────────────────────────────────────┘   │ │
│  └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## 9.3 Plugin Manifest

```json
{
  "manifestVersion": "1.0",
  "id": "etop-plugin-slack-notify",
  "name": "Slack Notification Plugin",
  "version": "1.2.0",
  "description": "Send ETOP notifications to Slack channels",
  "author": {
    "name": "ETOP Team",
    "email": "team@etop.io",
    "url": "https://etop.io"
  },
  "license": "MIT",
  "repository": "https://github.com/etop/slack-notify-plugin",
  "minPlatformVersion": "1.0.0",
  "maxPlatformVersion": "2.0.0",
  
  "entryPoint": "ETOP.Plugin.SlackNotify.dll",
  "icon": "icon.png",
  "screenshots": ["screenshot1.png"],
  
  "categories": ["notifications", "integrations"],
  "tags": ["slack", "messaging", "notifications"],
  
  "permissions": [
    "notifications:read",
    "notifications:write",
    "configuration:read"
  ],
  
  "extensions": {
    "notificationChannels": [
      {
        "id": "slack",
        "name": "Slack",
        "factoryType": "ETOP.Plugin.SlackNotify.SlackNotificationChannel"
      }
    ],
    "configPages": [
      {
        "id": "slack-settings",
        "route": "/settings/plugins/slack",
        "component": "SlackSettingsPage"
      }
    ],
    "apiRoutes": [
      {
        "path": "/api/plugins/slack/test",
        "method": "POST",
        "handler": "TestWebhookHandler"
      }
    ],
    "workflowActivities": [
      {
        "id": "slack-send-message",
        "name": "Send Slack Message",
        "factoryType": "ETOP.Plugin.SlackNotify.SlackMessageActivity"
      }
    ]
  },
  
  "dependencies": [],
  "configSchema": {
    "type": "object",
    "properties": {
      "webhookUrl": { "type": "string", "format": "uri", "title": "Slack Webhook URL" },
      "defaultChannel": { "type": "string", "title": "Default Channel" },
      "mentionOnCritical": { "type": "string", "title": "Mention on Critical Alarms" }
    },
    "required": ["webhookUrl"]
  }
}
```

## 9.4 Plugin Interface

```csharp
/// <summary>
/// Base interface for all plugins.
/// </summary>
public interface IPlugin : IAsyncDisposable
{
    /// <summary>Plugin unique identifier.</summary>
    string PluginId { get; }
    
    /// <summary>Initialize the plugin with context.</summary>
    Task InitializeAsync(IPluginContext context, CancellationToken ct);
    
    /// <summary>Start the plugin.</summary>
    Task StartAsync(CancellationToken ct);
    
    /// <summary>Stop the plugin.</summary>
    Task StopAsync(CancellationToken ct);
    
    /// <summary>Get plugin health.</summary>
    PluginHealth GetHealth();
}

/// <summary>
/// Plugin context provides access to platform services.
/// </summary>
public interface IPluginContext
{
    /// <summary>Plugin configuration.</summary>
    PluginConfiguration Configuration { get; }
    
    /// <summary>Event bus for publishing and subscribing to events.</summary>
    IEventBus EventBus { get; }
    
    /// <summary>Logger factory for plugin-specific loggers.</summary>
    ILoggerFactory LoggerFactory { get; }
    
    /// <summary>HTTP client factory for external API calls.</summary>
    IHttpClientFactory HttpClientFactory { get; }
    
    /// <summary>File storage for plugin-specific files.</summary>
    IFileStorage FileStorage { get; }
    
    /// <summary>Cache for plugin-specific data.</summary>
    ICache Cache { get; }
    
    /// <summary>Template engine for generating output.</summary>
    ITemplateEngine Templates { get; }
    
    // REMOVED: IServiceProvider Services { get; }
    // Plugins access platform services through explicit interfaces
    
    /// <summary>Device service for plugin-specific device operations.</summary>
    IDeviceService Devices { get; }
    
    /// <summary>Alarm service for plugin-specific alarm operations.</summary>
    IAlarmService Alarms { get; }
    
    /// <summary>Telemetry service for plugin-specific telemetry operations.</summary>
    ITelemetryService Telemetry { get; }
}

/// <summary>
/// Plugin-specific configuration.
/// </summary>
public record PluginConfiguration
{
    public string PluginId { get; init; }
    public Dictionary<string, object> Settings { get; init; }
    public string ConfigurationFilePath { get; init; }
}
```

## 9.5 Plugin Lifecycle

```
┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│ DOWNLOAD │────►│ VALIDATE │────►│ INSTALL  │────►│ ENABLE   │
└──────────┘     └──────────┘     └──────────┘     └────┬─────┘
                                                         │
                                                         ▼
┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│ UNINSTALL│◄────│ DISABLE  │◄────│UPDATE    │◄────│ RUNNING  │
└──────────┘     └──────────┘     └──────────┘     └──────────┘
```

### Lifecycle Hooks

| Hook | When | Plugin Action |
|------|------|---------------|
| `OnInstall` | First installation | Database migrations, resource creation |
| `OnEnable` | Plugin activated | Start background tasks, register handlers |
| `OnDisable` | Plugin deactivated | Stop tasks, release resources |
| `OnUninstall` | Plugin removed | Cleanup database, remove resources |
| `OnUpdate` | Version change | Run migrations, handle breaking changes |
| `OnConfigChange` | Settings updated | Reload configuration |
| `OnHealthCheck` | Periodic (30s) | Report health status |

## 9.6 Plugin Permissions

Plugins operate under a **principle of least privilege**. Each plugin declares required permissions in its manifest, and the platform enforces them.

### Permission Categories

```csharp
public static class PluginPermissions
{
    // Data access
    public const string DevicesRead = "devices:read";
    public const string DevicesWrite = "devices:write";
    public const string TelemetryRead = "telemetry:read";
    public const string AlarmsRead = "alarms:read";
    public const string AlarmsWrite = "alarms:write";
    
    // Configuration
    public const string ConfigRead = "configuration:read";
    public const string ConfigWrite = "configuration:write";
    
    // Notifications
    public const string NotificationsRead = "notifications:read";
    public const string NotificationsWrite = "notifications:write";
    
    // External access
    public const string ExternalApi = "external:api";
    public const string FileStorage = "storage:file";
    
    // UI
    public const string UiExtensions = "ui:extensions";
    
    // Workflow
    public const string WorkflowRead = "workflow:read";
    public const string WorkflowWrite = "workflow:write";
}
```

### Permission Evaluation

```csharp
public class PluginPermissionEvaluator
{
    public bool HasPermission(string pluginId, string permission)
    {
        var manifest = GetManifest(pluginId);
        return manifest.Permissions.Contains(permission);
    }
    
    public void EnforcePermission(string pluginId, string permission)
    {
        if (!HasPermission(pluginId, permission))
        {
            throw new PluginPermissionDeniedException(pluginId, permission);
        }
    }
}
```

## 9.7 Plugin Sandbox

> **v2.0 Change**: Full process-level isolation (gRPC IPC) deferred to Phase 3. Phase 1 defines the IPC contract (protobuf schemas) and `IPluginPermission` interface only.

### Phase 1: AssemblyLoadContext Isolation

Plugins run in isolated `AssemblyLoadContext` instances to prevent:
- Version conflicts between plugins
- Memory leaks affecting the core

### Phase 3: Process-Level Isolation (Target)

Full process-level isolation using gRPC IPC:
- Each plugin runs in a separate process
- Resource quotas enforced (CPU, memory, network)
- `IPluginPermission` interface for explicit permission checks

### Sandbox Boundaries

| Allowed | Blocked |
|---------|---------|
| Plugin interface APIs | Direct database access |
| HTTP client (restricted) | File system (except plugin dir) |
| Event bus (permission-checked) | Process creation |
| Cache (namespaced) | Network (except approved hosts) |
| Logger | Assembly reflection on core |

### Sandbox Enforcement

```csharp
public class PluginSandbox
{
    private readonly AssemblyLoadContext _context;
    private readonly PluginPermissionSet _permissions;
    
    public PluginSandbox(string pluginPath, PluginPermissionSet permissions)
    {
        _permissions = permissions;
        _context = new AssemblyLoadContext(pluginPath, isCollectible: true);
        
        // Load only allowed assemblies
        var allowedAssemblies = GetAllowedAssemblies();
        foreach (var assembly in allowedAssemblies)
        {
            _context.LoadFromAssemblyPath(assembly);
        }
    }
    
    public IPlugin LoadPlugin(string assemblyName)
    {
        var assembly = _context.LoadFromAssemblyName(new AssemblyName(assemblyName));
        var pluginType = assembly.GetTypes()
            .FirstOrDefault(t => typeof(IPlugin).IsAssignableFrom(t));
        
        if (pluginType == null)
            throw new PluginLoadException($"No IPlugin implementation found in {assemblyName}");
        
        return (IPlugin)Activator.CreateInstance(pluginType);
    }
}
```

## 9.8 Plugin Events

Plugins can publish and subscribe to platform events through the event bus.

```csharp
public class SlackNotificationPlugin : IPlugin
{
    private readonly IPluginContext _context;
    
    public async Task StartAsync(CancellationToken ct)
    {
        // Subscribe to alarm events
        _context.EventBus.Subscribe<AlarmRaisedEvent>(async evt =>
        {
            if (evt.Severity == AlarmSeverity.Critical)
            {
                await SendSlackNotificationAsync(evt);
            }
        });
        
        // Subscribe to incident events
        _context.EventBus.Subscribe<IncidentCreatedEvent>(async evt =>
        {
            await SendIncidentAlertAsync(evt);
        });
    }
    
    private async Task SendSlackNotificationAsync(AlarmRaisedEvent evt)
    {
        var webhookUrl = _context.Configuration.Settings["webhookUrl"].ToString();
        var channel = _context.Configuration.Settings["defaultChannel"].ToString();
        
        var payload = new
        {
            channel = channel,
            text = $"🚨 *Critical Alarm*: {evt.Message}",
            blocks = new object[]
            {
                new { type = "section", text = new { type = "mrkdwn", text = $"*Device*: {evt.DeviceId}" } },
                new { type = "section", text = new { type = "mrkdwn", text = $"*Severity*: {evt.Severity}" } },
                new { type = "section", text = new { type = "mrkdwn", text = $"*Time*: {evt.Timestamp}" } }
            }
        };
        
        using var client = _context.HttpClientFactory.CreateClient();
        await client.PostAsJsonAsync(webhookUrl, payload);
    }
}
```

## 9.9 Plugin UI Extensions

Plugins can extend the ETOP UI through registered extension points.

```json
{
  "extensions": {
    "navigationItems": [
      {
        "id": "slack-channels",
        "label": "Slack Channels",
        "route": "/settings/plugins/slack/channels",
        "icon": "hash",
        "position": "settings"
      }
    ],
    "dashboardWidgets": [
      {
        "id": "slack-status",
        "name": "Slack Status",
        "component": "SlackStatusWidget",
        "size": { "w": 4, "h": 3 }
      }
    ],
    "settingsPages": [
      {
        "id": "slack-config",
        "route": "/settings/plugins/slack",
        "component": "SlackConfigPage"
      }
    ],
    "alarmDetailTabs": [
      {
        "id": "slack-history",
        "label": "Slack History",
        "component": "SlackHistoryTab"
      }
    ]
  }
}
```

## 9.10 Plugin Marketplace

### Listing Requirements

| Requirement | Description |
|-------------|-------------|
| Manifest validation | Must pass schema validation |
| Security scan | No known vulnerabilities |
| Permission audit | Permissions must be justified |
| Documentation | README with usage instructions |
| Version history | Changelog for each version |
| Compatibility | Must declare min/max platform version |

### Marketplace Data Model

```json
{
  "listingId": "etop-slack-notify",
  "name": "Slack Notification Plugin",
  "description": "Send ETOP notifications to Slack channels with rich formatting",
  "version": "1.2.0",
  "author": "ETOP Team",
  "category": "notifications",
  "tags": ["slack", "messaging", "notifications"],
  "icon": "https://marketplace.etop.io/icons/slack.png",
  "screenshots": [...],
  "documentation": "https://marketplace.etop.io/docs/slack-notify",
  "repository": "https://github.com/etop/slack-notify",
  "license": "MIT",
  "downloads": 1250,
  "rating": 4.8,
  "reviews": 42,
  "verified": true,
  "featured": false,
  "pricing": "free",
  "compatibility": {
    "minPlatformVersion": "1.0.0",
    "maxPlatformVersion": "2.0.0"
  }
}
```

## 9.11 Plugin Versioning

| Aspect | Policy |
|--------|--------|
| **Versioning** | SemVer 2.0.0 |
| **Breaking changes** | Major version bump + migration guide |
| **New features** | Minor version bump |
| **Bug fixes** | Patch version bump |
| **Auto-update** | Configurable per-tenant |
| **Rollback** | Supported within 24 hours |
| **Compatibility** | Platform checks min/max version before install |
| **Migration** | Plugin provides migration script for major versions |

## 9.12 Plugin Development Kit (PDK)

The PDK includes:
- `ETOP.Plugin.SDK` NuGet package
- Template for new plugins (`dotnet new etop-plugin`)
- Sample plugins (reference implementations)
- Documentation and API reference
- Local sandbox environment for testing
- Plugin validator CLI tool
