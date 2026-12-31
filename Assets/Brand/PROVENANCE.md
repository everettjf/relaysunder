# Project icon history

## Orbiraze orbit icon, 2026-09-23

`relaysunder-orbit-v1.png` is the unchanged built-in image_gen output `exec-e059d2d3-be53-42b6-bba5-4fec005458b2.png`, originally filed under the Orbiraze candidate name. The previous `drone-twilight-v1.png` icon was used as the edit target; an intermediate generation accidentally baked checkerboard into an RGB image, so a targeted second built-in edit replaced that outer area with full-bleed indigo space. Both original prompts remain in `orbiraze-orbit-v1.prompt.txt`. The final image is 1254 × 1254 RGB. It is an app-icon source, not a finished platform-specific ICNS/ICO package or Steam art export.

`relaysunder-macos-v1.png` is the unchanged deterministic macOS icon-grid export of that generated artwork, renamed with the project. The existing `tools/prepare_app_icon.py` applies the measured 816 px rounded face and transparent 1024 px canvas required by the project's Dock-icon check; it does not create new illustration. This derivative is the project and macOS export icon, while the full-bleed source remains available for other formats.

`drone-sunset-v1.png` is the unmodified built-in image_gen output selected by the user on 2026-09-12. Original file: `exec-9a66fd37-1a3b-4e5d-a2a6-e0372368082d.png`. It was generated in this project conversation by editing the preceding pale-blue twin-rotor drone icon. The user requested an orange/red background, clouds and an anti-aircraft atmosphere. The drone was retained while the background gained orange clouds, distant anti-aircraft guns, tracers and flak. No external game artwork was used as an input to this icon chain. This record documents origin, not exclusive rights or legal clearance.

The full final edit prompt is retained in `drone-sunset-v1.prompt.txt`. The old `Assets/icon.svg` remains as historical source; the project now selects this PNG.

## Transparent-corner derivative

`drone-sunset-v2.png` is a deterministic local derivative of v1. The user explicitly authorized local exterior-black-pixel removal in this conversation. `tools/prepare_icon_alpha.py` flood-fills only edge-connected near-black neutral pixels (maximum RGB <=24, channel spread <=12), setting their alpha to zero. All RGB values are unchanged; interior pixels remain opaque. 130,560 exterior pixels were removed from the 1254-square image. The original remains retained. Light/dark composites and 16/32/64/128 pixel previews were inspected. Two built-in transparency attempts yielded opaque checkerboard artwork and were rejected; they are not source inputs to v2.

## macOS icon-grid derivative

`drone-sunset-v3.png` was the original icon-grid derivative. v2 had no margin: its alpha bounding box was (7,2)-(1246,1244) of a 1254-square, so in the Dock it drew visibly larger than system icons beside it, and its corner radius was whatever the painted artwork's dark corners happened to leave behind.

macOS does not mask app icons, so the artwork has to *be* the rounded shape, inset on the grid, with the shadow baked in. `tools/prepare_app_icon.py` composes that from v2: it scales the artwork to the measured face size, masks it to a superellipse and bakes a shadow. Nothing is redrawn.

The geometry is measured from an installed system icon rather than assumed, and the measurement is re-runnable with `--measure /System/Applications/Notes.app/Contents/Resources/AppIcon.icns`: on that icon's 256px representation the opaque face is 0.7969 of the canvas inset 0.1016, the silhouette is a superellipse with exponent 5.2 (IoU 0.9954 against the measured mask), and the baked shadow fits a Gaussian of radius 4.5px offset 2px down at 26% opacity (RMSE 0.93 of 255). Scaled to 1024 that is an 816px face at inset 104 with radius 18, offset 8, opacity 0.26 - the constants in the script. This is platform geometry, not artwork from another product.

The script asserts the result: the face lands on the measured grid, its ratio matches, and **every pixel on all four canvas borders is transparent**, which is the specific defect being fixed. v1 and v2 remain retained and unshipped.

## Colorful twilight icon (2026-09-20)

At the 2026-09-20 checkpoint the active icon was `drone-twilight-v1.png`; v1–v3 sunset variants remain historical. The built-in image generation edit uses red/gold drone armor and blue/violet clouds; exact prompt retained in `drone-twilight-v1.prompt.txt`. Edge-connected checkerboard pixels were removed with the alpha-only cleaner during the authorized cleanup pass; RGB is unchanged. `docs/playtests/colorful-overhaul/brand-alpha.json` records hashes and parameters. The generated inset face already passes the existing macOS grid and fully transparent border checks, so it was not composed onto a second inset canvas. Dark-background and 16/32/64/128 previews were reviewed; packed ICNS verification follows export.
