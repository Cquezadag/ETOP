# Release Governance Guide

**ETOP — Product Governance v1.0**

---

## Release Stages

```
Pilot (0.7.x) → Beta (0.8.x) → Release Candidate (0.9.x) → General Availability (1.0.0)
```

---

## 1. Pilot (v0.7.x)

### Purpose

Internal validation with controlled users and hardware.

### Quality Gates

| Gate | Criteria | Status |
|------|----------|--------|
| Tests | 100% passing (185 tests) | ✅ |
| Architecture | All architecture tests passing | ✅ |
| Security | No known vulnerabilities | ✅ |
| Documentation | Operational docs complete | ✅ |
| Metrics | Framework defined | ✅ |
| Governance | Framework approved | ✅ |

### Entry Criteria

| Criterion | Required |
|-----------|----------|
| Platform stable | Yes |
| Core features working | Yes |
| Security hardened | Yes |
| Operational docs ready | Yes |
| Pilot team identified | Yes |
| Hardware available | Yes |

### Exit Criteria

| Criterion | Required |
|-----------|----------|
| Pilot duration complete | 2 weeks |
| Metrics collected | Yes |
| Incidents documented | Yes |
| User feedback gathered | Yes |
| Post-pilot review complete | Yes |
| Lessons learned documented | Yes |

### Approval

| Approver | Role |
|----------|------|
| Product Owner | Pilot scope approval |
| Quality Gate Keeper | Technical readiness |

---

## 2. Beta (v0.8.x)

### Purpose

External validation with broader user base.

### Quality Gates

| Gate | Criteria |
|------|----------|
| Tests | 100% passing |
| Architecture | All tests passing |
| Security | Penetration test passed |
| Performance | Latency < 5s, 99.9% uptime |
| Documentation | User guide complete |
| Support | Support process defined |
| Monitoring | All dashboards configured |
| Pilot Issues | All critical issues resolved |

### Entry Criteria

| Criterion | Required |
|-----------|----------|
| Post-pilot review complete | Yes |
| Critical pilot issues resolved | Yes |
| Beta scope defined | Yes |
| Beta users identified | Yes |
| Support process ready | Yes |
| Monitoring configured | Yes |

### Exit Criteria

| Criterion | Required |
|-----------|----------|
| Beta duration complete | 4 weeks |
| Beta metrics collected | Yes |
| Beta incidents documented | Yes |
| Beta feedback gathered | Yes |
| Beta review complete | Yes |
| RC scope defined | Yes |

### Approval

| Approver | Role |
|----------|------|
| Product Owner | Beta scope approval |
| Architecture Owner | Architecture review |
| Quality Gate Keeper | Quality gates |
| CTO | Final approval |

---

## 3. Release Candidate (v0.9.x)

### Purpose

Final validation before production release.

### Quality Gates

| Gate | Criteria |
|------|----------|
| Tests | 100% passing |
| Architecture | All tests passing |
| Security | Full security audit passed |
| Performance | Load test passed |
| Documentation | All docs complete |
| Support | Support team trained |
| Monitoring | All alerts configured |
| Rollback | Rollback procedure tested |
| Beta Issues | All critical/high issues resolved |

### Entry Criteria

| Criterion | Required |
|-----------|----------|
| Beta review complete | Yes |
| Critical beta issues resolved | Yes |
| Security audit scheduled | Yes |
| Load test scheduled | Yes |
| Documentation reviewed | Yes |
| Support team trained | Yes |

### Exit Criteria

| Criterion | Required |
|-----------|----------|
| RC duration complete | 2 weeks |
| No critical bugs | Yes |
| Security audit passed | Yes |
| Load test passed | Yes |
| All docs finalized | Yes |
| GA scope defined | Yes |

### Approval

| Approver | Role |
|----------|------|
| Product Owner | Release scope approval |
| Architecture Owner | Architecture sign-off |
| Quality Gate Keeper | Quality gates |
| Security Lead | Security sign-off |
| CTO | Final approval |

---

## 4. General Availability (v1.0.0)

### Purpose

Production release for all users.

### Quality Gates

| Gate | Criteria |
|------|----------|
| All previous gates | Passed |
| Release notes | Complete |
| Migration guide | Complete (if applicable) |
| Support escalation | Defined |
| Incident response | Ready |
| Rollback plan | Tested |
| Communication | Planned |

### Entry Criteria

| Criterion | Required |
|-----------|----------|
| RC review complete | Yes |
| All critical bugs resolved | Yes |
| Security audit passed | Yes |
| Load test passed | Yes |
| All docs finalized | Yes |
| Support ready | Yes |
| Marketing ready | Yes |

### Final Approval

| Approver | Role |
|----------|------|
| Product Owner | Release approval |
| Architecture Owner | Architecture sign-off |
| Quality Gate Keeper | Quality sign-off |
| Security Lead | Security sign-off |
| DevOps Lead | Operations sign-off |
| CTO | Final release approval |

---

## Release Process

### Pre-Release

| Step | Owner | Action |
|------|-------|--------|
| 1 | Quality Gate Keeper | Verify all quality gates pass |
| 2 | Architecture Owner | Architecture sign-off |
| 3 | Security Lead | Security sign-off |
| 4 | Product Owner | Scope sign-off |
| 5 | CTO | Final approval |

### Release Execution

| Step | Owner | Action |
|------|-------|--------|
| 1 | Development | Version bump in Directory.Build.props |
| 2 | Development | Update CHANGELOG.md |
| 3 | Development | Update documentation |
| 4 | DevOps | Build and test |
| 5 | DevOps | Deploy to production |
| 6 | DevOps | Verify deployment |
| 7 | Quality Gate Keeper | Post-release verification |

### Post-Release

| Step | Owner | Action |
|------|-------|--------|
| 1 | DevOps | Monitor for issues |
| 2 | Product Owner | Communicate release |
| 3 | Quality Gate Keeper | Track post-release issues |
| 4 | Product Owner | Update decision log |

---

## Version Numbering

```
MAJOR.MINOR.PATCH
```

| Component | When to Increment |
|-----------|-------------------|
| MAJOR | Breaking changes, major redesign |
| MINOR | New features, significant improvements |
| PATCH | Bug fixes, minor improvements |

### Current Version History

| Version | Date | Type | Description |
|---------|------|------|-------------|
| 0.7.0 | 2026-07-14 | Minor | Production Readiness (Sprint 7) |
| 0.7.1 | 2026-07-14 | Patch | Pilot Hotfix (JWT + Auth) |
| 0.8.0 | TBD | Minor | Beta Release |
| 0.9.0 | TBD | Minor | Release Candidate |
| 1.0.0 | TBD | Major | General Availability |

---

## Hotfix Releases

### Process

```
Incident → Fix → Test → Deploy → Document
```

### Approval

| Severity | Approver |
|----------|----------|
| Critical (data loss, security) | Quality Gate Keeper (can approve immediately) |
| High (major feature broken) | Quality Gate Keeper |
| Medium | Product Owner |

### Constraints

- No new features
- No architecture changes
- Must pass all tests
- Must be documented

---

## Release Communication

| Audience | Channel | Content |
|----------|---------|---------|
| Internal team | Slack/Teams | Release notes, known issues |
| Pilot users | Email | Release notes, changes, action required |
| Beta users | Email | Release notes, changes, support contact |
| General | Blog/website | Release announcement |

---

## Rollback Procedure

### When to Rollback

| Condition | Action |
|-----------|--------|
| Critical bug in production | Rollback |
| Data loss risk | Rollback |
| Security vulnerability | Rollback |
| Performance degradation > 50% | Rollback |

### Rollback Steps

1. **Decision:** Product Owner + Quality Gate Keeper approve rollback
2. **Communication:** Notify all users
3. **Execution:** DevOps executes rollback procedure
4. **Verification:** Verify platform is stable
5. **Documentation:** Document incident and root cause
6. **Follow-up:** Plan fix for next release

---

## Governance Compliance

| Requirement | Pilot | Beta | RC | GA |
|-------------|-------|------|----|----|
| Decision Log updated | Yes | Yes | Yes | Yes |
| Architecture review | Yes | Yes | Yes | Yes |
| Security review | Yes | Yes | Yes | Yes |
| Quality gates | Yes | Yes | Yes | Yes |
| Documentation | Yes | Yes | Yes | Yes |
| Approval chain | Yes | Yes | Yes | Yes |
