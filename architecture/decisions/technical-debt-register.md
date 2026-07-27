# Technical Debt Register

Last Updated: 2026-07-13

## Active Debt

### TD-001: No logging in Application handlers

| Field | Value |
|-------|-------|
| **ID** | TD-001 |
| **Description** | Application layer handlers lack structured logging for security-critical operations |
| **Impact** | No audit trail for user registration, login, role changes |
| **Priority** | High |
| **Effort** | 2 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 2 |
| **Status** | Open |

---

### TD-002: JWT key empty in appsettings.json

| Field | Value |
|-------|-------|
| **ID** | TD-002 |
| **Description** | JWT signing key is empty in appsettings.json; must be set via environment variable |
| **Impact** | Application won't start without env var configuration |
| **Priority** | Medium |
| **Effort** | 0.5 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 2 |
| **Status** | Open |

---

### TD-003: Refresh token not persisted

| Field | Value |
|-------|-------|
| **ID** | TD-003 |
| **Description** | Refresh tokens are generated but not stored; rotation and revocation impossible |
| **Impact** | Compromised tokens valid until expiry; no session management |
| **Priority** | High |
| **Effort** | 4 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 3 |
| **Status** | Open |

---

### TD-004: No seed data for default roles

| Field | Value |
|-------|-------|
| **ID** | TD-004 |
| **Description** | Default roles (Admin, Operator, Viewer) not created automatically |
| **Impact** | Empty system on first run; manual role creation required |
| **Priority** | Medium |
| **Effort** | 1 hour |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 2 |
| **Status** | Open |

---

### TD-005: Not modular (shared projects)

| Field | Value |
|-------|-------|
| **ID** | TD-005 |
| **Description** | Uses shared Domain/Application/Infrastructure projects instead of module-per-bounded-context |
| **Impact** | Module isolation not enforced; future modules may create circular dependencies |
| **Priority** | High |
| **Effort** | 8 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 2 |
| **Status** | Open |

---

### TD-006: No OpenAPI spec before implementation

| Field | Value |
|-------|-------|
| **ID** | TD-006 |
| **Description** | API endpoints implemented without contract-first design |
| **Impact** | API contract not documented before coding |
| **Priority** | Low |
| **Effort** | 2 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 2 |
| **Status** | Open |

---

### TD-007: No rate limiting

| Field | Value |
|-------|-------|
| **ID** | TD-007 |
| **Description** | No rate limiting on authentication endpoints |
| **Impact** | Brute force attacks possible on /auth/login |
| **Priority** | High |
| **Effort** | 2 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 2 |
| **Status** | Open |

---

### TD-008: No token revocation

| Field | Value |
|-------|-------|
| **ID** | TD-008 |
| **Description** | No mechanism to revoke JWT tokens before expiry |
| **Impact** | Compromised tokens valid until expiry |
| **Priority** | Medium |
| **Effort** | 4 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 3 |
| **Status** | Open |

---

### TD-009: Permission entity lacks Equals override

| Field | Value |
|-------|-------|
| **ID** | TD-009 |
| **Description** | Permission entity uses reference equality instead of value-based equality |
| **Impact** | Permission comparison may fail in certain scenarios |
| **Priority** | Low |
| **Effort** | 1 hour |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 3 |
| **Status** | Open |

---

### TD-010: LoginQuery loads roles in 2 queries

| Field | Value |
|-------|-------|
| **ID** | TD-010 |
| **Description** | LoginQueryHandler executes two separate queries to load user roles |
| **Impact** | Minor performance issue |
| **Priority** | Low |
| **Effort** | 1 hour |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 3 |
| **Status** | Open |

---

### TD-011: No integration tests

| Field | Value |
|-------|-------|
| **ID** | TD-011 |
| **Description** | No API integration tests implemented |
| **Impact** | Regression risk for endpoint behavior |
| **Priority** | High |
| **Effort** | 4 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 2 |
| **Status** | Open |

---

### TD-012: No architecture tests

| Field | Value |
|-------|-------|
| **ID** | TD-012 |
| **Description** | No NetArchTest rules enforcing Clean Architecture |
| **Impact** | Architecture violations not caught automatically |
| **Priority** | Medium |
| **Effort** | 2 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 2 |
| **Status** | Open |

---

### TD-013: Permission as Entity (not ValueObject)

| Field | Value |
|-------|-------|
| **ID** | TD-013 |
| **Description** | Permission is implemented as Entity but conceptually is a ValueObject |
| **Impact** | Conceptual mismatch with DDD patterns |
| **Priority** | Low |
| **Effort** | 2 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 4 |
| **Status** | Open |

---

### TD-014: No email verification flow

| Field | Value |
|-------|-------|
| **ID** | TD-014 |
| **Description** | Users can register with any email without verification |
| **Impact** | Account enumeration; fake registrations |
| **Priority** | Medium |
| **Effort** | 4 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 4 |
| **Status** | Open |

---

### TD-015: No password reset flow

| Field | Value |
|-------|-------|
| **ID** | TD-015 |
| **Description** | Users cannot recover locked accounts |
| **Impact** | User lockout requires admin intervention |
| **Priority** | Medium |
| **Effort** | 4 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 4 |
| **Status** | Open |

---

### TD-016: AutoMapper 13.0.1 vulnerability (CVE-2026-32933)

| Field | Value |
|-------|-------|
| **ID** | TD-016 |
| **Description** | AutoMapper 13.0.1 has DoS vulnerability via uncontrolled recursion |
| **CVE** | CVE-2026-32933 |
| **Severity** | High (CVSS 7.5) |
| **Impact** | Process crash via StackOverflowException |
| **Risk Level** | Low (not currently exploitable in ETOP) |
| **Priority** | Medium |
| **Effort** | 4 hours |
| **Sprint Created** | Sprint 1 |
| **Target Sprint** | Sprint 3 |
| **Dependency** | Requires .NET 10 or package conflict resolution |
| **Status** | Open — Accepted |
| **Justification** | ETOP does not map deeply nested circular object graphs; patched version causes package conflicts |

---

## Summary

| Priority | Count | IDs |
|----------|-------|-----|
| High | 6 | TD-001, TD-003, TD-005, TD-007, TD-011, TD-016* |
| Medium | 7 | TD-002, TD-004, TD-008, TD-012, TD-014, TD-015, TD-016 |
| Low | 4 | TD-006, TD-009, TD-010, TD-013 |
| **Total** | **16** | |

*TD-016 is Medium priority but High severity vulnerability

## Debt Trend

| Sprint | New | Resolved | Remaining |
|--------|-----|----------|-----------|
| Sprint 0 | 0 | 0 | 0 |
| Sprint 1 | 16 | 0 | 16 |
| Sprint 2 | — | — | — |
