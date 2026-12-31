"""Cut the RelaySunder preview trailer from retained art and native game captures.

Run after the two capture commands in marketing/trailer/README.md. This writes
only dist/ and .build-cache/; the soundtrack edit uses project-owned music.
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
OUTPUT = ROOT / "dist/RelaySunder-0.21.0-trailer-v2.mp4"
FONT = Path("/System/Library/Fonts/Supplemental/Arial Bold.ttf")
FPS = 30


def run(*args):
    subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", *map(str, args)], check=True)


def caption_overlay(number, captions):
    image = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, 1919, 178), fill=(8, 17, 24, 175))
    draw.rectangle((0, 0, 16, 178), fill=(232, 172, 74, 255))
    for text, y, size, x in captions:
        draw.text((x, y), text, font=ImageFont.truetype(str(FONT), size), fill="white",
                  stroke_width=2, stroke_fill="#101820")
    path = CACHE / f"caption-v2-{number:02d}.png"
    image.save(path)
    return path


def segment(number, source, seconds, captions=(), *, motion="still", input_rate=None, offset=None):
    path = CACHE / f"cut-v2-{number:02d}.mp4"
    args = []
    if offset is not None:
        args += ["-ss", offset]
    if input_rate is not None:
        args += ["-framerate", input_rate]
    if motion == "still":
        args += ["-loop", "1", "-framerate", FPS]
    args += ["-i", source]
    if motion == "still":
        filters = ["scale=2200:1238:force_original_aspect_ratio=increase", "crop=2200:1238",
                   "zoompan=z='min(zoom+0.0018,1.16)':d=1:x='iw/2-(iw/zoom/2)':"
                   "y='ih/2-(ih/zoom/2)':s=1920x1080:fps=30"]
    elif motion == "power":
        filters = ["crop=1200:675:200:250", "scale=1920:1080", "eq=contrast=1.12:saturation=1.16"]
    elif motion == "warhead":
        filters = ["crop=1600:900:0:90", "scale=1920:1080", "eq=contrast=1.08:saturation=1.12"]
    else:
        filters = ["crop=1680:945:120:68", "scale=1920:1080", "eq=contrast=1.08:saturation=1.12"]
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
    power_frames = sorted(superweapon.glob("superweapon-video-*.jpg"))
    if len(frames) < 200 or [int(p.stem[-4:]) for p in frames] != list(range(1, len(frames) + 1)):
        raise SystemExit("Run the native nuke capture with --trailer-frames first")
    if len(power_frames) < 100 or [int(p.stem[-4:]) for p in power_frames] != list(range(1, len(power_frames) + 1)):
        raise SystemExit("Run the native superweapon capture with --trailer-frames first")

    brand = ROOT / "Assets/Menu/relaysunder-interplanetary-v1.png"
    combat = ROOT / "docs/playtests/colorful-overhaul/dense-combat.mp4"
    nuke_rate = str(len(frames) / 12)
    power_rate = str(len(power_frames) / 6)
    parts = [
        segment(1, brand, 2, (("RelaySunder", 25, 80, 990), ("THE FRONT IS BREAKING", 128, 27, 998))),
        segment(2, combat, 7, (("THREE FACTIONS. ONE FRONT.", 62, 54, 82),), motion="combat", offset=9),
        segment(3, ROOT / "Assets/Previews/map-16-landmark.png", 1, (("56 BATTLEFIELDS", 62, 62, 82),)),
        segment(4, ROOT / "Assets/Previews/map-36-landmark.png", 1, (("NO TWO FRONTS ALIKE", 62, 58, 82),)),
        segment(5, combat, 6, (("BUILD. COMMAND. CONQUER.", 62, 58, 82),), motion="combat", offset=16),
        segment(6, superweapon / "superweapon-video-%04d.jpg", 3,
                (("STORM / CHRONO", 62, 60, 82), ("FOUR SUPERWEAPONS", 128, 27, 86)),
                motion="power", input_rate=power_rate),
        segment(7, superweapon / "superweapon-video-%04d.jpg", 3,
                (("FIELD / WARHEAD", 62, 60, 82), ("THE SKY IS NOT SAFE", 128, 27, 86)),
                motion="power", input_rate=power_rate, offset=3),
        segment(8, nuke / "nuke-video-%04d.jpg", 4,
                (("TARGET LOCKED", 62, 62, 82),), motion="warhead", input_rate=nuke_rate),
        segment(9, nuke / "nuke-video-%04d.jpg", 4,
                (("INTERCEPT WINDOW", 62, 62, 82),), motion="warhead", input_rate=nuke_rate, offset=4),
        segment(10, nuke / "nuke-video-%04d.jpg", 4,
                (("IMPACT", 62, 62, 82),), motion="warhead", input_rate=nuke_rate, offset=8),
        segment(11, combat, 4, (("THE BATTLE CONTINUES", 62, 58, 82),), motion="combat", offset=20),
        segment(12, nuke / "nuke-7-aftermath.png", 3, (("THE AFTERMATH REMAINS", 62, 58, 82),)),
        segment(13, brand, 3,
                (("RelaySunder", 25, 80, 990), ("OPEN SOURCE PREVIEW  /  macOS + Windows", 128, 27, 990))),
    ]
    concat = CACHE / "parts-v2.txt"
    concat.write_text("".join(f"file '{part}'\n" for part in parts))
    silent = CACHE / "trailer-v2-silent.mp4"
    run("-f", "concat", "-safe", "0", "-i", concat, "-c", "copy", silent)
    OUTPUT.parent.mkdir(exist_ok=True)
    music = ROOT / "Assets/Audio/Music"
    combat = ROOT / "docs/playtests/colorful-overhaul/dense-combat.mp4"
    filters = [
        "[2:a]atrim=30:32,asetpts=PTS-STARTPTS,volume=.5,afade=t=in:st=0:d=0.25[a0]",
        "[1:a]atrim=8:23,asetpts=PTS-STARTPTS,volume=.57,afade=t=in:st=0:d=0.25,"
        "afade=t=out:st=14:d=1,adelay=2000|2000[a1]",
        "[2:a]atrim=43:49,asetpts=PTS-STARTPTS,volume=.62,afade=t=in:st=0:d=0.25,"
        "afade=t=out:st=5:d=1,adelay=17000|17000[a2]",
        "[3:a]atrim=40:62,asetpts=PTS-STARTPTS,volume=.68,afade=t=in:st=0:d=0.3,"
        "afade=t=out:st=20:d=2,adelay=23000|23000[a3]",
        "[4:a]atrim=9:16,asetpts=PTS-STARTPTS,highpass=f=450,volume=.2,adelay=2000|2000[b0]",
        "[4:a]atrim=16:22,asetpts=PTS-STARTPTS,highpass=f=450,volume=.2,adelay=11000|11000[b1]",
        "[4:a]atrim=20:24,asetpts=PTS-STARTPTS,highpass=f=450,volume=.2,adelay=35000|35000[b2]",
        "[5:a][6:a]amix=inputs=2:normalize=0,afade=t=out:st=0.05:d=0.85,volume=.7,"
        "asplit=4[h0][h1][h2][h3]",
        "[h0]adelay=20000|20000[c0]",
        "[h1]adelay=23000|23000[c1]",
        "[h2]volume=1.3,adelay=31200|31200[c2]",
        "[h3]adelay=42000|42000[c3]",
        "[a0][a1][a2][a3][b0][b1][b2][c0][c1][c2][c3]"
        "amix=inputs=11:normalize=0,alimiter=limit=.92:attack=5:release=100,"
        "afade=t=out:st=44:d=1[a]",
    ]
    run("-i", silent, "-i", music / "02-grid-runner.ogg", "-i", music / "03-cold-front.ogg",
        "-i", music / "01-iron-march.ogg", "-i", combat,
        "-f", "lavfi", "-i", "anoisesrc=color=brown:amplitude=0.4:duration=0.9:sample_rate=48000",
        "-f", "lavfi", "-i", "sine=frequency=55:duration=0.9:sample_rate=48000",
        "-filter_complex", ";".join(filters),
        "-map", "0:v", "-map", "[a]", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k",
        "-t", "45", "-movflags", "+faststart", OUTPUT)
    duration = float(subprocess.check_output(["ffprobe", "-v", "error", "-show_entries", "format=duration",
                                              "-of", "default=noprint_wrappers=1:nokey=1", str(OUTPUT)], text=True))
    if abs(duration - 45) > 0.1:
        raise SystemExit(f"Unexpected trailer duration: {duration}")
    print(f"TRAILER_OK {OUTPUT} {duration:.2f}s")


if __name__ == "__main__":
    main()
