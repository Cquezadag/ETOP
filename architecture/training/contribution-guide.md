# Contribution Guide

**ETOP — Enterprise Telecom Observability Platform**

---

## 1. Branch Strategy

### Branches

| Branch | Purpose | Protected |
|--------|---------|-----------|
| `main` | Stable release (v0.7.1) | Yes |
| `release/0.7.x` | Pilot fixes only | Yes |
| `develop` | Sprint 8+ features | Yes |
| `feature/*` | New features | No |
| `bugfix/*` | Bug fixes | No |
| `hotfix/*` | Critical fixes | No |

### Flow

```
feature/* ──────→ develop ──────→ release/* ──────→ main
                      │
bugfix/* ────────────┘
                      │
hotfix/* ────────────→ main (cherry-pick to develop)
```

### Branch Naming

```
feature/TICKET-123-add-email-notifications
bugfix/TICKET-456-fix-telemetry-latency
hotfix/TICKET-789-fix-security-vulnerability
```

---

## 2. Commit Conventions

### Format

```
<type>(<scope>): <subject>

<body>

<footer>
```

### Types

| Type | When to Use |
|------|-------------|
| `feat` | New feature |
| `fix` | Bug fix |
| `docs` | Documentation only |
| `style` | Formatting (no code change) |
| `refactor` | Code restructuring (no feature/fix) |
| `test` | Adding/updating tests |
| `chore` | Build, CI, tooling |
| `perf` | Performance improvement |
| `security` | Security fix |

### Scope

| Scope | Description |
|-------|-------------|
| `api` | API layer |
| `domain` | Domain layer |
| `application` | Application layer |
| `infrastructure` | Infrastructure layer |
| `client` | Frontend |
| `adapter` | Device adapter |
| `docs` | Documentation |
| `ci` | CI/CD |

### Examples

```bash
feat(adapter): add support for Iridium GO
fix(api): correct telemetry endpoint response
docs(handbook): update architecture section
test(integration): add dashboard endpoint tests
perf(query): optimize telemetry aggregation
security(auth): validate JWT key length
```

### Rules

- Subject line max 72 characters
- Use imperative mood ("add feature" not "added feature")
- Reference issue number in footer
- One logical change per commit

---

## 3. Pull Requests

### PR Template

```markdown
## Description

[What does this PR do?]

## Type of Change

- [ ] Bug fix
- [ ] New feature
- [ ] Breaking change
- [ ] Documentation update
- [ ] Refactoring
- [ ] Performance improvement
- [ ] Security fix

## Evidence

[What evidence justifies this change?]

## Testing

[What tests were run?]

## Checklist

- [ ] Code follows project conventions
- [ ] Self-review completed
- [ ] Documentation updated
- [ ] Tests added/updated
- [ ] No breaking changes (or documented)
- [ ] Security considerations addressed
- [ ] Architecture tests pass
```

### PR Rules

| Rule | Requirement |
|------|-------------|
| Title | Follows commit convention |
| Description | Completed |
| Evidence | Provided (during pilot) |
| Tests | All passing |
| Review | At least 1 approval |
| CI | Green |
| Documentation | Updated if needed |

---

## 4. Code Review

### Review Checklist

| Category | Check |
|----------|-------|
| **Correctness** | Does it do what it claims? |
| **Tests** | Are tests comprehensive? |
| **Architecture** | Follows Clean Architecture? |
| **Naming** | Clear, consistent naming? |
| **Security** | No vulnerabilities introduced? |
| **Performance** | No performance regressions? |
| **Documentation** | Updated if needed? |

### Review Principles

1. **Be constructive** — Suggest improvements, don't criticize
2. **Be specific** — Point to exact lines and explain why
3. **Be timely** — Review within 24 hours
4. **Be respectful** — Remember there's a person behind the code

### Approval Requirements

| Change Type | Approvals Required |
|-------------|-------------------|
| Bug fix | 1 |
| Feature | 1 |
| Architecture change | 2 (including Architecture Owner) |
| Security fix | 2 (including Security Lead) |

---

## 5. Quality Gates

### Pre-Commit

| Gate | Command |
|------|---------|
| Build | `dotnet build` |
| Tests | `dotnet test` |
| Lint | `dotnet format --verify-no-changes` |

### Pre-Merge

| Gate | Criteria |
|------|----------|
| All tests passing | 185/185 |
| Architecture tests passing | 17/17 |
| Code review approved | Yes |
| Documentation updated | Yes |
| CHANGELOG updated | Yes |

### Pre-Release

| Gate | Criteria |
|------|----------|
| All pre-merge gates | Passed |
| Security scan | No vulnerabilities |
| Performance test | No regressions |
| Integration test | All passing |

---

## 6. Definition of Done

### For Code

- [ ] Code compiles without errors
- [ ] All tests pass
- [ ] Architecture tests pass
- [ ] Code reviewed and approved
- [ ] Documentation updated
- [ ] CHANGELOG updated
- [ ] No security vulnerabilities
- [ ] No performance regressions

### For Features

- [ ] All "For Code" items
- [ ] Feature works end-to-end
- [ ] Edge cases handled
- [ ] Error handling implemented
- [ ] User-facing documentation updated

### For Bug Fixes

- [ ] All "For Code" items
- [ ] Root cause identified
- [ ] Fix verified
- [ ] Regression test added
- [ ] Incident documented (if during pilot)

---

## 7. Change-Specific Criteria

### Hotfix

| Criterion | Requirement |
|-----------|-------------|
| Evidence | Incident report |
| Root cause | Identified |
| Tests | Regression test added |
| Review | 1 approval |
| Documentation | Incident log updated |
| Deployment | Immediate |

### Feature

| Criterion | Requirement |
|-----------|-------------|
| Evidence | Product requirement |
| Design | Documented |
| Tests | Unit + integration |
| Review | 1 approval |
| Documentation | Handbook + CHANGELOG |
| Deployment | Next release |

### Architectural Change

| Criterion | Requirement |
|-----------|-------------|
| ADR | Written and approved |
| Impact analysis | Completed |
| Tests | Architecture tests updated |
| Review | 2 approvals (incl. Architecture Owner) |
| Documentation | Handbook updated |
| Deployment | Next release |

---

## 8. Development Workflow

### Daily Workflow

1. **Pull** latest from branch
2. **Create** feature/bugfix branch
3. **Develop** with tests
4. **Run** quality gates locally
5. **Push** and create PR
6. **Respond** to review feedback
7. **Merge** when approved

### Sprint Workflow (Post-Pilot)

1. **Sprint Planning** — Select stories
2. **Development** — Implement with tests
3. **Code Review** — Peer review
4. **Quality Gates** — All passing
5. **Sprint Review** — Demo to stakeholders
6. **Sprint Retro** — Process improvement

---

## 9. Pilot-Specific Rules

During the pilot (v0.7.x), additional rules apply:

| Rule | Requirement |
|------|-------------|
| Evidence | Every change needs evidence |
| Classification | Hotfix/Improvement only (no Features) |
| Approval | Quality Gate Keeper must approve |
| Scope | No scope expansion |
| Documentation | Product Decision Log updated |

### Valid Evidence Types

- Pilot incident
- Operational metric
- Security risk
- Stability problem
- Repeated user feedback
- Regulatory requirement

---

## 10. Getting Help

| Resource | Location |
|----------|----------|
| Architecture Handbook | `architecture/handbook/` |
| Contribution Guide | This document |
| Governance Framework | `architecture/governance/` |
| Team Chat | Slack/Teams channel |
