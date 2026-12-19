# ADR-0006: Service boundaries, language allocation and API gateway

- Status: Proposed
- Date: 2026-12-17

## Context
The brief requires six services and both .NET and Python.

## Problem
Draw boundaries that minimise coupling, and allocate languages for good reasons rather than variety.

## Considered alternatives
1. One language everywhere.
2. Allocate by ecosystem strength: .NET for transactional domain services and high-throughput ingestion; Python for analytics and ML.
3. Merge Patient and Device into one service.

## Decision
Option 2 with Patient and Device separated. Patient, Device, Telemetry, Notification and the YARP gateway in ASP.NET Core; Analytics and AI Inference in FastAPI. Boundaries and ownership are listed in `docs/architecture/01-architecture.md`. Clean Architecture (Domain / Application / Infrastructure / API) is applied to Patient and Device, where business rules exist; Telemetry stays thin and does not get layers it does not need.

## Rationale
Device assignment has invariants (no overlapping intervals; temporal lookup) and a different change cadence from demographics. Python is where Spark, DuckDB, scikit-learn and MLflow are native.

## Trade-offs
Two toolchains, two sets of observability and testing libraries. Separate Patient/Device adds an eventual-consistency case (patient deactivated → devices unassigned asynchronously).

## Consequences
Inter-service communication is asynchronous by default. Synchronous calls go only through the gateway (browser → service) unless a later ADR justifies gRPC.
