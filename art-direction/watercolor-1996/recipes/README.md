# Recipes

Each recipe inherits the style profile of `../style-profile.json` and adds its own constraints and post-processing workflow. A recipe file is versioned: a change of meaning is a new `version`, never an edit of a published one.

A recipe names sections of the original prompt in `../style.md` instead of copying them, so the prompt stays the one source of their text. `Opening` is the untitled first paragraph, the one before **Art direction**. The importer resolves the names to text and stores that text with the recipe version.

| Field | Holds |
| --- | --- |
| `styleProfile` | Key and version of the style profile it is written for |
| `assetCategory` | The only asset category it accepts |
| `candidateCount` | Candidates generated per request |
| `subjectDefaults` | Sections placed before the asset's own subject specification |
| `productionConstraints` | Sections for pose, perspective, framing, background |
| `finalRequest` | The section that closes the prompt |

Implemented: `character.concept` ([`character.concept.json`](character.concept.json)). Planned:

| Recipe | Output |
| --- | --- |
| `character.turnaround` | Front, side and back views |
| `character.expression` | Facial expressions |
| `character.parts` | Separated anatomical components |
| `monster.concept` | Original creature illustration |
| `monster.evolution` | Visually coherent evolutionary stages |
| `monster.combat` | Standardized combat poses |
| `environment.concept` | Biome art direction |
| `environment.tileset` | Modular terrain assets |
| `environment.prop` | Trees, rocks, buildings |
| `item.icon` | Inventory illustrations |
| `effect.combat` | Watercolor attack effects |
| `ui.decoration` | Hand-painted interface elements |
