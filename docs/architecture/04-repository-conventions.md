# Repository Structure and Conventions

Status: **Proposed**

## Structure

Adapted from the brief's suggested layout. Changes and why:

- **Added `contracts/`** — Avro schemas and OpenAPI documents shared by producers/consumers
  (ADR-0002, ADR-0005). Keeping them outside any service makes ownership and CI checks explicit.
- **Added `docs/engineering-journal.md`** — required AI-assisted workflow log.
- **`data-engineering/pipelines/`** holds the shared PySpark transformation package used by both
  local runners and Databricks (ADR-0010); `spark-batch/` and `spark-streaming/` hold entry points.

```
healthcare-cloud-native-platform/
  contracts/            avro/, openapi/
  frontend/             shell/, patients-mfe/, monitoring-mfe/, analytics-mfe/, ai-insights-mfe/, design-system/
  services/             api-gateway/, patient-service/, device-service/, telemetry-service/,
                        analytics-service/, notification-service/, ai-inference-service/
  data-engineering/     data-generators/, kafka/, pipelines/, spark-batch/, spark-streaming/,
                        delta-lake/, data-quality/, performance-labs/
  databricks/           notebooks/, jobs/, bundles/
  machine-learning/     training/, evaluation/, inference/, mlflow/
  infrastructure/       docker/, kubernetes/, helm/, terraform/, argocd/
  observability/        opentelemetry/, prometheus/, grafana/, loki/, tracing/
  security/  tests/  scripts/
  docs/                 architecture/, specifications/, adr/, tutorials/, benchmarks/, runbooks/, postmortems/
  .github/workflows/
```

Each deployable unit contains: `README.md`, its own dependency manifest, `Dockerfile`, `tests/`,
and a workflow in `.github/workflows/<unit>.yml`.

## Conventions

| Topic | Convention |
|-------|------------|
| Language | English for code, identifiers, commits and docs |
| Branches | `feat/…`, `fix/…`, `docs/…`, `chore/…`, `spike/…`; short-lived, merged by PR |
| Commits | Conventional Commits with scope = unit: `feat(patient-service): add deactivation endpoint` |
| Versioning | SemVer per unit; tags `<unit>/vX.Y.Z` |
| APIs | URL versioning `/api/v1/...`; RFC 9457 problem details for errors; OpenAPI in `contracts/openapi/` |
| Events | `healthcare.<domain>.<entity-or-stream>.v<N>`; Avro in `contracts/avro/`; BACKWARD compatibility |
| Config | Environment variables; `.env.example` with placeholders only; no secrets in Git |
| Tests | Names reference requirement IDs where relevant (e.g. `AC03_rejects_overlapping_assignment`) |
| Status labels | Every README section marks features as **Implemented**, **Planned** or **Experimental** |
| Line endings | LF (enforced by `.gitattributes`), except PowerShell scripts |
