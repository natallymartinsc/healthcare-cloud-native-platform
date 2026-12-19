# Learning Roadmap

Ordered to match the implementation phases: each concept is learned right before you need it.
Tutorials for each topic will be written in this folder as the phase is implemented.

| Phase | Concepts to learn | Practice before/while implementing | Official references |
|-------|-------------------|------------------------------------|---------------------|
| 1 | DDD tactical patterns (aggregates, invariants), Clean Architecture boundaries, EF Core migrations, Testcontainers, YARP | Model the device-assignment invariant before writing code; write the failing test first | learn.microsoft.com (ASP.NET Core, EF Core, YARP); testcontainers.com |
| 2 | Microfrontend integration patterns, import maps, Native Federation shared deps, OIDC code flow + PKCE, JWT validation | Break a remote on purpose and confirm the shell isolates the failure | angular.dev; github.com/angular-architects/module-federation-plugin (native-federation); keycloak.org/documentation; RFC 6749 / 7636 |
| 3 | Kafka log, partitions, keys, consumer groups, rebalancing, offsets, delivery semantics, idempotent producer, outbox, DLT, schema evolution | Kill a consumer mid-batch and observe redelivery; evolve a schema compatibly and incompatibly | kafka.apache.org/documentation; docs.confluent.io (clients, Schema Registry); avro.apache.org |
| 4 | Spark architecture (driver/executors), lazy evaluation, DataFrames, Structured Streaming, event time, watermarks, checkpoints, Delta transaction log, MERGE, medallion | Read a Delta `_delta_log` by hand; change a watermark and observe dropped late data | spark.apache.org/docs; docs.delta.io |
| 5 | Jobs/stages/tasks, shuffle, skew, AQE, join strategies, caching, spill, small files, reading Spark UI and `explain()` plans | Each lab: predict the result before measuring | spark.apache.org/docs/latest/sql-performance-tuning.html; Spark UI docs |
| 6 | Containers internals, K8s objects (Deployment, Service, Ingress, probes, HPA, PDB, NetworkPolicy), Helm, Terraform state/modules, Azure networking/identity, Databricks Lakehouse/Unity Catalog/bundles | Cause a failing readiness probe and watch rollout behaviour | kubernetes.io/docs; kind.sigs.k8s.io; helm.sh/docs; developer.hashicorp.com/terraform; learn.microsoft.com/azure; docs.databricks.com |
| 7 | CI vs CD vs CD, pipeline design, supply-chain security (SBOM, signing), GitOps reconciliation | Roll back a bad release via Git revert and observe Argo CD | docs.github.com/actions; argo-cd.readthedocs.io; aquasecurity.github.io/trivy |
| 8 | OpenTelemetry signals and context propagation, RED/USE methods, SLIs/SLOs/error budgets, alert design, incident response | Inject latency into a dependency and find it from a trace alone | opentelemetry.io/docs; prometheus.io/docs; grafana.com/docs; sre.google/books |
| 9 | Anomaly detection baselines, evaluation without ground truth, feature engineering on time series, MLflow tracking/registry, drift | Compare z-score vs Isolation Forest on labelled synthetic anomalies | scikit-learn.org; mlflow.org/docs |

Each tutorial will end with exercises that require you to modify, debug, optimize and validate the
implementation yourself, plus interview questions.
