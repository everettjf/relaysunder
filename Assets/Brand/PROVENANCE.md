# Signal Front icon

`drone-sunset-v1.png` is the unmodified built-in image_gen output selected by the user on 2026-09-12. Original file: `exec-9a66fd37-1a3b-4e5d-a2a6-e0372368082d.png`. It was generated in this project conversation by editing the preceding pale-blue twin-rotor drone icon. The user requested an orange/red background, clouds and an anti-aircraft atmosphere. The drone was retained while the background gained orange clouds, distant anti-aircraft guns, tracers and flak. No external game artwork was used as an input to this icon chain. This record documents origin, not exclusive rights or legal clearance.

The full final edit prompt is retained in `drone-sunset-v1.prompt.txt`. The old `Assets/icon.svg` remains as historical source; the project now selects this PNG.

## Transparent-corner derivative

`drone-sunset-v2.png` is a deterministic local derivative of v1. The user explicitly authorized local exterior-black-pixel removal in this conversation. `tools/prepare_icon_alpha.py` flood-fills only edge-connected near-black neutral pixels (maximum RGB <=24, channel spread <=12), setting their alpha to zero. All RGB values are unchanged; interior pixels remain opaque. 130,560 exterior pixels were removed from the 1254-square image. The original remains retained. Light/dark composites and 16/32/64/128 pixel previews were inspected. Two built-in transparency attempts yielded opaque checkerboard artwork and were rejected; they are not source inputs to v2.
