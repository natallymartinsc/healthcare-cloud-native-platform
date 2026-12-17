# ADR-0007: Database per service on a shared PostgreSQL instance (local)

- Status: Proposed
- Date: 2026-12-17

## Context
Microservices should not share tables; RAM is constrained locally.

## Problem
Achieve data ownership without running one database server per service on 8 GB of RAM.

## Considered alternatives
1. One shared schema.
2. One PostgreSQL container per service.
3. One PostgreSQL instance; one database and one login role per service.

## Decision
Option 3 locally and in dev; separate databases (or servers, depending on cost) in staging/prod. Each service's role can only access its own database. Migrations are owned by the service (EF Core migrations) and run as a separate step/job, not at app startup in non-local environments.

## Rationale
Enforces ownership with permissions while costing one process.

## Trade-offs
A noisy neighbour can affect all services; one instance is a single point of failure locally (acceptable in dev).

## Consequences
No cross-database joins. Data needed by another service arrives through events (e.g. Notification keeps its own patient display-name projection).
