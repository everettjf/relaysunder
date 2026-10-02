# compose_soundtrack.py — 用 numpy 合成原创战斗原声（四首完整曲目），并借 Blender 内置的 FFmpeg 导出为 OGG Vorbis。
# 学习与使用：先读 Song、乐器函数与各曲目的 compose_*；在 Blender 后台执行，写入 Assets/Audio/Music/*.ogg；可加 `-- --preview` 只渲染每首前 30 秒到 .build-cache。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Original soundtrack, composed and synthesized from scratch.

Run: /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/compose_soundtrack.py
     (append `-- --preview` to render 30-second excerpts into .build-cache/soundtrack-preview/ instead)

Writes Assets/Audio/Music/01-iron-march.ogg, 02-grid-runner.ogg, 03-cold-front.ogg, 04-signal-lost.ogg.

Everything is generated here: drums from pitched sines and filtered noise, band-limited saw and square voices built
from harmonics, FM bells, a formant-filtered choir, FFT filters, a convolution reverb from a synthetic impulse, and a
soft limiter. No samples, loops or recordings, and no borrowed melodies: the progressions and motifs are written in
this file. Blender is only the host: it supplies numpy and, through its bundled audaspace, the OGG Vorbis encoder.
"""
import math
import sys
import wave
from pathlib import Path

import numpy as np

SR = 44100
root = Path(__file__).resolve().parents[1]
out_dir = root / 'Assets/Audio/Music'
preview = '--preview' in sys.argv
if preview:
    out_dir = root / '.build-cache/soundtrack-preview'
out_dir.mkdir(parents=True, exist_ok=True)
NATURAL = [0, 2, 3, 5, 7, 8, 10]
HARMONIC = [0, 2, 3, 5, 7, 8, 11]


def hz(note):
    return 440.0 * 2 ** ((note - 69) / 12)


def noise(n, seed):
    return np.random.default_rng(seed).uniform(-1, 1, n)


# ---------- filters and envelopes ----------

def _spectrum(x):
    return np.fft.rfft(x), np.fft.rfftfreq(len(x), 1 / SR)


def lowpass(x, fc, order=2):
    X, f = _spectrum(x)
    X *= 1 / np.sqrt(1 + (f / fc) ** (2 * order))
    return np.fft.irfft(X, len(x))


def highpass(x, fc, order=2):
    X, f = _spectrum(x)
    r = (f / fc) ** order
    X *= r / np.sqrt(1 + r * r)
    return np.fft.irfft(X, len(x))


def bandpass(x, lo, hi, order=2):
    return lowpass(highpass(x, lo, order), hi, order)


def formant(x, peaks):
    """Vowel colour: boost the spectrum around each (centre, width, gain)."""
    X, f = _spectrum(x)
    shape = 0.15 + sum(g * np.exp(-((f - c) / w) ** 2) for c, w, g in peaks)
    return np.fft.irfft(X * shape, len(x))


def envelope(total, hold, a=0.005, d=0.1, s=0.7, r=0.1):
    t = np.arange(total) / SR
    attack = np.minimum(1.0, t / max(a, 1e-5))
    decay = s + (1 - s) * np.exp(-np.maximum(t - a, 0) / max(d, 1e-5))
    off = hold / SR
    release = np.where(t > off, np.exp(-(t - off) / max(r, 1e-5)), 1.0)
    return attack * decay * release


# ---------- oscillators (band-limited by construction) ----------

def harmonic_wave(phase, f0, odd_only=False, max_harmonics=40, tilt=1.0):
    """Saw (all harmonics) or square (odd ones) summed below 19 kHz from a phase array."""
    out = np.zeros_like(phase)
    top = int(min(max_harmonics, 19000 // max(f0, 1)))
    for h in range(1, top + 1):
        if odd_only and h % 2 == 0:
            continue
        out += np.sin(h * phase) / h ** tilt
    return out


def phase_of(freq, n, vibrato=0.0, rate=5.5, delay=0.15):
    t = np.arange(n) / SR
    depth = vibrato * np.clip((t - delay) / 0.3, 0, 1)
    f = freq * (1 + depth * np.sin(2 * np.pi * rate * t))
    return 2 * np.pi * np.cumsum(f) / SR


_cache = {}


def cached(name, *key):
    def wrap(render):
        k = (name,) + key
        if k not in _cache:
            _cache[k] = render()
        return _cache[k]
    return wrap


# ---------- instruments: each returns mono (n,) or stereo (2, n) ----------

def kick(punch=1.0):
    def render():
        n = int(0.5 * SR); t = np.arange(n) / SR
        f = 46 + 150 * np.exp(-t * 32)
        body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 6.5)
        click = lowpass(noise(n, 11), 5000) * np.exp(-t * 300) * 0.35
        return np.tanh((body + click) * 1.8) * 0.95
    return cached('kick', punch)(render) * punch


def snare(tight=False):
    def render():
        n = int(0.4 * SR); t = np.arange(n) / SR
        tone = (np.sin(2 * np.pi * 185 * t) + 0.5 * np.sin(2 * np.pi * 330 * t)) * np.exp(-t * 22)
        rattle = bandpass(noise(n, 23), 1200, 9000) * np.exp(-t * (26 if tight else 15))
        return np.tanh((tone * 0.55 + rattle * 1.1) * 1.4) * 0.8
    return cached('snare', tight)(render)


def clap():
    def render():
        n = int(0.35 * SR); t = np.arange(n) / SR
        src = bandpass(noise(n, 31), 900, 4000)
        env = sum(np.exp(-np.maximum(t - o, 0) * 160) * (t >= o) for o in (0, 0.011, 0.022)) + 0.6 * np.exp(-np.maximum(t - 0.03, 0) * 14) * (t >= 0.03)
        return src * env * 0.8
    return cached('clap')(render)


def hat(open_=False):
    def render():
        n = int((0.5 if open_ else 0.08) * SR); t = np.arange(n) / SR
        return highpass(noise(n, 41 + open_), 7000, 3) * np.exp(-t * (9 if open_ else 70)) * 0.55
    return cached('hat', open_)(render)


def ride():
    def render():
        n = int(1.2 * SR); t = np.arange(n) / SR
        metal = sum(np.sin(2 * np.pi * f * t) for f in (3200, 4750, 5810, 7130)) * 0.12
        return (highpass(noise(n, 47), 5000) * 0.35 + metal) * np.exp(-t * 3.5) * 0.5
    return cached('ride')(render)


def crash():
    def render():
        n = int(2.8 * SR); t = np.arange(n) / SR
        return highpass(noise(n, 53), 3500, 2) * np.exp(-t * 1.6) * 0.5
    return cached('crash')(render)


def tom(note=45):
    def render():
        n = int(0.6 * SR); t = np.arange(n) / SR
        f = hz(note) * (1 + 0.6 * np.exp(-t * 25))
        return np.tanh(np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 7) * 1.5) * 0.8
    return cached('tom', note)(render)


def impact():
    """A cinematic hit: sub boom, metallic ring and a burst of air."""
    def render():
        n = int(3.0 * SR); t = np.arange(n) / SR
        f = 38 + 60 * np.exp(-t * 12)
        boom = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 2.2)
        ring = sum(np.sin(2 * np.pi * f * t) * np.exp(-t * k) for f, k in ((211, 3), (347, 4), (563, 5), (911, 6))) * 0.08
        air = lowpass(noise(n, 61), 1800) * np.exp(-t * 5) * 0.4
        return np.tanh((boom + ring + air) * 1.5) * 0.9
    return cached('impact')(render)


def bass(note, beats_len, spb, drive=2.2, cutoff=850):
    def render():
        hold = int(beats_len * spb * SR); n = hold + int(0.08 * SR)
        ph = phase_of(hz(note), n)
        tone = harmonic_wave(ph, hz(note), max_harmonics=30) * 0.5 + np.sin(ph) * 0.7
        tone = lowpass(tone, cutoff, 2)
        return np.tanh(tone * drive) * envelope(n, hold, 0.004, 0.2, 0.75, 0.05) * 0.55
    return cached('bass', note, round(beats_len, 3), round(spb, 4), drive, cutoff)(render)


def reese(note, beats_len, spb):
    def render():
        hold = int(beats_len * spb * SR); n = hold + int(0.15 * SR)
        a = harmonic_wave(phase_of(hz(note) * 2 ** (-14 / 1200), n), hz(note), max_harmonics=25)
        b = harmonic_wave(phase_of(hz(note) * 2 ** (14 / 1200), n), hz(note), max_harmonics=25)
        sub = np.sin(phase_of(hz(note), n)) * 0.8
        return np.tanh(lowpass((a + b) * 0.35, 650) * 2 + sub) * envelope(n, hold, 0.01, 0.3, 0.85, 0.1) * 0.5
    return cached('reese', note, round(beats_len, 3), round(spb, 4))(render)


def lead(note, beats_len, spb, bright=3600, square=False):
    def render():
        hold = int(beats_len * spb * SR); n = hold + int(0.25 * SR)
        voices = []
        for cents in (-9, 0, 9):
            f = hz(note) * 2 ** (cents / 1200)
            voices.append(harmonic_wave(phase_of(f, n, vibrato=0.004), f, odd_only=square, max_harmonics=30))
        tone = lowpass(sum(voices) / 3, bright, 2)
        return np.tanh(tone * 1.3) * envelope(n, hold, 0.012, 0.25, 0.8, 0.18) * 0.42
    return cached('lead', note, round(beats_len, 3), round(spb, 4), bright, square)(render)


def brass(note, beats_len, spb):
    def render():
        hold = int(beats_len * spb * SR); n = hold + int(0.2 * SR)
        f = hz(note)
        raw = (harmonic_wave(phase_of(f * 2 ** (-6 / 1200), n), f, max_harmonics=30) +
               harmonic_wave(phase_of(f * 2 ** (6 / 1200), n), f, max_harmonics=30)) / 2
        t = np.arange(n) / SR
        bloom = 0.25 + 0.75 * np.exp(-t * 7)
        tone = lowpass(raw, 600) * (1 - bloom) + lowpass(raw, 3200) * bloom
        return np.tanh(tone * 1.6) * envelope(n, hold, 0.02, 0.18, 0.65, 0.12) * 0.45
    return cached('brass', note, round(beats_len, 3), round(spb, 4))(render)


def pad(notes, beats_len, spb, cutoff=1400):
    def render():
        hold = int(beats_len * spb * SR); n = hold + int(1.4 * SR)
        left = np.zeros(n); right = np.zeros(n)
        for note in notes:
            f = hz(note)
            left += harmonic_wave(phase_of(f * 2 ** (-11 / 1200), n), f, max_harmonics=24, tilt=1.2)
            right += harmonic_wave(phase_of(f * 2 ** (9 / 1200), n), f, max_harmonics=24, tilt=1.2)
        env = envelope(n, hold, 0.9, 1.0, 1.0, 1.2) * 0.16 / max(1, len(notes)) ** 0.5
        return np.stack([lowpass(left, cutoff) * env, lowpass(right, cutoff * 1.1) * env])
    return cached('pad', tuple(notes), round(beats_len, 3), round(spb, 4), cutoff)(render)


def choir(notes, beats_len, spb):
    def render():
        hold = int(beats_len * spb * SR); n = hold + int(1.2 * SR)
        left = np.zeros(n); right = np.zeros(n)
        for k, note in enumerate(notes):
            f = hz(note)
            for side, cents in ((0, -7), (1, 6)):
                voice = harmonic_wave(phase_of(f * 2 ** (cents / 1200), n, vibrato=0.006, rate=4.6 + 0.3 * k, delay=0.3), f, max_harmonics=30)
                (left if side == 0 else right)[:] += voice
        ah = [(700, 140, 1.0), (1220, 180, 0.7), (2600, 300, 0.35)]
        env = envelope(n, hold, 0.7, 1.0, 1.0, 1.0) * 0.1 / max(1, len(notes)) ** 0.5
        return np.stack([formant(left, ah) * env, formant(right, ah) * env])
    return cached('choir', tuple(notes), round(beats_len, 3), round(spb, 4))(render)


def pluck(note, spb, square=True, decay=9):
    def render():
        n = int(0.6 * SR); t = np.arange(n) / SR
        f = hz(note)
        tone = lowpass(harmonic_wave(phase_of(f, n), f, odd_only=square, max_harmonics=16), 2600)
        return tone * np.exp(-t * decay) * np.minimum(1, t / 0.002) * 0.38
    return cached('pluck', note, square, decay)(render)


def bell(note):
    def render():
        n = int(3.2 * SR); t = np.arange(n) / SR
        f = hz(note)
        index = 2.6 * np.exp(-t * 3)
        tone = np.sin(2 * np.pi * f * t + index * np.sin(2 * np.pi * f * 3.5 * t))
        return tone * np.exp(-t * 1.9) * np.minimum(1, t / 0.003) * 0.32
    return cached('bell', note)(render)


def riser(beats_len, spb):
    """Filtered noise that brightens and swells into a drop."""
    n = int(beats_len * spb * SR); t = np.arange(n) / SR
    src = noise(n, 71)
    dark, bright = lowpass(src, 500), highpass(src, 2500)
    x = t / t[-1]
    return (dark * (1 - x) + bright * x) * x ** 2 * 0.35


# ---------- arrangement ----------

class Song:
    def __init__(self, title, bpm, bars):
        self.title = title; self.spb = 60.0 / bpm; self.bars = bars
        self.length = int((bars * 4 * self.spb + 3.5) * SR)
        self.buses = {name: np.zeros((2, self.length)) for name in ('drums', 'bass', 'music', 'send')}

    def time(self, bar, beat=0.0):
        return (bar * 4 + beat) * self.spb

    def add(self, bus, signal, bar, beat=0.0, pan=0.0, gain=1.0, send=0.0):
        start = int(self.time(bar, beat) * SR)
        if start >= self.length:
            return
        stereo = signal if signal.ndim == 2 else np.stack([signal * math.sqrt((1 - pan) / 2) * math.sqrt(2),
                                                           signal * math.sqrt((1 + pan) / 2) * math.sqrt(2)])
        end = min(self.length, start + stereo.shape[1])
        piece = stereo[:, :end - start] * gain
        self.buses[bus][:, start:end] += piece
        if send:
            self.buses['send'][:, start:end] += piece * send

    def duck(self, bus, beats, depth=0.6, release=0.22):
        """Pump a bus away from the kick, the way a sidechained compressor does."""
        env = np.ones(self.length)
        shape = 1 - depth * np.exp(-np.arange(int(release * 3 * SR)) / (release * SR))
        for bar, beat in beats:
            s = int(self.time(bar, beat) * SR)
            e = min(self.length, s + len(shape))
            if s < self.length:
                env[s:e] = np.minimum(env[s:e], shape[:e - s])
        self.buses[bus] *= env


def reverb_ir(seconds=2.4, seed=97):
    n = int(seconds * SR); t = np.arange(n) / SR
    channels = []
    for side in (0, 1):
        tail = lowpass(noise(n, seed + side), 6500) * np.exp(-t * 2.9)
        for delay, gain in ((0.011, 0.7), (0.019, 0.5), (0.027 + 0.004 * side, 0.45), (0.041, 0.35)):
            tail[int(delay * SR)] += gain * 8
        channels.append(tail / np.sqrt(np.sum(tail ** 2)))
    return channels


def convolve(x, ir):
    n = len(x) + len(ir) - 1
    size = 1 << (n - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size)[:len(x)]


def master(song):
    ir = reverb_ir()
    wet = np.stack([convolve(song.buses['send'][c], ir[c]) for c in (0, 1)]) * 0.9
    mix = song.buses['drums'] + song.buses['bass'] + song.buses['music'] + wet
    mix -= mix.mean(axis=1, keepdims=True)
    mix = np.stack([highpass(mix[c], 28, 2) for c in (0, 1)])
    # Level to a common loudness, then a soft limiter keeps peaks under -1 dBFS.
    rms = np.sqrt(np.mean(mix ** 2)) + 1e-9
    mix *= 0.17 / rms
    mix = np.tanh(mix * 1.15) / np.tanh(1.15)
    mix *= 0.89 / max(1e-9, np.max(np.abs(mix)))
    fade = int(2.5 * SR)
    mix[:, -fade:] *= np.linspace(1, 0, fade) ** 2
    mix[:, :int(0.01 * SR)] *= np.linspace(0, 1, int(0.01 * SR))
    if preview:
        mix = mix[:, :30 * SR]
        mix[:, -SR:] *= np.linspace(1, 0, SR)
    return mix


def degree(key, d, mode=NATURAL):
    o, i = divmod(d, len(mode))
    return key + 12 * o + mode[i]


def triad(root_note, quality):
    return [root_note, root_note + (3 if quality == 'm' else 4), root_note + 7]


def melody(song, phrase, bar, key, bus='music', voice='lead', octave=0, gain=1.0, pan=0.0, send=0.35, **kind):
    for beat, length, d, *mode in phrase:
        note = degree(key, d, HARMONIC if mode and mode[0] == 'h' else NATURAL) + 12 * octave
        b = bar + int(beat // 4); bt = beat % 4
        if voice == 'lead':
            sig = lead(note, length, song.spb, **kind)
        elif voice == 'brass':
            sig = brass(note, length, song.spb)
        elif voice == 'bell':
            sig = bell(note)
        else:
            sig = pluck(note, song.spb)
        song.add(bus, sig, b, bt, pan=pan, gain=gain, send=send)


# ---------- the tracks ----------

def compose_iron_march():
    """Industrial march in D minor: snare ruffs, galloping bass, brass stabs and a heroic lead."""
    s = Song('Iron March', 116, 72)
    key = 62  # D4
    a_prog = [(38, 'm'), (38, 'm'), (46, 'M'), (48, 'M')]   # Dm Dm Bb C
    b_prog = [(43, 'm'), (38, 'm'), (45, 'M'), (38, 'm')]   # Gm Dm A Dm
    lead_a = [(0, 1, 4), (1, .5, 4), (1.5, .5, 3), (2, 1, 2), (3, 1, 0),
              (4, 1.5, 1), (5.5, .5, 2), (6, 2, 0),
              (8, 1, 5), (9, .5, 5), (9.5, .5, 4), (10, 1, 3), (11, 1, 2),
              (12, 1, 6), (13, 1, 4), (14, 2, 7)]
    lead_b = [(0, 1.5, 10), (1.5, .5, 9), (2, 2, 7),
              (4, 1, 9), (5, 1, 7), (6, 1, 5), (7, 1, 4),
              (8, 2, 4, 'h'), (10, 1, 6, 'h'), (11, 1, 8, 'h'),
              (12, 4, 7)]
    sections = [('intro', 8), ('a', 16), ('b', 8), ('a', 16), ('break', 8), ('b', 8), ('a', 8)]
    bar = 0
    for name, length in sections:
        s.add('drums', crash(), bar, 0, gain=0.7, send=0.3)
        if name in ('a', 'b'):
            s.add('drums', impact(), bar, 0, gain=0.5, send=0.4)
        for i in range(length):
            b = bar + i
            prog = b_prog if name == 'b' else a_prog
            root_note, quality = prog[i % 4]
            chord = triad(root_note + 24, quality)
            if name == 'intro':
                s.add('music', pad(chord, 4, s.spb, 900), b, 0, send=0.6)
                for beat in (0, 1, 2, 3):
                    s.add('drums', snare(True), b, beat, gain=0.35 if beat % 2 == 0 else 0.25, pan=0.15, send=0.2)
                if i >= 4:
                    for beat in (0, 2):
                        s.add('drums', kick(), b, beat, gain=0.8)
                if i == length - 1:
                    for k in range(8):
                        s.add('drums', snare(True), b, 2 + k * 0.25, gain=0.25 + k * 0.06, send=0.2)
                continue
            if name == 'break':
                s.add('music', choir(chord, 4, s.spb), b, 0, send=0.8)
                s.add('drums', kick(0.8), b, 0)
                s.add('drums', tom(43), b, 2.5, gain=0.6, pan=-0.2, send=0.3)
                if i % 2 == 1:
                    s.add('music', bell(degree(key, [4, 2, 5, 1][i // 2 % 4]) + 12), b, 0, pan=0.3, send=0.6)
                continue
            # The march: kick on one and three and the and-of-four, snare backbeat with ruffs, ride on the eighths.
            for beat in (0, 2, 3.5):
                s.add('drums', kick(), b, beat)
            for beat in (1, 3):
                s.add('drums', snare(), b, beat, gain=0.9, pan=0.1, send=0.25)
            for k in range(3):
                s.add('drums', snare(True), b, 3.5 + k / 6, gain=0.3, pan=0.1)
            for beat in np.arange(0, 4, 0.5):
                s.add('drums', hat(), b, beat, gain=0.5 if beat % 1 else 0.3, pan=-0.3)
            if i % 8 == 7:
                for k, note in enumerate((50, 47, 45, 43)):
                    s.add('drums', tom(note), b, 2 + k * 0.5, gain=0.7, pan=-0.4 + k * 0.25, send=0.3)
            for step, offset in enumerate([0, 0, 12, 0, 0, 0, 10, 12]):
                s.add('bass', bass(root_note + offset, 0.42, s.spb), b, step * 0.5, gain=0.95)
            for beat, length_ in ((0, 0.5), (2.5, 0.3)):
                for note in chord:
                    s.add('music', brass(note, length_, s.spb), b, beat, pan=-0.25 + 0.25 * chord.index(note), gain=0.55, send=0.3)
            s.add('music', pad(chord, 4, s.spb, 1100), b, 0, gain=0.6, send=0.4)
        if name == 'a':
            for rep in range(length // 4):
                melody(s, lead_a, bar + rep * 4, key, gain=0.8, send=0.35)
        if name == 'b':
            for rep in range(length // 4):
                melody(s, lead_b, bar + rep * 4, key, voice='brass', gain=0.85, send=0.4)
                melody(s, lead_b, bar + rep * 4, key, octave=-1, gain=0.35, pan=-0.3)
        bar += length
    return s


def compose_grid_runner():
    """Driving industrial techno in E minor: four-on-the-floor, rolling bass, arpeggios and a pumped synth hook."""
    s = Song('Grid Runner', 138, 88)
    key = 64  # E4
    prog = [(40, 'm'), (36, 'M'), (45, 'm'), (47, 'm')]   # Em C Am Bm
    hook = [(0, .75, 4), (.75, .75, 3), (1.5, .5, 4), (2, .75, 7), (2.75, .75, 6), (3.5, .5, 4),
            (4, .75, 2), (4.75, .75, 0), (5.5, 1.5, 2), (7, 1, 4),
            (8, .75, 4), (8.75, .75, 3), (9.5, .5, 4), (10, .75, 2), (10.75, .75, 0), (11.5, .5, -1),
            (12, 2, 0), (14, 1, 1), (15, 1, 2)]
    sections = [('intro', 8), ('build', 8), ('drop', 16), ('break', 8), ('build', 8), ('drop', 16), ('drop2', 16), ('outro', 8)]
    bar = 0; kicks = []
    for name, length in sections:
        if name in ('drop', 'drop2'):
            s.add('drums', crash(), bar, 0, gain=0.8, send=0.3)
            s.add('drums', impact(), bar, 0, gain=0.45, send=0.3)
        if name == 'build':
            s.add('music', riser(length * 4, s.spb), bar, 0, gain=0.9, send=0.3)
        for i in range(length):
            b = bar + i
            root_note, quality = prog[i % 4]
            chord = triad(root_note + 24, quality)
            tones = chord + [n + 12 for n in chord]
            # Arpeggio: up and back through two octaves of chord tones in sixteenths.
            if name != 'break':
                pattern = [0, 1, 2, 3, 4, 5, 4, 3, 2, 1, 2, 3, 4, 3, 2, 1]
                for step, index in enumerate(pattern):
                    s.add('music', pluck(tones[index] + 12, s.spb), b, step * 0.25, pan=0.35 * math.sin(step), gain=0.5 if name != 'intro' else 0.35, send=0.25)
            if name in ('intro', 'outro') and i < 4:
                s.add('music', pad(chord, 4, s.spb, 900), b, 0, send=0.5)
            if name == 'break':
                s.add('music', pad(chord, 4, s.spb, 1600), b, 0, send=0.6)
                s.add('music', bell(chord[0] + 24), b, 0, pan=-0.3, send=0.6)
                s.add('music', bell(chord[2] + 24), b, 2, pan=0.3, send=0.6)
                continue
            for beat in range(4):
                if name != 'intro' or i >= 4:
                    s.add('drums', kick(), b, beat); kicks.append((b, beat))
                s.add('drums', hat(True), b, beat + 0.5, gain=0.35, pan=0.2)
                for sub in (0.25, 0.75):
                    s.add('drums', hat(), b, beat + sub, gain=0.25, pan=-0.25)
            if name == 'build':
                rate = 2 if i < 4 else 4 if i < 6 else 8
                for k in range(4 * rate):
                    s.add('drums', snare(True), b, k / rate, gain=0.15 + 0.5 * (i * 4 * rate + k) / (length * 4 * rate), pan=0.1)
                continue
            if name in ('drop', 'drop2', 'outro'):
                for beat in (1, 3):
                    s.add('drums', clap(), b, beat, gain=0.8, send=0.2)
                for beat in range(4):
                    for step, offset in enumerate((0, 12, 0, 7)):
                        if step == 0:
                            continue
                        s.add('bass', bass(root_note + offset, 0.2, s.spb, drive=3, cutoff=700), b, beat + step * 0.25, gain=0.9)
                s.add('music', pad(chord, 4, s.spb, 2200), b, 0, gain=0.7, send=0.4)
        if name in ('drop', 'drop2'):
            for rep in range(length // 4):
                melody(s, hook, bar + rep * 4, key, gain=0.75, send=0.35, bright=4200)
                if name == 'drop2':
                    melody(s, hook, bar + rep * 4, key, octave=1, voice='pluck', gain=0.5, pan=0.3)
        bar += length
    s.duck('music', kicks, 0.55); s.duck('bass', kicks, 0.7, 0.15)
    return s


def compose_cold_front():
    """Tense, slow A minor: pads and choir over a pulse, war drums, a bell motif and metal hits."""
    s = Song('Cold Front', 88, 56)
    key = 69  # A4
    prog = [(45, 'm'), (43, 'M'), (41, 'M'), (40, 'M')]   # Am G F E
    motif = [(0, 1.5, 0), (1.5, .5, 2), (2, 2, 4),
             (4, 1.5, 3), (5.5, .5, 2), (6, 2, 1),
             (8, 1.5, 5), (9.5, .5, 4), (10, 2, 2),
             (12, 2, 6, 'h'), (14, 2, 4)]
    sections = [('intro', 8), ('a', 16), ('b', 8), ('a2', 16), ('outro', 8)]
    bar = 0
    for name, length in sections:
        s.add('drums', impact(), bar, 0, gain=0.7, send=0.5)
        for i in range(length):
            b = bar + i
            root_note, quality = prog[i % 4]
            chord = triad(root_note + 12, quality)
            s.add('music', pad(chord, 4, s.spb, 1000 if name == 'intro' else 1500), b, 0, send=0.7)
            if name == 'intro':
                if i % 2 == 0:
                    s.add('drums', kick(0.7), b, 0, send=0.4)
                continue
            if name in ('b', 'a2'):
                s.add('music', choir([n + 12 for n in chord], 4, s.spb), b, 0, send=0.8, gain=0.9)
            # Heartbeat kick, war toms, and a soft eighth-note pulse in the bass.
            s.add('drums', kick(0.85), b, 0); s.add('drums', kick(0.6), b, 0.5)
            s.add('drums', tom(41), b, 2, gain=0.7, pan=-0.3, send=0.5)
            s.add('drums', tom(38), b, 2.75, gain=0.6, pan=0.3, send=0.5)
            if name != 'b':
                s.add('drums', snare(), b, 3, gain=0.4, send=0.6)
            for step in range(8):
                s.add('bass', bass(root_note - 12 + (12 if step % 4 == 2 else 0), 0.35, s.spb, drive=1.6, cutoff=420), b, step * 0.5, gain=0.7)
            if name == 'a2':
                for step in range(8):
                    s.add('music', pluck(chord[step % 3] + 12, s.spb, square=False, decay=6), b, step * 0.5, pan=-0.4 + 0.1 * step, gain=0.45, send=0.4)
            if i % 4 == 0:
                s.add('drums', ride(), b, 0, gain=0.4, send=0.5)
        if name in ('a', 'a2'):
            for rep in range(length // 4):
                melody(s, motif, bar + rep * 4, key, voice='bell', gain=0.9, send=0.6, pan=0.15)
                if name == 'a2':
                    melody(s, motif, bar + rep * 4, key, octave=-1, gain=0.45, send=0.5, bright=2400)
        bar += length
    return s


def compose_signal_lost():
    """Breakbeat in C minor: syncopated drums, reese bass, a square-wave lead and a bell answer."""
    s = Song('Signal Lost', 124, 76)
    key = 60  # C4
    prog = [(36, 'm'), (41, 'm'), (44, 'M'), (43, 'M')]   # Cm Fm Ab G
    lead_a = [(0, 1, 0), (1, .5, 2), (1.5, .5, 3), (2, 1.5, 4), (3.5, .5, 3),
              (4, 1, 5), (5, 1, 3), (6, 2, 0),
              (8, 1, 2), (9, .5, 4), (9.5, .5, 5), (10, 1.5, 7), (11.5, .5, 6),
              (12, 1, 6, 'h'), (13, 1, 4), (14, 1, 1), (15, 1, 6, 'h')]
    bells_b = [(0, 2, 7), (2, 2, 4), (4, 2, 5), (6, 2, 3), (8, 2, 4), (10, 2, 2), (12, 4, 1)]
    sections = [('intro', 8), ('a', 16), ('b', 16), ('break', 8), ('a', 16), ('outro', 12)]
    bar = 0
    for name, length in sections:
        if name in ('a', 'b'):
            s.add('drums', crash(), bar, 0, gain=0.7, send=0.3)
        for i in range(length):
            b = bar + i
            root_note, quality = prog[i % 4]
            chord = triad(root_note + 24, quality)
            if name == 'break':
                s.add('music', pad(chord, 4, s.spb, 1800), b, 0, send=0.7)
                s.add('bass', reese(root_note, 3.8, s.spb), b, 0, gain=0.7)
                if i % 2 == 0:
                    s.add('drums', impact(), b, 0, gain=0.35, send=0.5)
                continue
            # Break: kick on 1, the and-of-two and the and-of-three; snare on 2 and 4; ghost notes; ride eighths.
            if name != 'intro' or i >= 4:
                for beat in (0, 1.5, 2.5):
                    s.add('drums', kick(), b, beat)
                for beat in (1, 3):
                    s.add('drums', snare(), b, beat, gain=0.85, send=0.2)
                for beat in (1.75, 3.75):
                    s.add('drums', snare(True), b, beat, gain=0.22)
            for beat in np.arange(0, 4, 0.5):
                s.add('drums', ride() if name in ('b',) else hat(), b, beat, gain=0.3, pan=0.3)
            s.add('bass', reese(root_note, 1.9, s.spb), b, 0, gain=0.75)
            s.add('bass', reese(root_note + (7 if i % 2 else 0), 1.9, s.spb), b, 2, gain=0.75)
            if name in ('a', 'b', 'outro'):
                s.add('music', pad(chord, 4, s.spb, 1300), b, 0, gain=0.6, send=0.5)
            if name == 'b':
                for step in range(8):
                    s.add('music', pluck(chord[(step * 2) % 3] + 12, s.spb), b, step * 0.5, pan=-0.3 + 0.08 * step, gain=0.4, send=0.3)
        if name == 'a':
            for rep in range(length // 4):
                melody(s, lead_a, bar + rep * 4, key, gain=0.75, send=0.35, square=True, bright=3000)
        if name == 'b':
            for rep in range(length // 4):
                melody(s, bells_b, bar + rep * 4, key + 12, voice='bell', gain=0.8, send=0.6)
                melody(s, lead_a, bar + rep * 4, key, octave=-1, gain=0.35, send=0.3, bright=1800)
        bar += length
    return s


def write_wav(path, mix):
    pcm = (np.clip(mix.T, -1, 1) * 32767).astype('<i2')
    with wave.open(str(path), 'wb') as file:
        file.setnchannels(2); file.setsampwidth(2); file.setframerate(SR)
        file.writeframes(pcm.tobytes())


def encode_ogg(wav, ogg):
    """Blender bundles audaspace with FFmpeg's Vorbis encoder, so no system encoder is needed. (The sound.mixdown
    operator is not used: in background mode it stops after its first 1024-sample block.)"""
    import aud
    aud.Sound(str(wav)).write(str(ogg), rate=SR, channels=aud.CHANNELS_STEREO, format=aud.FORMAT_S16,
                              container=aud.CONTAINER_OGG, codec=aud.CODEC_VORBIS, bitrate=128000, buffersize=4096)


tracks = [('01-iron-march', compose_iron_march), ('02-grid-runner', compose_grid_runner),
          ('03-cold-front', compose_cold_front), ('04-signal-lost', compose_signal_lost)]
selected = [arg for arg in sys.argv[sys.argv.index('--') + 1:] if not arg.startswith('--')] if '--' in sys.argv else []
for stem, compose in tracks:
    if selected and stem not in selected:
        continue
    _cache.clear()
    song = compose()
    mix = master(song)
    wav = out_dir / f'{stem}.wav'
    write_wav(wav, mix)
    seconds = mix.shape[1] / SR
    peak = 20 * math.log10(max(1e-9, np.max(np.abs(mix))))
    rms = 20 * math.log10(max(1e-9, np.sqrt(np.mean(mix ** 2))))
    if not preview:
        encode_ogg(wav, out_dir / f'{stem}.ogg')
        wav.unlink()
    print(f'TRACK_OK {stem} "{song.title}" {seconds:.1f}s peak {peak:.1f} dBFS rms {rms:.1f} dBFS')
print('SOUNDTRACK_OK')
