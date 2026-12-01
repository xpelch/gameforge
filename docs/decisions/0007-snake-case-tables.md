# 0007. snake_case table and column names

Status: accepted, 2026-11-30

## Context

PostgreSQL folds unquoted identifiers to lower case; PascalCase names force quoting in every manual query.

## Decision

EF configurations name tables and columns in snake_case.

## Consequences

Plain SQL against the database reads naturally. Names differ between C# and SQL.
