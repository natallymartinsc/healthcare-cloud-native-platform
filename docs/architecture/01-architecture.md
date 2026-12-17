# Architecture

Status: **Proposed — awaiting review** (Phase 0). Nothing below is implemented yet.

Diagrams use Mermaid and render directly on GitHub.

## 1. System context

```mermaid
flowchart LR
    clinician([Clinician])
    admin([Clinical administrator])
    analyst([Data analyst / scientist])
    sre([Platform engineer / SRE])

    subgraph platform[Healthcare Cloud-Native Data & AI Platform]
        core[Web apps, APIs, streaming,<br/>lakehouse and ML]
    end

    devices[[Simulated medical devices<br/>and clinical systems<br/>data generator]]
    idp[[Identity provider<br/>Keycloak]]
    dbx[[Databricks<br/>Free Edition / workspace]]
    gh[[GitHub<br/>repo, Actions, GHCR]]

    devices -- vitals, ECG, telemetry,<br/>clinical events, labs --> core
    clinician -- live vitals, alerts, history --> core
    admin -- patients, devices, assignments --> core
    analyst -- dashboards, datasets, experiments --> core
    sre -- dashboards, alerts, runbooks --> core
    core -- OIDC login / JWT --> idp
    core -- Delta tables, jobs, MLflow --> dbx
    gh -- CI/CD, images --> core
```

## 2. Container architecture

```mermaid
flowchart TB
    subgraph browser[Browser]
        shell[App Shell<br/>Angular + Native Federation]
        pmfe[Patients MFE]
        mmfe[Monitoring MFE]
        amfe[Analytics MFE]
        aimfe[AI Insights MFE]
        ds[(Design system<br/>shared library)]
        shell --> pmfe & mmfe & amfe & aimfe
    end

    gw[API Gateway<br/>YARP / ASP.NET Core<br/>JWT, rate limit, routing]
    kc[Keycloak<br/>OIDC]

    subgraph services[Microservices]
        pat[Patient Service<br/>ASP.NET Core + EF Core]
        dev[Device Service<br/>ASP.NET Core + EF Core]
        tel[Telemetry Service<br/>ASP.NET Core<br/>ingest + live hub]
        ana[Analytics Service<br/>FastAPI + DuckDB/delta-rs]
        noti[Notification Service<br/>ASP.NET Core + SignalR]
        ai[AI Inference Service<br/>FastAPI + MLflow model]
    end

    subgraph data[Data stores]
        pg[(PostgreSQL<br/>one database per service)]
        kafka[(Apache Kafka KRaft<br/>+ Schema Registry)]
        lake[(Delta Lake<br/>Bronze / Silver / Gold)]
        mlflow[(MLflow<br/>tracking + registry)]
    end

    spark[Spark jobs<br/>Structured Streaming + batch]
    gen[Data Generator<br/>Python]

    browser -- HTTPS / WebSocket --> gw
    shell -- OIDC code + PKCE --> kc
    gw --> pat & dev & tel & ana & noti & ai
    gw -. validates JWT .-> kc

    pat -- outbox --> kafka
    dev -- outbox --> kafka
    pat & dev & noti --> pg
    gen -- HTTP batch --> tel
    gen -. direct produce (bulk/ECG) .-> kafka
    tel -- produce raw --> kafka
    kafka -- consume validated --> tel
    kafka --> ai
    ai -- alerts --> kafka
    kafka --> noti
    kafka --> spark
    spark --> lake
    ana --> lake
    ai --> mlflow
    spark -. features .-> mlflow
```

### Service responsibilities and boundaries

| Service | Bounded context | Owns | Publishes | Consumes | Tech |
|---------|-----------------|------|-----------|----------|------|
| API Gateway | Edge | Routes, policies | — | — | YARP on ASP.NET Core |
| Patient Service | Patient administration | `patients` DB | `PatientRegistered`, `PatientUpdated`, `PatientDeactivated` | — | ASP.NET Core, EF Core |
| Device Service | Device registry | `devices` DB (devices, assignment intervals) | `DeviceRegistered`, `DeviceAssigned`, `DeviceUnassigned` | `PatientDeactivated` (auto-unassign) | ASP.NET Core, EF Core |
| Telemetry Service | Ingestion | No DB (stateless) | Raw telemetry topics | Validated vitals (live UI fan-out) | ASP.NET Core, Confluent .NET client, SignalR |
| Analytics Service | Analytics read model | Read-only access to Gold/Silver | — | — | FastAPI, DuckDB / delta-rs |
| Notification Service | Alerting | `notifications` DB (alert lifecycle, ack) | `AlertAcknowledged` | `AlertRaised` | ASP.NET Core, SignalR |
| AI Inference Service | Anomaly detection | Model artifacts (via MLflow) | `AlertRaised` | Validated vitals | FastAPI, scikit-learn, confluent-kafka |

Why this split: Patient and Device are separate because device assignment has its own lifecycle
and invariants (non-overlapping intervals) and changes for different reasons than demographics.
Telemetry ingestion is separate because its scaling profile (high-throughput, stateless) is
completely different from CRUD services. Python is used where the ecosystem matters (data/ML);
.NET where you already have depth and where DDD/EF Core shine. See ADR-0006.

## 3. Event-driven architecture

```mermaid
flowchart LR
    gen[Generator] -->|HTTP batch| tel[Telemetry Service<br/>schema validation]
    gen -.->|direct produce| rawE

    tel -->|valid| rawV[healthcare.telemetry.vitals.raw.v1<br/>key=deviceId]
    tel -->|valid| rawE[healthcare.telemetry.ecg.raw.v1<br/>key=deviceId]
    tel -->|HTTP 400 + reason| gen

    pat[Patient Service] -->|outbox relay| patT[healthcare.patient.events.v1<br/>key=patientId]
    dev[Device Service] -->|outbox relay| devT[healthcare.device.events.v1<br/>key=deviceId]

    rawV --> ss[Spark Streaming<br/>group: lakehouse-bronze]
    rawE --> ss
    patT --> ss
    devT --> ss

    rawV --> ai[AI Inference<br/>group: anomaly-detector]
    ai -->|AlertRaised| alerts[healthcare.alerts.v1<br/>key=patientId]
    ai -->|poison message| dltA[healthcare.telemetry.vitals.raw.v1.anomaly-detector.dlt]

    rawV --> live[Telemetry live hub<br/>group: live-fanout]
    alerts --> noti[Notification Service<br/>group: notification]
    noti -->|failed after retries| dltN[healthcare.alerts.v1.notification.dlt]

    patT --> devC[Device Service<br/>consumes PatientDeactivated]
```

### Topic design (initial)

| Topic | Key | Partitions (local / cloud) | Retention | Notes |
|-------|-----|----------------------------|-----------|-------|
| `healthcare.patient.events.v1` | `patientId` | 3 / 6 | 30 d | Per-patient ordering. Compacted snapshot topic may be added later. |
| `healthcare.device.events.v1` | `deviceId` | 3 / 6 | 30 d | Assignment history drives telemetry attribution. |
| `healthcare.telemetry.vitals.raw.v1` | `deviceId` | 3 / 12 | 7 d | Ordered per device; device→patient resolved downstream by event time. |
| `healthcare.telemetry.ecg.raw.v1` | `deviceId` | 3 / 12 | 2 d | High volume; samples batched per message (e.g. 1 s @ 250 Hz). |
| `healthcare.clinical.events.v1` | `patientId` | 3 / 6 | 30 d | |
| `healthcare.lab.results.v1` | `patientId` | 3 / 6 | 30 d | Often late-arriving by design. |
| `healthcare.alerts.v1` | `patientId` | 3 / 6 | 30 d | Same contract for rule-based (v0) and ML detectors. |
| `<source-topic>.<consumer-group>.dlt` | original key | 1 / 3 | 14 d | Original payload + headers `x-error-*`, `x-original-offset`. |

**Why key telemetry by `deviceId`, not `patientId`?** The device is the producer and the natural
ordering unit; a device can be reassigned, and keying by patient would require the producer to know
the assignment. Trade-off: per-patient ordering across multiple devices is not guaranteed, so
consumers that need it must sort by event time (Spark does this via windows/watermarks).

### Event envelope (all topics)

| Field | Purpose |
|-------|---------|
| `eventId` (UUID v7) | Idempotency / deduplication key; time-ordered |
| `eventType`, `schemaVersion` | Routing and evolution |
| `source` | Producing service or device |
| `occurredAt` | **Event time** (device clock) — drives windows and watermarks |
| `producedAt` | Processing time at producer — used to measure lag and clock skew |
| `correlationId` | Business correlation across services |
| `payload` | Event-specific Avro record |
| Kafka headers `traceparent`, `tracestate` | W3C trace context propagation for OpenTelemetry |

Delivery semantics: **at-least-once** end to end, made effectively-once in outcomes by idempotent
consumers (`processed_events` table in the same DB transaction) and `eventId` deduplication in Spark.
See ADR-0008.

## 4. Data engineering architecture

```mermaid
flowchart LR
    subgraph sources[Kafka topics]
        k1[vitals.raw]
        k2[ecg.raw]
        k3[patient / device events]
        k4[clinical / lab]
    end

    subgraph bronze[Bronze - raw, append-only]
        b1[(bronze.telemetry_events<br/>raw bytes + kafka topic/partition/offset<br/>+ ingestion time)]
        b2[(bronze.reference_events)]
    end

    subgraph silver[Silver - validated, conformed]
        s1[(silver.vitals<br/>decoded, typed, units standardized<br/>dedup by eventId within watermark)]
        s2[(silver.ecg_segments)]
        s3[(silver.device_assignments<br/>SCD2 validity intervals)]
        s4[(silver.patients)]
        q[(silver.quarantine<br/>invalid events + reason)]
    end

    subgraph gold[Gold - business-ready]
        g1[(gold.patient_vitals_1m / 1h<br/>event-time windows)]
        g2[(gold.patient_daily_summary)]
        g3[(gold.data_quality_metrics)]
        g4[(gold.anomaly_features)]
    end

    k1 & k2 --> |Structured Streaming<br/>checkpointed| b1
    k3 & k4 --> b2
    b1 --> |stream: decode, validate,<br/>dedup, watermark| s1 & s2
    b1 --> q
    b2 --> s3 & s4
    s1 --> |enrich: join assignment<br/>valid at occurredAt| g1
    s1 & s4 --> g2
    b1 & s1 & q --> g3
    s1 & s3 --> g4

    g1 & g2 & g3 --> api[Analytics Service]
    g4 --> ml[ML training / batch inference]
```

Key processing rules:

- **Bronze** never drops data. It stores the original bytes so any bug downstream can be fixed and
  replayed from Bronze.
- **Silver** decodes with the registered schema version, validates ranges/units, routes failures to
  quarantine, and deduplicates on `eventId` with a watermark (e.g. 10 min) to bound state.
- **Attribution** joins each reading to the device assignment valid at `occurredAt` (temporal join),
  not "current assignment" — a classic correctness bug in real systems.
- **Gold** uses event-time windows; late data inside the watermark updates aggregates, later data is
  counted in `gold.data_quality_metrics`.
- Every streaming query has its own checkpoint location; restart behaviour is tested (AC-09).

Local implementation: PySpark (local mode) + `delta-spark` writing to a mounted volume.
Databricks implementation: same transformation code packaged as a wheel, run by Databricks Jobs
defined in Declarative Automation Bundles, writing Unity Catalog tables. See ADR-0010.

## 5. Deployment architecture

```mermaid
flowchart TB
    subgraph local[Local laptop - 8 GB RAM]
        direction TB
        compose[Docker Compose profiles<br/>core / streaming / auth / observability / spark]
        kind[kind cluster - subset of services<br/>Helm charts, Ingress, HPA demo]
    end

    subgraph ci[GitHub]
        actions[GitHub Actions<br/>per-unit pipelines]
        ghcr[GHCR images]
        repo[(Git repo<br/>Helm values per env)]
    end

    subgraph azure[Azure - planned, only with explicit approval]
        direction TB
        aks[AKS<br/>services + Strimzi Kafka or managed Kafka]
        acr[ACR]
        kv[Key Vault]
        pgf[(PostgreSQL Flexible Server)]
        adls[(ADLS Gen2<br/>Delta Lake)]
        adb[Azure Databricks<br/>Unity Catalog, Jobs, MLflow]
        mon[Azure Monitor / Managed Grafana]
        argo[Argo CD in AKS]
    end

    dbxfree[Databricks Free Edition<br/>notebooks, jobs, MLflow]

    actions --> ghcr
    actions -- bundle deploy --> dbxfree
    argo -- pulls desired state --> repo
    argo --> aks
    aks --> pgf & adls & kv
    adb --> adls
    actions -. terraform plan only<br/>until approved .-> azure
```

Environments: `local` (Compose), `dev` (kind, local), `staging` and `prod` (cloud, Terraform
workspaces + Helm values + Argo CD applications). Cloud environments stay **plan-only** until you
explicitly approve provisioning, with budget alerts configured first.
