# 0001. .NET 10, with Core and Infrastructure projects only

Status: accepted, 2026-11-30

## Context

Phase 1 needs a domain model and its persistence, nothing that serves requests.

## Decision

Target .NET 10 (SDK pinned in `global.json`) with central package management. Two projects: `GameForge.Core` (domain, no package dependencies) and `GameForge.Infrastructure` (art-direction loading, EF Core). Warnings are errors, analyzers at `latest-recommended`.

## Consequences

The domain compiles and tests without a database. A third project is added only when a host needs it.
