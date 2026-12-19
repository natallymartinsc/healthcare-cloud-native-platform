# Web shell (Angular)

Phase 1 Angular application for patient and device management. In Phase 2 it becomes the
microfrontend **shell**, and the patient/device features move to remotes.

| Command | Purpose |
|---------|---------|
| `npm ci` | Install exact dependency versions from the lockfile |
| `npm start` | Dev server on http://localhost:4200, proxying `/api` to the gateway on :8080 |
| `npx ng build` | Production build into `dist/shell/browser` |
| `npx ng test --watch=false` | Unit tests (Vitest) |

Stack: Angular 22 (standalone components, signals, zoneless change detection), Angular Material 22,
lazy-loaded routes, RFC 9457 problem details mapped to form field errors.

> **Windows note:** the Angular toolchain (Node module resolution and the native Sass compiler)
> fails when the project path is very long (> ~200 characters). Keep the repository in a short
> path such as `C:\dev\healthcare-cloud-native-platform`.
