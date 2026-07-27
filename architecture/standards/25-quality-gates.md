# Chapter 25 — Quality Gates

## 25.1 Quality Gate Definition

Every change must pass through quality gates before being merged to `develop` or `main`. No exceptions.

```
┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│  Code    │────►│  Static  │────►│  Test    │────►│  Review  │
│  Written │     │  Analysis│     │  Suite   │     │          │
└──────────┘     └──────────┘     └──────────┘     └────┬─────┘
                                                         │
                                                         ▼
┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│  Merge   │◄────│  Deploy  │◄────│Security  │◄────│Performance│
│          │     │  Gate    │     │  Scan    │     │  Check   │
└──────────┘     └──────────┘     └──────────┘     └──────────┘
```

## 25.2 Gate Criteria

### Gate 1: Code Quality

| Metric | Minimum | Target | Enforcement |
|--------|---------|--------|-------------|
| **Build status** | Passing | Passing | CI pipeline |
| **Code coverage (overall)** | 70% | 80% | CI pipeline |
| **Code coverage (new code)** | 80% | 90% | CI pipeline |
| **Critical SonarQube issues** | 0 | 0 | CI pipeline (block) |
| **Major SonarQube issues** | 0 | 0 | CI pipeline (block) |
| **Code smells** | < 10 | 0 | CI pipeline (warning) |
| **Duplicated lines** | < 3% | < 1% | CI pipeline (warning) |
| **Cognitive complexity** | < 20 | < 10 | CI pipeline (warning) |

### Gate 2: Testing

| Metric | Minimum | Target | Enforcement |
|--------|---------|--------|-------------|
| **Unit tests pass** | 100% | 100% | CI pipeline (block) |
| **Integration tests pass** | 100% | 100% | CI pipeline (block) |
| **Architecture tests pass** | 100% | 100% | CI pipeline (block) |
| **No skipped tests** | 0 | 0 | CI pipeline (block) |
| **Test execution time** | < 10 min | < 5 min | CI pipeline (warning) |
| **Mutation testing score** | 60% | 80% | CI pipeline (warning) |

### Gate 3: Security

| Metric | Minimum | Target | Enforcement |
|--------|---------|--------|-------------|
| **Critical CVEs** | 0 | 0 | CI pipeline (block) |
| **High CVEs** | 0 | 0 | CI pipeline (block) |
| **Medium CVEs** | < 5 | 0 | CI pipeline (warning) |
| **Secrets detected** | 0 | 0 | CI pipeline (block) |
| **SAST critical findings** | 0 | 0 | CI pipeline (block) |
| **SAST high findings** | 0 | 0 | CI pipeline (block) |
| **Dependency audit** | Pass | Pass | CI pipeline (block) |

### Gate 4: Performance

| Metric | Minimum | Target | Enforcement |
|--------|---------|--------|-------------|
| **API response time (p95)** | < 500ms | < 200ms | Performance test |
| **API response time (p99)** | < 1000ms | < 500ms | Performance test |
| **Throughput** | > 1000 req/s | > 5000 req/s | Performance test |
| **Memory usage** | < 512MB | < 256MB | Runtime monitoring |
| **CPU usage** | < 80% | < 50% | Runtime monitoring |
| **No memory leaks** | Pass | Pass | Memory profiler |

### Gate 5: Documentation

| Metric | Minimum | Target | Enforcement |
|--------|---------|--------|-------------|
| **API docs updated** | Yes (if API changed) | Yes | PR review |
| **README updated** | If needed | Yes | PR review |
| **Changelog updated** | Yes (for releases) | Yes | PR review |
| **ADR written** | If architecture change | Yes | PR review |
| **Code comments** | For complex logic | For all public APIs | PR review |

### Gate 6: Architecture

| Metric | Minimum | Target | Enforcement |
|--------|---------|--------|-------------|
| **No circular dependencies** | Pass | Pass | Architecture tests |
| **Module isolation** | Pass | Pass | Architecture tests |
| **Dependency rules** | Pass | Pass | Architecture tests |
| **Interface segregation** | Pass | Pass | Architecture tests |
| **No God classes** | < 300 lines | < 200 lines | SonarQube |
| **No God methods** | < 50 lines | < 30 lines | SonarQube |

## 25.3 Gate Enforcement

### CI Pipeline Gates

```yaml
# Pipeline stages with quality gates
stages:
  - build
  - test
  - quality-gate
  - security-scan
  - performance-test
  - deploy-staging
  - integration-test
  - deploy-production

# Each stage must pass before proceeding
quality-gate:
  script:
    - dotnet test --filter Category=Unit
    - dotnet test --filter Category=Architecture
    - dotnet sonarscanner end
    - |
      COVERAGE=$(cat coverage.cobertura.xml | grep line-rate | head -1 | grep -oP 'line-rate="\K[^"]+')
      if [ $(echo "$COVERAGE < 0.70" | bc -l) -eq 1 ]; then
        echo "Coverage $COVERAGE is below 70% threshold"
        exit 1
      fi
```

### PR Merge Requirements

| Branch | Required Checks |
|--------|----------------|
| `develop` | Build + Unit Tests + Architecture Tests + 1 Approval |
| `main` | All of the above + Integration Tests + Security Scan + Performance Test + 2 Approvals |

## 25.4 Monitoring Quality Post-Deployment

| Metric | Alert Threshold | Action |
|--------|----------------|--------|
| Error rate | > 1% | Page on-call |
| p99 latency | > 2s | Alert team |
| Memory usage | > 80% | Alert team |
| CPU usage | > 80% | Alert team |
| Test coverage drop | > 5% | Block release |
| Security scan failure | Any critical | Block release |

## 25.5 Technical Debt Management

### Debt Tracking

| Category | Priority | Example |
|----------|----------|---------|
| **Critical** | Fix immediately | Security vulnerability, data loss risk |
| **High** | Fix within 1 sprint | Performance degradation, flaky test |
| **Medium** | Fix within 1 month | Code duplication, missing tests |
| **Low** | Fix when convenient | Naming inconsistency, minor refactoring |

### Debt Budget

- **20% of each sprint** allocated to technical debt reduction
- **Zero tolerance** for critical debt
- **Debt items** tracked in backlog with `tech-debt` label
- **Debt ratio** tracked monthly (target: < 5%)

### Debt Metrics

| Metric | Target | Current |
|--------|--------|---------|
| SonarQube technical debt ratio | < 5% | Track |
| Code duplication | < 3% | Track |
| Missing tests | < 100 | Track |
| Outdated dependencies | < 5 critical | Track |
| Architecture violations | 0 | Track |
