# Risk Register

**Last Updated:** 2026-07-14
**Sprint:** 5.1 (Platform Hardening)

---

## Summary

| Severity | Count |
|----------|-------|
| Critical | 0 |
| High | 0 |
| Medium | 4 |
| Low | 2 |
| **Total** | **6** |

---

## High Severity

*All high severity risks resolved in Sprint 5.1*

---

## Medium Severity

### R-013: No Plugin Isolation
- **Description:** All adapters share process space
- **Probability:** Medium
- **Impact:** Medium (Bad plugin can crash host)
- **Mitigation:** Use AssemblyLoadContext
- **Status:** Open
- **Related Debt:** TD-031

### R-014: Integration Test Failures
- **Description:** 6/8 integration tests failing
- **Probability:** Medium
- **Impact:** Low (Cannot validate API)
- **Mitigation:** Fix test infrastructure
- **Status:** Open
- **Related Debt:** TD-025

### R-015: Telemetry at Scale Untested
- **Description:** 10K pts/sec target not validated
- **Probability:** Medium
- **Impact:** Medium (Performance unknown)
- **Mitigation:** Load testing
- **Status:** Open
- **Related Debt:** None

### R-016: Circuit Breaker Not Validated
- **Description:** Fault isolation mechanism untested
- **Probability:** Low
- **Impact:** Medium (Adapter failures not isolated)
- **Mitigation:** Integration tests
- **Status:** Open
- **Related Debt:** None

---

## Low Severity

### R-017: No Distributed Tracing
- **Description:** Cannot trace requests across services
- **Probability:** Low
- **Impact:** Low (Debugging harder)
- **Mitigation:** Add OpenTelemetry
- **Status:** Open
- **Related Debt:** None

### R-018: No Performance Tests
- **Description:** No baseline performance metrics
- **Probability:** Low
- **Impact:** Low (Unknown bottlenecks)
- **Mitigation:** Add benchmark tests
- **Status:** Open
- **Related Debt:** None

---

## Resolved

| ID | Description | Resolved In |
|----|-------------|-------------|
| R-001 | Domain events not published | S3 |
| R-002 | Command has no status enum | S3 |
| R-003 | No TenantId on Device/Command | S3 |
| R-004 | No capability check in CommandDispatcher | S3 |
| R-011 | DI Lifetime Crashes at Startup | S5.1 |
| R-012 | CommandDispatcher Non-Functional | S5.1 |

---

## Risk Matrix

```
Impact
  High   |
  Medium | R-013  R-015  R-016
  Low    | R-014  R-017  R-018
         +------------------
           Low    Medium  High
                 Probability
```

---

## Trends

| Sprint | New | Resolved | Net |
|--------|-----|----------|-----|
| S0 | 3 | 0 | +3 |
| S1 | 2 | 1 | +1 |
| S2 | 1 | 1 | 0 |
| S3 | 2 | 4 | -2 |
| S4 | 4 | 0 | +4 |
| S5 | 4 | 0 | +4 |
| S5.1 | 0 | 2 | -2 |
| **Total** | **16** | **8** | **8** |

---

**End of Risk Register**
