# Chapter 22 — Coding Standards

## 22.1 General Principles

| Principle | Description |
|-----------|-------------|
| **Clarity over cleverness** | Write code that others can understand |
| **Consistency** | Follow established patterns in the codebase |
| **Minimal complexity** | Simplest solution that works is the best |
| **Boy Scout Rule** | Leave code better than you found it |
| **Fail fast** | Validate early, throw meaningful exceptions |
| **Immutability** | Prefer immutable types and values |

## 22.2 Naming Conventions

### C# Naming

| Element | Convention | Example |
|---------|-----------|---------|
| **Classes/Records** | PascalCase | `DeviceService`, `RegisterDeviceCommand` |
| **Interfaces** | PascalCase with `I` prefix | `IDeviceRepository`, `IEventBus` |
| **Methods** | PascalCase | `GetByIdAsync`, `PublishEventAsync` |
| **Properties** | PascalCase | `DeviceId`, `CreatedAt` |
| **Parameters** | camelCase | `deviceId`, `cancellationToken` |
| **Local variables** | camelCase | `deviceStatus`, `result` |
| **Private fields** | camelCase with `_` prefix | `_repository`, `_unitOfWork` |
| **Constants** | PascalCase | `MaxRetryCount`, `DefaultPageSize` |
| **Enums** | PascalCase | `DeviceStatus.Online` |
| **Events** | PascalCase + `Event` suffix | `DeviceRegisteredEvent` |
| **DTOs** | PascalCase + `Dto` suffix | `DeviceDto`, `AlarmDto` |
| **Commands** | PascalCase + `Command` suffix | `RegisterDeviceCommand` |
| **Queries** | PascalCase + `Query` suffix | `ListDevicesQuery` |
| **Handlers** | PascalCase + `Handler` suffix | `RegisterDeviceHandler` |

### TypeScript Naming

| Element | Convention | Example |
|---------|-----------|---------|
| **Interfaces** | PascalCase (no `I` prefix) | `Device`, `AlarmFilter` |
| **Types** | PascalCase | `DeviceStatus`, `TelemetryPoint` |
| **Functions** | camelCase | `getDeviceById`, `formatDate` |
| **Components** | PascalCase | `DeviceCard`, `AlarmList` |
| **Hooks** | camelCase with `use` prefix | `useDevice`, `useAlarmSubscription` |
| **Constants** | UPPER_SNAKE_CASE | `API_BASE_URL`, `MAX_PAGE_SIZE` |
| **Variables** | camelCase | `deviceStatus`, `isLoading` |
| **Files** | kebab-case | `device-card.tsx`, `alarm-list.ts` |
| **CSS classes** | BEM or utility-first | `device-card__title`, `flex items-center` |

### SQL Naming

| Element | Convention | Example |
|---------|-----------|---------|
| **Tables** | snake_case, plural | `devices`, `alarm_rules` |
| **Columns** | snake_case | `device_id`, `created_at` |
| **Indexes** | `idx_{table}_{columns}` | `idx_devices_tenant_id` |
| **Foreign keys** | `fk_{table}_{referenced}` | `fk_devices_tenant_id` |
| **Schemas** | snake_case, singular | `devices`, `alarms` |

## 22.3 Comments

```csharp
// GOOD: Explain WHY, not WHAT
// We retry 3 times because the device may be temporarily unreachable
// during satellite handover (typically 30-60 seconds)
const int MaxRetries = 3;

// BAD: Redundant comment that restates the code
// Set max retries to 3
const int MaxRetries = 3;

/// <summary>
/// Registers a new device in the platform and publishes a DeviceRegisteredEvent.
/// </summary>
/// <param name="tenantId">The tenant that owns this device.</param>
/// <param name="name">Human-readable device name.</param>
/// <param name="serialNumber">Manufacturer serial number (unique per tenant).</param>
/// <param name="deviceTypeId">Reference to the device type definition.</param>
/// <returns>The newly created device aggregate.</returns>
public static Device Register(
    TenantId tenantId,
    NonEmptyString name,
    SerialNumber serialNumber,
    DeviceTypeId deviceTypeId)
{
    // Business rule: serial number must be unique within a tenant
    // This is enforced at the repository level, not here
    var device = new Device
    {
        Id = new DeviceId(Guid.NewGuid()),
        TenantId = tenantId,
        Name = name,
        SerialNumber = serialNumber,
        DeviceTypeId = deviceTypeId,
        Status = DeviceStatus.Registered,
        HealthScore = HealthScore.Zero,
        RegisteredAt = Instant.UtcNow()
    };
    
    // Domain event for other modules to react to
    device.AddDomainEvent(new DeviceRegisteredEvent
    {
        DeviceId = device.Id,
        TenantId = tenantId,
        DeviceTypeId = deviceTypeId
    });
    
    return device;
}
```

## 22.4 Testing Standards

### Unit Tests

```csharp
public class RegisterDeviceHandlerTests
{
    private readonly Mock<IDeviceRepository> _repositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly RegisterDeviceHandler _handler;
    
    public RegisterDeviceHandlerTests()
    {
        _repositoryMock = new Mock<IDeviceRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _tenantContextMock = new Mock<ITenantContext>();
        _handler = new RegisterDeviceHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, _tenantContextMock.Object);
    }
    
    [Fact]
    public async Task Handle_WithValidCommand_ReturnsSuccess()
    {
        // Arrange
        var command = new RegisterDeviceCommand
        {
            Name = "ISAT-001",
            SerialNumber = "SN-12345",
            DeviceTypeId = "isatphone-pro"
        };
        
        _tenantContextMock.Setup(x => x.TenantId).Returns(new TenantId("tenant-1"));
        _repositoryMock.Setup(x => x.GetBySerialNumberAsync(It.IsAny<string>(), It.IsAny<TenantId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Device?)null);
        
        // Act
        var result = await _handler.Handle(command, CancellationToken.None);
        
        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("ISAT-001", result.Value.Name);
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<Device>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
    
    [Fact]
    public async Task Handle_WithDuplicateSerialNumber_ReturnsFailure()
    {
        // Arrange
        var command = new RegisterDeviceCommand
        {
            Name = "ISAT-001",
            SerialNumber = "SN-12345",
            DeviceTypeId = "isatphone-pro"
        };
        
        var existingDevice = Device.Register(
            new TenantId("tenant-1"), "Existing", "SN-12345", "isatphone-pro");
        
        _tenantContextMock.Setup(x => x.TenantId).Returns(new TenantId("tenant-1"));
        _repositoryMock.Setup(x => x.GetBySerialNumberAsync(It.IsAny<string>(), It.IsAny<TenantId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingDevice);
        
        // Act
        var result = await _handler.Handle(command, CancellationToken.None);
        
        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Device.SerialNumber.Duplicate", result.ErrorCode);
    }
}
```

### Integration Tests

```csharp
public class DevicesApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    
    public DevicesApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Override with test database
                services.AddDbContext<DevicesDbContext>(options =>
                    options.UseInMemoryDatabase("TestDb"));
            });
        });
        _client = _factory.CreateClient();
    }
    
    [Fact]
    public async Task GetDevices_ReturnsOkWithDevices()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/devices");
        
        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<PagedResult<DeviceListItemDto>>(content);
        Assert.NotNull(result);
    }
}
```

## 22.5 Logging Standards

```csharp
// Structured logging with correct levels
public async Task<Device> RegisterDeviceAsync(RegisterDeviceCommand cmd, CancellationToken ct)
{
    _logger.LogInformation("Registering device {SerialNumber} for tenant {TenantId}",
        cmd.SerialNumber, _tenantContext.TenantId);
    
    try
    {
        var device = Device.Register(
            _tenantContext.TenantId,
            cmd.Name,
            cmd.SerialNumber,
            cmd.DeviceTypeId,
            cmd.Metadata);
        
        await _repository.AddAsync(device, ct);
        
        _logger.LogInformation("Device {DeviceId} registered successfully", device.Id);
        
        return device;
    }
    catch (BusinessRuleViolationException ex)
    {
        _logger.LogWarning(ex, "Failed to register device {SerialNumber}: {Rule}",
            cmd.SerialNumber, ex.ErrorCode);
        throw;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Unexpected error registering device {SerialNumber}",
            cmd.SerialNumber);
        throw;
    }
}
```

## 22.6 API Standards

### REST Naming

| Resource | Plural | Correct |
|----------|--------|---------|
| Collection | Yes | `/api/v1/devices` |
| Single item | — | `/api/v1/devices/{id}` |
| Sub-resource | Yes | `/api/v1/devices/{id}/alarms` |
| Actions | Verb | `/api/v1/commands/{id}/retry` |

### Request/Response Standards

```csharp
// Always use records for DTOs
public record DeviceDto
{
    public Guid Id { get; init; }
    public string Name { get; init; }
    public string SerialNumber { get; init; }
    public string Status { get; init; }
    public int HealthScore { get; init; }
    public DateTime CreatedAt { get; init; }
}

// Always use async suffix for async methods
public interface IDeviceService
{
    Task<DeviceDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<DeviceDto>> ListAsync(CancellationToken ct);
}
```

## 22.7 Exception Standards

| Exception Type | When to Use | HTTP Status |
|---------------|-------------|-------------|
| `EntityNotFoundException` | Resource not found | 404 |
| `BusinessRuleViolationException` | Business rule violated | 422 |
| `UnauthorizedOperationException` | Insufficient permissions | 403 |
| `ValidationException` | Input validation failed | 400 |
| `ConflictException` | Resource conflict (duplicate) | 409 |
| `RateLimitExceededException` | Rate limit exceeded | 429 |
| `ExternalServiceException` | External dependency failed | 502 |

## 22.8 Git Commit Standards

### Format

```
<type>(<scope>): <subject>

<body>

<footer>
```

### Types

| Type | Description |
|------|-------------|
| `feat` | New feature |
| `fix` | Bug fix |
| `docs` | Documentation |
| `style` | Formatting (no code change) |
| `refactor` | Code restructuring |
| `test` | Adding/updating tests |
| `chore` | Build, CI, dependencies |
| `perf` | Performance improvement |
| `arch` | Architecture changes |

### Examples

```
feat(devices): add bulk device registration endpoint

Implements POST /api/v1/devices/bulk for registering multiple devices
in a single request. Supports up to 100 devices per request.

Closes #123

---

fix(alarms): correct alarm correlation time window

The correlation engine was using a 10-minute window instead of 5 minutes
as specified in the requirements.

Fixes #456
```
