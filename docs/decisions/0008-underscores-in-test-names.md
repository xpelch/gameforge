# 0008. Allow underscores in test method names

Status: accepted, 2026-11-30

## Context

Tests are named `Method_Condition_Result`, which CA1707 flags.

## Decision

CA1707 is disabled for the test projects only, in `.editorconfig`.

## Consequences

Test names read as specifications; production code keeps the rule.
