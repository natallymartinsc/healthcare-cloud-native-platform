# ADR-0005: Avro event contracts with a Schema Registry

- Status: Proposed
- Date: 2026-12-17

## Context
Events are produced by .NET and Python and consumed by .NET, Python and Spark. Schemas will evolve.

## Problem
Prevent producers from breaking consumers and allow safe schema evolution (NFR-12).

## Considered alternatives
1. JSON without schemas.
2. JSON Schema + registry.
3. Protobuf + registry.
4. Avro + registry.

## Decision
Avro with a Confluent-compatible Schema Registry, compatibility mode `BACKWARD` per subject (topic-name strategy). Schemas live in `contracts/avro/` and are registered by CI, not by producers at runtime in non-local environments. Registry implementation (Confluent Schema Registry vs Apicurio) is confirmed in the Phase 3 spike, considering licence (Confluent Community License vs Apache 2.0) and client compatibility.

## Rationale
Avro has first-class Spark support (`from_avro`) and mature .NET/Python clients; the registry enforces compatibility before deployment.

## Trade-offs
Binary payloads are harder to inspect; Spark must strip the 5-byte Confluent wire-format header; another component to run (~0.3–0.4 GB).

## Consequences
CI runs a compatibility check for changed schemas. Breaking changes require a new topic version (`.v2`) and a migration plan.
