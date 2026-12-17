# Local Resource Requirements and Risk Assessment

Status: **Draft — estimates to be replaced by measurements in Phase 1**

## 1. Local development resource requirements

### Per-profile budget (estimated)

| Profile | Containers | Est. RAM | Used in |
|---------|------------|----------|---------|
| `core` | Postgres, gateway, Patient, Device, nginx (static frontends) | ~0.8 GB | Phase 1+ |
| `auth` | Keycloak | ~0.6 GB | Phase 2+ |
| `streaming` | Kafka, Schema Registry, Telemetry, Notification, AI Inference (rules), generator | ~1.6 GB | Phase 3+ |
| `observability` | otel-lgtm | ~0.8 GB | Phase 3+ (optional while coding) |
| `spark` | Spark local (driver 1.5–2 GB) | ~2 GB | Phase 4–5 |
| `mvp` | core + auth + streaming + Analytics (Spark runs as on-demand jobs, not permanently) | ~3.2 GB | MVP demo |

With a `.wslconfig` limit of 4 GB for Docker, `mvp` fits; `mvp` + `observability` + an active Spark
job does not — run Spark jobs with the generator stopped, or use Codespaces/Databricks.

### Minimum vs recommended

| | Minimum (this laptop) | Recommended |
|-|-----------------------|-------------|
| RAM | 8 GB, profiles one at a time, IDE + browser kept light | 16 GB+ |
| CPU | 4 cores | 6–8 cores |
| Disk free | 25 GB | 50 GB |
| Alternative | GitHub Codespaces (4-core/16 GB) for full-stack sessions — check the current free monthly quota | — |

## 2. Risk assessment

Likelihood/Impact: L = low, M = medium, H = high.

| ID | Risk | L | I | Mitigation | Owner/phase |
|----|------|---|---|------------|-------------|
| R-01 | 8 GB RAM prevents running required components together | H | H | Profiles (ADR-0003), memory limits, static MFEs, Codespaces/Databricks offload, measure early | Phase 1 |
| R-02 | Scope too large → many half-finished components | H | H | Vertical-slice MVP, Definition of Done, no new tech without a requirement, phase gates | All |
| R-03 | Version incompatibilities (Spark/Delta/Java/Python, Angular/Native Federation, .NET) | M | M | Pin versions after checking official matrices; compatibility table; Dependabot with grouped updates | Each phase |
| R-04 | Accidental cloud costs | M | H | Plan-only Terraform until approval; budgets + alerts; tagged resources; tested destroy | Phase 6 |
| R-05 | Secrets leaked in a **public** repo | M | H | Gitleaks pre-commit + CI, `.env` ignored, placeholders only, Key Vault in cloud | Phase 0–1 |
| R-06 | Platform misread as a clinical tool | L | H | Disclaimers in README/UI, synthetic data only, no diagnostic wording | All |
| R-07 | Synthetic data too clean → pipelines/ML untested on real failure modes | M | M | Generator injects duplicates, gaps, late events, clock skew, unit errors, sensor dropouts | Phase 3 |
| R-08 | Databricks Free Edition limits block planned features | M | M | Verify limits in Phase 6 spike; keep local implementation as primary; document gaps | Phase 6 |
| R-09 | Unverified AI-generated code (wrong APIs, insecure defaults) | M | H | Engineering journal, review checklist, tests before merge, verify against official docs | All |
| R-10 | Microfrontend version drift breaks the shell at runtime | M | M | Shared singletons, alignment policy, contract tests, error-isolated routes | Phase 2 |
| R-11 | Learning curve on Kafka/Spark/K8s stalls progress | M | M | Tutorials + exercises per phase; small spikes before committing to a design | All |
| R-12 | Disk exhaustion (37.7 GB free) from images, Delta tables, checkpoints | M | M | Prune images, retention for local data, size caps on generator runs | Phase 3–5 |
| R-13 | Benchmarks from a laptop are noisy and non-representative | H | L | Multiple runs, report variance and hardware, never extrapolate to production | Phase 5 |
