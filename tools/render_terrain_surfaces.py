# render_terrain_surfaces.py — 生成六种可平铺的地表材质（草地、雪地、土地、碎石、沙地、火山灰）。
# 学习与使用：纯 Python 标准库，无第三方依赖；python3 tools/render_terrain_surfaces.py 直接覆盖 Assets/Terrain/Environment 下六张 PNG。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Original deterministic ground surfaces for the battlefield.

The battle draws one surface tile every twelve map cells. The first version (rendered by
render_environment.py) was 256 px and built gravel from a hard threshold on fine noise, which
became blocky, camouflage-like squares at 4K. These are 512 px, periodic in both axes, and use
only smooth multi-octave value noise: large warm/cool patches, medium mottling and soft-edged
grain, with no hard thresholds. Seeds are fixed, so a rerun writes identical files.

Sand (desert maps) and ash (volcanic maps) were added for the 2026-11 preview: desert maps had borrowed the
brown soil tile and volcanic maps a tinted gravel, so neither biome read as itself. Sand carries low wind
ripples; ash carries dark cinder flecks and faint warm seams.
"""
import math, random, struct, zlib
from pathlib import Path

N = 512
OUT = Path(__file__).resolve().parents[1] / 'Assets/Terrain/Environment'


class PeriodicNoise:
    """Smoothstep-interpolated value noise on a grid that wraps, so the tile is seamless."""

    def __init__(self, freq, seed):
        rng = random.Random(seed)
        self.freq = freq
        self.grid = [[rng.random() for _ in range(freq)] for _ in range(freq)]

    def at(self, u, v):
        f = self.freq
        x, y = u * f, v * f
        ix, iy = int(x), int(y)
        fx, fy = x - ix, y - iy
        fx = fx * fx * (3 - 2 * fx)
        fy = fy * fy * (3 - 2 * fy)
        g = self.grid
        a = g[iy % f][ix % f]; b = g[iy % f][(ix + 1) % f]
        c = g[(iy + 1) % f][ix % f]; d = g[(iy + 1) % f][(ix + 1) % f]
        return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def smoothstep(e0, e1, x):
    t = min(1.0, max(0.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


def write_png(path, rows):
    raw = b''.join(b'\x00' + bytes(row) for row in rows)
    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data) & 0xffffffff)
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', N, N, 8, 6, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    path.write_bytes(png)


# Shared octaves (same seeds for every surface keep the four materials related in scale).
macro = PeriodicNoise(3, 917)
patch = PeriodicNoise(7, 918)
medium = PeriodicNoise(19, 919)
fine = PeriodicNoise(53, 920)
grain = PeriodicNoise(131, 921)
hue = PeriodicNoise(5, 922)

# name: base colour, warm/cool patch colours, and amplitudes (macro, medium, fine, grain, pebble)
SURFACES = {
    'grass': ((.37, .47, .24), (.41, .48, .24), (.33, .45, .25), (.030, .028, .018, .010, .0)),
    'snow': ((.81, .87, .89), (.84, .88, .89), (.77, .84, .89), (.020, .016, .010, .006, .0)),
    'soil': ((.51, .40, .27), (.54, .42, .28), (.47, .38, .27), (.030, .030, .020, .012, .022)),
    'gravel': ((.39, .42, .41), (.41, .42, .40), (.37, .41, .42), (.020, .022, .016, .012, .040)),
    'sand': ((.80, .69, .49), (.83, .71, .49), (.76, .66, .49), (.026, .022, .012, .010, .0)),
    'ash': ((.27, .26, .26), (.30, .27, .25), (.24, .24, .26), (.030, .026, .020, .014, .030)),
}


def render(name):
    base, warm, cool, (a_macro, a_medium, a_fine, a_grain, a_pebble) = SURFACES[name]
    rows = []
    for py in range(N):
        v = py / N
        row = bytearray()
        for px in range(N):
            u = px / N
            # Large patches blend toward a warm (dry) or cool (damp/shaded) variant of the base colour.
            t = smoothstep(.25, .75, hue.at(u, v) * .7 + patch.at(u, v) * .3)
            colour = [cool[i] + (warm[i] - cool[i]) * t for i in range(3)]
            shade = ((macro.at(u, v) - .5) * a_macro + (medium.at(u, v) - .5) * a_medium
                     + (fine.at(u, v) - .5) * a_fine + (grain.at(u, v) - .5) * a_grain)
            # Soft-edged pebbles: a smooth ramp on the fine octave, lightened on top and darkened below
            # so they read as small stones, never as hard square specks.
            if a_pebble:
                stone = smoothstep(.62, .78, fine.at(u, v) * .6 + grain.at(u, v) * .4)
                under = smoothstep(.62, .78, fine.at(u, v + 1.5 / N) * .6 + grain.at(u, v + 1.5 / N) * .4)
                shade += stone * a_pebble - max(0.0, under - stone) * a_pebble * .8
            if name == 'grass':
                shade += math.sin((u * 86 + v * 21) * math.tau) * .008 * smoothstep(.45, .6, medium.at(u, v))
            if name == 'sand':
                # Wind ripples: long low waves bent by the medium octave, strongest away from the patches.
                ripple = math.sin((u * 31 + v * 9 + medium.at(u, v) * 1.4) * math.tau)
                shade += ripple * .014 * (1 - .5 * t)
            if name == 'ash':
                # Cinder flecks darken; faint warm seams follow the patch boundary like cooled vents.
                shade -= smoothstep(.70, .82, grain.at(u, v) * .7 + fine.at(u, v) * .3) * .05
                seam = 1 - min(1.0, abs(patch.at(u, v) - .5) * 28)
                colour = [colour[0] + seam * .05, colour[1] + seam * .018, colour[2]]
            if name == 'snow':
                shade += math.sin((u * 5 + v * 13) * math.tau + macro.at(u, v) * 3) * .010
            for i in range(3):
                row.append(max(0, min(255, round((colour[i] + shade) * 255))))
            row.append(255)
        rows.append(row)
    write_png(OUT / f'{name}.png', rows)


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    for surface in SURFACES:
        render(surface)
    print('TERRAIN_SURFACES_OK', len(SURFACES), 'periodic surfaces at', N, 'px')
