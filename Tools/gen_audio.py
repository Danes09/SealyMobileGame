"""Synthesises the Sealy Bounce music and sound effects. Run:  python Tools/gen_audio.py
Needs numpy, and ffmpeg on PATH for the music (OGG). Output: Assets/Audio/SFX and Assets/Audio/Music.
Everything here is generated from maths, so the files are free to ship.
"""
import os
import shutil
import subprocess
import wave

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SFX = os.path.join(ROOT, "Assets", "Audio", "SFX")
MUSIC = os.path.join(ROOT, "Assets", "Audio", "Music")
SR = 44100
rng = np.random.default_rng(7)


# ------------------------------------------------------------ helpers
def t(dur):
    return np.arange(int(SR * dur)) / SR


def midi(n):
    return 440.0 * 2 ** ((n - 69) / 12)


def env(dur, attack=0.005, decay=None, power=1.0):
    """Fast attack, exponential decay."""
    x = t(dur)
    decay = decay or dur / 4
    e = np.exp(-x / decay) ** power
    e *= np.clip(x / attack, 0, 1)
    e *= np.clip((dur - x) / 0.01, 0, 1)
    return e


def sweep(f0, f1, dur, curve=1.0):
    """Sine whose pitch glides from f0 to f1."""
    x = t(dur)
    f = f0 + (f1 - f0) * (x / dur) ** curve
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def noise(dur):
    return rng.uniform(-1, 1, int(SR * dur))


def lowpass(x, cutoff):
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc = (1 - a) * x[i] + a * acc
        y[i] = acc
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def at(sound, start, total=None):
    pad = np.zeros(int(SR * start))
    out = np.concatenate([pad, sound])
    if total:
        n = int(SR * total)
        out = np.concatenate([out, np.zeros(max(0, n - len(out)))])[:n]
    return out


def norm(x, peak=0.9):
    m = np.max(np.abs(x))
    return x if m == 0 else x * (peak / m)


def save_wav(path, x, peak=0.9):
    x = norm(x, peak)
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as f:
        f.setnchannels(1 if data.ndim == 1 else data.shape[1])
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(data.tobytes())


def sfx(name, x, peak=0.9):
    save_wav(os.path.join(SFX, name + ".wav"), x, peak)


# ------------------------------------------------------------ instruments
def marimba(note, dur=0.6, bright=1.0):
    f = midi(note)
    x = t(dur)
    s = np.sin(2 * np.pi * f * x) * np.exp(-x / (dur * 0.30))
    s += 0.35 * bright * np.sin(2 * np.pi * f * 4 * x) * np.exp(-x / (dur * 0.07))
    s += 0.15 * bright * np.sin(2 * np.pi * f * 10 * x) * np.exp(-x / (dur * 0.03))
    return s * np.clip(x / 0.003, 0, 1) * np.clip((dur - x) / 0.02, 0, 1)


def bell(note, dur=1.2):
    f = midi(note)
    x = t(dur)
    s = sum(a * np.sin(2 * np.pi * f * r * x) * np.exp(-x / (dur * d))
            for r, a, d in ((1, 1.0, 0.35), (2.0, 0.5, 0.22), (3.0, 0.25, 0.14), (4.2, 0.18, 0.08)))
    return s * np.clip(x / 0.004, 0, 1) * np.clip((dur - x) / 0.03, 0, 1)


def pad(notes, dur):
    x = t(dur)
    s = np.zeros_like(x)
    for n in notes:
        f = midi(n)
        for det in (-0.6, 0.0, 0.6):
            s += np.sin(2 * np.pi * (f + det) * x) + 0.3 * np.sin(2 * np.pi * (f + det) * 2 * x)
    e = np.clip(x / 0.6, 0, 1) * np.clip((dur - x) / 0.8, 0, 1)
    return s * e / (len(notes) * 3)


def bass(note, dur=0.45):
    f = midi(note)
    x = t(dur)
    s = np.sin(2 * np.pi * f * x) + 0.4 * np.sin(2 * np.pi * f * 2 * x) + 0.15 * np.sin(2 * np.pi * f * 3 * x)
    return s * np.exp(-x / (dur * 0.5)) * np.clip(x / 0.006, 0, 1) * np.clip((dur - x) / 0.02, 0, 1)


def kick():
    return sweep(130, 42, 0.22, 0.5) * env(0.22, 0.002, 0.07)


def hat(length=0.05):
    return highpass(noise(length), 7000) * env(length, 0.001, length / 3)


def snare():
    return mix(0.7 * highpass(noise(0.16), 1800) * env(0.16, 0.001, 0.045),
               0.5 * sweep(240, 170, 0.12) * env(0.12, 0.001, 0.04))


def shaker():
    return highpass(noise(0.07), 5000) * env(0.07, 0.012, 0.025) * 0.6


# ------------------------------------------------------------ sound effects
def make_sfx():
    # UI
    sfx("ui_click", mix(sweep(900, 1300, 0.07) * env(0.07, 0.002, 0.02), 0.3 * hat(0.03)), 0.7)
    sfx("ui_back", sweep(900, 520, 0.09) * env(0.09, 0.002, 0.03), 0.7)
    sfx("ui_locked", mix(sweep(220, 180, 0.10) * env(0.10, 0.002, 0.05), at(sweep(190, 150, 0.14) * env(0.14, 0.002, 0.06), 0.11)), 0.7)
    sfx("ui_open", sweep(420, 980, 0.16, 0.6) * env(0.16, 0.004, 0.07), 0.6)
    sfx("buy", mix(bell(88, 0.5), at(bell(93, 0.9), 0.09), at(0.3 * hat(0.05), 0.0)), 0.8)
    sfx("coin_tick", bell(96, 0.12) * env(0.12, 0.001, 0.04), 0.5)
    sfx("coin", mix(bell(91, 0.35), at(bell(98, 0.6), 0.07)), 0.8)
    sfx("unlock", mix(marimba(79, 0.3), at(marimba(84, 0.3), 0.08), at(bell(91, 0.9), 0.16)), 0.8)

    # Ball and Sealy
    boing = np.sin(2 * np.pi * np.cumsum(260 + 90 * np.sin(2 * np.pi * 22 * t(0.28)) * np.exp(-t(0.28) / 0.08) + 180 * np.exp(-t(0.28) / 0.05)) / SR)
    sfx("ball_hit", mix(boing * env(0.28, 0.002, 0.09), 0.5 * sweep(160, 70, 0.08) * env(0.08, 0.001, 0.03)), 0.9)
    sfx("ball_bounce", mix(sweep(520, 260, 0.08, 0.5) * env(0.08, 0.001, 0.03), 0.25 * lowpass(noise(0.04), 2500) * env(0.04, 0.001, 0.015)), 0.6)
    sfx("jump", mix(sweep(260, 780, 0.22, 0.7) * env(0.22, 0.01, 0.12), 0.35 * highpass(noise(0.22), 2500) * env(0.22, 0.03, 0.09)), 0.6)
    sfx("hurt", mix(sweep(300, 110, 0.26, 0.6) * env(0.26, 0.002, 0.10), 0.5 * lowpass(noise(0.12), 900) * env(0.12, 0.001, 0.04),
                    0.4 * np.sign(sweep(150, 70, 0.2)) * env(0.2, 0.002, 0.06)), 0.9)
    sfx("stun", sum(at(sweep(700 - 120 * i, 500 - 120 * i, 0.09) * env(0.09, 0.003, 0.04), 0.08 * i, 0.5) for i in range(4)), 0.5)

    # World
    crack = highpass(noise(0.22), 600) * env(0.22, 0.001, 0.045)
    sfx("crate_break", mix(crack, 0.8 * sweep(180, 60, 0.14) * env(0.14, 0.001, 0.05),
                           at(0.5 * lowpass(noise(0.12), 3000) * env(0.12, 0.002, 0.04), 0.05)), 0.9)
    sfx("enemy_hit", mix(sweep(420, 200, 0.10, 0.5) * env(0.10, 0.001, 0.035), 0.6 * lowpass(noise(0.06), 3500) * env(0.06, 0.001, 0.02),
                         0.35 * bell(84, 0.25)), 0.85)
    sfx("enemy_die", mix(sweep(900, 180, 0.34, 0.5) * env(0.34, 0.003, 0.14), at(0.7 * lowpass(noise(0.14), 2200) * env(0.14, 0.001, 0.05), 0.22),
                         at(sweep(140, 50, 0.16) * env(0.16, 0.001, 0.06), 0.22)), 0.9)
    boom = lowpass(noise(0.7), 700) * env(0.7, 0.002, 0.20)
    sfx("bomb", mix(boom, 0.9 * sweep(110, 35, 0.5, 0.5) * env(0.5, 0.001, 0.16), 0.4 * highpass(noise(0.1), 2000) * env(0.1, 0.001, 0.03)), 0.95)
    sfx("pickup", mix(marimba(76, 0.25), at(marimba(81, 0.25), 0.07), at(marimba(88, 0.4), 0.14)), 0.75)
    sfx("heal", mix(bell(72, 0.5), at(bell(76, 0.5), 0.08), at(bell(79, 0.5), 0.16), at(bell(84, 0.9), 0.24)), 0.75)
    sfx("button_hit", mix(sweep(300, 900, 0.3, 0.6) * env(0.3, 0.005, 0.14), at(bell(86, 0.8), 0.18)), 0.8)
    bub = sum(at(sweep(300 + 140 * i, 700 + 180 * i, 0.07, 2.0) * env(0.07, 0.004, 0.03), 0.06 * i + 0.01 * (i % 2), 0.6) for i in range(5))
    sfx("bubbles", bub, 0.45)

    # Results
    win = sum(at(mix(marimba(n, 0.5, 1.2), 0.5 * bell(n + 12, 0.7)), 0.11 * i, 2.2) for i, n in enumerate((72, 76, 79, 84, 79, 84, 88)))
    win = mix(win, at(pad((72, 76, 79, 84), 1.3) * 1.5, 0.75, 2.2))
    sfx("win", win, 0.9)
    lose = sum(at(marimba(n, 0.7, 0.6), 0.22 * i, 2.0) for i, n in enumerate((67, 63, 60, 55)))
    lose = mix(lose, at(sweep(196, 98, 0.9, 0.8) * env(0.9, 0.02, 0.4) * 0.5, 0.66, 2.0))
    sfx("lose", lose, 0.85)


# ------------------------------------------------------------ music
def render(bpm, bars, tracks, tail=2.0):
    """tracks: list of (events, gain); events are (beat, sound). Returns a seamless stereo loop."""
    beat = 60.0 / bpm
    length = int(round(bars * 4 * beat * SR))
    buf = np.zeros((length + int(tail * SR), 2))
    for events, gain, pan in tracks:
        l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
        for b, s in events:
            i = int(round(b * beat * SR))
            n = min(len(s), len(buf) - i)
            if n <= 0:
                continue
            buf[i:i + n, 0] += s[:n] * gain * l
            buf[i:i + n, 1] += s[:n] * gain * r
    # fold the tail back onto the start so the loop has no click or gap
    out = buf[:length].copy()
    out[:len(buf) - length] += buf[length:]
    return out


def echo(x, bpm, beats=0.75, fb=0.32, taps=4):
    d = int(60.0 / bpm * beats * SR)
    out = x.copy()
    for k in range(1, taps + 1):
        g = fb ** k
        shifted = np.roll(x, d * k, axis=0)
        if k % 2:
            shifted = shifted[:, ::-1]
        out += shifted * g
    return out


def save_music(name, stereo, peak=0.8):
    os.makedirs(MUSIC, exist_ok=True)
    wav = os.path.join(MUSIC, name + ".wav")
    save_wav(wav, stereo, peak)
    ogg = os.path.join(MUSIC, name + ".ogg")
    if shutil.which("ffmpeg"):
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "5", ogg], check=True)
        os.remove(wav)
        return ogg
    return wav


def level_theme():
    bpm, bars = 112, 16
    chords = [(48, (60, 64, 67)), (45, (57, 60, 64)), (41, (57, 60, 65)), (43, (59, 62, 67))] * 4
    # one bar of melody per entry: (beat inside bar, note, length in beats)
    a = [[(0, 76, .5), (.5, 79, .5), (1, 84, 1), (2.5, 79, .5), (3, 76, 1)],
         [(0, 72, .5), (.5, 76, .5), (1, 81, 1), (2.5, 76, .5), (3, 72, 1)],
         [(0, 77, .5), (.5, 81, .5), (1, 84, .5), (1.5, 81, .5), (2, 77, 1), (3, 72, 1)],
         [(0, 74, 1), (1, 79, .5), (1.5, 83, .5), (2, 86, 1), (3.5, 83, .5)]]
    b = [[(0, 88, .5), (.5, 84, .5), (1, 79, 1), (2, 84, .5), (2.5, 88, .5), (3, 91, 1)],
         [(0, 88, 1), (1, 84, .5), (1.5, 81, .5), (2, 76, 1), (3, 81, 1)],
         [(0, 84, .5), (.5, 81, .5), (1, 77, .5), (1.5, 81, .5), (2, 84, 1), (3, 89, 1)],
         [(0, 86, .5), (.5, 83, .5), (1, 79, 1), (2, 74, .5), (2.5, 79, .5), (3, 83, 1)]]
    melody = a + a + b + a
    lead, arp, low, pads, drums, hats = [], [], [], [], [], []
    for bar in range(bars):
        root, tri = chords[bar]
        base = bar * 4
        for beat, n, ln in melody[bar]:
            lead.append((base + beat, marimba(n, 0.25 + 0.35 * ln, 1.1)))
        for i in range(8):                                   # off-beat plucks
            arp.append((base + i * 0.5 + 0.25, marimba(tri[i % 3] + (12 if i % 4 == 3 else 0), 0.22, 0.5) * 0.7))
        for beat in (0, 1.5, 2, 3.5):
            low.append((base + beat, bass(root - 12 if beat in (0, 2) else root, 0.42)))
        if bar % 2 == 0:
            pads.append((base, pad(tri, 60.0 / bpm * 8 + 0.6)))
        elif bar >= 8:
            pads.append((base, pad(chords[bar][1], 60.0 / bpm * 4 + 0.6)))
        for beat in (0, 2):
            drums.append((base + beat, kick()))
        drums.append((base + 2.5, kick() * 0.6))
        for beat in (1, 3):
            drums.append((base + beat, snare()))
        for i in range(8):
            hats.append((base + i * 0.5, hat(0.045) * (1.0 if i % 2 == 0 else 0.55)))
            if i % 2:
                hats.append((base + i * 0.5 + 0.25, shaker() * 0.5))
    wet = render(bpm, bars, [(lead, 0.55, 0.15), (arp, 0.22, -0.45)])
    wet = echo(wet, bpm, 0.75, 0.30, 3)
    dry = render(bpm, bars, [(low, 0.55, 0.0), (pads, 0.30, 0.0), (drums, 0.62, 0.0), (hats, 0.16, 0.3)])
    return save_music("level_theme", wet + dry, 0.8)


def menu_theme():
    bpm, bars = 84, 16
    chords = [(53, (65, 69, 72, 76)), (52, (64, 67, 71, 74)), (50, (62, 65, 69, 72)), (48, (60, 64, 67, 71))] * 4
    tune = [[(0, 84, 2), (2, 81, 1), (3, 84, 1)], [(0, 83, 2), (2, 79, 2)],
            [(0, 81, 1), (1, 84, 1), (2, 86, 2)], [(0, 83, 3), (3, 79, 1)],
            [(0, 88, 2), (2, 84, 1), (3, 81, 1)], [(0, 86, 2), (2, 83, 2)],
            [(0, 84, 1), (1, 81, 1), (2, 77, 2)], [(0, 79, 4)]]
    lead, arp, low, pads, perc = [], [], [], [], []
    for bar in range(bars):
        root, tones = chords[bar]
        base = bar * 4
        pads.append((base, pad(tones, 60.0 / bpm * 4 + 1.0)))
        low.append((base, bass(root - 12, 1.6)))
        low.append((base + 2.5, bass(root - 12, 0.8) * 0.6))
        for i in range(8):                                   # music-box arpeggio
            n = tones[(0, 2, 1, 3, 2, 1, 3, 2)[i]] + 12
            arp.append((base + i * 0.5, bell(n, 0.9) * (0.9 if i % 2 == 0 else 0.6)))
        if bar >= 4:
            for beat, n, ln in tune[(bar - 4) % 8]:
                lead.append((base + beat, marimba(n, 0.5 + 0.4 * ln, 0.8)))
        if bar >= 8:
            for i in range(4):
                perc.append((base + i + 0.5, shaker() * 0.7))
            perc.append((base, kick() * 0.5))
    wet = render(bpm, bars, [(arp, 0.20, -0.3), (lead, 0.40, 0.25)], tail=3.0)
    wet = echo(wet, bpm, 1.5, 0.38, 4)
    dry = render(bpm, bars, [(pads, 0.55, 0.0), (low, 0.42, 0.0), (perc, 0.25, 0.2)], tail=3.0)
    return save_music("menu_theme", wet + dry, 0.75)


def main():
    make_sfx()
    print("music:", level_theme())
    print("music:", menu_theme())
    for folder in (SFX, MUSIC):
        for f in sorted(os.listdir(folder)):
            if f.endswith(".meta"):
                continue
            print(" ", os.path.relpath(os.path.join(folder, f), ROOT), os.path.getsize(os.path.join(folder, f)) // 1024, "KB")


if __name__ == "__main__":
    main()
