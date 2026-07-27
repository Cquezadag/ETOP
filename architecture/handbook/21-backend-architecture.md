# Chapter 21 — Backend Architecture

## 21.1 Solution Structure

```
ETOP.sln
├── src/
│   ├── ETOP.Core/                          # Domain layer
│   │   ├── ETOP.Core.csproj
│   │   ├── Domain/
│   │   │   ├── Shared/
│   │   │   │   ├── Entity.cs
│   │   │   │   ├── AggregateRoot.cs
│   │   │   │   ├── ValueObject.cs
│   │   │   │   ├── DomainEvent.cs
│   │   │   │   └── DomainException.cs
│   │   │   ├── Devices/
│   │   │   ├── Alarms/
│   │   │   ├── Commands/
│   │   │   └── ...
│   │   └── Events/
│   │       ├── DeviceRegisteredEvent.cs
│   │       ├── AlarmRaisedEvent.cs
│   │       └── ...
│   │
│   ├── ETOP.Modules.IAM/                   # IAM Module
│   │   ├── ETOP.Modules.IAM.csproj
│   │   ├── API/
│   │   │   ├── IAMModuleApi.cs             # Public interface
│   │   │   ├── DTOs/
│   │   │   └── Events/
│   │   ├── Application/
│   │   │   ├── Commands/
│   │   │   │   ├── RegisterUserCommand.cs
│   │   │   │   ├── RegisterUserHandler.cs
│   │   │   │   └── ...
│   │   │   ├── Queries/
│   │   │   │   ├── GetUserQuery.cs
│   │   │   │   ├── GetUserHandler.cs
│   │   │   │   └── ...
│   │   │   └── EventHandlers/
│   │   ├── Domain/
│   │   │   ├── User.cs
│   │   │   ├── Role.cs
│   │   │   └── ...
│   │   ├── Infrastructure/
│   │   │   ├── Persistence/
│   │   │   │   ├── IAMDbContext.cs
│   │   │   │   ├── UserRepository.cs
│   │   │   │   └── Migrations/
│   │   │   └── External/
│   │   │       ├── LdapClient.cs
│   │   │       └── OidcClient.cs
│   │   └── Module.cs
│   │
│   ├── ETOP.Modules.Devices/               # Devices Module
│   ├── ETOP.Modules.Telemetry/             # Telemetry Module
│   ├── ETOP.Modules.Alarms/                # Alarms Module
│   ├── ETOP.Modules.Commands/              # Commands Module
│   ├── ETOP.Modules.Incidents/             # Incidents Module
│   ├── ETOP.Modules.Automation/            # Automation Module
│   ├── ETOP.Modules.Maps/                  # Maps Module
│   ├── ETOP.Modules.Notifications/         # Notifications Module
│   ├── ETOP.Modules.Reports/               # Reports Module
│   ├── ETOP.Modules.DigitalTwin/           # Digital Twin Module
│   ├── ETOP.Modules.Configuration/         # Configuration Module
│   ├── ETOP.Modules.Observability/         # Observability Module
│   ├── ETOP.Modules.AI/                    # AI Module
│   ├── ETOP.Modules.Plugins/               # Plugin Host Module
│   └── ETOP.Modules.Integrations/          # Integrations Module
│
├── src/
│   ├── ETOP.Infrastructure/                # Shared infrastructure
│   │   ├── ETOP.Infrastructure.csproj
│   │   ├── Persistence/
│   │   │   ├── ETOPDbContext.cs
│   │   │   ├── Interceptors/
│   │   │   │   ├── AuditingInterceptor.cs
│   │   │   │   ├── TenantInterceptor.cs
│   │   │   │   └── EventPublishingInterceptor.cs
│   │   │   └── Extensions/
│   │   ├── EventBus/
│   │   │   ├── InternalEventBus.cs
│   │   │   ├── RabbitMQEventBus.cs
│   │   │   └── EventBridge.cs
│   │   ├── Caching/
│   │   │   ├── RedisCache.cs
│   │   │   └── DistributedLock.cs
│   │   ├── Messaging/
│   │   │   └── RabbitMQConnection.cs
│   │   ├── FileStorage/
│   │   │   └── MinioFileStorage.cs
│   │   └── Search/
│   │       └── ElasticsearchClient.cs
│   │
│   ├── ETOP.AdapterHost/                   # Adapter host
│   │   ├── ETOP.AdapterHost.csproj
│   │   ├── Framework/
│   │   │   ├── IDeviceAdapter.cs
│   │   │   ├── AdapterRegistry.cs
│   │   │   ├── AdapterSandbox.cs
│   │   │   └── AdapterHealthCheck.cs
│   │   └── Adapters/
│   │       └── IsatPhone/
│   │
│   └── ETOP.Api/                           # ASP.NET Core host
│       ├── ETOP.Api.csproj
│       ├── Program.cs
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── Controllers/
│       ├── Middleware/
│       │   ├── ExceptionHandlingMiddleware.cs
│       │   ├── CorrelationIdMiddleware.cs
│       │   ├── AuditLoggingMiddleware.cs
│       │   └── RateLimitingMiddleware.cs
│       └── Modules/
│           └── ModuleRegistration.cs
│
└── tests/
    ├── ETOP.Core.Tests/
    ├── ETOP.Modules.IAM.Tests/
    ├── ETOP.Modules.Devices.Tests/
    ├── ETOP.IntegrationTests/
    └── ETOP.ArchitectureTests/
```

## 21.2 CQRS Pattern

### Command Side

```csharp
// Command
public record RegisterDeviceCommand : IRequest<Result<DeviceDto>>
{
    public string Name { get; init; }
    public string SerialNumber { get; init; }
    public string DeviceTypeId { get; init; }
    public Dictionary<string, object> Metadata { get; init; }
}

// Validator
public class RegisterDeviceCommandValidator : AbstractValidator<RegisterDeviceCommand>
{
    public RegisterDeviceCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
        RuleFor(x => x.SerialNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DeviceTypeId).NotEmpty();
    }
}

// Handler
public class RegisterDeviceHandler : IRequestHandler<RegisterDeviceCommand, Result<DeviceDto>>
{
    private readonly IDeviceRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;
    
    public async Task<Result<DeviceDto>> Handle(
        RegisterDeviceCommand request, CancellationToken ct)
    {
        // Business rule: check for duplicate serial number
        var existing = await _repository.GetBySerialNumberAsync(
            request.SerialNumber, _tenantContext.TenantId, ct);
        
        if (existing != null)
            return Result.Failure<DeviceDto>("Device.SerialNumber.Duplicate",
                $"Device with serial number {request.SerialNumber} already exists");
        
        // Create aggregate
        var device = Device.Register(
            _tenantContext.TenantId,
            request.Name,
            request.SerialNumber,
            request.DeviceTypeId,
            request.Metadata);
        
        // Persist
        await _repository.AddAsync(device, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        
        // Map to DTO
        return Result.Success(device.ToDto());
    }
}
```

### Query Side

```csharp
// Query
public record ListDevicesQuery : IRequest<Result<PagedResult<DeviceListItemDto>>>
{
    public DeviceStatus? Status { get; init; }
    public string? DeviceTypeId { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public string? SortBy { get; init; }
    public bool SortDescending { get; init; }
}

// Handler
public class ListDevicesHandler : IRequestHandler<ListDevicesQuery, Result<PagedResult<DeviceListItemDto>>>
{
    private readonly IDeviceReadRepository _readRepository;
    private readonly ITenantContext _tenantContext;
    
    public async Task<Result<PagedResult<DeviceListItemDto>>> Handle(
        ListDevicesQuery request, CancellationToken ct)
    {
        var result = await _readRepository.ListAsync(
            _tenantContext.TenantId,
            new DeviceFilter
            {
                Status = request.Status,
                DeviceTypeId = request.DeviceTypeId,
                Search = request.Search
            },
            request.Page,
            request.PageSize,
            request.SortBy,
            request.SortDescending,
            ct);
        
        return Result.Success(result);
    }
}
```

## 21.3 Middleware Pipeline

```csharp
// Program.cs
var app = builder.Build();

// Order matters!
app.UseMiddleware<ExceptionHandlingMiddleware>();     // 1. Global exception handling
app.UseMiddleware<CorrelationIdMiddleware>();          // 2. Correlation ID injection
app.UseMiddleware<AuditLoggingMiddleware>();           // 3. Audit logging
app.UseMiddleware<TenantResolutionMiddleware>();       // 4. Tenant context
app.UseMiddleware<RateLimitingMiddleware>();           // 5. Rate limiting

app.UseAuthentication();                              // 6. Authentication
app.UseAuthorization();                               // 7. Authorization

app.MapControllers();
app.MapHealthChecks();
app.MapMetrics();

app.Run();
```

## 21.4 Result Pattern

```csharp
public record Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }
    public string? ErrorCode { get; }
    
    public static Result<T> Success(T value) => new(true, value, null, null);
    public static Result<T> Failure(string code, string error) => new(false, default, error, code);
}

public record Result
{
    public bool IsSuccess { get; }
    public string? Error { get; }
    public string? ErrorCode { get; }
    
    public static Result Success() => new(true, null, null);
    public static Result Failure(string code, string error) => new(false, error, code);
}
```

## 21.5 Dependency Injection Registration

```csharp
// ModuleRegistration.cs
public static class ModuleRegistration
{
    public static IServiceCollection RegisterAllModules(this IServiceCollection services)
    {
        // Core infrastructure
        services.RegisterInfrastructure();
        
        // Modules
        services.RegisterModule<IAMModule>();
        services.RegisterModule<OrganizationsModule>();
        services.RegisterModule<DevicesModule>();
        services.RegisterModule<TelemetryModule>();
        services.RegisterModule<AlarmsModule>();
        services.RegisterModule<CommandsModule>();
        services.RegisterModule<IncidentsModule>();
        services.RegisterModule<AutomationModule>();
        services.RegisterModule<MapsModule>();
        services.RegisterModule<NotificationsModule>();
        services.RegisterModule<ReportsModule>();
        services.RegisterModule<DigitalTwinModule>();
        services.RegisterModule<ConfigurationModule>();
        services.RegisterModule<ObservabilityModule>();
        services.RegisterModule<AIModule>();
        services.RegisterModule<PluginsModule>();
        services.RegisterModule<IntegrationsModule>();
        
        return services;
    }
    
    private static IServiceCollection RegisterModule<T>(this IServiceCollection services) where T : IModule, new()
    {
        var module = new T();
        module.RegisterServices(services);
        return services;
    }
}
```

## 21.6 Error Handling

```csharp
// Exception hierarchy
public abstract class DomainException : Exception
{
    public string ErrorCode { get; }
    protected DomainException(string code, string message) : base(message) => ErrorCode = code;
}

public class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string entityType, object id)
        : base("ENTITY_NOT_FOUND", $"{entityType} with id {id} was not found") { }
}

public class BusinessRuleViolationException : DomainException
{
    public BusinessRuleViolationException(string rule, string message)
        : base("BUSINESS_RULE_VIOLATION", $"Rule '{rule}': {message}") { }
}

public class UnauthorizedOperationException : DomainException
{
    public UnauthorizedOperationException(string operation)
        : base("UNAUTHORIZED", $"Not authorized to perform operation: {operation}") { }
}

// Global exception handler
public class ExceptionHandlingMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (DomainException ex)
        {
            context.Response.StatusCode = ex switch
            {
                EntityNotFoundException => 404,
                BusinessRuleViolationException => 422,
                UnauthorizedOperationException => 403,
                _ => 400
            };
            
            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                error = new { code = ex.ErrorCode, message = ex.Message },
                traceId = Activity.Current?.Id
            });
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unhandled exception");
            context.Response.StatusCode = 500;
            
            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                error = new { code = "INTERNAL_ERROR", message = "An unexpected error occurred" },
                traceId = Activity.Current?.Id
            });
        }
    }
}
```
