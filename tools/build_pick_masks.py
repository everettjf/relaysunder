#!/usr/bin/env python3
# build_pick_masks.py — 为 VRAM 压缩的单位图集生成点击遮罩（每像素 1 位），随包发布供运行时 alpha 点击判定。
# 学习与使用：素材重渲或改动导入设置后运行；--check 只读核对遮罩与图集一致（导出脚本会运行）。生成依赖 Pillow（.build-cache/venv）。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Write or check one-bit picking masks for GPU-compressed atlases.

Unit atlases are imported VRAM-compressed. The exported arm64 build carries them as ASTC, which the runtime
cannot decompress on the CPU, so alpha picking and catalog crops read these masks instead (ArtImages.AlphaMask).
A mask bit is set where the source alpha is at least 39/255 — exactly the 0.15 threshold every caller applies.

Format (`<atlas>.png.pick`): b'RA7PICK1', uint32 width, uint32 height (little endian), uint8 threshold,
the 32-byte SHA-256 of the source PNG, then zlib-compressed rows of packed bits (most significant bit first,
each row padded to whole bytes).
"""
import argparse
import hashlib
import struct
import sys
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
THRESHOLD = 39  # ceil(0.15 * 255): GetPixel(..).A >= .15f
MAGIC = b'RA7PICK1'


def compressed_atlases():
    """Every PNG whose import settings request VRAM compression."""
    for importer in sorted((ROOT / 'Assets/Factions').rglob('*.png.import')):
        # Normal atlases (2D lighting) are never picked or cropped: only colour atlases get a mask.
        if 'compress/mode=2' in importer.read_text() and '-normal-atlas-' not in importer.name:
            yield importer.with_suffix('')


def mask_bytes(png: Path) -> bytes:
    from PIL import Image  # only writing needs Pillow; --check runs on the system Python
    data = png.read_bytes()
    with Image.open(png) as image:
        alpha = image.convert('RGBA').getchannel('A')
    # Mode '1' bytes are rows of packed bits, most significant bit first, each row padded to a whole byte.
    bits = alpha.point(lambda a: 255 if a >= THRESHOLD else 0, mode='1')
    width, height = alpha.size
    return MAGIC + struct.pack('<IIB', width, height, THRESHOLD) + hashlib.sha256(data).digest() + zlib.compress(bits.tobytes(), 9)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--check', action='store_true', help='fail if any mask is missing, stale or orphaned')
    options = parser.parse_args()
    atlases = list(compressed_atlases())
    expected = {png.with_name(png.name + '.pick') for png in atlases}
    problems = [f'orphaned mask: {p.relative_to(ROOT)}' for p in (ROOT / 'Assets/Factions').rglob('*.pick') if p not in expected]
    written = 0
    for png in atlases:
        target = png.with_name(png.name + '.pick')
        if options.check:
            if not target.is_file():
                problems.append(f'missing mask: {target.relative_to(ROOT)}')
                continue
            header = target.read_bytes()[:len(MAGIC) + 9 + 32]
            if header[:len(MAGIC)] != MAGIC or header[len(MAGIC) + 9:] != hashlib.sha256(png.read_bytes()).digest():
                problems.append(f'stale mask: {target.relative_to(ROOT)}')
            continue
        content = mask_bytes(png)
        if not target.is_file() or target.read_bytes() != content:
            target.write_bytes(content)
            written += 1
    if problems:
        print('\n'.join(problems))
        raise SystemExit(1)
    total = sum(p.with_name(p.name + '.pick').stat().st_size for p in atlases)
    action = 'checked' if options.check else f'{written} written'
    print(f'PICK_MASKS_OK {len(atlases)} compressed atlases, {action}, {total / 1048576:.1f} MiB')


if __name__ == '__main__':
    sys.exit(main())
