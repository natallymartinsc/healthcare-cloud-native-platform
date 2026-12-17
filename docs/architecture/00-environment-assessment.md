# Local Environment Assessment

_Captured on 2026-12-17 by running inspection commands on the primary development machine.
Values below are observed, not estimated, unless marked otherwise._

## Hardware and OS

| Item | Observed value |
|------|----------------|
| OS | Windows 11 Home Single Language, build 26300 |
| CPU | Intel Core i5-8265U @ 1.60 GHz, 4 cores / 8 threads |
| RAM | 7.8 GB total, **0.8 GB free** at inspection time (IDE, browser and Claude app running) |
| Disk (C:) | 37.7 GB free |
| Virtualization | Hypervisor present (WSL2 / Docker Desktop backend available) |

## Installed tooling

| Tool | Status | Notes |
|------|--------|-------|
| Git | 2.38.1 | Works. `core.longpaths` had to be enabled for this repo (deep scratch path). |
| Docker Desktop | Client 26.1.1 | **Daemon not running** at inspection time. WSL2 distros `docker-desktop` present. |
| kubectl | v1.29.2 (bundled with Docker Desktop) | Client only. |
| .NET SDK | 6.0.408, 7.0.302 | **Both out of support.** A current LTS SDK must be installed (see below). |
| Node.js / npm | v22.23.1 / 12.2.1 | OK for Angular; exact compatibility checked when pinning Angular. |
| Angular CLI | 18.1.4 (global) | Outdated. The project will pin Angular per workspace, not rely on the global CLI. |
| Python | 3.9.6 (default), 3.11.4 (via `py -3.11`) | 3.9 is end-of-life. Use 3.11 per-project virtual environments. |
| Java | JDK 17.0.1 present in `C:\Program Files\Java` | `java -version` on PATH printed nothing — the Oracle `javapath` shim needs fixing (needed by local Spark). |
| WSL | Ubuntu (WSL **1**), docker-desktop (WSL 2) | Ubuntu distro should be converted to WSL 2 if used for development. |
| kind, minikube, helm, terraform, k6, make | **Missing** | Install when the phase that needs them starts. |
| Azure CLI, AWS CLI, Databricks CLI | **Missing** | Not needed before Phase 6. |
| GitHub CLI (`gh`) | **Missing** | Optional; convenient for PRs and Actions logs. |

## Infrastructure limitations (most important finding)

**7.8 GB of RAM cannot run the full target platform at once.** Windows, an IDE and a browser
already consume most of it. Estimated footprints (to be replaced by measured values with
`docker stats` in Phase 1):

| Component | Estimated memory |
|-----------|------------------|
| Docker Desktop / WSL2 VM overhead | ~1 GB |
| Kafka broker (KRaft, 512 MB heap) | ~0.7 GB |
| Schema Registry | ~0.3–0.4 GB |
| PostgreSQL | ~0.15 GB |
| Each ASP.NET Core service | ~0.08–0.15 GB |
| Each FastAPI service | ~0.08–0.12 GB |
| Keycloak | ~0.5–0.7 GB |
| Grafana LGTM all-in-one | ~0.6–1 GB |
| Spark local (driver) | 1.5–2 GB |
| Angular dev server (per app) | ~0.3–0.5 GB |

Consequences, recorded in [ADR-0003](../adr/0003-resource-constrained-local-profiles.md):

1. Docker Compose is split into **profiles** (`core`, `streaming`, `auth`, `observability`, `spark`);
   no workflow requires all of them simultaneously.
2. Microfrontends not being edited run as built static bundles behind nginx (a few MB), not as dev servers.
3. Heavy Spark experiments and full-cluster Kubernetes demos use **Databricks Free Edition** or
   **GitHub Codespaces** (cloud dev machine with more RAM; free monthly quota — verify current limits before relying on it).
4. Local Kubernetes (kind) runs a **subset** of the platform.
5. A RAM upgrade to 16 GB, if the laptop supports it, is the single most effective improvement.

## Setup actions required before Phase 1

- [ ] Start Docker Desktop; set WSL2 memory limit in `%UserProfile%\.wslconfig` (proposed: `memory=4GB`, `swap=4GB`).
- [ ] Install the current .NET LTS SDK (verify on dotnet.microsoft.com; .NET 6/7 are out of support).
- [ ] Create a Python 3.11 virtual environment per Python project.
- [ ] Fix `java` on PATH to point at JDK 17.
- [ ] Install `make` (e.g. via winget) or use the PowerShell scripts provided in `scripts/`.
- [ ] Free disk space: container images and Spark data will consume 10–20 GB.
