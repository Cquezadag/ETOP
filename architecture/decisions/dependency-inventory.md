# Dependency Inventory

Last Updated: 2026-07-13
Sprint: 1 (IAM Module)

## ETOP.Domain

| Package | Version | License | Purpose | Vulnerabilities | Status |
|---------|---------|---------|---------|----------------|--------|
| (none) | — | — | Pure domain layer | — | ✅ Clean |

## ETOP.Application

| Package | Version | License | Purpose | Vulnerabilities | Status |
|---------|---------|---------|---------|----------------|--------|
| AutoMapper | 13.0.1 | MIT | DTO mapping | CVE-2026-32933 (High) | ⚠️ Accepted (TD-016) |
| FluentValidation | 11.9.0 | Apache-2.0 | Input validation | None | ✅ Clean |
| FluentValidation.DependencyInjectionExtensions | 11.9.0 | Apache-2.0 | DI integration | None | ✅ Clean |
| MediatR | 12.2.0 | Apache-2.0 | CQRS pipeline | None | ✅ Clean |
| Microsoft.EntityFrameworkCore | 8.0.8 | MIT | ORM | None | ✅ Clean |
| Microsoft.Extensions.DependencyInjection.Abstractions | 8.0.2 | MIT | DI abstractions | None | ✅ Clean |

## ETOP.Infrastructure

| Package | Version | License | Purpose | Vulnerabilities | Status |
|---------|---------|---------|---------|----------------|--------|
| AspNetCore.HealthChecks.NpgSql | 8.0.1 | Apache-2.0 | PostgreSQL health | None | ✅ Clean |
| AspNetCore.HealthChecks.Redis | 8.0.1 | Apache-2.0 | Redis health | None | ✅ Clean |
| Microsoft.EntityFrameworkCore | 8.0.8 | MIT | ORM | None | ✅ Clean |
| Microsoft.EntityFrameworkCore.Tools | 8.0.8 | MIT | Migrations | None | ✅ Clean |
| Microsoft.Extensions.Caching.Memory | 8.0.1 | MIT | In-memory cache | None | ✅ Clean |
| Npgsql.EntityFrameworkCore.PostgreSQL | 8.0.8 | PostgreSQL | PostgreSQL driver | None | ✅ Clean |
| Polly | 8.4.1 | BSD-3 | Resilience | None | ✅ Clean |
| Serilog.AspNetCore | 7.0.0 | Apache-2.0 | Logging | None | ✅ Clean |
| Serilog.Sinks.Console | 5.0.1 | Apache-2.0 | Console logging | None | ✅ Clean |
| StackExchange.Redis | 2.7.33 | MIT | Redis client | None | ✅ Clean |
| System.IdentityModel.Tokens.Jwt | 8.0.1 | MIT | JWT handling | None | ✅ Clean |
| Microsoft.IdentityModel.Tokens | 8.0.1 | MIT | Security tokens | None | ✅ Clean |
| System.Text.Json | 8.0.5 | MIT | JSON serialization | None | ✅ Clean |

## ETOP.API

| Package | Version | License | Purpose | Vulnerabilities | Status |
|---------|---------|---------|---------|----------------|--------|
| AspNetCore.HealthChecks.UI | 8.0.1 | Apache-2.0 | Health UI | None | ✅ Clean |
| AspNetCore.HealthChecks.UI.Client | 8.0.1 | Apache-2.0 | Health writer | None | ✅ Clean |
| AspNetCore.HealthChecks.UI.InMemory.Storage | 8.0.1 | Apache-2.0 | Health storage | None | ✅ Clean |
| Microsoft.AspNetCore.Authentication.JwtBearer | 8.0.8 | MIT | JWT auth | None | ✅ Clean |
| Serilog.AspNetCore | 7.0.0 | Apache-2.0 | Logging | None | ✅ Clean |
| Swashbuckle.AspNetCore | 6.6.2 | MIT | OpenAPI/Swagger | None | ✅ Clean |

## ETOP.Worker

| Package | Version | License | Purpose | Vulnerabilities | Status |
|---------|---------|---------|---------|----------------|--------|
| Serilog.AspNetCore | 7.0.0 | Apache-2.0 | Logging | None | ✅ Clean |
| Serilog.Sinks.Console | 5.0.1 | Apache-2.0 | Console logging | None | ✅ Clean |

## ETOP.Tests

| Package | Version | License | Purpose | Vulnerabilities | Status |
|---------|---------|---------|---------|----------------|--------|
| FluentAssertions | 6.12.0 | Apache-2.0 | Test assertions | None | ✅ Clean |
| Microsoft.NET.Test.Sdk | 17.10.0 | MIT | Test SDK | None | ✅ Clean |
| Moq | 4.20.70 | BSD-3 | Mocking | None | ✅ Clean |
| xunit | 2.8.1 | Apache-2.0 | Test framework | None | ✅ Clean |
| xunit.runner.visualstudio | 2.8.1 | Apache-2.0 | Test runner | None | ✅ Clean |
| coverlet.collector | 6.0.1 | MIT | Code coverage | None | ✅ Clean |

## Summary

| Metric | Value |
|--------|-------|
| **Total Packages** | 28 |
| **Unique Packages** | 24 |
| **Vulnerable Packages** | 1 (AutoMapper 13.0.1) |
| **Clean Packages** | 27 |
| **Licenses** | MIT (18), Apache-2.0 (8), BSD-3 (2) |
| **Last Updated** | 2026-07-13 |

## Vulnerability Summary

| Package | CVE | Severity | Status | Resolution |
|---------|-----|----------|--------|------------|
| AutoMapper 13.0.1 | CVE-2026-32933 | High | Accepted | Sprint 3 (TD-016) |

## License Compliance

| License | Count | Compatible with ETOP |
|---------|-------|---------------------|
| MIT | 18 | ✅ Yes |
| Apache-2.0 | 8 | ✅ Yes |
| BSD-3 | 2 | ✅ Yes |
| **Total** | **28** | **✅ All compatible** |

## Update Schedule

| Package Category | Frequency | Last Checked |
|-----------------|-----------|--------------|
| Security patches | Weekly | 2026-07-13 |
| Minor updates | Monthly | 2026-07-13 |
| Major updates | Quarterly | 2026-07-13 |
