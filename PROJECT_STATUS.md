# Project Status

_Last updated: 2026-12-18_

## Current phase
**Phase 1 — Core services: implemented; Docker-dependent verification pending.**
Spec: `docs/specifications/03-phase-1-core-services.md`

## Completed milestones
- Phase 0 — architecture, requirements, ADRs (PR #1, awaiting review/merge).

## Phase 1 — what exists and how it was verified

| Unit | Implemented | Verified locally (2026-12-18) |
|------|-------------|-------------------------------|
| Patient Service (.NET 10, EF Core 10, Postgres) | Register, update, deactivate, search, history; xmin concurrency; problem details; health; JSON logs + correlation ID | Build: 0 warnings (warnings as errors). Unit tests: **8/8 passed**. Integration tests (7, Testcontainers): **not run — Docker unavailable** |
| Device Service | Register, retire, assign, end assignment, lookup at time *t*, filter by patient; exclusion constraint against overlapping assignments | Build OK. Unit tests: **9/9 passed**. Integration tests (7): **not run — Docker unavailable** |
| API Gateway (YARP 2.3) | Routes, correlation ID validation/forwarding, per-dependency readiness | Build OK. Tests against a real HTTP stub: **5/5 passed** |
| Web app (Angular 22, Material 22) | Patient list/search/form/detail/history, device list/form/detail, assignment with patient autocomplete | Production build OK. Unit tests (Vitest): **10/10 passed** (run from a short-path copy, see blockers) |
| Docker / Compose `core` profile | Multi-stage, non-root images; Postgres with one DB + role per service; memory limits; health checks | `docker compose config` valid. **Images not built, stack not started** |
| CI (GitHub Actions) | Reusable .NET pipeline, per-unit path filters, web pipeline, Compose smoke test, Gitleaks | **Not yet run** — runs when the branch is pushed / PR opened |

Acceptance criteria status: P1-AC-01, -03 (database half), -04, -05, -08 depend on Docker and are **not yet verified**.
P1-AC-02, -03 (domain half), -06 (build + unit level), -07 (written, not run) are partially verified.

## Blockers
1. **Docker Desktop does not start.** Version 4.30 (2024) shows an error dialog and quits on this
   Windows build. Likely fix: update Docker Desktop. Blocks integration tests, image builds, Compose and memory measurement.
2. **Repository path too long for the Angular toolchain on Windows.** The current folder is deep inside
   AppData; Node and the native Sass compiler fail beyond ~200 characters. Keeping the repository in a
   short path (e.g. `C:\dev\...`) removes the problem. .NET builds work via a short alias.

## Next steps
1. Unblock Docker; run integration tests, `docker compose --profile core up -d --build --wait`,
   `scripts/smoke-test.sh`, record `docker stats` in `docs/benchmarks/`.
2. Push the Phase 1 branch so CI runs (includes the Compose smoke test on GitHub runners).
3. Phase 2 spec: microfrontends (Native Federation) and Keycloak.
