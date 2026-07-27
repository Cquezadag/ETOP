# Technical Debt Register

**Last Updated:** 2026-07-14
**Sprint:** 5.1 (Platform Hardening)

---

## Summary

| Severity | Count |
|----------|-------|
| Critical | 0 |
| High | 0 |
| Medium | 7 |
| Low | 5 |
| **Total** | **12** |

---

## High Severity

*All high severity items resolved in Sprint 5.1*

---

## Medium Severity

### TD-022: IsatPhoneSerialConnection Does Not Extend ConnectionBase
- **Description:** Bypasses SDK base class, duplicating boilerplate
- **Impact:** Code duplication, inconsistent behavior
- **Effort to Fix:** 1-2 days
- **Sprint Introduced:** S5

### TD-023: AdapterBase.IsConnected Race Condition
- **Description:** `IsConnected` set before `OnConnectAsync` completes
- **Impact:** Health check on failed connection
- **Effort to Fix:** 0.5 days
- **Sprint Introduced:** S5

### TD-025: Integration Tests 6/8 Failing
- **Description:** Pre-existing integration test failures
- **Impact:** Cannot validate API endpoints
- **Effort to Fix:** 2-3 days
- **Sprint Introduced:** S2

### TD-027: ConnectionManager.IsInUse Never Set
- **Description:** `IsInUse` property always false
- **Impact:** Connection statistics inaccurate
- **Effort to Fix:** 0.5 days
- **Sprint Introduced:** S4

### TD-030: CommandSerializer Not Integrated
- **Description:** `CommandSerializer` registered but unused
- **Impact:** No command queuing
- **Effort to Fix:** 1-2 days
- **Sprint Introduced:** S4

### TD-033: NullDeviceAdapter Registered
- **Description:** Only adapter registered throws on ConnectAsync
- **Impact:** No real adapter operations
- **Effort to Fix:** 0.5 days (remove registration)
- **Sprint Introduced:** S3

### TD-034: No Telemetry Persistence
- **Description:** `TelemetryIngestionService` is stub
- **Impact:** Telemetry not stored
- **Effort to Fix:** 3-4 days
- **Sprint Introduced:** S3

---

## Low Severity

### TD-028: SessionManager No Background Cleanup
- **Description:** `CleanupExpiredSessionsAsync` must be called manually
- **Impact:** Sessions accumulate
- **Effort to Fix:** 1 day
- **Sprint Introduced:** S4

### TD-029: HealthMonitor No Change Events
- **Description:** Health transitions not published
- **Impact:** No alerting on health changes
- **Effort to Fix:** 1 day
- **Sprint Introduced:** S4

### TD-031: No Assembly Unloading in AdapterLoader
- **Description:** `Assembly.LoadFrom` cannot unload
- **Impact:** Memory leak in long-running processes
- **Effort to Fix:** 2-3 days
- **Sprint Introduced:** S4

### TD-035: SignalQuality Not in Domain
- **Description:** `SignalQuality` only in IsatPhone adapter
- **Impact:** Other adapters cannot reuse
- **Effort to Fix:** 0.5 days
- **Sprint Introduced:** S5

### TD-036: No CancellationToken in Serial I/O
- **Description:** Cancellation tokens not propagated
- **Impact:** Slow cancellation
- **Effort to Fix:** 1 day
- **Sprint Introduced:** S5

---

## Resolved

| ID | Description | Resolved In |
|----|-------------|-------------|
| TD-001 | Domain events not published | S3 |
| TD-002 | Command has no status enum | S3 |
| TD-003 | No TenantId on Device/Command | S3 |
| TD-024 | CommandDispatcher CancelAsync is stub | S5.1 |
| TD-026 | AdapterHost.Adapter always null | S5.1 |
| TD-032 | DI Lifetime Mismatches | S5.1 |

---

## Trends

| Sprint | New | Resolved | Net |
|--------|-----|----------|-----|
| S0 | 5 | 0 | +5 |
| S1 | 5 | 2 | +3 |
| S2 | 3 | 1 | +2 |
| S3 | 3 | 3 | 0 |
| S4 | 10 | 0 | +10 |
| S5 | 5 | 0 | +5 |
| S5.1 | 0 | 3 | -3 |
| **Total** | **31** | **9** | **22** |

---

**End of Technical Debt Register**
