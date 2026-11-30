# 0003. Use the DbContext directly, without repository interfaces

Status: accepted, 2026-11-30

## Context

The only persistence consumer is `ArtDirectionImporter`.

## Decision

It takes `GameForgeDbContext` directly. No repository or unit-of-work abstraction.

## Consequences

Less code; EF already is the unit of work. An abstraction can be introduced when a second consumer shows which queries are shared.
