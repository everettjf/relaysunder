# visual_coverage.py — 按现代兵种目录盘点实际美术覆盖。
# 学习与使用：先读目录解析与输出清单；来源存在和人工审阅通过是独立状态。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Inventory every available modern roster variant and its actual source artwork.

This is a coverage manifest, not a claim of visual acceptance. Review status is kept
separate from source existence so a generated file cannot silently count as finished.
"""
import json
import re
from pathlib import Path

root=Path(__file__).resolve().parents[1]
kinds=[x.strip() for x in re.search(r'public enum Kind \{([^}]+)',(root/'Scripts/Simulation/UnitModels.cs').read_text())[1].split(',')]
content=(root/'Scripts/Core/Content.cs').read_text()
owners=dict(re.findall(r'\[Kind\.(\w+)\][^\n]*Owner:\s*Faction\.(\w+)',content))
painted={'Base':'command-core-v1.png','Factory':'vehicle-factory-v1.png',
         'StormConduit':'storm-conduit-v1.png','MissileSilo':'missile-silo-v1.png','SignalSpire':'signal-spire-v1.png'}
shared={'PowerPlant':'fusion-plant-v1.png','Refinery':'refinery-v1.png','Barracks':'barracks-v1.png',
        'DroneBay':'drone-bay-v1.png','Turret':'turret-platform-v1.png'}
output=root/'docs/playtests/colorful-overhaul/coverage.json'
previous=json.loads(output.read_text()) if output.exists() else {}
reviews={row['id']:row for row in previous.get('variants',[])}
rows=[]
for kind in kinds:
    for faction in ['Bastion','Veil','Resonance']:
        if kind in owners and faction!=owners[kind]:
            continue
        folder=root/'Assets/Factions'/faction/kind
        if (folder/'atlas-v1.json').exists():
            meta=json.loads((folder/'atlas-v1.json').read_text())
            sources=[str((folder/x).relative_to(root)) for x in meta['layers']]
            route='direction-atlas'
        elif (folder/'sprite-v1.json').exists():
            sources=[str((folder/(kind.lower()+'-v1.png')).relative_to(root))]
            route='rendered-building'
        elif kind in painted:
            sources=[f'Assets/Factions/{faction}/{painted[kind]}'];route='painted-building'
        elif kind in shared:
            sources=[f'Assets/Buildings/{shared[kind]}'];route='shared-building'
        elif kind in ['Infantry','Rocket']:
            sources=['Scripts/Presentation/Rendering/InfantryDrawing.cs'];route='procedural-infantry'
        else:
            raise ValueError(f'No reviewed rendering route for {faction}/{kind}')
        if not all((root/x).is_file() for x in sources):
            raise ValueError(f'Missing source for {faction}/{kind}')
        identity=f'{faction}/{kind}'
        prior=reviews.get(identity,{})
        rows.append(dict(id=identity,kind=kind,faction=faction,route=route,sources=sources,
                         review=prior.get('review','pending'),evidence=prior.get('evidence',[])))
result=dict(schema=1,scope='All currently available modern FactionRoster variants; existence is not visual acceptance',
            kinds=len(kinds),variants=rows,otherScopes=previous.get('otherScopes',{
                'terrain-eight-styles':'pending','effects-and-states':'pending','hud-and-icons':'pending',
                'menus-and-brand':'pending','legacy-and-fallbacks':'pending','performance':'pending',
                'natural-play-and-export':'pending','pull-request-and-ci':'pending'}))
output.parent.mkdir(parents=True,exist_ok=True)
output.write_text(json.dumps(result,indent=2)+'\n')
print(f'VISUAL_COVERAGE {len(kinds)} kinds, {len(rows)} available faction variants; '+
      f'{sum(r["review"]=="accepted" for r in rows)} accepted; other scopes tracked separately')
