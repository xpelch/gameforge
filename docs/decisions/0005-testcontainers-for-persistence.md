# 0005. Test persistence against PostgreSQL in Testcontainers

Status: accepted, 2026-11-30

## Context

The mapping relies on Postgres behaviour: `jsonb`, unique indexes, snake_case names, migrations.

## Decision

Persistence tests start `postgres:17-alpine` once per run with Testcontainers and create one database per test.

## Consequences

Tests prove the real mapping and migrations. Running them needs Docker, locally and on CI.
