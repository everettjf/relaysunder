"""Cut the RelaySunder preview trailer from retained art and native game captures.

Run after the two capture commands in marketing/trailer/README.md. This writes
only dist/ and .build-cache/; it does not fetch footage or music.
"""

from pathlib import Path
import shutil
import subprocess
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / ".build-cache/python"))
try:
    from PIL import Image, ImageDraw, ImageFont
except ModuleNotFoundError as error:
    raise SystemExit("Pillow is required to render trailer title cards") from error


ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT / ".build-cache/relaysunder-trailer"
OUTPUT = ROOT / "dist/RelaySunder-0.21.0-trailer.mp4"
FONT = Path("/System/Library/Fonts/Supplemental/Arial Bold.ttf")
FPS = 30


def run(*args):
    subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", *map(str, args)], check=True)


def caption_overlay(number, captions):
    image = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, 1919, 178), fill=(0, 0, 0, 150))
    for text, y, size, x in captions:
        draw.text((x, y), text, font=ImageFont.truetype(str(FONT), size), fill="white",
                  stroke_width=2, stroke_fill="#101820")
    path = CACHE / f"caption-{number:02d}.png"
    image.save(path)
    return path


def segment(number, source, seconds, captions=(), *, moving=False, input_rate=None, offset=None):
    path = CACHE / f"part-{number:02d}.mp4"
    args = []
    if offset is not None:
        args += ["-ss", offset]
    if input_rate is not None:
        args += ["-framerate", input_rate]
    if not moving:
        args += ["-loop", "1", "-framerate", FPS]
    args += ["-i", source]
    filters = ["scale=1920:1080:force_original_aspect_ratio=increase", "crop=1920:1080"]
    if captions:
        args += ["-loop", "1", "-framerate", FPS, "-i", caption_overlay(number, captions)]
    filters += ["fps=30"]
    graph = f"[0:v]{','.join(filters)}[base]"
    graph += ";[base][1:v]overlay=0:0,format=yuv420p[v]" if captions else ";[base]format=yuv420p[v]"
    run(*args, "-an", "-filter_complex", graph, "-map", "[v]", "-frames:v", round(seconds * FPS),
        "-c:v", "libx264", "-preset", "medium", "-crf", "22", "-pix_fmt", "yuv420p", path)
    return path


def main():
    if shutil.which("ffmpeg") is None or shutil.which("ffprobe") is None:
        raise SystemExit("ffmpeg and ffprobe are required")
    if not FONT.exists():
        raise SystemExit(f"Missing title font: {FONT}")
    CACHE.mkdir(parents=True, exist_ok=True)
    nuke = CACHE / "nuke"
    superweapon = CACHE / "super"
    frames = sorted(nuke.glob("nuke-video-*.jpg"))
    if len(frames) < 100 or [int(p.stem[-4:]) for p in frames] != list(range(1, len(frames) + 1)):
        raise SystemExit("Run the native nuke capture with --trailer-frames first")
    for path in (superweapon / "superweapon-telegraph.png", superweapon / "superweapon-impact.png"):
        if not path.exists():
            raise SystemExit(f"Run the native superweapon audit first: {path}")

    brand = ROOT / "Assets/Menu/relaysunder-interplanetary-v1.png"
    parts = [
        segment(1, brand, 4, (("RelaySunder", 25, 80, 990), ("PLANETARY REAL-TIME STRATEGY", 128, 27, 998))),
        segment(2, ROOT / "docs/playtests/colorful-overhaul/dense-combat.mp4", 10,
                (("THREE FACTIONS. ONE FRONT.", 62, 54, 82),), moving=True, offset=5),
        segment(3, ROOT / "Assets/Previews/map-16-landmark.png", 3,
                (("56 BATTLEFIELDS", 62, 62, 82),)),
        segment(4, ROOT / "Assets/Previews/map-36-landmark.png", 3,
                (("BUILD. COMMAND. CONQUER.", 62, 58, 82),)),
        segment(5, superweapon / "superweapon-telegraph.png", 2.5,
                (("FOUR SUPERWEAPONS", 54, 60, 82), ("STORM / CHRONO / FIELD / WARHEAD", 123, 30, 86))),
        segment(6, superweapon / "superweapon-impact.png", 2.5,
                (("THE FRONT BREAKS OPEN", 62, 58, 82),)),
        segment(7, nuke / "nuke-video-%04d.jpg", 13,
                (("WARHEAD INBOUND", 62, 62, 82),), moving=True, input_rate=f"{len(frames)}/13"),
        segment(8, nuke / "nuke-7-aftermath.png", 3,
                (("THE AFTERMATH REMAINS", 62, 58, 82),)),
        segment(9, brand, 4,
                (("RelaySunder", 25, 80, 990), ("OPEN SOURCE PREVIEW  /  macOS + Windows", 128, 27, 990))),
    ]
    concat = CACHE / "parts.txt"
    concat.write_text("".join(f"file '{part}'\n" for part in parts))
    silent = CACHE / "trailer-silent.mp4"
    run("-f", "concat", "-safe", "0", "-i", concat, "-c", "copy", silent)
    OUTPUT.parent.mkdir(exist_ok=True)
    music = ROOT / "Assets/Audio/Music/02-grid-runner.ogg"
    run("-i", silent, "-i", music,
        "-filter_complex", "[1:a]atrim=0:45,asetpts=PTS-STARTPTS,volume=0.70,"
        "afade=t=in:st=0:d=1.5,afade=t=out:st=42:d=3[a]",
        "-map", "0:v", "-map", "[a]", "-c:v", "copy", "-c:a", "aac", "-b:a", "160k",
        "-t", "45", "-movflags", "+faststart", OUTPUT)
    duration = float(subprocess.check_output(["ffprobe", "-v", "error", "-show_entries", "format=duration",
                                              "-of", "default=noprint_wrappers=1:nokey=1", str(OUTPUT)], text=True))
    if abs(duration - 45) > 0.1:
        raise SystemExit(f"Unexpected trailer duration: {duration}")
    print(f"TRAILER_OK {OUTPUT} {duration:.2f}s")


if __name__ == "__main__":
    main()
