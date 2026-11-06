# verify_environment_assets.py — 检查环境图集安全性与材质连续性。
# 学习与使用：先读资源路径与断言；输入是保留的源素材，不修改图像。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Check atlas safety and material continuity for the original environment kit."""
import json
from pathlib import Path
from PIL import Image
root=Path(__file__).resolve().parents[1]
kit=root/'Assets/Terrain/Environment'
meta=json.loads((kit/'modules.json').read_text())
atlas=Image.open(kit/'modules.png').convert('RGBA')
assert atlas.size==(1536,576) and meta['frame']==192 and len(meta['modules'])==22
assert meta['anchor'][0]==.5 and .62<meta['anchor'][1]<.65
bounds=[]
for module in meta['modules']:
    i=module['index'];x=i%8*192;y=i//8*192
    frame=atlas.crop((x,y,x+192,y+192));box=frame.getchannel('A').getbbox()
    assert box and min(box[:2])>=8 and max(box[2:])<=184, (i,box)
    bounds.append(box)
for i in range(0,16,2):
    assert bounds[i]==bounds[i+1], 'Snow variant changed footprint/pivot'
seams={}
for name in ['grass','snow','soil','gravel','sand','ash']:
    image=Image.open(kit/(name+'.png')).convert('RGB');w,h=image.size
    differences=[abs(a-b) for y in range(h) for a,b in zip(image.getpixel((0,y)),image.getpixel((w-1,y)))]
    differences += [abs(a-b) for x in range(w) for a,b in zip(image.getpixel((x,0)),image.getpixel((x,h-1)))]
    seams[name]={'mean':sum(differences)/len(differences),'max':max(differences)}
    # Opposite edges are adjacent periodic samples, not duplicate pixels. Compare
    # their gradient with ordinary neighboring pixels to catch a visible seam.
    interior=[abs(a-b) for y in range(0,h,4) for x in range(w-1) for a,b in zip(image.getpixel((x,y)),image.getpixel((x+1,y)))]
    assert seams[name]['mean']<sum(interior)/len(interior)*1.5+.25, (name,seams[name])
    assert 'mipmaps/generate=true' in (kit/(name+'.png.import')).read_text()
mask=Image.open(kit/'blend-mask.png').getchannel('A');w,h=mask.size
assert all(mask.getpixel((x,0))==0 and mask.getpixel((x,h-1))==0 for x in range(w))
assert (kit/'Source/environment-source.blend').stat().st_size>10000
print('ENVIRONMENT_ASSETS_OK',json.dumps({'modules':22,'safeMargins':True,'matchingSnowBounds':True,'surfaceSeams':seams}))
