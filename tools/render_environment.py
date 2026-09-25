# render_environment.py — 使用 Blender 生成确定性的环境模型与图集。
# 学习与使用：先读材质和场景构造；在 Blender 后台执行，会写入素材和可编辑源场景。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Original deterministic environment kit. Run with Blender --background --python tools/render_environment.py.
Produces editable scene, dimetric rocks/snow/vegetation atlas and seamless surface materials.
"""
import bpy, math, random, json
import numpy as np
from pathlib import Path
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view
root=Path(__file__).resolve().parents[1]
out=root/'Assets/Terrain/Environment';out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True
scene.render.film_transparent=True;scene.render.resolution_x=scene.render.resolution_y=192
scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA'
scene.view_settings.view_transform='Standard';scene.world.color=(.32,.38,.45)
for name,pos,power,size in [('Sunlight',(-3,-4,7),650,4),('Sky',(4,1,5),260,5)]:
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.shape='DISK';d.size=size
 o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
d=bpy.data.cameras.new('Dimetric');d.type='ORTHO';d.ortho_scale=3.4
cam=bpy.data.objects.new('Camera',d);scene.collection.objects.link(cam)
cam.location=Vector((8,8,math.sqrt(128)*math.tan(math.asin(.57))))+Vector((0,0,.55))
cam.rotation_euler=(Vector((0,0,.55))-cam.location).to_track_quat('-Z','Y').to_euler();scene.camera=cam

def mat(name,rgb):
 m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*rgb,1);p.inputs['Roughness'].default_value=.88
 if name.startswith('Slate'):
  tex=m.node_tree.nodes.new('ShaderNodeTexNoise');tex.inputs['Scale'].default_value=9;tex.inputs['Detail'].default_value=2
  bump=m.node_tree.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.22;bump.inputs['Distance'].default_value=.08
  m.node_tree.links.new(tex.outputs['Fac'],bump.inputs['Height']);m.node_tree.links.new(bump.outputs['Normal'],p.inputs['Normal'])
 return m
rock=[mat('Slate '+str(i),(.23+i*.024,.27+i*.024,.28+i*.025)) for i in range(5)]
snow=mat('Wind packed snow',(.82,.9,.94));grass=[mat('Meadow '+str(i),(.12+i*.025,.21+i*.036,.052+i*.012)) for i in range(5)]
kit=[]
for variant in range(8):
 rng=random.Random(220+variant)
 # Unequal rings preserve broad readable planes, avoiding noisy tiny rock fragments.
 verts=[];n=11
 for ring,(radius,z) in enumerate([(1,0),(.92,.32),(.70,.9),([.18,.36,.46,.24,.32,.20,.43,.28][variant],1.5)]):
  for j in range(n):
   a=j*math.tau/n;rr=radius*rng.uniform(.8,1.08)
   verts.append((math.cos(a)*rr*.72+ring*.035*math.sin(variant*2),math.sin(a)*rr*.66+ring*.045*math.cos(variant),z*(.72+variant%3*.22)+rng.uniform(-.035,.035)))
 verts.append((.04,-.06,1.58*(.72+variant%3*.22)))
 faces=[]
 for ring in range(3):
  for j in range(n):faces.append((ring*n+j,ring*n+(j+1)%n,(ring+1)*n+(j+1)%n,(ring+1)*n+j))
 for j in range(n):faces.append((3*n+j,3*n+(j+1)%n,4*n))
 for snowy in [False,True]:
  mesh=bpy.data.meshes.new('Ridge mesh');mesh.from_pydata(verts,[],faces);mesh.update()
  ob=bpy.data.objects.new(('Snow ridge ' if snowy else 'Rock ridge ')+str(variant),mesh);scene.collection.objects.link(ob)
  for m in rock+[snow]:mesh.materials.append(m)
  for p in mesh.polygons:p.material_index=5 if snowy and p.center.z>.52 and p.normal.z>.35 else rng.randrange(5)
  # Snow cornice follows the actual summit, separate from the vertical exposed rock faces.
  bevel=ob.modifiers.new('Weathered edges','BEVEL');bevel.width=.025;bevel.segments=2
  ob.hide_render=True;kit.append(ob)
for variant in range(6):
 rng=random.Random(700+variant);verts=[];faces=[]
 for i in range(48 if variant<4 else 20):
  x,y=rng.uniform(-.58,.58),rng.uniform(-.5,.5);h=rng.uniform(.10,.40) if variant<4 else rng.uniform(.07,.2)
  a=rng.random()*math.tau;w=rng.uniform(.02,.065)
  k=len(verts);verts.extend([(x-math.cos(a)*w,y-math.sin(a)*w,0),(x+math.cos(a)*w,y+math.sin(a)*w,0),(x+.10,y+.04,h)])
  faces.append((k,k+1,k+2))
 mesh=bpy.data.meshes.new('Tuft mesh');mesh.from_pydata(verts,[],faces);mesh.update()
 ob=bpy.data.objects.new('Meadow tuft '+str(variant),mesh);scene.collection.objects.link(ob)
 for m in grass:mesh.materials.append(m)
 for p in mesh.polygons:p.material_index=rng.randrange(5)
 ob.hide_render=True;kit.append(ob)
# Save a complete editable library; atlas render visibility is selected explicitly below.
(out/'Source').mkdir(exist_ok=True)
(out/'Source/.gdignore').touch()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Source/environment-source.blend'))
anchor=world_to_camera_view(scene,cam,Vector((0,0,0)))
atlas=np.zeros((192*3,192*8,4),dtype=np.float32)
metadata={'schema':1,'frame':192,'columns':8,'projectionYRatio':.57,'anchor':[anchor.x,1-anchor.y],'modules':[]}
for i,ob in enumerate(kit):
 ob.hide_render=False;scene.render.filepath=str(out/'frame.png');bpy.ops.render.render(write_still=True)
 im=bpy.data.images.load(str(out/'frame.png'),check_existing=False)
 pixels=np.array(im.pixels[:],dtype=np.float32).reshape(192,192,4)
 # Blender image buffers use bottom-up rows, so atlas row 0 starts at its top.
 row,col=divmod(i,8);atlas[(2-row)*192:(3-row)*192,col*192:(col+1)*192]=pixels
 bpy.data.images.remove(im);ob.hide_render=True
 metadata['modules'].append({'name':ob.name,'index':i,'footprint':[1,1]})
im=bpy.data.images.new('Environment atlas',width=1536,height=576,alpha=True);im.pixels.foreach_set(atlas.ravel());im.filepath_raw=str(out/'modules.png');im.file_format='PNG';im.save()
(out/'frame.png').unlink();(out/'modules.json').write_text(json.dumps(metadata,indent=2)+'\n')
# Periodic multi-scale value noise: seamless in both axes, no photographic source.
n=256;y,x=np.mgrid[:n,:n]/n
rng=np.random.default_rng(917)
def noise(freq):
 grid=rng.random((freq,freq));xx=x*freq;yy=y*freq;ix=xx.astype(int);iy=yy.astype(int);fx=xx-ix;fy=yy-iy
 fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy)
 return (grid[iy%freq,ix%freq]*(1-fx)+grid[iy%freq,(ix+1)%freq]*fx)*(1-fy)+(grid[(iy+1)%freq,ix%freq]*(1-fx)+grid[(iy+1)%freq,(ix+1)%freq]*fx)*fy
macro=noise(4);medium=noise(18);grain=noise(90)
for name,base in [('grass',(.37,.47,.24)),('snow',(.81,.87,.89)),('soil',(.51,.40,.27)),('gravel',(.39,.42,.41))]:
 texture=np.zeros((n,n,4),np.float32);variation=(macro-.5)*.025+(medium-.5)*.035+(grain-.5)*.025
 if name=='grass':variation+=(np.sin(x*math.tau*86+y*math.tau*21)*.012)*(medium>.48)
 if name=='snow':variation+=(np.sin(x*math.tau*5+y*math.tau*13+macro*3)*.012)
 if name=='gravel':variation+=(grain>.66)*.07
 texture[:,:,:3]=np.clip(np.array(base)[None,None,:]+variation[:,:,None],0,1);texture[:,:,3]=1
 im=bpy.data.images.new(name,width=n,height=n,alpha=True);im.pixels.foreach_set(texture.ravel());im.filepath_raw=str(out/(name+'.png'));im.file_format='PNG';im.save()
# Organic feathered patch for transitions and contact shadows.
a=np.zeros((n,n,4),np.float32);r=np.sqrt(((x-.5)*2)**2+((y-.5)*2)**2)
a[:,:,:3]=1;a[:,:,3]=np.clip((1-r+(macro-.5)*.20)*3,0,1)*np.clip((.95-r)*8,0,1)
im=bpy.data.images.new('Blend mask',width=n,height=n,alpha=True);im.pixels.foreach_set(a.ravel());im.filepath_raw=str(out/'blend-mask.png');im.file_format='PNG';im.save()
print('ENVIRONMENT_KIT_OK',len(kit),'modules, 4 periodic surfaces, blend mask')
