# Operations Runbook

**ETOP — Enterprise Telecom Observability Platform**
**Version:** 0.7.0
**Target Audience:** NOC / Operations Team

---

## 1. Daily Operations

### 1.1 Morning Health Check

```bash
# Check all services
curl http://localhost:5000/health
curl http://localhost:5000/metrics

# Check Docker containers
docker-compose ps

# Check logs (last 100 lines)
docker-compose logs --tail=100
```

**Expected output:**
- `/health` → `{"status":"Healthy","postgresql":"Healthy","redis":"Healthy"}`
- `/metrics` → uptime > 0, error_rate < 5%

### 1.2 Verify Telemetry Flow

```bash
# Check recent telemetry
curl "http://localhost:5000/api/telemetry?deviceId=<device-id>&limit=10" \
  -H "Authorization: Bearer $TOKEN"

# Check dashboard
# Open http://localhost:3000 in browser
# Verify signal quality bars are updating
```

---

## 2. Incident Response

### 2.1 API Down

**Symptoms:** No response from `http://localhost:5000`

**Diagnosis:**
```bash
# Check if process is running
ps aux | grep ETOP.API

# Check port binding
netstat -tlnp | grep 5000

# Check logs
journalctl -u etop-api --since "1 hour ago"  # systemd
# OR
docker-compose logs api --since 1h
```

**Resolution:**
```bash
# Restart API
cd src/ETOP.API
dotnet run --environment Production

# If Docker
docker-compose restart api
```

### 2.2 PostgreSQL Down

**Symptoms:** Health check shows `postgresql: Unhealthy`

**Diagnosis:**
```bash
# Check Docker container
docker ps | grep postgres

# Check PostgreSQL logs
docker-compose logs postgres --since 1h

# Test connection
psql -h localhost -U postgres -d etop -c "SELECT 1;"
```

**Resolution:**
```bash
# Restart PostgreSQL
docker-compose restart postgres

# If data corruption
docker-compose down -v  # WARNING: destroys data
docker-compose up -d postgres
# Migrations will re-run on API startup
```

### 2.3 Redis Down

**Symptoms:** Health check shows `redis: Unhealthy`

**Diagnosis:**
```bash
docker ps | grep redis
docker-compose logs redis --since 1h
redis-cli ping
```

**Resolution:**
```bash
docker-compose restart redis
```

**Impact:** Low — Redis is used for caching only. No data loss.

### 2.4 Serial Port Issues

**Symptoms:** Adapter cannot connect, "port not found" errors

**Diagnosis:**
```bash
# Linux: Check serial devices
ls /dev/ttyUSB* /dev/ttyACM*

# Windows: Check Device Manager
# Look for COM ports under "Ports (COM & LPT)"

# Check permissions (Linux)
ls -la /dev/ttyUSB0
groups $(whoami)  # Should include 'dialout'
```

**Resolution:**
```bash
# Linux: Add user to dialout group
sudo usermod -a -G dialout $USER
# Log out and back in

# Windows: Run as Administrator
```

---

## 3. Monitoring

### 3.1 Key Metrics

| Metric | Endpoint | Warning | Critical |
|--------|----------|---------|----------|
| API uptime | `/metrics` | < 99% | < 95% |
| Error rate | `/metrics` | > 1% | > 5% |
| PostgreSQL | `/health` | Unhealthy | Down |
| Redis | `/health` | Unhealthy | Down |

### 3.2 Log Monitoring

**Structured log format:**
```
[{RequestId}] {Method} {Path} responded {StatusCode} in {ElapsedMs}ms
```

**Search for errors:**
```bash
# Docker logs
docker-compose logs api | grep -i error

# Filter by status code
docker-compose logs api | grep "500"
docker-compose logs api | grep "4[0-9][0-9]"
```

### 3.3 Disk Usage

```bash
# Check PostgreSQL data size
docker exec etop-postgres du -sh /var/lib/postgresql/data

# Check overall disk
df -h
```

**Action:** If PostgreSQL data exceeds 10 GB, consider implementing retention policies.

---

## 4. Backup & Recovery

### 4.1 Database Backup

```bash
# Manual backup
docker exec etop-postgres pg_dump -U postgres etop > backup_$(date +%Y%m%d).sql

# Automated daily backup (add to crontab)
0 2 * * * docker exec etop-postgres pg_dump -U postgres etop > /backups/etop_$(date +\%Y\%m\%d).sql
```

### 4.2 Database Restore

```bash
# Stop API first
docker-compose stop api

# Restore
cat backup_20260714.sql | docker exec -i etop-postgres psql -U postgres -d etop

# Start API
docker-compose start api
```

### 4.3 Configuration Backup

Configuration is in version control. No additional backup needed.

---

## 5. Common Tasks

### 5.1 Register New User

```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "operator@etop.local",
    "password": "Operator123!",
    "displayName": "NOC Operator"
  }'
```

### 5.2 Create Admin Role Assignment

```bash
# Login as admin first
TOKEN=$(curl -s -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@etop.local","password":"Admin123!"}' | jq -r '.token')

# Create admin role
curl -X POST http://localhost:5000/api/roles \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "NOC-Admin",
    "description": "NOC Team Admin"
  }'
```

### 5.3 Check Active Incidents

```bash
curl "http://localhost:5000/api/dashboard/incidents?tenantId=<tenant-id>" \
  -H "Authorization: Bearer $TOKEN"
```

### 5.4 View Metrics

```bash
curl http://localhost:5000/metrics | jq .
```

---

## 6. Escalation

| Issue | Escalation Path |
|-------|----------------|
| API won't start | DevOps → Developer |
| Database corruption | DBA → Developer |
| Security incident | Security → CTO |
| Hardware failure | IT → Vendor |
| Data loss | Developer → CTO |

---

## 7. Contact Information

| Role | Contact |
|------|---------|
| Platform Developer | team@etop.io |
| DevOps | ops@etop.io |
| Security | security@etop.io |
