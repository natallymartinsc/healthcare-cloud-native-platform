# ADR-0004: Apache Kafka (KRaft) as the event backbone; RabbitMQ deferred

- Status: Proposed
- Date: 2026-12-17

## Context
Telemetry must be consumed independently by the lakehouse, live UI and anomaly detection, and history must be replayable (BR-03, FR-TEL-07).

## Problem
Choose the asynchronous communication backbone.

## Considered alternatives
1. RabbitMQ.
2. Apache Kafka.
3. Both from day one.
4. Managed alternative (Azure Event Hubs with Kafka endpoint) — cloud only.

## Decision
Apache Kafka in KRaft mode (no ZooKeeper), single broker locally, replication factor 3 in cloud. RabbitMQ is not introduced until a task-queue requirement exists. The choice between Strimzi on AKS and a managed Kafka-compatible service is deferred to Phase 6.

## Rationale
Log-based retention gives replay and multiple consumer groups for free; integrates natively with Spark Structured Streaming. Comparison in `docs/architecture/02-technology-selection.md`.

## Trade-offs
Kafka is operationally heavier (partitions, rebalancing, offsets, retention). Single-broker local setup cannot demonstrate replication failures; that happens in K8s/cloud phases.

## Consequences
Producers use `acks=all` and idempotence; consumers commit offsets only after processing; dead-letter topics per consumer group; consumer lag is a monitored SLI.
