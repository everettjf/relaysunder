# render_cursors.py — 使用 Blender 生成战场上下文鼠标光标图集。
# 学习与使用：先读 CURSORS 列表与形状函数；在 Blender 后台执行，会写入光标图集、热点元数据与可编辑源场景。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Original deterministic cursor set in the spirit of classic RTS context cursors.

Run: /Applications/Blender.app/Contents/MacOS/Blender --background --python tools/render_cursors.py
Writes Assets/UI/Cursors/cursors-v1.png (square cells), cursors-v1.json (cell order and hotspots in cell
pixels) and Source/cursors-source-v1.blend. Every icon is modelled as a bevelled plate lit from the top
left, then given a dark outline so it stays legible over snow, water and night terrain alike.
"""
import bpy, bmesh, math, json
import numpy as np
from pathlib import Path
from mathutils import Vector

root = Path(__file__).resolve().parents[1]
out = root / 'Assets/UI/Cursors'
(out / 'Source').mkdir(parents=True, exist_ok=True)
CELL = 64          # atlas cell in pixels
SPAN = 2.3         # world units covered by one cell (icons are authored in [-1, 1])
COLUMNS = 6

bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'; scene.cycles.samples = 48; scene.cycles.use_denoising = False
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = CELL
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'; scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'Standard'
scene.world.color = (.35, .37, .40)

cam_data = bpy.data.cameras.new('CursorCamera'); cam_data.type = 'ORTHO'; cam_data.ortho_scale = SPAN
cam = bpy.data.objects.new('CursorCamera', cam_data); scene.collection.objects.link(cam)
cam.location = (0, 0, 10); cam.rotation_euler = (0, 0, 0); scene.camera = cam
for name, pos, power in [('Key', (-4, 5, 8), 900), ('Fill', (5, -3, 6), 220)]:
    light = bpy.data.lights.new(name, 'AREA'); light.energy = power; light.shape = 'DISK'; light.size = 5
    obj = bpy.data.objects.new(name, light); scene.collection.objects.link(obj); obj.location = pos
    obj.rotation_euler = (-Vector(pos)).to_track_quat('-Z', 'Y').to_euler()

_materials = {}
def material(rgb, emission=.18):
    key = (tuple(round(c, 3) for c in rgb), emission)
    if key in _materials: return _materials[key]
    m = bpy.data.materials.new('Cursor %02x%02x%02x' % tuple(int(c * 255) for c in rgb)); m.use_nodes = True
    p = m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (*rgb, 1); p.inputs['Metallic'].default_value = .35
    p.inputs['Roughness'].default_value = .32
    p.inputs['Emission Color'].default_value = (*rgb, 1); p.inputs['Emission Strength'].default_value = emission
    _materials[key] = m; return m

def hexcolor(value):
    value = value.lstrip('#')
    return tuple((int(value[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4))

class Icon:
    def __init__(self, name): self.name = name; self.objects = []
    def add(self, obj): self.objects.append(obj); return obj

def plate(icon, faces, rgb, depth=.14, bevel=.035, z=0):
    """Extrudes one or more flat polygons (lists of 2D points) into a bevelled plate."""
    mesh = bpy.data.meshes.new(icon.name); bm = bmesh.new()
    for points in faces:
        verts = [bm.verts.new((x, y, z)) for x, y in points]
        bm.faces.new(verts)
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(icon.name, mesh); scene.collection.objects.link(obj)
    obj.data.materials.append(material(rgb))
    solid = obj.modifiers.new('Thickness', 'SOLIDIFY'); solid.thickness = depth; solid.offset = 1
    bev = obj.modifiers.new('Edge', 'BEVEL'); bev.width = bevel; bev.segments = 2; bev.limit_method = 'ANGLE'
    return icon.add(obj)

def ring_faces(radius_in, radius_out, start=0, end=360, segments=48, center=(0, 0), squash=1):
    faces = []; steps = max(2, int(segments * (end - start) / 360))
    for i in range(steps):
        a0 = math.radians(start + (end - start) * i / steps); a1 = math.radians(start + (end - start) * (i + 1) / steps)
        cx, cy = center
        faces.append([(cx + math.cos(a0) * radius_in, cy + math.sin(a0) * radius_in * squash),
                      (cx + math.cos(a0) * radius_out, cy + math.sin(a0) * radius_out * squash),
                      (cx + math.cos(a1) * radius_out, cy + math.sin(a1) * radius_out * squash),
                      (cx + math.cos(a1) * radius_in, cy + math.sin(a1) * radius_in * squash)])
    return faces

def disc_face(radius, center=(0, 0), segments=40):
    return [(center[0] + math.cos(math.tau * i / segments) * radius, center[1] + math.sin(math.tau * i / segments) * radius)
            for i in range(segments)]

def rect(cx, cy, w, h, angle=0):
    c, s = math.cos(angle), math.sin(angle)
    return [(cx + x * c - y * s, cy + x * s + y * c) for x, y in [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]]

def rotate(points, angle, pivot=(0, 0)):
    c, s = math.cos(angle), math.sin(angle); px, py = pivot
    return [(px + (x - px) * c - (y - py) * s, py + (x - px) * s + (y - py) * c) for x, y in points]

def triangle(cx, cy, size, angle):
    """Isoceles triangle whose tip points along `angle` (radians)."""
    pts = [(size, 0), (-size * .6, size * .75), (-size * .6, -size * .75)]
    return [(cx + x, cy + y) for x, y in rotate(pts, angle)]

def text(icon, body, rgb, size=1.0, z=.16):
    curve = bpy.data.curves.new(icon.name + ' text', 'FONT'); curve.body = body; curve.size = size
    curve.align_x = 'CENTER'; curve.align_y = 'CENTER'; curve.extrude = .03; curve.bevel_depth = .01
    obj = bpy.data.objects.new(icon.name + ' text', curve); scene.collection.objects.link(obj)
    obj.location = (0, -.02, z); obj.data.materials.append(material(rgb, .05)); return icon.add(obj)

def slash(icon, rgb=hexcolor('e8473c')):
    plate(icon, [rect(0, 0, 1.9, .2, math.radians(45))], rgb, depth=.1, z=.22)

STEEL = hexcolor('dfe6ea'); CYAN = hexcolor('55d6ff'); GREEN = hexcolor('63e36b'); RED = hexcolor('ff4b3a')
ORANGE = hexcolor('ff9a3c'); GOLD = hexcolor('ffcc4a'); GREY = hexcolor('8e969b'); BLUE = hexcolor('6aa8ff')

# Each builder draws into [-1, 1]; hotspot is in the same coordinates.
def pointer(i):
    plate(i, [[(-.72, .9), (-.72, -.42), (-.42, -.14), (-.2, -.68), (.02, -.58), (-.2, -.06), (.2, -.06)]], STEEL)
    return (-.72, .9)
def select(i):
    for sx in (-1, 1):
        for sy in (-1, 1):
            plate(i, [[(sx * .82, sy * .82), (sx * .82, sy * .38), (sx * .64, sy * .38), (sx * .64, sy * .64), (sx * .38, sy * .64), (sx * .38, sy * .82)]], CYAN)
    plate(i, [disc_face(.1)], CYAN)
    return (0, 0)
def move(i):
    plate(i, ring_faces(.32, .44, squash=.5, center=(0, -.42)), GREEN, depth=.08)
    plate(i, [[(-.16, .9), (.16, .9), (.16, .1), (.42, .1), (0, -.38), (-.42, .1), (-.16, .1)]], GREEN)
    return (0, -.42)
def nomove(i):
    plate(i, ring_faces(.6, .8), RED); slash(i); return (0, 0)
def attack(i, rgb=RED, dashed=False, cross=False):
    if dashed:
        for a in range(4): plate(i, ring_faces(.5, .66, a * 90 + 12, a * 90 + 78), rgb)
    else:
        plate(i, ring_faces(.5, .66), rgb)
    for a in range(4):
        angle = a * math.pi / 2
        plate(i, [rect(math.cos(angle) * .78, math.sin(angle) * .78, .36 if not cross else .5, .12, angle)], rgb)
    plate(i, [disc_face(.11)], rgb)
    return (0, 0)
def enter(i, rgb=GREEN, outward=False):
    for a in range(4):
        angle = a * math.pi / 2
        pos = .62 if not outward else .44
        plate(i, [triangle(math.cos(angle) * pos, math.sin(angle) * pos, .3, angle + (0 if outward else math.pi))], rgb)
    return (0, 0)
def flag(i, rgb):
    plate(i, [rect(-.42, 0, .12, 1.7)], STEEL)
    plate(i, [[(-.36, .84), (.72, .56), (-.36, .22)]], rgb)
    plate(i, ring_faces(.14, .24, squash=.5, center=(-.42, -.84)), rgb, depth=.06)
    return (-.42, -.84)
def harvest(i):
    plate(i, [[(0, .9), (.46, .38), (.3, -.2), (-.3, -.2), (-.46, .38)]], GOLD)
    plate(i, [[(-.12, -.28), (.12, -.28), (.12, -.52), (.32, -.52), (0, -.9), (-.32, -.52), (-.12, -.52)]], GREEN)
    return (0, -.9)
def coin(i, rgb, blocked=False):
    plate(i, [disc_face(.78)], rgb); text(i, '$', hexcolor('3a2a08'), 1.25)
    if blocked: slash(i)
    return (0, 0)
def wrench(i, rgb, blocked=False):
    handle = rect(.18, -.18, .26, 1.3, math.radians(45))
    head = []
    for k in range(29):
        a = math.radians(40 + k * 280 / 28); head.append((-.42 + math.cos(a) * .4, .42 + math.sin(a) * .4))
    for k in range(29):
        a = math.radians(320 - k * 280 / 28); head.append((-.42 + math.cos(a) * .18, .42 + math.sin(a) * .18))
    plate(i, [handle], rgb); plate(i, [rotate(head, math.radians(-90), (-.42, .42))], rgb)
    if blocked: slash(i)
    return (0, 0)
def shield(i):
    pts = [(0, .88), (.66, .66), (.62, 0), (.36, -.52), (0, -.86), (-.36, -.52), (-.62, 0), (-.66, .66)]
    plate(i, [pts], BLUE); plate(i, [[(0, .6), (.36, .44), (.34, 0), (0, -.5), (-.34, 0), (-.36, .44)]], STEEL, depth=.05, z=.14)
    return (0, 0)
def scroll(i, angle):
    arrow = [(.9, 0), (.2, .62), (.2, .24), (-.62, .24), (-.62, -.24), (.2, -.24), (.2, -.62)]
    plate(i, [rotate(arrow, angle)], GOLD)
    tip = rotate([(.9, 0)], angle)[0]
    return tip

CURSORS = [
    ('pointer', pointer), ('select', select), ('move', move), ('nomove', nomove),
    ('attack', lambda i: attack(i)), ('attack_move', lambda i: attack(i, ORANGE, dashed=True)),
    ('force_fire', lambda i: attack(i, GOLD, cross=True)), ('enter', lambda i: enter(i)),
    ('deploy', lambda i: enter(i, ORANGE, outward=True)), ('capture', lambda i: flag(i, GOLD)),
    ('rally', lambda i: flag(i, CYAN)), ('harvest', harvest),
    ('sell', lambda i: coin(i, GOLD)), ('nosell', lambda i: coin(i, GREY, True)),
    ('repair', lambda i: wrench(i, STEEL)), ('norepair', lambda i: wrench(i, GREY, True)),
    ('guard', shield), ('force_move', lambda i: (enter(i, CYAN), (0, 0))[1]),
] + [('scroll_' + name, (lambda a: lambda i: scroll(i, a))(math.radians(angle)))
     for name, angle in [('e', 0), ('ne', 45), ('n', 90), ('nw', 135), ('w', 180), ('sw', 225), ('s', 270), ('se', 315)]]

def dilate(alpha, radius):
    result = alpha.copy()
    for dy in range(-radius, radius + 1):
        for dx in range(-radius, radius + 1):
            if dx * dx + dy * dy > radius * radius + 1: continue
            result = np.maximum(result, np.roll(np.roll(alpha, dy, 0), dx, 1))
    return result

rows = math.ceil(len(CURSORS) / COLUMNS)
atlas = np.zeros((rows * CELL, COLUMNS * CELL, 4), dtype=np.float32)
meta = {'cell': CELL, 'columns': COLUMNS, 'cursors': []}
render_path = str(out / 'Source' / '_cell.png')
for index, (name, build) in enumerate(CURSORS):
    for obj in list(scene.objects):
        if obj.type in ('MESH', 'FONT'): obj.hide_render = True
    icon = Icon(name); hotspot = build(icon)
    for obj in icon.objects: obj.hide_render = False
    scene.render.filepath = render_path; bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(render_path, check_existing=False)
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(CELL, CELL, 4)
    bpy.data.images.remove(image)
    # Dark rim under the icon: two pixels at 64 px, one at the usual 32 px display size.
    rim = np.clip(dilate(pixels[:, :, 3], 2) * 1.2, 0, 1)
    base = np.zeros_like(pixels); base[:, :, 0:3] = (.04, .05, .06); base[:, :, 3] = rim * .92
    a = pixels[:, :, 3:4]
    combined = np.empty_like(pixels)
    combined[:, :, 3:4] = a + base[:, :, 3:4] * (1 - a)
    safe = np.maximum(combined[:, :, 3:4], 1e-5)
    combined[:, :, 0:3] = (pixels[:, :, 0:3] * a + base[:, :, 0:3] * base[:, :, 3:4] * (1 - a)) / safe
    row, col = divmod(index, COLUMNS)
    # Blender pixels start at the bottom row; the atlas is assembled bottom-up and flipped on save.
    atlas[(rows - 1 - row) * CELL:(rows - row) * CELL, col * CELL:(col + 1) * CELL] = combined
    hx = (hotspot[0] / SPAN + .5) * CELL; hy = (.5 - hotspot[1] / SPAN) * CELL
    meta['cursors'].append({'name': name, 'cell': index, 'hotspot': [round(min(max(hx, 0), CELL - 1), 1), round(min(max(hy, 0), CELL - 1), 1)]})
    for obj in icon.objects: obj.hide_render = True; obj.hide_viewport = True

Path(render_path).unlink(missing_ok=True)
result = bpy.data.images.new('cursors-v1', COLUMNS * CELL, rows * CELL, alpha=True)
result.pixels = atlas.ravel().tolist(); result.filepath_raw = str(out / 'cursors-v1.png'); result.file_format = 'PNG'; result.save()
(out / 'cursors-v1.json').write_text(json.dumps(meta, indent=1) + '\n', encoding='utf-8')
bpy.ops.wm.save_as_mainfile(filepath=str(out / 'Source' / 'cursors-source-v1.blend'))
print('CURSOR_ATLAS', out / 'cursors-v1.png', len(CURSORS))
