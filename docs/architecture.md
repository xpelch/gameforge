# Architecture

State at the end of Phase 1. Later phases extend this document; decisions behind it are in [`decisions/`](decisions/).

## Shape

```
art-direction/<style>/          files: the human-authored source of truth
        │  ArtDirectionLoader   (validate, hash, parse)
        ▼
ArtDirectionPackage             in-memory, validated
        │  ArtDirectionImporter (idempotent upsert)
        ▼
PostgreSQL (EF Core)            projects, style profiles and versions,
                                references, assets, recipes
        │  GenerationRecipe.Compose
        ▼
ResolvedPrompt                  prompt text + conditioning reference ids
                                (no provider consumes it yet)
```

Two projects carry the code:

| Project | Holds | Depends on |
|---|---|---|
| `GameForge.Core` | Domain types and rules: `Project`, `StyleProfile`, `StyleProfileVersion`, `ReferenceImage`, `ConditioningSet`, `AssetDefinition`, `GenerationRecipe`, prompt composition | nothing beyond the BCL |
| `GameForge.Infrastructure` | Art-direction loading and import, `GameForgeDbContext`, EF configurations, migrations | Core, EF Core, Npgsql |

`src/GameForge.Api`, `src/GameForge.Workers` and `src/GameForge.Studio` stay empty folders until a phase needs a host ([ADR 0002](decisions/0002-no-host-yet.md)).

## Source of truth

`art-direction/<style>/style.md` holds the original prompt verbatim; it is authoritative. `style-profile.json` points at it and records its SHA-256. The loader re-hashes the prompt on every load: a prompt edited without a new profile version fails validation, and the importer refuses to overwrite a stored version whose prompt differs. A style change is therefore always a new `StyleProfileVersion`, never an edit.

Palette, references and recipes live beside it as JSON (`palette.json`, `references/manifest.json`, `recipes/*.json`). The database is a projection of these files plus, in later phases, the generation history the files cannot hold.

## References

| Kind | Where | In git | Conditions |
|---|---|---|---|
| Historical bootstrap | `references/historical/` | no: gitignored, hash only in the manifest | generation 0, and any later generation while no approved original exists |
| Candidate | `references/` | yes | nothing |
| Approved original | `references/` | yes | every generation once one exists |

`ConditioningSet.Select` encodes the switch: approved originals when any exists, otherwise the historical bootstrap. A fresh clone has no historical file; the loader marks it `IsPresentLocally = false` and stays valid, so the repository builds and tests without third-party artwork.

## Persistence

PostgreSQL 17 through EF Core 10 and Npgsql. Tables are snake_case. Value objects (`Slug`, `Sha256Hash`, typed ids) map through converters; ordered sections and the palette are `jsonb` ([ADR 0004](decisions/0004-jsonb-for-sections-and-palette.md)). Unique indexes enforce the domain keys: project slug, profile key per project, version number per profile, reference path per profile, asset key per project, recipe key and version.

The importer uses the `DbContext` directly; there is no repository layer ([ADR 0003](decisions/0003-dbcontext-without-repositories.md)).

## Local infrastructure

`docker-compose.yml` runs one `postgres:17-alpine` with a healthcheck and a named volume; credentials come from `.env` (template: `.env.example`). Migrations are applied with the local tool: `dotnet tool restore`, then `dotnet ef database update --project src/GameForge.Infrastructure`, with `GAMEFORGE_CONNECTION_STRING` set.

## Out of scope for Phase 1

Image providers, the job queue, workers, the API, the studio UI, evaluation runs, animation and export. `ResolvedPrompt` is the seam the first provider will consume.
