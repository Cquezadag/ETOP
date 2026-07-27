# ADR-003: Modular Monolith over Microservices

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Chief Architect |
| Technical Story | ETOP Platform architecture style decision |

## Context

ETOP is a greenfield platform that will grow from a small team (3-5 engineers) to a larger team (15-20 engineers) over 3 years. The initial architecture must:

- Support rapid development in the first 6 months
- Allow future extraction of modules into microservices
- Minimize operational complexity during startup phase
- Enable clear module boundaries from day one
- Support both SaaS and on-premise deployment

The team has experience with both monolithic and microservice architectures.

## Decision

ETOP will start as a **Modular Monolith** with the following characteristics:

1. **Module per bounded context** — each domain is a separate .NET project
2. **Shared database** with schema-per-module isolation
3. **Internal event bus** for inter-module communication
4. **Public module interfaces** for explicit dependencies
5. **Architecture tests** enforcing module boundaries
6. **Clear extraction path** for converting modules to microservices

## Alternatives Considered

### Option A: Microservices from Day One
- **Description**: Each bounded context deployed as independent service
- **Pros**: Independent deployment, fault isolation, technology diversity, team autonomy
- **Cons**:
  - Operational overhead (service mesh, distributed tracing, service discovery)
  - Network latency between services (adds 1-10ms per hop)
  - Distributed transactions are complex (saga pattern required)
  - Debugging distributed systems is harder
  - Requires DevOps maturity (Kubernetes, monitoring, logging)
  - Premature optimization — current scale doesn't require it
  - Team too small to own multiple services

### Option B: Traditional Monolith
- **Description**: Single project, no module boundaries
- **Pros**: Maximum simplicity, fastest initial development
- **Cons**:
  - Tangled dependencies develop quickly
  - Difficult to extract services later
  - Poor testability (everything coupled)
  - Deployment risk (any change requires full redeploy)
  - Scaling limitations (must scale entire app)

### Option C: Serverless
- **Description**: AWS Lambda/Azure Functions as primary compute
- **Pros**: Auto-scaling, pay-per-use
- **Cons**:
  - Cold start latency (unacceptable for real-time telemetry)
  - Complex state management
  - Vendor lock-in
  - Unsuitable for WebSocket connections
  - Debugging difficulty

## Consequences

### Positive
- **Fast development**: No distributed systems complexity
- **Simple debugging**: Single process, single database
- **ACID transactions**: Cross-module consistency when needed
- **Low operational cost**: Single deployment unit
- **Clear extraction path**: Module boundaries already defined
- **Team productivity**: Focus on features, not infrastructure

### Negative
- **Single scaling unit**: Must scale entire app, not individual modules
- **Shared database**: Schema management required
- **Module coupling risk**: Must enforce boundaries with tests
- **Deployment coupling**: All modules deployed together
- **Technology lock-in**: Single runtime for all modules

### Neutral
- **Architecture tests required**: NetArchTest to enforce boundaries
- **Module interfaces mandatory**: Clear contracts between modules
- **Event-driven communication**: Required for loose coupling
- **Database schema discipline**: Schema-per-module enforced

## Extraction Path to Microservices

```
Phase 1-3: Modular Monolith
    │
    ├── Identify high-load modules
    ├── Identify modules with different scaling needs
    ├── Identify modules with different deployment cycles
    │
Phase 4-5: Selective Extraction
    │
    ├── Extract Telemetry module (high throughput)
    ├── Extract AI module (different technology needs)
    ├── Extract Workflow Engine (different scaling needs)
    │
    └── Keep remaining modules in monolith
```

### Extraction Criteria

| Criterion | Threshold | Action |
|-----------|-----------|--------|
| Module traffic | > 50% of total | Consider extraction |
| Module team size | > 5 engineers | Consider extraction |
| Different scaling needs | 10x difference | Extract |
| Different deployment cycle | > 2x frequency | Extract |
| Technology diversity need | Different runtime | Extract |
| Fault isolation need | Critical path | Extract |

## Compliance

- Architecture tests (NetArchTest) run in CI/CD
- Module boundaries enforced at build time
- Module interfaces reviewed in PRs
- Quarterly architecture review assesses extraction readiness
- ADR required for any cross-module direct dependency
