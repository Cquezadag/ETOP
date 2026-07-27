# Quick Start Guide — Operators

**ETOP Pilot — v0.7.1**
**Audience:** NOC Operators

---

## What is ETOP?

ETOP is a satellite device monitoring platform. It connects to Beam IsatDock 2 hardware, receives signal quality data, detects problems automatically, and displays everything in a dashboard.

---

## First-Time Setup (5 minutes)

### Step 1: Open the Dashboard

```
URL: http://localhost:3000
```

### Step 2: Login

| Field | Value |
|-------|-------|
| Email | `admin@etop.local` |
| Password | `Admin123!` |

> Ask DevOps for your credentials if different.

### Step 3: Verify Connection

1. Look at the **Dashboard Overview** widget
2. Check that **Total Devices** shows at least 1
3. Check that **Online** shows green

---

## Daily Tasks

### Morning Check (2 minutes)

1. Open dashboard
2. Verify device status is **Online** (green)
3. Check signal quality bars are visible
4. Look for any active incidents (red/orange badges)

### Throughout the Day

- Monitor signal quality changes
- Note any incidents that appear
- Record any unusual behavior

### End of Day (1 minute)

1. Screenshot the dashboard
2. Note any issues in `known-issues.md`
3. Log feedback in `pilot-feedback.md`

---

## Reading the Dashboard

### Signal Quality Bars

| Color | RSSI | Meaning |
|-------|------|---------|
| 🟢 Green | 20-31 | Excellent |
| 🟡 Lime | 15-19 | Good |
| 🟡 Yellow | 10-14 | Fair |
| 🟠 Orange | 5-9 | Poor |
| 🔴 Red | 0-4 | No Signal |

### Incident Severity

| Badge | Meaning |
|-------|---------|
| Critical (dark red) | Immediate attention required |
| High (orange) | Investigate soon |
| Medium (yellow) | Monitor |
| Low (blue) | Informational |

### Telemetry Table

| Column | Meaning |
|--------|---------|
| Stream | Data source (e.g., signal-quality) |
| Metric | Specific measurement (e.g., rssi) |
| Value | Current reading |
| Last Updated | When data was received |

---

## Quick Reference Commands

```bash
# Check API health
curl http://localhost:5000/health

# Check metrics
curl http://localhost:5000/metrics

# View active incidents
curl "http://localhost:5000/api/dashboard/incidents?tenantId=00000000-0000-0000-0000-000000000000" \
  -H "Authorization: Bearer $TOKEN"
```

---

## Who to Contact

| Issue | Contact |
|-------|---------|
| Can't login | DevOps |
| Dashboard not loading | DevOps |
| Device not appearing | Developer |
| Bug found | Developer |
| Feature request | Pilot Lead |
