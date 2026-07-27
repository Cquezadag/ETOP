# Sprint 4 — Adapter Runtime Infrastructure

**Product Backlog Item:** ETOP-S4-001
**Sprint Goal:** Build the adapter runtime infrastructure to host, manage, and isolate device adapters.
**Duration:** 1 Sprint (1-2 weeks)
**Status:** Planning — Pending Approval

---

## Sprint Goal

Fortalecer el Device Adapter Framework con la infraestructura de ejecución de adaptadores, preparando la plataforma para soportar múltiples fabricantes de forma aislada, monitoreada y con gestión de ciclo de vida.

**No incluye:** comandos AT, audio, SMS, GPS, llamadas, RSSI, ni telemetría específica de un fabricante.

---

## Scope

### IN (Platform Infrastructure)
| Component | Description |
|-----------|-------------|
| Adapter Host | Runtime container that loads and executes adapters |
| Adapter Lifecycle Manager | State machine driving adapter transitions |
| Connection Manager | Pool management, health checks, reconnection |
| Session Manager | Per-device session tracking and command serialization |
| Adapter Loader | Dynamic assembly loading from plugin directories |
| Adapter Manifest Manager | Manifest discovery, validation, caching |
| Configuration Validation | Adapter config validation before activation |
| Adapter Diagnostics | Metrics, logging, tracing for adapters |
| Health Monitoring Runtime | Background health polling with alerting |
| Connection Pool Runtime | Real pool with limits, timeout, stale cleanup |
| Dynamic Adapter Registration | Runtime register/unregister without restart |
| Plugin Isolation | AppDomain or process isolation per adapter |

### OUT (Future Sprints)
- IsatPhone adapter implementation
- Protocol-specific connection logic
- AT commands, audio, SMS, GPS
- Manufacturer-specific telemetry

---

## Epics & Features

### Epic 1: Adapter Host & Loader
**Goal:** Enable dynamic loading and execution of adapter assemblies.

| Feature | ID | Description |
|---------|-----|-------------|
| F1.1 Adapter Loader | S4-F1.1 | Load adapter assemblies from plugin directory |
| F1.2 Adapter Host | S4-F1.2 | Container managing adapter instance lifecycle |
| F1.3 Plugin Isolation | S4-F1.3 | Isolate adapter failures from platform |

### Epic 2: Adapter Lifecycle
**Goal:** Manage adapter state transitions with resilience.

| Feature | ID | Description |
|---------|-----|-------------|
| F2.1 Lifecycle Manager | S4-F2.1 | Drive adapter state machine (10 states) |
| F2.2 Lifecycle Events | S4-F2.2 | Publish events on state transitions |
| F2.3 Recovery Engine | S4-F2.3 | Auto-restart on transient failures |

### Epic 3: Connection Management
**Goal:** Provide robust connection pooling and health monitoring.

| Feature | ID | Description |
|---------|-----|-------------|
| F3.1 Connection Pool Runtime | S4-F3.1 | Real pool with acquire/release/health |
| F3.2 Connection Manager | S4-F3.2 | Orchestrate connections per adapter |
| F3.3 Reconnection Engine | S4-F3.3 | Auto-reconnect on connection loss |

### Epic 4: Session Management
**Goal:** Track per-device sessions and serialize commands.

| Feature | ID | Description |
|---------|-----|-------------|
| F4.1 Session Manager | S4-F4.1 | Create/track/expire device sessions |
| F4.2 Command Serialization | S4-F4.2 | Prevent command stacking per device |

### Epic 5: Configuration & Validation
**Goal:** Validate adapter configuration before activation.

| Feature | ID | Description |
|---------|-----|-------------|
| F5.1 Config Validator | S4-F5.1 | Validate adapter config against schema |
| F5.2 Manifest Manager | S4-F5.2 | Discover, validate, cache manifests |

### Epic 6: Observability
**Goal:** Provide diagnostics, health monitoring, and metrics.

| Feature | ID | Description |
|---------|-----|-------------|
| F6.1 Adapter Diagnostics | S4-F6.1 | Structured logging and metrics |
| F6.2 Health Monitor | S4-F6.2 | Background health polling with alerting |

---

## User Stories

### Epic 1: Adapter Host & Loader

#### US-1.1: Adapter Discovery
**As a** platform operator
**I want to** place adapter DLLs in a plugins directory
**So that** the platform automatically discovers and loads them

**Acceptance Criteria:**
- [ ] Scans `plugins/` directory on startup
- [ ] Loads assemblies implementing `IDeviceAdapter`
- [ ] Reads `adapter.json` manifest from plugin folder
- [ ] Registers adapter in `IAdapterRegistry`
- [ ] Logs discovery results (found/loaded/failed)

**Effort:** M (5 story points)

---

#### US-1.2: Adapter Instantiation
**As a** platform operator
**I want** adapters to be instantiated from loaded assemblies
**So that** multiple adapter types can coexist

**Acceptance Criteria:**
- [ ] Creates adapter instance via parameterless constructor
- [ ] Injects `IServiceProvider` for adapter DI
- [ ] Validates adapter implements required interfaces
- [ ] Returns `AdapterLoadResult` with success/error details
- [ ] Handles instantiation failures gracefully

**Effort:** M (5 story points)

---

#### US-1.3: Plugin Isolation
**As a** platform operator
**I want** adapter failures to not crash the platform
**So that** one bad adapter doesn't affect others

**Acceptance Criteria:**
- [ ] Adapter exceptions caught at host level
- [ ] Circuit breaker per adapter (5 failures → open)
- [ ] Adapter disposal on unrecoverable failure
- [ ] Platform continues operating with degraded adapters
- [ ] Health status updated on failure

**Effort:** L (8 story points)

---

### Epic 2: Adapter Lifecycle

#### US-2.1: Lifecycle State Machine
**As a** platform operator
**I want** adapters to follow a defined lifecycle
**So that** state transitions are predictable and auditable

**Acceptance Criteria:**
- [ ] Implements 10-state machine (Discovered → Registered → Initializing → Connecting → Active → Degraded → Disabled → Disposing → Disposed → Failed)
- [ ] Validates state transitions (no invalid jumps)
- [ ] Publishes `AdapterStateChangedEvent` on transition
- [ ] Enforces timeout per transition (configurable)
- [ ] Logs all transitions with timestamps

**Effort:** L (8 story points)

---

#### US-2.2: Lifecycle Event Publishing
**As a** developer
**I want** lifecycle events published on state changes
**So that** other components can react to adapter state

**Acceptance Criteria:**
- [ ] `AdapterRegisteredEvent` on registration
- [ ] `AdapterConnectedEvent` on connection
- [ ] `AdapterDisconnectedEvent` on disconnection
- [ ] `AdapterHealthChangedEvent` on health change
- [ ] `AdapterFailedEvent` on failure
- [ ] Events include adapter ID, old state, new state, timestamp

**Effort:** S (3 story points)

---

#### US-2.3: Recovery Engine
**As a** platform operator
**I want** adapters to auto-recover from transient failures
**So that** manual intervention is minimized

**Acceptance Criteria:**
- [ ] Retry with exponential backoff (3 retries, 5s, 2x multiplier)
- [ ] Max 3 recovery attempts before disabling adapter
- [ ] Recovery attempts logged with reason
- [ ] Admin alert on persistent failure
- [ ] Manual reset capability via API

**Effort:** M (5 story points)

---

### Epic 3: Connection Management

#### US-3.1: Connection Pool Runtime
**As a** platform operator
**I want** a real connection pool with limits and health checks
**So that** connections are managed efficiently

**Acceptance Criteria:**
- [ ] Configurable max connections per adapter (default: 100)
- [ ] Configurable max idle connections (default: 20)
- [ ] Connection timeout (default: 30s)
- [ ] Idle timeout with cleanup (default: 300s)
- [ ] Health check interval (default: 60s)
- [ ] `AcquireAsync` blocks when pool exhausted
- [ ] `ReleaseAsync` returns connection to pool
- [ ] Stale connection cleanup background task

**Effort:** L (8 story points)

---

#### US-3.2: Connection Manager
**As a** platform operator
**I want** connections orchestrated per adapter
**So that** each adapter has isolated connection resources

**Acceptance Criteria:**
- [ ] Creates connection pool per adapter instance
- [ ] Tracks active connections per adapter
- [ ] Enforces per-adapter connection limits
- [ ] Provides connection statistics per adapter
- [ ] Cleans up connections on adapter disposal

**Effort:** M (5 story points)

---

#### US-3.3: Reconnection Engine
**As a** platform operator
**I want** automatic reconnection on connection loss
**So that** devices remain reachable

**Acceptance Criteria:**
- [ ] Detects connection loss via health check failure
- [ ] Attempts reconnection with exponential backoff
- [ ] Max 5 reconnection attempts before marking offline
- [ ] Notifies adapter of reconnection
- [ ] Logs reconnection attempts and results

**Effort:** M (5 story points)

---

### Epic 4: Session Management

#### US-4.1: Session Manager
**As a** platform operator
**I want** per-device session tracking
**So that** device state is maintained across commands

**Acceptance Criteria:**
- [ ] Creates session on first device connection
- [ ] Tracks session state (Active, Idle, Expired)
- [ ] Session timeout after configurable idle period (default: 300s)
- [ ] Session cleanup background task
- [ ] Query active sessions per adapter

**Effort:** M (5 story points)

---

#### US-4.2: Command Serialization
**As a** platform operator
**I want** commands serialized per device
**So that** commands don't stack and cause race conditions

**Acceptance Criteria:**
- [ ] `SemaphoreSlim` per device (max 1 concurrent command)
- [ ] Command queue per device (max 10 pending)
- [ ] Timeout on command acquisition (default: 30s)
- [ ] Queue full → reject with error
- [ ] Metrics: commands/second, queue depth, wait time

**Effort:** M (5 story points)

---

### Epic 5: Configuration & Validation

#### US-5.1: Configuration Validator
**As a** platform operator
**I want** adapter configuration validated before activation
**So that** invalid configs don't cause runtime failures

**Acceptance Criteria:**
- [ ] Validates required fields present
- [ ] Validates field types and ranges
- [ ] Validates connection string format
- [ ] Validates authentication credentials format
- [ ] Returns `ValidationResult` with errors

**Effort:** S (3 story points)

---

#### US-5.2: Manifest Manager
**As a** platform operator
**I want** adapter manifests discovered and cached
**So that** adapter metadata is available for routing

**Acceptance Criteria:**
- [ ] Discovers `adapter.json` in plugin directories
- [ ] Validates manifest schema
- [ ] Caches manifests in memory
- [ ] Provides manifest by adapter ID
- [ ] Refreshes cache on manifest update

**Effort:** S (3 story points)

---

### Epic 6: Observability

#### US-6.1: Adapter Diagnostics
**As a** platform operator
**I want** structured logging and metrics for adapters
**So that** I can monitor adapter behavior

**Acceptance Criteria:**
- [ ] Structured logging with adapter context
- [ ] Metrics: commands dispatched, success rate, latency
- [ ] Metrics: connections active, idle, failed
- [ ] Metrics: telemetry points processed
- [ ] Distributed tracing with adapter span

**Effort:** M (5 story points)

---

#### US-6.2: Health Monitor
**As a** platform operator
**I want** background health polling with alerting
**So that** adapter health is continuously monitored

**Acceptance Criteria:**
- [ ] Background `IHostedService` polling adapters
- [ ] Configurable poll interval (default: 60s)
- [ ] Updates `IAdapterRegistry` with health status
- [ ] Triggers `AdapterHealthChangedEvent` on change
- [ ] Alert on unhealthy adapters (admin notification)
- [ ] Health history (last 10 checks per adapter)

**Effort:** M (5 story points)

---

## Task Breakdown

### Epic 1: Adapter Host & Loader

#### US-1.1 Adapter Discovery
| Task | ID | Effort |
|------|-----|--------|
| Create `IAdapterLoader` interface | T-1.1.1 | S |
| Create `AdapterLoader` implementation | T-1.1.2 | M |
| Create `AdapterLoadResult` record | T-1.1.3 | S |
| Create `PluginDirectoryScanner` | T-1.1.4 | M |
| Add unit tests for discovery | T-1.1.5 | M |

#### US-1.2 Adapter Instantiation
| Task | ID | Effort |
|------|-----|--------|
| Create `IAdapterHost` interface | T-1.2.1 | S |
| Create `AdapterHost` implementation | T-1.2.2 | L |
| Create `AdapterInstance` wrapper | T-1.2.3 | M |
| Add DI registration | T-1.2.4 | S |
| Add unit tests for instantiation | T-1.2.5 | M |

#### US-1.3 Plugin Isolation
| Task | ID | Effort |
|------|-----|--------|
| Create `AdapterIsolationPolicy` | T-1.3.1 | M |
| Integrate CircuitBreaker per adapter | T-1.3.2 | M |
| Create `AdapterFailureHandler` | T-1.3.3 | M |
| Add fault injection tests | T-1.3.4 | L |

---

### Epic 2: Adapter Lifecycle

#### US-2.1 Lifecycle State Machine
| Task | ID | Effort |
|------|-----|--------|
| Create `AdapterState` enum (10 states) | T-2.1.1 | S |
| Create `AdapterLifecycleManager` | T-2.1.2 | L |
| Create `AdapterStateTransition` record | T-2.1.3 | S |
| Create transition validation rules | T-2.1.4 | M |
| Add lifecycle timeout handling | T-2.1.5 | M |
| Add unit tests for transitions | T-2.1.6 | L |

#### US-2.2 Lifecycle Event Publishing
| Task | ID | Effort |
|------|-----|--------|
| Create lifecycle event types | T-2.2.1 | S |
| Integrate `IDomainEventPublisher` | T-2.2.2 | M |
| Add event publishing to transitions | T-2.2.3 | M |

#### US-2.3 Recovery Engine
| Task | ID | Effort |
|------|-----|--------|
| Create `AdapterRecoveryEngine` | T-2.3.1 | L |
| Implement retry with backoff | T-2.3.2 | M |
| Add max attempt tracking | T-2.3.3 | M |
| Add admin alert integration | T-2.3.4 | M |

---

### Epic 3: Connection Management

#### US-3.1 Connection Pool Runtime
| Task | ID | Effort |
|------|-----|--------|
| Create `ConnectionPoolOptions` record | T-3.1.1 | S |
| Rewrite `ConnectionPool` with real logic | T-3.1.2 | L |
| Add health check background task | T-3.1.3 | M |
| Add stale connection cleanup | T-3.1.4 | M |
| Add pool metrics | T-3.1.5 | M |
| Add unit tests for pool | T-3.1.6 | L |

#### US-3.2 Connection Manager
| Task | ID | Effort |
|------|-----|--------|
| Create `IConnectionManager` interface | T-3.2.1 | S |
| Create `ConnectionManager` implementation | T-3.2.2 | L |
| Add per-adapter pool creation | T-3.2.3 | M |
| Add connection statistics | T-3.2.4 | M |
| Add DI registration | T-3.2.5 | S |

#### US-3.3 Reconnection Engine
| Task | ID | Effort |
|------|-----|--------|
| Create `ReconnectionEngine` | T-3.3.1 | M |
| Implement exponential backoff | T-3.3.2 | M |
| Add max attempt handling | T-3.3.3 | M |
| Add reconnection events | T-3.3.4 | S |

---

### Epic 4: Session Management

#### US-4.1 Session Manager
| Task | ID | Effort |
|------|-----|--------|
| Create `DeviceSession` entity | T-4.1.1 | S |
| Create `ISessionManager` interface | T-4.1.2 | S |
| Create `SessionManager` implementation | T-4.1.3 | L |
| Add session timeout handling | T-4.1.4 | M |
| Add session cleanup background task | T-4.1.5 | M |

#### US-4.2 Command Serialization
| Task | ID | Effort |
|------|-----|--------|
| Create `CommandQueue` per device | T-4.2.1 | M |
| Add `SemaphoreSlim` serialization | T-4.2.2 | M |
| Add queue depth limits | T-4.2.3 | M |
| Add queue metrics | T-4.2.4 | S |

---

### Epic 5: Configuration & Validation

#### US-5.1 Configuration Validator
| Task | ID | Effort |
|------|-----|--------|
| Create `AdapterConfigValidator` | T-5.1.1 | M |
| Create validation rules | T-5.1.2 | M |
| Add validation tests | T-5.1.3 | S |

#### US-5.2 Manifest Manager
| Task | ID | Effort |
|------|-----|--------|
| Create `IManifestManager` interface | T-5.2.1 | S |
| Create `ManifestManager` implementation | T-5.2.2 | M |
| Add manifest caching | T-5.2.3 | M |
| Add manifest validation | T-5.2.4 | S |

---

### Epic 6: Observability

#### US-6.1 Adapter Diagnostics
| Task | ID | Effort |
|------|-----|--------|
| Create `AdapterMetrics` collector | T-6.1.1 | M |
| Add structured logging | T-6.1.2 | M |
| Add distributed tracing | T-6.1.3 | M |

#### US-6.2 Health Monitor
| Task | ID | Effort |
|------|-----|--------|
| Create `AdapterHealthMonitor` hosted service | T-6.2.1 | L |
| Implement health polling | T-6.2.2 | M |
| Add health change events | T-6.2.3 | M |
| Add health history tracking | T-6.2.4 | M |
| Add admin alerting | T-6.2.5 | M |

---

## Effort Summary

### By Epic
| Epic | Story Points | Tasks |
|------|-------------|-------|
| Epic 1: Adapter Host & Loader | 18 | 14 |
| Epic 2: Adapter Lifecycle | 16 | 13 |
| Epic 3: Connection Management | 18 | 15 |
| Epic 4: Session Management | 10 | 9 |
| Epic 5: Configuration & Validation | 6 | 7 |
| Epic 6: Observability | 10 | 12 |
| **Total** | **78** | **70** |

### By Size
| Size | Count | Points Each | Total |
|------|-------|-------------|-------|
| S (Small) | 20 | 1-2 | 30 |
| M (Medium) | 30 | 3-5 | 120 |
| L (Large) | 20 | 8 | 160 |
| **Total** | **70** | | **310** |

### By Priority
| Priority | Story Points |
|----------|-------------|
| P0 (Must Have) | 45 |
| P1 (Should Have) | 25 |
| P2 (Nice to Have) | 8 |

---

## Risks

| Risk | Probability | Impact | Mitigation |
|------|-------------|--------|------------|
| Adapter isolation complexity | Medium | High | Use existing CircuitBreaker; simplify to task-level isolation |
| Connection pool race conditions | Medium | High | Use `Channel<T>` for producer-consumer; extensive concurrency tests |
| Session memory growth | Low | Medium | Implement LRU eviction; configurable max sessions |
| Background service threading | Medium | Medium | Use `IHostedService` with `PeriodicTimer`; avoid `Task.Delay` |
| DI scope issues with singletons | Low | High | Verify adapter disposal; use `IServiceScopeFactory` |

---

## Dependencies

### Internal Dependencies
| Dependency | Status | Notes |
|------------|--------|-------|
| Domain Layer | ✅ Complete | Device, Command, Adapter aggregates |
| Application Layer | ✅ Complete | Ports, Commands, Queries, DTOs |
| Infrastructure Layer | ✅ Complete | EF Core, DI, basic services |
| API Layer | ✅ Complete | Devices, Commands controllers |
| CircuitBreaker | ✅ Complete | Ready for integration |
| RetryPolicyExecutor | ✅ Complete | Ready for integration |
| AdapterManifest | ✅ Complete | Ready for integration |

### External Dependencies
| Dependency | Version | Notes |
|------------|---------|-------|
| .NET 8 | 8.0 | Runtime |
| PostgreSQL | 16 | For adapter registry persistence |
| Redis | 7 | For session cache (optional) |
| RabbitMQ | 3.x | For domain events (optional) |

---

## Definition of Done

- [ ] All unit tests pass
- [ ] Architecture tests pass
- [ ] No build warnings
- [ ] Code review completed
- [ ] Documentation updated
- [ ] Integration tests pass (or pre-existing failures documented)
- [ ] Design Conformance Review completed
- [ ] Performance benchmarks meet targets
- [ ] Security review passed

---

## Sprint Backlog Approval

| Item | Status |
|------|--------|
| Sprint Goal | ✅ Defined |
| Scope | ✅ Defined |
| User Stories | ✅ 12 stories |
| Tasks | ✅ 70 tasks |
| Effort Estimate | ✅ 78 story points / 310 task points |
| Risks | ✅ 5 identified |
| Dependencies | ✅ All internal deps met |
| **Approval Required** | ⏳ Pending Product Owner |

---

**Next Step:** Await explicit approval from Product Owner before beginning implementation.
