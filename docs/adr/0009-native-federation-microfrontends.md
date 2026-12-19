# ADR-0009: Angular microfrontends with Native Federation

- Status: Proposed
- Date: 2026-12-17

## Context
The brief requires an App Shell plus four independently deployable microfrontends. Current Angular versions build with esbuild by default.

## Problem
Choose a runtime integration mechanism compatible with modern Angular builds.

## Considered alternatives
1. Webpack Module Federation (requires a custom webpack builder, diverging from Angular defaults).
2. Native Federation (esbuild + import maps, standards-based).
3. iframes / Web Components only.
4. Modular monolith (single Angular app) — see trade-off discussion in technology selection.

## Decision
Native Federation, route-based loading of remotes from a runtime manifest (`federation.manifest.json`) so URLs differ per environment without rebuilds. Angular core, router, RxJS and the design system are shared singletons. Each remote is wrapped in an error boundary route that renders a fallback if the remote fails to load. Cross-app communication uses a small typed event bus plus URL state; auth state is owned by the shell.

## Rationale
Stays on the supported Angular build pipeline; import maps are a web standard.

## Trade-offs
Smaller community than webpack MF; all MFEs must align on the Angular major version (limits true independence); runtime contract errors appear only at load time.

## Consequences
Contract tests check that each remote exposes the expected entry points. A version-alignment policy is documented for Angular upgrades.
