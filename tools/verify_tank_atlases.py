#!/usr/bin/env python3
# verify_tank_atlases.py — 只读检查载具分层图集的布局与元数据。
# 学习与使用：先读目录扫描和图集断言；素材或帧契约变化后运行。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Read-only structural validation for rendered tank layer atlases."""
import argparse
import hashlib
import json
import math
from pathlib import Path
from PIL import Image

root=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument("--unit",choices=["Tank","Hornet","Artillery","Medic","Harvester","Skyhammer","Marauder","Lifter","Wisp","Kestrel","Atlas","Tidebreaker","Corsair","Infantry","Rocket","PrismTank"],default="Tank")
parser.add_argument("--root",type=Path,default=root/'Assets'/'Factions',help="candidate Factions root to validate before promotion")
options=parser.parse_args();unit=options.unit
frames=0
for faction in (['Bastion'] if unit=='PrismTank' else ['Bastion','Veil','Resonance']):
    folder=options.root/faction/unit
    metadata=json.loads((folder/'atlas-v1.json').read_text())
    assert metadata['faction']==faction and metadata['version']==1
    if unit=='Artillery':
        assert metadata['cameraOrthoSize']>0 and 0<metadata['projectionYRatio']<1
        assert len(metadata['muzzleModel'])==3 and all(math.isfinite(v) for v in metadata['muzzleModel'])
    count=metadata['directions'];columns=metadata['columns'];size=metadata['framePixels']
    if unit=='Tank':
        assert metadata['cameraOrthoSize']>0
    if unit in ('Tank','Tidebreaker','Corsair','Marauder','Kestrel','Hornet','Skyhammer'):
        assert len(metadata['muzzleOffsets'])==count
        for point in metadata['muzzleOffsets']:
            assert len(point)==2 and all(math.isfinite(v) and abs(v)<metadata['logicalFrameSize']/2 for v in point)
    assert metadata['pivot']==[.5,.5] and metadata['logicalFrameSize']>0
    assert (folder/'Source'/(unit.lower()+'-source-v1.blend')).is_file()
    for layer in metadata['layers']:
        with Image.open(folder/layer) as atlas:
            assert atlas.mode=='RGBA'
            assert atlas.size==(columns*size,metadata['rows']*size)
            distinct=set()
            for index in range(count):
                x=index%columns*size;y=index//columns*size
                frame=atlas.crop((x,y,x+size,y+size));alpha=frame.getchannel('A')
                assert alpha.getextrema()==(0,255), (faction,layer,index,'missing solid or transparent pixels')
                box=alpha.getbbox()
                assert box and box[0]>=2 and box[1]>=2 and box[2]<=size-2 and box[3]<=size-2, (faction,layer,index,'clipped geometry or insufficient frame gutter')
                if (unit=='Tank' and layer.startswith('turret')) or unit in ('Tidebreaker','Corsair','Marauder','Kestrel','Hornet','Skyhammer'):
                    # Projected model tip must land beside actual nontransparent
                    # barrel pixels, not just be numerically finite metadata.
                    tip=metadata['muzzleOffsets'][index]
                    px,py=[round((v/metadata['logicalFrameSize']+.5)*size) for v in tip]
                    # Resonance strike aperture is a 0.02-model-unit disc; side-on
                    # antialiasing peaks at 85/255 in the retained 192px frame.
                    minimum=64 if unit=='Skyhammer' and faction=='Resonance' else 128
                    # The neighbourhood is two pixels of the original 192 px frame; it scales with the frame so the
                    # tolerance stays the same in logical (on-screen) units at 384 px.
                    reach=max(2,round(2*size/192))
                    assert alpha.crop((px-reach,py-reach,px+reach+1,py+reach+1)).getextrema()[1]>=minimum,(faction,index,'muzzle misses barrel pixels')
                distinct.add(hashlib.sha256(frame.tobytes()).hexdigest());frames+=1
            assert len(distinct)==count, (faction,layer,'duplicate direction frames')
    print('PASS',faction,unit,'complete layers with transparent gutters and unique headings')
print(unit.upper()+'_ATLASES_OK',frames,'frames')
