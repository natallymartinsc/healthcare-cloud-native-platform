# ADR-0011: kind for local Kubernetes, Helm for packaging, operators deferred

- Status: Proposed
- Date: 2026-12-17

## Context
Phase 6 requires Kubernetes locally with limited RAM; Docker Desktop is installed.

## Problem
Pick a local distribution and packaging approach that is also usable in CI.

## Considered alternatives
1. minikube.
2. Docker Desktop's built-in Kubernetes.
3. kind.
4. k3d.

## Decision
kind (single node locally, multi-node config available in CI) and Helm charts per service with a shared library chart. Strimzi and the Spark Operator are evaluated only after services run on K8s with plain manifests/Helm.

## Rationale
kind runs inside Docker (no extra VM), is identical in GitHub Actions, and its cluster config is versionable.

## Trade-offs
LoadBalancer and Ingress need extra setup; node-level failure simulation is limited; memory still constrains how much runs at once.

## Consequences
Local K8s runs a subset (gateway, Patient, Device, Telemetry, Postgres, single Kafka). The full topology is demonstrated in cloud or Codespaces only with approval.
