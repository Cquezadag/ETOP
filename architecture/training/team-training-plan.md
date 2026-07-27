# Team Training Plan

**ETOP — Enterprise Telecom Observability Platform**
**Audience:** New team members (Developers, Architects, QA, DevOps)

---

## Training Objectives

By the end of this training, new team members will be able to:

1. Understand ETOP's product vision and architecture
2. Navigate the codebase confidently
3. Develop, test, and deploy changes following project standards
4. Contribute to the project following governance rules
5. Know where to find information and get help

---

## Training Schedule

### Day 1: Foundation (4 hours)

| Time | Topic | Document | Duration |
|------|-------|----------|----------|
| 09:00 | Product Vision & Overview | `engineering-handbook.md` Section 1 | 30 min |
| 09:30 | Architecture Overview | `engineering-handbook.md` Section 2 | 45 min |
| 10:15 | Break | | 15 min |
| 10:30 | Clean Architecture & DDD | `engineering-handbook.md` Sections 4-5 | 60 min |
| 11:30 | CQRS & Event-Driven | `engineering-handbook.md` Sections 6-7 | 45 min |
| 12:15 | Lunch | | 60 min |
| 13:15 | Environment Setup | `developer-onboarding-guide.md` Sections 1-2 | 60 min |
| 14:15 | Break | | 15 min |
| 14:30 | Run Application Locally | `developer-onboarding-guide.md` Sections 3-4 | 60 min |

### Day 2: Development (4 hours)

| Time | Topic | Document | Duration |
|------|-------|----------|----------|
| 09:00 | Code Conventions | `engineering-handbook.md` Section 9 | 30 min |
| 09:30 | Testing Conventions | `engineering-handbook.md` Section 10 | 30 min |
| 10:00 | Running Tests | `developer-onboarding-guide.md` Section 4 | 30 min |
| 10:30 | Break | | 15 min |
| 10:45 | Git Workflow | `contribution-guide.md` Sections 1-2 | 45 min |
| 11:30 | Pull Requests & Reviews | `contribution-guide.md` Sections 3-4 | 45 min |
| 12:15 | Lunch | | 60 min |
| 13:15 | Quality Gates & DoD | `contribution-guide.md` Sections 5-6 | 45 min |
| 14:00 | Break | | 15 min |
| 14:15 | Hands-on Exercise | Create a simple PR following all conventions | 60 min |

### Day 3: Deep Dive (4 hours)

| Time | Topic | Document | Duration |
|------|-------|----------|----------|
| 09:00 | Device Adapter Framework | `engineering-handbook.md` Section 8 | 45 min |
| 09:45 | Bounded Contexts | `engineering-handbook.md` Section 3 | 45 min |
| 10:30 | Break | | 15 min |
| 10:45 | Event Catalog | `architecture/catalogs/event-catalog-devices.md` | 45 min |
| 11:30 | Architecture Decision Records | `architecture/decisions/` | 30 min |
| 12:00 | Lunch | | 60 min |
| 13:00 | Governance Framework | `architecture/governance/product-governance-handbook.md` | 45 min |
| 13:45 | Change Evaluation | `architecture/governance/change-evaluation-framework.md` | 45 min |
| 14:30 | Break | | 15 min |
| 14:45 | Knowledge Map Review | `architecture/training/knowledge-map.md` | 30 min |

### Day 4: Hands-On (4 hours)

| Time | Topic | Document | Duration |
|------|-------|----------|----------|
| 09:00 | Codebase Tour | Walk through key files | 60 min |
| 10:00 | Break | | 15 min |
| 10:15 | First Contribution | Work on a starter task | 90 min |
| 11:45 | Lunch | | 60 min |
| 12:45 | Complete Contribution | Finish and submit PR | 60 min |
| 13:45 | Break | | 15 min |
| 14:00 | Q&A Session | Open questions | 60 min |

---

## Reading List

### Must Read (Before Day 1)

| Order | Document | Time |
|-------|----------|------|
| 1 | `README.md` | 10 min |
| 2 | `CHANGELOG.md` | 15 min |

### Must Read (Day 1)

| Order | Document | Time |
|-------|----------|------|
| 1 | `engineering-handbook.md` | 2 hours |
| 2 | `developer-onboarding-guide.md` | 1 hour |

### Must Read (Day 2)

| Order | Document | Time |
|-------|----------|------|
| 1 | `contribution-guide.md` | 45 min |
| 2 | `architecture/governance/product-governance-handbook.md` | 30 min |

### Must Read (Day 3)

| Order | Document | Time |
|-------|----------|------|
| 1 | `architecture/catalogs/event-catalog-devices.md` | 30 min |
| 2 | `architecture/training/knowledge-map.md` | 15 min |

### Reference (As Needed)

| Document | When to Consult |
|----------|-----------------|
| Architecture Handbook | Understanding design decisions |
| ADRs | Understanding why specific choices were made |
| Governance Framework | Before making any changes |
| Troubleshooting Guide | When encountering issues |

---

## Hands-On Exercises

### Exercise 1: Environment Setup

**Goal:** Get the application running locally

**Steps:**
1. Clone repository
2. Install dependencies
3. Setup database
4. Configure environment variables
5. Run migrations
6. Start API and frontend
7. Verify health check

**Success Criteria:**
- API returns 200 on `/health`
- Dashboard loads at `http://localhost:3000`
- Can register and login

### Exercise 2: Write a Test

**Goal:** Write a unit test for an existing component

**Steps:**
1. Find an existing service without tests
2. Write unit tests following conventions
3. Run tests and verify they pass
4. Submit PR

**Success Criteria:**
- Tests follow naming convention
- Tests cover edge cases
- All tests pass
- PR follows contribution guide

### Exercise 3: Fix a Bug

**Goal:** Fix a documented bug

**Steps:**
1. Find a bug in `known-issues.md` (if any)
2. Reproduce the issue
3. Implement fix
4. Add regression test
5. Submit PR

**Success Criteria:**
- Bug is fixed
- Regression test added
- Documentation updated
- PR follows contribution guide

### Exercise 4: Create a PR

**Goal:** Create a proper PR following all conventions

**Steps:**
1. Create feature branch
2. Make a small change
3. Write commit messages following convention
4. Create PR with template
5. Respond to review feedback
6. Merge

**Success Criteria:**
- Branch follows naming convention
- Commits follow convention
- PR template completed
- All quality gates pass

---

## Assessment

### Day 1 Quiz

1. What are the layers of Clean Architecture?
2. What is the Dependency Rule?
3. What is the purpose of CQRS?
4. What are Bounded Contexts?

### Day 2 Quiz

1. What are the commit types?
2. What is the PR review process?
3. What are the quality gates?
4. What is the Definition of Done?

### Day 3 Quiz

1. What is the Device Adapter Framework?
2. When is an ADR required?
3. What are the governance principles?
4. What evidence is required for changes during pilot?

### Hands-On Assessment

| Criteria | Pass/Fail |
|----------|-----------|
| Environment running | |
| Tests passing | |
| PR submitted | |
| Follows conventions | |

---

## Mentorship

### Assigned Mentor

Each new team member is assigned a mentor for:

| Period | Support |
|--------|---------|
| Week 1 | Daily check-ins |
| Week 2 | Twice-weekly check-ins |
| Week 3+ | Weekly check-ins |

### Mentor Responsibilities

- Answer questions
- Review PRs promptly
- Provide context on decisions
- Introduce to team

---

## Resources

| Resource | Location |
|----------|----------|
| Documentation | `architecture/` |
| Code | `src/` |
| Tests | `src/ETOP.Tests/` |
| Frontend | `client/` |
| Scripts | `scripts/` |

---

## Training Completion

### Checklist

- [ ] All "Must Read" documents reviewed
- [ ] Environment setup completed
- [ ] Application running locally
- [ ] Tests passing
- [ ] First PR submitted
- [ ] Assessment passed
- [ ] Mentor sign-off

### Certificate

Upon completion, new team member receives:

- Access to all repositories
- Write access to development branches
- Added to team communication channels
- Training completion recorded

---

**Training Manager:** _______________
**Date:** _______________
