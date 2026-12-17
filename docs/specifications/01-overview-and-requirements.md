# Executive Overview and Requirements

Status: **Draft — awaiting review** (Phase 0)

## 1. Executive overview

The Healthcare Cloud-Native Data & AI Platform simulates a hospital environment in which bedside
devices and clinical systems continuously emit events. The platform ingests those events in real
time, stores them reliably, turns them into analytics-ready datasets, surfaces them in live and
historical dashboards, and runs experimental anomaly detection on them.

It is an **educational portfolio project**. All data is synthetic. It is not a medical device and
makes no diagnostic claims.

### Business problem (simulated)

A hospital network has heterogeneous monitoring devices that produce vital signs at different rates
and in different formats. Today (in the scenario) data is siloed per device, clinicians cannot see a
unified view of a patient, data quality issues go unnoticed, and there is no historical dataset for
research or model training. The platform must unify ingestion, provide trustworthy live and
historical views, and create a governed data foundation for analytics and ML.

### Stakeholders (simulated personas)

| Persona | Needs |
|---------|-------|
| Clinician (nurse/physician) | Live vitals per patient, alerts, patient history |
| Clinical administrator | Register patients, manage device assignments |
| Data analyst | Historical aggregates, data quality indicators |
| Data scientist / ML engineer | Feature datasets, experiment tracking, model deployment |
| Platform/SRE engineer | Health, SLOs, alerts, runbooks |
| Security/compliance officer | Access control, audit trail, no real PHI |

### Scope boundaries

- **In scope:** synthetic data generation, ingestion, streaming and batch processing, storage,
  dashboards, experimental anomaly detection, platform engineering (CI/CD, K8s, observability, security).
- **Out of scope:** real patient data, HL7/FHIR certification, clinical validation, billing,
  scheduling, multi-tenant SaaS concerns. FHIR-inspired naming may be used for realism only.

## 2. Business requirements

| ID | Requirement |
|----|-------------|
| BR-01 | Provide a unified, near-real-time view of each patient's vital signs. |
| BR-02 | Maintain an auditable registry of patients and the devices assigned to them over time. |
| BR-03 | Retain all received events so that history can be reprocessed (replay). |
| BR-04 | Provide trustworthy historical analytics with visible data quality indicators. |
| BR-05 | Flag potentially anomalous readings for review (experimental, non-clinical). |
| BR-06 | Restrict access by role and record who accessed or changed what. |
| BR-07 | Operate at near-zero cost during development; any paid resource requires explicit approval. |

## 3. Functional requirements

IDs are referenced by backlog items, ADRs and tests to maintain traceability.

### Patient management
| ID | Requirement | Phase |
|----|-------------|-------|
| FR-PAT-01 | Register a patient with synthetic demographics; reject invalid input. | 1 |
| FR-PAT-02 | Update and deactivate patients; keep a change history. | 1 |
| FR-PAT-03 | Search and list patients with pagination. | 1 |
| FR-PAT-04 | Show a patient timeline (registrations, assignments, clinical events, lab results, alerts). | 3–4 |
| FR-DEV-01 | Register devices (type, model, firmware, supported signals). | 1 |
| FR-DEV-02 | Assign/unassign a device to a patient with validity intervals; no overlapping assignments per device. | 1 |
| FR-DEV-03 | Resolve "which patient was this device assigned to at time *t*" (used to attribute telemetry by event time). | 3 |

### Telemetry management
| ID | Requirement | Phase |
|----|-------------|-------|
| FR-TEL-01 | Generate synthetic vitals (HR, BP, SpO₂, temperature), ECG samples, device telemetry, clinical events and lab results with configurable rates and injected anomalies/faults. | 3 |
| FR-TEL-02 | Ingest events over HTTP (batch endpoint) and directly via Kafka producers. | 3 |
| FR-TEL-03 | Validate events against registered schemas; reject or quarantine invalid events with a reason. | 3 |
| FR-TEL-04 | Process events asynchronously; ingestion latency must not depend on downstream consumers. | 3 |
| FR-TEL-05 | Detect and drop duplicate events (same `eventId`) without double counting. | 3–4 |
| FR-TEL-06 | Route unprocessable events to dead-letter topics with error metadata. | 3 |
| FR-TEL-07 | Replay events for a time range or consumer group (Kafka offsets) and from Bronze (full history). | 3–4 |
| FR-TEL-08 | Stream live vitals for a selected patient to the UI. | 3 |

### Healthcare analytics
| ID | Requirement | Phase |
|----|-------------|-------|
| FR-ANA-01 | Real-time dashboard of current vitals and active alerts per ward/patient. | 3 |
| FR-ANA-02 | Historical time-series charts per patient with selectable windows (1 min/1 h/1 day aggregates). | 4 |
| FR-ANA-03 | Aggregated patient metrics (min/max/avg/percentiles, time in range). | 4 |
| FR-ANA-04 | Statistical analysis views (distributions, correlations) on Gold datasets. | 4 |
| FR-ANA-05 | Data quality dashboard (validity rate, duplicates, late events, freshness, completeness). | 4 |

### Artificial intelligence
| ID | Requirement | Phase |
|----|-------------|-------|
| FR-AI-01 | Rule-based anomaly detector (v0) publishing alerts on a stable contract. | 3 |
| FR-AI-02 | Train a baseline ML anomaly model from Gold features; track experiments in MLflow. | 9 |
| FR-AI-03 | Evaluate models with documented metrics against labelled synthetic anomalies. | 9 |
| FR-AI-04 | Register and version models; promote via aliases/stages. | 9 |
| FR-AI-05 | Serve models online (HTTP) and in batch (Spark). | 9 |
| FR-AI-06 | Monitor inference latency, prediction distribution and feature drift. | 9 |

## 4. Non-functional requirements

Targets are **goals to validate**, not achieved results.

| ID | Category | Requirement |
|----|----------|-------------|
| NFR-01 | Performance | Local profile sustains ≥ 200 vitals events/s end to end on the dev laptop; p95 HTTP ingest latency < 100 ms at that rate. |
| NFR-02 | Latency | Live vitals visible in UI within 2 s (p95) of ingestion. |
| NFR-03 | Freshness | Silver tables updated within 1 min; Gold aggregates within 5 min. |
| NFR-04 | Reliability | No event loss once ingest API returns 2xx (Kafka `acks=all`, idempotent producer). |
| NFR-05 | Correctness | Aggregates unaffected by duplicate delivery (at-least-once + idempotent processing). |
| NFR-06 | Resilience | Services degrade gracefully when a dependency is down (circuit breaker, retries, DLT); no crash loops. |
| NFR-07 | Observability | Every request/event carries a trace context; logs are structured JSON with correlation IDs. |
| NFR-08 | Security | OIDC authentication, RBAC, no secrets in Git, dependency/container/IaC scanning in CI. |
| NFR-09 | Privacy | Only synthetic data; generator never emits realistic national identifiers. |
| NFR-10 | Portability | Full local MVP runnable with documented commands on an 8 GB machine using profiles. |
| NFR-11 | Cost | Zero paid resources until explicitly approved; cloud environments destroyable with one command. |
| NFR-12 | Maintainability | Each deployable unit builds, tests and deploys independently; API and event contracts versioned. |
| NFR-13 | Testability | Contract tests for HTTP and event schemas; integration tests use Testcontainers. |

## 5. MVP definition

The **MVP is a thin, end-to-end vertical slice** delivered at the end of Phase 4:

1. A clinical admin signs in (Keycloak) and registers a patient and a device, then assigns the device.
2. The data generator streams vitals for that device to the Telemetry Service.
3. Events are validated, published to Kafka, and duplicates/invalid events are handled.
4. The Real-Time Monitoring microfrontend shows live vitals and rule-based alerts for the patient.
5. Spark Structured Streaming lands events into Bronze → Silver; a batch job builds Gold aggregates.
6. The Analytics microfrontend shows historical charts and a data quality panel from Gold.
7. Everything runs locally from documented commands using Compose profiles.

Explicitly **not** in the MVP: ML models, Databricks deployment, Kubernetes, cloud, Argo CD,
gRPC, Redis, RabbitMQ, Airflow. They arrive in later phases once the slice works.

## 6. MVP acceptance criteria

| ID | Criterion | Verified by |
|----|-----------|-------------|
| AC-01 | `make up PROFILE=mvp` (or `scripts/dev.ps1 up mvp`) starts the MVP on a clean machine with Docker, using only documented prerequisites. | Manual run + CI smoke job |
| AC-02 | Patient and device CRUD work through the API gateway with JWT auth; unauthorized calls return 401/403. | API + E2E tests |
| AC-03 | Overlapping device assignments are rejected. | Unit + integration tests |
| AC-04 | Generator at 200 events/s for 10 min produces no lost events (count reconciliation between generator log, Bronze and Silver minus rejects/duplicates). | Reconciliation test (measured) |
| AC-05 | Injecting 5% duplicates and 2% invalid events yields correct Silver counts; invalid events appear in quarantine/DLT with reasons. | Data pipeline test |
| AC-06 | Late events within the watermark are included in Gold aggregates; events beyond it are counted in a late-data metric. | Streaming test |
| AC-07 | Live vitals appear in the UI ≤ 2 s p95 after ingest. | Measured with trace timestamps |
| AC-08 | Rule-based alert (e.g. SpO₂ < 90% for 30 s) appears in the UI and in the alerts topic. | E2E test |
| AC-09 | Stopping the analytics consumer and restarting it resumes from committed offsets/checkpoints without duplicates in Gold. | Resilience test |
| AC-10 | Each service exposes `/health/live` and `/health/ready`; Compose health checks pass. | Smoke test |
| AC-11 | CI runs lint, unit and integration tests for every changed unit on PRs. | GitHub Actions |
| AC-12 | No secrets in repository (Gitleaks clean); README documents implemented vs planned features. | CI + review |
