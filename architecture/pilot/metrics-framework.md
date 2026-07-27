# Pilot Metrics Framework

**ETOP Pilot — v0.7.1**
**Purpose:** Define what to measure, how to measure, and success criteria

---

## 1. Platform Availability

| Metric | Definition | Target | Source | Frequency |
|--------|-----------|--------|--------|-----------|
| API Uptime | % of time API responds to health check | > 99% | `/health` | Continuous |
| API Failures | Total times API returned 5xx | 0 | API logs | Daily |
| MTBF | Mean Time Between Failures | > 48 hours | Incident log | Weekly |
| MTTR | Mean Time To Recovery | < 1 hour | Incident log | Per incident |
| Planned Downtime | Scheduled maintenance time | 0 | Ops log | Weekly |
| Unplanned Downtime | Unexpected outages | 0 | Incident log | Per incident |

**How to measure:**
```bash
# Health check script (run every 5 minutes)
curl -s -o /dev/null -w "%{http_code}" http://localhost:5000/health >> health-log.csv
```

---

## 2. Telemetry Performance

| Metric | Definition | Target | Source | Frequency |
|--------|-----------|--------|--------|-----------|
| Ingestion Rate | Telemetry points processed per minute | Track trend | `/metrics` | Hourly |
| Ingestion Latency | Time from device → database | < 5 seconds | Manual measurement | Daily |
| Data Loss | % of telemetry points not persisted | 0% | DB count vs expected | Daily |
| Invalid Telemetry | Points rejected (null/NaN/bounds) | 0 | API logs | Daily |
| Telemetry Volume | Total points ingested | Track trend | `/api/telemetry` | Daily |

**How to measure:**
```bash
# Count telemetry points
curl "http://localhost:5000/api/telemetry?tenantId=00000000-0000-0000-0000-000000000000&hours=24" \
  -H "Authorization: Bearer $TOKEN" | jq '.data | length'
```

---

## 3. Rule Evaluation & Incidents

| Metric | Definition | Target | Source | Frequency |
|--------|-----------|--------|--------|-----------|
| Rules Evaluated | Total rule evaluations | Track trend | API logs | Daily |
| Rules Triggered | Times a rule returned true | Track trend | API logs | Daily |
| Incidents Created | New incidents during pilot | Track trend | `/api/dashboard/incidents` | Daily |
| Incident Detection Time | Time from rule trigger → incident | < 30 seconds | Manual measurement | Per incident |
| False Positives | Incidents with no real issue | 0 | Manual review | Weekly |
| Incident Resolution Time | Time from creation → resolution | < 1 hour | Incident log | Per incident |
| Open Incidents | Unresolved incidents at end of day | 0 | `/api/dashboard/incidents` | Daily |

**How to measure:**
```bash
# Active incidents count
curl "http://localhost:5000/api/dashboard/incidents?tenantId=00000000-0000-0000-0000-000000000000&includeResolved=false" \
  -H "Authorization: Bearer $TOKEN" | jq '.total'
```

---

## 4. Security

| Metric | Definition | Target | Source | Frequency |
|--------|-----------|--------|--------|-----------|
| Auth Failures | Failed login attempts | 0 | API logs | Daily |
| Unauthorized Access | API calls without valid token | 0 | API logs | Daily |
| Token Expiry | Tokens expired during session | 0 | API logs | Daily |
| CORS Violations | Cross-origin requests blocked | 0 | Browser console | Weekly |
| Security Incidents | Any security breach | 0 | Incident log | Weekly |

---

## 5. User Experience

| Metric | Definition | Target | Source | Frequency |
|--------|-----------|--------|--------|-----------|
| Active Users | Users who logged in | Track trend | Manual count | Weekly |
| Session Duration | Average time in dashboard | > 5 min | Manual observation | Weekly |
| User Satisfaction | Survey score (1-5) | > 3/5 | Survey | End of pilot |
| Dashboard Issues | UI bugs reported | 0 | Feedback log | Weekly |
| Feature Requests | Enhancements suggested | Track trend | Feedback log | Weekly |
| Usability Issues | UX friction points | 0 | Feedback log | Weekly |

---

## 6. Infrastructure

| Metric | Definition | Target | Source | Frequency |
|--------|-----------|--------|--------|-----------|
| PostgreSQL CPU | Database CPU usage | < 80% | `docker stats` | Daily |
| PostgreSQL Memory | Database memory usage | < 80% | `docker stats` | Daily |
| PostgreSQL Disk | Database disk usage | < 70% | `docker stats` | Daily |
| Redis Memory | Cache memory usage | < 80% | `docker stats` | Daily |
| API Memory | API process memory | < 512MB | `docker stats` | Daily |
| API CPU | API process CPU | < 80% | `docker stats` | Daily |

**How to measure:**
```bash
# Docker stats
docker stats --no-stream --format "table {{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}"
```

---

## 7. Developer Experience

| Metric | Definition | Target | Source | Frequency |
|--------|-----------|--------|--------|-----------|
| Build Time | Time to build API | < 30 seconds | `dotnet build` | Weekly |
| Test Time | Time to run all tests | < 60 seconds | `dotnet test` | Weekly |
| Code Coverage | % of code covered by tests | > 80% | Test runner | Weekly |
| PR Review Time | Time to review PR | < 24 hours | Git log | Weekly |
| Hotfix Turnaround | Time from issue → fix | < 4 hours | Incident log | Per hotfix |

---

## Data Collection Schedule

| Metric Category | Daily | Weekly | End of Pilot |
|----------------|-------|--------|--------------|
| Availability | ✅ | ✅ | ✅ |
| Telemetry | ✅ | ✅ | ✅ |
| Incidents | ✅ | ✅ | ✅ |
| Security | ✅ | ✅ | ✅ |
| User Experience | | ✅ | ✅ |
| Infrastructure | ✅ | ✅ | ✅ |
| Developer | | ✅ | ✅ |

---

## Success Criteria Summary

| Criterion | Target | Evidence Required |
|-----------|--------|-------------------|
| Platform stability | > 99% uptime | Health check logs |
| Data integrity | 0% data loss | DB verification |
| Incident detection | < 30 sec | Timestamp comparison |
| User acceptance | > 3/5 satisfaction | Survey results |
| Zero critical bugs | 0 SEV1/SEV2 | Incident log |

---

## Metrics Tracking Location

All metrics should be recorded in:
```
architecture/pilot/metrics/
├── daily/
│   ├── 2026-07-14.md
│   ├── 2026-07-15.md
│   └── ...
├── weekly/
│   ├── week-1.md
│   ├── week-2.md
│   └── ...
└── summary.md
```
