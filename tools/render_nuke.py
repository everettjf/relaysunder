# render_nuke.py — 使用 Blender 生成战术弹头蘑菇云逐帧图集。
# 学习与使用：先读 pose；在 Blender 后台执行，会写入蘑菇云图集、帧元数据与可编辑源场景。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Original deterministic mushroom-cloud flipbook for the warhead.

Run: /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/render_nuke.py
Writes Assets/Effects/mushroom-v1.png (6 x 4 frames of 256 px), mushroom-v1.json and Source/mushroom-source-v1.blend.
A white-hot fireball rises and rolls over into a cap on a turbulent stem while a dust skirt spreads along the
ground; emission cools from white through orange to a dull red glow inside dark smoke, which thins at the end.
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
FRAMES, COLUMNS, SIZE = 24, 6, 256

bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'; scene.cycles.samples = 48; scene.cycles.use_denoising = True
scene.cycles.transparent_max_bounces = 64; scene.cycles.max_bounces = 16
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = SIZE; scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'; scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'Standard'; scene.world.color = (.28, .28, .3)
for name, pos, power in [('Key', (-4, -5, 9), 1400), ('Rim', (5, 3, 6), 500)]:
    data = bpy.data.lights.new(name, 'AREA'); data.energy = power; data.size = 6
    obj = bpy.data.objects.new(name, data); scene.collection.objects.link(obj); obj.location = pos
    obj.rotation_euler = (-Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
cam_data = bpy.data.cameras.new('Dimetric'); cam_data.type = 'ORTHO'; cam_data.ortho_scale = 9.0
cam = bpy.data.objects.new('Camera', cam_data); scene.collection.objects.link(cam)
target = Vector((0, 0, 2.6))
cam.location = Vector((8, 8, math.sqrt(128) * math.tan(math.asin(.57)))) + target
cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler(); scene.camera = cam

def cloud_material(name):
    mat = bpy.data.materials.new(name); mat.use_nodes = True
    nodes = mat.node_tree.nodes; links = mat.node_tree.links; bsdf = nodes.get('Principled BSDF')
    bsdf.inputs['Roughness'].default_value = .95
    noise = nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 2.6; noise.inputs['Detail'].default_value = 8
    ramp = nodes.new('ShaderNodeValToRGB'); links.new(noise.outputs['Fac'], ramp.inputs['Fac'])
    ramp.color_ramp.elements[0].position = .35; ramp.color_ramp.elements[1].position = .75
    strength = nodes.new('ShaderNodeMath'); strength.operation = 'MULTIPLY'
    links.new(noise.outputs['Fac'], strength.inputs[0])
    links.new(ramp.outputs['Color'], bsdf.inputs['Emission Color'])
    links.new(strength.outputs['Value'], bsdf.inputs['Emission Strength'])
    return mat, bsdf, ramp, strength

cap_mat = cloud_material('Cap')
stem_mat = cloud_material('Stem')
skirt_mat = cloud_material('Skirt')

def blob(name, location, radius, mat, noise_scale=.55, strength=.45, subdivisions=4):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=radius, location=location)
    obj = bpy.context.object; obj.name = name
    texture = bpy.data.textures.new(name + ' billow', 'CLOUDS'); texture.noise_scale = noise_scale
    mod = obj.modifiers.new('Billow', 'DISPLACE'); mod.texture = texture; mod.strength = strength; mod.texture_coords = 'OBJECT'
    obj.data.materials.append(mat); bpy.ops.object.shade_smooth()
    return obj

# Cap: a ring of rolling blobs around a central dome, so the silhouette reads as a mushroom from above too.
cap_parts = [blob('Cap dome', (0, 0, 0), 1.0, cap_mat[0], .35, .6, 5)]
for i in range(8):
    angle = i * math.tau / 8
    cap_parts.append(blob(f'Cap roll {i}', (math.cos(angle) * .95, math.sin(angle) * .95, -.25), .66, cap_mat[0], .3, .5, 4))
cap_offsets = [part.location.copy() for part in cap_parts]
stem_parts = [blob(f'Stem {i}', (0, 0, 0), .5, stem_mat[0], .3, .32, 4) for i in range(10)]
skirt_parts = []
for i in range(20):
    angle = i * math.tau / 20
    skirt_parts.append(blob(f'Skirt {i}', (math.cos(angle), math.sin(angle), 0), .8, skirt_mat[0], .3, .4, 3))

def heat_colors(material, heat, glow):
    _, bsdf, ramp, strength = material
    elements = ramp.color_ramp.elements
    elements[0].color = (.6 * heat + .25, .12 + .3 * heat, .03 + .1 * heat ** 2, 1)
    elements[1].color = (1, .45 + .5 * heat, .1 + .75 * heat ** 2, 1)
    strength.inputs[1].default_value = glow

def smoke(material, darkness, alpha):
    bsdf = material[1]
    bsdf.inputs['Base Color'].default_value = (.42 - .27 * darkness, .36 - .23 * darkness, .32 - .2 * darkness, 1)
    bsdf.inputs['Alpha'].default_value = alpha

def ease(t): return 1 - (1 - t) ** 2.4

def pose(frame):
    t = frame / (FRAMES - 1)
    rise = ease(min(1.0, t / .95))
    cap_height = .6 + 4.4 * rise
    cap_scale = .55 + 1.05 * ease(min(1.0, t / .55))
    for part, offset in zip(cap_parts, cap_offsets):
        # The rolls drift outward and curl down as the cap matures.
        roll = Vector((offset.x * (1 + .35 * rise), offset.y * (1 + .35 * rise), offset.z - .25 * rise))
        part.location = roll * cap_scale + Vector((0, 0, cap_height))
        part.scale = (cap_scale, cap_scale, cap_scale * (.75 + .1 * rise))
    stem_visible = t > .08
    for i, part in enumerate(stem_parts):
        f = (i + .5) / len(stem_parts)
        part.location = (0, 0, .2 + f * (cap_height - .9))
        width = (.75 + .75 * (1 - f) ** 2) * (.55 + .45 * rise)
        part.scale = (width, width, .8 + .5 * rise)
        part.hide_render = not stem_visible
    spread = .5 + 3.0 * ease(min(1.0, t / .8))
    for i, part in enumerate(skirt_parts):
        angle = i * math.tau / len(skirt_parts)
        part.location = (math.cos(angle) * spread, math.sin(angle) * spread, .15)
        part.scale = (.7 + .6 * t, .7 + .6 * t, .3 + .25 * t)
        part.hide_render = t < .06
    heat = max(0.0, 1 - t / .45)
    heat_colors(cap_mat, heat, 14 * heat ** 1.6 + 2.2 * max(0.0, 1 - t / .85))
    heat_colors(stem_mat, heat * .8, 7 * heat ** 2 + 1.4 * max(0.0, 1 - t / .75))
    heat_colors(skirt_mat, heat * .5, 2.5 * heat ** 2)
    fade = 1 if t < .72 else max(.03, 1 - (t - .72) / .28) ** 1.2
    smoke(cap_mat, min(1.0, t / .55), fade)
    smoke(stem_mat, min(1.0, t / .45), fade * .92)
    smoke(skirt_mat, .55 + .3 * t, fade * (.85 - .3 * t))

rows = math.ceil(FRAMES / COLUMNS)
atlas = np.zeros((rows * SIZE, COLUMNS * SIZE, 4), dtype=np.float32)
path = str(out / 'Source' / '_mushroom.png')
for frame in range(FRAMES):
    pose(frame)
    scene.render.filepath = path; bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(path, check_existing=False)
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4); bpy.data.images.remove(image)
    row, col = divmod(frame, COLUMNS)
    atlas[(rows - 1 - row) * SIZE:(rows - row) * SIZE, col * SIZE:(col + 1) * SIZE] = pixels
    print('MUSHROOM_FRAME', frame, flush=True)
Path(path).unlink(missing_ok=True)
pose(10)
result = bpy.data.images.new('mushroom-v1', COLUMNS * SIZE, rows * SIZE, alpha=True)
result.pixels = atlas.ravel().tolist(); result.filepath_raw = str(out / 'mushroom-v1.png'); result.file_format = 'PNG'; result.save()
ground = world_to_camera_view(scene, cam, Vector((0, 0, 0)))
(out / 'mushroom-v1.json').write_text(json.dumps({'version': 1, 'frames': FRAMES, 'columns': COLUMNS, 'framePixels': SIZE,
    'duration': 5.5, 'groundPivot': [ground.x, 1 - ground.y], 'worldSpan': cam_data.ortho_scale,
    'source': 'tools/render_nuke.py', 'renderer': 'Blender Cycles CPU'}, indent=1) + '\n', encoding='utf-8')
bpy.ops.wm.save_as_mainfile(filepath=str(out / 'Source' / 'mushroom-source-v1.blend'))
print('MUSHROOM_OK', out / 'mushroom-v1.png')
