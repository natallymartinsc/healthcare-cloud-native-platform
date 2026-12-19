# ADR-0002: Monorepo with independently buildable and deployable units

- Status: Proposed
- Date: 2026-12-17

## Context
Around 15 deployable units (6 services, gateway, 5 frontends, data jobs, ML) are maintained by one developer.

## Problem
How to organise source code so units stay independent while keeping cross-cutting changes (contracts, CI templates) easy.

## Considered alternatives
1. Polyrepo (one repo per unit).
2. Monorepo with a single build.
3. Monorepo with per-unit builds triggered by path filters.

## Decision
Option 3. Each unit has its own folder, dependency manifest, Dockerfile, tests and GitHub Actions workflow filtered by `paths:`. Shared contracts live in `contracts/` (Avro schemas, OpenAPI) and are versioned.

## Rationale
Atomic changes across contract + producer + consumer in one PR; a single place for a portfolio reviewer; independence is still enforced by separate builds and images.

## Trade-offs
Path-filter CI is easy to get wrong (missed triggers); repository grows large; it is tempting to share code that should not be shared.

## Consequences
No project references across service folders (only through contracts). Each unit is versioned and tagged independently (`patient-service/v1.2.0`).
