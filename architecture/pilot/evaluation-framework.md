# Pilot Incident Evaluation Framework

**ETOP Pilot — v0.7.1**

---

## Process

Every observation during the pilot follows this process:

```
Observation → Classification → Severity → Impact → Action → Architecture → Evidence
```

---

## Step 1 — Classification

| Category | Definition | Example |
|----------|-----------|---------|
| Bug | Code defect causing incorrect behavior | Dashboard shows wrong RSSI value |
| Performance | Latency, throughput, resource issues | Telemetry takes > 10 seconds to appear |
| Stability | Crashes, restarts, data loss | API process crashes under load |
| Security | Auth, authorization, vulnerabilities | Token not validated correctly |
| Usability | UX friction, confusion, workflow issues | Operator can't find incident details |
| Enhancement Request | Suggestion to improve existing feature | "Add filter by severity to incidents" |
| New Functionality | Request for capability that doesn't exist | "Add email notifications" |
| Configuration Error | Incorrect setup or environment | JWT key not set |
| Operational Error | Human mistake in operation | Wrong API endpoint called |
| Documentation | Missing or incorrect docs | Guide doesn't mention required step |
| **Product Insight** | **Observation about user behavior or preferences** | **"Operator checks RSSI before anything else"** |

---

## Step 2 — Severity

| Severity | Criteria | Response Time |
|----------|----------|---------------|
| **Crítica** | Platform unusable, data loss, security breach | Immediate hotfix |
| **Alta** | Major feature broken, no workaround | < 24 hours |
| **Media** | Feature degraded, workaround exists | Sprint 8 |
| **Baja** | Minor issue, cosmetic, nice-to-have | Backlog |

**Justification required:** Always explain why this severity was assigned.

---

## Step 3 — Impact

Answer these questions:

| Question | Answer |
|----------|--------|
| How many users affected? | |
| Which components affected? | |
| Is there data loss? | |
| Is there security risk? | |
| Is there service outage? | |

---

## Step 4 — Recommended Action

| Action | When to Choose |
|--------|----------------|
| **Hotfix** | Crítica severity, pilot success at risk |
| **Sprint 8** | Alta/Media severity, needed for Beta |
| **Sprint 9** | Medium priority, can wait |
| **Technical Debt** | Code quality issue, not user-facing |
| **Future Improvement** | Nice-to-have, no urgency |
| **No Change** | Not a real issue, or risk outweighs benefit |

**Justification required:** Always explain why this action was chosen.

---

## Step 5 — Architecture Check

| Question | Answer |
|----------|--------|
| Does the solution maintain approved architecture? | |
| Does it require an ADR? | |
| Does it generate technical debt? | |
| Does it affect other modules? | |

---

## Step 6 — Evidence

| Field | Value |
|-------|-------|
| Date | |
| Reporter | |
| Steps to reproduce | |
| Available evidence | |
| Solution applied | |
| Validation result | |

---

## Rule

**No new functionality will be accepted during the pilot unless there is objective evidence that it is necessary for pilot success.**
