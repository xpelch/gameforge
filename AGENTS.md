# GameForge

AI-first production platform that turns structured creative specifications into consistent, game-ready assets. The first project it serves is an original fantasy monster-collecting RPG in a mid-1990s Japanese watercolor illustration style; the platform itself stays independent of that game.

This file is the canonical instruction set for every coding agent (Codex, Claude Code). `CLAUDE.md` only imports it.

## Read before working

- [`docs/spec.md`](docs/spec.md): the product and engineering specification (domain, pipeline, image processing, evaluation, studio, animation, first milestone). Read it in full before designing or implementing anything.
- [`docs/plan.md`](docs/plan.md): the phased checklist and the current phase. Work only on the current phase.
- [`art-direction/watercolor-1996/`](art-direction/watercolor-1996/): the art direction. `style.md` is its authority; `references/README.md` separates the historical bootstrap reference (third-party, local only, generation 0) from the approved original anchors (production). Read it before touching prompts, recipes or evaluation.

## Current state

Phase 1 is done: `GameForge.Core` (domain) and `GameForge.Infrastructure` (art-direction loading, EF Core on PostgreSQL) build and test with `dotnet test GameForge.slnx` (Docker needed for the persistence suite). `Api`, `Workers` and `Studio` are still empty folders. Read [`docs/architecture.md`](docs/architecture.md), [`docs/domain-model.md`](docs/domain-model.md) and [`docs/technical-uncertainties.md`](docs/technical-uncertainties.md) before Phase 2; the last one lists what blocks it.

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
- **Original IP only.** No existing franchise characters, symbols or distinctive designs, in prompts, tracked references or outputs. The one third-party image is the historical bootstrap reference: it stays local and gitignored, and conditions requests only until an approved original exists.
- **Tests after each phase**, run and passing before the phase is marked done in `docs/plan.md`. Blockers, assumptions and decisions go in `docs/decisions/` (one file per decision).
- **Parallel agents** work on separate branches or worktrees, never on the same files at once. The default split (who builds, who reviews) is in `docs/plan.md`.

## Layout

| Path | Holds |
| --- | --- |
| `src/` | .NET projects `GameForge.Core` and `GameForge.Infrastructure` (solution `GameForge.slnx` at the root); `Api`, `Workers` and the React `Studio` come with the phase that needs them |
| `workers/image-processing/` | Python segmentation, alpha cleanup, normalization, atlas tools |
| `art-direction/<style>/` | style spec, palette, evaluation criteria, references, generation recipes |
| `workflows/` | workflow definitions per asset family, plus validation |
| `assets/` | `source/` (inputs, tracked), `generated/` and `exported/` (local cache, ignored; object storage is the store), `approved/` |
| `integrations/unity/` | Unity import package and test scene |
| `tests/` | one test project per source project (`GameForge.<Project>.Tests`), see `docs/test-strategy.md` |
