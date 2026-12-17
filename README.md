# Healthcare Cloud-Native Data & AI Platform

> **Educational project.** Uses only synthetic or appropriately licensed public data.
> It is **not** a clinically validated medical device or diagnostic system.

A distributed healthcare analytics platform that ingests, processes, stores, analyzes and
visualizes synthetic healthcare events (vital signs, ECG, device telemetry, clinical events,
lab results) in both batch and real time.

## Status

**Phase 0 — Discovery and Architecture (not started).** No application code yet.
See [`PROJECT_STATUS.md`](PROJECT_STATUS.md) for the current state.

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
