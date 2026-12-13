# GameForge specification

Role for the implementing agent: senior software architect, game development engineer, AI pipeline engineer and technical artist.

## Objective

Maximize AI-assisted production while keeping strong artistic coherence, technical reliability, reproducibility and human creative control.

The long-term pipeline covers: human characters; original monsters and evolutionary families; character turnarounds; anatomical segmentation; rigging and animation; modular environments; terrain and vegetation; inventory items; combat effects; interface artwork; game-ready exports. It is built incrementally, one functional vertical slice at a time, never all at once.

The platform must support further projects, art directions, generation providers and game engines later.

## Art direction

Select a [profile and reference policy](agents/game-studio.md) per project. The following bootstrap and retro aesthetic apply only to the first style, `art-direction/watercolor-1996/`: `style.md` is the authority, and `references/` holds two kinds of conditioning image. The historical bootstrap reference is third-party, stays local and gitignored, and conditions requests only until an approved original exists; approved original anchors are the production references from then on. Preserve:

- traditional transparent watercolor washes;
- organic pigment distribution and granulation;
- irregular areas of untouched white paper;
- thin, slightly imperfect black ink outlines;
- simplified, expressive anatomy;
- restrained palettes;
- strong silhouettes;
- minimal internal detail;
- authentic handcrafted imperfections;
- nostalgic mid-1990s Japanese fantasy illustration aesthetics.

All IP is original: no existing franchise characters, recognizable franchise symbols or distinctive copyrighted designs.

Prompts keep three layers apart: permanent style instructions, subject-specific instructions, technical production constraints.

## Architectural principles

- Provider-independent AI integrations; replaceable models and processing tools.
- Versioned generation recipes and structured asset definitions.
- Immutable original artwork; non-destructive processing.
- Reproducible generation requests: inputs, configuration and outputs are preserved. External providers are not assumed to regenerate pixel-identical images.
- Explicit workflow dependencies; idempotent background jobs; bounded automatic retries.
- Automated technical validation; human approval before production export.
- Complete generation provenance.

## Core domain

`Project`, `StyleProfile`, `StyleProfileVersion`, `ReferenceImage`, `AssetDefinition`, `AssetVersion`, `AssetVariant`, `GenerationRecipe`, `GenerationJob`, `WorkflowExecution`, `ProcessingStep`, `EvaluationResult`, `Approval`, `ExportManifest`, `RigTemplate`, `AnimationDefinition`.

Every generated asset retains its source specification, reference images, resolved prompt, provider, model version when available, generation parameters, processing history, evaluation results and approval status.

## Generation pipeline

Configurable stages, each independently inspectable and retryable:

1. Validate the structured asset specification.
2. Resolve the style profile.
3. Select relevant approved reference images.
4. Compose the generation prompt.
5. Run the configured image generation provider.
6. Persist the unmodified generated image.
7. Technical validation.
8. Artistic consistency evaluation.
9. Corrective feedback when needed.
10. Regenerate within a configurable retry budget.
11. Present successful candidates for human approval.
12. Produce game-ready derivatives from approved artwork.
13. Export validated assets and metadata.

## Image processing

Non-destructive. Supports foreground segmentation (SAM 2), transparent background extraction, alpha cleanup, bounding-box detection, normalization, configurable sprite dimensions, anchor and pivot calculation, contact-shadow separation, texture export and sprite atlas generation.

Background removal never treats white pixels as transparent: untouched white regions inside a figure are an artistic feature and stay opaque where appropriate.

## Artistic evaluation

Configurable multimodal evaluation against approved references, on criteria specific to the selected style. Criteria and their uncalibrated weights live in `art-direction/<style>/evaluation.json`.

Output: structured scores, observations, confidence indicators and actionable corrective instructions. Evaluation is advisory; an AI score alone never approves an asset.

## Studio interface

Internal production tool, usability over decoration: projects, style profiles, reference images, asset specifications, generation recipes, generation queues, job progress and logs, asset version history, side-by-side comparison, evaluation results, approve / reject / regenerate, transparent sprite previews, export management.

## Animation strategy

The architecture supports three interchangeable approaches:

- **Skeletal 2D**: split the illustration into body parts, reconstruct hidden surfaces, animate reusable anatomical rig templates.
- **AI-generated sequences**: frames from consistent character references and controlled poses, with temporal consistency validation.
- **Hybrid / 3D-guided**: procedural rigs or a rigged 3D proxy render controlled poses; image-to-image turns them into watercolor frames or replacement frames. The proxy only provides anatomy, perspective and motion; the image model does the rendering.

Fully automated rigging is not assumed reliable. The approaches are compared experimentally on the original swordsman before one is chosen for production. Keeping watercolor texture and character identity across frames is an open risk.

## First milestone

One complete character asset workflow, end to end, before any advanced animation or large-scale generation:

1. Create a project.
2. Register the watercolor style profile.
3. Register the reference images: the local historical bootstrap reference, the generated candidates, and the approved original anchors once any exists.
4. Define an original character.
5. Generate three candidate illustrations through a real configured provider.
6. Persist generation metadata and original images.
7. Evaluate the candidates.
8. Approve one candidate in the studio.
9. Remove its background while keeping internal white highlights.
10. Normalize its dimensions and compute its pivot.
11. Export a transparent PNG and structured metadata.
12. Verify the exported asset imports into Unity.

## Implementation process

Start by inspecting the repository and every art direction resource. Produce, before code: an architecture document, a phased implementation plan, a domain model specification, a list of technical uncertainties, a test strategy. Then implement the first milestone incrementally, running the relevant tests after each phase and recording blockers, assumptions and decisions.

The objective is a working production pipeline, not a convincing prototype.

## Long-term vision

A request such as "an evolutionary family of three forest creatures based on a mushroom and a hermit crab; the final evolution resembles a walking miniature forest" yields coherent original designs, encyclopedia illustrations, transparent gameplay sprites, turnarounds, animation candidates, abilities and statistics, descriptions and Unity-ready packages. The human reviews, rejects and approves: AI handles production, the human keeps creative authority. Fewer, excellent assets over thousands of mediocre ones.
