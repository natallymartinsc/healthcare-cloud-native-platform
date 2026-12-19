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

## 2026-12-18 — Phase 1 implementation

| Item | AI proposal | Human decision / outcome | Notes |
|------|-------------|--------------------------|-------|
| Toolchain | Install .NET 10 SDK via winget and start Docker Desktop | Developer approved | SDK 10.0.405 installed. Docker Desktop 4.30 failed to start (error dialog); unresolved |
| .NET version | .NET 10 (LTS) instead of the newer .NET 11 (STS) | Applied per Phase 0 policy (prefer LTS) | EF Core 10.0.16, Npgsql 10.0.4 pinned after checking NuGet |
| Test runner | xUnit v3 with VSTest | **Rewritten:** .NET 10 SDK rejects VSTest for Microsoft.Testing.Platform-based projects; switched to MTP via `global.json` | Found by running the tests, not by reading docs |
| Analyzer CA1707 | Underscored test names | Rule disabled for `tests/**` only, via `.editorconfig` | Names carry requirement IDs |
| Overlap invariant | Domain check only | **Extended:** added a PostgreSQL exclusion constraint, because concurrent requests bypass in-memory checks | Integration test written; not yet executed (Docker) |
| Connection string in `appsettings.Development.json` | Initially written with a local password | **Rejected/rewritten:** removed; configuration comes from environment variables | Public repository |
| `provideNoopAnimations` in a frontend test | Generated from older Angular habits | **Rejected:** Angular 22 Material no longer uses `@angular/animations`; test failed, provider removed | |
| Long Windows path | Directory junction, then `subst`, to shorten paths | Works for .NET; **not** for Node/Sass, which resolve back to the real path. Frontend verified from a short-path copy | Recommendation: keep repo in a short path |
