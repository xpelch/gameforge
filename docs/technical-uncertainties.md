# Technical uncertainties, assumptions and blockers

Open items at the end of Phase 1. Each names who or what resolves it.

## Blockers for later phases

| Item | Blocks | Resolved by |
|---|---|---|
| No approved original reference exists. Every request conditions on the third-party historical reference only. | Production use of the library; palette sampling | Xavier approving a generated candidate (`kind: "approved"` with `approvedOn` in the manifest) |
| Palette hex values are null for all six colors. | Any numeric palette check, evaluation of palette consistency | Sampling from approved generation 1 assets, never chosen by hand |
| Soft versus angular highlights (`style.md`, Open decision). | Mass production, evaluation calibration | Xavier; until then recipes and evaluation follow the historical reference |
| No image provider is chosen. | Phase 2 | Phase 2 provider evaluation: multimodal conditioning support, candidate count per call, cost |

## Assumptions

- The recipe's final request is the prompt's opening sentence, since the prompt has no separate closing instruction.
- The historical reference stops conditioning as soon as one approved original exists; it is not mixed with approved originals.
- Dominant colors are matched by name against the palette. Hex values are not needed for that check.
- One reference library per style profile; references are not shared across profiles.
- The repository files are the source of truth for style, palette, references and recipes; the database is a projection, re-imported idempotently.

## Known inconsistencies

- `references/gen0-swordsman-01.webp` is named `gen0` but is a generation 1 candidate (generated *from* generation 0). The manifest records generation 1. Renaming it changes its path and is left for Xavier to decide, since external notes may link to it.

## Technical uncertainties

- **Provider conditioning.** Whether the chosen provider accepts several reference images per request, and how it weighs them, decides whether `ResolvedPrompt.ReferenceImageIds` is enough or needs per-reference weights.
- **Prompt length.** The composed prompt is long (all permanent sections). Some providers truncate; the limit is unknown until a provider is chosen.
- **Image storage.** Candidates are small `.webp` files committed to git for now. Volume in later phases may need object storage; the `RelativePath` field would then become a storage key.
- **Testcontainers on CI.** Persistence tests need Docker. CI is not configured yet; the runner must provide Docker or the persistence suite must be skipped explicitly there.
