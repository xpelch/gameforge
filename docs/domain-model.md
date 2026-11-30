# Domain model

The Phase 1 entities of `GameForge.Core`. Each id is a typed `Guid` (version 7). Invariants are enforced in constructors and factory methods; an expected rejection during prompt composition is a `PromptComposition` result, not an exception.

## Project

The game an asset library belongs to. `Name`, a unique `Slug`, `CreatedAt`. Owns style profiles and asset definitions.

## StyleProfile and StyleProfileVersion

A `StyleProfile` is a named art direction within a project (`Key` unique per project, e.g. `watercolor-1996`). Its content lives in immutable, sequentially numbered `StyleProfileVersion`s:

- `PublishVersion(number, content, createdAt)` accepts only the next number. A version is never replaced or edited.
- A version holds the **original prompt verbatim** and its `SourceSha256`; the prompt is the authority, the rest is derived from it.
- `Sections`: the permanent sections of the prompt (art direction, rendering, linework, color and lighting, final aesthetic, avoid), in prompt order, each a `StyleSection(Heading, Body)`.
- `Palette`: named `PaletteColor`s. `Hex` is optional and, for `watercolor-1996`, null on every color until it is sampled from approved generation 1 assets. A hex, when given, is `#rrggbb` lowercase.
- `IsInPalette(name)` matches color names case-insensitively.

## ReferenceImage

An image that can condition generation, attached to one style profile. `RelativePath` (unique per profile, relative to `references/`), `Sha256`, `Kind`, `LibraryGeneration`, `ApprovedOn`.

| Kind | Created by | Generation | Notes |
|---|---|---|---|
| `HistoricalBootstrap` | `HistoricalBootstrap(...)` | 0 | third-party (`IsThirdParty`); never in git |
| `Candidate` | `Candidate(...)` | 1 or more | original work, not yet a production reference |
| `ApprovedOriginal` | `Approve(date)` on a candidate | unchanged | only a candidate can be approved |

`ConditioningSet.Select(library)` returns the approved originals, ordered by generation then path, when any exists; otherwise the historical bootstrap references. Candidates never condition.

## AssetDefinition

What to produce: `Key` (unique per project), `Name`, `Category` (`Character`, `Monster`, `Environment`, `Item`, `Effect`, `Ui`), the style profile it is drawn in, and an `AssetSubject`:

- `Summary` (required), `Personality`, `DistinctiveFeatures` (optional);
- `DominantColors`: two or three distinct names, the prompt's "two or three dominant colors". Composition checks them against the palette.

## GenerationRecipe

How to turn an asset definition into a prompt for one category. Defined from a `RecipeDefinition` loaded from `recipes/<key>.json`; `(Key, Version)` is unique.

- `AssetCategory`, `StyleProfileKey` and `StyleProfileVersion`: what it builds and in which pinned style version.
- `CandidateCount`: how many candidates a run requests (at least 1).
- `SubjectDefaults` and `ProductionConstraints`: the prompt's per-asset sections, as `StyleSection`s.
- `FinalRequest`: the closing instruction.

`Compose(profile, asset, library)` returns either a `ResolvedPrompt` (text, conditioning reference ids, candidate count) or a `CompositionError`:

| Error | When |
|---|---|
| `CategoryMismatch` | the asset's category is not the recipe's |
| `StyleProfileMismatch` | the profile key, or the asset's profile, differs from the recipe's |
| `StyleProfileVersionMissing` | the pinned version does not exist |
| `ColorOutsidePalette` | a dominant color is not in that version's palette |
| `NoConditioningReferences` | the conditioning set is empty |

The prompt is assembled in a fixed order: style sections, asset category, subject defaults, the asset subject, production constraints, the reference count, the final request.

## First recipe: `character.concept`

Version 1, category `character`, style `watercolor-1996` version 1, three candidates. Subject default: the prompt's "Character design" section. Production constraint: its "Composition" section. Final request: the prompt's opening sentence. Source: `art-direction/watercolor-1996/recipes/character.concept.json`.
