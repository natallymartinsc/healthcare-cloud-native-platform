# ADR-0003: Resource-constrained local development profiles

- Status: Proposed
- Date: 2026-12-17

## Context
The development laptop has 4 cores and 7.8 GB RAM (measured; see `docs/architecture/00-environment-assessment.md`). The full platform would need an estimated 8–12 GB just for containers.

## Problem
Keep a reproducible local environment (NFR-10) without exceeding available memory.

## Considered alternatives
1. Run everything locally and accept swapping.
2. Develop only in the cloud.
3. Compose profiles + static frontends + offload heavy workloads (Databricks Free Edition, Codespaces).

## Decision
Option 3. Compose profiles: `core` (Postgres, gateway, CRUD services), `streaming` (Kafka, Schema Registry, telemetry, generator), `auth` (Keycloak), `observability` (otel-lgtm), `spark` (local Spark). An `mvp` profile combines the minimum for the end-to-end slice. Every container sets memory limits; JVM heaps are capped explicitly.

## Rationale
Keeps the zero-cost goal (BR-07) and still exercises real components.

## Trade-offs
More configuration; some integration paths are only exercised in CI or Codespaces; local performance numbers are not representative of production hardware (always reported with the hardware they ran on).

## Consequences
Memory footprints are measured with `docker stats` in Phase 1 and this ADR's estimates replaced with measurements. Benchmarks always state machine and profile.
