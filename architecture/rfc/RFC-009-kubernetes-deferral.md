# RFC-009: Kubernetes Deferral to Phase 2

| Field | Value |
|-------|-------|
| RFC ID | RFC-009 |
| Status | Proposed |
| Date | 2026-07-13 |
| Author | Architecture Review Board |
| Related ADR | ADR-001 (Initial Architecture Decisions) |
| Related Finding | H-01, H-53 |

---

## Problema

Kubernetes se define como target de orquestación desde Phase 1 pero la complejidad operativa (cluster management, Helm charts, deployments, services, ingress, ConfigMaps, Secrets) es excesiva para un equipo pequeño en fase de construcción del core.

## Contexto

### Infraestructura Actualmente Requerida

| Componente | Pods Mínimos | RAM | CPU |
|-----------|-------------|-----|-----|
| API Server | 2 | 2GB | 1 vCPU |
| Worker Process | 2 | 2GB | 1 vCPU |
| Adapter Host | 1 | 1GB | 0.5 vCPU |
| PostgreSQL | 1 | 4GB | 2 vCPU |
| Redis | 3 (cluster) | 3GB | 1.5 vCPU |
| RabbitMQ | 3 (cluster) | 3GB | 1.5 vCPU |
| MinIO | 1 | 1GB | 0.5 vCPU |
| Elasticsearch | 3 | 12GB | 6 vCPU |
| MQTT Broker | 1 | 0.5GB | 0.25 vCPU |
| Ingress | 1 | 0.5GB | 0.25 vCPU |
| **Total** | **18 pods** | **30GB** | **14.5 vCPU** |

**Costo estimado en cloud:** $2,000-5,000/mes

### Complejidad Kubernetes

- Cluster management (upgrade, node management)
- Helm charts (templates, values, dependencies)
- Deployment strategy (rolling update, blue-green)
- Service discovery (CoreDNS, Services)
- Ingress management (TLS, routing)
- ConfigMap/Secret management
- RBAC para el cluster
- Monitoring del cluster (Prometheus Operator)
- Logging del cluster (Fluentd/Fluentbit)
- Storage (PersistentVolumes, StorageClasses)

## Motivación

1. **Complejidad** — Kubernetes tiene learning curve significativo
2. **Costo** — 18 pods mínimo es caro para Phase 1
3. **Alternativa** — Docker Compose es suficiente para Phase 1
4. **Velocidad** — Docker Compose se configura en horas, no semanas

## Alternativas Evaluadas

### Opción A: Kubernetes desde Phase 1 (actual)
- **Descripción:** Helm charts, deployments, services desde el inicio
- **Pros:** Production-ready desde el día 1; auto-scaling
- **Contras:** Complejidad excesiva; costo alto; learning curve

### Opción B: Docker Compose para Phase 1-2 ✅ Recomendada
- **Descripción:** Docker Compose para desarrollo, staging, y production inicial
- **Pros:** Simple; rápido de configurar; bajo costo
- **Contras:** Sin auto-scaling; sin self-healing; sin rolling updates

### Opción C: Docker Swarm
- **Descripción:** Docker Swarm para clustering simple
- **Pros:** Más simple que Kubernetes; clustering básico
- **Contras:** Comunidad reduciéndose; menos features que K8s

## Docker Compose — Configuración

```yaml
# docker-compose.prod.yml
version: '3.8'
services:
  api:
    image: etop/api:${VERSION}
    deploy:
      replicas: 2
    depends_on:
      - postgresql
      - redis
      - rabbitmq
  
  worker:
    image: etop/worker:${VERSION}
    deploy:
      replicas: 1
  
  adapter-host:
    image: etop/adapter-host:${VERSION}
    deploy:
      replicas: 1
  
  postgresql:
    image: timescale/timescaledb:latest-pg16
    volumes:
      - pgdata:/var/lib/postgresql/data
  
  redis:
    image: redis:7-alpine
    volumes:
      - redisdata:/data
  
  rabbitmq:
    image: rabbitmq:3.13-management-alpine
  
  minio:
    image: minio/minio
  
  mosquitto:
    image: eclipse-mosquitto

volumes:
  pgdata:
  redisdata:
```

### Deployment con Docker Compose

```bash
# Deploy
VERSION=1.0.0 docker-compose -f docker-compose.prod.yml up -d

# Update
VERSION=1.0.1 docker-compose -f docker-compose.prod.yml up -d --no-deps api

# Rollback
VERSION=1.0.0 docker-compose -f docker-compose.prod.yml up -d --no-deps api
```

### Limitaciones de Docker Compose

| Limitación | Mitigación |
|-----------|-----------|
| Sin auto-scaling | Manual scaling con `docker-compose up --scale api=3` |
| Sin self-healing | Docker `restart: always` + health checks |
| Sin rolling updates | Blue-green manual (2 compose files) |
| Sin service discovery | DNS de Docker (resuelve nombres de servicio) |
| Sin ingress management | Nginx proxy externo |
| Sin secrets management | Docker secrets o environment variables |

## Pro y Contras

### Docker Compose — Pros
- Setup en 2-4 horas (vs 2-4 semanas para K8s)
- Costo: $500-1000/mes (vs $2000-5000/mes para K8s)
- Learning curve mínimo
- Testing local idéntico a production
- Menos moving parts

### Docker Compose — Contras
- Sin auto-scaling automático
- Sin rolling updates automáticos
- Sin self-healing avanzado
- Sin service mesh
- Sin namespace isolation

### Mitigaciones

| Limitación | Mitigación | Costo |
|-----------|-----------|-------|
| Sin auto-scaling | Monitoring + manual scaling | 15 min/incidente |
| Sin rolling updates | Blue-green deployment manual | 30 min/deploy |
| Sin self-healing | Docker restart policy + health checks | Automático |
| Sin service discovery | Docker DNS | Automático |

## Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| Downtime durante deploy | Media | Medio | Blue-green deployment |
| Sin auto-scaling | Media | Bajo | Phase 1 tiene tráfico predecible |
| Docker Compose limitado | Baja | Bajo | Migrar a K8s en Phase 2 |

## Impacto

| Área | Impacto |
|------|---------|
| Costo infraestructura | -60% ($500-1000 vs $2000-5000) |
| Complejidad operativa | -70% |
| Velocidad de setup | +80% (horas vs semanas) |
| Deployment speed | -20% (manual vs automático) |
| Escalabilidad | Limitada (manual vs automática) |

## Costos

| Concepto | Docker Compose | Kubernetes |
|----------|---------------|-----------|
| Setup inicial | 8 horas | 80-120 horas |
| Deploy process | Manual (30 min) | Automático (5 min) |
| Monthly infra | $500-1000 | $2000-5000 |
| Operations | Baja | Alta |
| **Costo anual** | **$6,000-12,000** | **$24,000-60,000** |

**Ahorro anual: $18,000-48,000**

## Compatibilidad

- **Docker images:** Los mismos images se usan en Docker Compose y Kubernetes
- **Helm charts:** Se pueden desarrollar en Phase 2 sin cambios en las images
- **Configuration:** Se usa `.env` files en Phase 1; ConfigMaps en Phase 2

## Plan de Migración a Kubernetes (Phase 2)

### Preparación (Phase 1)
1. Desarrollar Dockerfiles optimizados
2. Usar Docker Compose en development y production
3. Documentar configuración en `.env` files
4. Desarrollar health checks en la aplicación

### Migración (Phase 2)
1. Crear Helm charts basados en Docker Compose
2. Migrar `.env` files a ConfigMaps/Secrets
3. Configurar Ingress (NGINX o Traefik)
4. Configurar PersistentVolumes
5. Deploy a staging Kubernetes
6. Testing completo
7. Deploy a production Kubernetes
8. Migrar DNS
9. Monitorear
10. Cleanup Docker Compose

**Estimated migration time:** 2-3 sprints

## Recomendación

**Implementar Opción B: Docker Compose para Phase 1-2.**

El ahorro es significativo ($18,000-48,000 anuales) y la complejidad operativa se reduce drásticamente. Kubernetes se implementa en Phase 2 cuando hay más tráfico y el equipo tiene más experiencia.

## Estado

**Proposed** — Pendiente de aprobación.

## ADR Relacionado

- **ADR-002:** Technology Stack Selection — Kubernetes se defiere a Phase 2. Docker Compose se agrega como alternativa temporal.
- **ADR pendiente:** ADR-014 — Container Orchestration Strategy by Phase
