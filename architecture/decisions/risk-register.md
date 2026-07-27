# Risk Register

Last Updated: 2026-07-13

## Risk R-001: AutoMapper CVE-2026-32933

| Field | Value |
|-------|-------|
| **Risk ID** | R-001 |
| **CVE** | CVE-2026-32933 |
| **GHSA** | GHSA-rvv3-g6hj-g44x |
| **Component** | AutoMapper (NuGet) |
| **Affected Version** | 13.0.1 |
| **Fixed Version** | 15.1.1+ |
| **Severity** | High (CVSS 7.5) |
| **Attack Vector** | Network |
| **Attack Complexity** | Low |
| **Privileges Required** | None |
| **User Interaction** | None |

### Vulnerability Description

AutoMapper is vulnerable to Denial of Service (DoS) via uncontrolled recursion. When mapping deeply nested object graphs, the library uses recursive method calls without enforcing a default maximum depth limit. An attacker can provide a specially crafted object graph that exhausts the thread's stack memory, triggering a StackOverflowException and causing the application process to terminate.

### Risk Assessment for ETOP

| Factor | Assessment |
|--------|------------|
| **Likelihood** | Low — ETOP does not map deeply nested circular object graphs |
| **Impact** | High — Process termination causes service outage |
| **Overall Risk** | Medium |
| **Exploitability** | Requires crafted input with 25,000+ nesting levels |

### Affected Components

| Project | Package | Version | Status |
|---------|---------|---------|--------|
| ETOP.Application | AutoMapper | 13.0.1 | Direct dependency |
| ETOP.Infrastructure | AutoMapper | 13.0.1 | Transitive |
| ETOP.API | AutoMapper | 13.0.1 | Transitive |
| ETOP.Tests | AutoMapper | 13.0.1 | Transitive |

### Justification for Accepting Risk

1. **Not currently exploitable:** ETOP's domain model does not contain circular references or deeply nested object graphs that would trigger the vulnerability
2. **Patched version causes breaking changes:** AutoMapper 15.1.1 requires Microsoft.Extensions.DependencyInjection.Abstractions 10.0.0, which conflicts with .NET 8 packages
3. **No mitigation available without upgrade:** The vulnerability cannot be mitigated by configuration — it requires the patched library version
4. **Low attack surface:** The mapping engine is only invoked during command/query handling, not exposed directly to untrusted input

### Mitigation Measures

| Measure | Status | Description |
|---------|--------|-------------|
| Input validation | ✅ Active | FluentValidation prevents malicious input |
| Object graph depth limiting | ❌ Not implemented | Would require custom AutoMapper configuration |
| Process monitoring | ✅ Active | Health checks detect process crashes |
| Automated restart | ✅ Active | Docker/Kubernetes restarts crashed containers |
| WAF rules | ⚠️ Partial | Rate limiting prevents rapid exploitation attempts |

### Resolution Plan

| Field | Value |
|-------|-------|
| **Resolution Strategy** | Upgrade to AutoMapper 15.1.1+ when .NET 10 LTS is adopted |
| **Target Sprint** | Sprint 3 (when module-per-bounded-context refactor occurs) |
| **Dependency** | Requires migration to .NET 10 or resolution of package conflicts |
| **Effort** | 4 hours (includes testing and validation) |
| **Owner** | Backend Team |
| **Status** | Open — Accepted |

### Review Schedule

| Date | Reviewer | Action | Notes |
|------|----------|--------|-------|
| 2026-07-13 | Architecture Review Board | Initial acceptance | Risk accepted with mitigation |
| 2026-08-13 | TBD | Monthly review | Check for patched version compatibility |
| 2026-10-13 | TBD | Quarterly review | Reassess if .NET 10 available |

---

## Risk Summary

| ID | Component | Severity | Likelihood | Impact | Overall | Status |
|----|-----------|----------|------------|--------|---------|--------|
| R-001 | AutoMapper 13.0.1 | High | Low | High | Medium | Open — Accepted |
