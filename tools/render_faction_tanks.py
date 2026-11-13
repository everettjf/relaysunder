# render_faction_tanks.py — 使用 Blender 生成阵营载具的分层方向图集。
# 学习与使用：先读参数、材质和模型构造；方向数、帧大小和锚点必须与运行时元数据一致。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Deterministic Blender source for offline tank hull/turret direction atlases.

Run: Blender --background --factory-startup --python tools/render_faction_tanks.py --
     --faction Bastion --directions 16 --size 192
No downloaded models or image edits. Every mesh/material is authored below.
"""
import argparse
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view
sys.path.insert(0, str(Path(__file__).resolve().parent))
from faction_visual_style import load_style
from refine_visual_models import refine_models
from surface_detail import weather, classify

parser = argparse.ArgumentParser()
parser.add_argument('--faction', choices=['Bastion', 'Veil', 'Resonance'], required=True)
parser.add_argument('--unit', choices=['Infantry','Rocket','PrismTank','Tank','Hornet','Artillery','Medic','Harvester','Skyhammer','Marauder','Lifter','Wisp','Kestrel','Atlas','Tidebreaker','Corsair','Aegis','Sentinel','PhotonArray','Shipyard','ChronoChamber','FieldEmitter','Radar','Engineer'], default='Tank')
parser.add_argument('--directions', type=int, default=16)
parser.add_argument('--size', type=int, default=192)
parser.add_argument('--samples', type=int, default=24)
parser.add_argument('--device', choices=['CPU','GPU'], default='CPU',
    help='GPU renders with Metal on Apple silicon; frames match the CPU render within denoiser noise')
parser.add_argument('--output-root', type=Path, help='stage candidate Factions assets outside the live asset tree')
parser.add_argument('--static', action='store_true',
    help='render one unrotated dimetric frame and crop it to a structure sprite')
parser.add_argument('--animation', action='store_true',
    help='infantry only: render walk, fire and death frames for every direction into anim-atlas-v1.png')
parser.add_argument('--normals', action='store_true',
    help='render camera-space normal atlases (<layer>-normal-atlas-v1.png) beside the existing colour atlases; '
         'leaves the colour atlas, its metadata and the editable source scene untouched')
parser.add_argument('--aspect', default='1:1',
    help='width:height the static sprite is padded to, matching the game rectangle it is drawn into')
args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
if args.directions < 4 or args.directions > 64 or args.size < 64:
    raise ValueError('Invalid atlas dimensions')
root = Path(__file__).resolve().parents[1]
output = (args.output_root or root / 'Assets' / 'Factions') / args.faction / args.unit
output.mkdir(parents=True, exist_ok=True)
scratch = root / '.build-cache' / 'tank-render' / args.faction / args.unit
scratch.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)

# Wear environment for surface_detail.weather: what settles on the unit and how hard its edges are chipped.
wear_env = ('air' if args.unit in ('Hornet','Skyhammer','Marauder','Lifter','Wisp','Kestrel') else
            'sea' if args.unit in ('Tidebreaker','Corsair','Shipyard') else
            'structure' if args.unit in ('Aegis','Sentinel','PhotonArray','ChronoChamber','FieldEmitter','Radar') else 'ground')

def material(name, color, metal=0.0, rough=.45, emission=0, kind=None, wear=1.0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = (*color, 1)
    bsdf.inputs['Metallic'].default_value = metal
    bsdf.inputs['Roughness'].default_value = rough
    if emission:
        bsdf.inputs['Emission Color'].default_value = (*color, 1)
        bsdf.inputs['Emission Strength'].default_value = emission
    # Every non-emissive surface is weathered procedurally; see tools/surface_detail.py.
    return weather(mat, color, kind or classify(name, metal, emission), wear_env, wear)

# Faction enamel and secondary panels share the same art direction as infantry and buildings.
# Keep actual machined metal separate so every bright edge does not become colored plastic.
colors, surface, lighting = load_style(args.faction)
paint = colors['paint']
armor = material('Faction enamel armor', paint, surface['paintMetallic'], surface['paintRoughness'])
edge = material('Secondary armor panels', colors['secondary'], surface['secondaryMetallic'], surface['secondaryRoughness'])
dark = material('Graphite machinery', colors['dark'], .45, .48)
rubber = material('Track rubber', (.023,.028,.031), .05, .8)
recess = material('Dark sensor glass', colors['glass'], .45, .18)
light = material('Instrument light', colors['light'], .2, .25, .7)
amber = material('Rear marker', (.8,.24,.035), .2, .35, .5)
panel = material('Dark enamel inserts',tuple(v*.48 for v in paint),.25,.48)
trim = material('Satin faction trim',colors['secondary'],.35,.33)
bronze = material('Heat-resistant bronze',(.31,.18,.075),.72,.36)
steel = material('Exposed machined steel',(.36,.40,.43),.8,.32)
render_layers=['hull','turret'] if args.unit in ['Tank','Artillery'] else ['body']
parents = {}
for name in render_layers:
    obj = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(obj)
    parents[name] = obj
layer = render_layers[0]

def finish(obj, name, mat, bevel=0):
    obj.name = name
    if mat==edge and any(part in name.lower() for part in ['cannon','gun','barrel','muzzle','mantlet','hub','axle','piston','recoil','fastener','bore','nozzle']):
        mat=steel
    obj.data.materials.append(mat)
    obj.parent = parents[layer]
    if bevel:
        mod = obj.modifiers.new('Machined bevel', 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        obj.modifiers.new('Weighted corner normals', 'WEIGHTED_NORMAL')
    return obj

def box(name, pos, dims, mat, bevel=.04):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos)
    obj = bpy.context.object
    obj.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, name, mat, bevel)

def cylinder(name, pos, radius, depth, mat, axis='Z', vertices=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=pos)
    obj = bpy.context.object
    if axis == 'X': obj.rotation_euler[1] = math.pi / 2
    if axis == 'Y': obj.rotation_euler[0] = math.pi / 2
    return finish(obj, name, mat, .018)

def armor_hull(name, outline, bottom, top, inset, mat):
    count = len(outline)
    verts = [(x,y,bottom) for x,y in outline] + [(x*inset,y*inset,top) for x,y in outline]
    faces = [tuple(range(count-1,-1,-1)), tuple(range(count,count*2))]
    faces += [(i,(i+1)%count,(i+1)%count+count,i+count) for i in range(count)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return finish(obj, name, mat, .035)

def ring(name, pos, major, minor, mat):
    bpy.ops.mesh.primitive_torus_add(major_radius=major,minor_radius=minor,major_segments=40,minor_segments=10,location=pos)
    return finish(bpy.context.object,name,mat)

def aircraft_surface(mat):
    """Fine manufactured surface variation; all geometry and materials remain editable."""
    if mat.get('weathered'):return  # surface_detail.weather already supplies the relief.
    noise=mat.node_tree.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=48
    bump=mat.node_tree.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.17;bump.inputs['Distance'].default_value=.012
    mat.node_tree.links.new(noise.outputs['Fac'],bump.inputs['Height'])
    mat.node_tree.links.new(bump.outputs['Normal'],mat.node_tree.nodes.get('Principled BSDF').inputs['Normal'])

def smooth(obj):
    for polygon in obj.data.polygons:polygon.use_smooth=True
    return obj

def limb(name, start, end, r0, r1, mat, joint=True):
    """Tapered round segment from start to end; `joint` adds a ball at the start so chained limbs have no gap."""
    a=Vector(start);b=Vector(end);axis=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=20,radius1=r0,radius2=r1,depth=axis.length,location=(a+b)/2)
    obj=bpy.context.object;obj.rotation_euler=axis.to_track_quat('Z','Y').to_euler()
    smooth(finish(obj,name,mat))
    if joint:blob(name+' joint',start,(r0*2,r0*2,r0*2),mat)
    return obj

def blob(name, pos, dims, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=14,radius=.5,location=pos)
    obj=bpy.context.object;obj.scale=dims
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return smooth(finish(obj,name,mat))

def soft(name, pos, dims, mat, radius=.05):
    """Rounded block: padded cloth, pouches and plates rather than machined boxes."""
    obj=box(name,pos,dims,mat,0)
    mod=obj.modifiers.new('Soft edge','BEVEL');mod.width=min(radius,min(dims)*.48);mod.segments=4
    return smooth(obj)

if args.unit in ['Infantry','Rocket','Engineer']:
    # 2026-11-13 rebuild: a soldier made of rounded, tapered forms (limbs, padded vest, pouches, pack, helmet with
    # an exposed face) instead of stacked boxes. The animation rig below still sorts parts by their origin: below
    # z=1.10 and off the centreline swings with a hip, z>=1.28 follows the waist, everything else stays with the
    # pelvis, so every upper-body part here has its origin at or above 1.28. Muzzle points are unchanged.
    heavy=args.faction=='Bastion';slim=args.faction=='Veil'
    # Fatigues are a worn khaki-grey tinted by the faction paint; the bright paint is kept for the armour pieces,
    # so the figure reads as cloth, kit and plates instead of one colour.
    fatigues=tuple(.50*k+.50*c for k,c in zip((.150,.135,.098),paint))
    cloth=material('Woven fatigues',fatigues,0,.92,wear=.9)
    webbing=material('Canvas webbing',(.105,.095,.070),0,.9)
    leather=material('Boot rubber and leather',(.022,.020,.019),.0,.62,wear=.45)
    skin=material('Skin',(.52,.33,.24),0,.62,kind='cloth',wear=.35)
    gunmetal=material('Parkerized gunmetal',(.035,.038,.042),.85,.42)
    polymer=material('Weapon polymer furniture',(.030,.032,.030),.1,.6)
    limb_scale=1.2 if heavy else 1.02 if slim else 1.1
    half=.315 if heavy else .27 if slim else .29
    for sign in [-1,1]:
        y=sign*.21
        soft('Boot sole',(.075,y,.045),(.44,.185,.09),leather,.03)
        soft('Boot upper',(.03,y,.17),(.30,.18,.20),leather,.07)
        soft('Boot toe',(.17,y,.115),(.20,.175,.11),leather,.05)
        limb('Shin',(0,y,.24),(0,y,.66),.088*limb_scale,.112*limb_scale,cloth,False)
        soft('Bloused cuff',(0,y,.29),(.215,.22,.09),cloth,.04)
        blob('Knee pad',(.085,y,.70),(.15,.185,.20),armor)
        soft('Knee pad strap',(-.01,y,.70),(.20,.215,.035),webbing,.012)
        limb('Thigh',(-.01,y,.69),(-.03,y,1.085),.118*limb_scale,.142*limb_scale,cloth)
        soft('Cargo pocket',(-.02,sign*.335,.93),(.19,.05,.21),cloth,.02)
        soft('Thigh plate',(.105,y,.93),(.07,.19,.25),armor,.03)
        soft('Shin guard',(.085,y,.46),(.07,.17,.27),armor,.03)
    soft('Sidearm holster',(.02,-.345,1.02),(.15,.06,.20),polymer,.02)
    soft('Pelvis',(-.03,0,1.175),(.31,half*2-.02,.24),cloth,.09)
    soft('Battle belt',(-.03,0,1.255),(.345,half*2+.03,.065),webbing,.02)
    for sign in [-1,1]:soft('Belt pouch',(-.06,sign*(half+.035),1.215),(.15,.07,.13),webbing,.025)
    # Torso: a tapered chest under a plate carrier. Everything from here up rides the waist pivot.
    soft('Torso',(-.03,0,1.55),(.30,half*2-.03,.56),cloth,.11)
    soft('Front plate',(.115,0,1.61),(.12,half*1.75,.44),armor,.045)
    soft('Back plate',(-.185,0,1.61),(.09,half*1.75,.44),armor,.04)
    soft('Carrier cummerbund',(-.03,0,1.47),(.335,half*2+.012,.17),webbing,.03)
    for offset in [-1,0,1]:
        soft('Magazine pouch',(.19,offset*half*.50,1.43),(.075,half*.42,.17),webbing,.02)
        soft('Pouch flap',(.228,offset*half*.50,1.50),(.012,half*.40,.05),polymer,.004)
    soft('Chest radio',(.185,half*.52,1.70),(.06,.09,.13),polymer,.015)
    cylinder('Radio whip',(.185,half*.52+.02,1.86),.008,.22,gunmetal,vertices=6)
    for sign in [-1,1]:
        soft('Shoulder strap',(-.03,sign*half*.62,1.825),(.33,.085,.035),webbing,.012)
        blob('Shoulder',(-.03,sign*(half+.035),1.775),(.25,.235,.235),cloth)
        if heavy:
            blob('Pauldron',(-.03,sign*(half+.075),1.815),(.32,.25,.20),armor)
            soft('Pauldron rim',(-.03,sign*(half+.10),1.745),(.30,.20,.035),edge,.012)
        else:
            blob('Shoulder cap',(-.03,sign*(half+.065),1.80),(.27,.20,.19),armor)
    # Pack, bedroll and antenna.
    soft('Field pack',(-.315,0,1.58),(.20,half*1.5,.45),webbing,.07)
    soft('Pack lid',(-.315,0,1.80),(.215,half*1.55,.07),cloth,.03)
    for sign in [-1,1]:soft('Pack side pocket',(-.31,sign*(half*.75+.045),1.50),(.15,.075,.24),webbing,.03)
    cylinder('Bedroll',(-.325,0,1.885),.075,half*1.7,cloth,'Y',16)
    for sign in [-1,1]:cylinder('Bedroll strap',(-.325,sign*half*.5,1.885),.079,.03,polymer,'Y',16)
    cylinder('Canteen',(-.20,-(half+.06),1.33),.065,.15,polymer,vertices=14)
    cylinder('Pack antenna',(-.39,half*.55,1.99),.006,.40,gunmetal,vertices=6)
    # Head: exposed lower face under a helmet shell, goggles and comms.
    cylinder('Neck',(-.015,0,1.90),.072,.12,skin,vertices=16)
    soft('Collar',(-.02,0,1.86),(.20,.24,.07),cloth,.03)
    blob('Head',(.015,0,2.065),(.245,.225,.275),skin)
    blob('Nose',(.135,0,2.045),(.045,.045,.06),skin)
    blob('Helmet shell',(-.005,0,2.135),(.345,.325,.30),armor)
    cylinder('Helmet brim',(.015,0,2.10),.185,.035,armor,vertices=24)
    for sign in [-1,1]:blob('Ear cup',(-.01,sign*.158,2.055),(.11,.06,.13),polymer)
    soft('Chin strap',(.06,0,1.965),(.10,.21,.022),webbing,.008)
    if slim:
        soft('Full visor',(.125,0,2.065),(.06,.215,.13),recess,.028)
        soft('Visor light strip',(.158,0,2.07),(.012,.17,.022),light,.004)
    elif heavy:
        soft('Face guard',(.125,0,2.00),(.07,.20,.10),panel,.03)
        soft('Goggles',(.132,0,2.085),(.05,.20,.065),recess,.022)
        soft('Helmet crest',(-.02,0,2.285),(.26,.07,.035),edge,.014)
    else:
        soft('Goggles',(.130,0,2.085),(.05,.20,.065),recess,.022)
        ring('Helmet halo',(-.005,0,2.20),.14,.016,light)
    soft('Helmet rail',(.01,-.165,2.15),(.14,.02,.035),polymer,.006)
    soft('Night optic mount',(.165,0,2.185),(.05,.06,.05),polymer,.012)

    def arm(side, shoulder, elbow, wrist):
        limb('Upper arm',shoulder,elbow,.092*limb_scale,.078*limb_scale,cloth,False)
        limb('Forearm',elbow,wrist,.078*limb_scale,.060*limb_scale,cloth)
        soft('Elbow pad',tuple(Vector(elbow)+Vector((-.03,side*.02,-.01))),(.14,.14,.15),armor,.04)
        limb('Forearm guard',tuple(Vector(elbow).lerp(Vector(wrist),.3)),tuple(Vector(elbow).lerp(Vector(wrist),.8)),.085*limb_scale,.072*limb_scale,armor,False)
        blob('Glove',tuple(Vector(wrist)+Vector((.03,0,0))),(.13,.10,.105),leather)
    if args.unit=='Rocket':
        # Launcher on the right shoulder: right hand on the grip, left hand steadying the tube.
        arm(-1,(-.03,-(half+.035),1.76),(.20,-(half+.07),1.52),(.42,-.30,1.555))
        arm(1,(-.03,half+.035,1.76),(.30,half-.04,1.50),(.64,-.14,1.60))
        cylinder('Launcher tube',(.40,-.30,1.72),.105,1.78,gunmetal,'X')
        cylinder('Launcher casing',(.22,-.30,1.72),.128,.62,armor,'X')
        cylinder('Launcher rear cone',(-.42,-.30,1.72),.15,.16,gunmetal,'X')
        cylinder('Launcher rim',(1.27,-.30,1.72),.135,.07,steel,'X')
        cylinder('Launcher bore',(1.308,-.30,1.72),.095,.012,recess,'X')
        blob('Loaded warhead',(1.30,-.30,1.72),(.20,.16,.16),armor)
        soft('Launcher sight',(.52,-.30,1.875),(.20,.06,.10),polymer,.02)
        soft('Launcher grip',(.44,-.30,1.565),(.06,.05,.14),polymer,.015)
        soft('Shoulder rest',(-.02,-.30,1.60),(.16,.09,.10),polymer,.03)
        for x in [-.12,.62,.98]:cylinder('Launcher band',(x,-.30,1.72),.112,.035,steel,'X')
        soft('Spare rocket tube',(-.335,half*.3,1.62),(.11,.11,.58),gunmetal,.04)
    elif args.unit=='Engineer':
        # Engineer: no weapon. Hard hat band, hi-vis vest panels, tool satchel, wrench and a hand-held scanner.
        hivis=material('High-visibility band',(.95,.62,.08),.05,.5,.4)
        arm(-1,(-.03,-(half+.035),1.76),(.14,-(half+.03),1.50),(.44,-.22,1.42))
        arm(1,(-.03,half+.035,1.76),(.06,half+.06,1.48),(.22,half+.02,1.31))
        cylinder('Hard hat band',(-.005,0,2.185),.166,.05,hivis,vertices=24)
        cylinder('Hard hat peak',(.03,0,2.10),.205,.03,hivis,vertices=24)
        for sign in [-1,1]:soft('Vest reflector',(.176,sign*half*.52,1.66),(.012,.07,.26),hivis,.004)
        soft('Vest back reflector',(-.236,0,1.62),(.012,half*1.2,.07),hivis,.004)
        soft('Tool satchel',(-.05,half+.09,1.25),(.30,.13,.30),webbing,.04)
        soft('Satchel strap',(.05,0,1.66),(.045,half*2+.05,.04),webbing,.01)
        soft('Scanner body',(.56,-.22,1.42),(.24,.13,.16),polymer,.03)
        soft('Scanner screen',(.685,-.22,1.46),(.012,.10,.085),light,.004)
        cylinder('Scanner probe',(.78,-.22,1.39),.022,.22,steel,'X')
        cylinder('Wrench shaft',(.28,half+.02,1.42),.02,.34,steel)
        soft('Wrench head',(.28,half+.02,1.60),(.05,.03,.09),steel,.01)
        soft('Shoulder lamp',(.10,half*.62,1.865),(.07,.07,.06),hivis,.01)
    else:
        # Rifle at the low ready across the chest: right hand on the grip, left hand under the handguard.
        arm(-1,(-.03,-(half+.035),1.76),(.10,-(half+.04),1.48),(.40,-.13,1.37))
        arm(1,(-.03,half+.035,1.76),(.33,half-.03,1.47),(.76,-.04,1.39))
        soft('Rifle stock',(.20,-.10,1.44),(.30,.055,.13),polymer,.02)
        soft('Stock cheek rest',(.22,-.10,1.515),(.20,.045,.03),polymer,.01)
        soft('Rifle receiver',(.53,-.10,1.445),(.40,.065,.13),gunmetal,.015)
        soft('Handguard',(.86,-.10,1.44),(.32,.07,.095),polymer,.02)
        for x in [.76,.86,.96]:soft('Handguard vent',(x,-.10,1.445),(.045,.074,.03),gunmetal,.004)
        cylinder('Rifle barrel',(1.11,-.10,1.445),.022,.22,gunmetal,'X',12)
        cylinder('Muzzle',(1.245,-.10,1.445),.034,.10,gunmetal,'X',12)
        soft('Front sight',(1.02,-.10,1.50),(.03,.02,.06),gunmetal,.004)
        soft('Magazine',(.56,-.10,1.31),(.085,.045,.20),gunmetal,.012).rotation_euler[1]=-.18
        soft('Pistol grip',(.40,-.10,1.345),(.06,.045,.12),polymer,.015).rotation_euler[1]=.25
        soft('Top rail',(.60,-.10,1.52),(.34,.035,.02),gunmetal,.004)
        cylinder('Optic tube',(.58,-.10,1.565),.032,.20,polymer,'X',14)
        cylinder('Optic lens',(.683,-.10,1.565),.027,.008,recess,'X',14)
        soft('Optic mount',(.58,-.10,1.535),(.07,.03,.03),gunmetal,.004)
        soft('Rifle sling',(.25,-.02,1.62),(.50,.02,.03),webbing,.006).rotation_euler[1]=.42
elif args.unit=='PrismTank':
    # Original split-track chassis and a tri-prism optical head, no conventional gun barrel.
    armor_hull('Optical chassis',[(-1.5,-.66),(1.45,-.66),(1.65,-.35),(1.65,.35),(1.45,.66),(-1.5,.66)],.30,.72,.91,armor)
    for sign in [-1,1]:
        box('Track belt',(-.05,sign*.84,.29),(3.15,.40,.49),rubber,.17)
        box('Track shoulder',(-.06,sign*.84,.63),(2.85,.49,.21),armor,.055)
        for x in [-1.15,-.58,0,.58,1.15]:
            cylinder('Road wheel',(x,sign*1.05,.29),.18,.035,steel,'Y')
        for x in [-1.20,-.60,0,.60,1.20]:
            box('Shoulder panel',(x,sign*.84,.765),(.48,.35,.055),edge,.016)
        for x in [-1.0,-.8,-.6]:
            box('Cooling louver',(x,sign*.42,.76),(.075,.27,.04),dark,.007)
    cylinder('Optical bearing',(0,0,.81),.51,.17,dark)
    cylinder('Turret plinth',(0,0,.98),.44,.25,armor,vertices=8)
    cylinder('Crystal socket',(.1,0,1.18),.33,.15,bronze,vertices=8)
    crystal=material('Ionized optical crystal',(.18,.68,.91),.32,.14,1.5)
    for x,y,z in [(.19,0,1.53),(-.19,-.32,1.41),(-.19,.32,1.41)]:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(x,y,z))
        obj=bpy.context.object;obj.scale=(.24,.19,.47);finish(obj,'Focusing prism',crystal)
    for sign in [-1,1]:
        rail=box('Optical fork',(.20,sign*.43,1.29),(1.04,.12,.23),edge,.025)
        rail.rotation_euler[1]=-.20
        box('Capacitor',(-.92,sign*.38,.88),(.49,.26,.22),panel,.025)
        box('Capacitor glow',(-.90,sign*.38,1.0),(.30,.055,.025),light,.008)
    box('Driver viewport',(1.18,0,.76),(.24,.47,.12),dark,.025)
    box('Driver glass',(1.31,0,.78),(.02,.32,.05),light,.006)
elif args.unit=='Tank':
    if args.faction == 'Resonance':
        armor_hull('Hover deck', [(-1.55,-.62),(.9,-.85),(1.7,-.4),(1.8,0),(1.7,.4),(.9,.85),(-1.55,.62),(-1.8,0)], .27,.66,.87,armor)
        for sign in [-1,1]:
            for x in [-1.05,.85]:
                cylinder('Lift pod', (x,sign*.9,.34), .49,.25,dark)
                cylinder('Pod armor', (x,sign*.9,.49), .46,.18,armor)
                cylinder('Induction rim', (x,sign*.9,.22), .43,.045,light)
                for seam in range(8):
                    a=seam*math.tau/8
                    box('Pod cooling vane',(x+.39*math.cos(a),sign*.9+.39*math.sin(a),.51),(.065,.065,.1),edge,.008)
    else:
        width = 1.12 if args.faction == 'Bastion' else .98
        for sign in [-1,1]:
            box('Continuous track', (0,sign*width,.24),(3.45,.48,.42),rubber,.15)
            for x in [-1.35,-.9,-.45,0,.45,.9,1.35]:
                cylinder('Road wheel',(x,sign*(width+.245),.27),.19,.05,dark,'Y')
                cylinder('Wheel hub',(x,sign*(width+.28),.27),.085,.035,edge,'Y',12)
            for tread in range(25):
                x=-1.55+tread*.13
                box('Top tread',(x,sign*width,.46),(.06,.5,.065),dark,.012)
                box('Bottom tread',(x,sign*width,.035),(.06,.5,.065),dark,.012)
            box('Armored track skirt',(0,sign*width,.57),(3.4,.53,.24),armor,.085)
            for plate in range(5):
                box('Segmented skirt panel',(-1.3+plate*.64,sign*(width+.26),.54),(.57,.08,.22),armor,.025)
                for dx in [-.2,.2]:
                    cylinder('Skirt fastener',(-1.3+plate*.64+dx,sign*(width+.31),.58),.025,.015,edge,'Y',8)
        points=[(-1.55,-.77),(1.35,-.77),(1.85,-.35),(1.85,.35),(1.35,.77),(-1.55,.77),(-1.75,.45),(-1.75,-.45)]
        armor_hull('Sloped main hull',points,.32,.79,.89 if args.faction=='Bastion' else .77,armor)

    if args.faction != 'Resonance':
        for sign in [-1,1]:
            for plate in range(4):
                x=-1.2+plate*.72
                box('Top armor block',(x,sign*.96,.725),(.63,.34,.075),armor,.025)
                box('Armor seam',(x+.31,sign*.96,.736),(.018,.31,.045),dark,.003)
            box('Glacis inset',(1.18,sign*.35,.73),(.59,.32,.055),edge,.025)
            box('Glacis vent',(1.2,sign*.35,.767),(.3,.04,.014),dark,.003)

    for sign in [-1,1]:
        box('Front headlight',(1.39,sign*.67,.75),(.13,.15,.07),light,.02)
        box('Rear tail lamp',(-1.57,sign*.7,.63),(.05,.16,.07),amber,.01)
    for vent in range(9):
        box('Engine grille',(-1.3+vent*.07,0,.8),(.028,.65,.025),dark,.006)
    box('Rear service hatch',(-1.13,0,.755),(.7,.84,.06),edge,.02)
    for vent in range(9):
        box('Hatch louver',(-1.4+vent*.065,0,.79),(.027,.65,.025),dark,.006)

    layer='turret'
    cylinder('Turret bearing',(0,0,.79),.61,.12,dark)
    if args.faction=='Resonance':
        cylinder('Signal turret',(0,0,.99),.64,.33,armor,vertices=16)
        cylinder('Turret cap',(0,0,1.17),.5,.08,edge)
        # Horizontal induction cylinder aimed forward, with a dark muzzle aperture.
        cylinder('Emitter barrel',(1.35,0,1.05),.105,1.7,dark,'X')
        for x in [.65,.92,1.19,1.46,1.73,2.0]:
            cylinder('Emitter ring',(x,0,1.05),.16,.075,edge,'X',16)
        cylinder('Emitter mouth',(2.22,0,1.05),.13,.11,dark,'X')
        cylinder('Emitter lens',(2.282,0,1.05),.075,.012,light,'X')
    else:
        outline=([(-1.02,-.69),(.4,-.69),(1.0,-.38),(1.0,.38),(.4,.69),(-1.02,.69),(-1.15,.38),(-1.15,-.38)]
            if args.faction=='Bastion' else
            [(-.93,-.44),(.4,-.48),(1.03,-.19),(1.03,.19),(.4,.48),(-.93,.44),(-1.1,.2),(-1.1,-.2)])
        armor_hull('Faceted turret',outline,.83,1.19,.88 if args.faction=='Bastion' else .7,armor)
        cylinder('Mantlet',(.8,0,1.06),.22,.37,edge,'X')
        cylinder('Cannon', (1.58,0,1.08),.075,1.55,edge,'X')
        cylinder('Bore', (2.365,0,1.08),.052,.022,dark,'X')
        if args.faction=='Bastion':
            box('Muzzle brake',(2.22,0,1.08),(.28,.23,.18),armor,.025)
            for sign in [-1,1]:box('Brake port',(2.22,sign*.117,1.08),(.12,.012,.07),dark,.004)
        else:
            for sign in [-1,1]:box('Precision barrel rail',(1.54,sign*.11,1.09),(1.3,.055,.065),dark,.015)
            box('Target sensor',(.25,-.39,1.19),(.32,.19,.16),dark,.03)
            box('Sensor lens',(.414,-.39,1.19),(.015,.12,.085),light,.005)
        cylinder('Commander hatch',(-.35,.1,1.205),.25,.06,edge)
        box('Hatch handle',(-.35,.1,1.26),(.19,.05,.045),dark,.008)
        cylinder('Radio aerial',(-.66,.36,1.49),.013,.65,dark,vertices=8)
        for sign in [-1,1]:
            for x in [-.6,-.32,-.04]:box('Turret panel',(x,sign*.48,1.12),(.23,.11,.12),edge,.02)


elif args.unit=='Harvester':
    # Common open cargo bay; faction silhouettes distinguish heavy tracks, wheels and lift pods.
    cargo=material('Cargo bay steel',(.19,.22,.24),.7,.55)
    hazard=material('Industrial ochre',(.72,.43,.12),.35,.5)
    if args.faction=='Bastion':
        for side in [-1,1]:
            box('Heavy mining track',(-.05,side*.9,.29),(3.45,.48,.54),rubber,.14)
            for x in [-1.35,-.8,-.25,.3,.85,1.4]:
                cylinder('Mining road wheel',(x,side*1.15,.28),.23,.055,dark,'Y')
                cylinder('Axle cap',(x,side*1.185,.28),.085,.035,edge,'Y',12)
                box('Track shoe',(x,side*.9,.575),(.29,.47,.06),edge,.012)
            box('Armored track skirt',(-.1,side*.89,.68),(3.3,.53,.16),armor,.035)
        box('Heavy chassis',(-.05,0,.64),(3.35,1.5,.4),armor,.075)
        for side in [-1,1]:
            cylinder('Crusher motor',(1.55,side*.57,.52),.23,.32,dark,'X')
            cylinder('Crusher head',(1.78,side*.57,.52),.3,.14,edge,'X',12)
            for a in range(6):
                angle=a*math.tau/6
                box('Crusher tooth',(1.85,side*.57+math.cos(angle)*.25,.52+math.sin(angle)*.25),(.17,.1,.1),hazard,.014)
    elif args.faction=='Veil':
        for side in [-1,1]:
            for x in [-1.2,0,1.2]:
                cylinder('Mining tire',(x,side*.85,.33),.34,.3,rubber,'Y')
                cylinder('Wheel hub',(x,side*1.01,.33),.2,.035,edge,'Y')
                cylinder('Hub inset',(x,side*1.035,.33),.09,.025,dark,'Y')
                box('Wheel arch',(x,side*.82,.73),(.82,.42,.11),armor,.045)
        armor_hull('Tapered truck deck',[(-1.55,-.7),(1.25,-.7),(1.65,0),(1.25,.7),(-1.55,.7)],.39,.78,.92,armor)
        for side in [-1,1]:
            arm=box('Intake arm',(1.35,side*.56,.84),(.93,.12,.14),edge,.025);arm.rotation_euler[2]=-side*.27
            box('Suction scoop',(1.81,side*.44,.65),(.3,.34,.35),dark,.04)
            box('Scoop rim',(1.97,side*.44,.65),(.035,.32,.24),edge,.01)
    else:
        armor_hull('Miner hover deck',[(-1.6,-.7),(.8,-.85),(1.65,0),(.8,.85),(-1.6,.7),(-1.8,0)],.3,.68,.9,armor)
        for side in [-1,1]:
            for x in [-1.12,.95]:
                cylinder('Cargo lift pod',(x,side*.88,.32),.38,.3,dark)
                cylinder('Lift band',(x,side*.88,.2),.355,.045,light)
                cylinder('Lift shell',(x,side*.88,.53),.34,.16,armor)
        bpy.ops.mesh.primitive_torus_add(major_radius=.43,minor_radius=.07,major_segments=32,minor_segments=8,location=(1.5,0,.72),rotation=(0,math.pi/2,0))
        finish(bpy.context.object,'Induction collector',edge)
        cylinder('Collector throat',(1.4,0,.72),.29,.35,dark,'X')
        cylinder('Collector glow',(1.61,0,.72),.23,.025,light,'X')
    # The bay stays empty in the atlas; actual carried ore is drawn from Cargo at runtime.
    box('Hopper floor',(-.68,0,.8),(1.65,1.25,.16),cargo,.025)
    for side in [-1,1]:
        box('Hopper wall',(-.68,side*.66,1.08),(1.77,.13,.56),armor,.03)
        for x in [-1.35,-.8,-.25]:box('Hopper rib',(x,side*.74,1.06),(.07,.045,.54),edge,.008)
        box('Top hopper rim',(-.68,side*.66,1.39),(1.8,.17,.1),edge,.018)
        box('Warning stripe',(-.65,side*.747,1.15),(.65,.02,.13),hazard,.005)
        box('Rear light',(-1.59,side*.48,.82),(.025,.16,.085),amber,.005)
    box('Hopper tailgate',(-1.52,0,1.1),(.13,1.24,.55),armor,.035)
    armor_hull('Sloped operator cab',[(.23,-.53),(1.12,-.53),(1.43,-.34),(1.43,.34),(1.12,.53),(.23,.53)],.78,1.58,.77,armor)
    glass=box('Front glazing',(1.22,0,1.29),(.07,.73,.36),recess,.03);glass.rotation_euler[1]=-.35
    box('Cab roof',(.7,0,1.6),(.83,.84,.08),edge,.025)
    for side in [-1,1]:
        box('Side window',(.63,side*.46,1.33),(.47,.035,.25),recess,.02)
        box('Headlamp',(1.3,side*.38,.88),(.05,.13,.08),light,.008)

elif args.unit=='Medic':
    # Three noncombat silhouettes: tracked workshop, mobile service van, annular emitter.
    if args.faction=='Bastion':
        for side in [-1,1]:
            box('Workshop track',(0,side*.9,.25),(3.15,.45,.46),rubber,.13)
            for x in [-1.2,-.6,0,.6,1.2]:
                cylinder('Road wheel',(x,side*1.14,.26),.2,.04,dark,'Y')
                cylinder('Wheel hub',(x,side*1.17,.26),.075,.035,edge,'Y',12)
            box('Armored skirt',(0,side*.91,.53),(3.2,.48,.19),armor,.045)
            for x in [-1.1,-.5,.1,.7,1.3]:
                box('Skirt panel',(x,side*1.16,.53),(.46,.05,.17),edge,.014)
        box('Workshop chassis',(0,0,.62),(3.1,1.45,.35),armor,.08)
        box('Tool cabinet',(-.75,0,1.0),(1.25,1.3,.55),armor,.045)
        for z in [.85,1.02,1.19]:
            box('Drawer face',(-.75,-.67,z),(1.1,.04,.13),edge,.01)
            box('Drawer pull',(-.75,-.71,z),(.23,.045,.025),dark,.005)
        cylinder('Crane pedestal',(-.7,.42,1.4),.16,.6,dark)
        box('Folded hydraulic boom',(-.15,.42,1.69),(1.5,.18,.18),edge,.035)
        cylinder('Boom pivot',(-.7,.42,1.65),.13,.22,armor,'Y')
        cylinder('Repair tool',(.62,.42,1.49),.08,.33,dark)
    elif args.faction=='Veil':
        for side in [-1,1]:
            for x in [-1.12,0,1.12]:
                cylinder('Road tire',(x,side*.75,.29),.3,.24,rubber,'Y')
                cylinder('Wheel rim',(x,side*.88,.29),.16,.025,edge,'Y')
                box('Wheel arch',(x,side*.73,.61),(.7,.31,.1),armor,.035)
        armor_hull('Tapered service chassis',[(-1.5,-.61),(.9,-.61),(1.6,-.3),(1.6,.3),(.9,.61),(-1.5,.61)],.34,.82,.82,armor)
        for side in [-1,1]:
            box('Removable service pack',(-.65,side*.49,1.0),(1.12,.35,.39),edge,.055)
            for x in [-1,-.72,-.44]:box('Pack seam',(x,side*.49,1.205),(.018,.27,.012),dark,.003)
        cylinder('Gimbal socket',(-.7,0,1.07),.22,.45,dark)
        box('Articulated diagnostic arm',(-.15,0,1.33),(1.2,.13,.15),edge,.025)
        box('Scanner head',(.48,0,1.27),(.23,.28,.25),recess,.03)
        box('Scanner aperture',(.603,0,1.27),(.016,.2,.12),light,.004)
    else:
        armor_hull('Service hover deck',[(-1.5,-.65),(.9,-.8),(1.5,0),(.9,.8),(-1.5,.65),(-1.7,0)],.3,.64,.85,armor)
        for side in [-1,1]:
            for x in [-1,.8]:
                cylinder('Lift pod',(x,side*.77,.32),.36,.25,dark)
                cylinder('Lift band',(x,side*.77,.2),.33,.045,light)
                cylinder('Lift crown',(x,side*.77,.48),.32,.12,armor)
        cylinder('Link pedestal',(-.55,0,.85),.45,.5,dark)
        bpy.ops.mesh.primitive_torus_add(major_radius=.52,minor_radius=.085,major_segments=40,minor_segments=10,location=(-.55,0,1.35))
        finish(bpy.context.object,'Harmonic repair ring',edge)
        cylinder('Link core',(-.55,0,1.19),.19,.57,light)
        for side in [-1,1]:
            box('Link arm',(-.4,side*.52,1.04),(.9,.12,.14),armor,.025)
            cylinder('Link node',(.05,side*.52,1.16),.12,.18,light)
    if args.faction!='Resonance':
        armor_hull('Sloped driver cabin',[(.3,-.53),(1.45,-.53),(1.62,0),(1.45,.53),(.3,.53)],.7,1.28,.77,armor)
        box('Cabin glazing',(1.23,0,1.23),(.16,.72,.2),recess,.025)
        for side in [-1,1]:box('Head lamp',(1.51,side*.36,.78),(.06,.14,.08),light,.01)
        # Neutral service stripe is deliberately not a medical red-cross emblem.
        box('Service roof stripe',(.64,0,1.295),(.13,.59,.025),edge,.008)
    for side in [-1,1]:
        box('Rear warning light',(-1.49,side*.44,.72),(.04,.14,.07),amber,.008)

elif args.unit=='Artillery':
    if args.faction=='Bastion':
        # Broad tracked siege carriage with an elevated breech and recoil buffers.
        for side in [-1,1]:
            box('Siege track',(0,side*1.03,.25),(3.8,.6,.5),rubber,.16)
            for x in [-1.5,-1,-.5,0,.5,1,1.5]:
                cylinder('Road wheel',(x,side*1.35,.28),.23,.06,dark,'Y')
                cylinder('Wheel cap',(x,side*1.39,.28),.11,.025,edge,'Y')
            box('Deep skirt',(0,side*1.05,.62),(3.7,.65,.3),armor,.06)
            for x in [-1.45,-.75,-.05,.65,1.35]:
                box('Skirt segment',(x,side*1.39,.58),(.62,.06,.26),edge,.02)
        armor_hull('Siege deck',[(-1.9,-.8),(1.5,-.8),(1.9,0),(1.5,.8),(-1.9,.8)],.4,.88,.91,armor)
        box('Rear ammunition locker',(-1.35,0,1.0),(.8,1.35,.4),armor,.05)
        layer='turret'
        cylinder('Heavy turntable',(-.3,0,.95),.7,.18,dark)
        armor_hull('Raised breech',[(-1.1,-.62),(.55,-.62),(.8,0),(.55,.62),(-1.1,.62)],1.0,1.55,.85,armor)
        cylinder('Heavy gun',(1.85,0,1.4),.13,2.5,edge,'X')
        for side in [-1,1]:
            cylinder('Recoil buffer',(.6,side*.3,1.4),.12,1.25,dark,'X')
            box('Recoil sleeve',(.1,side*.3,1.4),(.7,.29,.29),armor,.04)
        box('Vented muzzle',(3.0,0,1.4),(.32,.38,.3),armor,.025)
        cylinder('Muzzle aperture',(3.165,0,1.4),.1,.018,dark,'X')
    elif args.faction=='Veil':
        # Six-wheel precision rail platform, substantially narrower than the siege carriage.
        for side in [-1,1]:
            for x in [-1.35,0,1.35]:
                cylinder('Independent tire',(x,side*.94,.3),.31,.28,rubber,'Y')
                cylinder('Inset hub',(x,side*1.09,.3),.18,.02,edge,'Y')
                box('Wheel fender',(x,side*.92,.66),(.72,.42,.12),armor,.04)
        armor_hull('Precision chassis',[(-1.85,-.72),(1.5,-.72),(1.9,-.3),(1.9,.3),(1.5,.72),(-1.85,.72)],.35,.85,.74,armor)
        box('Rear capacitor bank',(-1.3,0,.9),(.78,1.0,.3),dark,.04)
        for i in range(7):box('Capacitor fin',(-1.62+i*.1,0,1.08),(.045,.94,.1),edge,.008)
        layer='turret'
        cylinder('Rail swivel',(-.3,0,.84),.55,.16,dark)
        armor_hull('Low rail cradle',[(-.9,-.48),(.8,-.48),(1,0),(.8,.48),(-.9,.48)],.91,1.28,.8,armor)
        for side in [-1,1]:
            box('Accelerator rail',(1.5,side*.19,1.35),(3.0,.16,.19),edge,.02)
            box('Rail groove',(1.55,side*.19,1.46),(2.65,.055,.018),dark,.006)
        box('Muzzle bridge',(3.04,0,1.35),(.14,.58,.3),armor,.018)
        box('Sight module',(-.2,-.48,1.38),(.45,.2,.25),dark,.03)
        box('Sight lens',(.032,-.48,1.38),(.015,.12,.15),light,.003)
    else:
        # Annular hovering siege emitter, with visible induction stacks rather than a gun turret.
        armor_hull('Floating hex carriage',[(-1.65,-.8),(.85,-1.05),(1.8,0),(.85,1.05),(-1.65,.8),(-1.95,0)],.35,.8,.85,armor)
        for side in [-1,1]:
            for x in [-1.2,.9]:
                cylinder('Lift drum',(x,side*.88,.35),.48,.3,dark)
                cylinder('Lift band',(x,side*.88,.2),.45,.06,light)
                cylinder('Pod crown',(x,side*.88,.54),.4,.15,armor)
        layer='turret'
        cylinder('Emitter pedestal',(-.25,0,.93),.7,.25,dark)
        for z in [1.03,1.28,1.53]:
            cylinder('Induction flange',(-.25,0,z),.65,.1,edge)
            cylinder('Signal core',(-.25,0,z+.09),.47,.1,light)
        cylinder('Core crown',(-.25,0,1.73),.56,.16,armor,vertices=12)
        cylinder('Pulse spine',(1.65,0,1.4),.13,2.9,dark,'X')
        for x in [.55,1.0,1.45,1.9,2.35,2.8]:
            cylinder('Pulse coil',(x,0,1.4),.26,.1,armor,'X',16)
            cylinder('Coil edge',(x+.055,0,1.4),.23,.025,light,'X',16)
        cylinder('Emitter mouth',(3.12,0,1.4),.19,.12,edge,'X')
        cylinder('Emitter aperture',(3.183,0,1.4),.11,.014,dark,'X')
    layer='hull'
    for side in [-1,1]:
        box('Navigation light',(1.5,side*.62,.85),(.12,.12,.07),light,.015)
        box('Rear lamp',(-1.72,side*.6,.8),(.05,.14,.08),amber,.01)

elif args.unit=='Marauder':
    aircraft_surface(armor)
    if args.faction=='Bastion':
        # Deep armored gunship: broad fuselage, twin stub wings and a shrouded four-blade rotor.
        armor_hull('Gunship fuselage',[(-1.35,-.46),(.55,-.58),(1.45,-.3),(1.7,0),(1.45,.3),(.55,.58),(-1.35,.46),(-1.6,0)],-.18,.48,.82,armor)
        armor_hull('Tandem canopy',[(.3,-.32),(1.05,-.3),(1.4,0),(1.05,.3),(.3,.32)],.48,.74,.72,recess)
        box('Rotor pylon',(-.3,0,.62),(.44,.44,.42),dark,.03)
        cylinder('Mast collar',(-.3,0,.86),.24,.14,armor)
        # Machined blades on a visible hub, not a solid black cross: the rotor has to read as a
        # rotating assembly at gameplay zoom instead of a hole in the silhouette.
        for blade in range(4):
            part=box('Rotor blade',(-.3,0,.98),(2.45,.115,.032),edge,.006);part.rotation_euler[2]=blade*math.tau/4
        cylinder('Rotor hub',(-.3,0,.99),.19,.09,armor)
        cylinder('Hub cap',(-.3,0,1.04),.1,.04,dark)
        ring('Rotor shroud',(-.3,0,.92),1.36,.105,armor)
        ring('Shroud lip',(-.3,0,1.0),1.46,.026,edge)
        for sign in [-1,1]:
            points=[(.4,sign*.38),(-.5,sign*1.42),(-1.12,sign*1.36),(-.8,sign*.4)]
            if sign<0:points.reverse()
            armor_hull('Stub wing',points,.02,.22,.92,armor)
            cylinder('Rocket pod',(-.12,sign*1.16,.28),.19,.86,dark,'X')
            cylinder('Pod face',(.31,sign*1.16,.28),.15,.03,edge,'X')
            box('Wing pylon',(-.2,sign*.9,.18),(.5,.16,.14),edge,.02)
        box('Chin gun',(1.5,0,-.02),(.7,.24,.22),dark,.03)
        cylinder('Gun barrel',(1.95,0,-.02),.06,.5,edge,'X')
        armor_hull('Tail boom',[(-1.5,-.2),(-2.35,-.12),(-2.35,.12),(-1.5,.2)],.02,.22,.82,armor)
        box('Tail fin',(-2.2,0,.48),(.4,.06,.5),armor,.02)
        box('Tail rotor',(-2.35,0,.3),(.06,.5,.5),dark,.01)
    elif args.faction=='Veil':
        # Narrow ducted-fan gunship: one lift fan and long outboard weapon booms.
        armor_hull('Slender fuselage',[(-1.6,-.28),(.7,-.34),(1.6,-.16),(1.85,0),(1.6,.16),(.7,.34),(-1.6,.28),(-1.85,0)],-.12,.3,.8,armor)
        armor_hull('Sensor canopy',[(.35,-.22),(1.05,-.2),(1.32,0),(1.05,.2),(.35,.22)],.3,.54,.74,recess)
        ring('Lift duct',(-.5,0,.36),1.05,.13,armor)
        ring('Duct lip',(-.5,0,.44),1.16,.03,edge)
        cylinder('Fan hub',(-.5,0,.36),.2,.16,dark)
        for blade in range(6):
            part=box('Fan blade',(-.5,0,.38),(1.0,.16,.04),edge,.008);part.rotation_euler[2]=blade*math.tau/6
        for sign in [-1,1]:
            box('Weapon boom',(-.55,sign*.95,.06),(1.7,.14,.13),armor,.03)
            cylinder('Rail gun',(.35,sign*.95,.06),.05,1.0,dark,'X')
            box('Ammo cell',(-.9,sign*.95,.16),(.4,.2,.14),edge,.02)
        armor_hull('Tail boom',[(-1.62,-.16),(-2.4,-.09),(-2.4,.09),(-1.62,.16)],0,.18,.84,armor)
        box('Tail fin',(-2.28,0,.4),(.34,.05,.42),armor,.015)
    else:
        # Resonance hover gunship: annular lift body with paired signal emitters.
        ring('Annular lift body',(-.35,0,.1),1.02,.19,armor)
        ring('Outer machined rim',(-.35,0,.14),1.17,.028,edge)
        ring('Induction rail',(-.35,0,.075),.84,.035,light)
        armor_hull('Central keel',[(-1.5,-.26),(.9,-.32),(1.75,0),(.9,.32),(-1.5,.26)],-.1,.32,.83,armor)
        cylinder('Signal core',(-.35,0,.36),.32,.16,dark)
        cylinder('Core cap',(-.35,0,.47),.26,.06,edge)
        for sign in [-1,1]:
            box('Emitter arm',(-.3,sign*.72,.34),(.9,.5,.12),armor,.03)
            cylinder('Emitter coil',(.2,sign*.72,.34),.16,.5,edge,'X')
            cylinder('Emitter aperture',(.46,sign*.72,.34),.1,.03,light,'X')
        cylinder('Pulse lance',(1.2,0,.06),.09,1.3,dark,'X')
        for x in [.75,1.05,1.35,1.65]:cylinder('Lance coil',(x,0,.06),.14,.06,edge,'X')

elif args.unit=='Skyhammer':
    aircraft_surface(armor)
    if args.faction=='Bastion':
        # Thick armored delta with a single heavy centreline ordnance body.
        armor_hull('Strike fuselage',[(-1.9,-.34),(.5,-.42),(1.7,-.22),(2.05,0),(1.7,.22),(.5,.42),(-1.9,.34),(-2.15,0)],-.12,.36,.84,armor)
        armor_hull('Armored canopy',[(.5,-.26),(1.25,-.22),(1.6,0),(1.25,.22),(.5,.26)],.36,.6,.76,recess)
        for sign in [-1,1]:
            points=[(.45,sign*.34),(-.95,sign*1.75),(-1.55,sign*1.6),(-1.05,sign*.36)]
            if sign<0:points.reverse()
            armor_hull('Delta wing',points,-.02,.14,.93,armor)
            cylinder('Wing engine',(-.85,sign*.75,.06),.24,1.5,armor,'X')
            cylinder('Exhaust',(-1.62,sign*.75,.06),.18,.05,dark,'X')
            cylinder('Nozzle lip',(-1.58,sign*.75,.06),.24,.06,edge,'X')
            box('Hardpoint',(-.35,sign*.95,-.14),(.5,.2,.12),edge,.02)
        box('Belly ordnance',(-.4,0,-.24),(2.3,.5,.36),dark,.05)
        box('Ordnance nose',(.78,0,-.24),(.2,.42,.3),edge,.03)
        for sign in [-1,1]:box('Tail fin',(-1.75,sign*.5,.55),(.5,.06,.62),armor,.02)
        box('Dorsal spine',(-.9,0,.42),(1.1,.2,.14),armor,.02)
    elif args.faction=='Veil':
        # Long dart interceptor: narrow fuselage and far-swept thin wings.
        armor_hull('Dart fuselage',[(-1.95,-.22),(.6,-.26),(1.8,-.12),(2.15,0),(1.8,.12),(.6,.26),(-1.95,.22),(-2.2,0)],-.08,.24,.78,armor)
        armor_hull('Sensor canopy',[(.5,-.17),(1.3,-.14),(1.62,0),(1.3,.14),(.5,.17)],.24,.44,.72,recess)
        for sign in [-1,1]:
            points=[(.35,sign*.2),(-1.35,sign*1.9),(-1.95,sign*1.7),(-1.15,sign*.22)]
            if sign<0:points.reverse()
            armor_hull('Swept wing',points,-.02,.1,.95,armor)
            cylinder('Vector nozzle',(-1.55,sign*.42,.1),.17,1.1,armor,'X')
            cylinder('Nozzle cap',(-2.08,sign*.42,.1),.13,.04,dark,'X')
            cylinder('Rail launcher',(.15,sign*.62,-.08),.08,.9,edge,'X')
        box('Ventral blade',(-.7,0,-.16),(1.9,.28,.16),edge,.03)
        box('Canard',(1.1,0,.05),(.6,1.5,.06),armor,.02)
    else:
        # Resonance strike craft: blade wing and a charged lance instead of ordnance.
        ring('Lift annulus',(-.55,0,.08),1.0,.17,armor)
        ring('Annulus rim',(-.55,0,.12),1.15,.026,edge)
        ring('Induction rail',(-.55,0,.06),.83,.032,light)
        armor_hull('Blade fuselage',[(-1.7,-.24),(.7,-.3),(1.85,0),(.7,.3),(-1.7,.24)],-.08,.28,.8,armor)
        cylinder('Lance housing',(1.3,0,.06),.16,.9,armor,'X')
        for x in [1.0,1.3,1.6,1.9]:cylinder('Accelerator ring',(x,0,.06),.21,.05,edge,'X')
        cylinder('Muzzle aperture',(2.3,0,.06),.1,.02,dark,'X')
        for sign in [-1,1]:
            points=[(.3,sign*.22),(-1.2,sign*1.8),(-1.8,sign*1.62),(-1.0,sign*.24)]
            if sign<0:points.reverse()
            armor_hull('Blade wing',points,-.02,.1,.95,armor)
            box('Wing emitter',(-.75,sign*1.15,.14),(.7,.22,.08),light,.02)
        box('Dorsal keel',(-.9,0,.36),(1.2,.18,.12),armor,.02)

elif args.unit=='Lifter':
    aircraft_surface(armor)
    if args.faction=='Bastion':
        # Boxy quad-rotor transport with a rear loading ramp.
        armor_hull('Cargo fuselage',[(-2.0,-.62),(1.3,-.66),(1.85,-.4),(1.95,0),(1.85,.4),(1.3,.66),(-2.0,.62),(-2.2,0)],-.16,.66,.9,armor)
        armor_hull('Flight deck',[(.4,-.42),(1.3,-.4),(1.6,0),(1.3,.4),(.4,.42)],.66,.92,.74,recess)
        box('Loading ramp',(-1.95,0,.2),(.5,1.05,.9),edge,.04)
        for sign in [-1,1]:
            for x in [-1.1,1.0]:
                box('Rotor pylon',(x,sign*.95,.72),(.4,.6,.34),dark,.04)
                ring('Duct shroud',(x,sign*1.25,.86),.62,.11,armor)
                ring('Duct lip',(x,sign*1.25,.95),.68,.028,edge)
                for blade in range(4):
                    part=box('Rotor blade',(x,sign*1.25,.88),(1.1,.14,.04),edge,.008);part.rotation_euler[2]=blade*math.tau/4
        for sign in [-1,1]:box('Landing strut',(-.4,sign*.5,-.2),(.16,.16,.34),dark,.02)
        box('Dorsal spine',(-.6,0,.72),(1.6,.3,.12),armor,.02)
    elif args.faction=='Veil':
        # Twin-boom lifter: slim hull, two long booms carrying four lift fans.
        armor_hull('Slim hull',[(-1.95,-.42),(1.35,-.46),(1.9,-.26),(2.0,0),(1.9,.26),(1.35,.46),(-1.95,.42),(-2.1,0)],-.1,.4,.84,armor)
        armor_hull('Cockpit',[(.55,-.3),(1.4,-.28),(1.7,0),(1.4,.28),(.55,.3)],.4,.64,.72,recess)
        for sign in [-1,1]:
            armor_hull('Twin boom',[(-2.1,sign*.62),(-1.3,sign*.86),(1.0,sign*.86),(1.6,sign*.62),(-1.3,sign*.5)],.02,.3,.86,armor)
            for x in [-.9,.3]:
                ring('Lift duct',(x,sign*1.5,.42),.6,.11,armor)
                ring('Duct lip',(x,sign*1.5,.5),.66,.026,edge)
                cylinder('Fan hub',(x,sign*1.5,.42),.14,.14,dark)
                for blade in range(5):
                    part=box('Fan blade',(x,sign*1.5,.44),(.55,.12,.035),edge,.006);part.rotation_euler[2]=blade*math.tau/5
            box('Boom strut',(-.5,sign*1.06,.2),(1.7,.16,.14),edge,.02)
        box('Cargo clamp',(-1.5,0,.1),(.8,.5,.24),edge,.03)
    else:
        # Resonance hover transport: one broad lift platform and no rotating parts.
        ring('Lift platform',(-.35,0,.08),1.42,.22,armor)
        ring('Platform rim',(-.35,0,.13),1.62,.03,edge)
        ring('Inner induction rail',(-.35,0,.05),1.12,.04,light)
        armor_hull('Cargo keel',[(-2.05,-.5),(1.3,-.56),(1.95,-.3),(2.05,0),(1.95,.3),(1.3,.56),(-2.05,.5),(-2.25,0)],-.14,.52,.86,armor)
        cylinder('Signal core',(-.35,0,.62),.4,.2,dark)
        cylinder('Core cap',(-.35,0,.76),.3,.07,edge)
        for angle in [0,math.pi/2,math.pi,3*math.pi/2]:
            x=-.35+math.cos(angle);y=math.sin(angle)
            part=box('Ring panel',(x,y,.36),(.42,.26,.11),armor,.04);part.rotation_euler[2]=angle
            box('Ring sensor',(x,y,.44),(.09,.085,.035),light,.012)
        box('Cargo cradle',(-1.4,0,.02),(1.1,.9,.26),edge,.04)
        for sign in [-1,1]:box('Stabiliser fin',(-1.75,sign*.42,.72),(.6,.06,.5),armor,.02)

elif args.unit=='Wisp':
    aircraft_surface(armor)
    # Small unarmed scout: a quad-rotor sensor pod, deliberately unlike the Hornet's lift body so a
    # recon drone and an attack drone are never confused at gameplay zoom.
    if args.faction=='Bastion':
        armor_hull('Sensor pod',[(-.85,-.42),(.5,-.5),(.95,-.24),(1.0,0),(.95,.24),(.5,.5),(-.85,.42),(-1.0,0)],-.06,.36,.84,armor)
        armor_hull('Camera blister',[(.35,-.24),(.95,-.2),(1.2,0),(.95,.2),(.35,.24)],.36,.54,.72,recess)
    elif args.faction=='Veil':
        armor_hull('Slim sensor pod',[(-1.0,-.28),(.6,-.34),(1.3,-.14),(1.5,0),(1.3,.14),(.6,.34),(-1.0,.28),(-1.2,0)],-.04,.26,.8,armor)
        ring('Recessed optic',(.5,0,.3),.26,.07,dark)
    else:
        ring('Sensor annulus',(-.2,0,.12),.72,.14,armor)
        ring('Annulus rim',(-.2,0,.2),.84,.024,edge)
        armor_hull('Signal keel',[(-.9,-.2),(.6,-.24),(1.15,0),(.6,.24),(-.9,.2)],-.02,.28,.82,armor)
    for sign in [-1,1]:
        for x in [-.55,.45]:
            box('Rotor arm',(x,sign*.5,.18),(.34,.62,.09),dark,.02)
            ring('Rotor shroud',(x,sign*.86,.28),.34,.06,armor)
            ring('Shroud lip',(x,sign*.86,.33),.38,.018,edge)
            for blade in range(3):
                part=box('Rotor blade',(x,sign*.86,.3),(.58,.075,.022),edge,.005);part.rotation_euler[2]=blade*math.tau/3
    box('Antenna mast',(-.75,0,.5),(.05,.05,.34),edge,.008)

elif args.unit=='Kestrel':
    aircraft_surface(armor)
    # Air-superiority interceptor: twin engines, long nose and no ground-attack ordnance, so it reads
    # as a different role from the delta-wing Skyhammer and the gunship Marauder.
    if args.faction=='Bastion':
        armor_hull('Interceptor fuselage',[(-1.85,-.3),(.6,-.38),(1.75,-.2),(2.15,0),(1.75,.2),(.6,.38),(-1.85,.3),(-2.05,0)],-.1,.32,.84,armor)
        armor_hull('Cockpit',[(.55,-.24),(1.35,-.2),(1.7,0),(1.35,.2),(.55,.24)],.32,.54,.74,recess)
        for sign in [-1,1]:
            points=[(.5,sign*.3),(-.7,sign*1.5),(-1.35,sign*1.42),(-.85,sign*.32)]
            if sign<0:points.reverse()
            armor_hull('Swept wing',points,0,.12,.93,armor)
            cylinder('Engine nacelle',(-1.15,sign*.62,.1),.2,1.45,armor,'X')
            cylinder('Afterburner',(-1.88,sign*.62,.1),.15,.05,dark,'X')
            cylinder('Nozzle lip',(-1.84,sign*.62,.1),.2,.055,edge,'X')
            box('Missile rail',(.35,sign*.72,-.02),(.9,.14,.1),edge,.02)
            cylinder('Air missile',(.7,sign*.72,-.02),.06,.75,armor,'X')
        for sign in [-1,1]:box('Tail fin',(-1.5,sign*.42,.48),(.44,.05,.5),armor,.018)
        box('Ventral strake',(-.9,0,-.14),(1.4,.24,.14),edge,.025)
    elif args.faction=='Veil':
        armor_hull('Needle fuselage',[(-2.0,-.2),(.7,-.24),(1.9,-.1),(2.3,0),(1.9,.1),(.7,.24),(-2.0,.2),(-2.25,0)],-.06,.22,.78,armor)
        armor_hull('Sensor canopy',[(.6,-.16),(1.4,-.13),(1.75,0),(1.4,.13),(.6,.16)],.22,.4,.72,recess)
        for sign in [-1,1]:
            points=[(.4,sign*.18),(-1.5,sign*1.65),(-1.95,sign*1.5),(-1.25,sign*.2)]
            if sign<0:points.reverse()
            armor_hull('Razor wing',points,0,.08,.95,armor)
            cylinder('Vector thruster',(-1.7,sign*.38,.08),.14,1.15,armor,'X')
            cylinder('Thruster cap',(-2.28,sign*.38,.08),.11,.04,dark,'X')
            box('Rail launcher',(.45,sign*.5,-.06),(.8,.1,.08),edge,.015)
        box('Canard',(1.2,0,.04),(.5,1.25,.05),armor,.018)
    else:
        ring('Lift annulus',(-.6,0,.07),.92,.16,armor)
        ring('Annulus rim',(-.6,0,.11),1.06,.024,edge)
        ring('Induction rail',(-.6,0,.05),.76,.03,light)
        armor_hull('Blade fuselage',[(-1.7,-.22),(.7,-.26),(1.9,0),(.7,.26),(-1.7,.22)],-.06,.24,.8,armor)
        for sign in [-1,1]:
            points=[(.35,sign*.2),(-1.05,sign*1.55),(-1.6,sign*1.4),(-.95,sign*.22)]
            if sign<0:points.reverse()
            armor_hull('Blade wing',points,0,.09,.95,armor)
            cylinder('Emitter lance',(.9,sign*.5,0),.07,.8,edge,'X')
        box('Dorsal keel',(-.85,0,.3),(1.1,.16,.1),armor,.018)

elif args.unit=='Atlas':
    # Heavy transporter-erector-launcher: six wheels, a raised launch rail and one large missile. The
    # missile is the silhouette, which is what separates it from the tracked siege carriage.
    if args.faction=='Bastion':
        for side in [-1,1]:
            for x in [-1.5,0,1.5]:
                cylinder('Heavy wheel',(x,side*1.0,.34),.34,.3,rubber,'Y')
                cylinder('Wheel hub',(x,side*1.16,.34),.2,.03,edge,'Y')
                box('Axle guard',(x,side*.98,.72),(.7,.44,.14),armor,.04)
        armor_hull('Launcher chassis',[(-2.0,-.78),(1.2,-.82),(1.9,-.5),(2.05,0),(1.9,.5),(1.2,.82),(-2.0,.78),(-2.2,0)],.3,.92,.9,armor)
        armor_hull('Driver cab',[(1.1,-.55),(1.95,-.5),(2.2,0),(1.95,.5),(1.1,.55)],.92,1.42,.76,armor)
        box('Cab glazing',(2.05,0,1.2),(.18,.8,.3),recess,.025)
        box('Erector trunnion',(-.5,0,1.05),(.9,1.5,.3),dark,.04)
        box('Launch rail',(-.55,0,1.5),(3.2,.34,.2),edge,.03)
        cylinder('Missile body',(-.5,0,1.78),.32,3.0,armor,'X')
        cylinder('Missile nose',(1.15,0,1.78),.32,.42,edge,'X')
        for x in [-1.6,-.9,-.2]:box('Fin set',(x,0,1.5),(.5,.9,.06),edge,.02)
        box('Exhaust bell',(-2.05,0,1.78),(.4,.62,.62),dark,.05)
    elif args.faction=='Veil':
        for side in [-1,1]:
            for x in [-1.6,.4]:
                cylinder('Low wheel',(x,side*.92,.3),.3,.26,rubber,'Y')
                cylinder('Inset hub',(x,side*1.06,.3),.17,.02,edge,'Y')
            box('Fender',(0,side*.9,.6),(3.9,.4,.12),armor,.03)
        armor_hull('Slim chassis',[(-2.1,-.66),(1.3,-.7),(2.0,-.42),(2.15,0),(2.0,.42),(1.3,.7),(-2.1,.66),(-2.3,0)],.26,.8,.88,armor)
        armor_hull('Cab',[(1.2,-.46),(2.0,-.42),(2.25,0),(2.0,.42),(1.2,.46)],.8,1.2,.76,recess)
        box('Rail trunnion',(-.6,0,.9),(.8,1.3,.24),dark,.03)
        for side in [-1,1]:box('Accelerator rail',(-.6,side*.2,1.25),(3.4,.16,.16),edge,.02)
        cylinder('Precision missile',(-.6,0,1.45),.26,3.2,armor,'X')
        cylinder('Sharp nose',(1.15,0,1.45),.26,.4,edge,'X')
        box('Fin pair',(-1.8,0,1.2),(.4,.8,.05),edge,.015)
    else:
        ring('Hover skirt',(-.5,0,.14),1.2,.2,armor)
        ring('Skirt rim',(-.5,0,.19),1.36,.026,edge)
        ring('Induction rail',(-.5,0,.1),.94,.034,light)
        armor_hull('Carrier keel',[(-2.1,-.62),(1.3,-.66),(2.0,-.4),(2.15,0),(2.0,.4),(1.3,.66),(-2.1,.62),(-2.3,0)],.24,.76,.87,armor)
        cylinder('Signal core',(-.5,0,.9),.34,.2,dark)
        cylinder('Core cap',(-.5,0,1.04),.26,.06,edge)
        cylinder('Lance tube',(-.5,0,1.3),.3,3.3,armor,'X')
        for x in [-1.6,-.8,0,.8]:cylinder('Focusing ring',(x,0,1.3),.4,.07,edge,'X')
        cylinder('Emitter aperture',(1.3,0,1.3),.24,.05,light,'X')

elif args.unit=='Tidebreaker':
    # Coastal frigate: long hull, raised bow, gun turret forward and a mast. Waterline stays flat so
    # the same body works from any heading.
    if args.faction=='Bastion':
        armor_hull('Frigate hull',[(-2.4,-.62),(1.4,-.72),(2.3,-.4),(2.6,0),(2.3,.4),(1.4,.72),(-2.4,.62),(-2.7,0)],.0,.7,.9,armor)
        armor_hull('Raised bow',[(1.4,-.6),(2.3,-.36),(2.6,0),(2.3,.36),(1.4,.6)],.7,1.1,.78,armor)
        armor_hull('Bridge',[(-.4,-.5),(.7,-.54),(1.0,-.3),(1.05,0),(1.0,.3),(.7,.54),(-.4,.5),(-.6,0)],.7,1.5,.8,armor)
        box('Bridge glazing',(.85,0,1.35),(.2,.7,.24),recess,.02)
        cylinder('Gun turret',(1.85,0,1.0),.42,.24,edge)
        cylinder('Naval gun',(2.5,0,1.05),.1,1.3,dark,'X')
        box('VLS block',(-1.9,0,.85),(1.0,1.0,.26),armor,.04)
        for i in range(4):box('VLS cell',(-2.2+i*.22,0,.99),(.14,.86,.03),dark,.006)
        cylinder('Mast',(-.6,0,1.9),.07,.9,edge)
        box('Radar panel',(-.6,0,2.4),(.1,.7,.4),dark,.02)
        box('Stern deck',(-2.6,0,.72),(.6,1.0,.2),armor,.03)
    elif args.faction=='Veil':
        # Kept inside the 6.8-unit orthographic frame: a dimetric projection adds the beam to the
        # length, so a hull and outriggers sized for the model axes overflow the rendered frame.
        armor_hull('Trimaran hull',[(-2.15,-.44),(1.3,-.5),(2.05,-.28),(2.35,0),(2.05,.28),(1.3,.5),(-2.15,.44),(-2.4,0)],.0,.56,.9,armor)
        for side in [-1,1]:
            armor_hull('Outrigger',[(-1.7,side*.72),(-.35,side*.88),(1.0,side*.88),(1.55,side*.68),(-.5,side*.56)],.0,.34,.88,armor)
            box('Outrigger strut',(-.35,side*.6,.5),(2.2,.12,.1),edge,.02)
        armor_hull('Low bridge',[(-.25,-.34),(.7,-.38),(.95,-.2),(1.0,0),(.95,.2),(.7,.38),(-.25,.34),(-.42,0)],.56,1.15,.8,armor)
        armor_hull('Canopy',[(.45,-.26),(.9,-.22),(1.12,0),(.9,.22),(.45,.26)],1.15,1.34,.72,recess)
        cylinder('Rail turret',(1.75,0,.8),.3,.2,edge)
        for side in [-1,1]:box('Rail barrel',(2.35,side*.12,.84),(1.0,.1,.1),edge,.02)
        box('Drone deck',(-1.8,0,.66),(1.0,.86,.2),edge,.03)
        cylinder('Sensor mast',(-.5,0,1.5),.06,.8,edge)
    else:
        armor_hull('Signal hull',[(-2.5,-.56),(1.5,-.64),(2.35,-.36),(2.7,0),(2.35,.36),(1.5,.64),(-2.5,.56),(-2.8,0)],.0,.62,.9,armor)
        ring('Resonance ring',(-.9,0,.74),1.1,.14,armor)
        ring('Ring rim',(-.9,0,.82),1.24,.024,edge)
        ring('Induction rail',(-.9,0,.68),.86,.03,light)
        armor_hull('Command deck',[(-.2,-.42),(.9,-.46),(1.2,-.26),(1.25,0),(1.2,.26),(.9,.46),(-.2,.42),(-.4,0)],.62,1.25,.8,armor)
        cylinder('Signal core',(-.9,0,.9),.3,.2,dark)
        cylinder('Core cap',(-.9,0,1.04),.24,.06,edge)
        cylinder('Pulse lance',(1.9,0,.9),.16,1.9,armor,'X')
        for x in [1.2,1.6,2.0,2.4]:cylinder('Lance ring',(x,0,.9),.26,.06,edge,'X')
        box('Stern array',(-2.3,0,.7),(.9,1.0,.18),armor,.03)

elif args.unit=='Corsair':
    # Fast gunboat (0.13.0): two thirds the length of the frigate, a low wheelhouse aft of a twin autocannon and
    # a planing hull. Silhouette differs from the frigate by its short deck and open stern, so the two ship classes
    # are told apart at the far zoom. Waterline stays flat so the same body works from any heading.
    if args.faction=='Bastion':
        armor_hull('Gunboat hull',[(-1.7,-.5),(.9,-.58),(1.6,-.32),(1.9,0),(1.6,.32),(.9,.58),(-1.7,.5),(-1.85,0)],.0,.52,.88,armor)
        armor_hull('Foredeck',[(.5,-.46),(1.5,-.3),(1.78,0),(1.5,.3),(.5,.46)],.52,.72,.8,armor)
        armor_hull('Wheelhouse',[(-.9,-.4),(.05,-.44),(.3,-.24),(.34,0),(.3,.24),(.05,.44),(-.9,.4),(-1.02,0)],.52,1.12,.8,armor)
        box('Wheelhouse glazing',(.16,0,.98),(.16,.6,.2),recess,.02)
        cylinder('Gun ring',(1.02,0,.78),.32,.16,edge)
        for side in [-1,1]:cylinder('Autocannon',(1.62,side*.1,.84),.055,1.05,dark,'X')
        box('Engine cowling',(-1.35,0,.62),(.62,.8,.2),armor,.04)
        for side in [-1,1]:cylinder('Exhaust',(-1.6,side*.26,.7),.08,.22,dark,'X')
        cylinder('Whip mast',(-.5,0,1.5),.035,.8,edge)
    elif args.faction=='Veil':
        armor_hull('Needle hull',[(-1.6,-.36),(.9,-.42),(1.7,-.2),(2.0,0),(1.7,.2),(.9,.42),(-1.6,.36),(-1.75,0)],.0,.44,.88,armor)
        for side in [-1,1]:
            armor_hull('Ski',[(-1.3,side*.58),(-.3,side*.7),(.6,side*.7),(1.0,side*.54),(-.5,side*.46)],.0,.26,.86,armor)
            box('Ski strut',(-.3,side*.48,.38),(1.5,.1,.08),edge,.02)
        armor_hull('Canopy',[(-.7,-.26),(.2,-.3),(.5,-.14),(.56,0),(.5,.14),(.2,.3),(-.7,.26),(-.82,0)],.44,.92,.74,recess)
        cylinder('Rail mount',(1.05,0,.62),.24,.16,edge)
        for side in [-1,1]:box('Rail barrel',(1.6,side*.1,.68),(.9,.08,.08),edge,.02)
        box('Thruster block',(-1.35,0,.5),(.5,.6,.16),edge,.03)
    else:
        armor_hull('Pulse hull',[(-1.75,-.46),(.9,-.52),(1.65,-.28),(1.95,0),(1.65,.28),(.9,.52),(-1.75,.46),(-1.9,0)],.0,.48,.88,armor)
        ring('Drive ring',(-.95,0,.58),.72,.11,armor)
        ring('Drive rim',(-.95,0,.64),.82,.022,edge)
        ring('Induction rail',(-.95,0,.54),.56,.028,light)
        armor_hull('Helm',[(-.2,-.34),(.5,-.38),(.78,-.2),(.82,0),(.78,.2),(.5,.38),(-.2,.34),(-.34,0)],.48,.98,.8,armor)
        cylinder('Pulse emitter',(1.3,0,.72),.13,1.2,armor,'X')
        for x in [.9,1.25,1.6]:cylinder('Emitter ring',(x,0,.72),.2,.05,edge,'X')
        cylinder('Drive core',(-.95,0,.7),.2,.14,dark)

elif args.unit=='Aegis':
    # Point-defense launcher: a low rotating base with four interceptor cells, read as a weapon the
    # player places on purpose rather than another gun turret.
    for side in [-1,1]:
        for x in [-.55,.55]:
            box('Outrigger foot',(x,side*.72,.12),(.5,.42,.22),dark,.03)
            cylinder('Anchor bolt',(x,side*.72,.24),.1,.05,edge)
    armor_hull('Launcher base',[(-.95,-.72),(.55,-.82),(1.0,-.5),(1.05,0),(1.0,.5),(.55,.82),(-.95,.72),(-1.15,0)],.2,.62,.86,armor)
    cylinder('Traverse ring',(0,0,.66),.62,.16,dark)
    if args.faction=='Bastion':
        box('Cell block',(0,0,1.0),(1.5,1.4,.6),armor,.05)
        for dx in [-.36,.36]:
            for dy in [-.36,.36]:
                box('Interceptor cell',(dx,dy,1.32),(.5,.5,.12),edge,.02)
                cylinder('Cell mouth',(dx,dy,1.39),.2,.03,dark)
        box('Tracker head',(.95,0,1.1),(.4,.5,.34),recess,.02)
    elif args.faction=='Veil':
        armor_hull('Angled cell block',[(-.7,-.62),(.5,-.68),(.8,-.4),(.85,0),(.8,.4),(.5,.68),(-.7,.62),(-.85,0)],.72,1.28,.82,armor)
        for dx in [-.28,.28]:
            for dy in [-.3,.3]:
                cylinder('Launch tube',(dx,dy,1.3),.18,.1,edge)
                cylinder('Tube mouth',(dx,dy,1.36),.13,.03,dark)
        cylinder('Phased array',(.6,0,.9),.3,.5,dark,'X')
    else:
        ring('Emitter ring',(0,0,.92),.68,.13,armor)
        ring('Ring rim',(0,0,.99),.78,.022,edge)
        cylinder('Interceptor core',(0,0,1.05),.3,.4,light)
        for angle in [0,math.pi/2,math.pi,3*math.pi/2]:
            x=math.cos(angle)*.62;y=math.sin(angle)*.62
            part=box('Launch vane',(x,y,1.0),(.34,.2,.5),armor,.03);part.rotation_euler[2]=angle
    for side in [-1,1]:box('Cable duct',(-.9,side*.34,.4),(.5,.16,.14),dark,.02)

elif args.unit=='Sentinel':
    # Anti-air battery: a tall mast carrying quad autocannons, so it reads as reaching upward rather
    # than covering ground like the flat defense turret.
    armor_hull('Battery plinth',[(-.8,-.6),(.5,-.7),(.9,-.42),(.95,0),(.9,.42),(.5,.7),(-.8,.6),(-1.0,0)],.18,.5,.86,armor)
    for side in [-1,1]:box('Stabiliser leg',(-.55,side*.6,.14),(.9,.24,.2),dark,.03)
    cylinder('Traverse post',(-.1,0,.54),.42,.3,dark)
    cylinder('Carriage',(-.1,0,.86),.5,.38,armor)
    if args.faction=='Bastion':
        for dx in [-.3,.3]:
            for dy in [-.3,.3]:
                cylinder('Autocannon',(dx,dy,1.5),.09,1.3,edge,'Z')
                cylinder('Barrel shroud',(dx,dy,2.0),.13,.36,dark,'Z')
        box('Radar yoke',(-.1,0,1.2),(.6,.9,.2),armor,.03)
        cylinder('Search radar',(-.1,0,1.45),.44,.09,dark)
    elif args.faction=='Veil':
        for angle in [0,math.pi/2,math.pi,3*math.pi/2]:
            x=-.1+math.cos(angle)*.34;y=math.sin(angle)*.34
            cylinder('Rail gun',(x,y,1.45),.07,1.45,edge,'Z')
        cylinder('Sensor drum',(-.1,0,2.25),.24,.18,dark)
    else:
        ring('Focus ring',(-.1,0,1.15),.5,.1,armor)
        ring('Ring rim',(-.1,0,1.22),.58,.02,edge)
        cylinder('Signal column',(-.1,0,1.6),.2,.9,armor)
        for angle in [0,math.pi/2,math.pi,3*math.pi/2]:
            x=-.1+math.cos(angle)*.42;y=math.sin(angle)*.42
            cylinder('Beam emitter',(x,y,1.5),.09,1.2,light,'Z')
        cylinder('Core cap',(-.1,0,2.12),.26,.08,edge)

elif args.unit=='Radar':
    # Radar station: an equipment block on a plinth carrying a tilted search dish on a mast, so it reads as a
    # sensor at a glance and not as a weapon. Faction differences live in the dish and the block, not the role.
    armor_hull('Station plinth',[(-1.1,-.85),(.9,-.95),(1.15,-.6),(1.15,.6),(.9,.95),(-1.1,.85),(-1.3,0)],.0,.32,.9,armor)
    box('Equipment block',(-.35,0,.68),(1.1,1.3,.72),armor,.06)
    box('Block roof',(-.35,0,1.06),(1.0,1.18,.06),edge,.02)
    for side in [-1,1]:
        box('Cooling louvre',(-.35,side*.66,.68),(.7,.04,.4),dark,.01)
        box('Status lamp',(.22,side*.45,1.12),(.08,.08,.06),light,.01)
    cylinder('Mast',(.45,0,1.25),.11,1.4,dark)
    cylinder('Bearing',(.45,0,1.9),.2,.16,edge)
    dish_radius=.95 if args.faction=='Bastion' else .8 if args.faction=='Veil' else .9
    # A real parabolic bowl, open towards the camera, with a feed held on three struts.
    import bmesh
    mesh=bpy.data.meshes.new('Search dish');bm=bmesh.new();rings,segments=8,40
    grid=[[bm.verts.new((dish_radius*r/rings*math.cos(a*math.tau/segments),dish_radius*r/rings*math.sin(a*math.tau/segments),
        .42*(r/rings)**2)) for a in range(segments)] for r in range(1,rings+1)]
    centre=bm.verts.new((0,0,0))
    for a in range(segments):bm.faces.new((centre,grid[0][a],grid[0][(a+1)%segments]))
    for r in range(rings-1):
        for a in range(segments):bm.faces.new((grid[r][a],grid[r+1][a],grid[r+1][(a+1)%segments],grid[r][(a+1)%segments]))
    bm.to_mesh(mesh);bm.free()
    dish=bpy.data.objects.new('Search dish',mesh);bpy.context.collection.objects.link(dish)
    finish(dish,'Search dish',edge if args.faction!='Veil' else armor,0)
    shell=dish.modifiers.new('Dish shell','SOLIDIFY');shell.thickness=.05
    dish.location=(.45,0,2.0);dish.rotation_euler=(math.radians(-24),math.radians(30),0)
    feed=Vector((0,0,.75));
    for k in range(3):
        a=k*math.tau/3;rim=Vector((dish_radius*.8*math.cos(a),dish_radius*.8*math.sin(a),.42*.64))
        mid=(rim+feed)/2;length=(feed-rim).length
        strut=cylinder('Feed strut',(0,0,0),.025,length,dark)
        strut.parent=dish;strut.location=mid;strut.rotation_euler=(feed-rim).to_track_quat('Z','Y').to_euler()
    horn=cylinder('Feed horn',(0,0,0),.09,.22,dark);horn.parent=dish;horn.location=feed
    if args.faction=='Veil':
        for side in [-1,1]:box('Phased panel',(-.35,side*.2,1.3),(.6,.32,.42),recess,.02)
    elif args.faction=='Resonance':
        ring('Signal ring',(-.35,0,1.2),.42,.05,light)
    else:
        box('Antenna array',(-.75,0,1.35),(.08,.6,.55),dark,.01)
elif args.unit=='PhotonArray':
    # Long-range photon battery: a heavy base carrying paired emitter prongs, distinct from the
    # anti-air mast and the point-defense cell block.
    armor_hull('Battery deck',[(-1.05,-.78),(.55,-.88),(1.1,-.54),(1.15,0),(1.1,.54),(.55,.88),(-1.05,.78),(-1.25,0)],.2,.66,.87,armor)
    cylinder('Turntable',(-.2,0,.7),.6,.16,dark)
    if args.faction=='Bastion':
        for side in [-1,1]:
            box('Emitter housing',(.1,side*.42,1.05),(1.7,.5,.5),armor,.05)
            cylinder('Photon prong',(1.0,side*.42,1.05),.11,1.7,edge,'X')
            cylinder('Prong aperture',(1.85,side*.42,1.05),.16,.06,light,'X')
        box('Charge capacitor',(-.85,0,1.0),(.6,1.0,.44),dark,.04)
    elif args.faction=='Veil':
        armor_hull('Angled housing',[(-.6,-.46),(.6,-.5),(.95,-.28),(1.0,0),(.95,.28),(.6,.5),(-.6,.46),(-.8,0)],.7,1.24,.82,armor)
        for side in [-1,1]:
            box('Focus rail',(.1,side*.24,1.3),(2.0,.18,.2),edge,.02)
            cylinder('Emitter lens',(1.15,side*.24,1.3),.2,.1,light,'X')
        box('Sight block',(-.5,0,1.4),(.5,.6,.24),recess,.02)
    else:
        ring('Photon ring',(-.25,0,.95),.72,.14,armor)
        ring('Ring rim',(-.25,0,1.03),.84,.022,edge)
        ring('Induction rail',(-.25,0,.88),.56,.03,light)
        for side in [-1,1]:
            cylinder('Photon lance',(.55,side*.3,1.0),.13,2.0,armor,'X')
            for x in [.2,.8,1.4,2.0]:cylinder('Lance ring',(x,side*.3,1.0),.2,.05,edge,'X')
            cylinder('Lance aperture',(1.6,side*.3,1.0),.1,.04,light,'X')

elif args.unit=='Shipyard':
    # Coastal yard: an open launch channel between two piers with a gantry over it, so the water lane
    # stays visible and the structure reads as production rather than a solid block.
    armor_hull('Central quay',[(-1.1,-2.0),(1.1,-2.0),(1.4,0),(1.1,2.0),(-1.1,2.0),(-1.4,0)],.0,.5,.9,armor)
    for side in [-1,1]:
        armor_hull('Pier',[(.55,side*1.0),(1.6,side*1.16),(2.2,side*2.1),(.9,side*2.2)],.0,.42,.9,armor)
        for i in range(3):
            box('Pier rib',(.7+i*.5,side*1.5,.3),(.3,1.0,.5),edge,.02)
    if args.faction=='Bastion':
        for side in [-1,1]:
            box('Gantry leg',(0,side*1.55,1.2),(.42,.42,2.4),dark,.04)
        box('Gantry beam',(0,0,2.45),(.5,3.6,.4),armor,.05)
        box('Hoist carriage',(.4,0,2.2),(.8,1.0,.34),edge,.03)
        box('Control house',(-1.0,0,.9),(1.0,1.4,.7),armor,.05)
        box('House glazing',(-1.45,0,1.0),(.12,.9,.28),recess,.02)
    elif args.faction=='Veil':
        for side in [-1,1]:
            cylinder('Gantry column',(0,side*1.5,1.3),.18,2.6,edge)
        box('Gantry rail',(0,0,2.5),(.36,3.4,.28),armor,.03)
        cylinder('Travelling crane',(.3,0,2.2),.26,.7,dark,'Y')
        armor_hull('Operations block',[(-1.0,-.8),(-.1,-.85),(.15,-.5),(.2,0),(.15,.5),(-.1,.85),(-1.0,.8),(-1.2,0)],.5,1.3,.82,armor)
        box('Block canopy',(-.5,0,1.32),(.7,.9,.1),recess,.02)
    else:
        ring('Hover dock ring',(0,0,.32),1.2,.16,armor)
        ring('Dock rim',(0,0,.4),1.34,.024,edge)
        ring('Induction rail',(0,0,.26),.96,.03,light)
        for side in [-1,1]:
            cylinder('Signal pylon',(0,side*1.6,.9),.16,1.8,armor)
            cylinder('Pylon cap',(0,side*1.6,1.85),.24,.1,edge)
        box('Cradle beam',(0,0,1.6),(.36,3.2,.26),edge,.03)
        cylinder('Signal core',(-.6,0,.8),.3,.5,dark)

elif args.unit=='ChronoChamber':
    # Veil chrono chamber: a gate frame around a suspended shift sphere. Height is kept under 2.2 units
    # so the pylon caps stay inside the orthographic frame at the 72:84 rectangle the game uses.
    armor_hull('Chamber plinth',[(-1.15,-.88),(.65,-.96),(1.2,-.56),(1.25,0),(1.2,.56),(.65,.96),(-1.15,.88),(-1.38,0)],.2,.68,.87,armor)
    for side in [-1,1]:
        box('Gate footing',(0,side*.8,.48),(.95,.5,.48),dark,.04)
        box('Gate pylon',(0,side*.66,1.35),(.4,.4,1.5),armor,.05)
        box('Pylon cap',(0,side*.56,2.08),(.52,.48,.3),edge,.03)
        cylinder('Field coil',(0,side*.6,1.2),.26,.16,light)
        box('Anchor strut',(0,side*.4,1.6),(.2,1.0,.16),edge,.02)
    box('Gate lintel',(0,0,2.2),(.42,1.5,.34),armor,.04)
    ring('Shift ring',(0,0,1.42),.9,.1,edge)
    cylinder('Shift sphere',(0,0,1.42),.58,.58,dark)
    cylinder('Sphere core',(0,0,1.42),.33,.64,light)
    for angle in [0,math.pi/2,math.pi,3*math.pi/2]:
        x=math.cos(angle)*.86;y=math.sin(angle)*.86
        box('Shift fin',(x,y,1.0),(.22,.22,.6),edge,.02)

elif args.unit=='FieldEmitter':
    # Bastion field emitter: a projector crown that raises the invulnerability dome, so it reads as a
    # support structure rather than a weapon. Height stays under 2.2 units for the 60:88 rectangle.
    armor_hull('Emitter base',[(-1.0,-.8),(.6,-.9),(1.12,-.5),(1.18,0),(1.12,.5),(.6,.9),(-1.0,.8),(-1.25,0)],.2,.62,.86,armor)
    for side in [-1,1]:
        box('Buttress',(-.6,side*.68,.5),(1.0,.34,.58),edge,.04)
        cylinder('Capacitor bank',(-.85,side*.38,.82),.19,.56,dark)
    cylinder('Projector post',(0,0,.68),.38,.46,dark)
    armor_hull('Crown',[(-.66,-.56),(.42,-.62),(.8,-.34),(.86,0),(.8,.34),(.42,.62),(-.66,.56),(-.86,0)],.68,1.06,.82,armor)
    ring('Emitter ring',(0,0,1.16),.68,.1,armor)
    ring('Ring lip',(0,0,1.23),.78,.02,edge)
    cylinder('Emitter core',(0,0,1.2),.34,.28,light)
    for angle in [0,math.pi/2,math.pi,3*math.pi/2]:
        x=math.cos(angle)*.58;y=math.sin(angle)*.58
        box('Dome arm',(x,y,1.42),(.24,.2,.62),edge,.02)
    cylinder('Dome apex',(0,0,1.8),.28,.22,armor)
    cylinder('Apex lens',(0,0,1.94),.17,.07,light)

else:
    def ring(name, pos, major, minor, mat):
        bpy.ops.mesh.primitive_torus_add(major_radius=major,minor_radius=minor,major_segments=40,minor_segments=10,location=pos)
        return finish(bpy.context.object,name,mat)
    # Surface relief comes from surface_detail.weather.
    if args.faction=='Bastion':
        armor_hull('Armored fuselage',[(-1.4,-.47),(.9,-.52),(1.55,-.25),(1.65,0),(1.55,.25),(.9,.52),(-1.4,.47),(-1.6,0)],-.14,.37,.83,armor)
        armor_hull('Cockpit',[(.25,-.33),(.95,-.32),(1.22,0),(.95,.32),(.25,.33)],.37,.6,.72,recess)
        for sign in [-1,1]:
            box('Rotor outrigger',(0,sign*.7,.09),(.8,.8,.18),dark,.06)
            ring('Duct shroud',(0,sign*1.18,.13),.64,.12,armor)
            ring('Duct lip',(0,sign*1.18,.24),.64,.035,edge)
            cylinder('Rotor hub',(0,sign*1.18,.18),.13,.18,dark)
            for x in [-.85,-.55,-.25]:box('Side armor',(x,sign*.43,.28),(.23,.15,.12),edge,.022)
        box('Rear engine',(-1.15,0,.3),(.7,.7,.2),dark,.06)
        for x in range(7):box('Engine louver',(-1.4+x*.075,0,.42),(.025,.52,.02),edge,.005)
        # Gun muzzle is approximately 16 logical pixels along the projected heading.
        for sign in [-1,1]:
            cylinder('Gun',(1.26,sign*.17,.03),.065,1.25,edge,'X')
            cylinder('Gun bore',(1.9,sign*.17,.03),.046,.015,dark,'X')
    elif args.faction=='Veil':
        armor_hull('Precision fuselage',[(-1.65,-.27),(.7,-.34),(1.85,0),(.7,.34),(-1.65,.27)],-.1,.28,.73,armor)
        for sign in [-1,1]:
            points=[(.5,sign*.22),(-.65,sign*1.65),(-1.22,sign*1.64),(-.91,sign*.27)]
            if sign<0:points.reverse()
            armor_hull('Swept wing',points,-.03,.11,.95,armor)
            box('Wing seam',(-.7,sign*1.22,.125),(.3,.025,.015),dark,.003)
            cylinder('Engine nacelle',(-1.05,sign*.47,.09),.2,1.25,armor,'X')
            cylinder('Exhaust',(-1.69,sign*.47,.09),.145,.04,dark,'X')
            cylinder('Nozzle lip',(-1.66,sign*.47,.09),.2,.055,edge,'X')
            cylinder('Vector lift port',(-.32,sign*.63,-.11),.16,.035,dark)
        armor_hull('Sensor canopy',[(-.1,-.23),(.6,-.2),(1.03,0),(.6,.2),(-.1,.23)],.26,.5,.76,recess)
        for sign in [-1,1]:cylinder('Precision gun',(1.36,sign*.105,0),.042,1.05,dark,'X')
        box('Dorsal antenna',(-1.2,0,.49),(.3,.045,.45),armor,.018)
    else:
        ring('Annular lift body',(-.15,0,.1),.99,.19,armor)
        ring('Outer machined rim',(-.15,0,.14),1.14,.028,edge)
        ring('Inner induction rail',(-.15,0,.075),.81,.035,light)
        armor_hull('Central keel',[(-1.4,-.24),(.95,-.3),(1.75,0),(.95,.3),(-1.4,.24)],-.1,.3,.83,armor)
        cylinder('Signal core',(-.15,0,.35),.34,.18,dark)
        cylinder('Core cap',(-.15,0,.47),.28,.065,edge)
        for angle in [math.pi/2,math.pi,3*math.pi/2]:
            x=-.15+math.cos(angle);y=math.sin(angle)
            part=box('Ring panel',(x,y,.28),(.36,.23,.1),armor,.04);part.rotation_euler[2]=angle
            box('Ring sensor',(x,y,.345),(.085,.08,.035),light,.012)
        cylinder('Pulse emitter',(1.22,0,.07),.09,1.22,dark,'X')
        for x in [.9,1.18,1.46,1.74]:cylinder('Emitter coil',(x,0,.07),.14,.07,edge,'X')
    for sign in [-1,1]:box('Navigation light',(.4,sign*.35,.38),(.09,.07,.03),light,.008)

# Large secondary shapes and deliberately sparse highlights survive the in-game scale.
# Keep the ground pivot, muzzle coordinates and rotating overlay attachment points unchanged.
if args.unit in ['Tank','Hornet']:
    def grille(name, pos, length, width, count=6):
        x,y,z=pos
        box(name+' recess',pos,(length,width,.045),dark,.015)
        for i in range(count):
            box(name+' slat',(x-length*.43+i*length*.86/(count-1),y,z+.028),
                (length/count*.36,width*.85,.025),trim,.006)

    def inset_panel(name, pos, dims):
        x,y,z=pos;w,h,d=dims
        box(name+' gasket',(x,y,z),(w+.045,h+.045,d),dark,.018)
        box(name,(x,y,z+.025),(w,h,d),panel,.022)

    if args.unit=='Tank':
        aircraft_surface(armor)
        layer='hull'
        for side in [-1,1]:
            grille('Rear cooling bank',(-1.24,side*.47,.82),.57,.27)
            box('Headlamp hood',(1.39,side*.67,.81),(.22,.22,.06),panel,.02)
            cylinder('Tow eye',(1.68,side*.47,.46),.08,.065,bronze,'X',12)
        if args.faction=='Bastion':
            for side in [-1,1]:
                for x in [-1.23,-.57,.09,.75]:
                    inset_panel('Reactive shoulder',(x,side*1.12,.78),(.55,.43,.10))
                cylinder('Rear exhaust',(-1.55,side*.82,.76),.12,.39,dark,'X')
                cylinder('Exhaust collar',(-1.74,side*.82,.76),.14,.06,bronze,'X')
            armor_hull('Layered glacis',[(.65,-.65),(1.32,-.57),(1.69,-.29),(1.69,.29),(1.32,.57),(.65,.65)],.70,.88,.89,panel)
        elif args.faction=='Veil':
            for side in [-1,1]:
                armor_hull('Swept fender',[(-1.5,side*.76),(.88,side*.76),(1.59,side*.99),(.45,side*1.2),(-1.5,side*1.12)],.72,.83,.95,trim)
                for x in [-1.1,-.55,0]:
                    inset_panel('Flush fender insert',(x,side*.98,.85),(.44,.22,.025))
                box('Glacis spine',(1.05,side*.27,.79),(.69,.09,.075),panel,.018)
        else:
            for side in [-1,1]:
                for x in [-1.05,.85]:
                    cylinder('Lift crown recess',(x,side*.9,.60),.35,.05,dark)
                    ring('Lift crown trim',(x,side*.9,.635),.32,.035,bronze)
                    cylinder('Lift crown shield',(x,side*.9,.65),.235,.09,panel,vertices=12)
                    box('Pod bridge',(x,side*.68,.62),(.38,.39,.12),trim,.04)
            for side in [-1,1]:
                box('Deck conductor',(.45,side*.58,.69),(1.40,.08,.06),bronze,.018)
        layer='turret'
        if args.faction=='Bastion':
            for side in [-1,1]:
                armor_hull('Heavy cheek armor',[(-.55,side*.47),(.47,side*.47),(.82,side*.67),(.26,side*.83),(-.64,side*.76)],.90,1.23,.91,panel)
                for x in [-.37,.02,.41]:
                    box('Cheek armor cap',(x,side*.62,1.24),(.30,.27,.055),trim,.015)
                for x in [-.72,-.5,-.28]:
                    cylinder('Smoke launcher',(x,side*.7,1.31),.063,.21,dark,vertices=12)
            box('Turret bustle',(-.98,0,1.00),(.43,.86,.32),panel,.05)
            grille('Bustle cooling',(-.99,0,1.18),.27,.66,4)
            box('Recoil jacket',(1.22,0,1.08),(.54,.24,.24),panel,.025)
        elif args.faction=='Veil':
            for side in [-1,1]:
                armor_hull('Precision cheek',[(-.60,side*.26),(.65,side*.27),(.84,side*.39),(-.35,side*.50),(-.76,side*.4)],1.04,1.23,.85,trim)
                box('Cheek inset',(-.1,side*.37,1.255),(.57,.09,.025),dark,.01)
            cylinder('Optics pedestal',(-.65,0,1.28),.15,.20,panel)
            box('Panoramic sight',(-.65,0,1.40),(.25,.29,.14),dark,.025)
            box('Sight glass',(-.517,0,1.40),(.02,.21,.065),light,.006)
        else:
            cylinder('Recessed turret crown',(0,0,1.225),.43,.075,dark)
            ring('Crown induction channel',(0,0,1.27),.34,.028,light)
            cylinder('Faceted command core',(0,0,1.29),.25,.14,panel,vertices=8)
            for i in range(8):
                a=i*math.tau/8
                part=box('Radial turret armor',(.51*math.cos(a),.51*math.sin(a),1.17),(.25,.22,.13),trim,.025)
                part.rotation_euler[2]=a
            for side in [-1,1]:
                box('Emitter cradle',(.70,side*.20,1.06),(.55,.13,.21),panel,.025)
    else:
        layer='body'
        if args.faction=='Bastion':
            for side in [-1,1]:
                # Stators sit below the existing animated rotor, leaving its disc readable.
                for i in range(12):
                    a=i*math.tau/12
                    blade=box('Duct stator',(.40*math.cos(a),side*1.18+.40*math.sin(a),.08),(.35,.065,.035),panel,.008)
                    blade.rotation_euler[2]=a+.28
                for x in [-.38,.38]:
                    box('Duct armored shoulder',(x,side*1.18,.30),(.20,1.05,.075),panel,.025)
                cylinder('Turbine exhaust',(-1.46,side*.28,.29),.14,.36,dark,'X')
                cylinder('Exhaust collar',(-1.65,side*.28,.29),.17,.07,bronze,'X')
                box('Cockpit side frame',(.63,side*.25,.53),(.69,.045,.075),trim,.012)
                inset_panel('Nose armor',(1.23,side*.20,.33),(.36,.16,.045))
            box('Canopy center bar',(.70,0,.575),(.72,.035,.045),trim,.01)
            grille('Dorsal intake',(-.59,0,.405),.50,.48)
            armor_hull('Tail stabilizer',[(-1.4,-.7),(-1.07,-.7),(-.89,0),(-1.07,.7),(-1.4,.7)],.29,.39,.92,panel)
        elif args.faction=='Veil':
            for side in [-1,1]:
                pts=[(.12,side*.45),(-.70,side*1.5),(-1.02,side*1.5),(-.64,side*.48)]
                armor_hull('Inset wing armor',pts,.117,.151,.97,panel)
                box('Wingtip marker',(-.88,side*1.52,.16),(.20,.08,.045),trim,.01)
                grille('Engine dorsal intake',(-.95,side*.46,.305),.56,.20)
                fin=box('Canted tail fin',(-1.39,side*.52,.41),(.48,.065,.60),panel,.02)
                fin.rotation_euler[0]=side*.38
                box('Canopy sill',(.40,side*.18,.43),(.63,.04,.075),trim,.01)
                cylinder('Engine hot core',(-1.714,side*.47,.09),.095,.015,bronze,'X')
            box('Canopy arch',(.18,0,.495),(.045,.33,.045),trim,.01)
            inset_panel('Dorsal avionics',(-.51,0,.29),(.48,.27,.06))
        else:
            for i in range(12):
                a=i*math.tau/12
                x=-.15+.995*math.cos(a);y=.995*math.sin(a)
                tile=box('Segmented ring armor',(x,y,.275),(.27,.26,.115),trim if i%3==0 else panel,.035)
                tile.rotation_euler[2]=a
                if i%3==0:
                    box('Recessed ring lamp',(x,y,.344),(.055,.075,.022),light,.005)
            cylinder('Core socket',(-.15,0,.49),.24,.06,dark)
            ring('Core halo',(-.15,0,.53),.205,.026,bronze)
            cylinder('Optical core',(-.15,0,.55),.13,.09,recess,vertices=16)
            for side in [-1,1]:
                box('Keel conductor',(.66,side*.19,.31),(.83,.045,.035),bronze,.009)
                inset_panel('Aft equipment',(-.94,side*.10,.30),(.40,.13,.035))

refine_models(globals())

scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.device='CPU'
if args.device=='GPU':
    cycles_prefs=bpy.context.preferences.addons['cycles'].preferences
    cycles_prefs.compute_device_type='METAL';cycles_prefs.get_devices()
    for device in cycles_prefs.devices:device.use=device.type=='METAL'
    if not any(d.use for d in cycles_prefs.devices):raise RuntimeError('No Metal device for --device GPU')
    scene.cycles.device='GPU'
scene.cycles.samples=args.samples
scene.cycles.use_denoising=True
scene.render.film_transparent=True
scene.render.resolution_x=scene.render.resolution_y=args.size
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGBA'
scene.world.color=(.25,.25,.25)
scene.view_settings.view_transform=lighting['viewTransform']
for name,pos,power,size in [('Key',(-3,-4,7),lighting['keyEnergy'],5),('Fill',(4,1,5),lighting['fillEnergy'],4)]:
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size
    obj=bpy.data.objects.new(name,data);scene.collection.objects.link(obj);obj.location=pos
    obj.rotation_euler=(-obj.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('Dimetric camera');data.type='ORTHO';data.ortho_scale=6.8
camera=bpy.data.objects.new('Camera',data);scene.collection.objects.link(camera)
camera.location=(8,8,math.sqrt(128)*math.tan(math.asin(.57)))
camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler();scene.camera=camera
scene.render.use_file_extension=True
for obj in parents.values():obj.rotation_euler[2]=math.pi/2
# Avoid stale binary backup churn when regenerating versioned editable sources.
bpy.context.preferences.filepaths.save_version=0
source_dir=output/'Source';source_dir.mkdir(exist_ok=True);(source_dir/'.gdignore').touch()
if not args.normals:
    bpy.ops.wm.save_as_mainfile(filepath=str(source_dir/(args.unit.lower()+'-source-v1.blend')))

if args.normals:
    # Normal atlases for 2D lighting (0.14): the same frames as the colour atlas, with every surface replaced by an
    # emission of its camera-space normal packed into 0..1 (x right, y up, z towards the viewer). The values must
    # reach the file unchanged, so the view transform is Raw and nothing is denoised; a handful of samples is
    # enough for edge anti-aliasing because there is no lighting to converge.
    if args.static or args.animation:raise ValueError('--normals renders direction atlases only')
    normal_material=bpy.data.materials.new('Camera normal');normal_material.use_nodes=True
    nodes=normal_material.node_tree.nodes;links=normal_material.node_tree.links;nodes.clear()
    geometry=nodes.new('ShaderNodeNewGeometry')
    to_camera=nodes.new('ShaderNodeVectorTransform');to_camera.vector_type='NORMAL';to_camera.convert_from='WORLD';to_camera.convert_to='CAMERA'
    pack=nodes.new('ShaderNodeVectorMath');pack.operation='MULTIPLY_ADD'
    # Cycles' camera space has +z pointing into the scene; the packed normal has +z towards the viewer.
    pack.inputs[1].default_value=(.5,.5,-.5);pack.inputs[2].default_value=(.5,.5,.5)
    emission=nodes.new('ShaderNodeEmission');surface=nodes.new('ShaderNodeOutputMaterial')
    links.new(geometry.outputs['Normal'],to_camera.inputs['Vector'])
    links.new(to_camera.outputs['Vector'],pack.inputs[0])
    links.new(pack.outputs['Vector'],emission.inputs['Color'])
    links.new(emission.outputs['Emission'],surface.inputs['Surface'])
    bpy.context.view_layer.material_override=normal_material
    scene.view_settings.view_transform='Raw';scene.view_settings.look='None'
    scene.cycles.samples=min(args.samples,16);scene.cycles.use_denoising=False
    import numpy as np
    columns=4;rows=math.ceil(args.directions/columns)
    for name in render_layers:
        for obj in bpy.data.objects:
            if obj.type=='MESH':obj.hide_render=obj.parent!=parents[name]
        pixels=np.zeros((args.size*rows,args.size*columns,4),dtype=np.float32)
        for direction in range(args.directions):
            parents[name].rotation_euler[2]=math.pi/2-direction*math.tau/args.directions
            scene.render.filepath=str(scratch/f'{name}-normal-{direction:02}.png')
            bpy.ops.render.render(write_still=True)
            frame=bpy.data.images.load(scene.render.filepath,check_existing=False)
            rgba=np.array(frame.pixels[:],dtype=np.float32).reshape(args.size,args.size,4)
            col=direction%columns;row=rows-1-direction//columns
            pixels[row*args.size:(row+1)*args.size,col*args.size:(col+1)*args.size]=rgba
            bpy.data.images.remove(frame)
        # Outside the silhouette the packed value would be black, i.e. a normal of (-1,-1,-1): filtering and
        # mipmaps would drag edge normals towards it. Transparent texels carry the flat normal instead.
        empty=pixels[:,:,3]<=0.004
        pixels[empty,0]=.5;pixels[empty,1]=.5;pixels[empty,2]=1.0
        atlas=bpy.data.images.new(name+' normal atlas',width=args.size*columns,height=args.size*rows,alpha=True)
        atlas.alpha_mode='STRAIGHT';atlas.pixels[:]=pixels.ravel()
        atlas.filepath_raw=str(output/f'{name}-normal-atlas-v1.png');atlas.file_format='PNG';atlas.save()
        bpy.data.images.remove(atlas)
        print(f'NORMAL_ATLAS {args.faction} {args.unit} {name} {args.directions} headings {args.size} px',flush=True)
    print('TANK_NORMALS_OK '+args.faction,flush=True)
    sys.exit(0)

if args.static:
    # A structure never turns, so its whole sprite is one unrotated dimetric frame. Cropping to the
    # rendered alpha preserves the projected ground origin in metadata. Runtime placement
    # uses that pivot instead of the unrelated procedural structure rectangle origin.
    name=render_layers[0]
    for obj in bpy.data.objects:
        if obj.type=='MESH':obj.hide_render=obj.parent!=parents[name]
    parents[name].rotation_euler[2]=0
    scene.render.filepath=str(scratch/'static.png')
    bpy.ops.render.render(write_still=True)
    frame=bpy.data.images.load(scene.render.filepath,check_existing=False)
    width,height=frame.size
    pixels=list(frame.pixels[:])
    minx,miny,maxx,maxy=width,height,-1,-1
    for y in range(height):
        base=y*width*4
        for x in range(width):
            if pixels[base+x*4+3]>.02:
                minx=min(minx,x);maxx=max(maxx,x);miny=min(miny,y);maxy=max(maxy,y)
    if maxx<0:raise ValueError('static render produced no visible pixels')
    pad=max(2,int(max(maxx-minx,maxy-miny)*.06))
    minx=max(0,minx-pad);miny=max(0,miny-pad)
    maxx=min(width-1,maxx+pad);maxy=min(height-1,maxy+pad)
    # Padded to the aspect of the game rectangle rather than to a square, so a sprite never has to be
    # stretched by DrawTextureRect and the existing label anchors and hit rectangles stay valid.
    aw,ah=(int(v) for v in args.aspect.split(':'))
    width_needed=max(maxx-minx+1,math.ceil((maxy-miny+1)*aw/ah))
    height_needed=max(maxy-miny+1,math.ceil((maxx-minx+1)*ah/aw))
    cx=(minx+maxx)//2;cy=(miny+maxy)//2
    x0=cx-width_needed//2;y0=cy-height_needed//2
    wide,high=width_needed,height_needed
    out=bpy.data.images.new(name+' static',width=wide,height=high,alpha=True)
    out.alpha_mode='STRAIGHT'
    buf=[0.0]*(wide*high*4)
    for y in range(high):
        sy=y0+y
        if sy<0 or sy>=height:continue
        for x in range(wide):
            sx=x0+x
            if sx<0 or sx>=width:continue
            src=(sy*width+sx)*4;dst=(y*wide+x)*4
            buf[dst:dst+4]=pixels[src:src+4]
    out.pixels[:]=buf
    out.filepath_raw=str(output/f'{args.unit.lower()}-v1.png');out.file_format='PNG';out.save()
    bpy.data.images.remove(out);bpy.data.images.remove(frame)
    # Match the visible aperture/cell authored above. Static defenses do not rotate;
    # effects attach to this projected point regardless of the target direction.
    weapon_points={
        'PhotonArray':{'Bastion':(1.88,.42,1.05),'Veil':(1.2,.24,1.3),'Resonance':(1.65,.3,1.0)},
        'Aegis':{'Bastion':(.36,.36,1.405),'Veil':(.28,.3,1.375),'Resonance':(0,0,1.25)},
        'Sentinel':{'Bastion':(.3,.3,2.2),'Veil':(.24,0,2.175),'Resonance':(.32,0,2.1)}}
    weapon=world_to_camera_view(scene,camera,Vector(weapon_points.get(args.unit,{}).get(args.faction,(0,0,0))))
    ground=world_to_camera_view(scene,camera,Vector((0,0,0)))
    (output/'sprite-v1.json').write_text(json.dumps({'version':1,'faction':args.faction,'unit':args.unit,
        'width':wide,'height':high,'source':'tools/render_faction_tanks.py','renderer':'Blender Cycles '+args.device,'samples':args.samples,
        'projectionYRatio':.57,'cameraOrthoSize':6.8,
        # Preserve the model ground origin through alpha cropping (PNG coordinates are top-down).
        'groundPivot':[(width*ground.x-x0)/wide,1-(height*ground.y-y0)/high],
        'weaponPivot':[(width*weapon.x-x0)/wide,1-(height*weapon.y-y0)/high]},indent=2)+'\n')
    print('TANK_RENDER_OK '+args.faction,flush=True)
    sys.exit(0)

if args.animation:
    # Infantry animation: the same model, split at the hips and waist and posed per frame. Legs are rigid and
    # swing from the hip, the upper body leans, recoils and carries the weapon, and a fall pivot behind the heels
    # tips the whole soldier backwards for the death frames. Frames per direction:
    #   0-5 walk cycle (0 is the neutral standing pose), 6-7 fire (flash, then recoil), 8-11 fall.
    import numpy as np
    if args.unit not in ('Infantry','Rocket','Engineer'):raise ValueError('--animation supports Infantry, Rocket and Engineer')
    root=parents['body']
    def pivot(name,location,parent):
        empty=bpy.data.objects.new(name,None);scene.collection.objects.link(empty)
        empty.parent=parent;empty.location=location;return empty
    fall=pivot('Fall pivot',(-.35,0,0),root)
    hips={-1:pivot('Hip R',(.35-.03,-.21,1.12),fall),1:pivot('Hip L',(.35-.03,.21,1.12),fall)}
    waist=pivot('Waist',(.35-.03,0,1.20),fall)
    def attach(obj,holder,origin):
        location=obj.location.copy()
        obj.parent=holder;obj.location=location-Vector(origin)
    for obj in [o for o in bpy.data.objects if o.type=='MESH' and o.parent==root]:
        z=obj.location.z;y=obj.location.y
        if z<1.10 and abs(y)>.05:attach(obj,hips[1 if y>0 else -1],(-.03,.21 if y>0 else -.21,1.12))
        elif z>=1.28:attach(obj,waist,(-.03,0,1.20))
        else:attach(obj,fall,(-.35,0,0))
    flash_mat=material('Muzzle flash',(1.0,.62,.18),0,.4,28)
    flashes=[]
    muzzle=(1.33,-.30,1.72) if args.unit=='Rocket' else (1.32,-.10,1.43)
    points=[] if args.unit=='Engineer' else [muzzle]+([(-.55,-.30,1.72)] if args.unit=='Rocket' else [])
    for point in points:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=point)
        flash=bpy.context.object;flash.scale=(.26,.16,.16) if point==muzzle else (.34,.22,.22)
        flash.name='Muzzle flash';flash.data.materials.append(flash_mat)
        attach(flash,waist,(-.03,0,1.20));flashes.append(flash)
    def pose(frame):
        for hip in hips.values():hip.rotation_euler=(0,0,0)
        waist.rotation_euler=(0,0,0);fall.rotation_euler=(0,0,0);fall.location=(-.35,0,0)
        for flash in flashes:flash.hide_render=True
        if frame<6:
            phase=frame/6*math.tau
            swing=.52*math.sin(phase)
            hips[1].rotation_euler[1]=swing;hips[-1].rotation_euler[1]=-swing
            if frame>0:
                waist.rotation_euler[1]=.10;waist.rotation_euler[0]=.03*math.sin(phase)
                fall.location=(-.35,0,-.05*abs(math.sin(phase)))
        elif frame<8:
            recoil=.13 if frame==6 else .06
            waist.rotation_euler[1]=-recoil
            for flash in flashes:flash.hide_render=frame!=6
        else:
            t=(frame-7)/4
            fall.rotation_euler[1]=-1.52*t*t
            hips[1].rotation_euler[1]=.25*t;hips[-1].rotation_euler[1]=-.1*t
            waist.rotation_euler[1]=-.35*t
    frames=12;size=args.size
    atlas=np.zeros((args.directions*size,frames*size,4),dtype=np.float32)
    for direction in range(args.directions):
        root.rotation_euler[2]=math.pi/2-direction*math.tau/args.directions
        for frame in range(frames):
            pose(frame)
            scene.render.filepath=str(scratch/f'anim-{direction:02}-{frame:02}.png')
            bpy.ops.render.render(write_still=True)
            image=bpy.data.images.load(scene.render.filepath,check_existing=False)
            rgba=np.array(image.pixels[:],dtype=np.float32).reshape(size,size,4)
            bpy.data.images.remove(image)
            # Blender rows are bottom-up; atlas row 0 (direction 0) is the top of the PNG.
            row=args.directions-1-direction
            atlas[row*size:(row+1)*size,frame*size:(frame+1)*size]=rgba
        print(f'INFANTRY_ANIMATION_DIRECTION {args.faction} {args.unit} {direction}',flush=True)
    pose(0)
    out=bpy.data.images.new('anim atlas',width=frames*size,height=args.directions*size,alpha=True)
    out.alpha_mode='STRAIGHT';out.pixels[:]=atlas.ravel()
    out.filepath_raw=str(output/'anim-atlas-v1.png');out.file_format='PNG';out.save()
    bpy.ops.wm.save_as_mainfile(filepath=str(source_dir/(args.unit.lower()+'-animation-source-v1.blend')))
    (output/'anim-atlas-v1.json').write_text(json.dumps({'version':1,'faction':args.faction,'unit':args.unit,
        'directions':args.directions,'framesPerDirection':frames,'framePixels':size,'logicalFrameSize':70,
        'pivot':[.5,.5],'angleZero':'world +X','rotation':'positive world XY','projectionYRatio':.57,
        'clips':{'walk':[0,6],'fire':[6,2],'death':[8,4]},
        'layout':'one row per direction, one column per frame',
        'source':'tools/render_faction_tanks.py --animation','renderer':'Blender Cycles '+args.device,'samples':args.samples},indent=2)+'\n')
    print('INFANTRY_ANIMATION_OK '+args.faction+' '+args.unit,flush=True)
    sys.exit(0)

# Frames retain a common ground pivot, so hull and independently aimed turret align.
# Each layer is rendered separately with stable global lighting, then packed by Blender.
columns=4;rows=math.ceil(args.directions/columns)
for name in render_layers:
    for obj in bpy.data.objects:
        if obj.type=='MESH':obj.hide_render=obj.parent!=parents[name]
    import numpy as np
    atlas=bpy.data.images.new(name+' atlas',width=args.size*columns,height=args.size*rows,alpha=True)
    atlas.alpha_mode='STRAIGHT'
    pixels=np.zeros((args.size*rows,args.size*columns,4),dtype=np.float32)
    for direction in range(args.directions):
        parents[name].rotation_euler[2]=math.pi/2-direction*math.tau/args.directions
        scene.render.filepath=str(scratch/f'{name}-{direction:02}.png')
        bpy.ops.render.render(write_still=True)
        frame=bpy.data.images.load(scene.render.filepath,check_existing=False)
        rgba=np.array(frame.pixels[:],dtype=np.float32).reshape(args.size,args.size,4)
        # Blender pixel arrays are bottom-up; atlas row zero is the top row in Godot.
        col=direction%columns;row=rows-1-direction//columns
        pixels[row*args.size:(row+1)*args.size,col*args.size:(col+1)*args.size]=rgba
        bpy.data.images.remove(frame)
        print(f'TANK_RENDER_FRAME {args.faction} {name} {direction}',flush=True)
    atlas.pixels[:]=pixels.ravel()
    atlas.filepath_raw=str(output/f'{name}-atlas-v1.png');atlas.file_format='PNG';atlas.save()
    bpy.data.images.remove(atlas)
metadata={'version':1,'faction':args.faction,'directions':args.directions,'columns':columns,'rows':rows,
    'framePixels':args.size,'logicalFrameSize':70 if args.unit in ['Infantry','Rocket','Engineer'] else 106 if args.unit=='PrismTank' else 96 if args.unit=='Tank' else 120 if args.unit=='Artillery' else 88 if args.unit=='Medic' else 104 if args.unit=='Harvester' else 118 if args.unit=='Lifter' else 112 if args.unit=='Skyhammer' else 108 if args.unit=='Marauder' else 132 if args.unit=='Tidebreaker' else 104 if args.unit=='Corsair' else 124 if args.unit=='Atlas' else 108 if args.unit=='Kestrel' else 92 if args.unit=='Wisp' else 100,'pivot':[.5,.5],'angleZero':'world +X','rotation':'positive world XY',
    'projectionYRatio':.57,'source':'tools/render_faction_tanks.py','renderer':'Blender Cycles '+args.device,'samples':args.samples,
    'unit':args.unit,'layers':[name+'-atlas-v1.png' for name in render_layers]}
if args.unit=='Artillery':
    metadata['muzzleModel']={'Bastion':[3.174,0,1.4],'Veil':[3.11,0,1.35],'Resonance':[3.19,0,1.4]}[args.faction]
    metadata['cameraOrthoSize']=6.8
if args.unit in ('Tidebreaker','Corsair','Marauder','Kestrel','Hornet','Skyhammer'):
    # Actual forward gun faces / wing launcher tips in body-local model coordinates.
    points={
        'Hornet':{'Bastion':(1.9075,.17,.03),'Veil':(1.885,.105,0),'Resonance':(1.83,0,.07)},
        'Skyhammer':{'Bastion':(.88,0,-.24),'Veil':(.6,.62,-.08),'Resonance':(2.31,0,.06)},
        'Tidebreaker':{'Bastion':(3.15,0,1.05),'Veil':(2.85,0,.84),'Resonance':(2.85,0,.9)},
        'Corsair':{'Bastion':(2.15,0,.84),'Veil':(2.05,0,.68),'Resonance':(1.9,0,.72)},
        'Marauder':{'Bastion':(2.2,0,-.02),'Veil':(.85,.95,.06),'Resonance':(1.85,0,.06)},
        'Kestrel':{'Bastion':(1.075,.72,-.02),'Veil':(.85,.5,-.06),'Resonance':(1.3,.5,0)},
    }
    muzzle=Vector(points[args.unit][args.faction])
    metadata['muzzleModel']=list(muzzle)
    metadata['muzzleOffsets']=[]
    for direction in range(args.directions):
        parents['body'].rotation_euler[2]=math.pi/2-direction*math.tau/args.directions
        bpy.context.view_layer.update()
        projected=world_to_camera_view(scene,camera,parents['body'].matrix_world@muzzle)
        metadata['muzzleOffsets'].append([(projected.x-.5)*metadata['logicalFrameSize'],(.5-projected.y)*metadata['logicalFrameSize']])
if args.unit=='Tank':
    # The front cap of the retained bore/lens, in turret-local model coordinates.
    muzzle=Vector((2.288,0,1.05) if args.faction=='Resonance' else (2.376,0,1.08))
    metadata['muzzleModel']=list(muzzle)
    metadata['cameraOrthoSize']=camera.data.ortho_scale
    metadata['muzzleOffsets']=[]
    for direction in range(args.directions):
        parents['turret'].rotation_euler[2]=math.pi/2-direction*math.tau/args.directions
        bpy.context.view_layer.update()
        projected=world_to_camera_view(scene,camera,parents['turret'].matrix_world@muzzle)
        metadata['muzzleOffsets'].append([(projected.x-.5)*metadata['logicalFrameSize'],(.5-projected.y)*metadata['logicalFrameSize']])
(output/'atlas-v1.json').write_text(json.dumps(metadata,indent=2)+'\n')
print('TANK_RENDER_OK '+args.faction,flush=True)
