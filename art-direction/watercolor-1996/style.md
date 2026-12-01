# Watercolor 1996: style specification

The authority for this style. `docs/spec.md` summarises it; this file wins when the two disagree.

## Original prompt

Kept verbatim: it is the source every derived section below is checked against. It was written for a single character, so it mixes permanent style instructions with variable asset instructions; [Style profile](#style-profile) separates them.

> Create an entirely original character for a fictional 1990s Japanese fantasy RPG, illustrated using traditional ink and watercolor on lightly textured white paper.
>
> **Art direction:** Capture the nostalgic charm of mid-1990s Japanese video game instruction manuals, combining expressive retro anime character design with authentic, handcrafted watercolor rendering.
>
> **Watercolor rendering:**
>
> - Transparent watercolor washes with visible paper grain and natural pigment granulation.
> - Uneven pigment distribution, organic pooling, subtle watercolor blooms and overlapping washes.
> - Large, irregular areas of untouched white paper forming prominent highlights across hair, skin, clothing and accessories.
> - Soft, organic transitions between concentrated pigment and nearly pure white.
> - Slightly muted yet vibrant colors with rich, concentrated shadows.
> - Highlights should appear naturally integrated into the watercolor rather than digitally painted on top.
>
> **Linework:**
>
> - Thin, confident, slightly imperfect black ink outlines.
> - Subtle variations in line weight.
> - A deliberate combination of angular and rounded contours.
> - Minimal internal detailing and occasional delicate cross-hatching.
> - Solid black areas for the deepest shadows.
>
> **Character design:**
>
> - Compact, stylized proportions, approximately four to six heads tall.
> - Expressive geometric eyes and simplified facial features.
> - Hair constructed from large, sculptural shapes.
> - Slightly exaggerated hands and chunky footwear.
> - Simple, distinctive clothing with large, uninterrupted color blocks.
> - Strong, instantly recognizable silhouette.
> - A confident, adventurous personality conveyed through posture and expression.
> - Original clothing, accessories and visual identity.
>
> **Color and lighting:** Use a restrained palette of two or three dominant colors, complemented by neutral tones. Favor vermilion, ochre, dusty teal, ocean blue, moss green and muted lavender. Create depth through pigment concentration rather than realistic lighting. Preserve broad, irregular white highlights that sometimes extend across entire surfaces.
>
> **Composition:** Full-body character illustration in a dynamic three-quarter pose, isolated against a clean, lightly textured white paper background. Use subtle perspective exaggeration and minimal ground shadows.
>
> **Final aesthetic:** The illustration should feel like a rediscovered, professionally scanned piece of traditional artwork from 1996. Nostalgic, expressive, charming, imperfect and unmistakably handmade. The watercolor must be an integral part of the illustration, not a texture applied over digital artwork.
>
> **Avoid:** Modern anime rendering, digital gradients, glossy surfaces, photorealism, cinematic lighting, vector-perfect outlines, excessive detailing, complex accessories, 3D rendering, artificial watercolor filters, symmetrical poses, existing franchise characters, recognizable franchise symbols and modern concept-art aesthetics.

It was used together with the historical reference image described in [`references/README.md`](references/README.md).

## Style profile

The permanent part of the prompt is identical for a protagonist, a monster, a tree or a sword. The variable part belongs to each asset.

| Permanent (style profile) | Variable (asset and recipe) |
| --- | --- |
| Art direction (1990s manual, handcrafted) | Asset category |
| Watercolor rendering | Subject: anatomy, proportions, features |
| Linework | Clothing, accessories, colors chosen from the palette |
| Color and lighting: restrained palette, depth from pigment, broad white highlights | Personality, posture, expression |
| Final aesthetic | Pose, perspective, framing, background |
| Avoid | Silhouette |

"Character design" and "Composition" in the original prompt are the variable part, written for one character concept: they become the defaults of the `character.concept` recipe, not of the style. So does the opening sentence ("Create an entirely original character…"), which becomes that recipe's final request.

[`style-profile.json`](style-profile.json) is the machine-readable form: it names the permanent sections and holds the SHA-256 of the prompt text above, so an edit of the prompt fails the tests until it gets a new profile version.

A generation prompt is assembled in this order:

1. Style profile: the permanent sections, verbatim.
2. Asset category.
3. Subject specification: anatomy, colors, personality, distinctive features.
4. Production constraints: perspective, pose, framing, background.
5. Reference images: the conditioning set of `references/` (see [Reference library](#reference-library)).
6. The final generation request.

## Non-negotiables

The traits that make this style itself. An asset missing one is rejected whatever its score.

- **Negative-space highlights.** White areas are interruptions in the pigment, not lighting. They are large, irregular, and may cross several anatomical surfaces.
- **Economy of detail.** Large uninterrupted shapes, minimal internal lines, simplified anatomy. Every detail serves the silhouette.
- **Pigment-driven shading.** Volume comes from watercolor density, not physically accurate light.
- **White paper is art.** Untouched paper inside a subject stays opaque. Background removal segments the silhouette; it never turns white pixels transparent.

## Open decision

The historical reference has soft pigment transitions. The first generated swordsman has more angular, fragmented highlights and heavier paper granulation. Both fit the prompt; which one is the game's identity is Xavier's call, to settle before mass production. Until then, recipes and evaluation follow the historical reference.

## Reference library

Conditioning on third-party artwork is a bootstrap, not the production state. The library grows in generations:

| Generation | Content |
| --- | --- |
| 0 | The original prompt and the historical reference |
| 1 | 10 approved original characters and creatures |
| 2 | 30 to 60 diverse, stylistically consistent original assets |
| 3 | A custom reference library, optionally a trained LoRA |

An asset generated from the references of generation N joins generation N + 1 once approved: `gen1-swordsman-01` was generated from generation 0 and is a candidate for generation 1, so files are named after the generation they join. The approved anchors of each generation stay fixed. Conditioning only on the latest generated assets drifts the style a little each round.

The conditioning set of a request:

- the approved original anchors of every generation, as soon as one exists;
- the historical bootstrap reference, until then;
- never a candidate: an unapproved image does not condition.

## Illustration and gameplay assets

A master illustration and its gameplay derivative are separate assets; the derivative records the master as its source.

| Master illustration | Gameplay derivative |
| --- | --- |
| Textured paper background | Transparent background, from silhouette segmentation |
| Dynamic artistic pose | Standardized gameplay pose |
| Ground shadow | Separate shadow layer |
| Complete illustration | Articulated body parts |
| Full-resolution artwork | Optimized sprite textures |
| Artistic perspective | Consistent gameplay perspective |
