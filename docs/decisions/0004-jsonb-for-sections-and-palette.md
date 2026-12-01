# 0004. Store style sections, recipe sections and palette as jsonb

Status: accepted, 2026-11-30

## Context

Sections and palette colors are ordered value lists owned by one version or recipe, read and written whole, never queried by field.

## Decision

Map them to `jsonb` columns through one converter (`JsonColumn`), instead of child tables.

## Consequences

Order is preserved without an index column, and versions stay immutable rows. Querying inside them needs JSON operators, which nothing does today.
