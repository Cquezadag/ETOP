# ADR-003: Incident Entity Location

## Status
Resolved (Sprint 14)

## Context
The `Incident` entity and `IncidentStatus` enum were defined in `ETOP.Application/Incidents/IIncidentService.cs` rather than in the Domain layer. This violated Clean Architecture principles where domain entities should live in the Domain layer.

## Decision
Migrate `Incident` and `IncidentStatus` to `ETOP.Domain/Incidents/Entities/` and `ETOP.Domain/Incidents/Enums/` respectively. Apply proper DDD lifecycle invariants:

1. `Acknowledge()` - only from `Open` status
2. `StartInvestigation()` - only from `Acknowledged` status
3. `Resolve()` - from any status except `Resolved` or `Closed`
4. `Close()` - only from `Resolved` status

Domain events raised on each state transition: `IncidentCreatedEvent`, `IncidentAcknowledgedEvent`, `IncidentInvestigatingEvent`, `IncidentResolvedEvent`, `IncidentClosedEvent`.

## Consequences
- **Resolved**: Domain layer now contains full incident modeling with lifecycle invariants
- **Impact**: Updated 13+ files across Application, Infrastructure, Alerting, and Test layers
- **Migration**: EF Core snapshot updated to reference `ETOP.Domain.Incidents.Entities.Incident`

## Related
- Sprint 14: Tenant-Configurable Rules & Notifications
