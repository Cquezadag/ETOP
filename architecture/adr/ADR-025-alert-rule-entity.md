# ADR-025: AlertRule Entity — Tenant-Configurable Alert Rules

## Status
Accepted

## Context
ETOP needs configurable alert rules that can be customized per-tenant while maintaining platform-wide defaults. The previous `RuleEvaluator` used 10 hardcoded in-memory rules with no persistence or per-tenant override capability.

## Decision
Create `AlertRule` entity in `ETOP.Domain/AlertRules/Entities/` with the following design:

### Entity Model
- `Id` (Guid) - Primary key
- `TenantId` (Guid?) - Null for default rules, set for tenant overrides
- `RuleId` (string) - Business key (e.g., "LOW_RSSI")
- `Name`, `Description` - Human-readable
- `StreamName`, `MetricName` - Telemetry stream/metric to evaluate
- `Operator` (string) - "LessThan", "GreaterThan", "Equals", "NotEquals"
- `Threshold` (double) - Threshold value
- `Duration` (TimeSpan?) - Optional duration requirement
- `Severity` (string) - "Critical", "High", "Medium", "Low"
- `DeviceType` (string?) - Optional device type filter
- `IsActive` (bool) - Enable/disable toggle
- `IsDefault` (bool) - True = platform default, False = tenant override

### Strategy: Default Rules + Tenant Override
1. Platform seeds 10 default rules (`IsDefault=true`)
2. Tenants can create overrides (`IsDefault=false`, `TenantId=set`)
3. When evaluating: check tenant override first, fall back to default
4. `IAlertRuleService.GetEffectiveRuleAsync(tenantId, ruleId)` implements this logic

### Caching
- `AlertRuleService` uses `IMemoryCache` with 5-minute TTL
- Cache keys are tenant-scoped: `alert_rules_{tenantId}_{includeDefaults}`
- Cache invalidated on create/update/delete

### Database
- Table: `rules.AlertRules` schema
- Indexes: `(TenantId)`, `(RuleId)`, `(TenantId, RuleId)`, `(IsDefault, IsActive)`
- Seed: 10 default rules inserted via SQL migration

## Consequences
- Rules are now persistent and configurable without code deployment
- Tenants can customize thresholds, severities, and enable/disable rules
- RuleEvaluator loads rules from DB instead of hardcoded list
- Cache layer prevents excessive DB queries during high-throughput telemetry processing
- Real notification channel implementations deferred to Sprint 15

## Related
- ADR-004: In-Memory Rule Engine (now resolved)
- Sprint 14: Tenant-Configurable Rules & Notifications
