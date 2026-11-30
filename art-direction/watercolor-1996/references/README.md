# References

Three kinds of image, told apart by origin and approval. [`manifest.json`](manifest.json) is the machine-readable list (kind, library generation, SHA-256); this file describes each image. Which kind conditions a request is set in "Reference library" of [`../style.md`](../style.md).

| Kind | Origin | In git | Conditions |
| --- | --- | --- | --- |
| Historical bootstrap | Third-party | No: `historical/`, gitignored | Every request until an approved original exists, then never |
| Candidate | Original, generated | Yes | Never |
| Approved original | Original, approved by Xavier | Yes | Every request once it exists: the production references |

## Historical bootstrap

Third-party artwork that set the target style. It stays on Xavier's machine in `historical/`, which git ignores: the repository holds original IP only, plus the image's hash in the manifest. A fresh clone has no copy; the manifest marks it local-only.

- `historical/gen0-historical-01.webp`: a 1990s instruction-manual group illustration in ink and watercolor. Two trainers and four creatures on white paper. Note the soft pigment transitions and the broad, unpainted highlights across hair, shells and clothing. The screenshot has a phone UI overlay (page counter, like and share icons) on its right edge, which is not part of the art.

## Candidates

- `gen0-swordsman-01.webp`: the first original character, generated from generation 0 (the prompt and the historical reference). A young swordsman with spiky slate hair, a vermilion bandana, a cream capelet with a vermilion zigzag, olive shorts, brown gloves and boots, and a sword on his back with a red tassel. Standing three-quarter pose with a minimal ground shadow. Compared to the historical reference, it has angular, fragmented highlights and heavy paper granulation: the "Open decision" of `../style.md`. Not approved.

## Approved originals

None yet. Approving one changes its manifest entry to `approved` with the date, and adds a line here: file, asset, generation, date of approval.
