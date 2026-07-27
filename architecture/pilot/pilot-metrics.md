# Pilot Metrics Tracking

**ETOP Internal Pilot — v0.7.1**
**Collection Period:** 2 weeks

---

## Daily Metrics

### Platform Health

| Date | API Uptime | Health Check | Errors | Notes |
|------|-----------|--------------|--------|-------|
| | | | | |

**Collection method:**
```bash
# Uptime
curl http://localhost:5000/metrics | jq '.uptime_seconds'

# Health
curl http://localhost:5000/health | jq '.status'

# Error rate
curl http://localhost:5000/metrics | jq '.error_rate'
```

### Telemetry

| Date | Points Ingested | Avg Latency | Duplicates | Invalid |
|------|----------------|-------------|------------|---------|
| | | | | |

**Collection method:**
```bash
# Check telemetry count
curl "http://localhost:5000/api/telemetry?deviceId=<id>&limit=1000" \
  -H "Authorization: Bearer $TOKEN" | jq 'length'
```

### Incidents

| Date | Created | Resolved | Open (EOD) | Avg Resolution Time |
|------|---------|----------|------------|---------------------|
| | | | | |

**Collection method:**
```bash
# Active incidents
curl "http://localhost:5000/api/dashboard/incidents?tenantId=<id>" \
  -H "Authorization: Bearer $TOKEN" | jq 'length'
```

### Dashboard

| Date | Active Users | Sessions | Avg Session Duration |
|------|-------------|----------|---------------------|
| | | | |

---

## Weekly Summary

### Week 1

| Metric | Target | Actual | Status |
|--------|--------|--------|--------|
| API uptime | > 99% | - | - |
| Telemetry latency | < 5 sec | - | - |
| Incidents generated | - | - | - |
| Incidents resolved | - | - | - |
| Crashes | 0 | - | - |
| Bugs reported | - | - | - |

### Week 2

| Metric | Target | Actual | Status |
|--------|--------|--------|--------|
| API uptime | > 99% | - | - |
| Telemetry latency | < 5 sec | - | - |
| MTBF | > 48 hr | - | - |
| MTTR | < 1 hr | - | - |
| Data loss | 0% | - | - |
| User satisfaction | > 3/5 | - | - |

---

## Collected Metrics Summary

| Metric | Week 1 | Week 2 | Total | Target | Status |
|--------|--------|--------|-------|--------|--------|
| Total uptime (hours) | - | - | - | > 99% | - |
| Total failures | - | - | - | 0 | - |
| MTBF (hours) | - | - | - | > 48 | - |
| MTTR (minutes) | - | - | - | < 60 | - |
| Telemetry points | - | - | - | - | - |
| Incidents created | - | - | - | - | - |
| Incidents resolved | - | - | - | - | - |
| Bugs found | - | - | - | - | - |
| User satisfaction | - | - | - | > 3/5 | - |

---

## Data Sources

| Source | URL | Frequency |
|--------|-----|-----------|
| Metrics endpoint | `GET /metrics` | Daily |
| Health check | `GET /health` | Daily |
| Telemetry API | `GET /api/telemetry` | Daily |
| Incidents API | `GET /api/dashboard/incidents` | Daily |
| User feedback | Manual entry | After each session |
| Bug reports | `known-issues.md` | As reported |
