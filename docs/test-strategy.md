# Test strategy

## Suites

| Project | Covers | Needs |
|---|---|---|
| `tests/GameForge.Core.Tests` | Domain invariants and prompt composition: versioning, palette, reference kinds and conditioning selection, asset subject rules, every `CompositionErrorKind`, prompt block order | nothing |
| `tests/GameForge.Infrastructure.Tests` | Loading the real art-direction packages, validation failures on copied-and-altered directories, the gitignore policy for third-party references, the importer, EF mapping round-trips, unique constraints, migrations matching the model | Docker, for PostgreSQL via Testcontainers; git on `PATH` |

Run everything with `dotnet test GameForge.slnx`. CI ([`.github/workflows/ci.yml`](../.github/workflows/ci.yml)) runs the same build and tests on every push to `main` and every pull request, on a runner that has Docker.

## Principles

- **Real dependencies.** Persistence tests run against PostgreSQL 17 in a container, never an in-memory provider: `jsonb`, unique indexes and converters only behave truly on the real engine ([ADR 0005](decisions/0005-testcontainers-for-persistence.md)).
- **Isolation.** One container per test run; each test creates its own database (`gameforge_<guid>`) and applies the migrations, so tests share no rows and run in any order.
- **The real art direction.** Loader tests read the committed Watercolor 1996 and Living Illustrated Fantasy packages. Fault injection uses copies of the former. The latter uses an in-memory test anchor for composition, never a production approval.
- **No third-party artwork needed.** Tests pass on a fresh clone without `references/historical/`; one test deletes it explicitly to prove that.
- **Migrations stay in sync.** `HasPendingModelChanges` fails a test when the model changes without a migration.
- **Deterministic time.** Code takes a `TimeProvider`; tests pass a fixed one.

## Conventions

Names follow `Method_Condition_Result`. Each test arranges, acts once, then asserts. Test files are exempt from CA1707 (underscores in names).

## Not covered yet

The API, workers, providers and UI do not exist. Their tests start with them, in the phase that adds them.
