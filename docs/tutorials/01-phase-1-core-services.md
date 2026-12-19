# Tutorial — Phase 1: Core services

This tutorial explains *why* the Phase 1 code looks the way it does. Read it with the code open.

## 1. Clean Architecture in practice

Each .NET service has four projects. Dependencies point inward only:

```
Api  ──►  Infrastructure  ──►  Application  ──►  Domain
 (HTTP)      (EF Core)          (use cases)       (rules)
```

- **Domain** (`Patient`, `Device`) has no NuGet dependencies. Every state change goes through a
  method (`Register`, `Assign`, `Deactivate`) that validates and records history. There are no public
  setters, so the rules cannot be bypassed.
- **Application** (`PatientManagement`, `DeviceManagement`) orchestrates: load → call domain → save.
  It defines the repository *port* (`IPatientRepository`) but does not know EF Core.
- **Infrastructure** implements the port with EF Core and translates database errors into
  application exceptions (`ConflictException`).
- **Api** maps HTTP to commands and exceptions to RFC 9457 problem details.

**Trade-off:** four projects for a CRUD-ish service is more ceremony than needed today. It pays off when
rules grow (Device already has interval logic) and when tests should run without a database.
The gateway, which has no business rules, is deliberately a single project.

## 2. The overlapping-assignment problem (the most important lesson of this phase)

The domain checks overlaps in memory. That is **not enough**:

```
Request A: load device (no open assignment) ─┐
Request B: load device (no open assignment) ─┤  both pass the in-memory check
Request A: INSERT assignment, COMMIT         │
Request B: INSERT assignment, COMMIT  ◄──────┘  two open assignments!
```

The device row itself is not updated, so optimistic concurrency (`xmin`) does not detect the race.
The fix is a database invariant: an **exclusion constraint**:

```sql
EXCLUDE USING gist (device_id WITH =, tstzrange(assigned_at, unassigned_at) WITH &&)
```

"No two rows may have the same `device_id` AND overlapping time ranges." `btree_gist` lets a GiST
index handle `=` on a UUID. `tstzrange(x, NULL)` is unbounded, which represents an open assignment.
The integration test `P1_AC_03_Concurrent_assignments_are_serialized_by_the_database` fires
8 concurrent requests and expects exactly one `201`.

The same idea applies to the MRN: the "exists?" query gives a friendly message, the **unique index**
gives the guarantee.

## 3. Half-open intervals

Assignments are `[start, end)`: the start is included and the end is excluded. This is why a new
assignment may start at exactly the instant the previous one ended, and why `AssignmentAt(end)`
returns nothing. Every time-series system (and Spark windows in Phase 4) uses this convention to
avoid counting a boundary event twice.

## 4. Optimistic concurrency with `xmin`

PostgreSQL gives each row version a transaction id in the hidden `xmin` column. EF Core includes it in
`UPDATE ... WHERE id = @id AND xmin = @original`. If another transaction changed the row, zero rows
match → `DbUpdateConcurrencyException` → HTTP 409. No locks are held while the user edits.

## 5. Common production failures and how to troubleshoot them

| Symptom | Likely cause | Where to look |
|---------|--------------|---------------|
| 500 on save after deploy | Migration not applied | `__EFMigrationsHistory` table; service logs at startup |
| Random 409 on update under load | Real concurrent edits (working as designed) or a client retrying | Correlation ID in gateway + service logs |
| `could not translate host name "postgres"` | Service started outside Compose network | Connection string; `docker compose ps` |
| Gateway `/health/ready` 503 | One downstream not ready | The JSON body names the failing dependency |
| Timestamps rejected by Npgsql | Non-UTC `DateTimeOffset` written to `timestamptz` | Domain normalizes with `ToUniversalTime()` |

## 6. Exercises

1. **Break it on purpose:** comment out the exclusion constraint in the device migration, recreate the
   database and run the concurrency test. Explain the failure.
2. **Add a rule:** a device may not be assigned to the same patient twice within 1 hour. Where does
   the rule belong? Write the failing unit test first.
3. **Debug:** call `PUT /api/v1/patients/{id}` from two terminals at nearly the same time. Can you
   produce a 409? Why is it hard? (Hint: the window between read and write.)
4. **Optimize:** run `EXPLAIN ANALYZE` on the patient search with 100k rows. Is the `(family_name,
   given_name)` index used for `ILIKE '%x%'`? Research `pg_trgm` and propose an ADR.
5. **Validate:** extend `scripts/smoke-test.sh` to check that deactivating a patient appears in history.

## 7. Interview questions

- Why is an in-memory invariant check insufficient in a multi-instance service? How else could you
  solve it (pessimistic locking with `SELECT ... FOR UPDATE`, serializable isolation)? Trade-offs?
- What problem do half-open intervals solve?
- What is the difference between optimistic and pessimistic concurrency, and when would you choose each?
- Why should migrations not run at application startup in production?
- Why return RFC 9457 problem details instead of custom error JSON?

## References

- EF Core concurrency: https://learn.microsoft.com/ef/core/saving/concurrency
- Npgsql `xmin` concurrency token: https://www.npgsql.org/efcore/modeling/concurrency.html
- PostgreSQL exclusion constraints: https://www.postgresql.org/docs/current/ddl-constraints.html#DDL-CONSTRAINTS-EXCLUSION
- Range types: https://www.postgresql.org/docs/current/rangetypes.html
- YARP: https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/getting-started
- RFC 9457: https://www.rfc-editor.org/rfc/rfc9457
