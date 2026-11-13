# surface_detail.py — 为离线渲染的单位与建筑材质添加做旧细节（斑驳、掉漆、积尘、污渍、粗糙度变化）。
# 学习与使用：先读 weather 的 kind / env 约定，再看 Graph；由 render_faction_tanks.py 与 render_faction_buildings.py
# 在创建材质时调用，只改着色节点，不改几何、枢轴、方向数或帧契约，因此法线图集不受影响。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Procedural wear for the offline asset library (Blender Cycles shader nodes only).

A flat Principled colour reads as moulded plastic. `weather` rewires a material so that the same base colour
picks up what a used machine has: plate-to-plate value shifts, large mottling, chipped paint on exposed edges,
grime in recesses, vertical streaks, dust near the ground and uneven gloss. Everything is procedural and in
object space, so frames stay deterministic across headings and nothing has to be unwrapped or painted.

kind: 'paint' (enamel armour and panels), 'metal' (bare machined parts), 'rubber' (tracks, tyres, boots),
      'cloth' (uniforms and packs), 'masonry' (concrete and foundations), 'none' (glass and emitters: untouched).
env:  'ground' (dust rises from the ground plane), 'air' (soot instead of dust, lighter chipping),
      'sea' (waterline staining), 'structure' (heavier base dust and longer streaks).
"""
import bpy

EARTH = (.20, .15, .095)
SOOT = (.022, .021, .020)
ALGAE = (.045, .060, .038)
BARE = (.42, .42, .40)


class Graph:
    """Tiny helper around a node tree so the wiring below reads as expressions. Values may be sockets or constants."""

    def __init__(self, mat):
        self.nodes = mat.node_tree.nodes
        self.links = mat.node_tree.links

    def put(self, socket, value):
        if isinstance(value, bpy.types.NodeSocket):
            self.links.new(value, socket)
        elif isinstance(value, (tuple, list)) and len(value) == 3 and socket.type == 'RGBA':
            socket.default_value = (*value, 1)
        else:
            socket.default_value = value

    def math(self, op, a, b=None, c=None, clamp=False):
        node = self.nodes.new('ShaderNodeMath'); node.operation = op; node.use_clamp = clamp
        self.put(node.inputs[0], a)
        if b is not None: self.put(node.inputs[1], b)
        if c is not None: self.put(node.inputs[2], c)
        return node.outputs[0]

    def mix(self, factor, a, b, blend='MIX'):
        node = self.nodes.new('ShaderNodeMix'); node.data_type = 'RGBA'; node.blend_type = blend
        node.clamp_factor = True
        self.put(node.inputs[0], factor); self.put(node.inputs[6], a); self.put(node.inputs[7], b)
        return node.outputs[2]

    def noise(self, vector, scale, detail=3.0, rough=.55):
        node = self.nodes.new('ShaderNodeTexNoise')
        self.links.new(vector, node.inputs['Vector'])
        node.inputs['Scale'].default_value = scale
        node.inputs['Detail'].default_value = detail
        node.inputs['Roughness'].default_value = rough
        return node.outputs['Fac']

    def band(self, value, low, high):
        """Smooth 0..1 ramp of `value` between low and high."""
        node = self.nodes.new('ShaderNodeMapRange'); node.interpolation_type = 'SMOOTHSTEP'
        self.put(node.inputs['Value'], value)
        node.inputs['From Min'].default_value = low; node.inputs['From Max'].default_value = high
        return node.outputs['Result']

    def scaled(self, vector, scale):
        node = self.nodes.new('ShaderNodeMapping'); node.inputs['Scale'].default_value = scale
        self.links.new(vector, node.inputs['Vector'])
        return node.outputs['Vector']


def weather(mat, color, kind='paint', env='ground', strength=1.0):
    """Rewire `mat` (a fresh Principled material of `color`) with procedural wear. Returns the material."""
    if kind == 'none':
        return mat
    g = Graph(mat)
    bsdf = g.nodes.get('Principled BSDF')
    rough = bsdf.inputs['Roughness'].default_value
    metal = bsdf.inputs['Metallic'].default_value
    coords = g.nodes.new('ShaderNodeTexCoord').outputs['Object']
    geometry = g.nodes.new('ShaderNodeNewGeometry')
    info = g.nodes.new('ShaderNodeObjectInfo')
    separate = g.nodes.new('ShaderNodeSeparateXYZ'); g.links.new(geometry.outputs['Position'], separate.inputs[0])
    height = separate.outputs['Z']
    normal_z = g.nodes.new('ShaderNodeSeparateXYZ'); g.links.new(geometry.outputs['Normal'], normal_z.inputs[0])
    facing_up = normal_z.outputs['Z']

    # Plate-to-plate value: every separately built part gets its own slight shade, as panels from different
    # batches do. Then two octaves of mottling so no surface is one flat value.
    plate = g.math('MULTIPLY_ADD', info.outputs['Random'], .34 * strength, 1 - .17 * strength)
    base = g.mix(1.0, color, plate, 'MULTIPLY')
    mottle = g.band(g.noise(coords, 2.3, 4.0), .30, .72)
    base = g.mix(g.math('MULTIPLY', mottle, .46 * strength), base, tuple(c * .50 for c in color))
    fine = g.band(g.noise(coords, 11.0, 5.0), .35, .75)
    lift = tuple(min(1, c * 1.35 + .02) for c in color)
    base = g.mix(g.math('MULTIPLY', fine, .24 * strength), base, lift)

    # Recess grime: ambient occlusion picks out joints and the undersides of fittings.
    occlusion = g.nodes.new('ShaderNodeAmbientOcclusion')
    occlusion.inputs['Distance'].default_value = .30; occlusion.samples = 6
    cavity = g.math('SUBTRACT', 1.0, g.band(occlusion.outputs['AO'], .42, .96))
    grime_colour = SOOT if env == 'air' else ALGAE if env == 'sea' else EARTH
    grime_break = g.band(g.noise(coords, 6.0, 4.0), .15, .85)
    grime = g.math('MULTIPLY', g.math('MULTIPLY', cavity, g.math('MULTIPLY_ADD', grime_break, .5, .5)),
                   (.85 if kind != 'cloth' else .55) * strength, clamp=True)
    base = g.mix(grime, base, tuple(c * .55 for c in grime_colour))

    # Vertical streaks: noise stretched along Z, only on faces that are not horizontal.
    if kind in ('paint', 'metal', 'masonry'):
        stretch = g.scaled(coords, (9.0, 9.0, .55 if env != 'structure' else .30))
        streak = g.band(g.noise(stretch, 1.0, 2.0), .52, .80)
        wall = g.math('SUBTRACT', 1.0, g.math('ABSOLUTE', facing_up), clamp=True)
        base = g.mix(g.math('MULTIPLY', g.math('MULTIPLY', streak, wall), .60 * strength), base,
                     tuple(c * .30 for c in color))

    # Dust that settles from the ground up (or waterline staining), and a thinner film on upward faces.
    if env != 'air':
        reach = {'ground': .78, 'sea': .42, 'structure': .70}[env]
        low = g.math('SUBTRACT', 1.0, g.band(height, .04, reach))
        patch = g.math('MULTIPLY_ADD', g.band(g.noise(coords, 4.0, 4.0), .2, .8), .55, .45)
        amount = {'paint': .62, 'metal': .55, 'rubber': .80, 'cloth': .45, 'masonry': .50}[kind]
        base = g.mix(g.math('MULTIPLY', g.math('MULTIPLY', low, patch), amount * strength, clamp=True), base, grime_colour)
        film = g.math('MULTIPLY', g.band(facing_up, .55, 1.0), g.band(g.noise(coords, 3.1, 3.0), .35, .80))
        base = g.mix(g.math('MULTIPLY', film, (.09 if kind != 'rubber' else .30) * strength), base,
                     tuple(min(1, c * 1.9 + .05) for c in grime_colour))

    roughness = g.math('MULTIPLY_ADD', g.noise(coords, 7.0, 4.0), .34 * strength, rough - .12 * strength, clamp=True)
    metallic = metal

    # Chipped edges: the bevel shader bends the normal only near sharp edges, so its deviation from the true
    # normal is an edge mask. Broken up by noise, it exposes primer on paint and bright wear on bare metal.
    if kind in ('paint', 'metal', 'masonry'):
        bevel = g.nodes.new('ShaderNodeBevel'); bevel.samples = 4
        bevel.inputs['Radius'].default_value = .07 if kind != 'masonry' else .09
        dot = g.nodes.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'
        g.links.new(bevel.outputs['Normal'], dot.inputs[0]); g.links.new(geometry.outputs['Normal'], dot.inputs[1])
        edge = g.band(g.math('SUBTRACT', 1.0, dot.outputs['Value']), .004, .07)
        chips = g.band(g.noise(coords, 13.0, 5.0, .7), .43 if env != 'air' else .52, .60)
        worn = g.math('MULTIPLY', g.math('MULTIPLY', edge, g.math('MULTIPLY_ADD', chips, .92, .08)), strength, clamp=True)
        # Isolated chips away from edges, sparse.
        pits = g.math('MULTIPLY', g.band(g.noise(coords, 17.0, 4.0, .7), .66, .72), .8 * strength)
        worn = g.math('MAXIMUM', worn, pits)
        if kind == 'paint':
            base = g.mix(worn, base, BARE)
            metallic = g.math('MULTIPLY_ADD', worn, .75 - metal, metal, clamp=True)
            roughness = g.math('MULTIPLY_ADD', worn, -.12, roughness, clamp=True)
        elif kind == 'metal':
            base = g.mix(g.math('MULTIPLY', worn, .7), base, tuple(min(1, c * 2.1 + .08) for c in color))
        else:
            base = g.mix(g.math('MULTIPLY', worn, .6), base, tuple(min(1, c * 1.5 + .05) for c in color))

    g.links.new(base, bsdf.inputs['Base Color'])
    g.put(bsdf.inputs['Roughness'], roughness)
    g.put(bsdf.inputs['Metallic'], metallic)

    # Surface relief: cast texture on armour, weave on cloth, coarse grain on rubber and concrete.
    relief_scale, relief_strength = {'paint': (55, .10), 'metal': (70, .07), 'rubber': (34, .30),
                                     'cloth': (120, .32), 'masonry': (26, .28)}[kind]
    bump = g.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = relief_strength * strength
    bump.inputs['Distance'].default_value = .02
    g.links.new(g.noise(coords, relief_scale, 2.0), bump.inputs['Height'])
    g.links.new(bump.outputs['Normal'], bsdf.inputs['Normal'])
    mat['weathered'] = True
    return mat


def classify(name, metal, emission):
    """Default wear class for a material created by the render scripts' material() helper."""
    lower = name.lower()
    if emission or any(word in lower for word in ('glass', 'visor', 'crystal', 'flash', 'screen', 'lens', 'light')):
        return 'none'
    if any(word in lower for word in ('rubber', 'tyre', 'tire', 'boot')):
        return 'rubber'
    if any(word in lower for word in ('woven', 'cloth', 'fabric', 'canvas', 'webbing', 'skin')):
        return 'cloth'
    if any(word in lower for word in ('concrete', 'foundation', 'masonry', 'asphalt', 'stone')):
        return 'masonry'
    return 'metal' if metal >= .6 else 'paint'
