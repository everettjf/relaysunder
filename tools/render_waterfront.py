# Bake the waterfront buildings from the editable landscape library. The saved
# orthographic camera, world pivot and lighting also belong to the runtime atlas.
# Blender --background Assets/Terrain/Landscape/Source/buildings.blend --python
# tools/render_waterfront.py -- OUTPUT_DIRECTORY. Only the specified output is written.
import sys
from pathlib import Path

import bpy
import numpy as np

out = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
out.mkdir(parents=True, exist_ok=True)
scene = bpy.context.scene


def finish(name, color, metallic=0):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1)
    material.use_nodes = True
    shader = material.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Metallic'].default_value = metallic
    shader.inputs['Roughness'].default_value = .53
    return material


def box(name, center, dimensions, material):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    part = bpy.context.object
    part.name = name
    part.dimensions = dimensions
    part.data.materials.append(material)
    return part


def hip_roof(width, depth, y, eave, rise, material):
    ridge = width * .53
    vertices = [(-width,y-depth,eave),(width,y-depth,eave),(width,y+depth,eave),
                (-width,y+depth,eave),(-ridge,y,eave+rise),(ridge,y,eave+rise)]
    mesh = bpy.data.meshes.new('Four pitched roof faces')
    mesh.from_pydata(vertices, [], [(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4)])
    mesh.materials.append(material)
    part = bpy.data.objects.new('Hip roof',mesh)
    scene.collection.objects.link(part)


tile = finish('Fired clay roof', (.40,.105,.045))
copper = finish('Patinated sheet copper', (.085,.26,.22),.35)
cream = finish('Limestone trim', (.75,.64,.43))
glass = finish('Harbour glazing', (.055,.16,.19),.28)
canvas = finish('Striped marine canvas', (.055,.24,.29))
frames = [('Building-2-v1-3x3-dry','market'),('Building-0-v0-2x2-dry','residence'),
          ('Building-3-v1-2x2-dry','port'),('Building-2-v1-3x3-dry','quay-market')]
for mesh in scene.objects:
    if mesh.type == 'MESH':
        mesh.hide_render = True

for index,(source,role) in enumerate(frames):
    model = bpy.data.objects[source]
    model.hide_render = False
    original = set(scene.objects)
    if role in ('market', 'quay-market'):
        hip_roof(1.18,.86,-.36,3.32,.87,tile)
        for x in [-.68, .68]:
            box('Dormer', (x,.11,3.67), (.31,.32,.42),cream)
            box('Dormer window', (x,.28,3.66), (.19,.028,.23),glass)
            box('Dormer cornice',(x,.12,3.89),(.38,.40,.055),copper)
        for x in [-.78,0,.78]:
            box('Street arcade canopy',(x,.67,.80),(.62,.52,.085),canvas)
            for offset in [-.20,0,.20]:
                box('Woven canopy stripe',(x+offset,.67,.848),(.07,.53,.015),cream)
        if role == 'quay-market':
            # The south-east towers cover the street doors in the fixed game
            # projection. Open the market onto its paved quay-side forecourt.
            box('Entrance wing', (1.75,-.94,.81), (1.34,1.30,1.58),cream)
            box('Double glass door', (2.44,-.94,.77), (.05,1.03,1.22),glass)
            box('Door stile', (2.48,-.94,.77), (.05,.055,1.22),copper)
            box('Entrance landing', (2.66,-.94,.15), (.51,1.49,.30),cream)
            box('Middle step', (3.03,-.94,.095), (.24,1.55,.19),cream)
            box('Bottom step', (3.28,-.94,.045), (.26,1.61,.09),cream)
            box('Entrance mat', (2.73,-.94,.31), (.33,1.02,.022),tile)
            box('Entrance canopy', (2.05,-.94,1.68), (1.92,1.68,.15),tile)
            for i in range(4):
                box('Canvas band', (2.05,-1.55+i*.40,1.765), (1.91,.14,.025),cream)
            for y in (-1.67,-.21):
                box('Porch column', (2.90,y,.90), (.105,.105,1.46),cream)
    elif role == 'residence':
        hip_roof(.83,.62,-.24,2.38,.68,copper)
        box('Brick chimney',(-.44,-.33,2.92),(.18,.19,.67),tile)
        for z in [.89,1.52]:
            box('Balcony slab',(0,.41,z),(.93,.34,.075),cream)
            box('Painted balcony rail',(0,.565,z+.16),(.93,.035,.14),copper)
    else:
        box('Harbourmaster lantern base',(0,-.22,2.14),(.69,.63,.26),cream)
        box('Glazed lookout',(0,-.22,2.48),(.61,.56,.48),glass)
        for x in [-.31,0,.31]:
            box('Lookout mullion',(x,.07,2.48),(.038,.035,.50),cream)
        hip_roof(.46,.42,-.22,2.75,.37,copper)
        for x in [-.5, .5]:
            box('Quayside loading sign',(x,.38,.93),(.44,.055,.12),canvas)
    for size in [256,512]:
        scene.render.resolution_x = scene.render.resolution_y = size
        scene.render.resolution_percentage = 100
        scene.render.filepath = str(out / f'{role}-{size}.png')
        bpy.ops.render.render(write_still=True)
    model.hide_render = True
    for part in set(scene.objects) - original:
        bpy.data.objects.remove(part,do_unlink=True)

# Both market entrances share the same pivot and the existing power-of-two atlas.
for size in [256,512]:
    pixels = np.zeros((size*2,size*2,4),dtype=np.float32)
    for index,(_,role) in enumerate(frames):
        frame = bpy.data.images.load(str(out/f'{role}-{size}.png'),check_existing=False)
        row,col = divmod(index,2)
        pixels[(1-row)*size:(2-row)*size,col*size:(col+1)*size] = np.asarray(frame.pixels[:]).reshape(size,size,4)
        bpy.data.images.remove(frame)
    image = bpy.data.images.new(f'Waterfront {size}',size*2,size*2,alpha=True)
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw, image.file_format = str(out/f'waterfront-{size}.png'),'PNG'
    image.save()
print('WATERFRONT_BAKE_OK four frames at 256 and 512 pixels')
