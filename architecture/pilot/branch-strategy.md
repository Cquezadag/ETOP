# Branch Strategy — Pilot Phase

**ETOP — Enterprise Telecom Observability Platform**
**Effective:** 2026-07-14 (Pilot Launch)

---

## Branch Model

```
main (stable)
│
├── release/0.7.x (pilot fixes)
│   ├── fix/serial-port-permissions
│   ├── fix/dashboard-loading
│   └── hotfix/...
│
└── develop (Sprint 8+)
    ├── feature/email-notifications
    ├── feature/websocket-dashboard
    └── feature/...
```

---

## Branch Definitions

### `main`

| Property | Value |
|----------|-------|
| Purpose | Production-ready releases |
| Current version | v0.7.1 |
| Protection | Require PR review, no direct commits |
| Deploy | Automatic on merge |

### `release/0.7.x`

| Property | Value |
|----------|-------|
| Purpose | Pilot phase fixes and stabilization |
| Base | `main` at v0.7.1 |
| Accepts | Bug fixes, security patches, operational adjustments |
| Does NOT accept | New features, architecture changes |
| Merge target | `main` (after pilot) |
| Deploy | Manual after testing |

### `develop`

| Property | Value |
|----------|-------|
| Purpose | Active development (Sprint 8+) |
| Base | `main` at v0.7.1 |
| Accepts | New features, refactoring, improvements |
| Does NOT accept | Untested code, breaking changes without migration |
| Merge target | `main` (after pilot + review) |
| Deploy | Staging only |

---

## Workflow During Pilot

### Bug Fix Flow

```
1. Issue reported during pilot
2. Create branch: fix/<description> from release/0.7.x
3. Implement fix
4. Run tests (must pass)
5. PR to release/0.7.x (requires review)
6. Test fix in pilot environment
7. Merge to release/0.7.x
8. Cherry-pick to develop (if applicable)
```

### New Feature Flow (Sprint 8)

```
1. Feature planned for Sprint 8
2. Create branch: feature/<name> from develop
3. Implement feature
4. Run tests (must pass)
5. PR to develop (requires review)
6. Feature available in develop builds
```

### Release Flow

```
1. Pilot phase complete
2. All fixes merged to release/0.7.x
3. Release/0.7.x → main (PR with full review)
4. Tag release: v0.7.2 (or v0.8.0)
5. develop → main (merge Sprint 8 work)
```

---

## Rules

| Rule | Description |
|------|-------------|
| No direct commits | All changes via PR |
| Test before merge | All tests must pass |
| One review minimum | PR requires at least one approval |
| Pilot fixes first | Urgent fixes go to release/0.7.x, not develop |
| No feature mixing | Pilot fixes and new features in separate branches |
| Cherry-pick fixes | Critical fixes cherry-picked to develop |
| Document everything | All pilot fixes documented in known-issues.md |

---

## Pilot Phase Timeline

```
Week 1-2: Pilot (release/0.7.x active)
    │
    ├── Bug fixes → release/0.7.x
    ├── Sprint 8 development → develop
    │
    └── Post-Pilot Review
         │
         ├── Pilot fixes → main (v0.7.2)
         ├── Sprint 8 work → main (v0.8.0)
         │
         └── Beta Phase begins
```
