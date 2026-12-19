# ADR-0012: Azure as the primary cloud provider (proposed), Terraform for IaC

- Status: Proposed — requires your review
- Date: 2026-12-17

## Context
One cloud must be chosen; paid resources only with explicit approval.

## Problem
Choose the provider that best fits the stack, learning goals and cost.

## Considered alternatives
1. AWS (EKS, S3, MSK, RDS, Databricks on AWS).
2. Azure (AKS, ADLS Gen2, Azure Databricks, PostgreSQL Flexible Server, Key Vault, Entra ID).

## Decision
Azure, with Terraform (azurerm provider) organised as modules + per-environment roots (`dev`, `staging`, `prod`).

## Rationale
Azure Databricks is a first-party Azure service (simpler identity and networking with Unity Catalog), strong .NET alignment, AKS has a free control-plane tier, and Azure is widely used in healthcare enterprises in Brazil and globally. AWS would be equally valid; the choice favours the Databricks + .NET combination.

## Trade-offs
AWS has a larger market share and some services (MSK) have no direct Azure equivalent (Event Hubs Kafka endpoint, Confluent Cloud or Strimzi instead). Azure credit-based trials are time-limited.

## Consequences
Before any `terraform apply`: cost estimate, budget alert with action, `terraform destroy` procedure documented and tested on the smallest environment. CI runs `terraform fmt`, `validate`, `tflint`/`trivy config` and `plan` only.
