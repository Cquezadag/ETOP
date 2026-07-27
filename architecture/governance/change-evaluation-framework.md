# Change Evaluation Framework

**ETOP — Product Governance v1.0**

---

## Purpose

Evaluate every proposed change against objective criteria before acceptance.

---

## Step 1 — Evidence Check

**Is there objective evidence justifying this change?**

| Evidence Type | Acceptable | Not Acceptable |
|---------------|------------|----------------|
| Pilot incident | Bug reported by operator | "I think this might be a problem" |
| Operational metric | Latency > 5 seconds measured | "It feels slow" |
| Security risk | Vulnerability scan finding | "Could be insecure" |
| Stability problem | Crash log, data loss | "Might crash" |
| Repeated user feedback | 3+ users report same issue | Single opinion |
| Regulatory requirement | Compliance mandate | "Best practice" |

**Decision:**
- Evidence exists → Continue to Step 2
- No evidence → REJECT

---

## Step 2 — Classification

**What type of change is this?**

| Type | Definition | Pilot Allowed? |
|------|-----------|----------------|
| **Hotfix** | Critical bug/security fix | Yes |
| **Improvement** | Enhancement to existing feature | Yes (with evidence) |
| **Feature** | New capability | No (unless pilot blocker) |
| **Architectural** | Structure/pattern change | Yes (with ADR) |

---

## Step 3 — Value Assessment

### Value for User

| Level | Definition | Examples |
|-------|-----------|----------|
| **High** | Solves critical workflow problem | Can't see incidents, can't login |
| **Medium** | Improves efficiency or experience | Faster navigation, better labels |
| **Low** | Nice to have, minor convenience | Color change, tooltip |

### Value for Business

| Level | Definition | Examples |
|-------|-----------|----------|
| **High** | Enables pilot success or revenue | Core functionality, compliance |
| **Medium** | Improves adoption or retention | Better UX, fewer support tickets |
| **Low** | Internal preference, no measurable impact | Code cleanup, refactoring |

---

## Step 4 — Risk Assessment

### Technical Risk

| Level | Definition | Examples |
|-------|-----------|----------|
| **High** | Could break existing functionality, data loss | Schema change, auth change |
| **Medium** | Could affect performance or behavior | New query, new validation |
| **Low** | Isolated change, easy to test and rollback | UI label, log format |

### Architecture Impact

| Level | Definition | Action |
|-------|-----------|--------|
| **None** | No structural change | Standard approval |
| **Minor** | Small change within existing patterns | Standard approval |
| **Major** | New component, pattern, or technology | ADR required |
| **Breaking** | Incompatible with existing architecture | Full review required |

---

## Step 5 — Effort Estimation

| Level | Definition | Examples |
|-------|-----------|----------|
| **Low** | < 4 hours | Config change, label fix |
| **Medium** | 4-16 hours | New endpoint, new widget |
| **High** | > 16 hours | New service, major refactor |

---

## Step 6 — Decision

### Decision Rules

| User Value | Business Value | Tech Risk | Architecture | Effort | Decision |
|------------|---------------|-----------|--------------|--------|----------|
| High | High | Low | None/Minor | Low/Med | **APPROVE** |
| High | High | Low | None/Minor | High | **APPROVE WITH OBSERVATIONS** |
| High | Med | Low | None/Minor | Low | **APPROVE** |
| High | Med | Medium | None/Minor | Low/Med | **APPROVE WITH OBSERVATIONS** |
| Med | Med | Low | None | Low | **APPROVE** |
| Med | Low | Low | None | Low | **APPROVE WITH OBSERVATIONS** |
| Low | Any | Any | Any | Any | **REJECT** |
| Any | Any | High | Any | Any | **REJECT** |
| Any | Any | Any | Major/Breaking | Any | **REJECT** (requires ADR) |
| Any | Any | Any | Any | High | **APPROVE WITH OBSERVATIONS** |

### Decision Output

| Verdict | Criteria |
|---------|----------|
| **APPROVE** | All criteria met, low risk, clear evidence |
| **APPROVE WITH OBSERVATIONS** | Mostly met but has concerns to document |
| **REJECT** | Missing evidence, high risk, or wrong type |

---

## Evaluation Template

```markdown
### Change Evaluation: [Title]

**Date:**
**Requester:**

#### Evidence
- **Type:** [Incident / Metric / Security / Stability / Feedback / Regulatory]
- **Description:**
- **Source:**

#### Classification
- **Type:** [Hotfix / Improvement / Feature / Architectural]
- **Pilot Allowed:** [Yes / No]

#### Value
- **User Value:** [High / Medium / Low]
- **Business Value:** [High / Medium / Low]

#### Risk
- **Technical Risk:** [High / Medium / Low]
- **Architecture Impact:** [None / Minor / Major / Breaking]

#### Effort
- **Estimated:** [Low / Medium / High]
- **Details:**

#### Decision Matrix Result
- **User Value:** ___
- **Business Value:** ___
- **Tech Risk:** ___
- **Architecture:** ___
- **Effort:** ___
- **Automatic Decision:** [APPROVE / APPROVE WITH OBSERVATIONS / REJECT]

#### Final Decision
- **Verdict:** [APPROVE / APPROVE WITH OBSERVATIONS / REJECT]
- **Justification:**
- **Conditions (if any):**
- **Architecture Check:** [Pass / ADR Required / Fail]
- **Tech Debt Impact:** [None / Created / Resolved]

#### Approval
- **Approved by:**
- **Date:**
- **Version Target:**
```

---

## Quick Reference

```
Is there evidence? ─── No ──→ REJECT
        │ Yes
        │
Is it a new feature during pilot? ─── Yes ──→ REJECT
        │ No
        │
Is tech risk High? ─── Yes ──→ REJECT
        │ No
        │
Is architecture Major/Breaking? ─── Yes ──→ ADR Required
        │ No
        │
Is user value Low? ─── Yes ──→ REJECT
        │ No
        │
Is effort High? ─── Yes ──→ APPROVE WITH OBSERVATIONS
        │ No
        │
APPROVE
```
