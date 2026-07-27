# Troubleshooting Guide

**ETOP Pilot — v0.7.1**

---

## Symptom → Solution

### Dashboard Issues

| Symptom | Possible Cause | Solution |
|---------|---------------|----------|
| Dashboard won't load | API down | Check `curl http://localhost:5000/health` |
| "Unauthorized" error | Token expired | Login again |
| No devices shown | No devices registered | Register device via API |
| No telemetry data | Adapter not connected | Check IsatDock connection |
| Signal bars empty | No AT+CSQ commands sent | Verify adapter is sending commands |
| Incidents not appearing | Rules not triggering | Check RSSI value vs threshold |

### API Issues

| Symptom | Possible Cause | Solution |
|---------|---------------|----------|
| "Connection refused" | API not running | Start API: `dotnet run` |
| "JWT key not configured" | Env var missing | Set `Jwt__Key` |
| "500 Internal Server Error" | Database down | Check PostgreSQL container |
| "401 Unauthorized" | Invalid/expired token | Login again |
| Slow responses | Database queries | Check PostgreSQL performance |

### Hardware Issues

| Symptom | Possible Cause | Solution |
|---------|---------------|----------|
| Serial port not found | Wrong port | Check Device Manager (Windows) or `/dev/ttyUSB*` (Linux) |
| "Permission denied" | User not in dialout group | `sudo usermod -a -G dialout $USER` |
| No AT response | Wrong baud rate | Verify 9600 baud (default for IsatPhone) |
| Adapter disconnected | USB cable loose | Check physical connection |
| Intermittent data | Signal obstruction | Move IsatDock to window/open area |

### Database Issues

| Symptom | Possible Cause | Solution |
|---------|---------------|----------|
| "Connection refused" | PostgreSQL down | `docker-compose restart postgres` |
| "Database does not exist" | Not initialized | API auto-creates on first run |
| Slow queries | Missing indexes | Check migration applied |
| Data not persisting | In-memory mode | Verify connection string |

---

## Diagnostic Commands

```bash
# API Health
curl http://localhost:5000/health

# API Metrics
curl http://localhost:5000/metrics

# Docker containers
docker-compose ps

# PostgreSQL logs
docker-compose logs postgres --tail=50

# Redis logs
docker-compose logs redis --tail=50

# API logs
docker-compose logs api --tail=50

# Serial port (Linux)
ls -la /dev/ttyUSB*

# Serial port (Windows PowerShell)
Get-WmiObject Win32_SerialPort
```

---

## Escalation Path

| Level | Trigger | Action |
|-------|---------|--------|
| L1 | Dashboard issue | Check this guide |
| L2 | API/database issue | Contact DevOps |
| L3 | Hardware issue | Contact Developer |
| L4 | Data loss/security | Contact CTO |

---

## Emergency Contacts

| Role | Contact | Availability |
|------|---------|-------------|
| DevOps | ops@etop.io | Business hours |
| Developer | team@etop.io | Business hours |
| Pilot Lead | *TBD* | Business hours |
