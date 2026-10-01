# render_effects.py — 使用 Blender 生成爆炸火球到烟尘的逐帧图集。
# 学习与使用：先读 FRAMES 与 pose；在 Blender 后台执行，会写入效果图集、帧元数据与可编辑源场景。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Original deterministic explosion flipbook.

Run: /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/render_effects.py
Writes Assets/Effects/explosion-v1.png (4 x 4 frames), explosion-v1.json and Source/effects-source-v1.blend.
A cluster of noise-displaced blobs expands and rises; emission cools from white through orange while the
surface darkens into smoke that thins out. The camera matches the game's dimetric projection.
"""
import bpy, math, json
import numpy as np
from pathlib import Path
from mathutils import Vector

root = Path(__file__).resolve().parents[1]
out = root / 'Assets/Effects'
(out / 'Source').mkdir(parents=True, exist_ok=True)
(out / 'Source' / '.gdignore').touch()
FRAMES, COLUMNS, SIZE = 16, 4, 128

bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'; scene.cycles.samples = 32; scene.cycles.use_denoising = True
scene.cycles.transparent_max_bounces = 64; scene.cycles.max_bounces = 16
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = SIZE; scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'; scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'Standard'; scene.world.color = (.3, .3, .32)
light = bpy.data.lights.new('Key', 'AREA'); light.energy = 700; light.size = 5
key = bpy.data.objects.new('Key', light); scene.collection.objects.link(key); key.location = (-3, -4, 7)
key.rotation_euler = (-key.location).to_track_quat('-Z', 'Y').to_euler()
cam_data = bpy.data.cameras.new('Dimetric'); cam_data.type = 'ORTHO'; cam_data.ortho_scale = 4.2
cam = bpy.data.objects.new('Camera', cam_data); scene.collection.objects.link(cam)
cam.location = Vector((8, 8, math.sqrt(128) * math.tan(math.asin(.57)))) + Vector((0, 0, .9))
cam.rotation_euler = (Vector((0, 0, .9)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); scene.camera = cam

mat = bpy.data.materials.new('Fireball'); mat.use_nodes = True
nodes = mat.node_tree.nodes; bsdf = nodes.get('Principled BSDF')
bsdf.inputs['Roughness'].default_value = .9
noise = nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 3.5; noise.inputs['Detail'].default_value = 6
ramp = nodes.new('ShaderNodeValToRGB')
mat.node_tree.links.new(noise.outputs['Fac'], ramp.inputs['Fac'])
mul = nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'
mat.node_tree.links.new(ramp.outputs['Color'], bsdf.inputs['Emission Color'])
mat.node_tree.links.new(noise.outputs['Fac'], mul.inputs[0])
mat.node_tree.links.new(mul.outputs['Value'], bsdf.inputs['Emission Strength'])

blobs = []
offsets = [(0, 0, 0), (.45, .1, .15), (-.35, .3, .1), (.1, -.45, .12), (-.2, -.25, .35), (.3, .35, .4), (0, 0, .55)]
for index, offset in enumerate(offsets):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=.55 - index * .03, location=offset)
    blob = bpy.context.object; blob.name = f'Blob {index}'
    texture = bpy.data.textures.new(f'Blob noise {index}', 'CLOUDS'); texture.noise_scale = .45
    displace = blob.modifiers.new('Billow', 'DISPLACE'); displace.texture = texture; displace.strength = .35
    displace.texture_coords = 'OBJECT'
    blob.data.materials.append(mat); bpy.ops.object.shade_smooth(); blobs.append((blob, Vector(offset)))

def pose(frame):
    t = frame / (FRAMES - 1)
    grow = .35 + 1.25 * (1 - (1 - t) ** 2.2)
    for blob, offset in blobs:
        blob.scale = (grow,) * 3
        blob.location = offset * grow + Vector((0, 0, .15 + t * .95))
    heat = max(0.0, 1 - t / .55)
    elements = ramp.color_ramp.elements
    elements[0].color = (.85 * heat + .05, .22 * heat + .03, .02, 1)
    elements[1].color = (1, .55 + .35 * heat, .12 + .45 * heat ** 3, 1)
    mul.inputs[1].default_value = 9 * heat ** 1.8
    smoke = min(1.0, t / .6)
    bsdf.inputs['Base Color'].default_value = (.62 - .32 * smoke, .50 - .22 * smoke, .38 - .12 * smoke, 1)
    bsdf.inputs['Alpha'].default_value = 1 if t < .45 else max(.02, 1 - (t - .45) / .55) ** 1.1

rows = math.ceil(FRAMES / COLUMNS)
atlas = np.zeros((rows * SIZE, COLUMNS * SIZE, 4), dtype=np.float32)
path = str(out / 'Source' / '_frame.png')
for frame in range(FRAMES):
    pose(frame)
    scene.render.filepath = path; bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(path, check_existing=False)
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4); bpy.data.images.remove(image)
    row, col = divmod(frame, COLUMNS)
    atlas[(rows - 1 - row) * SIZE:(rows - row) * SIZE, col * SIZE:(col + 1) * SIZE] = pixels
Path(path).unlink(missing_ok=True)
pose(0)
result = bpy.data.images.new('explosion-v1', COLUMNS * SIZE, rows * SIZE, alpha=True)
result.pixels = atlas.ravel().tolist(); result.filepath_raw = str(out / 'explosion-v1.png'); result.file_format = 'PNG'; result.save()

from bpy_extras.object_utils import world_to_camera_view
projected = world_to_camera_view(scene, cam, Vector((0, 0, 0)))
(out / 'explosion-v1.json').write_text(json.dumps({'version': 1, 'frames': FRAMES, 'columns': COLUMNS, 'framePixels': SIZE,
    'duration': .9, 'groundPivot': [projected.x, 1 - projected.y], 'worldSpan': cam_data.ortho_scale,
    'source': 'tools/render_effects.py', 'renderer': 'Blender Cycles CPU'}, indent=1) + '\n', encoding='utf-8')
bpy.ops.wm.save_as_mainfile(filepath=str(out / 'Source' / 'effects-source-v1.blend'))
print('EFFECTS_OK', out / 'explosion-v1.png')
