"""User-authorized, exterior-only alpha extraction for the selected sunset icon.

Preserves every RGB sample and every interior pixel. Only near-black neutral
pixels connected to an image edge are made transparent. No generated redraw.
"""
from collections import deque
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[1]
source = root / 'Assets/Brand/drone-sunset-v1.png'
target = root / 'Assets/Brand/drone-sunset-v2.png'
image = Image.open(source).convert('RGBA')
pixels = image.load()
width, height = image.size
visited = set()
queue = deque([(x, y) for x in range(width) for y in (0, height-1)] +
              [(x, y) for y in range(height) for x in (0, width-1)])
while queue:
    x, y = queue.popleft()
    if (x, y) in visited:
        continue
    r, g, b, _ = pixels[x, y]
    if max(r, g, b) > 24 or max(r, g, b)-min(r, g, b) > 12:
        continue
    visited.add((x, y))
    pixels[x, y] = (r, g, b, 0)
    for nx, ny in ((x-1, y), (x+1, y), (x, y-1), (x, y+1)):
        if 0 <= nx < width and 0 <= ny < height:
            queue.append((nx, ny))
assert visited and pixels[width//2, height//2][3] == 255
assert all(pixels[x,y][3] == 0 for x,y in ((0,0),(0,height-1),(width-1,0),(width-1,height-1)))
original = Image.open(source).convert('RGB')
assert image.convert('RGB').tobytes() == original.tobytes()
image.save(target)
print(f'ICON_ALPHA_OK {len(visited)} exterior pixels; RGB unchanged; {target}')
