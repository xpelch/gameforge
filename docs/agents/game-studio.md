# Game studio

GameForge produces portable illustrations. The consuming project owns its world, cameras, runtime and release checks. Match the project brief to an explicit profile key and version. If a new brief does not select one, ask; never infer it from a filename, use the last image or blend profiles.

| When working on | Read | Verify with |
| --- | --- | --- |
| Original manual-style watercolor | [Watercolor 1996](../../art-direction/watercolor-1996/style.md) | [That profile's bootstrap and approval rules](../../art-direction/watercolor-1996/references/README.md) |
| Living Illustrated Fantasy | [Source prompt and recipe](../../art-direction/living-illustrated-fantasy/style.md) | [That profile's original-only reference policy](../../art-direction/living-illustrated-fantasy/references/README.md) |
| Loading or composing either | [Version and composition rules](../domain-model.md) | [Real packages and import checks](../test-strategy.md) |

Load and validate the selected package without an image provider or conditioning anchor. Resolve `style-profile.json` and the pinned recipe, then validate the subject colors. Conditioned composition requires an eligible reference from this profile. Generation also requires a configured provider. Stop at the missing prerequisite rather than substituting a different profile or provider.

Preserve original inputs, rights and resolved versions. Review against that profile's `evaluation.json`; a score cannot authorize an image, export or new version.
