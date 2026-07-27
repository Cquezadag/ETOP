# ETOP v0.1.0-alpha Release Notes

**Release Date:** 2026-07-13
**Sprint:** 1 — IAM Module
**Status:** Alpha (Internal Testing Only)

---

## Overview

ETOP v0.1.0-alpha delivers the foundational Identity and Access Management (IAM) module, establishing the core authentication and authorization infrastructure for the platform.

## Highlights

### Authentication & Authorization
- JWT-based authentication with 15-minute token expiry
- PBKDF2 password hashing (100,000 iterations, SHA256)
- Role-based access control (RBAC)
- Permission-based claims in JWT tokens

### API Endpoints
| Endpoint | Method | Auth | Description |
|----------|--------|------|-------------|
| `/api/auth/register` | POST | None | Register new user |
| `/api/auth/login` | POST | None | Authenticate and receive JWT |
| `/api/users` | GET | JWT | List users with pagination |
| `/api/roles` | POST | JWT + Admin | Create new role |

### Documentation
- Swagger/OpenAPI documentation available at `/swagger`
- Health checks at `/health`
- Health UI at `/health-ui`

## Technical Specifications

| Component | Version |
|-----------|---------|
| .NET | 8.0 |
| PostgreSQL | 16 |
| Redis | 7 |
| RabbitMQ | 3.x |

## Security

| Feature | Implementation |
|---------|---------------|
| Password Hashing | PBKDF2, 100k iterations, SHA256 |
| JWT Signing | HS256 |
| Token Expiry | 15 minutes |
| Refresh Tokens | Generated (not persisted) |
| MFA | Framework ready (not implemented) |

## Known Limitations

1. **No refresh token persistence** — Tokens cannot be rotated or revoked
2. **No rate limiting** — Authentication endpoints vulnerable to brute force
3. **No email verification** — Users can register with any email
4. **No password reset** — Account recovery requires admin intervention
5. **AutoMapper vulnerability** — CVE-2026-32933 accepted risk (low exploitability)

## Dependencies

| Package | Version | License | Status |
|---------|---------|---------|--------|
| AutoMapper | 13.0.1 | MIT | ⚠️ CVE-2026-32933 |
| MediatR | 12.2.0 | Apache-2.0 | ✅ Clean |
| FluentValidation | 11.9.0 | Apache-2.0 | ✅ Clean |
| EF Core | 8.0.8 | MIT | ✅ Clean |
| Serilog | 7.0.0 | Apache-2.0 | ✅ Clean |

Full dependency inventory: `architecture/decisions/dependency-inventory.md`

## Test Results

```
Total Tests:     80
Passed:          80
Failed:          0
Skipped:         0
Duration:        0.36s
```

## Build Information

```
Build:           ✅ 0 errors, 0 warnings
Architecture:    Clean Architecture
DDD:             Aggregate Roots, Value Objects, Domain Events
CQRS:            Commands, Queries, Handlers
```

## Upgrade Path

This is an alpha release. There are no previous versions to upgrade from.

## Next Release (v0.2.0-alpha)

Planned for Sprint 2:
- Organizations module
- Seed data for default roles
- Rate limiting
- Integration tests
- Architecture tests

## Support

This is an internal alpha release. For issues, contact the development team.

## License

Proprietary — ETOP Platform
