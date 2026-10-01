# render_ambient_effects.py — 使用 Blender 生成建筑环境动画用的无缝循环图集：受损建筑的火焰与烟囱蒸汽。
# 学习与使用：先读 tongue、pose 与 render_loop；在 Blender 后台执行，会写入两张循环图集、帧元数据与可编辑源场景。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Original seamless ambient loops for structures.

Run: /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/render_ambient_effects.py
Writes Assets/Effects/flame-v1.png, steam-v1.png (4 x 3 frames each), their .json metadata and
Source/ambient-source-v1.blend.

Each loop is a handful of noise-displaced blobs that rise on staggered phases. A blob's height, size, colour and
opacity are functions of its phase alone, and the phase wraps, so frame 12 equals frame 0 and the loop has no seam.
Both are volumes with noise density that fades to nothing at each blob's rim. Flames glow yellow at the root and\ndeep orange at the tips; steam is a pale grey that swells and thins.
The camera matches the game's dimetric projection.
"""
import bpy, math, json
import numpy as np
from pathlib import Path
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

root = Path(__file__).resolve().parents[1]
out = root / 'Assets/Effects'
(out / 'Source').mkdir(parents=True, exist_ok=True)
(out / 'Source' / '.gdignore').touch()
FRAMES, COLUMNS, SIZE = 12, 4, 96

bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'; scene.cycles.samples = 32; scene.cycles.use_denoising = True
scene.cycles.transparent_max_bounces = 64; scene.cycles.volume_bounces = 2; scene.cycles.volume_step_rate = .5
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = SIZE; scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'; scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'Standard'; scene.world.color = (.3, .3, .32)
light = bpy.data.lights.new('Key', 'AREA'); light.energy = 500; light.size = 5
key = bpy.data.objects.new('Key', light); scene.collection.objects.link(key); key.location = (-3, -4, 7)
key.rotation_euler = (-key.location).to_track_quat('-Z', 'Y').to_euler()
cam_data = bpy.data.cameras.new('Dimetric'); cam_data.type = 'ORTHO'; cam_data.ortho_scale = 2.4
cam = bpy.data.objects.new('Camera', cam_data); scene.collection.objects.link(cam)
aim = Vector((0, 0, .75))
cam.location = Vector((8, 8, math.sqrt(128) * math.tan(math.asin(.57)))) + aim
cam.rotation_euler = (aim - cam.location).to_track_quat('-Z', 'Y').to_euler(); scene.camera = cam

def material(name, emissive):
    # A volume, not a surface, so the blobs read as soft fire and vapour. Object colour drives each blob: RGB is
    # the tint and alpha the density (and, for flames, the glow).
    m = bpy.data.materials.new(name); m.use_nodes = True
    nodes = m.node_tree.nodes; links = m.node_tree.links
    for node in list(nodes): nodes.remove(node)
    info = nodes.new('ShaderNodeObjectInfo'); output = nodes.new('ShaderNodeOutputMaterial')
    coords = nodes.new('ShaderNodeTexCoord')
    noise = nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 3.2; noise.inputs['Detail'].default_value = 6
    links.new(coords.outputs['Object'], noise.inputs['Vector'])
    # Density falls to zero toward the blob's rim so there is no visible sphere edge.
    radial = nodes.new('ShaderNodeVectorMath'); radial.operation = 'LENGTH'
    links.new(coords.outputs['Object'], radial.inputs[0])
    rim = nodes.new('ShaderNodeMapRange'); rim.inputs['From Min'].default_value = .45; rim.inputs['From Max'].default_value = .08
    links.new(radial.outputs['Value'], rim.inputs['Value'])
    shaped = nodes.new('ShaderNodeMath'); shaped.operation = 'MULTIPLY'
    links.new(noise.outputs['Fac'], shaped.inputs[0]); links.new(rim.outputs['Result'], shaped.inputs[1])
    density = nodes.new('ShaderNodeMath'); density.operation = 'MULTIPLY'
    links.new(shaped.outputs['Value'], density.inputs[0]); links.new(info.outputs['Alpha'], density.inputs[1])
    gain = nodes.new('ShaderNodeMath'); gain.operation = 'MULTIPLY'; gain.inputs[1].default_value = 9 if emissive else 16
    links.new(density.outputs['Value'], gain.inputs[0])
    volume = nodes.new('ShaderNodeVolumePrincipled')
    links.new(gain.outputs['Value'], volume.inputs['Density'])
    links.new(info.outputs['Color'], volume.inputs['Color'])
    if emissive:
        links.new(info.outputs['Color'], volume.inputs['Emission Color'])
        glow = nodes.new('ShaderNodeMath'); glow.operation = 'MULTIPLY'; glow.inputs[1].default_value = 2.6
        links.new(density.outputs['Value'], glow.inputs[0]); links.new(glow.outputs['Value'], volume.inputs['Emission Strength'])
    links.new(volume.outputs['Volume'], output.inputs['Volume'])
    return m

def tongue(name, index, mat):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=.45)
    blob = bpy.context.object; blob.name = f'{name} {index}'
    blob.data.materials.append(mat)
    return blob

LOOPS = {
    # name: blob count, rise height, start/end scale, side drift
    'flame': (8, 1.45, (.85, .22), .14),
    'steam': (6, 1.3, (.7, 1.8), .3),
}

def pose(blobs, name, t):
    count, rise, (s0, s1), drift = LOOPS[name]
    for index, blob in enumerate(blobs):
        phase = (t + index / count) % 1.0
        angle = index * 2.399
        # Flames burn along a short ragged front, so their roots spread sideways; steam leaves one vent.
        root_x = ((index * 7) % 5 - 2) * .11 if name == 'flame' else 0
        blob.location = (root_x + math.cos(angle) * drift * phase, -root_x * .5 + math.sin(angle) * drift * phase, .05 + phase * rise)
        scale = s0 + (s1 - s0) * phase
        blob.scale = (scale, scale, scale * (1.8 if name == 'flame' else 1.0))
        if name == 'flame':
            hot = 1 - phase
            blob.color = (1, .1 + .55 * hot ** 1.5, .02 + .2 * hot ** 4, max(0.0, 1 - phase) ** 1.3)
        else:
            fade = math.sin(math.pi * phase)
            blob.color = (.92, .93, .95, .85 * fade)

def render_loop(name):
    mat = material(name, name == 'flame')
    blobs = [tongue(name, i, mat) for i in range(LOOPS[name][0])]
    rows = math.ceil(FRAMES / COLUMNS)
    atlas = np.zeros((rows * SIZE, COLUMNS * SIZE, 4), dtype=np.float32)
    path = str(out / 'Source' / '_frame.png')
    for frame in range(FRAMES):
        pose(blobs, name, frame / FRAMES)
        scene.render.filepath = path; bpy.ops.render.render(write_still=True)
        image = bpy.data.images.load(path, check_existing=False)
        pixels = np.array(image.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4); bpy.data.images.remove(image)
        row, col = divmod(frame, COLUMNS)
        atlas[(rows - 1 - row) * SIZE:(rows - row) * SIZE, col * SIZE:(col + 1) * SIZE] = pixels
    Path(path).unlink(missing_ok=True)
    result = bpy.data.images.new(f'{name}-v1', COLUMNS * SIZE, rows * SIZE, alpha=True)
    result.pixels = atlas.ravel().tolist(); result.filepath_raw = str(out / f'{name}-v1.png'); result.file_format = 'PNG'; result.save()
    projected = world_to_camera_view(scene, cam, Vector((0, 0, 0)))
    (out / f'{name}-v1.json').write_text(json.dumps({'version': 1, 'frames': FRAMES, 'columns': COLUMNS, 'framePixels': SIZE,
        'duration': 1.0 if name == 'flame' else 2.4, 'groundPivot': [projected.x, 1 - projected.y], 'worldSpan': cam_data.ortho_scale,
        'source': 'tools/render_ambient_effects.py', 'renderer': 'Blender Cycles CPU'}, indent=1) + '\n', encoding='utf-8')
    pose(blobs, name, 0)
    # Park this loop's blobs out of view so the next loop renders alone; the source file keeps both.
    for blob in blobs: blob.location.x += 20 if name == 'flame' else 40

for loop in LOOPS: render_loop(loop)
bpy.ops.wm.save_as_mainfile(filepath=str(out / 'Source' / 'ambient-source-v1.blend'))
print('AMBIENT_OK')
