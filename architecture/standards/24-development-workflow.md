# Chapter 24 — Development Workflow

## 24.1 Branching Strategy

### Branch Types

```
main (production)
├── develop (integration)
│   ├── feature/ETOP-123-add-device-api
│   ├── feature/ETOP-456-alarm-correlation
│   ├── fix/ETOP-789-telemetry-gap
│   └── chore/ETOP-012-dependency-update
├── release/1.2.0 (release stabilization)
└── hotfix/ETOP-999-critical-fix (emergency fix)
```

### Branch Rules

| Branch | From | Merge To | Protection |
|--------|------|----------|------------|
| `main` | `release/*` | — | PR required, 2 approvals, CI must pass |
| `develop` | `feature/*`, `fix/*` | `release/*` | PR required, 1 approval, CI must pass |
| `feature/*` | `develop` | `develop` | PR required, 1 approval |
| `fix/*` | `develop` | `develop` | PR required, 1 approval |
| `release/*` | `develop` | `main` + `develop` | PR required, 2 approvals |
| `hotfix/*` | `main` | `main` + `develop` | PR required, 2 approvals, expedited |

## 24.2 Commit Convention

### Format

```
<type>(<scope>): <subject>

<body>

<footer>
```

### Type Scope Matrix

| Type | Scope Examples |
|------|---------------|
| `feat` | `devices`, `alarms`, `commands`, `api`, `ui`, `workflow` |
| `fix` | `telemetry`, `auth`, `database`, `cache`, `adapter` |
| `docs` | `readme`, `adr`, `handbook`, `api-docs` |
| `test` | `unit`, `integration`, `e2e`, `arch` |
| `chore` | `ci`, `deps`, `docker`, `terraform` |

### Rules

- Subject line max 72 characters
- Use imperative mood ("add feature" not "added feature")
- Body wraps at 80 characters
- Reference issue in footer

## 24.3 Pull Request Process

### PR Template

```markdown
## Summary
{Brief description of changes}

## Related Issue
Closes #{issue-number}

## Type of Change
- [ ] Feature
- [ ] Bug fix
- [ ] Refactoring
- [ ] Documentation
- [ ] Tests
- [ ] CI/CD
- [ ] Other

## Testing
- [ ] Unit tests added/updated
- [ ] Integration tests added/updated
- [ ] Manual testing performed

## Checklist
- [ ] Code follows project style guidelines
- [ ] Self-review completed
- [ ] Comments added for complex code
- [ ] Documentation updated
- [ ] No new warnings
- [ ] Tests pass locally
- [ ] Architecture tests pass
- [ ] Security scan clean

## Screenshots (if applicable)
{Before/After screenshots}

## Deployment Notes
{Any special deployment considerations}
```

### Review Checklist

| Reviewer | Focus Areas |
|----------|------------|
| **Tech Lead** | Architecture, patterns, complexity |
| **Peer Engineer** | Code quality, correctness, tests |
| **Security** | Security implications, secrets, auth |
| **SRE** | Operational impact, observability, performance |

### Review SLA

| PR Size | Review SLA |
|---------|-----------|
| Small (< 200 lines) | 4 hours |
| Medium (200-500 lines) | 8 hours |
| Large (500-1000 lines) | 24 hours |
| XL (> 1000 lines) | 48 hours (consider splitting) |

## 24.4 Release Process

### Release Flow

```
1. Create release branch from develop
   └── release/1.2.0

2. Stabilization phase
   ├── Bug fixes only (no features)
   ├── Version bump
   └── Changelog update

3. QA sign-off
   ├── Regression testing
   ├── Performance testing
   └── Security scanning

4. Merge to main
   ├── Tag with version (v1.2.0)
   └── Deploy to production

5. Merge back to develop
   └── Sync release fixes
```

### Version Numbering

```
MAJOR.MINOR.PATCH

MAJOR — Breaking API changes, major feature additions
MINOR — New features, backward-compatible
PATCH — Bug fixes, security patches

Examples:
1.0.0 → 1.0.1 (bug fix)
1.0.1 → 1.1.0 (new feature)
1.1.0 → 2.0.0 (breaking change)
```

### Changelog Format

```markdown
# Changelog

## [1.2.0] - 2026-07-13

### Added
- Bulk device registration endpoint
- Webhook retry mechanism
- Custom dashboard widgets

### Changed
- Improved telemetry ingestion performance by 40%
- Updated alarm correlation algorithm

### Fixed
- Fixed alarm escalation timing issue
- Fixed device status not updating after command completion

### Security
- Updated dependency with CVE-2026-XXXX
- Added rate limiting to authentication endpoints

### Deprecated
- GET /api/v1/legacy/devices (use GET /api/v1/devices instead)
```

## 24.5 CI/CD Pipeline

```yaml
# .github/workflows/ci.yml
name: CI

on:
  push:
    branches: [develop, main]
  pull_request:
    branches: [develop, main]

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'
      
      - name: Restore dependencies
        run: dotnet restore
      
      - name: Build
        run: dotnet build --no-restore --configuration Release
      
      - name: Unit Tests
        run: dotnet test --no-build --configuration Release --logger trx --results-directory TestResults
      
      - name: Architecture Tests
        run: dotnet test --no-build --configuration Release --filter Category=Architecture
      
      - name: Code Coverage
        run: dotnet test --no-build --configuration Release /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura
      
      - name: SonarQube Analysis
        uses: sonarqube-scan-action@v3
      
      - name: Security Scan
        uses: aquasecurity/trivy-action@master
        with:
          scan-type: 'fs'
          scan-ref: '.'
      
      - name: Build Docker Image
        run: docker build -t etop:${{ github.sha }} .
      
      - name: Push to Registry
        if: github.ref == 'refs/heads/main'
        run: |
          docker tag etop:${{ github.sha }} ghcr.io/etop/platform:${{ github.sha }}
          docker push ghcr.io/etop/platform:${{ github.sha }}
      
      - name: Deploy to Staging
        if: github.ref == 'refs/heads/develop'
        run: |
          helm upgrade --install etop-staging ./helm/etop \
            --namespace staging \
            --set image.tag=${{ github.sha }} \
            --wait --timeout 300s
      
      - name: Deploy to Production
        if: github.ref == 'refs/heads/main'
        run: |
          helm upgrade --install etop-prod ./helm/etop \
            --namespace production \
            --set image.tag=${{ github.sha }} \
            --wait --timeout 600s
```

## 24.6 Environment Strategy

| Environment | Purpose | Deploy Trigger | Data |
|-------------|---------|---------------|------|
| **Local** | Development | Manual | Synthetic |
| **Dev** | Feature development | Push to feature branch | Synthetic |
| **Staging** | Pre-production testing | Push to develop | Anonymized production |
| **Production** | Live system | Push to main | Real data |

## 24.7 Feature Flags

```json
{
  "flags": {
    "new_alarm_correlation": {
      "enabled": true,
      "rolloutPercentage": 50,
      "allowedTenants": ["tenant-001", "tenant-002"],
      "description": "New alarm correlation algorithm"
    },
    "ai_root_cause_analysis": {
      "enabled": false,
      "rolloutPercentage": 0,
      "description": "AI-powered root cause analysis"
    }
  }
}
```
