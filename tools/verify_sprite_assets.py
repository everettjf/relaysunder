#!/usr/bin/env python3
# verify_sprite_assets.py — 只读检查建筑源图像的尺寸与透明度。
# 学习与使用：先读 inspect 再读 main；需要 Pillow，失败应修复源素材后重新导入。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Check source building sprites before import. Requires Pillow; never edits images."""
import argparse
from pathlib import Path
import sys
from PIL import Image


def inspect(path):
    problems = []
    with Image.open(path) as image:
        image.load()
        if min(image.size) < 1024:
            problems.append(f"source too small: {image.width}x{image.height}, minimum 1024 per axis")
        if image.format != "PNG":
            problems.append("expected PNG")
        if "A" not in image.getbands():
            problems.append("missing alpha channel")
        else:
            alpha = image.getchannel("A")
            low, high = alpha.getextrema()
            if low != 0 or high != 255:
                problems.append(f"expected transparent background and opaque subject; alpha range {low}..{high}")
            corners = [(0, 0), (image.width-1, 0), (0, image.height-1), (image.width-1, image.height-1)]
            if any(alpha.getpixel(point) != 0 for point in corners):
                problems.append("canvas corners must be transparent")
    return problems


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("paths", nargs="*", type=Path)
    args = parser.parse_args()
    paths = args.paths or sorted((Path(__file__).resolve().parents[1] / "Assets/Buildings").glob("*.png"))
    if not paths:
        print("No sprite assets found", file=sys.stderr)
        return 1
    failed = False
    for path in paths:
        try:
            problems = inspect(path)
        except (OSError, ValueError) as error:
            problems = [str(error)]
        failed |= bool(problems)
        print(f"{'FAIL' if problems else 'PASS'} {path}: {'; '.join(problems) or 'high-resolution PNG with transparent border'}")
    return int(failed)


if __name__ == "__main__":
    sys.exit(main())
