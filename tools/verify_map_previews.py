# verify_map_previews.py — 核对地图预览与生成时源码摘要。
# 学习与使用：先读 digest 和记录分支；通常只读，记录模式仅在重新生成预览后使用。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Verify that cached map screenshots match the authored renderer and map data.

Run with --record immediately after ./run -- --generate-map-previews when visual sources change.
The normal mode is a release gate; it never rewrites the evidence.
"""
import argparse
import hashlib
import json
import re
from pathlib import Path

root = Path(__file__).resolve().parents[1]
preview_dir = root / "Assets/Previews"
manifest_path = preview_dir / "MANIFEST.json"
sources = [
    "Scripts/Presentation/Battle/World/DestructionFeedbackView.cs", "Scripts/Presentation/Shared/DestructionDrawing.cs",
    "Scripts/Presentation/Rendering/EffectGround.cs", "Scripts/Presentation/Battle/World/MissileDefenseView.cs",
    "Scripts/Presentation/Rendering/SiegeProjectileDrawing.cs", "Scripts/Presentation/Rendering/CruiseMissileDrawing.cs",
    "Scripts/Presentation/Battle/World/SiegeView.cs", "Scripts/Presentation/Battle/Powers/WarheadUI.cs",
    "Scripts/Presentation/Rendering/MovementFeedbackCache.cs", "Scripts/Presentation/Battle/World/MovementFeedbackView.cs",
    "Scripts/Presentation/Rendering/ConstructionDrawing.cs", "Scripts/Presentation/Rendering/BattleRenderAdapter.cs",
    "Scripts/Presentation/Battle/Commands/BuildingPicking.cs",
    "Scripts/Presentation/Rendering/HealthOverlays.cs",
    "Scripts/Main.cs", "Scripts/Presentation/Rendering/TerrainGeometryCache.cs",
    "Scripts/Presentation/Rendering/CityDistrictLayout.cs", "Scripts/Presentation/Rendering/CoastPresentation.cs",
    "Scripts/Presentation/Battle/World/NavalMovementView.cs", "Scripts/Presentation/Battle/World/BridgeView.cs",
    "Scripts/Core/Maps.cs", "Scripts/Core/WorldAtlas.cs", "Scripts/Core/Maps/HandmadeMaps.cs", "Scripts/Core/Maps/MapCanvas.cs", "Scripts/Core/OfficePlot.cs", "Scripts/Presentation/Rendering/LandscapeRenderer.cs", "Scripts/Presentation/Rendering/BattleTerrain.cs", "Scripts/Presentation/Rendering/EnvironmentArt.cs",
    "Scripts/Presentation/Shared/TerrainPalette.cs", "Scripts/Presentation/Lobby/MapScenicPreviews.cs",
    "Scripts/Presentation/Rendering/FactionArt.cs", "Scripts/Presentation/Battle/Economy/EconomyUI.cs",
    "Scripts/Presentation/Rendering/FactionAircraftAtlas.cs",
    "Scripts/Presentation/Rendering/FactionHarvesterAtlas.cs", "Scripts/Presentation/Rendering/FactionRepairAtlas.cs",
    "Scripts/Presentation/Rendering/FactionArtilleryAtlas.cs", "Scripts/Presentation/Rendering/DefenseTurretDrawing.cs",
    "Scripts/Presentation/Shared/EffectArt.cs", "Scripts/Presentation/Shared/OrderedQuadBatch.cs",
    "Scripts/Presentation/Battle/World/AirWarfareView.cs", "Scripts/Presentation/Rendering/BattleRenderer.cs",
    "Scripts/Diagnostics/Audits/MapPreviewCapture.cs",
    "Scripts/Presentation/Camera/BattleCameraTransform.cs",
]
sources = [path for path in sources if (root / path).exists()]
sources += [path.relative_to(root).as_posix() for path in (root / "Assets").rglob("*.png")
            if preview_dir not in path.parents]
sources += [path.relative_to(root).as_posix() for path in (root / "Assets/Terrain/Landscape").glob("*.json")]
# Compression changes visible pixels even when source PNGs are unchanged; masks
# affect scenery occlusion. Neither change may silently reuse old preview evidence.
sources += [path.relative_to(root).as_posix() for path in (root / "Assets/Terrain/Landscape").glob("*.png.import")]
sources += ["Assets/Terrain/Landscape/buildings-mask.res", "Assets/Terrain/Landscape/waterfront-mask.res"]
sources += ["Scripts/Presentation/Rendering/FactionTankAtlas.cs", "Scripts/Presentation/Rendering/WeaponFeedback.cs", "Scripts/Presentation/Rendering/ImpactMaterials.cs", "Scripts/Presentation/Rendering/DirectionalAtlas.cs"]
sources += [path.relative_to(root).as_posix() for path in (root / "Assets/Factions").glob("*/*/atlas-v1.json")]
sources += [path.relative_to(root).as_posix() for path in (root / "Assets/Factions").glob("*/*/sprite-v1.json")]
sources.sort()
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--record", action="store_true")
args = parser.parse_args()

def digest(path):
    return hashlib.sha256((root / path).read_bytes()).hexdigest()

# The atlas is the procedural briefs plus the hand-authored ones appended after them.
atlas = (root / "Scripts/Core/WorldAtlas.cs").read_text() + (root / "Scripts/Core/Maps/HandmadeMaps.cs").read_text()
map_count = int(re.search(r"FirstIndex=(\d+)", atlas).group(1)) + len(re.findall(r'new\("[^"\n]+","[^"\n]+",[2-6],TerrainStyle', atlas))
images = sorted(preview_dir.glob("map-??-*.png"))
expected = {preview_dir / f"map-{index:02d}-{view}.png"
            for index in range(map_count) for view in ("spawn", "center", "landmark")}
if set(images) != expected:
    raise SystemExit(f"MAP_PREVIEWS_STALE: expected {map_count} maps with three views each")
for path in images:
    data = path.read_bytes()
    if data[:16] != b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR" or int.from_bytes(data[16:20], "big") != 800 or int.from_bytes(data[20:24], "big") != 450:
        raise SystemExit(f"MAP_PREVIEWS_STALE: wrong PNG size {path.name}")
    import_settings = path.with_suffix(path.suffix + ".import")
    if import_settings.exists():
        match = re.search(r'path="res://(\.godot/imported/[^\"]+)\.ctex"', import_settings.read_text())
        if match:
            import_digest = root / (match.group(1) + ".md5")
            if import_digest.exists():
                imported = re.search(r'source_md5="([0-9a-f]+)"', import_digest.read_text())
                if imported and imported.group(1) != hashlib.md5(data).hexdigest():
                    raise SystemExit(f"MAP_PREVIEWS_IMPORT_STALE: {path.name}; reimport with Godot before launch/export")

current = {
    "schema": 1,
    "generator": "./run -- --generate-map-previews",
    "sources": {path: digest(path) for path in sources if (root / path).exists()},
    "images": {path.name: digest(path.relative_to(root)) for path in images},
}
if args.record:
    manifest_path.write_text(json.dumps(current, indent=2, ensure_ascii=False) + "\n")
elif not manifest_path.exists() or json.loads(manifest_path.read_text()) != current:
    raise SystemExit("MAP_PREVIEWS_STALE: regenerate and record screenshots after visual or map changes")
print(f"MAP_PREVIEWS_OK: {len(images)} 800x450 battle captures match the authored visual sources")
