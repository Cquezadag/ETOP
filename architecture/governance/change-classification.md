# Change Classification

**ETOP — Product Governance v1.0**

---

## Categories

| Category | Definition | Pilot Policy |
|----------|-----------|--------------|
| **Hotfix** | Critical bug or security fix | Allowed with approval |
| **Improvement** | Enhancement to existing functionality | Allowed with evidence |
| **Feature** | New capability | Blocked during pilot |
| **Architectural Change** | Structure, pattern, or technology change | Allowed with ADR |

---

## 1. Hotfix

### Definition

A Hotfix is an emergency change that resolves a critical bug, security vulnerability, or stability issue that prevents the pilot from succeeding.

### Examples

- API returns 500 for all requests
- Data loss in telemetry persistence
- Authentication bypass vulnerability
- Platform crash under normal load

### Approval Flow

```
Incident Report → Root Cause Analysis → Fix Proposed → Quality Gate Keeper → Deploy → Document
```

### Requirements

| Requirement | Mandatory |
|-------------|-----------|
| Evidence (incident log) | Yes |
| Root cause identified | Yes |
| Fix described | Yes |
| Architecture check | Yes |
| Tests updated | Yes |
| Documentation updated | Yes |
| Product Owner approval | No (Quality Gate Keeper can approve) |
| ADR | No (unless architecture changes) |

### Response Time

| Severity | Response Time |
|----------|---------------|
| Critical (platform down) | Immediate |
| High (major feature broken) | < 4 hours |
| Medium (feature degraded) | Next regular release |

---

## 2. Improvement

### Definition

An Improvement is a change that enhances existing functionality, fixes non-critical bugs, or addresses usability issues found during the pilot.

### Examples

- Dashboard widget displays data more clearly
- API response time optimized
- Error messages made more helpful
- UI layout adjusted for better workflow

### Approval Flow

```
Observation → Evaluation → Decision Matrix → Approval → Implementation → Validation → Release
```

### Requirements

| Requirement | Mandatory |
|-------------|-----------|
| Evidence (pilot feedback, metric, incident) | Yes |
| Evaluation completed | Yes |
| Decision Matrix applied | Yes |
| Architecture check | Yes |
| Tests updated | Yes |
| Documentation updated | Yes |
| Product Owner approval | Yes (for scope) |
| ADR | No (unless architecture changes) |

### Response Time

| Priority | Target |
|----------|--------|
| High (pilot blocker) | Current sprint |
| Medium (significant improvement) | Next sprint |
| Low (nice to have) | Backlog |

---

## 3. Feature

### Definition

A Feature is a new capability that does not exist in the current platform. During the pilot, features are blocked unless there is objective evidence that pilot success depends on them.

### Examples

- Email notifications
- New adapter type
- Advanced reporting
- Multi-language support

### Pilot Policy

**BLOCKED.** No new features during the pilot.

### Exception Process

A feature may be approved during the pilot ONLY if:

| Criterion | Required |
|-----------|----------|
| Evidence shows pilot will fail without it | Yes |
| Multiple operators confirm need | Yes |
| No workaround exists | Yes |
| Product Owner approves | Yes |
| Architecture Owner approves | Yes |
| ADR is written | Yes |

### Approval Flow (Exception Only)

```
Exception Request → Evidence Review → Product Owner → Architecture Owner → ADR → Implementation → Validation → Release
```

---

## 4. Architectural Change

### Definition

An Architectural Change is a modification to the structural design, patterns, or technology stack of the platform. This includes new components, pattern changes, or technology replacements.

### Examples

- Adding a new service/project
- Changing database schema significantly
- Replacing a library
- Changing communication pattern (sync → async)
- Adding new integration point

### Approval Flow

```
Proposal → ADR Draft → Architecture Review → Decision → Approval → Implementation → Validation → Release
```

### Requirements

| Requirement | Mandatory |
|-------------|-----------|
| ADR written | Yes |
| Alternatives considered | Yes |
| Consequences documented | Yes |
| Architecture tests updated | Yes |
| Impact on other modules assessed | Yes |
| Product Owner approval | Yes |
| Architecture Owner approval | Yes |

### ADR Process

1. **Draft ADR** using standard template
2. **Review** with Architecture Owner
3. **Decision** documented in ADR
4. **Approval** from Product Owner + Architecture Owner
5. **Implementation** following ADR
6. **Validation** against architecture tests

---

## Comparison Matrix

| Aspect | Hotfix | Improvement | Feature | Architectural |
|--------|--------|-------------|---------|---------------|
| **Pilot Allowed** | Yes | Yes (evidence) | No (exception only) | Yes (ADR) |
| **Evidence Required** | Yes | Yes | Yes (exception) | Yes |
| **ADR Required** | No | No | Yes (exception) | Yes |
| **Product Owner** | No | Yes | Yes | Yes |
| **Architecture Owner** | No | No | Yes (exception) | Yes |
| **Tests Required** | Yes | Yes | Yes | Yes |
| **Documentation** | Yes | Yes | Yes | Yes |
| **Response Time** | Immediate | Sprint | Blocked | ADR process |

---

## Classification Decision Tree

```
What type of change is this?
│
├── Is it fixing a critical bug or security issue?
│   └── Yes → HOTFIX
│
├── Is it enhancing existing functionality?
│   └── Yes → IMPROVEMENT
│
├── Is it a new capability?
│   └── Yes → FEATURE (Blocked during pilot)
│
├── Is it changing structure/patterns/technology?
│   └── Yes → ARCHITECTURAL CHANGE
│
└── Other → Classify as IMPROVEMENT or escalate
```
