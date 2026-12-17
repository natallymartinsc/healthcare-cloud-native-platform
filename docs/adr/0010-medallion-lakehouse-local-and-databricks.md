# ADR-0010: Medallion lakehouse on Delta Lake — local Spark and Databricks

- Status: Proposed
- Date: 2026-12-17

## Context
Batch and streaming processing are required, with a Databricks integration and no paid resources initially.

## Problem
Run the same pipelines locally (free, observable via Spark UI) and on Databricks.

## Considered alternatives
1. Databricks only.
2. Local only.
3. Shared PySpark transformation library, two runners: local (spark-submit / pytest) and Databricks (Jobs via Declarative Automation Bundles).

## Decision
Option 3. Transformations are pure functions `DataFrame -> DataFrame` in a Python package (testable with a local SparkSession). Local storage: Delta tables on a mounted volume. Databricks: Unity Catalog tables in Free Edition where supported. Performance labs run **locally** because they require full Spark UI access and controlled resources. Orchestration: Databricks Workflows on Databricks; Makefile targets locally; Airflow deferred. The analytics API reads Gold via DuckDB/delta-rs.

## Rationale
Testable code independent of the platform; free; avoids lock-in to notebooks.

## Trade-offs
Two environments to keep compatible (Spark/Delta versions); Free Edition limits (serverless-only compute, quotas — to be verified in Phase 6) may prevent some features.

## Consequences
A compatibility table (Spark, Delta, Java, Python, Databricks runtime) is maintained in `data-engineering/README.md`. A Free Edition vs paid feature matrix is produced in Phase 6.
