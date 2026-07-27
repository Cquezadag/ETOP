# Decision Matrix

**ETOP — Product Governance v1.0**

---

## Purpose

Automatically determine if a change should be APPROVED, APPROVED WITH OBSERVATIONS, or REJECTED based on evaluation criteria.

---

## Input Variables

| Variable | Values |
|----------|--------|
| **Evidence Exists** | Yes / No |
| **Change Type** | Hotfix / Improvement / Feature / Architectural |
| **User Value** | High / Medium / Low |
| **Business Value** | High / Medium / Low |
| **Technical Risk** | High / Medium / Low |
| **Architecture Impact** | None / Minor / Major / Breaking |
| **Effort** | Low / Medium / High |

---

## Decision Rules

### Rule 1 — Evidence Gate

| Evidence Exists | Decision |
|----------------|----------|
| No | **REJECT** |

*No exceptions. No evidence = No change.*

---

### Rule 2 — Pilot Feature Gate

| Change Type | During Pilot | Decision |
|-------------|--------------|----------|
| Feature | Yes | **REJECT** |

*Unless: Evidence shows pilot success depends on it AND Product Owner approves.*

---

### Rule 3 — Technical Risk Gate

| Technical Risk | Decision |
|----------------|----------|
| High | **REJECT** |

*High risk requires separate risk mitigation plan before approval.*

---

### Rule 4 — Architecture Gate

| Architecture Impact | ADR Status | Decision |
|--------------------|------------|----------|
| Major | Not Submitted | **REJECT** |
| Breaking | Not Submitted | **REJECT** |
| Major | Submitted | **APPROVE WITH OBSERVATIONS** |
| Major | Approved | Continue to Rule 5 |

---

### Rule 5 — Value Gate

| User Value | Business Value | Decision |
|------------|---------------|----------|
| Low | Low | **REJECT** |
| Low | Medium | **REJECT** |
| Low | High | **APPROVE WITH OBSERVATIONS** |
| Medium | Low | **APPROVE WITH OBSERVATIONS** |
| Medium | Medium | Continue to Rule 6 |
| Medium | High | Continue to Rule 6 |
| High | Low | Continue to Rule 6 |
| High | Medium | Continue to Rule 6 |
| High | High | Continue to Rule 6 |

---

### Rule 6 — Effort Gate

| Effort | User Value | Business Value | Decision |
|--------|------------|---------------|----------|
| High | Medium | Medium | **APPROVE WITH OBSERVATIONS** |
| High | Medium | High | **APPROVE WITH OBSERVATIONS** |
| High | High | Medium | **APPROVE WITH OBSERVATIONS** |
| High | High | High | **APPROVE WITH OBSERVATIONS** |
| Medium | Medium+ | Medium+ | **APPROVE** |
| Low | Medium+ | Medium+ | **APPROVE** |

---

## Complete Decision Matrix

| Evidence | Type | User Value | Biz Value | Risk | Arch | Effort | Decision |
|----------|------|------------|-----------|------|------|--------|----------|
| No | Any | Any | Any | Any | Any | Any | **REJECT** |
| Yes | Feature | Any | Any | Any | Any | Any | **REJECT** |
| Yes | Any | Any | Any | High | Any | Any | **REJECT** |
| Yes | Any | Any | Any | Any | Major | No ADR | **REJECT** |
| Yes | Any | Any | Any | Any | Breaking | No ADR | **REJECT** |
| Yes | Hotfix | High | High | Low | None | Low | **APPROVE** |
| Yes | Hotfix | High | High | Low | None | Med | **APPROVE** |
| Yes | Hotfix | High | High | Low | None | High | **APPROVE WITH OBSERVATIONS** |
| Yes | Hotfix | High | Med | Low | None | Low | **APPROVE** |
| Yes | Hotfix | High | Med | Low | Minor | Low | **APPROVE** |
| Yes | Hotfix | Med | Med | Low | None | Low | **APPROVE** |
| Yes | Improvement | High | High | Low | None | Low | **APPROVE** |
| Yes | Improvement | High | High | Low | None | Med | **APPROVE** |
| Yes | Improvement | High | High | Low | Minor | Low | **APPROVE** |
| Yes | Improvement | High | Med | Low | None | Low | **APPROVE** |
| Yes | Improvement | High | Med | Med | None | Low | **APPROVE WITH OBSERVATIONS** |
| Yes | Improvement | Med | Med | Low | None | Low | **APPROVE** |
| Yes | Improvement | Med | High | Low | None | Low | **APPROVE** |
| Yes | Improvement | Med | Med | Low | None | Med | **APPROVE WITH OBSERVATIONS** |
| Yes | Improvement | Low | Any | Any | Any | Any | **REJECT** |
| Yes | Improvement | Med | Low | Any | Any | Any | **APPROVE WITH OBSERVATIONS** |
| Yes | Architectural | High | High | Low | Major | Med | **APPROVE WITH OBSERVATIONS** |
| Yes | Architectural | High | High | Med | Major | High | **APPROVE WITH OBSERVATIONS** |

---

## Visual Decision Flow

```
                    ┌─────────────────┐
                    │ Evidence Exists? │
                    └─────────────────┘
                           │
              No ──────────┼────────── Yes
              │            │             │
              ▼            │             ▼
          ┌────────┐       │    ┌─────────────────┐
          │ REJECT │       │    │ New Feature in   │
          └────────┘       │    │ Pilot?           │
                           │    └─────────────────┘
                           │           │
                           │    Yes ───┼─── No
                           │    │      │      │
                           │    ▼      │      ▼
                           │ ┌────────┐│  ┌─────────────────┐
                           │ │ REJECT ││  │ Tech Risk High?  │
                           │ └────────┘│  └─────────────────┘
                           │           │         │
                           │           │  Yes ───┼─── No
                           │           │  │      │      │
                           │           │  ▼      │      ▼
                           │           │┌────────┐│  ┌─────────────────┐
                           │           ││ REJECT ││  │ Arch Major/Break │
                           │           │└────────┘│  │ without ADR?     │
                           │           │          │  └─────────────────┘
                           │           │          │         │
                           │           │          │  Yes ───┼─── No
                           │           │          │  │      │      │
                           │           │          │  ▼      │      ▼
                           │           │          │┌────────┐│  ┌─────────────────┐
                           │           │          ││ REJECT ││  │ User Value Low?  │
                           │           │          │└────────┘│  └─────────────────┘
                           │           │          │          │         │
                           │           │          │          │  Yes ───┼─── No
                           │           │          │          │  │      │      │
                           │           │          │          │  ▼      │      ▼
                           │           │          │          │┌────────┐│  ┌─────────────────┐
                           │           │          │          ││ REJECT ││  │ Effort High?     │
                           │           │          │          │└────────┘│  └─────────────────┘
                           │           │          │          │          │         │
                           │           │          │          │          │  Yes ───┼─── No
                           │           │          │          │          │  │      │      │
                           │           │          │          │          │  ▼      │      ▼
                           │           │          │          │          │┌────────┐│  ┌────────┐
                           │           │          │          │          ││APPROVE ││  │APPROVE │
                           │           │          │          │          ││WITH    ││  │        │
                           │           │          │          │          ││OBS     ││  └────────┘
                           │           │          │          │          │└────────┘│
```

---

## Summary

| Decision | When |
|----------|------|
| **APPROVE** | Evidence exists, not a pilot feature, low risk, architecture clean, user value Medium+, effort proportional |
| **APPROVE WITH OBSERVATIONS** | Mostly meets criteria but has one concern (high effort, architecture impact with ADR, or mixed value) |
| **REJECT** | No evidence, new feature in pilot, high risk, or architecture breaking without ADR |
