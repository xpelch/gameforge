# Living Illustrated Fantasy

The blockquote is the source of the versioned illustration prompt. The profile selects the permanent sections. A recipe adds its subject defaults, framing and final request. A new prompt needs a new profile version.

## Original prompt

> Create one original, full-body fantasy character illustration for the subject described above.
>
> **Art direction:** Paint a place someone could inhabit, where the familiar has one improbable twist. Combine the wit of illustrated folk tales, the generosity of hand-built fantasy forms and the quiet curiosity of a landscape glimpsed through a gate. Invent a coherent local culture from the subject's work, surroundings and habits. Let those observations, rather than a particular era or regional genre, determine the design.
>
> **Shape language:** Make the silhouette recognizable at thumbnail size. Set one bold curve against a smaller angular countershape. Use generous proportions, deliberate asymmetry and a rhythm of large, medium and small shapes. Concentrate detail where it reveals a story; leave neighboring areas quiet.
>
> **Watercolor:** Lay transparent washes over warm, lightly textured paper. Let pigments overlap, granulate and gather at selected edges. Leave broad irregular islands of unpainted paper within the subject. These are opaque paper, not reflections or holes. Build volume with pigment density and let some edges disappear into a light wash.
>
> **Linework:** Draw fine to medium warm sepia ink with changing pressure. Reinforce contact, overlap and expression. Let the brush describe the rest. Vary marks with the grain of wood, the weight of cloth and the bend of leaves.
>
> **Color and light:** Use the subject's two or three dominant colors plus quiet neutrals. Balance warm lights with cool, colored shadows. Preserve local color and a clear hierarchy of values. Keep highlights integrated into the washes.
>
> **Character design:** Show personality in the stance, brows, nose, hands and distribution of weight. Choose a distinct build and practical clothing shaped by the person's occupation. Let one repaired, improvised or oddly cherished object tell us something about them.
>
> **Composition:** One figure on clean warm paper, three-quarter view, uncropped with room around the silhouette. Keep the face and the storytelling object readable. Use only a small grounding shadow. No scenery, labels, lettering or watermark.
>
> **Avoid:** Existing characters, recognizable emblems or borrowed designs, uniform heavy outlines, glossy plastic, photographic lighting, digital watercolor overlays and noise covering every surface.

## First proof

Use [profile v1](style-profile.json) and [the character recipe](recipes/living-illustrated-fantasy.character.concept.json). Recipe keys are global across styles; the prefix keeps both profiles importable together. The opening sentence goes **last**. Keep the following example out of the permanent prompt:

| Subject | Personality and feature | Dominant colors |
| --- | --- | --- |
| An orchard courier collecting the village's undelivered letters | In a hurry but too polite to interrupt; holds a patched pear-shaped mailbag away from the rain | terracotta red, sage green, warm cream |

For an exploratory study, compare three distinct poses under the same framing and [palette](palette.json). At thumbnail size, can a viewer identify the occupation, gesture and bag? At full size, inspect pigment edges, reserved paper and material-specific marks. Reject a borrowed identity, missing silhouette or painted-over highlights regardless of the [advisory score](evaluation.json). Record a specific revision, not just a number.

The package can be validated before an anchor exists. [Reference policy](references/README.md) governs when a conditioned request is possible.
