# 0006. Treat EF migrations as generated code

Status: accepted, 2026-11-30

## Context

EF scaffolds migrations that break the repository's analyzer rules (array literals, naming).

## Decision

`.editorconfig` marks `**/Persistence/Migrations/*.cs` as generated code. Migrations are scaffolded with the local `dotnet-ef` tool and not hand-edited.

## Consequences

The analyzers stay strict for written code. A test fails when the model drifts from the last migration.
