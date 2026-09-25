# faction_visual_style.py — 为离线美术管线提供统一阵营配色。
# 学习与使用：先读 load_style 和 linear_rgb；Blender 的线性颜色与运行时 sRGB 不可直接混用。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Shared sRGB art-direction configuration for the offline asset pipeline.

Godot consumes the same JSON in FactionVisualStyle.cs. Blender shader inputs are
scene-linear: copying the hex triplets directly would wash out the faction paint.
"""
import json
from pathlib import Path

STYLE_PATH = Path(__file__).resolve().parents[1] / 'Assets/Factions/visual-style-v2.json'


def linear_rgb(value):
    if len(value) != 6:
        raise ValueError('Expected a six-digit sRGB color')
    channels = [int(value[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in channels)


def load_style(faction):
    style = json.loads(STYLE_PATH.read_text())
    if style['version'] != 2 or style['colorSpace'] != 'sRGB':
        raise ValueError('Unsupported art-direction configuration')
    colors = {name: linear_rgb(value) for name, value in style['factions'][faction].items()}
    return colors, style['materials'], style['lighting']
