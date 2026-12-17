# Product Backlog and Implementation Roadmap

Status: **Draft — awaiting review**

Priority: **P0** = needed for the MVP slice, **P1** = needed for the phase goal, **P2** = valuable, can slip.
Every item references the requirements it satisfies.

## 1. Prioritized backlog

### Epic E0 — Foundations (Phase 0–1)
| ID | Item | Req | Pri |
|----|------|-----|-----|
| E0-01 | Approve architecture, ADRs and MVP scope | — | P0 |
| E0-02 | Repository conventions: branch naming, Conventional Commits, PR template, CODEOWNERS, editorconfig | NFR-12 | P0 |
| E0-03 | Environment setup: current .NET LTS SDK, Python 3.11 venvs, JDK 17 on PATH, `.wslconfig` memory limit | NFR-10 | P0 |
| E0-04 | Gitleaks pre-commit hook + CI secret scan | NFR-08 | P0 |
| E0-05 | Choose licence (e.g. MIT) | — | P1 |

### Epic E1 — Patient & Device core (Phase 1)
| ID | Item | Req | Pri |
|----|------|-----|-----|
| E1-01 | Patient Service: domain model, EF Core + Postgres, REST v1, validation, problem-details errors | FR-PAT-01..03 | P0 |
| E1-02 | Device Service: devices + assignment intervals with overlap invariant | FR-DEV-01..02, AC-03 | P0 |
| E1-03 | YARP gateway: routing, correlation ID, health aggregation | NFR-07 | P0 |
| E1-04 | Angular app (pre-federation) with patient/device screens | FR-PAT-01..03 | P0 |
| E1-05 | Compose `core` profile with health checks and memory limits; measure footprints | AC-01, AC-10 | P0 |
| E1-06 | Unit tests (domain), integration tests (Testcontainers Postgres), API tests | AC-02, AC-03 | P0 |
| E1-07 | CI: build + test per unit with path filters | AC-11 | P0 |

### Epic E2 — Microfrontends & auth (Phase 2)
| ID | Item | Req | Pri |
|----|------|-----|-----|
| E2-01 | Shell + Native Federation; Patients MFE extracted | ADR-0009 | P0 |
| E2-02 | Design system library (tokens, Material theme, shared components) | — | P0 |
| E2-03 | Keycloak realm as code; shell login (code + PKCE); gateway JWT validation; RBAC policies | BR-06, AC-02 | P0 |
| E2-04 | Monitoring, Analytics, AI Insights MFEs as skeletons with fallback/error isolation | — | P1 |
| E2-05 | Typed cross-MFE event bus; frontend telemetry (OTel web) | NFR-07 | P1 |
| E2-06 | Playwright E2E across shell + remotes; independent MFE pipelines | AC-11 | P1 |

### Epic E3 — Event-driven telemetry (Phase 3)
| ID | Item | Req | Pri |
|----|------|-----|-----|
| E3-01 | Kafka (KRaft) + Schema Registry in `streaming` profile; topic provisioning as code | ADR-0004 | P0 |
| E3-02 | Avro contracts + CI compatibility check | FR-TEL-03, ADR-0005 | P0 |
| E3-03 | Data generator: vitals with realistic ranges, configurable rate, injected duplicates/invalid/late events | FR-TEL-01 | P0 |
| E3-04 | Telemetry Service ingest endpoint: validation, idempotent producer, 400 with reasons | FR-TEL-02..04 | P0 |
| E3-05 | Outbox in Patient/Device services; Device consumes `PatientDeactivated` idempotently | ADR-0008 | P0 |
| E3-06 | Rule-based anomaly detector v0 → `healthcare.alerts.v1` | FR-AI-01, AC-08 | P0 |
| E3-07 | Notification Service + SignalR; live vitals fan-out; Monitoring MFE live view | FR-TEL-08, FR-ANA-01, AC-07 | P0 |
| E3-08 | Retries/backoff, DLTs, DLT inspection & re-drive script | FR-TEL-06 | P1 |
| E3-09 | Replay tooling (offset reset by timestamp) + runbook | FR-TEL-07 | P1 |
| E3-10 | Pact contract tests (HTTP) and schema tests (events) | NFR-13 | P1 |
| E3-11 | Spike: gRPC for assignment lookup — accept or reject with ADR | — | P2 |
| E3-12 | ECG, clinical events and lab results generators/topics | FR-TEL-01 | P2 |

### Epic E4 — Lakehouse (Phase 4)
| ID | Item | Req | Pri |
|----|------|-----|-----|
| E4-01 | Local Spark + Delta setup; pinned compatibility table | ADR-0010 | P0 |
| E4-02 | Bronze streaming ingestion with checkpoints | BR-03 | P0 |
| E4-03 | Silver: decode, validate, quarantine, dedup with watermark | FR-TEL-05, AC-05 | P0 |
| E4-04 | Temporal join device→patient assignment | FR-DEV-03 | P0 |
| E4-05 | Gold windowed aggregates + daily summary | FR-ANA-02..03, AC-06 | P0 |
| E4-06 | Data quality checks + `gold.data_quality_metrics` | FR-ANA-05 | P0 |
| E4-07 | Analytics Service (FastAPI + DuckDB/delta-rs) + Analytics MFE charts | FR-ANA-02..05 | P0 |
| E4-08 | Restart/recovery test and reconciliation test | AC-04, AC-09 | P0 |
| E4-09 | Batch backfill/replay from Bronze | FR-TEL-07 | P1 |
| **MVP** | **End of Phase 4: AC-01..AC-12 verified** | | |

### Epics E5–E10 (summarised; detailed when each phase starts)
| Epic | Phase | Highlights |
|------|-------|------------|
| E5 Spark performance lab | 5 | Skew, shuffle, spill, joins, caching, small files, AQE — each with measured baseline vs optimization |
| E6 Kubernetes & cloud | 6 | Dockerfile hardening, kind, Helm, HPA, probes, PDBs, NetworkPolicies, Terraform modules (plan only), Databricks bundles, Free Edition matrix |
| E7 CI/CD & GitOps | 7 | Per-unit pipelines, image signing/SBOM, Trivy, Argo CD, promotion with approvals, smoke tests, rollback |
| E8 Observability & SRE | 8 | OTel across HTTP+Kafka, dashboards, SLOs/alerts, k6 load tests, fault injection, runbooks, postmortems |
| E9 AI & MLOps | 9 | Feature pipeline, baseline models (e.g. Isolation Forest vs z-score), MLflow tracking/registry, online+batch inference, drift monitoring |
| E10 Portfolio | 10 | Load/security/recovery reports, final README, interview question bank |

## 2. Incremental roadmap

Each phase ends with a **working increment**, a demo script, updated `PROJECT_STATUS.md`, and a
milestone report. Durations are rough estimates for part-time work and will be revised.

```mermaid
gantt
    dateFormat  YYYY-MM-DD
    title Indicative roadmap (part-time, revised each phase)
    section MVP
    Phase 0 Discovery & architecture   :p0, 2026-12-17, 10d
    Phase 1 Core services + Angular    :p1, after p0, 28d
    Phase 2 Microfrontends + auth      :p2, after p1, 21d
    Phase 3 Event-driven telemetry     :p3, after p2, 28d
    Phase 4 Lakehouse (MVP complete)   :p4, after p3, 28d
    section Beyond MVP
    Phase 5 Spark performance lab      :p5, after p4, 21d
    Phase 6 Kubernetes & cloud         :p6, after p5, 28d
    Phase 7 CI/CD & GitOps             :p7, after p6, 21d
    Phase 8 Observability & SRE        :p8, after p7, 21d
    Phase 9 AI & MLOps                 :p9, after p8, 28d
    Phase 10 Production eng. & portfolio :p10, after p9, 21d
```

Cross-cutting work starts early and grows each phase rather than waiting for its "own" phase:
basic CI (Phase 1), secret scanning (Phase 0–1), structured logging and health checks (Phase 1),
OpenTelemetry traces (introduced in Phase 3 when the first async hop exists).

| Phase | Increment demonstrated at the end |
|-------|-----------------------------------|
| 1 | Register patients/devices in an Angular UI through the gateway; tests green in CI |
| 2 | Same features via shell + Patients MFE with Keycloak login; MFE deploys independently |
| 3 | Generator → Kafka → live vitals and rule-based alerts in the Monitoring MFE |
| 4 | **MVP:** historical charts and data quality from Gold; all MVP acceptance criteria verified |
| 5 | Report with measured before/after numbers for each Spark experiment |
| 6 | Subset of the platform on kind via Helm; Terraform plans for Azure; jobs on Databricks Free Edition |
| 7 | PR → build/scan/test → image → Argo CD sync to kind; promotion with approval |
| 8 | Dashboards, SLO alerts firing under k6 load and injected faults; runbook-driven recovery |
| 9 | Baseline model trained, registered and served; drift dashboard |
| 10 | Portfolio README with real screenshots, benchmarks and documented trade-offs |
