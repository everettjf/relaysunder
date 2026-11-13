# render_faction_buildings.py — 用 Blender 按占地为三个阵营渲染建筑：生产建筑、核心基地、防御塔与超级武器。
# 学习与使用：先读 FOOTPRINTS（与 Scripts/Core/Content.cs 的 ShapedFootprint 一致）与 G() 坐标换算，再读各建筑的 build_*。
# 运行：/Applications/Blender.app/Contents/MacOS/Blender --background --python tools/render_faction_buildings.py -- --faction Bastion --kind Factory
# 输出：Assets/Factions/<阵营>/<建筑>/shaped-v1.png 与 shaped-v1.json（逻辑像素尺寸、占地中心落点与运行时锚点）；
#       炮塔另有 Head/ 下 32 方向的炮头图集（DirectionalAtlas 格式）；源 .blend 存于同目录 Source/。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Render footprint-true production buildings for every faction.

Every mesh and material is authored below; nothing is downloaded. One Blender unit is one game cell, so the
building stands exactly on the cells Content.ShapedFootprint blocks, and the camera is the units' dimetric
camera (projection Y ratio 0.57). The sprite keeps a cast shadow on a shadow catcher, which grounds it on any
terrain. Metadata records the logical size and the pixel where the footprint centre meets the ground; the
game draws the sprite there, so drawing, picking and the footprint agree without hand-tuned rectangles.
"""

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from faction_visual_style import load_style
from surface_detail import weather, classify

parser = argparse.ArgumentParser()
parser.add_argument('--faction', choices=['Bastion', 'Veil', 'Resonance'], required=True)
KINDS = ['Factory', 'Barracks', 'Refinery', 'PowerPlant', 'DroneBay', 'Base', 'Turret', 'Sentinel', 'Aegis', 'PhotonArray',
         'Radar', 'StormConduit', 'MissileSilo', 'SignalSpire', 'ChronoChamber', 'FieldEmitter']
parser.add_argument('--kind', choices=KINDS, required=True)
parser.add_argument('--device', choices=['CPU', 'GPU'], default='CPU', help='GPU renders with Metal on Apple silicon')
parser.add_argument('--head-directions', type=int, default=32, help='turret only: headings in the rotating head atlas')
parser.add_argument('--scale', type=float, default=4, help='rendered pixels per logical game pixel')
parser.add_argument('--samples', type=int, default=64)
parser.add_argument('--output-root', type=Path, help='stage assets outside the live asset tree')
args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
if not 1 <= args.scale <= 8:
    raise ValueError('scale must be between 1 and 8')

root = Path(__file__).resolve().parents[1]
output = (args.output_root or root / 'Assets' / 'Factions') / args.faction / args.kind
output.mkdir(parents=True, exist_ok=True)

# Mirrors Content.ShapedFootprint (cells as offsets from the anchor cell, whose centre is the unit's Position).
# tools/verify_building_art.py checks the two stay identical.
def rectangle(min_x, min_y, width, height):
    return [(x, y) for y in range(min_y, min_y + height) for x in range(min_x, min_x + width)]
FOOTPRINTS = {
    'Factory': rectangle(-1, -1, 4, 3),
    'Barracks': rectangle(-1, -1, 3, 2),
    'Refinery': rectangle(-1, -1, 3, 2) + [(-1, 1)],
    'PowerPlant': rectangle(-1, -1, 2, 2),
    'DroneBay': rectangle(-1, -1, 3, 3),
    # Kinds whose footprint did not change shape: the art now stands on exactly the cells they always blocked.
    'Base': rectangle(-1, -1, 3, 3),
    'StormConduit': rectangle(-1, -1, 3, 3),
    'MissileSilo': rectangle(-1, -1, 3, 3),
    'SignalSpire': rectangle(-1, -1, 3, 3),
    'PhotonArray': [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)],
    'ChronoChamber': [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)],
    'Radar': rectangle(-1, -1, 2, 2),
    'Turret': [(0, 0)],
    'Sentinel': [(0, 0)],
    'Aegis': [(0, 0)],
    'FieldEmitter': [(0, 0)],
}
# Points the game draws live state at (muzzles, charge glows, the rising warhead), in game cell coordinates with
# height in cells. Each builder records its own; metadata stores them as logical pixels from the ground pivot.
ANCHORS = {}
HEAD_PARTS = []  # turret only: objects of the rotating head, rendered as a separate direction atlas
cells = FOOTPRINTS[args.kind]
min_x = min(c[0] for c in cells) - .5; max_x = max(c[0] for c in cells) + .5
min_y = min(c[1] for c in cells) - .5; max_y = max(c[1] for c in cells) + .5
centre = ((min_x + max_x) / 2, (min_y + max_y) / 2)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)

# Game +X runs down-right on screen and +Y down-left. Seen from the units' camera at Blender (+8, +8), that is
# Blender +Y and +X respectively, so a game point (x, y, z) is Blender (y, x, z). The check after the camera is
# built asserts the projection rather than trusting this comment.
def G(x, y, z=0.0):
    return Vector((y, x, z))

colors, surface, lighting = load_style(args.faction)
F = args.faction

def material(name, color, metal=0.0, rough=.45, emission=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = (*color, 1)
    bsdf.inputs['Metallic'].default_value = metal
    bsdf.inputs['Roughness'].default_value = rough
    if emission:
        bsdf.inputs['Emission Color'].default_value = (*color, 1)
        bsdf.inputs['Emission Strength'].default_value = emission
    # Walls, roofs, concrete and machinery are weathered procedurally (stains, streaks, chipped edges, base dust);
    # see tools/surface_detail.py. Glass and emitters are left clean.
    return weather(mat, color, classify(name, metal, emission), 'structure')

def cavity(mat):
    # Recess shading is part of surface_detail.weather now; kept so the material list below reads as before.
    return mat

paint = colors['paint']
armor = cavity(material('Faction enamel', paint, surface['paintMetallic'], surface['paintRoughness']))
trim = cavity(material('Faction trim', colors['secondary'], surface['secondaryMetallic'], surface['secondaryRoughness']))
dark = material('Graphite machinery', colors['dark'], .45, .48)
glass = material('Dark glass', colors['glass'], .45, .16)
light = material('Instrument light', colors['light'], .2, .25, 2.2)
amber = material('Warning lamp', (.85, .3, .04), .2, .35, 1.8)
concrete = cavity(material('Foundation concrete', (.21, .215, .21), 0, .82))
apron = cavity(material('Apron concrete', (.27, .27, .255), 0, .9))
steel = material('Machined steel', (.36, .40, .43), .8, .32)
hazard = material('Hazard stripe', (.62, .46, .06), .1, .6)
panel = cavity(material('Dark enamel inserts', tuple(v * .5 for v in paint), .25, .5))
roofing = cavity(material('Roof plating', tuple(.16 + v * .18 for v in paint), .35, .62))
seam = material('Panel seam', tuple(v * .25 for v in colors['dark']), .3, .7)
ore = material('Ore glow', (.95, .62, .12), 0, .4, 1.4)

def finish(obj, name, mat, bevel=0.0):
    obj.name = name
    obj.data.materials.append(mat)
    if bevel:
        mod = obj.modifiers.new('Bevel', 'BEVEL'); mod.width = bevel; mod.segments = 2
        obj.modifiers.new('Weighted normals', 'WEIGHTED_NORMAL')
    return obj

def box(name, x0, x1, y0, y1, z0, z1, mat, bevel=.025):
    """An axis-aligned block between game coordinates."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=G((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2))
    obj = bpy.context.object
    obj.dimensions = (abs(y1 - y0), abs(x1 - x0), abs(z1 - z0))
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, name, mat, bevel)

def cylinder(name, x, y, z0, z1, radius, mat, vertices=32, bevel=.012, top=None):
    if top is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=z1 - z0, location=G(x, y, (z0 + z1) / 2))
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius, radius2=top, depth=z1 - z0, location=G(x, y, (z0 + z1) / 2))
    return finish(bpy.context.object, name, mat, bevel)

def horizontal_cylinder(name, x0, x1, y, z, radius, mat, along='x', vertices=20):
    length = abs(x1 - x0)
    if along == 'x':
        location = G((x0 + x1) / 2, y, z)
    else:
        location = G(y, (x0 + x1) / 2, z)
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=length, location=location)
    obj = bpy.context.object
    # Game X is Blender Y: rotate about Blender X; game Y is Blender X: rotate about Blender Y.
    if along == 'x': obj.rotation_euler[0] = math.pi / 2
    else: obj.rotation_euler[1] = math.pi / 2
    return finish(obj, name, mat, .01)

def ring(name, x, y, z, major, minor, mat):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=48, minor_segments=10, location=G(x, y, z))
    return finish(bpy.context.object, name, mat)

def tapered(name, x0, x1, y0, y1, z0, z1, inset, mat, bevel=.02):
    """A block whose top is inset on every side: the sloped armour of Veil halls."""
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    hx, hy = (x1 - x0) / 2, (y1 - y0) / 2
    outline = [(-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy)]
    verts = [G(cx + x, cy + y, z0) for x, y in outline] + [G(cx + x - math.copysign(inset, x), cy + y - math.copysign(inset, y), z1) for x, y in outline]
    faces = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    mesh = bpy.data.meshes.new(name); mesh.from_pydata([tuple(v) for v in verts], [], faces); mesh.update()
    # Game-to-Blender swaps axes (a reflection), so recompute outward normals.
    obj = bpy.data.objects.new(name, mesh); bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj; obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT'); obj.select_set(False)
    return finish(obj, name, mat, bevel)

INSET = .14  # leaves a visible strip of ground inside the footprint edge

def foundation():
    """A low concrete slab over every footprint cell, merged into rectangles row by row."""
    for (x, y) in cells:
        box('Foundation', x - .5 + (INSET if (x - 1, y) not in cells else 0), x + .5 - (INSET if (x + 1, y) not in cells else 0),
            y - .5 + (INSET if (x, y - 1) not in cells else 0), y + .5 - (INSET if (x, y + 1) not in cells else 0), 0, .1, concrete, .0)
    # A kerb strip along the slab's visible front edges reads as a built base at any zoom.
    for (x, y) in cells:
        if (x, y + 1) not in cells:
            box('Front kerb', x - .5 + INSET * .5, x + .5 - INSET * .5, y + .5 - INSET - .05, y + .5 - INSET, .1, .14, trim, .006)
        if (x + 1, y) not in cells:
            box('Side kerb', x + .5 - INSET - .05, x + .5 - INSET, y - .5 + INSET * .5, y + .5 - INSET * .5, .1, .14, trim, .006)

def roof_seams(name, x0, x1, y0, y1, z):
    """Plating seams across the roof: large flat roofs otherwise read as plastic at game scale."""
    n = max(2, int((x1 - x0) / .45))
    for i in range(1, n):
        sx = x0 + (x1 - x0) * i / n
        box(name + ' roof seam', sx - .008, sx + .008, y0 + .03, y1 - .03, z, z + .006, seam, .0)
    box(name + ' roof ridge', x0 + .03, x1 - .03, (y0 + y1) / 2 - .01, (y0 + y1) / 2 + .01, z, z + .006, seam, .0)

def wall_details(name, x0, x1, y0, y1, height):
    """Vertical panel seams, a high window band and a stencil stripe on both visible faces."""
    n = max(2, int((x1 - x0) / .5))
    for i in range(1, n):
        sx = x0 + (x1 - x0) * i / n
        box(name + ' wall seam', sx - .006, sx + .006, y1 - .005, y1 + .008, .3, height - .1, seam, .0)
    m = max(2, int((y1 - y0) / .5))
    for i in range(1, m):
        sy = y0 + (y1 - y0) * i / m
        box(name + ' side seam', x1 - .005, x1 + .008, sy - .006, sy + .006, .3, height - .1, seam, .0)
    box(name + ' side windows', x1 - .006, x1 + .012, y0 + .15, y1 - .15, height - .3, height - .2, glass, .0)
    box(name + ' stencil stripe', x0 + .1, x0 + .55, y1 - .004, y1 + .01, height - .5, height - .42, hazard, .0)

def hall(name, x0, x1, y0, y1, height, roof='flat'):
    """The faction's wall treatment for a main building volume; returns the roof height."""
    if F == 'Bastion':
        box(name + ' walls', x0, x1, y0, y1, .1, height, armor, .05)
        box(name + ' plinth band', x0 - .03, x1 + .03, y0 - .03, y1 + .03, .1, .28, panel, .02)
        box(name + ' roof', x0 + .02, x1 - .02, y0 + .02, y1 - .02, height - .02, height + .01, roofing, .0)
        for (a0, a1, b0, b1) in ((x0 - .04, x1 + .04, y1 - .06, y1 + .04), (x0 - .04, x1 + .04, y0 - .04, y0 + .06),
                                 (x1 - .06, x1 + .04, y0 - .04, y1 + .04), (x0 - .04, x0 + .06, y0 - .04, y1 + .04)):
            box(name + ' cornice', a0, a1, b0, b1, height - .08, height + .06, trim, .015)
        roof_seams(name, x0, x1, y0, y1, height + .01)
        wall_details(name, x0, x1, y0, y1, height)
        # Heavy buttresses along the long visible face.
        n = max(2, int((x1 - x0) / .7))
        for i in range(n + 1):
            bx = x0 + (x1 - x0) * i / n
            box(name + ' buttress', bx - .07, bx + .07, y1 - .02, y1 + .12, .1, height * .78, trim, .02)
        return height + .02
    if F == 'Veil':
        tapered(name + ' armour', x0, x1, y0, y1, .1, height, .12, armor)
        box(name + ' roof', x0 + .14, x1 - .14, y0 + .14, y1 - .14, height - .02, height + .01, roofing, .0)
        roof_seams(name, x0 + .12, x1 - .12, y0 + .12, y1 - .12, height + .01)
        box(name + ' base band', x0 - .02, x1 + .02, y0 - .02, y1 + .02, .1, .22, panel, .015)
        # A thin light strip under the sloped edge: Veil's clean silhouette.
        box(name + ' light strip', x0 + .1, x1 - .1, y1 - .015, y1 + .005, height * .55, height * .55 + .035, light, .0)
        box(name + ' side strip', x1 - .015, x1 + .005, y0 + .1, y1 - .1, height * .55, height * .55 + .035, light, .0)
        return height
    # Resonance: rounded corners and induction rings.
    r = .16
    box(name + ' core', x0 + r, x1 - r, y0, y1, .1, height, armor, .03)
    box(name + ' core cross', x0, x1, y0 + r, y1 - r, .1, height, armor, .03)
    for cx in (x0 + r, x1 - r):
        for cy in (y0 + r, y1 - r):
            cylinder(name + ' corner', cx, cy, .1, height, r, armor, 24)
    box(name + ' resonance band', x0 + .02, x1 - .02, y1 - .03, y1 + .02, height * .62, height * .62 + .06, trim, .01)
    box(name + ' resonance side', x1 - .03, x1 + .02, y0 + .02, y1 - .02, height * .62, height * .62 + .06, trim, .01)
    box(name + ' roof plate', x0 + .05, x1 - .05, y0 + .05, y1 - .05, height, height + .05, roofing, .02)
    roof_seams(name, x0 + .05, x1 - .05, y0 + .05, y1 - .05, height + .05)
    wall_details(name, x0, x1, y0, y1, height)
    return height + .05

def lamp(x, y, z, mat=None):
    box('Lamp', x - .04, x + .04, y - .04, y + .04, z, z + .05, mat or light, .005)

def vent_bank(x0, x1, y0, y1, z, count):
    for i in range(count):
        vx = x0 + (x1 - x0) * (i + .5) / count
        box('Roof vent', vx - .1, vx + .1, y0, y1, z, z + .1, dark, .015)
        box('Vent grille', vx - .08, vx + .08, y0 + .02, y1 - .02, z + .1, z + .115, steel, .0)

def build_factory():
    foundation()
    x0, x1, y0, y1 = -1.36, 2.36, -1.36, .62
    top = hall('Assembly hall', x0, x1, y0, y1, 1.2)
    # Vehicle bay on the long visible face with an apron in front: the exit the units roll out of.
    box('Bay apron', -.2, 1.9, y1, 1.36, .1, .13, apron, .01)
    for i in range(6):
        sx = -.1 + i * .34
        box('Apron stripe', sx, sx + .14, 1.18, 1.3, .13, .135, hazard, .0)
    box('Bay frame', -.12, 1.82, y1 - .02, y1 + .1, .1, .98, trim, .02)
    box('Bay door recess', 0, 1.7, y1 + .02, y1 + .11, .12, .86, dark, .01)
    for i in range(7):
        box('Door slat', 0, 1.7, y1 + .1, y1 + .115, .17 + i * .1, .2 + i * .1, steel, .0)
    for x in (-.04, 1.76):lamp(x, y1 + .13, .92, amber)
    # Side annex with a small personnel door on the short visible face.
    box('Control annex', 1.75, 2.36, -1.2, -.25, top, top + .45, panel if F != 'Resonance' else trim, .03)
    box('Annex windows', 1.9, 2.37, -1.05, -.4, top + .2, top + .32, glass, .0)
    # Roof: sawtooth skylights (Bastion), a raised spine (Veil) or induction domes (Resonance).
    if F == 'Bastion':
        for i in range(4):
            sx = -1.15 + i * .72
            tapered('Skylight', sx, sx + .55, -1.15, .35, top, top + .26, .1, trim, .01)
            box('Skylight glass', sx + .08, sx + .47, .2, .3, top + .05, top + .2, glass, .0)
    elif F == 'Veil':
        tapered('Roof spine', -1.0, 1.7, -.95, .2, top, top + .34, .18, panel)
        box('Spine light', -.9, 1.6, -.38, -.37, top + .34, top + .36, light, .0)
    else:
        for x in (-.6, .6):
            cylinder('Induction dome', x, -.45, top, top + .25, .38, trim, 40, .02, top=.24)
            ring('Dome ring', x, -.45, top + .12, .36, .03, light)
    vent_bank(-1.1, .9, -1.3, -1.05, top, 3)
    # Gantry crane over the hall and twin exhaust stacks at the rear corner.
    for x in (-1.2, 1.3):
        box('Gantry post', x - .05, x + .05, -1.3, -1.2, top, top + .7, steel, .01)
    box('Gantry beam', -1.25, 1.35, -1.3, -1.2, top + .62, top + .72, hazard, .01)
    box('Gantry trolley', .1, .35, -1.33, -1.17, top + .52, top + .62, dark, .01)
    for y in (-1.0, -.55):
        cylinder('Exhaust stack', -1.05, y, top, top + .95, .11, dark, 20)
        cylinder('Stack band', -1.05, y, top + .7, top + .78, .125, trim, 20)

def build_barracks():
    foundation()
    x0, x1, y0, y1 = -1.36, 1.36, -1.36, .2
    top = hall('Quarters block', x0, x1, y0, y1, .82)
    # Upper command storey set back from the front, with a window band.
    upper = (-1.15, .55, -1.2, -.35)
    if F == 'Veil':
        tapered('Command storey', *upper, top, top + .5, .08, panel)
    else:
        box('Command storey', *upper, top, top + .5, panel if F == 'Bastion' else trim, .03)
    box('Window band', upper[0] + .1, upper[1] - .1, upper[3] - .01, upper[3] + .01, top + .22, top + .34, glass, .0)
    # Entrance with canopy and steps on the long visible face.
    box('Entrance steps', -.35, .35, y1, y1 + .26, .1, .16, apron, .01)
    box('Entrance', -.25, .25, y1 - .02, y1 + .06, .1, .62, dark, .01)
    box('Canopy', -.42, .42, y1 - .02, y1 + .3, .66, .72, trim, .015)
    for x in (-.36, .36): box('Canopy post', x - .025, x + .025, y1 + .25, y1 + .3, .16, .66, steel, .0)
    lamp(0, y1 + .07, .64)
    # Window slits along the front.
    for x in (-1.1, -.75, .55, .9):
        box('Window slit', x, x + .22, y1 - .01, y1 + .015, .45, .56, glass, .0)
    # Antenna mast and a training yard of barriers on the open end.
    cylinder('Antenna mast', .9, -.9, top, top + 1.0, .03, steel, 12)
    lamp(.9, -.9, top + 1.0, amber)
    box('Antenna arm', .78, 1.02, -.92, -.88, top + .75, top + .78, steel, .0)
    for (bx, by) in ((1.05, -.2), (1.05, -.65)):
        box('Barrier', bx - .14, bx + .14, by - .08, by + .08, top, top + .14, concrete, .02)
    vent_bank(.6, 1.25, -1.3, -1.1, top, 2)

def build_refinery():
    foundation()
    x0, x1, y0, y1 = -1.36, 1.36, -1.36, .38
    top = hall('Process hall', x0, x1, y0, y1, 1.0)
    # Ore silo on the L's corner cell, fed from the hall by a covered conveyor.
    sx, sy = -1.0, 1.0
    cylinder('Silo', sx, sy, .1, 1.75, .38, armor if F != 'Resonance' else trim, 40, .02)
    cylinder('Silo cap', sx, sy, 1.75, 1.95, .38, trim if F != 'Resonance' else armor, 40, .02, top=.2)
    for z in (.5, 1.0, 1.45):ring('Silo band', sx, sy, z, .385, .025, steel)
    box('Silo ore window', sx - .08, sx + .08, sy + .36, sy + .4, .6, 1.3, ore, .0)
    lamp(sx, sy, 1.97, amber)
    box('Conveyor', sx - .09, sx + .09, .2, sy - .3, 1.2, 1.32, dark, .015)
    box('Conveyor roof', sx - .12, sx + .12, .2, sy - .3, 1.32, 1.37, trim, .01)
    for t in (.45, .7):box('Conveyor strut', sx - .03, sx + .03, t - .03, t + .03, .1, 1.2, steel, .0)
    # Unloading dock on the open end: the harvester's delivery point, with an ore hopper above it.
    box('Dock pad', .45, 1.36, y1, .5, .1, .14, hazard, .0)
    box('Dock mouth', .55, 1.25, y1 - .02, y1 + .06, .12, .62, dark, .01)
    cylinder('Ore hopper', .9, -.4, top, top + .45, .42, panel, 32, .015, top=.16)
    ring('Hopper rim', .9, -.4, top + .45, .17, .03, trim)
    # Processing tanks and pipework on the rear roof.
    for x in (-.9, -.35):
        cylinder('Process tank', x, -.85, top, top + .55, .22, steel if F == 'Bastion' else trim, 28, .015)
        cylinder('Tank cap', x, -.85, top + .55, top + .62, .22, dark, 28, .01, top=.12)
    horizontal_cylinder('Process pipe', -1.1, .5, -.45, top + .2, .05, dark, 'x')
    vent_bank(-1.0, .3, -1.3, -1.1, top, 2)
    if F == 'Resonance':
        ring('Separator ring', -.6, -.2, top + .3, .32, .04, light)
    elif F == 'Veil':
        box('Roof light', -1.0, .3, .3, .32, top - .2, top - .17, light, .0)

def build_power_plant():
    foundation()
    # Cooling tower (Bastion, Veil) or resonance coil (Resonance) on the rear cell, generator hall in front.
    tx, ty = -1.0, -1.0
    if F == 'Resonance':
        cylinder('Coil base', tx, ty, .1, .4, .42, panel, 40, .02)
        for i in range(6):
            ring('Coil winding', tx, ty, .5 + i * .2, .3 - i * .015, .05, trim if i % 2 else armor)
        cylinder('Coil core', tx, ty, .4, 1.75, .14, dark, 24)
        cylinder('Coil crown', tx, ty, 1.75, 1.95, .2, light, 32, .01, top=.06)
    else:
        cylinder('Cooling tower', tx, ty, .1, 1.0, .5, armor, 48, .02, top=.36)
        cylinder('Tower throat', tx, ty, 1.0, 1.55, .36, armor, 48, .02, top=.42)
        ring('Tower lip', tx, ty, 1.56, .42, .035, trim)
        cylinder('Tower vapour well', tx, ty, 1.5, 1.58, .37, dark, 48, .0)
        for z in (.35, .7):ring('Tower band', tx, ty, z, .5 - z * .16, .022, trim)
    gx0, gx1, gy0, gy1 = -.85, .36, -.55, .36
    top = hall('Generator hall', gx0, gx1, gy0, gy1, .62)
    # Reactor glow: a lit core window on each visible face and a ring on the roof.
    box('Core window', -.4, .1, gy1 - .01, gy1 + .02, .3, .48, light, .0)
    box('Core side window', gx1 - .01, gx1 + .02, -.35, .15, .3, .48, light, .0)
    ring('Core ring', -.25, -.1, top + .06, .22, .04, light)
    cylinder('Core cap', -.25, -.1, top, top + .12, .16, dark, 28, .01)
    # Transmission insulators along the front edge carry the power out.
    for x in (-.65, .15):
        cylinder('Insulator', x, gy1 - .1, top, top + .3, .035, steel, 12)
        for z in (.1, .18, .26):cylinder('Insulator disc', x, gy1 - .1, top + z, top + z + .025, .07, trim, 16)
    lamp(.3, gy1 - .05, top + .02, amber)

def build_drone_bay():
    foundation()
    # Hangar across the rear row, a circular launch pad on the open front cells.
    x0, x1, y0, y1 = -1.36, 1.36, -1.36, -.45
    top = hall('Hangar', x0, x1, y0, y1, .95)
    box('Hangar door', -.9, .9, y1 - .02, y1 + .06, .12, .78, dark, .01)
    for i in range(6):
        box('Door rib', -.9, .9, y1 + .05, y1 + .065, .18 + i * .1, .2 + i * .1, steel, .0)
    for x in (-.95, .95):lamp(x, y1 + .07, .82, amber)
    cylinder('Launch pad', .15, .55, .1, .2, .72, apron, 48, .02)
    ring('Pad edge', .15, .55, .2, .7, .03, hazard)
    ring('Pad marking', .15, .55, .205, .38, .025, trim)
    for a in range(8):
        ang = a * math.tau / 8
        lamp(.15 + .62 * math.cos(ang), .55 + .62 * math.sin(ang), .2, light)
    # Control mast, fuel tanks and a radar dome on the hangar roof.
    cylinder('Control mast', -1.0, -.75, top, top + .55, .07, steel, 14)
    box('Control cab', -1.12, -.88, -.87, -.63, top + .55, top + .72, glass if F != 'Bastion' else panel, .015)
    lamp(-1.0, -.75, top + .74, amber)
    for x in (.55, .95):
        horizontal_cylinder('Fuel tank', -1.2, -.6, x, top + .14, .12, trim if F == 'Bastion' else steel, 'y')
    cylinder('Sensor dome', .0, -.9, top, top + .18, .22, armor, 28, .015, top=.1)
    vent_bank(-.6, .4, -1.3, -1.1, top, 2)

# ---- Core, defences and superweapons -------------------------------------------------------------------------
# These kinds kept their footprints when production halls changed shape, so their art can now stand on exactly the
# cells they always blocked. Weapons, charge glows and the warhead are live state drawn by the game at ANCHORS.

def storey(name, x0, x1, y0, y1, z0, z1, mat=None):
    """An upper volume in the faction's wall treatment standing on a lower roof; returns its roof height."""
    mat = mat or armor
    mid = z0 + (z1 - z0) * .55
    if F == 'Veil':
        tapered(name, x0, x1, y0, y1, z0, z1, .08, mat)
        box(name + ' roof', x0 + .1, x1 - .1, y0 + .1, y1 - .1, z1 - .01, z1 + .01, roofing, .0)
        box(name + ' light strip', x0 + .08, x1 - .08, y1 - .045, y1 - .02, mid, mid + .03, light, .0)
        box(name + ' side light', x1 - .045, x1 - .02, y0 + .08, y1 - .08, mid, mid + .03, light, .0)
        return z1 + .01
    if F == 'Resonance':
        r = .12
        box(name + ' core', x0 + r, x1 - r, y0, y1, z0, z1, mat, .03)
        box(name + ' cross', x0, x1, y0 + r, y1 - r, z0, z1, mat, .03)
        for cx in (x0 + r, x1 - r):
            for cy in (y0 + r, y1 - r):
                cylinder(name + ' corner', cx, cy, z0, z1, r, mat, 20)
        box(name + ' band', x0 + .02, x1 - .02, y1 - .02, y1 + .02, mid, mid + .05, trim, .01)
        box(name + ' band side', x1 - .02, x1 + .02, y0 + .02, y1 - .02, mid, mid + .05, trim, .01)
        box(name + ' cap', x0 + .04, x1 - .04, y0 + .04, y1 - .04, z1, z1 + .04, roofing, .015)
        return z1 + .04
    box(name, x0, x1, y0, y1, z0, z1, mat, .04)
    box(name + ' cornice', x0 - .03, x1 + .03, y0 - .03, y1 + .03, z1 - .07, z1 + .03, trim, .015)
    box(name + ' roof', x0 + .02, x1 - .02, y0 + .02, y1 - .02, z1 - .01, z1 + .035, roofing, .0)
    return z1 + .035

def window_band(x0, x1, y0, y1, z0, z1):
    """Glazing on both visible faces of a volume."""
    box('Window band', x0 + .08, x1 - .08, y1 - .01, y1 + .012, z0, z1, glass, .0)
    box('Side window band', x1 - .01, x1 + .012, y0 + .08, y1 - .08, z0, z1, glass, .0)

def pedestal(name, radius, z0, z1, sides=8):
    """The faction's pad under a single-cell defence."""
    if F == 'Veil':
        return cylinder(name, 0, 0, z0, z1, radius, armor, sides, .02, top=radius * .82)
    if F == 'Resonance':
        cylinder(name, 0, 0, z0, z1, radius, armor, 40, .02)
        ring(name + ' rim', 0, 0, z1 - .02, radius, .025, trim)
        return
    cylinder(name, 0, 0, z0, z1, radius, armor, sides, .025)
    for a in range(4):
        ang = math.pi / 4 + a * math.pi / 2
        box('Armour skirt', math.cos(ang) * radius * .82 - .07, math.cos(ang) * radius * .82 + .07,
            math.sin(ang) * radius * .82 - .07, math.sin(ang) * radius * .82 + .07, z0, z1 * .8, panel, .015)

def dish(name, x, y, z, radius, tilt, mat):
    """A parabolic bowl open towards the camera, with a feed on three struts."""
    import bmesh
    mesh = bpy.data.meshes.new(name); bm = bmesh.new(); rings, segments = 8, 40
    grid = [[bm.verts.new((radius * r / rings * math.cos(a * math.tau / segments), radius * r / rings * math.sin(a * math.tau / segments),
             .42 * radius * (r / rings) ** 2)) for a in range(segments)] for r in range(1, rings + 1)]
    centre_vert = bm.verts.new((0, 0, 0))
    for a in range(segments): bm.faces.new((centre_vert, grid[0][a], grid[0][(a + 1) % segments]))
    for r in range(rings - 1):
        for a in range(segments): bm.faces.new((grid[r][a], grid[r + 1][a], grid[r + 1][(a + 1) % segments], grid[r][(a + 1) % segments]))
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh); bpy.context.collection.objects.link(obj)
    finish(obj, name, mat)
    shell = obj.modifiers.new('Dish shell', 'SOLIDIFY'); shell.thickness = .03
    obj.location = G(x, y, z)
    # Face the camera (Blender +X +Y) and tip up.
    obj.rotation_euler = (math.radians(-tilt), math.radians(tilt), 0)
    horn = cylinder(name + ' feed', 0, 0, 0, .12, .04, dark, 12)
    horn.parent = obj; horn.location = (0, 0, radius * .62)
    return obj

def build_base():
    foundation()
    top = hall('Command podium', -1.3, 1.3, -1.3, 1.3, .55)
    if F == 'Bastion':
        for cx, cy in ((-1.08, -1.08), (1.08, -1.08), (-1.08, 1.08), (1.08, 1.08)):
            cylinder('Corner bastion', cx, cy, .1, top + .3, .25, armor, 8, .02)
            cylinder('Bastion cap', cx, cy, top + .3, top + .37, .29, trim, 8, .015)
            lamp(cx, cy, top + .37, amber)
        kt = storey('Command keep', -1.0, .42, -1.0, .42, top, top + .78)
        window_band(-1.0, .42, -1.0, .42, top + .45, top + .58)
        bt = storey('Command bridge', -.82, .2, -.82, .2, kt, kt + .3, panel)
        window_band(-.82, .2, -.82, .2, kt + .1, kt + .22)
        # Main battery on the podium's front corner: the core fires its own heavy gun.
        box('Gun casemate', .55, 1.05, .55, 1.05, top, top + .26, panel, .03)
        horizontal_cylinder('Core gun', .9, 1.62, .8, top + .15, .065, steel, 'x')
        box('Gun mantlet', .98, 1.1, .7, .9, top + .06, top + .25, trim, .015)
        cylinder('Mast', -.6, -.6, bt, bt + .95, .035, steel, 12)
        dish('Search dish', -.6, -.6, bt + .95, .28, 30, trim)
        for x in (-.2, .05):
            cylinder('Antenna', x, -.75, bt, bt + .55, .015, steel, 8)
        lamp(-.2, -.75, bt + .55, amber)
        vent_bank(.55, 1.1, -1.1, -.6, top, 2)
        cylinder('Pad', -.55, .85, top, top + .03, .3, apron, 32, .01)
        ring('Pad ring', -.55, .85, top + .03, .26, .018, hazard)
        ANCHORS['core'] = (-.3, -.3, bt)
    elif F == 'Veil':
        tapered('Command spire base', -1.0, .45, -1.0, .45, top, top + .95, .16, armor)
        box('Spire glazing', -.85, .3, .25, .29, top + .45, top + .62, glass, .0)
        box('Spire side glazing', .25, .29, -.85, .3, top + .45, top + .62, glass, .0)
        box('Spire light', -.86, .31, .2, .23, top + .3, top + .33, light, .0)
        st = top + .95
        tapered('Command crown', -.72, .17, -.72, .17, st, st + .32, .12, panel)
        cylinder('Sensor needle', -.28, -.28, st + .32, st + 1.15, .05, steel, 12, .005, top=.012)
        lamp(-.28, -.28, st + 1.15, light)
        cylinder('Sensor drum', .82, -.8, top, top + .3, .2, panel, 24, .015)
        ring('Drum light', .82, -.8, top + .2, .2, .02, light)
        box('Gun cradle', .55, 1.05, .6, 1.0, top, top + .2, panel, .02)
        for dy in (-.07, .07):
            horizontal_cylinder('Rail', .85, 1.55, .8 + dy, top + .14, .028, steel, 'x')
        cylinder('Pad', -.55, .85, top, top + .03, .32, apron, 32, .01)
        ring('Pad light', -.55, .85, top + .035, .28, .015, light)
        ANCHORS['core'] = (-.28, -.28, st + .32)
    else:
        cylinder('Resonance dome base', -.3, -.3, top, top + .32, .82, panel, 48, .02)
        cylinder('Resonance dome', -.3, -.3, top + .32, top + .92, .78, armor, 48, .02, top=.32)
        for i, z in enumerate((top + .42, top + .62, top + .8)):
            ring('Dome ring', -.3, -.3, z, .74 - i * .17, .03, light if i == 1 else trim)
        cylinder('Crown', -.3, -.3, top + .92, top + 1.15, .3, trim, 32, .015, top=.12)
        cylinder('Crown core', -.3, -.3, top + 1.15, top + 1.3, .1, light, 24, .005)
        for cx, cy in ((-1.08, 1.0), (1.0, -1.08), (1.02, 1.02)):
            cylinder('Pylon', cx, cy, top, top + .62, .1, armor, 20)
            cylinder('Pylon cap', cx, cy, top + .62, top + .7, .14, light, 20, .01)
        box('Lens cradle', .55, 1.05, .45, .85, top, top + .18, trim, .02)
        horizontal_cylinder('Lens emitter', .85, 1.45, .65, top + .14, .05, dark, 'x')
        ring('Lens ring', 1.3, .65, top + .14, .08, .02, light)
        ANCHORS['core'] = (-.3, -.3, top + 1.3)

def turret_head():
    """The rotating gun, modelled with its barrel along game +X about the pivot (0, 0, pivot z). A single-cell
    defence would read as a pebble at its footprint's size, so the head overhangs the pad the way a gun does."""
    z = ANCHORS['head'][2]
    before = set(bpy.data.objects)
    if F == 'Veil':
        tapered('Head housing', -.34, .26, -.24, .24, z, z + .26, .07, armor)
        box('Head cap', -.26, .18, -.16, .16, z + .26, z + .285, roofing, .0)
        for dy in (-.1, .1):
            horizontal_cylinder('Rail', .12, 1.12, dy, z + .14, .036, steel, 'x')
            box('Rail shroud', .12, .62, dy - .045, dy + .045, z + .07, z + .21, panel, .012)
        box('Sensor', -.16, .02, -.26, -.22, z + .13, z + .2, light, .0)
        box('Team stripe', -.3, .2, .225, .245, z + .17, z + .2, trim, .0)
        muzzle = (1.12, 0, z + .14)
    elif F == 'Resonance':
        cylinder('Head housing', 0, 0, z, z + .22, .35, armor, 48, .025)
        cylinder('Head crown', 0, 0, z + .22, z + .27, .26, roofing, 40, .015)
        ring('Housing ring', 0, 0, z + .2, .33, .03, light)
        box('Lens arm', .2, .65, -.08, .08, z + .06, z + .18, trim, .012)
        horizontal_cylinder('Lens barrel', .58, 1.05, 0, z + .13, .05, dark, 'x')
        bpy.ops.mesh.primitive_torus_add(major_radius=.12, minor_radius=.032, major_segments=32, minor_segments=8, location=G(.66, 0, z + .13))
        lens = finish(bpy.context.object, 'Lens ring', light); lens.rotation_euler[0] = math.pi / 2
        muzzle = (1.05, 0, z + .13)
    else:
        box('Head housing', -.4, .26, -.29, .29, z, z + .28, armor, .04)
        box('Head roof', -.35, .21, -.24, .24, z + .28, z + .315, roofing, .0)
        box('Side armour', -.36, .2, .28, .33, z + .03, z + .22, panel, .015)
        box('Mantlet', .2, .38, -.15, .15, z + .04, z + .25, trim, .025)
        horizontal_cylinder('Barrel', .36, 1.22, 0, z + .15, .062, steel, 'x')
        horizontal_cylinder('Muzzle brake', 1.08, 1.22, 0, z + .15, .085, dark, 'x')
        for dy in (-.15, .0, .15):
            box('Vent', -.32, -.14, dy - .04, dy + .04, z + .315, z + .335, dark, .0)
        muzzle = (1.22, 0, z + .15)
    HEAD_PARTS.extend(o for o in bpy.data.objects if o not in before)
    ANCHORS['muzzle'] = muzzle

def build_turret():
    foundation()
    pedestal('Gun pedestal', .46, .1, .4)
    ring('Traverse ring', 0, 0, .41, .33, .035, dark)
    if F == 'Bastion':
        for a in range(4):
            ang = a * math.pi / 2
            box('Ammo locker', math.cos(ang) * .36 - .06, math.cos(ang) * .36 + .06, math.sin(ang) * .36 - .06, math.sin(ang) * .36 + .06, .4, .47, panel, .01)
    elif F == 'Resonance':
        for a in range(3):
            ang = a * math.tau / 3
            lamp(math.cos(ang) * .4, math.sin(ang) * .4, .4, light)
    else:
        ring('Pedestal light', 0, 0, .3, .43, .015, light)
    ANCHORS['head'] = (0, 0, .44)
    turret_head()

def build_sentinel():
    foundation()
    pedestal('AA pedestal', .46, .1, .34)
    cylinder('Traverse post', 0, 0, .3, .55, .18, dark, 24)
    cylinder('Carriage', 0, 0, .55, .78, .33, armor, 32, .02)
    if F == 'Bastion':
        box('Gun yoke', -.25, .25, -.25, .25, .78, 1.0, panel, .025)
        for dx in (-.14, .14):
            for dy in (-.14, .14):
                cylinder('Autocannon', dx, dy, 1.0, 1.75, .045, steel, 14)
                cylinder('Barrel shroud', dx, dy, 1.0, 1.32, .075, dark, 16)
        cylinder('Search radar mast', -.25, -.25, .78, 1.25, .02, steel, 8)
        cylinder('Search radar', -.25, -.25, 1.25, 1.3, .16, dark, 24, .005)
        ANCHORS['weapon'] = (0, 0, 1.72)
    elif F == 'Veil':
        tapered('Rail housing', -.26, .26, -.26, .26, .78, 1.08, .06, panel)
        for a in range(4):
            ang = a * math.pi / 2
            cylinder('Rail gun', math.cos(ang) * .15, math.sin(ang) * .15, 1.08, 1.85, .045, steel, 12)
        cylinder('Rail collar', 0, 0, 1.45, 1.52, .22, panel, 24, .01)
        cylinder('Sensor drum', 0, 0, 1.85, 1.98, .16, dark, 24, .01)
        ring('Drum light', 0, 0, 1.92, .12, .012, light)
        ANCHORS['weapon'] = (0, 0, 1.9)
    else:
        ring('Focus ring', 0, 0, .85, .27, .05, armor)
        cylinder('Signal column', 0, 0, .78, 1.55, .13, armor, 24)
        for a in range(4):
            ang = a * math.pi / 2 + math.pi / 4
            cylinder('Beam emitter', math.cos(ang) * .23, math.sin(ang) * .23, .85, 1.6, .05, light, 14)
        cylinder('Core cap', 0, 0, 1.55, 1.63, .2, trim, 24, .01)
        ANCHORS['weapon'] = (0, 0, 1.65)

def build_aegis():
    foundation()
    pedestal('Launcher pedestal', .46, .1, .34)
    cylinder('Traverse ring', 0, 0, .3, .4, .3, dark, 32)
    if F == 'Bastion':
        box('Cell block', -.28, .28, -.28, .28, .4, .78, armor, .03)
        for dx in (-.13, .13):
            for dy in (-.13, .13):
                box('Interceptor cell', dx - .1, dx + .1, dy - .1, dy + .1, .78, .84, trim, .01)
                cylinder('Cell mouth', dx, dy, .84, .86, .065, dark, 16, .0)
        box('Tracker head', .28, .4, -.1, .1, .5, .7, glass, .015)
        ANCHORS['weapon'] = (0, 0, .86)
    elif F == 'Veil':
        tapered('Angled cell block', -.3, .3, -.27, .27, .4, .8, .06, armor)
        for dx in (-.1, .1):
            for dy in (-.1, .1):
                cylinder('Launch tube', dx, dy, .8, .86, .07, steel, 16, .005)
                cylinder('Tube mouth', dx, dy, .86, .87, .05, dark, 16, .0)
        box('Phased array', .3, .36, -.15, .15, .5, .74, glass, .0)
        ANCHORS['weapon'] = (0, 0, .87)
    else:
        ring('Emitter ring', 0, 0, .55, .3, .06, armor)
        cylinder('Interceptor core', 0, 0, .4, .86, .13, light, 24)
        for a in range(4):
            ang = a * math.pi / 2
            box('Launch vane', math.cos(ang) * .3 - .05, math.cos(ang) * .3 + .05, math.sin(ang) * .3 - .05, math.sin(ang) * .3 + .05, .4, .8, armor, .015)
        ANCHORS['weapon'] = (0, 0, .86)

def build_photon_array():
    foundation()
    # A low deck over the cross with the battery on the centre cell; the emitters face the battlefield (+X).
    for (x0, x1, y0, y1) in ((-1.3, 1.3, -.34, .34), (-.34, .34, -1.3, 1.3)):
        box('Battery deck', x0, x1, y0, y1, .1, .26, panel, .02)
    for (x, y) in ((-1.05, 0), (1.05, 0), (0, -1.05), (0, 1.05)):
        box('Capacitor', x - .18, x + .18, y - .18, y + .18, .26, .5, armor if F != 'Resonance' else trim, .02)
        lamp(x, y, .5, light)
    cylinder('Turntable', 0, 0, .26, .42, .44, dark, 40, .015)
    if F == 'Bastion':
        box('Emitter housing', -.36, .36, -.36, .36, .42, .92, armor, .04)
        for dy in (-.18, .18):
            horizontal_cylinder('Photon prong', .2, 1.05, dy, .78, .06, steel, 'x')
            horizontal_cylinder('Prong aperture', 1.0, 1.08, dy, .78, .085, light, 'x')
        box('Charge capacitor', -.34, -.06, -.3, .3, .92, 1.12, dark, .02)
        ANCHORS['weapon'] = (1.08, 0, .78)
    elif F == 'Veil':
        tapered('Angled housing', -.38, .38, -.34, .34, .42, .95, .1, armor)
        for dy in (-.12, .12):
            box('Focus rail', .1, 1.05, dy - .04, dy + .04, .74, .82, trim, .01)
            horizontal_cylinder('Emitter lens', 1.0, 1.08, dy, .78, .07, light, 'x')
        box('Sight block', -.3, -.05, -.18, .18, .95, 1.08, glass, .01)
        ANCHORS['weapon'] = (1.08, 0, .78)
    else:
        ring('Photon ring', 0, 0, .6, .38, .08, armor)
        ring('Induction rail', 0, 0, .52, .3, .025, light)
        for dy in (-.15, .15):
            horizontal_cylinder('Photon lance', -.2, 1.05, dy, .75, .055, armor, 'x')
            for x in (.2, .5, .8):
                ring('Lance ring', x, dy, .75, .07, .015, trim)
            horizontal_cylinder('Lance aperture', 1.0, 1.08, dy, .75, .045, light, 'x')
        ANCHORS['weapon'] = (1.08, 0, .75)

def build_chrono_chamber():
    foundation()
    for (x0, x1, y0, y1) in ((-1.3, 1.3, -.34, .34), (-.34, .34, -1.3, 1.3)):
        tapered('Chamber deck', x0, x1, y0, y1, .1, .28, .05, panel)
    for dy in (-1, 1):
        box('Gate footing', -.25, .25, dy * 1.05 - .2, dy * 1.05 + .2, .28, .45, dark, .02)
        tapered('Gate pylon', -.16, .16, dy * .95 - .14, dy * .95 + .14, .45, 1.85, .04, armor)
        box('Pylon cap', -.2, .2, dy * .95 - .18, dy * .95 + .18, 1.85, 1.98, trim, .015)
        cylinder('Field coil', 0, dy * .78, .9, 1.4, .07, light, 16)
    box('Gate lintel', -.16, .16, -1.0, 1.0, 1.98, 2.12, armor, .02)
    ring('Shift ring', 0, 0, 1.15, .5, .045, trim)
    cylinder('Shift sphere', 0, 0, .85, 1.45, .28, dark, 40, .02, top=.28)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=.24, location=G(0, 0, 1.15))
    finish(bpy.context.object, 'Sphere core', light)
    for (x, y) in ((-1.05, 0), (1.05, 0)):
        box('Shift fin', x - .08, x + .08, y - .08, y + .08, .28, .7, trim, .01)
        lamp(x, y, .7, light)
    ANCHORS['core'] = (0, 0, 1.15)

def build_field_emitter():
    foundation()
    pedestal('Emitter pedestal', .46, .1, .34)
    for a in range(4):
        ang = a * math.pi / 2 + math.pi / 4
        box('Buttress', math.cos(ang) * .3 - .07, math.cos(ang) * .3 + .07, math.sin(ang) * .3 - .07, math.sin(ang) * .3 + .07, .32, .62, trim, .015)
    cylinder('Projector post', 0, 0, .32, .7, .17, dark, 24)
    cylinder('Crown', 0, 0, .7, .9, .3, armor, 8, .02, top=.24)
    ring('Emitter ring', 0, 0, .92, .28, .04, armor)
    cylinder('Emitter core', 0, 0, .9, 1.02, .15, light, 24, .005)
    for a in range(4):
        ang = a * math.pi / 2
        box('Dome arm', math.cos(ang) * .24 - .04, math.cos(ang) * .24 + .04, math.sin(ang) * .24 - .04, math.sin(ang) * .24 + .04, .9, 1.3, trim, .01)
    cylinder('Dome apex', 0, 0, 1.3, 1.4, .13, armor, 24, .01)
    cylinder('Apex lens', 0, 0, 1.4, 1.45, .08, light, 24, .0)
    ANCHORS['core'] = (0, 0, 1.45)

def build_storm_conduit():
    foundation()
    top = hall('Capacitor hall', -1.3, 1.3, -1.3, -.45, .7)
    for x in (-.9, -.3, .3, .9):
        cylinder('Capacitor', x, -.85, top, top + .4, .16, panel, 24, .015)
        ring('Capacitor band', x, -.85, top + .3, .16, .02, light)
    # Lattice mast on the open front, coil rings stepping in towards the electrode the storm leaves from.
    mx, my = .25, .35
    for (dx, dy) in ((-.22, -.22), (.22, -.22), (-.22, .22), (.22, .22)):
        cylinder('Mast leg', mx + dx, my + dy, .1, 2.35, .035, steel, 10)
    for i in range(9):
        z = .35 + i * .24
        box('Mast rung', mx - .22, mx + .22, my + .21, my + .23, z, z + .02, steel, .0)
        box('Mast side rung', mx + .21, mx + .23, my - .22, my + .22, z, z + .02, steel, .0)
    box('Mast base', mx - .35, mx + .35, my - .35, my + .35, .1, .3, panel, .02)
    for i, (z, r) in enumerate(((1.35, .42), (1.75, .34), (2.12, .26))):
        ring('Storm coil', mx, my, z, r, .045, trim if i % 2 else light)
    cylinder('Coil head', mx, my, 2.35, 2.5, .14, dark, 24, .01)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=.12, location=G(mx, my, 2.6))
    finish(bpy.context.object, 'Electrode', light)
    for (x, y) in ((-1.0, 1.0), (1.0, 1.0), (1.0, -.1)):
        cylinder('Insulator stack', x, y, .1, .7, .04, steel, 12)
        for z in (.3, .42, .54): cylinder('Insulator disc', x, y, z, z + .03, .09, trim, 16)
    box('Ground conduit', mx - .04, mx + .04, -.45, my - .35, .1, .14, light, .0)
    ANCHORS['electrode'] = (mx, my, 2.6)

def build_missile_silo():
    foundation()
    tapered('Silo pad', -1.3, 1.3, -1.3, 1.3, .1, .36, .1, armor)
    cylinder('Silo well', 0, 0, .3, .37, .5, dark, 48, .0)
    ring('Well rim', 0, 0, .37, .52, .04, hazard)
    # Blast doors slid open to either side of the well.
    for (y0, y1) in ((-1.02, -.56), (.56, 1.02)):
        box('Blast door', -.48, .48, y0, y1, .36, .45, panel, .02)
        for i in range(3):
            box('Door stripe', -.4 + i * .3, -.28 + i * .3, y0 + .06, y1 - .06, .45, .455, hazard, .0)
    box('Door rail', -.55, -.5, -1.0, 1.0, .36, .4, steel, .0)
    box('Door rail', .5, .55, -1.0, 1.0, .36, .4, steel, .0)
    # Launch gantry on the rear side and the operations block in the rear corner.
    for y in (-.6, .6):
        box('Gantry post', -.8, -.68, y - .06, y + .06, .36, 1.55, steel, .01)
    box('Gantry beam', -.82, -.66, -.66, .66, 1.5, 1.6, hazard, .01)
    box('Umbilical arm', -.74, -.2, -.04, .04, 1.2, 1.26, dark, .005)
    ot = storey('Operations block', -1.28, -.75, -1.28, -.55, .36, 1.05, panel)
    window_band(-1.28, -.75, -1.28, -.55, .78, .9)
    cylinder('Uplink', -1.0, -.9, ot, ot + .5, .02, steel, 8)
    lamp(-1.0, -.9, ot + .5, amber)
    for (x, y) in ((1.05, 1.05), (1.05, -1.05), (-1.05, 1.05)):
        lamp(x, y, .36, light)
    ANCHORS['well'] = (0, 0, .37)

def build_signal_spire():
    foundation()
    cylinder('Spire platform', 0, 0, .1, .34, 1.32, panel, 64, .03)
    ring('Platform rim', 0, 0, .33, 1.3, .03, trim)
    ring('Platform light', 0, 0, .35, 1.0, .02, light)
    for a in range(6):
        ang = a * math.tau / 6 + math.pi / 6
        x, y = math.cos(ang) * 1.05, math.sin(ang) * 1.05
        cylinder('Resonator pylon', x, y, .34, .95, .08, armor, 16)
        cylinder('Pylon cap', x, y, .95, 1.02, .11, light, 16, .01)
    cylinder('Spire root', 0, 0, .34, .7, .42, armor, 40, .02, top=.3)
    cylinder('Spire', 0, 0, .7, 2.45, .3, armor, 40, .02, top=.09)
    for i, (z, r) in enumerate(((1.05, .36), (1.5, .28), (1.92, .2), (2.25, .13))):
        ring('Resonance ring', 0, 0, z, r, .035 - i * .004, light if i % 2 == 0 else trim)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=.11, location=G(0, 0, 2.58))
    finish(bpy.context.object, 'Emitter', light)
    ANCHORS['emitter'] = (0, 0, 2.58)

def build_radar():
    foundation()
    top = hall('Equipment block', -1.36, .36, -1.36, -.5, .62)
    for x in (-1.0, -.4):
        box('Cooling louvre', x - .18, x + .18, -.52, -.49, .25, .5, dark, .0)
    mx, my = -.25, .0
    box('Mast footing', mx - .2, mx + .2, my - .2, my + .2, .1, .26, panel, .02)
    cylinder('Mast', mx, my, .26, 1.3, .06, dark, 16)
    cylinder('Bearing', mx, my, 1.3, 1.4, .12, trim, 24, .01)
    radius = .5 if F == 'Bastion' else .44 if F == 'Veil' else .48
    dish('Search dish', mx, my, 1.42, radius, 32, trim if F != 'Veil' else armor)
    if F == 'Veil':
        for x in (-1.1, -.7):
            box('Phased panel', x - .15, x + .15, -1.2, -.95, top, top + .35, glass, .01)
    elif F == 'Resonance':
        ring('Signal ring', -.8, -.95, top + .12, .25, .03, light)
    else:
        box('Antenna array', -1.25, -1.2, -1.25, -.7, top, top + .45, dark, .005)
    lamp(-1.2, -.6, top, amber)
    ANCHORS['beacon'] = (mx, my, 1.62)

{'DroneBay': build_drone_bay, 'Factory': build_factory, 'Barracks': build_barracks, 'Refinery': build_refinery, 'PowerPlant': build_power_plant,
 'Base': build_base, 'Turret': build_turret, 'Sentinel': build_sentinel, 'Aegis': build_aegis, 'PhotonArray': build_photon_array,
 'Radar': build_radar, 'StormConduit': build_storm_conduit, 'MissileSilo': build_missile_silo, 'SignalSpire': build_signal_spire,
 'ChronoChamber': build_chrono_chamber, 'FieldEmitter': build_field_emitter}[args.kind]()

# Shadow catcher: the transparent sprite keeps the building's cast and contact shadow.
bpy.ops.mesh.primitive_plane_add(size=1, location=G(centre[0], centre[1], 0))
catcher = bpy.context.object
catcher.dimensions = ((max_y - min_y) + 3, (max_x - min_x) + 3, 0)
catcher.is_shadow_catcher = True

scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
if args.device == 'GPU':
    cycles_prefs = bpy.context.preferences.addons['cycles'].preferences
    cycles_prefs.compute_device_type = 'METAL'; cycles_prefs.get_devices()
    for device in cycles_prefs.devices: device.use = device.type == 'METAL'
    if not any(d.use for d in cycles_prefs.devices): raise RuntimeError('No Metal device for --device GPU')
    scene.cycles.device = 'GPU'
scene.cycles.samples = args.samples
scene.cycles.use_denoising = True
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.world.color = (.25, .25, .25)
scene.view_settings.view_transform = lighting['viewTransform']
for name, pos, power, size in [('Key', (-3, -4, 7), lighting['keyEnergy'], 5), ('Fill', (4, 1, 5), lighting['fillEnergy'], 4)]:
    data = bpy.data.lights.new(name, 'AREA'); data.energy = power * 1.3; data.shape = 'DISK'; data.size = size
    obj = bpy.data.objects.new(name, data); scene.collection.objects.link(obj)
    obj.location = Vector(pos) + G(centre[0], centre[1], 0)
    obj.rotation_euler = (G(centre[0], centre[1], 0) - obj.location).to_track_quat('-Z', 'Y').to_euler()

# The units' dimetric camera, centred on the footprint. Logical pixels per orthographic unit follow from the
# game projection: one cell along +X is 21 logical pixels across, which is cos(45°) orthographic units.
LOGICAL_PER_UNIT = 21 / math.sqrt(.5)
span = (max_x - min_x) + (max_y - min_y)
top_z = max((o.matrix_world @ Vector(c)).z for o in scene.objects if o.type == 'MESH' and o != catcher for c in o.bound_box)
ortho = max(span * math.sqrt(.5) + 1.2, span * math.sqrt(.5) * .57 + top_z * .83 + 1.2)
data = bpy.data.cameras.new('Dimetric camera'); data.type = 'ORTHO'; data.ortho_scale = ortho
camera = bpy.data.objects.new('Camera', data); scene.collection.objects.link(camera)
look = G(centre[0], centre[1], top_z * .3)
camera.location = look + Vector((8, 8, math.sqrt(128) * math.tan(math.asin(.57))))
camera.rotation_euler = (look - camera.location).to_track_quat('-Z', 'Y').to_euler()
scene.camera = camera
size = int(math.ceil(ortho * LOGICAL_PER_UNIT * args.scale))
scene.render.resolution_x = scene.render.resolution_y = size
scene.render.resolution_percentage = 100
bpy.context.view_layer.update()  # camera matrices are stale until the view layer updates

def pixel(point):
    v = world_to_camera_view(scene, camera, point)
    return Vector((v.x * size, (1 - v.y) * size))
step_x = (pixel(G(1, 0, 0)) - pixel(G(0, 0, 0))) / args.scale
step_y = (pixel(G(0, 1, 0)) - pixel(G(0, 0, 0))) / args.scale
if (step_x - Vector((21, 12))).length > .8 or (step_y - Vector((-21, 12))).length > .8:
    raise ValueError(f'Projection mismatch: +X {tuple(step_x)}, +Y {tuple(step_y)}')

bpy.context.preferences.filepaths.save_version = 0
source_dir = output / 'Source'; source_dir.mkdir(exist_ok=True); (source_dir / '.gdignore').touch()
bpy.ops.wm.save_as_mainfile(filepath=str(source_dir / 'shaped-source-v1.blend'))

scratch = root / '.build-cache' / 'building-render' / args.faction / args.kind
scratch.mkdir(parents=True, exist_ok=True)
# The turret's head is live (it turns to its target), so the body sprite is rendered without it.
for obj in HEAD_PARTS: obj.hide_render = True
scene.render.filepath = str(scratch / 'full.png')
bpy.ops.render.render(write_still=True)

import numpy as np
frame = bpy.data.images.load(scene.render.filepath, check_existing=False)
pixels = np.array(frame.pixels[:], dtype=np.float32).reshape(size, size, 4)[::-1]  # top-down rows
alpha = pixels[:, :, 3]
ys, xs = np.nonzero(alpha > .004)
if len(xs) == 0:
    raise ValueError('render produced no visible pixels')
pad = int(2 * args.scale)
x0 = max(0, xs.min() - pad); x1 = min(size, xs.max() + 1 + pad)
y0 = max(0, ys.min() - pad); y1 = min(size, ys.max() + 1 + pad)
# Whole logical pixels, so the sprite maps to an integer rectangle at zoom 1.
step = int(args.scale)
x1 = x0 + int(math.ceil((x1 - x0) / step)) * step; y1 = y0 + int(math.ceil((y1 - y0) / step)) * step
crop = np.zeros((y1 - y0, x1 - x0, 4), dtype=np.float32)
src = pixels[y0:min(y1, size), x0:min(x1, size)]
crop[:src.shape[0], :src.shape[1]] = src
out = bpy.data.images.new('shaped', width=crop.shape[1], height=crop.shape[0], alpha=True)
out.alpha_mode = 'STRAIGHT'
out.pixels[:] = crop[::-1].ravel()
out.filepath_raw = str(output / 'shaped-v1.png'); out.file_format = 'PNG'; out.save()
ground = pixel(G(centre[0], centre[1], 0))
# The opaque body without its cast shadow: picking and health bars use it (alpha >= 0.6).
body_y, body_x = np.nonzero(crop[:, :, 3] >= .6)
(output / 'shaped-v1.json').write_text(json.dumps({
    'version': 1, 'faction': args.faction, 'kind': args.kind,
    'source': 'tools/render_faction_buildings.py', 'renderer': 'Blender Cycles ' + args.device, 'samples': args.samples,
    'footprint': cells, 'footprintCentre': list(centre),
    'pixelsPerLogical': args.scale,
    'logicalSize': [crop.shape[1] / args.scale, crop.shape[0] / args.scale],
    # Where the footprint centre meets the ground, in logical pixels from the sprite's top-left corner.
    'groundPivot': [(ground.x - x0) / args.scale, (ground.y - y0) / args.scale],
    'bodyRect': [round(float(body_x.min()) / args.scale, 2), round(float(body_y.min()) / args.scale, 2),
                 round(float(body_x.max() + 1 - body_x.min()) / args.scale, 2), round(float(body_y.max() + 1 - body_y.min()) / args.scale, 2)],
    # Live-state points (muzzles, charge glows, the warhead well) in logical pixels from the ground pivot.
    **({'anchors': {name: [round((pixel(G(*point)) - ground).x / args.scale, 2), round((pixel(G(*point)) - ground).y / args.scale, 2)]
                    for name, point in sorted(ANCHORS.items())}} if ANCHORS else {}),
}, indent=2) + '\n')
print(f'BUILDING_RENDER_OK {args.faction} {args.kind} {crop.shape[1]}x{crop.shape[0]}', flush=True)

if HEAD_PARTS:
    # Rotating turret head: one frame per heading in the units' direction-atlas layout (DirectionalAtlas), centred
    # on the head pivot, with the projected muzzle recorded for every heading. Game heading theta turns from +X
    # towards +Y; game X/Y are Blender Y/X, so the same turn is -theta about Blender Z (asserted below).
    from mathutils import Matrix
    pivot = G(*ANCHORS['head'])
    head_root = bpy.data.objects.new('Head pivot', None); scene.collection.objects.link(head_root)
    head_root.location = pivot
    bpy.context.view_layer.update()
    for obj in HEAD_PARTS:
        world = obj.matrix_world.copy(); obj.parent = head_root; obj.matrix_world = world
    for obj in scene.objects:
        if obj.type == 'MESH': obj.hide_render = obj not in HEAD_PARTS
    frame_px = 64 * int(args.scale)
    logical = frame_px / args.scale
    head_data = bpy.data.cameras.new('Head camera'); head_data.type = 'ORTHO'; head_data.ortho_scale = logical / LOGICAL_PER_UNIT
    head_camera = bpy.data.objects.new('Head camera', head_data); scene.collection.objects.link(head_camera)
    head_camera.location = pivot + Vector((8, 8, math.sqrt(128) * math.tan(math.asin(.57))))
    head_camera.rotation_euler = (pivot - head_camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = head_camera
    scene.render.resolution_x = scene.render.resolution_y = frame_px
    bpy.context.view_layer.update()
    centre_view = world_to_camera_view(scene, head_camera, pivot)
    if abs(centre_view.x - .5) > 1e-4 or abs(centre_view.y - .5) > 1e-4:
        raise ValueError('head camera is not centred on the pivot')
    mx, my, mz = (ANCHORS['muzzle'][i] - ANCHORS['head'][i] for i in range(3))
    count = args.head_directions; columns = 8; rows = math.ceil(count / columns)
    atlas = np.zeros((rows * frame_px, columns * frame_px, 4), dtype=np.float32)
    muzzles = []
    head_scratch = scratch / 'head'; head_scratch.mkdir(exist_ok=True)
    for direction in range(count):
        theta = direction * math.tau / count
        head_root.rotation_euler[2] = -theta
        bpy.context.view_layer.update()
        tip = head_root.matrix_world @ (Matrix.Translation(-pivot) @ G(*ANCHORS['muzzle']))
        expected = G(ANCHORS['head'][0] + mx * math.cos(theta) - my * math.sin(theta),
                     ANCHORS['head'][1] + mx * math.sin(theta) + my * math.cos(theta), ANCHORS['head'][2] + mz)
        if (tip - expected).length > 1e-4:
            raise ValueError(f'head rotation does not follow the game heading at direction {direction}')
        view = world_to_camera_view(scene, head_camera, tip)
        muzzles.append([round((view.x - .5) * logical, 3), round((.5 - view.y) * logical, 3)])
        scene.render.filepath = str(head_scratch / f'head-{direction:02}.png')
        bpy.ops.render.render(write_still=True)
        image = bpy.data.images.load(scene.render.filepath, check_existing=False)
        rgba = np.array(image.pixels[:], dtype=np.float32).reshape(frame_px, frame_px, 4)
        bpy.data.images.remove(image)
        # Blender rows are bottom-up; atlas row zero (directions 0..columns-1) is the top of the PNG.
        col = direction % columns; row = rows - 1 - direction // columns
        atlas[row * frame_px:(row + 1) * frame_px, col * frame_px:(col + 1) * frame_px] = rgba
    head_dir = output / 'Head'; head_dir.mkdir(exist_ok=True)
    out = bpy.data.images.new('head atlas', width=columns * frame_px, height=rows * frame_px, alpha=True)
    out.alpha_mode = 'STRAIGHT'; out.pixels[:] = atlas.ravel()
    out.filepath_raw = str(head_dir / 'body-atlas-v1.png'); out.file_format = 'PNG'; out.save()
    bpy.ops.wm.save_as_mainfile(filepath=str(source_dir / 'turret-head-source-v1.blend'))
    (head_dir / 'atlas-v1.json').write_text(json.dumps({
        'version': 1, 'faction': args.faction, 'unit': 'TurretHead', 'directions': count, 'columns': columns, 'rows': rows,
        'framePixels': frame_px, 'logicalFrameSize': logical, 'pivot': [.5, .5],
        'angleZero': 'world +X', 'rotation': 'positive world XY', 'projectionYRatio': .57,
        'source': 'tools/render_faction_buildings.py', 'renderer': 'Blender Cycles ' + args.device, 'samples': args.samples,
        'layers': ['body-atlas-v1.png'], 'muzzleModel': list(ANCHORS['muzzle']), 'muzzleOffsets': muzzles,
    }, indent=2) + '\n')
    print(f'TURRET_HEAD_OK {args.faction} {count}', flush=True)
