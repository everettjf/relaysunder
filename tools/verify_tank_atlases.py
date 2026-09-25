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
parser.add_argument("--unit",choices=["Tank","Hornet","Artillery","Medic","Harvester","Skyhammer","Marauder","Lifter","Wisp","Kestrel","Atlas","Tidebreaker","Infantry","Rocket","PrismTank"],default="Tank")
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
                distinct.add(hashlib.sha256(frame.tobytes()).hexdigest());frames+=1
            assert len(distinct)==count, (faction,layer,'duplicate direction frames')
    print('PASS',faction,unit,'complete layers with transparent gutters and unique headings')
print(unit.upper()+'_ATLASES_OK',frames,'frames')
