# verify_landscape_assets.py — 只读校验景观图集、脚点、透明边距、运行时帧布局与导出元数据。
# 学习与使用：先读 Landscape/README.md；Python + Pillow 运行，不改写素材。
"""Validate the runtime tree atlas contract and detect clipped/empty frames."""
import json
import hashlib
import configparser
import fnmatch
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[1] / 'Assets/Terrain/Landscape'
# Raw JSON is read with FileAccess and must be explicitly included in each
# resource export. Editor availability alone does not prove packaged availability.
presets = configparser.ConfigParser(interpolation=None)
presets.read(root.parents[2] / 'export_presets.cfg')
for section in presets.sections():
    if not section.startswith('preset.') or section.endswith('.options'):
        continue
    include = presets[section]['include_filter'].strip('"').split(',')
    exclude = presets[section]['exclude_filter'].strip('"').split(',')
    for name in ('trees.json', 'buildings.json'):
        resource = f'Assets/Terrain/Landscape/{name}'
        assert any(fnmatch.fnmatchcase(resource, pattern) for pattern in include), (section, resource, 'not included')
        assert not any(fnmatch.fnmatchcase(resource, pattern) for pattern in exclude), (section, resource, 'excluded')
print('LANDSCAPE_EXPORT_OK runtime metadata included by all export presets')
metadata = json.loads((root / 'trees.json').read_text())
assert metadata['schema'] == 1
frame, columns, rows = (metadata[key] for key in ['frame', 'columns', 'rows'])
assert (frame, columns, rows) == (256, 6, 3)
assert abs(metadata['projectionYRatio'] - 12/21) < .0001
assert abs(metadata['anchor'][0] - .5) < .001 and .70 < metadata['anchor'][1] < .73
atlas = Image.open(root / 'trees.png').convert('RGBA')
assert atlas.size == (frame*columns, frame*rows)
assert len(metadata['modules']) == 18
for index, module in enumerate(metadata['modules']):
    assert module == dict(index=index, kind=['pine', 'broadleaf', 'palm'][index//6],
                          variant=index%6//2, snow=bool(index%2)), module
    x, y = index%columns*frame, index//columns*frame
    alpha = atlas.crop((x, y, x+frame, y+frame)).getchannel('A')
    bounds = alpha.getbbox()
    assert bounds and min(bounds[:2]) >= 8 and max(bounds[2:]) <= frame-8, (index, bounds)
    # Snow can alter materials, never the geometry or the ground pivot.
    if index%2:
        assert bounds == prior_bounds, (index, bounds, prior_bounds)
    prior_bounds = bounds
assert (root/'Source/trees.blend').stat().st_size > 10000
settings = (root/'trees.png.import').read_text()
assert 'mipmaps/generate=true' in settings
assert 'process/fix_alpha_border=true' in settings
assert 'compress/mode=2' in settings and 'compress/high_quality=true' in settings
print('LANDSCAPE_ASSETS_OK 18 nonempty frames, margins, snow bounds, projection, pivot, import')

buildings = json.loads((root/'buildings.json').read_text())
assert buildings['schema'] == 2
assert (buildings['frame'], buildings['columns'], buildings['rows']) == (256, 8, 16)
assert buildings['cameraOrthoSize'] == 10 and buildings['cameraTargetHeight'] == 3
assert abs(buildings['logicalSize'] - buildings['cameraOrthoSize']*21*2**.5) < .001
expected_anchor_y = .5 + buildings['cameraTargetHeight']*(1-(12/21)**2)**.5/buildings['cameraOrthoSize']
assert abs(buildings['anchor'][0]-.5) < .001 and abs(buildings['anchor'][1]-expected_anchor_y) < .001
assert buildings['bodyHeights'] == [2.0,3.8,2.6,1.1,1.8,6.0,1.5,2.1]
assert buildings['variantHeightScale'] == 1.15
assert abs(buildings['projectionYRatio']-12/21) < .0001
atlas = Image.open(root/'buildings.png').convert('RGBA')
assert atlas.size == (2048, 4096) and len(buildings['modules']) == 128
for index, module in enumerate(buildings['modules']):
    assert module == dict(index=index, archetype=index//16, variant=index%16//8,
                          footprint=[[2,2],[2,3],[3,2],[3,3]][index%8//2], snow=bool(index%2)), module
    x, y = index%8*256, index//8*256
    bounds = atlas.crop((x,y,x+256,y+256)).getchannel('A').getbbox()
    assert bounds and min(bounds[:2]) >= 8 and max(bounds[2:]) <= 248, (index,bounds)
    if index%2:
        assert bounds == prior_bounds, (index,bounds,prior_bounds)
    prior_bounds = bounds
for archetype in range(8):
    for offset in range(8):
        indices = [archetype*16+offset, archetype*16+8+offset]
        silhouettes = [atlas.crop((index%8*256,index//8*256,index%8*256+256,index//8*256+256))
                           .getchannel('A').tobytes() for index in indices]
        assert silhouettes[0] != silhouettes[1], ('identical building silhouettes', archetype, offset)
assert (root/'Source/buildings.blend').stat().st_size > 10000
settings = (root/'buildings.png.import').read_text()
assert 'mipmaps/generate=true' in settings and 'process/fix_alpha_border=true' in settings
assert 'compress/mode=2' in settings and 'compress/high_quality=true' in settings
print('LANDSCAPE_BUILDINGS_OK 128 frames, two variants, footprints, climate pairs, margins, projection, import')

# The CPU occlusion mask must follow original alpha, never a lossy GPU derivative.
mask = json.loads((root/'buildings-mask.json').read_text())
assert mask['schema'] == 1 and mask['source'] == 'buildings.png'
assert (mask['width'], mask['height'], mask['threshold']) == (2048, 4096, .15)
assert mask['sourceSha256'] == hashlib.sha256((root/'buildings.png').read_bytes()).hexdigest()
assert mask['maskSha256'] == hashlib.sha256((root/'buildings-mask.res').read_bytes()).hexdigest()
alpha_histogram = atlas.getchannel('A').histogram()
assert mask['opaquePixels'] == sum(alpha_histogram[39:])
print('LANDSCAPE_MASK_OK original alpha provenance, dimensions, threshold, opaque population and resource hash')

waterfront = Image.open(root/'waterfront.png').convert('RGBA')
assert waterfront.size == (1024, 1024)
waterfront_mask = json.loads((root/'waterfront-mask.json').read_text())
assert waterfront_mask['source'] == 'waterfront.png'
assert waterfront_mask['sourceSha256'] == hashlib.sha256((root/'waterfront.png').read_bytes()).hexdigest()
assert waterfront_mask['maskSha256'] == hashlib.sha256((root/'waterfront-mask.res').read_bytes()).hexdigest()
alpha = waterfront.getchannel('A')
assert sum(alpha.histogram()[39:]) == waterfront_mask['opaquePixels']
for i in range(4):
    x, y = i%2*512, i//2*512
    bounds = alpha.crop((x,y,x+512,y+512)).getbbox()
    if i == 3:
        assert bounds is None
    else:
        assert bounds and min(bounds[:2]) >= 8 and max(bounds[2:]) <= 504, (i,bounds)
print('WATERFRONT_ASSETS_OK three silhouettes, empty padding, source alpha and mask')
