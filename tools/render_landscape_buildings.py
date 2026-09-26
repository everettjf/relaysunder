# render_landscape_buildings.py — 生成原创城市模块与对应逻辑脚印的离线图集。
# 学习与使用：Blender 后台执行，投影契约参见 Landscape/README.md。
# 副作用：写入 buildings.png/json 与 Source/buildings.blend；不修改地图规则。
"""Build eight archetypes, two distinct silhouettes, four footprints and two climates."""
import json
import math
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

# Stable world projection, with taller framing rather than stretching old sprites.
BODY_HEIGHTS = [2.0, 3.8, 2.6, 1.1, 1.8, 6.0, 1.5, 2.1]
VARIANT_HEIGHT_SCALE = 1.15
CAMERA_SCALE, CAMERA_TARGET_HEIGHT = 10.0, 3.0

OUT = Path(__file__).resolve().parents[1]/'Assets/Terrain/Landscape'
(OUT/'Source').mkdir(parents=True, exist_ok=True)
(OUT/'Source/.gdignore').touch()
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 24
scene.cycles.use_denoising = True
scene.render.threads_mode, scene.render.threads = 'FIXED', 4
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = 256
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format, scene.render.image_settings.color_mode = 'PNG', 'RGBA'
scene.view_settings.view_transform = 'Standard'
scene.world.color = (.30, .36, .43)


def material(name, color, roughness=.75, metal=0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    shader.inputs['Metallic'].default_value = metal
    return mat


concrete = material('Pale concrete', (.36, .35, .30))
brick = material('Terracotta panels', (.28, .13, .085))
stone = material('Civic limestone', (.44, .42, .34))
metal = material('Industrial zinc', (.24, .30, .32), .48, .5)
trim = material('Warm pale trim', (.60, .59, .51))
roof = material('Roof membrane', (.09, .12, .13))
glass = material('Recessed blue glass', (.035, .085, .115), .25, .35)
dark = material('Door recess', (.04, .052, .056))
yellow = material('Loading safety stripe', (.59, .36, .08))
snow = material('Roof snow', (.74, .84, .87))
foliage = material('Courtyard shrub', (.07, .16, .055))
wood = material('Cargo timber', (.26, .17, .085))
car_paint = material('Civilian enamel', (.29, .24, .17), .36, .25)
shop_awning = material('Terracotta shop canvas', (.38, .19, .105))
shop_glass = material('Shopfront glazing', (.075, .18, .20), .23, .25)
office_stone = material('Warm office sandstone', (.36, .29, .21))
tower_panels = material('Graphite tower panels', (.13, .18, .19), .56, .18)
tower_fins = material('Brushed tower fins', (.31, .37, .38), .42, .35)


def box(name, at, size, mat, bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at)
    obj = bpy.context.object
    obj.name, obj.dimensions = name, size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(mat)
    if bevel:
        mod = obj.modifiers.new('Masonry edge', 'BEVEL')
        mod.width, mod.segments = bevel, 1
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj


def cylinder(name, at, radius, depth, mat):
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=radius, depth=depth, location=at)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(mat)
    return obj


def structure(archetype, width, depth, snowy, variant):
    wall = [brick, concrete, stone, metal, brick, concrete, metal, stone][archetype]
    # Alternate offices differ across the whole facade, not only the roof.
    # Keep every window center/size fixed: night lights and garrison muzzle
    # positions are projected from that shared contract by the game renderer.
    vertical_tower = archetype == 5 and variant == 1
    if vertical_tower:
        wall = tower_panels
    elif archetype == 1 and variant == 1:
        wall = office_stone
    height = BODY_HEIGHTS[archetype]*(VARIANT_HEIGHT_SCALE if variant else 1)
    x, y = width*.42, depth*.42
    top = snow if snowy else roof
    # The second civic block is a corner retail building. Modern office selection
    # uses archetypes 0/1/5, so storefronts cannot masquerade as garrison offices.
    storefront = archetype == 2 and variant == 1
    if archetype == 6:
        tank_height = 1.48 if variant else 1.2
        tank_radius = min(x*(.28 if variant else .41),y*.7)
        for offset in ([-.64, 0, .64] if variant else [-.46, .46]):
            cylinder('Storage tank', (offset*x, 0, .09+tank_height*.5), tank_radius, tank_height, metal)
            cylinder('Tank rim', (offset*x, 0, tank_height+.11), tank_radius+.022, .09, trim)
            cylinder('Tank roof', (offset*x, 0, tank_height+.16), tank_radius, .035, snow if snowy else metal)
            box('Maintenance walkway', (offset*x, .1, tank_height+.20), (.10, y*.8, .035), yellow)
        box('Control cabin', (0, -y*.7, .35), (x*.6, .35, .5), concrete)
        box('Pipe manifold', (0, y*.65, .27), (x*1.45, .10, .13), metal)
        return
    box('Main volume', (0, 0, height*.5+.1), (x*2, y*2, height), wall, .035)
    box('Plinth', (0, 0, .20), (x*2+.055, y*2+.055, .17), trim)
    box('Roof slab', (0, 0, height+.14), (x*2+.12, y*2+.12, .13), trim)
    box('Roof surface', (0, 0, height+.215), (x*2-.12, y*2-.12, .055), top)
    for sign in [-1, 1]:
        box('Parapet', (sign*x, 0, height+.30), (.07, y*2+.05, .18), trim)
        box('Parapet', (0, sign*y, height+.30), (x*2+.05, .07, .18), trim)
    if archetype in (3, 4):
        for offset in [-.48, .48]:
            box('Loading bay frame', (offset*x, y+.025, .43), (.63, .075, .67), trim)
            box('Loading shutter', (offset*x, y+.07, .42), (.51, .015, .53), dark)
            for level in range(5):
                box('Shutter slat', (offset*x, y+.082, .22+level*.09), (.48, .015, .018), metal)
            box('Loading canopy', (offset*x, y+.13, .82), (.74, .42, .055), metal)
            box('Bollard', (offset*x-.35, y+.27, .19), (.055, .055, .27), yellow)
        for rib in range(7):
            at = -x+(rib+.5)*2*x/7
            box('Roof seam', (at, 0, height+.26), (.025, y*1.75, .025), trim)
        if archetype == 4:
            for offset in [-.5, .5]:
                cylinder('Vent stack', (offset*x, -y*.5, height+.60), .10, .72, metal)
                cylinder('Stack cap', (offset*x, -y*.5, height+.98), .14, .08, trim)
    else:
        floors = max(2, round(height/.48))
        for level in range(floors):
            if storefront and level == 0:
                continue
            z = .48 + level*(height-.4)/floors
            for col in range(4):
                offset = (col-1.5)/4
                for side in [-1, 1]:
                    box('Window recess', (offset*x*2, side*(y+.014), z), (x*.30, .03, .27), tower_fins if vertical_tower else trim)
                    box('Window glass', (offset*x*2, side*(y+.033), z+.01), (x*.24, .02, .21), glass)
                    box('Window recess', (side*(x+.014), offset*y*2, z), (.03, y*.30, .27), tower_fins if vertical_tower else trim)
                    box('Window glass', (side*(x+.033), offset*y*2, z+.01), (.02, y*.24, .21), glass)
            if archetype in (0, 5) and not vertical_tower:
                box('Floor cornice', (0, 0, z+.19), (x*2+.08, y*2+.08, .035), trim)
        if vertical_tower:
            # Piers lie between window columns, within the existing facade trim
            # envelope; no solid prop reaches a passable street or lot margin.
            for offset in [-1, -.5, 0, .5, 1]:
                for side in [-1, 1]:
                    box('Vertical facade fin', (offset*x, side*(y+.026), height*.5+.12),
                        (.045, .06, height-.10), tower_fins)
                    box('Vertical facade fin', (side*(x+.026), offset*y, height*.5+.12),
                        (.06, .045, height-.10), tower_fins)
        if storefront:
            # Two camera-facing retail frontages: broad display panes, a recessed
            # door, and a full-width striped canopy read even at battle zoom.
            for side in (0, 1):
                span, outward = (x, y) if side == 0 else (y, x)
                def front_box(name, u, offset, z, w, d, h, mat):
                    # The side has no forecourt setback. Keep all canopy geometry
                    # inside the smallest 2-cell lot, including the valance depth.
                    if side == 1:
                        offset *= .38
                        d *= .38
                    at = (u, outward+offset, z) if side == 0 else (outward+offset, u, z)
                    size = (w,d,h) if side == 0 else (d,w,h)
                    return box(name, at, size, mat)
                front_box('Shop surround', 0, .04, .48, span*1.9, .075, .61, trim)
                front_box('Display glazing', 0, .085, .48, span*1.8, .025, .51, shop_glass)
                front_box('Recessed shop door', 0, .105, .42, .27, .025, .56, dark)
                for u in [-span*.48, 0, span*.48]:
                    front_box('Shop mullion', u, .12, .48, .035, .03, .53, trim)
                front_box('Shop sign fascia', 0, .085, .86, span*1.95, .09, .17, shop_awning)
                front_box('Shop canopy', 0, .24, .76, span*2.02, .46, .075, shop_awning)
                for stripe in range(9):
                    front_box('Canvas stripe', (stripe-4)*span*.22, .24, .803,
                              span*.09, .45, .012, snow if snowy else trim)
                front_box('Canopy valance', 0, .46, .72, span*2.02, .025, .12, shop_awning)
        else:
            box('Main entrance', (0, y+.065, .34), (.32, .08, .46), dark)
            box('Entrance canopy', (0, y+.16, .65), (.6, .4, .06), metal)
    # Every flat roof has grounded services rather than an empty coloured plane.
    for offset in [-.4, .35]:
        box('HVAC base', (offset*x, -y*.35, height+.34), (.36, .4, .18), metal)
        for slat in range(4):
            box('HVAC grille', (offset*x-.12+slat*.08, -y*.35, height+.44), (.024, .30, .018), dark)
    if archetype == 2 and not storefront:
        for offset in [-.7, -.35, .35, .7]:
            box('Civic column', (offset*x, y+.1, .76), (.09, .14, 1.2), trim)
    if variant and archetype in (3, 4):
        box('Raised roof monitor', (0, 0, height+.45), (x*1.4, y*.65, .38), metal)
        box('Monitor clerestory', (0, y*.335, height+.46), (x*1.2, .025, .20), glass)
        box('Monitor cap', (0, 0, height+.66), (x*1.55, y*.78, .045), top)
    if variant and archetype in (0, 1, 2, 5):
        box('Setback rooftop pavilion', (0, -y*.12, height+.48), (x*1.35, y*.95, .45), wall, .025)
        box('Pavilion roof', (0, -y*.12, height+.73), (x*1.45, y*1.05, .055), top)
        for offset in [-.40, 0, .40]:
            box('Pavilion clerestory', (offset*x, y*.37, height+.5), (x*.28, .022, .18), glass)
    if archetype == 7 and variant:
        cylinder('Communications mast', (0, 0, height+.73), .075, 1.1, metal)
        for offset in [-.3, .3]:
            box('Antenna panel', (offset, 0, height+.97), (.18, .12, .52), trim, .015)
        box('Mast crosspiece', (0, 0, height+.8), (.75, .07, .07), metal)
    if archetype == 7 and not variant:
        cylinder('Observatory drum', (0, 0, height+.48), .46, .45, metal)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=.53, location=(0,0,height+.69))
        dome = bpy.context.object
        dome.scale.z = .7
        dome.data.materials.append(snow if snowy else trim)
        box('Optical slit', (0, 0, height+1.035), (.09, .65, .035), dark)


def courtyard(archetype, width, depth, snowy, variant):
    """All solid props stay on the existing blocked lot, never on a traversable margin."""
    front = depth*.34
    industrial = archetype in (3, 4, 6)
    box('Forecourt paving', (0, front, .12), (width*.86, depth*.22, .02), snow if snowy else roof)
    for offset in [-.28, .04, .36]:
        box('Parking or loading stripe', (offset*width, front, .134), (.018, depth*.18, .012), yellow if industrial else trim)
    # Street light and a small address/direction plate occupy the frontage corner.
    lx = -width*.41
    cylinder('Lamp foot', (lx, front, .17), .075, .10, concrete)
    cylinder('Lamp pole', (lx, front, .65), .022, .96, metal)
    box('Lamp arm', (lx+.10, front, 1.12), (.23, .036, .035), metal)
    box('Lamp hood', (lx+.19, front, 1.10), (.18, .09, .055), dark, .01)
    box('Lamp diffuser', (lx+.19, front, 1.07), (.13, .075, .018), trim)
    box('Street plate', (lx, front+.025, .71), (.22, .025, .11), metal)
    box('Plate inset', (lx, front+.04, .71), (.15, .015, .028), trim)
    if industrial:
        # Cargo, pipework and a compact unloading frame create an industrial frontage.
        for x,z in [(width*.25,.27),(width*.36,.27),(width*.30,.48)]:
            box('Cargo crate', (x, front, z), (.19, .23, .20), wood, .008)
            for band in [-.065, .065]:
                box('Crate strap', (x+band, front, z+.103), (.02, .235, .016), metal)
        pipe = cylinder('Service pipe', (-width*.12, front, .24), .07, .42, metal)
        pipe.rotation_euler.y = math.pi/2
        for x in [-width*.12-.20, -width*.12+.20]:
            collar = cylinder('Pipe collar', (x, front, .24), .09, .035, trim)
            collar.rotation_euler.y = math.pi/2
        for x in [-width*.32, width*.02]:
            box('Loading upright', (x, front-depth*.07, .40), (.045, .045, .54), yellow)
        box('Loading gantry', (-width*.15, front-depth*.07, .69), (width*.39, .08, .065), metal)
        for x in [-width*.38, width*.39]:
            box('Guardrail post', (x, depth*.445, .27), (.025, .025, .28), metal)
        box('Low guardrail', (0, depth*.445, .35), (width*.79, .032, .065), metal)
    else:
        # A low, neutral civilian car is deliberately unlike a player-coloured combat unit.
        cx = width*.16 if variant else -width*.10
        box('Parked civilian chassis', (cx, front, .24), (.51, .25, .13), car_paint, .035)
        box('Parked civilian cabin', (cx-.035, front, .34), (.25, .21, .12), glass, .028)
        box('Parked civilian roof', (cx-.035, front, .408), (.22, .205, .025), snow if snowy else car_paint, .02)
        for side in [-1, 1]:
            for axle in [-.16, .16]:
                wheel=cylinder('Civilian wheel', (cx+axle, front+side*.12, .205), .055, .035, dark)
                wheel.rotation_euler.x=math.pi/2
        box('Civilian headlamps', (cx+.26, front, .26), (.015, .18, .035), trim)
        for side in [-1, 1]:
            x = side*width*.39
            box('Planting bed', (x, front-depth*.035, .16), (.21, depth*.19, .065), concrete)
            for offset in [-.045, .045]:
                bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=.11,
                    location=(x,front+offset-depth*.035,.28))
                bpy.context.object.data.materials.append(snow if snowy else foliage)
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=.065,
                location=(x+.04,front-depth*.11,.20))
            bpy.context.object.scale=(1,.7,.5)
            bpy.context.object.data.materials.append(stone)
        for x in [-width*.40, -width*.20]:
            box('Boundary fence post', (x,depth*.445,.30), (.022,.022,.32), metal)
        for z in [.25,.39]:
            box('Boundary fence rail', (-width*.30,depth*.445,z), (width*.22,.018,.025), metal)
    # Kerb edges are part of the lot; the opening in front remains visually legible.
    for x in [-width*.44,width*.44]:
        box('Lot kerb', (x,front,.15), (.035,depth*.22,.07), trim)


def building(archetype, width, depth, snowy, variant):
    box('Foundation', (0, 0, .055), (width*.94, depth*.94, .11), concrete, .025)
    before=set(bpy.data.objects)
    structure(archetype,width*.9,depth*.67,snowy,variant)
    for obj in set(bpy.data.objects)-before:
        obj.location.y-=depth*.12
    courtyard(archetype,width,depth,snowy,variant)


for name, pos, energy, size in [('Key',(-3,-4,7),600,4),('Sky',(4,1,5),210,5)]:
    data = bpy.data.lights.new(name,'AREA')
    data.energy,data.shape,data.size = energy,'DISK',size
    obj = bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location = pos
    obj.rotation_euler = (-obj.location).to_track_quat('-Z','Y').to_euler()
data = bpy.data.cameras.new('Dimetric')
data.type,data.ortho_scale = 'ORTHO',CAMERA_SCALE
camera = bpy.data.objects.new('Camera',data)
scene.collection.objects.link(camera)
target = Vector((0,0,CAMERA_TARGET_HEIGHT))
camera.location = Vector((8,8,math.sqrt(128)*math.tan(math.asin(12/21))))+target
camera.rotation_euler = (target-camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera = camera
library = []
for archetype in range(8):
    for variant in range(2):
        for width,depth in [(2,2),(2,3),(3,2),(3,3)]:
            for snowy in [False,True]:
                before = set(bpy.data.objects)
                # Blender's camera right is +Y/-X; game screen right is +worldX/-worldY.
                building(archetype,depth,width,snowy,variant)
                objects = list(set(bpy.data.objects)-before)
                bpy.ops.object.select_all(action='DESELECT')
                for obj in objects:
                    obj.select_set(True)
                bpy.context.view_layer.objects.active = objects[0]
                bpy.ops.object.join()
                joined = bpy.context.object
                joined.name = f'Building-{archetype}-v{variant}-{width}x{depth}-{"snow" if snowy else "dry"}'
                joined.hide_render = True
                library.append((archetype,variant,width,depth,snowy,joined))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Source/buildings.blend'))
anchor = world_to_camera_view(scene,camera,Vector((0,0,0)))
metadata = dict(schema=2,frame=256,columns=8,rows=16,projectionYRatio=12/21,
                anchor=[anchor.x,1-anchor.y],logicalSize=CAMERA_SCALE*21*math.sqrt(2),
                cameraOrthoSize=CAMERA_SCALE,cameraTargetHeight=CAMERA_TARGET_HEIGHT,
                bodyHeights=BODY_HEIGHTS,variantHeightScale=VARIANT_HEIGHT_SCALE,modules=[])
atlas = np.zeros((4096,2048,4),dtype=np.float32)
for index,(archetype,variant,width,depth,snowy,obj) in enumerate(library):
    obj.hide_render = False
    scene.render.filepath = str(OUT/'building-frame.png')
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(scene.render.filepath,check_existing=False)
    row,col = divmod(index,8)
    atlas[(15-row)*256:(16-row)*256,col*256:(col+1)*256] = np.array(im.pixels[:],dtype=np.float32).reshape(256,256,4)
    bpy.data.images.remove(im)
    obj.hide_render = True
    metadata['modules'].append(dict(index=index,archetype=archetype,variant=variant,footprint=[width,depth],snow=snowy))
im = bpy.data.images.new('City modules',width=2048,height=4096,alpha=True)
im.pixels.foreach_set(atlas.ravel())
im.filepath_raw,im.file_format = str(OUT/'buildings.png'),'PNG'
im.save()
(OUT/'building-frame.png').unlink()
(OUT/'buildings.json').write_text(json.dumps(metadata,indent=2)+'\n')
print('LANDSCAPE_BUILDINGS_OK',len(library),'frames; anchor',metadata['anchor'])
