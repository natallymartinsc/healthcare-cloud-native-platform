# Healthcare Cloud-Native Data & AI Platform

> **Educational project.** Uses only synthetic or appropriately licensed public data.
> It is **not** a clinically validated medical device or diagnostic system.

A distributed healthcare analytics platform that ingests, processes, stores, analyzes and
visualizes synthetic healthcare events (vital signs, ECG, device telemetry, clinical events,
lab results) in both batch and real time.

## Status

**Phase 1 — Core services (implemented, Docker verification pending).** See [`PROJECT_STATUS.md`](PROJECT_STATUS.md).

| Feature | Status |
|---------|--------|
| Patient registration, update, deactivation, search, change history | Implemented |
| Device registry and time-bounded device-to-patient assignments | Implemented |
| API gateway (YARP) with correlation IDs and aggregated readiness | Implemented |
| Angular web app (Material) for patients and devices | Implemented |
| Docker Compose `core` profile, CI pipelines | Implemented, not yet run end to end |
| Authentication, microfrontends, Kafka, Spark, ML, Kubernetes | Planned (Phases 2–10) |

## Quick start (local)

Prerequisites: Docker, .NET 10 SDK, Node 22. On Windows keep the repo in a short path (e.g. `C:\dev`).

```bash
cp .env.example .env            # then replace the placeholder passwords
docker compose --profile core up -d --build --wait
scripts/smoke-test.sh           # end-to-end checks through the gateway
```

- Web app: http://localhost:4200
- API gateway: http://localhost:8080 (`/api/v1/patients`, `/api/v1/devices`, `/health/ready`)
- OpenAPI: `/openapi/v1.json` on each service

## Documentation

- [Requirements, MVP and acceptance criteria](docs/specifications/01-overview-and-requirements.md)
- [Architecture diagrams](docs/architecture/01-architecture.md)
- [Technology selection](docs/architecture/02-technology-selection.md)
- [Architecture Decision Records](docs/adr/README.md)
- [Backlog and roadmap](docs/specifications/02-backlog-and-roadmap.md)
- [Resources and risks](docs/architecture/03-resources-and-risks.md) · [Environment assessment](docs/architecture/00-environment-assessment.md)
- [Phase 1 specification](docs/specifications/03-phase-1-core-services.md) · [Phase 1 tutorial](docs/tutorials/01-phase-1-core-services.md)
- [Repository conventions](docs/architecture/04-repository-conventions.md) · [Learning roadmap](docs/tutorials/00-learning-roadmap.md)

## Planned technology stack

| Area | Technologies |
|------|--------------|
| Frontend | Angular, TypeScript, Native/Module Federation, RxJS, Angular Material |
| Backend | C# / ASP.NET Core, Python / FastAPI, EF Core, PostgreSQL, Redis, YARP |
| Streaming | Apache Kafka, Schema Registry |
| Data | Apache Spark / PySpark, Structured Streaming, Delta Lake, Airflow, Databricks |
| Platform | Docker, Kubernetes (local: Kind), Helm, Terraform, Argo CD |
| Observability | OpenTelemetry, Prometheus, Grafana, Loki, Tempo/Jaeger |
| ML / MLOps | scikit-learn, PyTorch (where justified), MLflow |
| Security | Keycloak, Trivy, Gitleaks, Dependabot, SonarQube |

All items above are **planned**; this README will distinguish implemented, planned and
experimental features as the project progresses.

## Repository layout

```
contracts/           Avro schemas and OpenAPI documents
frontend/            Angular shell + microfrontends + design system
services/            Microservices and API gateway
data-engineering/    Generators, Kafka, Spark batch/streaming, Delta Lake, data quality, perf labs
databricks/          Notebooks, jobs, bundles
machine-learning/    Training, evaluation, inference, MLflow
infrastructure/      Docker, Kubernetes, Helm, Terraform, Argo CD
observability/       OpenTelemetry, Prometheus, Grafana, Loki, tracing
security/  tests/  scripts/
docs/                Architecture, specifications, ADRs, tutorials, benchmarks, runbooks, postmortems
```

## Methodology

Spec-Driven Development: every major feature starts with a specification, ADRs and acceptance
criteria before implementation. See `docs/specifications/` and `docs/adr/`.
