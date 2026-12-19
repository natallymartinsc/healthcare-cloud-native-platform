# ADR-0008: Transactional outbox, idempotent consumers, retries and DLTs

- Status: Proposed
- Date: 2026-12-17

## Context
Patient and Device services must update their database and publish an event. Kafka delivers at least once.

## Problem
Avoid the dual-write problem (DB commit succeeds, publish fails or vice versa) and avoid double-processing on redelivery.

## Considered alternatives
1. Publish after commit (lost events on crash).
2. Distributed transactions (2PC) — not supported by Kafka with Postgres.
3. Transactional outbox + relay; idempotent consumers.
4. CDC with Debezium reading the outbox table.

## Decision
Option 3: services insert into an `outbox` table in the same transaction as the state change; a background relay publishes and marks rows as sent. Consumers record `eventId` in a `processed_events` table in the same transaction as their side effects. Transient failures: retry with exponential backoff and jitter (Polly / tenacity); after N attempts → dead-letter topic. Outbound HTTP calls use circuit breakers. Debezium (option 4) is an optional later exercise.

## Rationale
Guarantees "if the state changed, the event will eventually be published", using only components already present.

## Trade-offs
Polling relay adds latency (sub-second to seconds) and DB load; events can be published more than once (hence idempotent consumers); ordering is per aggregate only.

## Consequences
Every event has a unique `eventId`. Outbox and processed-event tables need cleanup jobs. Replay is safe by design.
