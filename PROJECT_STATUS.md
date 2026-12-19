# Project Status

_Last updated: 2026-12-17_

## Current phase
**Phase 0 — Discovery and Architecture: deliverables drafted, awaiting review.**

## Completed
- Repository created (public) with initial structure.
- Local environment inspected — see `docs/architecture/00-environment-assessment.md`.
- Phase 0 drafts:
  - Overview, business/functional/non-functional requirements, MVP and acceptance criteria — `docs/specifications/01-overview-and-requirements.md`
  - System context, container, event-driven, data and deployment diagrams — `docs/architecture/01-architecture.md`
  - Technology selection, Kafka vs RabbitMQ, MFE vs modular monolith — `docs/architecture/02-technology-selection.md`
  - ADR-0001..0014 (all Proposed) — `docs/adr/`
  - Resource requirements and risks — `docs/architecture/03-resources-and-risks.md`
  - Repository structure and conventions — `docs/architecture/04-repository-conventions.md`
  - Backlog and roadmap — `docs/specifications/02-backlog-and-roadmap.md`
  - Learning roadmap — `docs/tutorials/00-learning-roadmap.md`

## Implemented features
None yet. No application code exists.

## Pending
- Review and accept/modify the ADRs (especially ADR-0003 profiles, ADR-0006 boundaries, ADR-0012 Azure).
- Choose a licence.
- Environment setup (E0-03): Docker Desktop running, `.wslconfig`, current .NET LTS SDK, JDK 17 on PATH, Python 3.11 venvs.

## Blockers / constraints
- 7.8 GB RAM: full platform cannot run at once (ADR-0003). Not a blocker for Phase 1.
- Docker daemon was not running at inspection time.

## Next steps
- After approval: Phase 1 spec (Patient & Device services, gateway, Angular app, `core` Compose profile).
