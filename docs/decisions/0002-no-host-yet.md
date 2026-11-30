# 0002. No API or worker host in Phase 1

Status: accepted, 2026-11-30

## Context

The spec names an API, workers and a studio UI. None has a use before a provider exists.

## Decision

`src/GameForge.Api`, `src/GameForge.Workers` and `src/GameForge.Studio` stay empty folders. The importer is a library class, exercised by tests.

## Consequences

No speculative endpoints or job contracts. Importing the art direction into a local database needs a host or a small CLI, added with the first phase that needs it.
