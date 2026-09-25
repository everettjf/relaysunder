#!/usr/bin/env python3
# clean_sprite_alpha.py — 按指定模式清理图像透明度，保留 RGB。
# 学习与使用：先读 clean 的连通边界规则；选择输入输出路径并逐张审阅结果。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Approved alpha-only cleanup of generated sprites. Never changes RGB channels.

Use --mode residue for real RGBA images; --mode neutral-border for an RGB
checkerboard connected to the canvas edge. Inspect every result: the latter
cannot distinguish a pale object touching the background from the background.
Outputs a new file and a source/output hash record; never edits the source.
"""
import argparse
from collections import deque
import hashlib
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageFilter


# 仅修改透明度；连通背景模式可能误认贴边浅色物体，因此输出必须人工审阅。
def clean(source, mode, floor=165, tolerance=18, seeds=()):
    image = source.convert('RGBA')
    if mode == 'residue':
        if 'A' not in source.getbands():
            raise ValueError('Residue cleanup requires an existing alpha channel')
        alpha = image.getchannel('A').point(lambda a: 0 if a <= 1 else a)
    else:
        width, height = image.size
        rgb_image = image.convert('RGB')
        rgb = list(rgb_image.get_flattened_data() if hasattr(rgb_image, 'get_flattened_data') else rgb_image.getdata())
        candidates = bytearray(min(c) >= floor and max(c)-min(c) <= tolerance for c in rgb)
        exterior = bytearray(width*height)
        queue = deque()
        def visit(i):
            if candidates[i] and not exterior[i]:
                exterior[i] = 1
                queue.append(i)
        for x in range(width):
            visit(x)
            visit((height-1)*width+x)
        for y in range(height):
            visit(y*width)
            visit(y*width+width-1)
        for x,y in seeds:
            if not (0 <= x < width and 0 <= y < height) or not candidates[y*width+x]:
                raise ValueError(f'Interior seed {(x,y)} is not a neutral background pixel')
            visit(y*width+x)
        while queue:
            i = queue.popleft()
            x = i % width
            if x: visit(i-1)
            if x+1 < width: visit(i+1)
            if i >= width: visit(i-width)
            if i+width < width*height: visit(i+width)
        alpha = Image.frombytes('L', image.size, bytes(0 if p else 255 for p in exterior))
        # A subpixel inward feather avoids an opaque fringe without painting RGB.
        alpha = ImageChops.multiply(alpha, alpha.filter(ImageFilter.GaussianBlur(.6)))
    image.putalpha(alpha)
    assert ImageChops.difference(source.convert('RGB'), image.convert('RGB')).getbbox() is None
    return image


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('output', type=Path)
    parser.add_argument('--mode', choices=['residue', 'neutral-border'], required=True)
    parser.add_argument('--floor', type=int, default=165)
    parser.add_argument('--tolerance', type=int, default=18)
    parser.add_argument('--seed', action='append', default=[], help='Reviewed background hole coordinate x,y; repeatable')
    args = parser.parse_args()
    if args.source.resolve() == args.output.resolve():
        parser.error('Output must be different from source')
    with Image.open(args.source) as source:
        seeds = [tuple(map(int, point.split(','))) for point in args.seed]
        output = clean(source, args.mode, args.floor, args.tolerance, seeds)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    output.save(args.output)
    record = dict(source=str(args.source), output=str(args.output), mode=args.mode,
                  floor=args.floor, tolerance=args.tolerance, seeds=seeds, rgbUnchanged=True,
                  sourceSha256=hashlib.sha256(args.source.read_bytes()).hexdigest(),
                  outputSha256=hashlib.sha256(args.output.read_bytes()).hexdigest())
    args.output.with_suffix('.alpha.json').write_text(json.dumps(record, indent=2)+'\n')
    print(json.dumps(record))

if __name__ == '__main__':
    main()
