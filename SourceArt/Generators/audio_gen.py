"""Original procedural audio for BRAINROT RUN (music loops, SFX, character voices).

Everything is synthesised from scratch with numpy/scipy -> no third-party samples.
"""
import os
import numpy as np
import soundfile as sf
from scipy import signal

SR = 44100
OUT = os.path.join(os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..")), "Assets", "Resources", "Audio")
rng = np.random.default_rng(7)

NOTE_IDX = {"C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5, "F#": 6, "Gb": 6, "G": 7,
            "G#": 8, "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11}


def nf(name):
    """'A4' -> Hz"""
    n = name[:-1]
    o = int(name[-1])
    midi = 12 * (o + 1) + NOTE_IDX[n]
    return 440.0 * 2 ** ((midi - 69) / 12)


def t_arr(dur):
    return np.arange(int(dur * SR)) / SR


def env_adsr(n, a=0.005, d=0.05, s=0.6, r=0.05):
    a_n, d_n, r_n = int(a * SR), int(d * SR), int(r * SR)
    s_n = max(n - a_n - d_n - r_n, 0)
    e = np.concatenate([np.linspace(0, 1, max(a_n, 1)), np.linspace(1, s, max(d_n, 1)), np.full(s_n, s),
                        np.linspace(s, 0, max(r_n, 1))])
    if len(e) < n:
        e = np.pad(e, (0, n - len(e)))
    return e[:n]


def env_exp(n, decay):
    return np.exp(-np.arange(n) / SR / decay)


def osc(kind, freq, dur, duty=0.5, phase0=0.0):
    t = t_arr(dur)
    if np.isscalar(freq):
        ph = phase0 + freq * t
    else:
        ph = phase0 + np.cumsum(freq) / SR
    ph = ph % 1.0
    if kind == "sine":
        return np.sin(2 * np.pi * ph)
    if kind == "square":
        return np.where(ph < duty, 1.0, -1.0)
    if kind == "saw":
        return 2 * ph - 1
    if kind == "tri":
        return 2 * np.abs(2 * ph - 1) - 1
    raise ValueError(kind)


def lp(x, cutoff, order=2):
    b, a = signal.butter(order, min(cutoff / (SR / 2), 0.99), "low")
    return signal.lfilter(b, a, x)


def hp(x, cutoff, order=2):
    b, a = signal.butter(order, min(cutoff / (SR / 2), 0.99), "high")
    return signal.lfilter(b, a, x)


def bp(x, lo, hi, order=2):
    b, a = signal.butter(order, [lo / (SR / 2), min(hi / (SR / 2), 0.99)], "band")
    return signal.lfilter(b, a, x)


def noise(dur):
    return rng.uniform(-1, 1, int(dur * SR))


def echo(x, delay=0.18, fb=0.35, mix=0.3, n_taps=5):
    d = int(delay * SR)
    out = np.copy(x)
    pad = np.zeros(len(x) + d * n_taps)
    pad[:len(x)] = x
    wet = np.zeros_like(pad)
    g = 1.0
    for k in range(1, n_taps + 1):
        g *= fb
        wet[k * d:k * d + len(x)] += x * g
    res = pad * (1 - mix * 0.3) + wet * mix
    return res


def simple_reverb(x, mix=0.18):
    taps = [(0.029, 0.5), (0.037, 0.45), (0.041, 0.4), (0.053, 0.35), (0.067, 0.3), (0.083, 0.25), (0.097, 0.2)]
    out = np.zeros(len(x) + int(0.6 * SR))
    out[:len(x)] += x
    for dly, g in taps:
        d = int(dly * SR)
        y = lp(x, 4500) * g
        for rep in range(4):
            off = d * (rep + 1)
            if off + len(y) > len(out):
                break
            out[off:off + len(y)] += y * mix * (0.55 ** rep)
    return out


def normalize(x, peak=0.89):
    m = np.max(np.abs(x)) + 1e-9
    return x / m * peak


def soft_clip(x, drive=1.2):
    return np.tanh(x * drive) / np.tanh(drive)


def place(buf, snd, t0, gain=1.0):
    i = int(t0 * SR)
    if i >= len(buf):
        return
    n = min(len(snd), len(buf) - i)
    buf[i:i + n] += snd[:n] * gain


def write_wav(path, x, peak=0.9):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = normalize(x, peak)
    fade = min(len(x) // 10, int(0.01 * SR))
    if fade > 0:
        x[-fade:] *= np.linspace(1, 0, fade)
    sf.write(path, x.astype(np.float32), SR, subtype="PCM_16")


def write_ogg(path, x, peak=0.85):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = normalize(x, peak)
    st = np.stack([x, x], axis=1) if x.ndim == 1 else x
    sf.write(path, st.astype(np.float32), SR, format="OGG", subtype="VORBIS")


# ======================================================================= INSTRUMENTS
def kick(dur=0.35):
    t = t_arr(dur)
    f = 50 + 110 * np.exp(-t * 35)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * env_exp(len(t), 0.12)
    x += 0.3 * lp(noise(dur), 2000) * env_exp(len(t), 0.008)
    return x


def snare(dur=0.25):
    t = t_arr(dur)
    n = bp(noise(dur), 1200, 8000) * env_exp(len(t), 0.06)
    tone = np.sin(2 * np.pi * 190 * t) * env_exp(len(t), 0.05)
    return n * 0.8 + tone * 0.5


def hat(dur=0.06, open_=False):
    t = t_arr(dur if not open_ else 0.25)
    return hp(noise(len(t) / SR), 7000) * env_exp(len(t), 0.015 if not open_ else 0.08)


def tamb(dur=0.12):
    t = t_arr(dur)
    return bp(noise(dur), 5000, 12000) * env_exp(len(t), 0.03) * (1 + 0.5 * np.sin(2 * np.pi * 30 * t))


def clap(dur=0.2):
    t = t_arr(dur)
    e = np.zeros(len(t))
    for k in range(3):
        i = int(k * 0.011 * SR)
        e[i:] += env_exp(len(t) - i, 0.01 if k < 2 else 0.07)
    return bp(noise(dur), 900, 6000) * e


def pluck(freq, dur, bright=4000):
    """Mandolin-ish pluck: saw + square, fast decay, tremolo."""
    t = t_arr(dur)
    x = 0.6 * osc("saw", freq, dur) + 0.4 * osc("square", freq * 1.003, dur, 0.3)
    x = lp(x, bright) * env_exp(len(t), 0.18) * env_adsr(len(t), 0.002, 0.02, 1.0, 0.02)
    return x


def lead(freq, dur, kind="square", vib=5.5, duty=0.25):
    t = t_arr(dur)
    f = freq * (1 + 0.006 * np.sin(2 * np.pi * vib * t) * np.clip(t * 4, 0, 1))
    x = osc(kind, f, dur, duty)
    return lp(x, 5000) * env_adsr(len(t), 0.008, 0.08, 0.7, 0.04)


def pad(freqs, dur, cutoff=1800):
    t = t_arr(dur)
    x = np.zeros(len(t))
    for f in freqs:
        x += osc("saw", f * 0.997, dur) + osc("saw", f * 1.004, dur)
    x = lp(x, cutoff) / (2 * len(freqs))
    return x * env_adsr(len(t), 0.06, 0.1, 0.8, 0.12)


def bass(freq, dur, kind="square", duty=0.4):
    t = t_arr(dur)
    x = osc(kind, freq, dur, duty) * 0.7 + osc("sine", freq, dur) * 0.6
    return lp(x, 900) * env_adsr(len(t), 0.004, 0.06, 0.75, 0.03)


def bell(freq, dur):
    t = t_arr(dur)
    x = np.sin(2 * np.pi * freq * t) + 0.5 * np.sin(2 * np.pi * freq * 2.76 * t) * env_exp(len(t), 0.15) \
        + 0.25 * np.sin(2 * np.pi * freq * 5.4 * t) * env_exp(len(t), 0.06)
    return x * env_exp(len(t), dur * 0.35)


# ======================================================================= MUSIC
def chord_notes(root, kind, octave=3):
    base = nf(root + str(octave))
    iv = {"maj": [0, 4, 7], "min": [0, 3, 7], "7": [0, 4, 7, 10], "dim": [0, 3, 6]}[kind]
    return [base * 2 ** (i / 12) for i in iv]


def menu_music():
    """Tarantella-flavoured 6/8 loop in A minor, 32 bars (~32 s)."""
    eighth = 1.0 / 6.0
    bar = 6 * eighth
    prog = [("A", "min"), ("A", "min"), ("D", "min"), ("A", "min"), ("E", "7"), ("E", "7"), ("A", "min"), ("A", "min"),
            ("D", "min"), ("D", "min"), ("A", "min"), ("A", "min"), ("E", "7"), ("E", "7"), ("A", "min"), ("E", "7")]
    bars = len(prog) * 2
    total = bars * bar
    buf = np.zeros(int((total + 2.0) * SR))
    melA = ["A4", "C5", "E5", "A5", "G5", "E5", "F5", "E5", "D5", "C5", "B4", "C5",
            "D5", "F5", "A5", "D6", "C6", "A5", "E5", "G#5", "B5", "E5", "D5", "B4"]
    melB = ["E5", "E5", "D5", "C5", "D5", "E5", "A4", "B4", "C5", "D5", "C5", "B4",
            "C5", "B4", "A4", "G#4", "A4", "B4", "C5", "A4", "E4", "A4", "C5", "E5"]
    for b in range(bars):
        root, kind = prog[b % len(prog)]
        t0 = b * bar
        cn = chord_notes(root, kind, 3)
        # oom-pah bass: 1 and 4
        place(buf, bass(cn[0] / 2, eighth * 1.6, "tri"), t0, 0.55)
        place(buf, bass(cn[2] / 2, eighth * 1.6, "tri"), t0 + 3 * eighth, 0.45)
        # accordion stabs on 2,3,5,6
        for k in (1, 2, 4, 5):
            place(buf, pad([c * 2 for c in cn], eighth * 0.8, 2200), t0 + k * eighth, 0.22)
        # tambourine
        for k in range(6):
            place(buf, tamb(), t0 + k * eighth, 0.18 if k % 3 == 0 else 0.09)
        # melody (mandolin tremolo)
        section = (b // 8) % 4
        mel = melA if section in (0, 2) else melB
        idx = (b % 8) * 3
        for k in range(3):
            note = mel[(idx + k) % len(mel)]
            f = nf(note)
            dur = 2 * eighth
            st = t0 + k * 2 * eighth
            # tremolo picking
            for r in range(4):
                place(buf, pluck(f, eighth * 0.55), st + r * eighth * 0.5, 0.3 if section < 3 else 0.26)
            if section == 2:
                place(buf, pluck(f / 2, dur), st, 0.15)
    buf = simple_reverb(buf, 0.14)
    loop = buf[:int(total * SR)].copy()
    tail = buf[int(total * SR):]
    loop[:len(tail)] += tail[:len(loop)]
    return soft_clip(loop, 1.1)


def game_music():
    """Energetic 150 BPM electro-chiptune loop, 24 bars (~38.4 s)."""
    beat = 60 / 150
    bar = 4 * beat
    prog = [("C", "maj"), ("G", "maj"), ("A", "min"), ("F", "maj")]
    bars = 24
    total = bars * bar
    buf = np.zeros(int((total + 2.0) * SR))
    lead_a = ["E5", "G5", "C6", "B5", "A5", "G5", "E5", "D5", "C5", "D5", "E5", "G5", "A5", "G5", "E5", "C5"]
    lead_b = ["A5", "A5", "G5", "E5", "F5", "E5", "D5", "C5", "D5", "E5", "G5", "E5", "D5", "C5", "D5", "G4"]
    lead_c = ["C6", "B5", "G5", "E5", "A5", "G5", "F5", "D5", "E5", "G5", "C6", "D6", "E6", "D6", "B5", "G5"]
    for b in range(bars):
        root, kind = prog[b % 4]
        cn = chord_notes(root, kind, 3)
        t0 = b * bar
        sec = b // 8  # 0 A, 1 B, 2 C
        for k in range(4):
            place(buf, kick(), t0 + k * beat, 0.9)
            if k in (1, 3):
                place(buf, snare(), t0 + k * beat, 0.5)
                place(buf, clap(), t0 + k * beat, 0.25)
        for k in range(8):
            place(buf, hat(open_=(k % 2 == 1 and sec == 2)), t0 + k * beat / 2, 0.22 if k % 2 else 0.14)
        # bass: driving 8ths with octave jumps
        for k in range(8):
            f = cn[0] / 2 * (2 if k % 2 else 1)
            place(buf, bass(f, beat / 2 * 0.9, "square", 0.3), t0 + k * beat / 2, 0.5)
        # arpeggio
        if sec >= 1:
            for k in range(16):
                f = cn[k % 3] * 4
                place(buf, lead(f, beat / 4 * 0.8, "square", 0, 0.125), t0 + k * beat / 4, 0.09)
        # chord pad
        place(buf, pad([c * 2 for c in cn], bar * 0.98, 1500), t0, 0.16)
        # lead melody: 2 bars per phrase (16 eighths over 2 bars -> use 8ths)
        mel = [lead_a, lead_b, lead_c][sec]
        half = (b % 2) * 8
        for k in range(8):
            note = mel[half + k]
            place(buf, lead(nf(note), beat / 2 * 0.92, "square", 5.5, 0.25), t0 + k * beat / 2, 0.22)
            if sec == 2:
                place(buf, lead(nf(note) / 2, beat / 2 * 0.9, "saw"), t0 + k * beat / 2, 0.08)
    buf = simple_reverb(buf, 0.1)
    loop = buf[:int(total * SR)].copy()
    tail = buf[int(total * SR):]
    loop[:len(tail)] += tail[:len(loop)]
    return soft_clip(loop, 1.3)


# ======================================================================= SFX
def sfx_coin():
    a = lead(nf("B5"), 0.06, "square", 0, 0.5)
    b = lead(nf("E6"), 0.16, "square", 0, 0.5) * env_exp(int(0.16 * SR), 0.06)
    out = np.zeros(int(0.25 * SR))
    place(out, a, 0, 0.6)
    place(out, b, 0.055, 0.6)
    return out


def sfx_jump():
    d = 0.28
    t = t_arr(d)
    f = 260 + 700 * (t / d) ** 0.7
    x = osc("square", f, d, 0.4) * 0.5 + osc("sine", f, d)
    return lp(x, 3500) * env_adsr(len(t), 0.005, 0.05, 0.6, 0.12)


def sfx_land():
    d = 0.15
    t = t_arr(d)
    x = np.sin(2 * np.pi * np.cumsum(120 - 60 * t / d) / SR) * env_exp(len(t), 0.05)
    return x + 0.3 * lp(noise(d), 800) * env_exp(len(t), 0.03)


def sfx_slide():
    d = 0.45
    t = t_arr(d)
    n = noise(d)
    out = np.zeros(len(t))
    for i in range(0, len(t), 512):
        c = 4000 - 3000 * (i / len(t))
        seg = n[i:i + 512]
        out[i:i + len(seg)] = bp(seg, max(c * 0.4, 200), c)
    return out * env_adsr(len(t), 0.02, 0.1, 0.7, 0.2)


def sfx_crash():
    d = 0.9
    t = t_arr(d)
    boom = np.sin(2 * np.pi * np.cumsum(140 * np.exp(-t * 4) + 40) / SR) * env_exp(len(t), 0.3)
    crunch = lp(noise(d), 3000) * env_exp(len(t), 0.12)
    bonk = osc("square", 330 * np.exp(-t * 3), d, 0.5) * env_exp(len(t), 0.08)
    x = boom + crunch * 0.8 + bonk * 0.4
    return soft_clip(x, 2.0)


def sfx_stumble():
    d = 0.25
    t = t_arr(d)
    x = osc("tri", 520 * np.exp(-t * 5), d) * env_exp(len(t), 0.08)
    return x + 0.4 * lp(noise(d), 1500) * env_exp(len(t), 0.03)


def arpeggio(notes, step, kind="square", tail=0.25, duty=0.25):
    out = np.zeros(int((len(notes) * step + tail + 0.1) * SR))
    for k, n in enumerate(notes):
        place(out, lead(nf(n), step + tail * (k == len(notes) - 1), kind, 6, duty), k * step, 0.6)
    return out


def sfx_powerup():
    x = arpeggio(["C5", "E5", "G5", "C6", "E6", "G6"], 0.045, "square", 0.25, 0.25)
    sp = np.zeros(len(x))
    for k in range(8):
        place(sp, bell(nf("C7") * (1 + 0.1 * k), 0.12), 0.03 * k, 0.15)
    return x + sp


def sfx_powerup_end():
    return arpeggio(["G5", "E5", "C5", "G4"], 0.06, "tri", 0.2)


def sfx_shield_break():
    d = 0.6
    t = t_arr(d)
    glass = hp(noise(d), 4000) * env_exp(len(t), 0.1)
    ping = sum(bell(nf(n), d) for n in ("E6", "B6", "G#7")) * 0.4
    return glass * 0.7 + ping


def sfx_turbo():
    d = 1.0
    t = t_arr(d)
    whoosh = np.zeros(len(t))
    n = noise(d)
    for i in range(0, len(t), 512):
        c = 400 + 5000 * (i / len(t))
        seg = n[i:i + 512]
        whoosh[i:i + len(seg)] = bp(seg, c * 0.5, c)
    eng = osc("saw", 80 + 220 * t, d) * 0.3
    return (whoosh + lp(eng, 1200)) * env_adsr(len(t), 0.05, 0.2, 0.8, 0.3)


def sfx_click():
    d = 0.07
    t = t_arr(d)
    return np.sin(2 * np.pi * np.cumsum(1400 - 800 * t / d) / SR) * env_exp(len(t), 0.02)


def sfx_back():
    d = 0.09
    t = t_arr(d)
    return np.sin(2 * np.pi * np.cumsum(700 - 300 * t / d) / SR) * env_exp(len(t), 0.03)


def sfx_reward():
    x = arpeggio(["C5", "E5", "G5", "C6"], 0.08, "square", 0.1, 0.5)
    ch = np.zeros(int(1.2 * SR))
    place(ch, x, 0, 0.8)
    for n in ("C6", "E6", "G6"):
        place(ch, lead(nf(n), 0.6, "square", 6, 0.25), 0.34, 0.3)
        place(ch, bell(nf(n) * 2, 0.8), 0.34, 0.15)
    return ch


def sfx_purchase():
    out = np.zeros(int(0.8 * SR))
    place(out, lp(noise(0.08), 3000) * env_exp(int(0.08 * SR), 0.02), 0, 0.5)
    place(out, bell(nf("A6"), 0.7), 0.06, 0.6)
    place(out, bell(nf("E7"), 0.6), 0.12, 0.4)
    place(out, sfx_coin(), 0.0, 0.4)
    return out


def sfx_record():
    out = np.zeros(int(1.6 * SR))
    place(out, arpeggio(["G4", "C5", "E5", "G5", "C6"], 0.07, "square", 0.05, 0.5), 0, 0.7)
    for n in ("C5", "E5", "G5", "C6"):
        place(out, lead(nf(n), 0.9, "saw", 6), 0.38, 0.18)
    for k in range(10):
        place(out, bell(nf("C7") * (1 + 0.12 * (k % 5)), 0.2), 0.4 + 0.06 * k, 0.1)
    return out


def sfx_beep(high=False):
    d = 0.18 if not high else 0.4
    return lead(nf("A5" if not high else "A6"), d, "square", 0, 0.5)


def sfx_error():
    d = 0.3
    return lp(osc("square", 110, d, 0.5) + osc("square", 116, d, 0.5), 1200) * env_adsr(int(d * SR), 0.005, 0.05, 0.7, 0.1)


def sfx_whoosh():
    d = 0.35
    t = t_arr(d)
    n = noise(d)
    out = np.zeros(len(t))
    for i in range(0, len(t), 512):
        x = i / len(t)
        c = 600 + 3000 * np.sin(np.pi * x)
        seg = n[i:i + 512]
        out[i:i + len(seg)] = bp(seg, c * 0.5, c)
    return out * np.sin(np.pi * np.linspace(0, 1, len(t)))


def sfx_revive():
    d = 1.0
    t = t_arr(d)
    f = 300 * 2 ** (2.5 * t / d)
    x = osc("tri", f, d) * env_adsr(len(t), 0.05, 0.2, 0.8, 0.3)
    sp = np.zeros(len(t))
    for k in range(12):
        place(sp, bell(nf("E6") * 2 ** (k / 12 * 2), 0.2), 0.07 * k, 0.15)
    return x * 0.6 + sp


def sfx_gameover():
    """Comic 'wah wah wah waaah'."""
    out = np.zeros(int(2.2 * SR))
    notes = [("D4", 0.32), ("C#4", 0.32), ("C4", 0.32), ("B3", 1.1)]
    t0 = 0
    for k, (n, d) in enumerate(notes):
        t = t_arr(d)
        f = nf(n) * (1 + 0.012 * np.sin(2 * np.pi * 6 * t) * (k == 3))
        if k == 3:
            f = f * (1 - 0.03 * t)
        x = osc("saw", f, d) * 0.6 + osc("square", f, d, 0.3) * 0.4
        wah = np.zeros(len(t))
        for i in range(0, len(t), 512):
            c = 500 + 1400 * (0.5 + 0.5 * np.sin(np.pi * i / len(t)))
            seg = x[i:i + 512]
            wah[i:i + len(seg)] = lp(seg, c)
        place(out, wah * env_adsr(len(t), 0.03, 0.05, 0.85, 0.08), t0, 0.7)
        t0 += d
    return out


def sfx_chime():
    out = np.zeros(int(1.4 * SR))
    for k, n in enumerate(("G5", "C6", "E6", "G6")):
        place(out, bell(nf(n), 1.0), k * 0.09, 0.5)
    return out


def sfx_mission():
    out = np.zeros(int(1.0 * SR))
    place(out, arpeggio(["E5", "G5", "B5", "E6"], 0.06, "square", 0.3, 0.25), 0, 0.7)
    place(out, bell(nf("E7"), 0.6), 0.25, 0.25)
    return out


def sfx_magnet():
    d = 0.5
    t = t_arr(d)
    x = osc("sine", 220 + 40 * np.sin(2 * np.pi * 9 * t), d) + 0.4 * osc("square", 440, d, 0.1)
    return lp(x, 2000) * env_adsr(len(t), 0.05, 0.1, 0.7, 0.2)


# ======================================================================= VOICES
FORMANTS = {"a": (800, 1200, 2500), "e": (500, 1900, 2600), "i": (300, 2300, 3000), "o": (500, 850, 2400),
            "u": (320, 800, 2300), "m": (280, 1000, 2200)}


def voice(f0_curve, vowels, dur, rough=0.0, breath=0.05, brightness=1.0):
    """Formant synthesis. f0_curve: function(t_norm)->Hz, vowels: list of vowel keys across time."""
    n = int(dur * SR)
    t = np.arange(n) / n
    f0 = np.array([f0_curve(x) for x in t])
    ph = np.cumsum(f0) / SR
    src = np.zeros(n)
    for h in range(1, 30):
        amp = 1.0 / h ** (1.2 / brightness)
        src += amp * np.sin(2 * np.pi * h * ph) * (h * f0 < SR / 2 - 1000)
    if rough > 0:
        src *= 1 + rough * np.sin(2 * np.pi * 37 * np.arange(n) / SR)
    src += breath * noise(dur)
    out = np.zeros(n)
    frame = 441
    nv = len(vowels)
    zis = None
    for i in range(0, n, frame):
        pos = i / n * (nv - 1)
        k = int(pos)
        frac = pos - k
        v0 = FORMANTS[vowels[min(k, nv - 1)]]
        v1 = FORMANTS[vowels[min(k + 1, nv - 1)]]
        fs = [a + (b - a) * frac for a, b in zip(v0, v1)]
        seg = src[i:i + frame]
        acc = np.zeros(len(seg))
        if zis is None:
            zis = [np.zeros(4) for _ in fs]
        for j, (fc, g) in enumerate(zip(fs, (1.0, 0.6, 0.25))):
            bw = 80 + fc * 0.08
            b, a = signal.butter(2, [max(fc - bw, 50) / (SR / 2), min(fc + bw, SR / 2 - 100) / (SR / 2)], "band")
            y, zis[j] = signal.lfilter(b, a, seg, zi=zis[j])
            acc += y * g
        out[i:i + len(seg)] = acc
    return out * env_adsr(n, 0.02, 0.05, 0.9, 0.08)


def voices():
    v = {}
    v["pomodoro"] = voice(lambda x: 380 + 420 * x, ["i", "i", "e", "i"], 0.5, brightness=1.3)
    v["baguettino"] = voice(lambda x: 140 - 30 * x, ["m", "o", "m"], 0.45, rough=0.6, breath=0.08)
    v["gattino"] = voice(lambda x: 520 + 260 * np.sin(np.pi * x), ["i", "e", "a", "o", "u"], 0.6, brightness=1.2)
    a = voice(lambda x: 300 + 120 * x, ["a", "i"], 0.22)
    b = voice(lambda x: 340 + 140 * x, ["a", "i"], 0.28)
    out = np.zeros(int(0.6 * SR))
    place(out, a, 0)
    place(out, b, 0.25)
    v["bananito"] = out
    sq = voice(lambda x: 260 + 120 * np.sin(np.pi * x * 3), ["a", "e", "a", "u"], 0.45, rough=0.4, brightness=1.5)
    v["pinguino"] = sq
    tst = np.zeros(int(0.8 * SR))
    place(tst, bell(nf("C6"), 0.7), 0, 0.6)
    place(tst, sfx_jump(), 0.12, 0.5)
    place(tst, voice(lambda x: 330 + 300 * x, ["o", "i"], 0.3), 0.18, 0.5)
    v["toasterino"] = tst
    bb = np.zeros(int(0.6 * SR))
    for k, f in enumerate((880, 660, 990, 740)):
        place(bb, lead(f, 0.09, "square", 0, 0.5), k * 0.12, 0.5)
    place(bb, lp(noise(0.5), 3000) * 0.05, 0)
    v["ananas"] = bb
    hh = np.zeros(int(0.8 * SR))
    for k in range(3):
        place(hh, voice(lambda x: 115 - 15 * x, ["e", "a"], 0.17, rough=0.3, breath=0.25), k * 0.22)
    v["melanzana"] = hh
    return v


def main():
    print("music...")
    write_ogg(f"{OUT}/Music/music_menu.ogg", menu_music())
    write_ogg(f"{OUT}/Music/music_game.ogg", game_music())
    print("sfx...")
    sfx = {
        "sfx_coin": sfx_coin(), "sfx_jump": sfx_jump(), "sfx_land": sfx_land(), "sfx_slide": sfx_slide(),
        "sfx_crash": sfx_crash(), "sfx_stumble": sfx_stumble(), "sfx_powerup": sfx_powerup(),
        "sfx_powerup_end": sfx_powerup_end(), "sfx_shield_break": sfx_shield_break(), "sfx_turbo": sfx_turbo(),
        "sfx_click": sfx_click(), "sfx_back": sfx_back(), "sfx_reward": sfx_reward(), "sfx_purchase": sfx_purchase(),
        "sfx_record": sfx_record(), "sfx_countdown": sfx_beep(False), "sfx_go": sfx_beep(True),
        "sfx_error": sfx_error(), "sfx_whoosh": sfx_whoosh(), "sfx_revive": sfx_revive(),
        "sfx_gameover": sfx_gameover(), "sfx_biome": sfx_chime(), "sfx_mission": sfx_mission(),
        "sfx_magnet": sfx_magnet(),
    }
    for k, x in sfx.items():
        write_wav(f"{OUT}/SFX/{k}.wav", x)
    print("voices...")
    for k, x in voices().items():
        write_wav(f"{OUT}/Voices/voice_{k}.wav", x, 0.85)
    print("done")


if __name__ == "__main__":
    main()
