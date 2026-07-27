# ETOP Architecture Repository

**Enterprise Telecom Observability, Automation & Intelligence Platform**

| Field | Value |
|-------|-------|
| Version | 2.0.0 |
| Status | APPROVED |
| Last Updated | 2026-07-13 |

---

## Repository Structure

```
architecture/
├── handbook/          # Core architecture handbook (26 chapters)
├── adr/               # Architecture Decision Records
├── rfc/               # Request for Comments (proposals)
├── c4/                # C4 model diagrams
├── domain/            # Domain model & bounded contexts
├── decisions/         # ARB review reports & decisions
├── standards/         # Coding standards, quality gates, workflow
├── roadmap/           # Technical roadmap
├── backlog/           # Architecture backlog items
└── reviews/           # Architecture review artifacts
```

## Quick Navigation

| Directory | Purpose | Contents |
|-----------|---------|----------|
| [`handbook/`](handbook/) | Authoritative architecture reference | 26 chapters covering all architectural decisions |
| [`adr/`](adr/) | Architecture Decision Records | 15 accepted ADRs (ADR-001 through ADR-021) |
| [`rfc/`](rfc/) | Proposals & technical stories | 15 RFCs from ARB review |
| [`c4/`](c4/) | Architecture diagrams | C4 model, sequence diagrams |
| [`domain/`](domain/) | Domain documentation | Domain model, bounded contexts |
| [`decisions/`](decisions/) | ARB artifacts | Review report, RFC decisions |
| [`standards/`](standards/) | Engineering standards | Coding standards, quality gates, workflow |
| [`roadmap/`](roadmap/) | Delivery roadmap | Phased technical roadmap |
| [`backlog/`](backlog/) | Architecture backlog | Pending items |
| [`reviews/`](reviews/) | Review artifacts | Architecture reviews |

## Reading Order

### For Executives
1. `handbook/01-product-vision.md` — Why ETOP exists
2. `roadmap/26-technical-roadmap.md` — When things ship

### For Architects
1. `handbook/02-architectural-principles.md` — How we make decisions
2. `handbook/03-high-level-architecture.md` — The big picture
3. `decisions/ARB-REVIEW-REPORT.md` — What the board found
4. `decisions/ARB-RFC-DECISIONS.md` — What the board decided

### For Engineers
1. `handbook/` — All 26 chapters
2. `adr/` — Decision records for context
3. `standards/22-coding-standards.md` — How to write code

### For Domain Experts
1. `domain/04-domain-model.md` — The ubiquitous language
2. `domain/05-bounded-contexts.md` — How the system is organized

## Compliance

Every pull request must reference this architecture repository. Any deviation requires a new or updated ADR approved by the Architecture Review Board.

---

*Architecture Repository maintained by the ETOP Architecture Team*
