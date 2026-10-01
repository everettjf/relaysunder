# render_tech_sites.py — 使用 Blender 生成中立地图物件：科技设施（油井、野战医院）与奖励箱的静态精灵。
# 学习与使用：先读 build_derrick、build_hospital、build_crate；在 Blender 后台执行，会写入精灵、地面锚点元数据与可编辑源场景。
# 只重绘部分精灵：在 `--` 之后列出键名，例如 `-- crate`；其余精灵与元数据条目保持不变。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Original neutral tech-site sprites.

Run: /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/render_tech_sites.py
Writes Assets/TechSites/oil-derrick-v1.png, hospital-v1.png, crate-v1.png, sprites-v1.json and Source/tech-sites-source-v1.blend.
Append `-- crate` (or any sprite keys) to render only those sprites and keep the rest.
Neutral weathered steel and concrete, so ownership is shown by the game's flag rather than baked into the art.
The field hospital uses a white cross on a green panel; the red cross emblem is protected and is not used.
"""
import bpy, math, json, sys
import numpy as np
from pathlib import Path
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

root = Path(__file__).resolve().parents[1]
out = root / 'Assets/TechSites'
(out / 'Source').mkdir(parents=True, exist_ok=True)
(out / 'Source' / '.gdignore').touch()
SIZE = 320

bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'; scene.cycles.samples = 48; scene.cycles.use_denoising = True
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = SIZE; scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'; scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'AgX'; scene.world.color = (.25, .25, .25)
for name, pos, power, size in [('Key', (-3, -4, 7), 850, 5), ('Fill', (4, 1, 5), 300, 4)]:
    data = bpy.data.lights.new(name, 'AREA'); data.energy = power; data.shape = 'DISK'; data.size = size
    obj = bpy.data.objects.new(name, data); scene.collection.objects.link(obj); obj.location = pos
    obj.rotation_euler = (-Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
cam_data = bpy.data.cameras.new('Dimetric'); cam_data.type = 'ORTHO'; cam_data.ortho_scale = 6.8
cam = bpy.data.objects.new('Camera', cam_data); scene.collection.objects.link(cam)
cam.location = (8, 8, math.sqrt(128) * math.tan(math.asin(.57)))
cam.rotation_euler = (-cam.location).to_track_quat('-Z', 'Y').to_euler(); scene.camera = cam

def mat(name, rgb, metal=0.0, rough=.6, emit=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; p = m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (*rgb, 1); p.inputs['Metallic'].default_value = metal; p.inputs['Roughness'].default_value = rough
    if emit: p.inputs['Emission Color'].default_value = (*rgb, 1); p.inputs['Emission Strength'].default_value = emit
    return m
steel = mat('Weathered steel', (.36, .37, .38), .7, .45); dark = mat('Grease black', (.05, .05, .055), .4, .5)
concrete = mat('Concrete', (.52, .5, .46), 0, .85); rust = mat('Rust', (.42, .2, .08), .3, .8)
hazard = mat('Hazard yellow', (.85, .62, .08), .1, .5); canvas = mat('Canvas', (.55, .55, .45), 0, .9)
green = mat('Medical green', (.08, .5, .25), 0, .5, .3); white = mat('Medical white', (.92, .93, .9), 0, .5, .3)
lamp = mat('Lamp', (1, .85, .5), 0, .3, 3)

def finish(obj, name, material, parent, bevel=0):
    obj.name = name; obj.data.materials.append(material); obj.parent = parent
    if bevel: m = obj.modifiers.new('Bevel', 'BEVEL'); m.width = bevel; m.segments = 2
    return obj
def box(parent, name, pos, dims, material, bevel=.03):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos); o = bpy.context.object; o.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return finish(o, name, material, parent, bevel)
def cyl(parent, name, pos, radius, depth, material, rot=(0, 0, 0), vertices=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=pos); o = bpy.context.object
    o.rotation_euler = rot; return finish(o, name, material, parent, .015)

def build_derrick():
    root_obj = bpy.data.objects.new('Oil derrick', None); scene.collection.objects.link(root_obj)
    box(root_obj, 'Pad', (0, 0, .08), (2.6, 2.0, .16), concrete, .04)
    # Pump jack: a sampson post, a walking beam with the horse head, and the crank on its gearbox.
    for side in (-.18, .18): box(root_obj, 'Sampson leg', (-.1, side, .85), (.12, .1, 1.5), steel)
    beam = box(root_obj, 'Walking beam', (.0, 0, 1.62), (2.0, .16, .18), hazard); beam.rotation_euler = (0, math.radians(-12), 0)
    box(root_obj, 'Horse head', (1.0, 0, 1.38), (.22, .24, .7), hazard).rotation_euler = (0, math.radians(-12), 0)
    cyl(root_obj, 'Polished rod', (1.08, 0, .7), .03, 1.1, steel)
    cyl(root_obj, 'Wellhead', (1.08, 0, .26), .14, .22, dark)
    box(root_obj, 'Gearbox', (-.95, 0, .42), (.6, .5, .52), dark)
    cyl(root_obj, 'Crank', (-.95, .3, .55), .32, .08, rust, (math.radians(90), 0, 0))
    box(root_obj, 'Counterweight', (-1.0, .36, .3), (.4, .1, .3), dark)
    # Storage tank and pipe.
    cyl(root_obj, 'Storage tank', (-.6, -.75, .6), .42, 1.0, steel, vertices=32)
    cyl(root_obj, 'Tank cap', (-.6, -.75, 1.12), .44, .05, rust, vertices=32)
    cyl(root_obj, 'Feed pipe', (.25, -.45, .22), .05, 1.6, rust, (0, math.radians(90), math.radians(-20)))
    box(root_obj, 'Beacon', (-.1, 0, 1.78), (.08, .08, .08), lamp, 0)
    return root_obj

def build_hospital():
    root_obj = bpy.data.objects.new('Field hospital', None); scene.collection.objects.link(root_obj)
    box(root_obj, 'Pad', (0, 0, .08), (2.6, 2.2, .16), concrete, .04)
    box(root_obj, 'Shelter', (-.35, 0, .6), (1.5, 1.6, .9), concrete, .06)
    box(root_obj, 'Roof', (-.35, 0, 1.08), (1.6, 1.7, .08), steel, .02)
    # Canvas ward: a prism tent off the shelter.
    mesh = bpy.data.meshes.new('Ward tent')
    verts = [(.4, -.75, .16), (1.25, -.75, .16), (.825, -.75, .95), (.4, .75, .16), (1.25, .75, .16), (.825, .75, .95)]
    faces = [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (0, 2, 5, 3)]
    mesh.from_pydata(verts, [], faces); mesh.update()
    tent = bpy.data.objects.new('Ward tent', mesh); scene.collection.objects.link(tent); finish(tent, 'Ward tent', canvas, root_obj)
    # Medical mark on the roof and on the tent end: white cross on a green panel.
    box(root_obj, 'Roof panel', (-.35, 0, 1.13), (.8, .8, .02), green, 0)
    box(root_obj, 'Roof cross A', (-.35, 0, 1.15), (.55, .16, .02), white, 0)
    box(root_obj, 'Roof cross B', (-.35, 0, 1.15), (.16, .55, .02), white, 0)
    box(root_obj, 'Door', (.42, 0, .45), (.04, .45, .6), dark, .01)
    for i, y in enumerate((-.55, .55)): box(root_obj, 'Lamp', (.38, y, 1.0), (.08, .08, .08), lamp, 0)
    cyl(root_obj, 'Water tank', (-1.05, .75, .55), .22, .8, steel)
    return root_obj

def build_crate():
    # A supply crate: timber boards in a steel frame with a hazard band and a lit emblem on the lid, so it reads as
    # a pickup rather than scenery at battlefield zoom.
    root_obj = bpy.data.objects.new('Bonus crate', None); scene.collection.objects.link(root_obj)
    timber = mat('Timber', (.42, .28, .14), 0, .8)
    box(root_obj, 'Body', (0, 0, .3), (.6, .6, .56), timber, .02)
    for x in (-.31, .31):
        for y in (-.31, .31): box(root_obj, 'Corner post', (x, y, .3), (.06, .06, .6), steel, .01)
    for z in (.03, .57):
        box(root_obj, 'Frame X', (0, -.31, z), (.66, .06, .06), steel, .01); box(root_obj, 'Frame X', (0, .31, z), (.66, .06, .06), steel, .01)
        box(root_obj, 'Frame Y', (-.31, 0, z), (.06, .66, .06), steel, .01); box(root_obj, 'Frame Y', (.31, 0, z), (.06, .66, .06), steel, .01)
    box(root_obj, 'Hazard band', (0, 0, .3), (.62, .62, .1), hazard, 0)
    cyl(root_obj, 'Emblem', (0, 0, .6), .14, .03, lamp)
    box(root_obj, 'Diagonal brace', (.0, -.305, .3), (.06, .02, .74), steel, 0).rotation_euler = (0, math.radians(43), 0)
    box(root_obj, 'Diagonal brace', (.305, 0, .3), (.02, .06, .74), steel, 0).rotation_euler = (math.radians(-43), 0, 0)
    return root_obj

only = set(sys.argv[sys.argv.index('--') + 1:]) if '--' in sys.argv else set()
meta_path = out / 'sprites-v1.json'
meta = json.loads(meta_path.read_text(encoding='utf-8')) if only and meta_path.exists() else \
    {'version': 1, 'source': 'tools/render_tech_sites.py', 'renderer': 'Blender Cycles CPU', 'cameraOrthoSize': 6.8, 'sprites': {}}
# Each sprite renders at its own orthographic scale; the crate is a small prop, so it gets a tighter frame.
SCALES = {'oil-derrick': 6.8, 'hospital': 6.8, 'crate': 2.2}
for key, builder in (('oil-derrick', build_derrick), ('hospital', build_hospital), ('crate', build_crate)):
    if only and key not in only: continue
    cam_data.ortho_scale = SCALES[key]
    for obj in list(scene.objects):
        if obj.type == 'MESH': obj.hide_render = True
    holder = builder()
    for obj in scene.objects:
        if obj.type == 'MESH' and obj.parent == holder: obj.hide_render = False
    path = str(out / 'Source' / f'_{key}.png'); scene.render.filepath = path; bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(path, check_existing=False)
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4); bpy.data.images.remove(image); Path(path).unlink()
    alpha = pixels[:, :, 3] > .02; ys, xs = np.nonzero(alpha)
    pad = 6; x0, x1 = max(0, xs.min() - pad), min(SIZE, xs.max() + pad + 1); y0, y1 = max(0, ys.min() - pad), min(SIZE, ys.max() + pad + 1)
    crop = pixels[y0:y1, x0:x1]; h, w = crop.shape[:2]
    result = bpy.data.images.new(key, w, h, alpha=True); result.alpha_mode = 'STRAIGHT'
    result.pixels = crop.ravel().tolist(); result.filepath_raw = str(out / f'{key}-v1.png'); result.file_format = 'PNG'; result.save()
    ground = world_to_camera_view(scene, cam, Vector((0, 0, 0)))
    gx = ground.x * SIZE; gy_bottom = ground.y * SIZE  # Blender rows start at the bottom
    meta['sprites'][key] = {'file': f'{key}-v1.png', 'width': w, 'height': h, 'orthoSize': SCALES[key],
        'groundPivot': [(gx - x0) / w, 1 - (gy_bottom - y0) / h]}
    for obj in scene.objects:
        if obj.type == 'MESH' and obj.parent == holder: obj.hide_render = True
meta_path.write_text(json.dumps(meta, indent=1) + '\n', encoding='utf-8')
bpy.ops.wm.save_as_mainfile(filepath=str(out / 'Source' / 'tech-sites-source-v1.blend'))
print('TECH_SITES_OK')
