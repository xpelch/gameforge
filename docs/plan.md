# Implementation plan

Current phase: **Phase 2 · Image generation**. A phase is done when its boxes are checked and its tests pass.

## Phase 1 · Foundation

- [x] Create repository and shared agent instructions
- [x] Import the original prompt into `art-direction/watercolor-1996/`, keep the historical bootstrap reference local (gitignored) and track the first generated candidate
- [x] Architecture document, domain model specification, technical uncertainties, test strategy (`docs/`), decisions in `docs/decisions/`
- [x] Machine-readable style profile (`style-profile.json`, hash of the original prompt), reference manifest, first recipe `character.concept`
- [x] .NET solution, domain (`Project`, `StyleProfile`, `StyleProfileVersion`, `ReferenceImage`, `AssetDefinition`, `GenerationRecipe`), PostgreSQL persistence with EF Core, Docker Compose
- [x] Domain and persistence tests passing (`dotnet test GameForge.slnx`)

Phase 1 is done. Open blockers carried into Phase 2 (no approved original, palette hex values, the highlight decision, the provider choice) are in [`technical-uncertainties.md`](technical-uncertainties.md).

## Phase 2 · Image generation

- [ ] Connect one real image generation provider
- [ ] Implement reference-conditioned generation
- [ ] Persist prompts, parameters and generated images

## Phase 3 · Asset processing

- [ ] Implement foreground segmentation
- [ ] Preserve internal watercolor highlights
- [ ] Normalize sprites and calculate pivots

## Phase 4 · Production studio

- [ ] Implement generation queue
- [ ] Build candidate comparison and approval
- [ ] Implement version history and regeneration

## Phase 5 · Game integration

- [ ] Export transparent sprites and metadata
- [ ] Import assets into Unity
- [ ] Validate visual quality in a playable scene

## Phase 6 · Advanced automation

- [ ] Evaluate character turnaround consistency
- [ ] Experiment with reusable skeletal rigs
- [ ] Evaluate AI-generated animation (skeletal vs AI sequences vs 3D-guided, on the swordsman)
- [ ] Generate modular environment packs
- [ ] Implement evolutionary family generation

## Agent split

A workflow preference, not a limit of either agent. Parallel work runs on separate branches or worktrees.

| Task | Primary | Secondary |
| --- | --- | --- |
| Architecture | Claude | Codex reviews |
| Implementation | Codex | Claude reviews |
| Image processing experiments | Codex | Claude reviews |
| Artistic prompt refinement | Claude | Codex integrates |
| Tests | Codex | Claude audits |
| Architectural refactoring | Claude | Codex validates |
| Bug fixing | Codex | Claude investigates |
