# ADR-004: In-Memory Rule Engine

## Status
Resolved (Sprint 14)

## Context
The `RuleEvaluator` in Infrastructure layer used hardcoded in-memory rules. Rules could not be configured per-tenant, modified at runtime, or persisted to database.

## Decision
Migrate to database-persisted rules with the following implementation:

1. Created `AlertRule` entity in `ETOP.Domain/AlertRules/Entities/` (see ADR-025)
2. Created `rules.AlertRules` table with tenant-scoped indexes
3. Implemented `IAlertRuleService` with CRUD operations and memory caching
4. Refactored `RuleEvaluator` to load rules from `IAlertRuleService` instead of hardcoded list
5. Supports "Default Rules + Tenant Override" strategy

## Consequences
- **Resolved**: Rules are now persistent and configurable
- **Resolved**: Per-tenant rule overrides supported
- **Resolved**: Rules can be modified at runtime via API
- **Migration**: 10 default rules seeded via SQL migration
- **Performance**: Memory cache (5-min TTL) prevents excessive DB queries

## Related
- ADR-025: AlertRule Entity
- Sprint 14: Tenant-Configurable Rules & Notifications
