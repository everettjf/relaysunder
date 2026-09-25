# Placeholder assets

This project currently ships **zero** third-party placeholder assets. Generated artwork, procedural
C# drawing, synthesized audio and hand-authored maps are the only art sources; `ASSET_INVENTORY.json`
lists every file under `Assets/` with its hash and retained provenance.

## Why this file exists

While a system is being built it can be useful to look at artwork from another game — for example a
sprite exported from Tiberian Sun or Red Alert 2 data, the engine generation this project's look is
modelled on. The repository is private, so such a file can be evaluated locally. It must never reach a
distributed build: a freeware release permits distributing that game, not reusing its artwork inside
another product, and a shipped placeholder would be an unlicensed copy of someone else's work.

## The rule

Placeholder artwork is allowed in the working tree only when it is declared, and the release path
refuses to package while any declared placeholder exists.

1. Add the file under `Assets/`, then register it in `ASSET_INVENTORY.json` like any other asset —
   the inventory check requires a byte count, a SHA256 and a retained evidence path for every file — and
   add `"origin": "third-party-placeholder"` to its record. Also name the source game or project in the
   record's evidence so the origin is unambiguous.
2. Keep working. `python3 tools/verify_asset_inventory.py` reports the placeholder count and still
   passes.
3. Before packaging, `python3 tools/package_macos.py` runs the same check with `--release`, which fails
   with `PLACEHOLDER_ASSETS_PRESENT` while any placeholder is registered. Replace each file with
   original art, delete its record from the inventory, and re-run the check.
4. A packaged archive records `placeholder_assets` in `BUILD.json`, and `tools/verify_macos_archive.py`
   rejects any archive whose value is not zero.

## Preferred alternative

For pure evaluation, keep the reference art outside the repository entirely — for example in a
git-ignored `.build-cache/placeholder-art/` directory — and compare screenshots instead of importing
files. Nothing to remove later, and no history to rewrite if the repository is ever published. A
`--dev-art` override that loads such a directory at runtime is possible; ask if you want it.
