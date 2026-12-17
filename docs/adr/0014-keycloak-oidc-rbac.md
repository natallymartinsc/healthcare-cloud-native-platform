# ADR-0014: Keycloak for OIDC authentication and RBAC

- Status: Proposed
- Date: 2026-12-17

## Context
Centralised authentication across microfrontends and services with roles (BR-06, NFR-08).

## Problem
Pick an identity provider usable locally at zero cost and representative of enterprise OIDC.

## Considered alternatives
1. Custom JWT issuing in a service (insecure, reinvents the wheel).
2. Cloud IdP (Entra ID, Auth0).
3. Keycloak.

## Decision
Keycloak with a realm exported as code (`security/keycloak/realm-export.json`, no secrets). The shell uses Authorization Code + PKCE; the gateway validates JWTs; services re-validate audience and enforce role-based policies. Roles: `clinician`, `clinical-admin`, `analyst`, `ml-engineer`, `platform-admin`.

## Rationale
Standard OIDC, runs locally, and the same concepts apply to Entra ID later.

## Trade-offs
~0.5–0.7 GB RAM; realm configuration drift if edited only in the UI.

## Consequences
Keycloak runs in the `auth` profile. Local test users are created from the realm file with generated passwords documented in `.env.example` (placeholders only).
