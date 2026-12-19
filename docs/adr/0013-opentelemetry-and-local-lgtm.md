# ADR-0013: OpenTelemetry everywhere; Grafana LGTM all-in-one locally

- Status: Proposed
- Date: 2026-12-17

## Context
Logs, metrics and traces are required across HTTP and Kafka (NFR-07) on a RAM-limited machine.

## Problem
Standardise instrumentation and keep the local backend light.

## Considered alternatives
1. Vendor-specific agents.
2. OpenTelemetry SDKs + Collector + separate Prometheus, Loki, Tempo/Jaeger, Grafana containers.
3. OpenTelemetry SDKs + `grafana/otel-lgtm` single container locally; separate components in K8s.

## Decision
Option 3. All services export OTLP. Trace context is propagated over HTTP (W3C `traceparent`) and Kafka headers. Logs are structured JSON with `trace_id`, `span_id` and `correlation_id`.

## Rationale
One container locally instead of five; the instrumentation code is identical in every environment because only the OTLP endpoint changes.

## Trade-offs
The all-in-one image is for development only (no persistence/HA tuning); production-style configuration is learned in the K8s phase.

## Consequences
Dashboards and alert rules are stored as code in `observability/` and provisioned automatically.
