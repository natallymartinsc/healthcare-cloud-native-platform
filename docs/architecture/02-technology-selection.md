# Technology Selection and Rationale

Status: **Proposed — awaiting review.** Exact versions are **not** chosen here. Each is pinned
when its phase starts, after checking the official release and compatibility pages (e.g. Spark ↔
Delta ↔ Java ↔ Python matrices). Version and source are recorded in the phase's spec.

## Selection principles

1. **Learning value per MB of RAM.** The dev machine has 7.8 GB RAM (see environment assessment).
2. **Introduce a technology only when a requirement needs it.** Each entry names the requirement it serves.
3. **Prefer open standards** (OIDC, OpenTelemetry, W3C Trace Context, Avro, OCI images, import maps).
4. **Same code path locally and in the cloud** where feasible (e.g. PySpark code runs on both local Spark and Databricks).

## Selections

| Concern | Choice | Serves | Main alternative(s) rejected | ADR |
|---------|--------|--------|------------------------------|-----|
| Microfrontend federation | Native Federation (`@angular-architects/native-federation`) | Phase 2 MFEs | Webpack Module Federation (conflicts with Angular's esbuild builder), iframes | 0009 |
| UI | Angular, Angular Material, RxJS; charts: ECharts (`ngx-echarts`) | FR-ANA-* | Chart.js (weaker for large time series), Highcharts (commercial licence) | — |
| CRUD services | ASP.NET Core + EF Core (current LTS .NET) | FR-PAT, FR-DEV | Python for everything (loses DDD/EF Core depth you already have) | 0006 |
| Data/ML services | FastAPI | FR-ANA, FR-AI | Flask (no async/validation built in), .NET ML.NET (weaker ecosystem) | 0006 |
| API gateway | YARP | Routing, JWT, rate limiting | Kong/Envoy (another runtime and config language to learn now) | 0006 |
| Relational DB | PostgreSQL (one database per service) | FR-PAT, FR-DEV, alerts | SQL Server (heavier container, licensing in cloud) | 0007 |
| Event streaming | Apache Kafka (KRaft, no ZooKeeper) | FR-TEL-*, BR-03 replay | RabbitMQ (no replay/log), Redpanda (not the required tech) | 0004 |
| Schemas | Avro + Schema Registry | FR-TEL-03, NFR-12 | JSON without schemas (silent breakage), Protobuf (fine; Avro integrates more directly with Spark) | 0005 |
| Stream/batch processing | Spark Structured Streaming + PySpark + Delta Lake | Phase 4–5 | Flink (stronger streaming, but Spark is the stated learning goal and runs on Databricks) | 0010 |
| Orchestration | Databricks Workflows; **Airflow deferred** | Phase 4/6 | Airflow now (~1.5–2 GB RAM for scheduler/webserver/DB) | 0010 |
| Analytics read path | DuckDB / delta-rs inside FastAPI | FR-ANA-02..05 | Spark Thrift server (too heavy), copying Gold into Postgres (duplication) | 0010 |
| Identity | Keycloak (OIDC, code flow + PKCE) | NFR-08, BR-06 | Auth0/Entra ID (external accounts, less to learn about IdP internals) | 0014 |
| Local K8s | kind | Phase 6 | minikube (heavier VM driver), Docker Desktop K8s (not reproducible in CI) | 0011 |
| Packaging | Helm | Phase 6 | Kustomize (good; can be added later for overlays) | 0011 |
| Cloud | Azure (proposed) | Phase 6 | AWS | 0012 |
| IaC | Terraform | Phase 6 | Bicep (Azure-only), Pulumi | 0012 |
| CI/CD, GitOps | GitHub Actions, Argo CD | Phase 7 | Azure DevOps, Flux | — |
| Observability | OpenTelemetry SDKs + Collector; locally `grafana/otel-lgtm` all-in-one (Prometheus, Loki, Tempo, Grafana) | NFR-07 | Separate containers locally (RAM), Jaeger (Tempo integrates with Loki/Grafana) | 0013 |
| ML | scikit-learn first, PyTorch only if a baseline proves insufficient; MLflow | FR-AI-* | Starting with deep learning (no baseline to compare against) | — |
| Testing | xUnit, Testcontainers, Pytest, Vitest, Playwright, Pact, k6, Great Expectations (or Soda/pandera, decided in Phase 4) | §6 of brief | — | — |
| Security | Trivy, Gitleaks, Dependabot, CodeQL/SonarQube (SonarCloud free for public repos — verify), Syft for SBOM | NFR-08 | — | — |

### Deferred until justified

| Technology | Would be justified by | Earliest phase |
|------------|-----------------------|----------------|
| Redis | Distributed rate limiting at the gateway with >1 replica; caching latest vitals snapshot | 6 |
| gRPC | Low-latency internal call with a strict contract, e.g. Telemetry → Device "assignment at time t" lookup | 3 (decide in spike) |
| RabbitMQ | Task-queue semantics (per-message ack, retries, priorities), e.g. sending e-mail/SMS notifications | 8+ |
| Airflow | Cross-system orchestration outside Databricks (e.g. local batch backfills) | 6+ |
| Strimzi / Spark Operator | Running Kafka/Spark *inside* Kubernetes, after the basic K8s deployment works | 6+ |

## Kafka vs RabbitMQ

| | Kafka | RabbitMQ |
|-|-------|----------|
| Model | Distributed, partitioned, append-only **log**; consumers track offsets | **Message broker** with queues; messages removed on ack |
| Replay | Native: reset offsets, re-read retained history | Not natural (streams plugin adds a log-like mode) |
| Ordering | Per partition | Per queue (single consumer) |
| Throughput | Very high, sequential disk I/O, batching | High, lower than Kafka for fan-out of large streams |
| Routing | Topic + key → partition; consumers filter | Rich routing (exchanges: direct, topic, fanout, headers) |
| Consumer scaling | Up to #partitions per consumer group | Competing consumers on a queue, no partition ceiling |
| Best for | Event streaming, event sourcing feeds, CDC, analytics pipelines, multiple independent consumers of the same data | Work queues, RPC-style tasks, per-message retries/priorities/TTL, complex routing |

This platform needs replay (BR-03), many independent consumers of the same telemetry (lakehouse,
live UI, anomaly detection) and high throughput → **Kafka**. RabbitMQ would only be justified for a
task-oriented requirement such as reliably sending notifications through external channels.

## Microfrontends vs modular monolith

Microfrontends are chosen here **because this is a learning and portfolio project** whose explicit
goal is to practise independent build/deploy, runtime integration, shared dependencies and error
isolation. In a real organisation the justification would be **organisational**: several teams that
must release independently.

A **modular monolith** Angular app (lazy-loaded feature modules/standalone routes, enforced module
boundaries, one build) is the better choice when:

- one team (or one person) owns the whole UI,
- releases are coordinated anyway,
- performance and simplicity matter more than deployment autonomy,
- you cannot afford version-alignment work across apps (all MFEs must agree on the Angular major version).

Costs accepted by choosing MFEs: more pipelines, runtime contract failures that a compiler would
otherwise catch, duplicated or mismatched dependencies, harder local development (mitigated by
running non-edited MFEs as static bundles).

## CI vs Continuous Delivery vs Continuous Deployment

- **Continuous Integration:** every change is merged frequently and automatically built and tested.
- **Continuous Delivery:** every change that passes the pipeline is *releasable*; promotion to
  production is a manual, one-click decision (approval gate).
- **Continuous Deployment:** every change that passes the pipeline goes to production automatically,
  with no human gate.

This project will practise CI on every PR, continuous delivery to `staging`/`prod` with approval
gates, and continuous deployment to the local `dev` (kind) environment via Argo CD.
