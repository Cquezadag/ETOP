# Chapter 2 — Architectural Principles

Every principle below is **mandatory**. Deviations require an approved ADR with explicit justification.

## 2.1 API First

**Statement:** Every capability is exposed through a well-defined API before any UI or integration is built.

**Rationale:**
- Forces contract-first design
- Enables parallel development of frontend and backend
- Guarantees integrability from day one
- API becomes the product; UI is one of many consumers

**Implementation:**
- OpenAPI 3.1 specifications authored before implementation
- API review gate in every PR touching external contracts
- API versioning from v1; breaking changes require major version bump
- Contract testing between providers and consumers

## 2.2 Event Driven

**Statement:** All significant state changes are published as domain events. Modules communicate primarily through events, not direct method calls.

**Rationale:**
- Decouples producers from consumers
- Enables temporal decoupling (consumers can process later)
- Natural fit for observability (everything is an event)
- Supports audit trail and replay

**Implementation:**
- Internal event bus (in-process) for module communication
- External event bus (RabbitMQ/NATS) for cross-service events
- Every event carries: id, timestamp, tenant, aggregate, version, correlation ID
- Events are immutable and versioned

## 2.3 Plugin First

**Statement:** Core functionality that could be a plugin **must** be a plugin unless it is foundational infrastructure.

**Rationale:**
- Keeps the core small and maintainable
- Enables community contributions without core team bottleneck
- Allows customers to customize without forking
- Reduces blast radius of changes

**Implementation:**
- Plugin manifest defines capabilities, permissions, dependencies
- Plugins have lifecycle: install → enable → disable → uninstall
- Plugins can extend: UI, API, adapters, workflows, AI providers
- Sandbox execution for untrusted plugins

## 2.4 Adapter First

**Statement:** Device integration is always through an adapter. The core never contains device-specific logic.

**Rationale:**
- New devices are added by creating adapters, not modifying core
- Adapters can be developed, tested, and versioned independently
- Enables the adapter marketplace
- Prevents vendor-specific logic from contaminating domain model

**Implementation:**
- `DeviceAdapter` interface is the contract
- Each adapter runs in its own process or isolation boundary
- Adapter registry for discovery and lifecycle management
- Adapters publish events; core reacts to events

## 2.5 Cloud Native

**Statement:** The platform is designed for cloud deployment from inception, but must also support on-premise.

**Rationale:**
- Most enterprise customers are hybrid cloud
- Cloud-native patterns (containers, orchestration, auto-scaling) reduce operational cost
- On-premise is a deployment model, not an architectural compromise

**Implementation:**
- Container-first (Docker, OCI images)
- Kubernetes as the target orchestration plane
- Stateless services; state in managed data stores
- Configuration via environment variables and ConfigMaps
- Helm charts for deployment
- Operator pattern for complex stateful workloads

## 2.6 Security by Design

**Statement:** Security is not a layer; it is woven into every architectural decision.

**Rationale:**
- Telecom infrastructure is critical infrastructure
- Compliance requirements (SOC2, ISO 27001, GDPR)
- Zero-trust is the only viable model for multi-tenant SaaS

**Implementation:**
- Zero-trust: every request authenticated and authorized
- Encryption at rest and in transit (TLS 1.3, AES-256)
- Secrets never in code or config files; injected via Vault/KMS
- RBAC + ABAC for fine-grained access control
- Audit logging for every mutation
- Security scanning in CI/CD pipeline

## 2.7 Domain Driven Design

**Statement:** The software model reflects the telecom domain. Ubiquitous language is enforced in code, APIs, and documentation.

**Rationale:**
- Complex domains require structured modeling
- Prevents technical jargon from polluting business logic
- Bounded contexts prevent domain model pollution
- Aggregate boundaries enforce consistency

**Implementation:**
- Domain experts participate in event storming
- Aggregates are transaction boundaries
- Value objects enforce invariants
- Domain events capture state transitions
- Anti-corruption layers between bounded contexts

## 2.8 Clean Architecture / Hexagonal Architecture

**Statement:** Business logic is at the center. Infrastructure, UI, and external systems are plugins at the edges.

**Rationale:**
- Business rules are the most stable part of the system
- Infrastructure changes frequently (new DB, new queue, new API)
- Testability: business logic testable without infrastructure
- Replaceability: swap PostgreSQL for TimescaleDB without touching domain

**Implementation:**
- Layers: Domain → Application → Infrastructure → Presentation
- Dependencies point inward only
- Ports (interfaces) defined in domain/application layer
- Adapters (implementations) in infrastructure layer
- Dependency injection wires everything at composition root

## 2.9 SOLID

**Statement:** All code adheres to SOLID principles.

| Principle | Application |
|-----------|-------------|
| **S**ingle Responsibility | Each class/module has one reason to change |
| **O**pen/Closed | Extensions via plugins/adapters; core closed for modification |
| **L**iskov Substitution | Any adapter/plugin can substitute another conforming to the interface |
| **I**nterface Segregation | Small, focused interfaces; no fat contracts |
| **D**ependency Inversion | Depend on abstractions, never concretions |

## 2.10 Twelve-Factor App

**Statement:** The platform follows the twelve-factor methodology.

| Factor | ETOP Implementation |
|--------|---------------------|
| I. Codebase | One repo per service; monorepo acceptable for monolith phase |
| II. Dependencies | Explicit dependency declaration; no system-level assumptions |
| III. Config | Environment variables; no hardcoded config |
| IV. Backing Services | DB, cache, queue treated as attached resources |
| V. Build/Release/Run | Strict separation; immutable releases |
| VI. Processes | Stateless; sticky sessions via external store |
| VII. Port Binding | Self-contained; export services via port binding |
| VIII. Concurrency | Scale out via process model |
| IX. Disposability | Fast startup; graceful shutdown |
| X. Dev/Prod Parity | Minimal gap; use containers for consistency |
| XI. Logs | Treat logs as event streams |
| XII. Admin Processes | One-off tasks as separate processes |

## 2.11 Observability by Default

**Statement:** Every component emits structured telemetry without opt-in.

**Rationale:**
- A platform that monitors telecom must be exemplary at monitoring itself
- Debugging distributed systems requires rich telemetry
- Performance optimization requires baseline metrics

**Implementation:**
- OpenTelemetry SDK integrated at framework level
- Traces, metrics, and logs emitted by default
- Correlation IDs propagated across all boundaries
- Structured JSON logging
- Health check endpoints on every service

## 2.12 Infrastructure as Code

**Statement:** All infrastructure is defined in code and version-controlled.

**Rationale:**
- Reproducible deployments
- Audit trail for infrastructure changes
- Enables GitOps workflows
- Disaster recovery via rebuild

**Implementation:**
- Terraform for cloud resources
- Helm charts for Kubernetes deployments
- Ansible for configuration management
- All IaC in version control; reviewed like application code

## 2.13 Convention over Configuration

**Statement:** Sensible defaults reduce configuration surface area.

**Rationale:**
- Less configuration = fewer mistakes
- Faster onboarding for new developers
- Consistent patterns across the codebase

**Implementation:**
- Framework conventions for naming, routing, serialization
- Default values for all optional settings
- Configuration only required when deviating from convention
- Convention documentation is part of the handbook

## 2.14 Backward Compatibility

**Statement:** Existing APIs and contracts are never broken without a migration path.

**Rationale:**
- Enterprise customers depend on stable APIs
- Plugins depend on stable core contracts
- Breaking changes cascade through integrations

**Implementation:**
- API versioning with deprecation policy (minimum 12-month sunset)
- Event schema versioning with backward-compatible evolution
- Database migrations are additive-only (no destructive without dual-write)
- Feature flags for progressive rollouts

## 2.15 Extensibility First

**Statement:** Every subsystem is designed with extension points before implementation.

**Rationale:**
- Requirements will change; extension points are cheaper than rewrites
- Plugin developers need stable extension points
- Customers need customization without forking

**Implementation:**
- Strategy pattern for interchangeable behaviors
- Event hooks at lifecycle boundaries
- Configuration-driven feature toggles
- Template methods for overridable steps

## 2.16 Configuration over Compilation

**Statement:** Behavioral changes are driven by configuration, not code changes.

**Rationale:**
- Faster iteration cycles
- Non-developers can adjust behavior
- Reduces deployment frequency for behavioral changes

**Implementation:**
- YAML/JSON configuration for feature flags, thresholds, routing rules
- Dynamic configuration reload without restart
- Configuration versioning and rollback
- UI-driven configuration for operators
