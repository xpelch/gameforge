# GameForge

AI-first production platform that turns structured creative specifications into consistent, game-ready assets. The first project it serves is an original fantasy monster-collecting RPG in a mid-1990s Japanese watercolor illustration style; the platform itself stays independent of that game.

This file is the canonical instruction set for every coding agent (Codex, Claude Code). `CLAUDE.md` only imports it.

## Read before working

- [`docs/spec.md`](docs/spec.md): the product and engineering specification (domain, pipeline, image processing, evaluation, studio, animation, first milestone). Read it in full before designing or implementing anything.
- [`docs/plan.md`](docs/plan.md): the phased checklist and the current phase. Work only on the current phase.
- [`art-direction/watercolor-1996/`](art-direction/watercolor-1996/): the authoritative art direction (`style.md`, `references/`). Read it before touching prompts, recipes or evaluation.

## Current state

Repository skeleton only: no code yet. The next step is Phase 1 of `docs/plan.md`: architecture document, domain model specification, technical uncertainties, test strategy, then the first milestone.

## Stack

ASP.NET Core backend, React + TypeScript studio (`src/GameForge.Studio`), PostgreSQL metadata, Hangfire jobs, Python workers for image processing (`workers/`), ComfyUI for local and remote generation, S3-compatible object storage, Docker Compose for local infrastructure, Unity as the first engine integration (`integrations/unity`).

Shape: a modular monolith with independently executable AI workers. Add a project, service or abstraction only when the current vertical slice needs it.

## Working rules

- **Vertical slices.** Each phase works end to end before the next starts; speculative features wait.
- **Honest integrations.** Real integrations where credentials and dependencies exist; test doubles are named as such, and a mocked integration is never reported as operational.
- **Provider independence.** Generation providers sit behind an interface; business logic never branches on a provider.
- **Provenance.** Original generated images are immutable; processing is non-destructive and every derivative records its source, recipe, resolved prompt, provider, model version, parameters, processing history, evaluation and approval.
- **Human approval** gates every production export. AI evaluation scores are advisory.
- **White paper is art.** Background removal uses segmentation; untouched white regions inside a figure stay opaque.
- **Original IP only.** No existing franchise characters, symbols or distinctive designs, in prompts, references or outputs.
- **Tests after each phase**, run and passing before the phase is marked done in `docs/plan.md`. Blockers, assumptions and decisions go in `docs/decisions/` (one file per decision).
- **Parallel agents** work on separate branches or worktrees, never on the same files at once. The default split (who builds, who reviews) is in `docs/plan.md`.

## Layout

| Path | Holds |
| --- | --- |
| `src/` | .NET solution (`Api`, `Core`, `Infrastructure`, `Workers`) and the React studio |
| `workers/image-processing/` | Python segmentation, alpha cleanup, normalization, atlas tools |
| `art-direction/<style>/` | style spec, palette, evaluation criteria, references, generation recipes |
| `workflows/` | workflow definitions per asset family, plus validation |
| `assets/` | `source/` (inputs, tracked), `generated/` and `exported/` (local cache, ignored; object storage is the store), `approved/` |
| `integrations/unity/` | Unity import package and test scene |
| `tests/` | cross-cutting and end-to-end tests |
