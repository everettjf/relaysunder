# Signal Front project assets

The accompanying ASSET_INVENTORY.json identifies the source images and icon used by the project, with SHA256 hashes and repository paths to retained provenance records. Godot imports/encodes textures for the application, so source-image hashes do not describe compiled texture bytes in the PCK.

The nine raster textures have project records describing built-in image generation. Command hub, Photon array and terrain records retain descriptive generation notes; the other building records include adjacent prompt files with varying amounts of generation/edit history. The main-menu coastal battlefield retains its full generation prompt and actual source dimensions in Assets/Menu/PROVENANCE.md. These records do not claim independently verified exclusivity or a legal clearance of generated output.

The project icon is a small SVG stored in Assets/icon.svg. Its repository source is available; a separate creation log is not retained. Remaining mobile-unit/defense drawings and effects are procedural C# drawing code. Sound cues are synthesized by SoundSynthesis in Scripts/AudioFeedback.cs. The original four-chord ambient score and combat layer are synthesized by Scripts/MusicSynthesis.cs; no external audio recordings or sampled music are loaded. The game uses Godot's fallback font rather than a separately supplied font file.

Placeholder rule: any file under `Assets/` whose inventory record carries `"origin": "third-party-placeholder"` is development-only. The packager runs the inventory check with `--release` and refuses to build while one exists, and a packaged archive records the count in `BUILD.json` for the archive verifier. See `PLACEHOLDER_ASSETS.md`. Currently registered: none.

Godot license and bundled dependency notices accompany this file. The package also carries the LICENSE and THIRD-PARTY-NOTICES files from each bundled .NET runtime. No license to third-party Red Alert artwork, branding or audio is asserted by this inventory. Full project rights review and platform submission disclosures remain release work.
