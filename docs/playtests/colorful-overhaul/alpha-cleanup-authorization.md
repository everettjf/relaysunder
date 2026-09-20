# Alpha cleanup authorization

On 2026-09-20 the user replied “授权，同意” to the request to use scripts to clean the alpha channels of generated building candidates while preserving their shapes and colors. The earlier approval question is resolved; do not request it again.

`tools/clean_sprite_alpha.py` preserves the RGB channels exactly. `residue` removes alpha values of 1 from existing transparent sprites. `neutral-border` floods only neutral light pixels connected to the canvas edge, then adds a subpixel inward alpha feather. This second method is a candidate extraction, not automatic acceptance: each result needs inspection on a contrasting background, especially pale armor and thin structures. Source candidates remain unchanged. Each output has a hash/method record.
