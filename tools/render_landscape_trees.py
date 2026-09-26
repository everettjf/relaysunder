# render_landscape_trees.py — 生成与战场投影一致的原创树木及积雪变体。
# 学习与使用：Blender 后台运行；模型、灯光、脚点和图集契约共同维护。
# 副作用：写入 Assets/Terrain/Landscape 的 PNG、JSON 与可编辑 blend，不使用外部素材。
"""Render deterministic tree geometry, retaining a complete editable source library."""
import json
import math
import random
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Terrain/Landscape'
OUT.mkdir(parents=True, exist_ok=True)
(OUT / 'Source').mkdir(exist_ok=True)
(OUT / 'Source/.gdignore').touch()
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 24
scene.cycles.use_denoising = True
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = 256
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'Standard'
scene.world.color = (.30, .36, .43)
scene.render.threads_mode = 'FIXED'
scene.render.threads = 4


def material(name, color, roughness=.85):
    value = bpy.data.materials.new(name)
    value.use_nodes = True
    shader = value.node_tree.nodes.get('Principled BSDF')
    # Inputs are linear values, chosen to retain deep foliage under the shared key light.
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    if name.startswith(('Leaf', 'Needle')):
        noise = value.node_tree.nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = 48
        noise.inputs['Detail'].default_value = 3
        ramp = value.node_tree.nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].color = (*[c*.55 for c in color], 1)
        ramp.color_ramp.elements[1].color = (*[c*1.35 for c in color], 1)
        bump = value.node_tree.nodes.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value = .35
        bump.inputs['Distance'].default_value = .055
        value.node_tree.links.new(noise.outputs['Fac'], ramp.inputs['Fac'])
        value.node_tree.links.new(ramp.outputs['Color'], shader.inputs['Base Color'])
        value.node_tree.links.new(noise.outputs['Fac'], bump.inputs['Height'])
        value.node_tree.links.new(bump.outputs['Normal'], shader.inputs['Normal'])
    return value


bark = material('Furrowed bark', (.12, .073, .038))
foliage = [material('Leaf tone %d' % i, (.035+i*.008, .10+i*.012, .026+i*.004)) for i in range(5)]
needles = [material('Needle tone %d' % i, (.022+i*.004, .073+i*.009, .046+i*.006)) for i in range(5)]
snow = material('Settled snow', (.72, .83, .87))
for name, pos, energy, size in [('Key', (-3, -4, 7), 600, 4), ('Sky', (4, 1, 5), 210, 5)]:
    data = bpy.data.lights.new(name, 'AREA')
    data.energy, data.shape, data.size = energy, 'DISK', size
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = pos
    obj.rotation_euler = (-obj.location).to_track_quat('-Z', 'Y').to_euler()
camera_data = bpy.data.cameras.new('Dimetric')
camera_data.type, camera_data.ortho_scale = 'ORTHO', 5.0
camera = bpy.data.objects.new('Camera', camera_data)
scene.collection.objects.link(camera)
target = Vector((0, 0, 1.3))
camera.location = Vector((8, 8, math.sqrt(128)*math.tan(math.asin(12/21)))) + target
camera.rotation_euler = (target-camera.location).to_track_quat('-Z', 'Y').to_euler()
scene.camera = camera


def branch(start, end, radius, mat):
    delta = Vector(end)-Vector(start)
    bpy.ops.mesh.primitive_cone_add(vertices=9, radius1=radius, radius2=radius*.55,
                                    depth=delta.length, location=(Vector(start)+Vector(end))*.5)
    obj = bpy.context.object
    obj.rotation_euler = delta.to_track_quat('Z', 'Y').to_euler()
    obj.data.materials.append(mat)
    return obj


def crown(position, scale, rng, mats, snowy):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1, location=position)
    obj = bpy.context.object
    # Irregular silhouette and clustered planes survive downsampling better than tiny leaves.
    for vertex in obj.data.vertices:
        vertex.co *= rng.uniform(.83, 1.14)
    obj.scale = scale
    for mat in mats + [snow]:
        obj.data.materials.append(mat)
    for face in obj.data.polygons:
        tone = rng.randrange(len(mats))
        face.material_index = len(mats) if snowy and face.normal.z > .52 else tone
        face.use_smooth = True
    # Leaf sprays break up the silhouette and catch light without requiring tiny
    # transparent leaf textures. Their seed is identical in dry/snow variants.
    vertices, faces = [], []
    for leaf in range(95):
        direction = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))).normalized()
        center = Vector(position) + Vector(tuple(direction[i]*scale[i]*rng.uniform(.90, 1.10) for i in range(3)))
        tangent = direction.cross(Vector((0, 0, 1)))
        if tangent.length_squared < .01:
            tangent = Vector((1, 0, 0))
        tangent.normalize()
        across = direction.cross(tangent).normalized()
        length = rng.uniform(.06, .12)
        start = len(vertices)
        vertices.extend([center-tangent*length, center+across*length*.4,
                         center+tangent*length, center-across*length*.4])
        faces.append((start, start+1, start+2, start+3))
    mesh = bpy.data.meshes.new('Leaf sprays')
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    leaves = bpy.data.objects.new('Leaf sprays', mesh)
    scene.collection.objects.link(leaves)
    for mat in mats+[snow]:
        mesh.materials.append(mat)
    for face in mesh.polygons:
        tone = rng.randrange(len(mats))
        face.material_index = len(mats) if snowy and face.normal.z > .52 else tone
    return obj


library = []
for kind in ['pine', 'broadleaf', 'palm']:
    for variant in range(3):
        for snowy in [False, True]:
            rng = random.Random(4219 + variant*71 + ['pine', 'broadleaf', 'palm'].index(kind)*101)
            before = set(bpy.data.objects)
            height = 2.7 + variant*.18
            branch((0, 0, 0), (.06, 0, height), .105, bark)
            if kind == 'pine':
                for layer in range(7):
                    z = .55 + layer*.34
                    spread = 1.0-layer*.115
                    for spoke in range(7):
                        angle = spoke*math.tau/7 + layer*.8
                        end = (math.cos(angle)*spread, math.sin(angle)*spread, z-.12)
                        branch((0, 0, z+.14), end, .028, bark)
                        crown((end[0]*.58, end[1]*.58, z+.05),
                              (spread*.53, spread*.48, .36), rng, needles, snowy)
                crown((0, 0, 2.91), (.22, .22, .43), rng, needles, snowy)
            elif kind == 'broadleaf':
                for limb in range(24):
                    angle = limb*2.399
                    distance = .72 if limb < 16 else .35
                    top = (math.cos(angle)*distance, math.sin(angle)*distance, 1.75+(limb%5)*.23)
                    branch((0, 0, .75), top, .05, bark)
                    crown(top, (.40, .38, .40), rng, foliage, snowy)
            else:
                # Fronds are broad folded strips; readable silhouette without alpha-card shimmer.
                for frond in range(11):
                    angle = frond*math.tau/11
                    verts = []
                    for step in range(7):
                        t = step/6
                        radius = t*1.5
                        z = height+.42*math.sin(t*math.pi)-.65*t*t
                        width = math.sin(t*math.pi)*.19+.012
                        for side in [-1, 1]:
                            verts.append((math.cos(angle)*radius-math.sin(angle)*width*side,
                                          math.sin(angle)*radius+math.cos(angle)*width*side, z-.04))
                    faces = [(i*2, i*2+1, i*2+3, i*2+2) for i in range(6)]
                    mesh = bpy.data.meshes.new('Folded frond')
                    mesh.from_pydata(verts, [], faces)
                    mesh.update()
                    obj = bpy.data.objects.new('Palm frond', mesh)
                    scene.collection.objects.link(obj)
                    mesh.materials.append(foliage[frond%5])
                    if snowy:
                        mesh.materials.append(snow)
                        for face in mesh.polygons:
                            face.material_index = 1 if face.index < 3 else 0
            objects = list(set(bpy.data.objects)-before)
            collection = bpy.data.collections.new(f'{kind}-{variant}-{"snow" if snowy else "dry"}')
            scene.collection.children.link(collection)
            for obj in objects:
                for old in list(obj.users_collection):
                    old.objects.unlink(obj)
                collection.objects.link(obj)
                obj.hide_render = True
            library.append((kind, variant, snowy, objects))

bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Source/trees.blend'))
anchor = world_to_camera_view(scene, camera, Vector((0, 0, 0)))
columns, rows, frame = 6, 3, 256
atlas = np.zeros((rows*frame, columns*frame, 4), dtype=np.float32)
metadata = {'schema': 1, 'frame': frame, 'columns': columns, 'rows': rows,
            'projectionYRatio': 12/21, 'anchor': [anchor.x, 1-anchor.y], 'modules': []}
for index, (kind, variant, snowy, objects) in enumerate(library):
    for obj in objects:
        obj.hide_render = False
    scene.render.filepath = str(OUT/'tree-frame.png')
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(scene.render.filepath, check_existing=False)
    pixels = np.array(im.pixels[:], dtype=np.float32).reshape(frame, frame, 4)
    row, col = divmod(index, columns)
    atlas[(rows-row-1)*frame:(rows-row)*frame, col*frame:(col+1)*frame] = pixels
    bpy.data.images.remove(im)
    for obj in objects:
        obj.hide_render = True
    metadata['modules'].append({'index': index, 'kind': kind, 'variant': variant, 'snow': snowy})
im = bpy.data.images.new('Trees atlas', width=columns*frame, height=rows*frame, alpha=True)
im.pixels.foreach_set(atlas.ravel())
im.filepath_raw, im.file_format = str(OUT/'trees.png'), 'PNG'
im.save()
(OUT/'tree-frame.png').unlink()
(OUT/'trees.json').write_text(json.dumps(metadata, indent=2)+'\n')
print('LANDSCAPE_TREES_OK', len(library), 'frames; anchor', metadata['anchor'])
