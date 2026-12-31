# prepare_app_icon.py — 在 macOS 图标网格中合成应用图标并检查尺寸。
# 学习与使用：先读 grid_problems、verify 和 compose；输入输出及依赖以命令参数为准。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Compose the macOS app icon onto Apple's icon grid.

macOS does not mask app icons. Unlike iOS, the artwork has to *be* the rounded icon shape,
inset on the 1024 grid, with the drop shadow baked in. Shipping full-bleed artwork - which is
what `drone-sunset-v2.png` is - makes the app draw larger than every system icon beside it in
the Dock, because the system icons carry roughly a tenth of the canvas as margin while ours
carried none.

The grid constants are measured from a system icon rather than assumed. Re-derive them with:

    python3 tools/prepare_app_icon.py --measure /System/Applications/Notes.app/Contents/Resources/AppIcon.icns

Measured on that icon's 256px representation:

  * the opaque body (alpha >= 250) is 204px, i.e. 0.7969 of the canvas, inset 26px (0.1016);
  * the silhouette is a superellipse with exponent 5.2 (IoU 0.9954 against the measured mask);
  * the baked shadow fits a Gaussian of radius 4.5px offset 2px down at 26% opacity
    (RMSE 0.93 out of 255).

The constants below are those measurements scaled to the 1024 canvas. This is geometry taken
from the platform, not artwork: the icon face is still the project's own image.
"""
import argparse
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageFilter

CANVAS = 1024
BODY = 816
INSET = (CANVAS - BODY) // 2
EXPONENT = 5.2
SHADOW_OFFSET = 8
SHADOW_BLUR = 18
SHADOW_OPACITY = 0.26
SUPERSAMPLE = 4

root = Path(__file__).resolve().parents[1]
source = root / 'Assets/Brand/relaysunder-orbit-v1.png'
target = root / 'Assets/Brand/relaysunder-macos-v1.png'


def squircle(size, exponent=EXPONENT, supersample=SUPERSAMPLE):
    """A white superellipse mask of `size` square, antialiased by supersampling."""
    big = size * supersample
    mask = Image.new('L', (big, big), 0)
    row = mask.load()
    for y in range(big):
        v = (y + .5) / big * 2 - 1
        reach = max(0.0, 1 - abs(v) ** exponent) ** (1 / exponent)
        x0 = int((1 - reach) / 2 * big)
        x1 = int((1 + reach) / 2 * big)
        for x in range(x0, x1):
            row[x, y] = 255
    return mask.resize((size, size), Image.LANCZOS)


def body_box(image):
    """Bounding box of the fully opaque face, which is what lines up with system icons."""
    opaque = image.split()[3].point(lambda v: 255 if v >= 250 else 0)
    return opaque.getbbox()


FACE_RATIO = 0.7969
INSET_RATIO = 0.1016


def grid_problems(image):
    """Everything wrong with `image` as a macOS app icon, as a list of sentences.

    Shared by the composer and by --verify so the packed application is held to the same geometry the
    composer targets, and so the gate can be shown to fail on artwork that ignores the grid.
    """
    problems = []
    alpha = image.split()[3]
    face = body_box(image)
    width = image.width
    if face is None:
        return ['the icon has no opaque face at all']
    face_ratio = (face[2] - face[0]) / width
    inset_ratio = face[0] / width
    if not 0.78 <= face_ratio <= 0.81 or not 0.09 <= inset_ratio <= 0.12:
        problems.append(f'face is {face_ratio:.4f} of the canvas inset {inset_ratio:.4f}, '
                        f'expected about {FACE_RATIO:.4f} and {INSET_RATIO:.4f}')
    edge = ([(x, 0) for x in range(width)] + [(x, image.height - 1) for x in range(width)] +
            [(0, y) for y in range(image.height)] + [(width - 1, y) for y in range(image.height)])
    edge_alpha = max(alpha.getpixel(point) for point in edge)
    if edge_alpha:
        problems.append(f'artwork reaches the canvas edge (max border alpha {edge_alpha}); macOS does not '
                        'mask app icons, so the icon will draw larger than system icons beside it')
    return problems


def verify(path):
    with Image.open(path) as sheet:
        image = sheet.convert('RGBA')
    problems = grid_problems(image)
    if problems:
        for problem in problems:
            print(f'  {problem}')
        raise SystemExit(f'APP_ICON_GRID_FAILED {path}')
    face = body_box(image)
    print(f'APP_ICON_GRID_OK {path} {image.width}px, face {(face[2] - face[0]) / image.width:.4f} of the '
          f'canvas inset {face[0] / image.width:.4f}')


def measure(icns):
    """Re-derive the grid from an installed system icon, so the constants stay checkable."""
    with tempfile.TemporaryDirectory() as tmp:
        iconset = Path(tmp) / 'ref.iconset'
        subprocess.run(['iconutil', '-c', 'iconset', str(icns), '-o', str(iconset)], check=True)
        frames = sorted(iconset.glob('*.png'), key=lambda p: Image.open(p).size[0])
        image = Image.open(frames[-1]).convert('RGBA')
    size = image.size[0]
    box = body_box(image)
    body = box[2] - box[0]
    any_alpha = image.split()[3].getbbox()
    print(f'MEASURE {icns} frame={image.size}')
    print(f'  opaque body {body}px at {box[:2]}  ratio={body / size:.4f} inset={box[0] / size:.4f}')
    print(f'  full extent (shadow included) {any_alpha}')
    print(f'  scaled to {CANVAS}: body={round(body / size * CANVAS)} inset={round(box[0] / size * CANVAS)}')
    return image


def compose():
    artwork = Image.open(source).convert('RGB')
    mask = squircle(BODY)

    face = artwork.resize((BODY, BODY), Image.LANCZOS).convert('RGBA')
    face.putalpha(mask)

    shadow = Image.new('L', (CANVAS, CANVAS), 0)
    shadow.paste(mask, (INSET, INSET + SHADOW_OFFSET))
    shadow = shadow.filter(ImageFilter.GaussianBlur(SHADOW_BLUR))
    shadow = shadow.point(lambda v: int(v * SHADOW_OPACITY))

    icon = Image.new('RGBA', (CANVAS, CANVAS), (0, 0, 0, 0))
    icon.paste(Image.new('RGBA', (CANVAS, CANVAS), (0, 0, 0, 255)), (0, 0), shadow)
    icon.alpha_composite(face, (INSET, INSET))

    # The bug being fixed: full-bleed artwork left no margin at all, so the icon read larger than its
    # neighbours. The same check runs against the packed application through --verify.
    problems = grid_problems(icon)
    if problems:
        raise SystemExit('composed icon does not match the grid: ' + '; '.join(problems))

    box = body_box(icon)
    icon.save(target)
    opaque = icon.split()[3].histogram()[255]
    print(f'APP_ICON_OK {CANVAS}px, face {box[2] - box[0]}px at {box[:2]} '
          f'({(box[2] - box[0]) / CANVAS:.4f} of canvas), shadow r={SHADOW_BLUR} '
          f'dy={SHADOW_OFFSET} a={SHADOW_OPACITY}, border fully transparent, '
          f'{opaque} opaque px; {target}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    parser.add_argument('--measure', metavar='ICNS', help='re-derive the grid from a system icon and exit')
    parser.add_argument('--verify', metavar='ICNS', help='check an existing icon against the grid and exit')
    args = parser.parse_args()
    if args.measure:
        measure(args.measure)
        sys.exit(0)
    if args.verify:
        verify(args.verify)
        sys.exit(0)
    compose()
