# ADR-014: Container Orchestration Strategy by Phase

| Field | Value |
|-------|-------|
| Status | Accepted |
| Date | 2026-07-13 |
| Deciders | Architecture Review Board |
| Related RFC | RFC-009 |

## Context

Kubernetes was originally defined as the target orchestration platform from Phase 1. For a 3-5 person team building a modular monolith, Kubernetes operational complexity (cluster management, Helm charts, deployments, services, ingress, ConfigMaps, Secrets, RBAC) is premature.

## Decision

### Phased Orchestration Delivery

| Phase | Platform | Use Case |
|-------|----------|----------|
| Phase 1-2 | Docker Compose | Development, staging, initial production |
| Phase 3+ | Kubernetes | Production at scale |

### Docker Compose Requirements (Phase 1)

```yaml
# docker-compose.prod.yml — Minimum requirements
services:
  api:
    image: etop/api:${VERSION}
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/health/live"]
      interval: 30s
      timeout: 10s
      retries: 3
    restart: always
    deploy:
      resources:
        limits:
          cpus: '1.0'
          memory: 512M
      replicas: 2
    environment:
      - ConnectionStrings__DefaultConnection=${DB_CONNECTION}
      - Redis__Connection=${REDIS_CONNECTION}
```

### Migration Criteria to Kubernetes

| Criterion | Threshold | Action |
|-----------|-----------|--------|
| Tenants | > 100 | Evaluate migration |
| Concurrent users | > 500 | Evaluate migration |
| Deployment frequency | > 1/day | Evaluate migration |
| Availability requirement | > 99.9% | Require Kubernetes |
| Team size | > 8 engineers | Require Kubernetes |
| Need for auto-scaling | Yes | Require Kubernetes |
| Need for service mesh | Yes | Require Kubernetes |

### Helm Charts (Drafted in Phase 1)

Helm charts are drafted in Phase 1 (as documentation) but not deployed until Phase 3:

```
helm/
├── etop/
│   ├── Chart.yaml
│   ├── values.yaml
│   ├── templates/
│   │   ├── api-deployment.yaml
│   │   ├── api-service.yaml
│   │   ├── worker-deployment.yaml
│   │   ├── ingress.yaml
│   │   ├── configmap.yaml
│   │   └── secret.yaml
│   └── templates/_helpers.tpl
```

### Docker Images (Built from Phase 1)

All components are built as Docker images from Phase 1:

| Image | Base | Purpose |
|-------|------|---------|
| `etop/api` | `mcr.microsoft.com/dotnet/aspnet:8.0` | API server |
| `etop/worker` | `mcr.microsoft.com/dotnet/runtime:8.0` | Background worker |
| `etop/adapter-host` | `mcr.microsoft.com/dotnet/runtime:8.0` | Adapter host |
| `etop/webapp` | `nginx:alpine` | React SPA |

## Alternatives Considered

### Option A: Kubernetes from Phase 1 (Original)
- **Pros:** Production-ready from day 1; auto-scaling; rolling updates
- **Cons:** 80-120 hours setup; $2000-5000/month; complex for team size
- **Decision:** Rejected

### Option B: Docker Compose for Phase 1-2 ✅
- **Pros:** 8 hours setup; $500-1000/month; simple
- **Cons:** No auto-scaling; no rolling updates; manual scaling
- **Decision:** Accepted

### Option C: Docker Swarm
- **Pros:** Clustering with Docker; simpler than Kubernetes
- **Cons:** Community declining; fewer features than Kubernetes
- **Decision:** Rejected — Docker Compose sufficient; Kubernetes for Phase 3

## Consequences

### Positive
- 60-70% reduction in infrastructure costs ($18,000-48,000/year saved)
- 95% reduction in setup time (8 hours vs 80-120 hours)
- Simpler debugging (docker-compose logs)
- Local development identical to production
- Docker images built from Phase 1 (ready for Kubernetes)

### Negative
- No auto-scaling (manual scaling required)
- No rolling updates (blue-green manual)
- No self-healing (restart policy only)
- No namespace isolation

### Neutral
- Docker Compose configuration documented
- Helm charts drafted for Phase 3
- Migration procedure defined

## Compliance

- Docker Compose files maintained in repository
- Health checks required for all services
- Resource limits required for all services
- Docker images scanned with Trivy
- Helm charts reviewed quarterly
