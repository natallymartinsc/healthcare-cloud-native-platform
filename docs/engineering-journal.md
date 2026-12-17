# Engineering Journal

Records AI-generated proposals and the human decisions taken on them. Only real events are logged.

## 2026-12-17 — Repository creation and Phase 0

| Item | AI proposal | Human decision | Notes |
|------|-------------|----------------|-------|
| Repo creation | Create a private repo via the GitHub connector | Connector returned 403 (no permission); developer chose to create the repo manually on github.com and made it **public** | Public visibility raises the importance of secret scanning (R-05) |
| Initial scaffold | README, PROJECT_STATUS, .gitignore, folder skeleton; no LICENSE (licence choice left to developer) | Accepted (pushed to `main`) | `core.longpaths` enabled locally because of a deep Windows path |
| Phase 0 docs | Environment assessment, requirements, MVP, diagrams, technology selection, ADR-0001..0014, backlog, roadmap, risks, learning roadmap | **Pending review** | All ADRs are `Proposed` until reviewed |

### Review checklist applied to AI output (Phase 0)
- Hardware/tool facts come from commands run on the machine, not assumptions.
- No version numbers asserted without verification; pinning deferred to each phase.
- Unverified external limits (Databricks Free Edition, Codespaces quota) explicitly marked "to verify".
