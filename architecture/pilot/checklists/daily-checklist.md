# Daily Operation Checklist

**ETOP Pilot — v0.7.1**
**Operator:** _______________
**Date:** _______________

---

## Morning Check (Start of Day)

| # | Task | Status | Time | Notes |
|---|------|--------|------|-------|
| 1 | Open dashboard at `http://localhost:3000` | ☐ | | |
| 2 | Login with credentials | ☐ | | |
| 3 | Verify API health: `curl http://localhost:5000/health` | ☐ | | |
| 4 | Check device status (should be Online/green) | ☐ | | |
| 5 | Check signal quality bars visible | ☐ | | |
| 6 | Check active incidents count | ☐ | Count: ___ |
| 7 | Screenshot dashboard | ☐ | | |

**Morning status:** ☐ OK  ☐ Issues found

---

## Throughout the Day

| # | Task | Frequency | Status |
|---|------|-----------|--------|
| 1 | Monitor signal quality | Every 2 hours | ☐ |
| 2 | Check for new incidents | Every 2 hours | ☐ |
| 3 | Verify telemetry updating | Every 2 hours | ☐ |
| 4 | Note any anomalies | As needed | ☐ |

---

## End of Day

| # | Task | Status | Notes |
|---|------|--------|-------|
| 1 | Final dashboard screenshot | ☐ | |
| 2 | Record any issues in `known-issues.md` | ☐ | |
| 3 | Log feedback in `pilot-feedback.md` | ☐ | |
| 4 | Verify API still healthy | ☐ | |
| 5 | Note any overnight concerns | ☐ | |

**End of day status:** ☐ OK  ☐ Issues to report

---

## Issues Found Today

| Time | Issue | Severity | Workaround |
|------|-------|----------|------------|
| | | | |

---

## Metrics to Record

| Metric | Value | Source |
|--------|-------|--------|
| API uptime (hours) | | `/metrics` |
| Total telemetry points | | `/api/telemetry` |
| Active incidents | | `/api/dashboard/incidents` |
| Errors logged | | API logs |

---

## Sign-Off

| Operator | Signature | Date |
|----------|-----------|------|
| | | |
