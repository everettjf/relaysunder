# visual_contact_sheet.py — 从实际运行时素材生成审阅联系表。
# 学习与使用：先读输入列表和输出路径；需要图像依赖，只生成审阅文件。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Assemble actual runtime sprites for visual review; never modifies source assets."""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--root',type=Path,default=Path('Assets/Factions'))
parser.add_argument('--fallback-root',type=Path,default=Path('Assets/Factions'))
parser.add_argument('--output',type=Path,required=True)
parser.add_argument('--structures',action='store_true')
args=parser.parse_args()
units=(['Aegis','Sentinel','PhotonArray','Shipyard','ChronoChamber','FieldEmitter'] if args.structures else
       ['Tank','Hornet','Artillery','Medic','Harvester','Skyhammer','Marauder','Lifter','Wisp','Kestrel','Atlas','Tidebreaker'])
factions=['Bastion','Veil','Resonance']
cell_w,cell_h=288,225
sheet=Image.new('RGB',(cell_w*3+120,cell_h*len(units)+70),'#27313b')
draw=ImageDraw.Draw(sheet)
font=ImageFont.load_default(size=16)
for col,faction in enumerate(factions):
    draw.text((145+col*cell_w,20),faction,font=font,fill='#edf5f7')
for row,unit in enumerate(units):
    y=70+row*cell_h
    draw.text((12,y+85),unit,font=font,fill='#cadbe3')
    for col,faction in enumerate(factions):
        folder=args.root/faction/unit
        if not folder.exists():folder=args.fallback_root/faction/unit
        metadata=folder/('sprite-v1.json' if args.structures else 'atlas-v1.json')
        if not metadata.exists():continue
        data=json.loads(metadata.read_text())
        if args.structures:
            tile=Image.open(folder/(unit.lower()+'-v1.png')).convert('RGBA')
            tile.thumbnail((220,200),Image.Resampling.LANCZOS)
        else:
            size=data['framePixels'];tile=Image.new('RGBA',(size,size))
            for name in data['layers']:
                with Image.open(folder/name) as atlas:
                    tile=Image.alpha_composite(tile,atlas.crop((0,0,size,size)))
        x=120+col*cell_w+(cell_w-tile.width)//2
        sheet.paste(tile,(x,y),tile)
        if not args.structures:
            actual=tile.resize((data['logicalFrameSize'],data['logicalFrameSize']),Image.Resampling.LANCZOS)
            sheet.paste(actual,(x+tile.width-actual.width//2,y+140),actual)
args.output.parent.mkdir(parents=True,exist_ok=True)
sheet.save(args.output)
print(args.output)
