#!/usr/bin/env python3
"""Compose the Restoration Lab music from maths (your own work, no licence needed).

    python Tools/audio/make_music.py Assets/Resources/Audio/Music

Writes two seamless stereo loops (16-bit, 44.1 kHz):
  hall_egypt_loop.wav  16 bars at 84 BPM (~46 s): low, warm oud melody in D Hijaz over a drone, frame drum in the
                       Egyptian maqsum rhythm; the second half adds a ney flute and the full rhythm.
  title_loop.wav       8 bars at 72 BPM (~27 s): the same tune, oud and ney over the drone, no drums.

Instruments: oud and bass are Karplus-Strong plucked strings, the ney is a breathy sine with vibrato, the drone
is a soft detuned harmonium, the drum is a pitched "dum" and a noise "tek". A convolution reverb gives the
stone-hall room. Notes and reverb that ring past the end are wrapped onto the start, so the loop has no seam.
Change the tune in MELODY / COUNTER, the tempo in BPM.
"""
import os, sys, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(22)

# D Hijaz: D Eb F# G A Bb C D. MIDI numbers.
D3, D4 = 50, 62
N = dict(D3=50, Eb3=51, Fs3=54, G3=55, A3=57, Bb3=58, C4=60, D4=62, Eb4=63, Fs4=66, G4=67, A4=69, Bb4=70,
         C5=72, D5=74, Eb5=75, Fs5=78, G5=79, A5=81, A2=45, G2=43, C3=48, Bb2=46, D2=38)

def hz(m): return 440.0 * 2 ** ((m - 69) / 12)

# The tune, 8 bars of 4/4 in beats: (note, length). Bars 1-4 call, bars 5-8 answer.
MELODY = [
    ("A4", 1), ("Bb4", .5), ("A4", .5), ("G4", 1), ("Fs4", 1),
    ("G4", .5), ("A4", .5), ("G4", .5), ("Fs4", .5), ("Eb4", 1), ("D4", 1),
    ("D4", .5), ("Fs4", .5), ("G4", .5), ("A4", .5), ("Bb4", 1.5), ("A4", .5),
    ("G4", 1), ("Fs4", .5), ("G4", .5), ("A4", 2),
    ("C5", 1), ("Bb4", .5), ("A4", .5), ("G4", 1), ("A4", 1),
    ("Bb4", .5), ("A4", .5), ("G4", .5), ("Fs4", .5), ("G4", 2),
    ("A4", 1), ("Bb4", .5), ("C5", .5), ("Bb4", 1), ("A4", 1),
    ("G4", .5), ("Fs4", .5), ("Eb4", .5), ("Fs4", .5), ("D4", 2),
]
# Ney answer for the second half: long notes a third or so above, breathing between phrases.
COUNTER = [
    (None, 2), ("D5", 2), ("C5", 2), ("Bb4", 2),
    (None, 2), ("A4", 4), (None, 2),
    (None, 1), ("Eb5", 1), ("D5", 2), ("C5", 2), ("D5", 2),
    ("Bb4", 2), ("C5", 1), ("Bb4", 1), ("A4", 4),
]
BASS = ["D2", "D2", "G2", "D2", "C3", "Bb2", "A2", "D2"]          # one root per bar

def pluck(freq, dur, bright=0.5, decay=0.996, vel=1.0):
    """Karplus-Strong string, computed one delay-length block at a time."""
    n = int(SR * dur)
    L = max(2, int(round(SR / freq)))
    y = np.zeros(n + L + 1)
    burst = rng.uniform(-1, 1, L)
    for _ in range(int(2 + (1 - bright) * 8)):                      # darker pick = smoother burst
        burst = 0.5 * (burst + np.roll(burst, 1))
    y[:L] = burst
    k = L
    while k < n + L:
        e = min(k + L, n + L)
        prev = y[k - L:e - L]
        prev1 = y[k - L - 1:e - L - 1] if k - L - 1 >= 0 else np.concatenate(([0.0], y[k - L:e - L - 1]))
        y[k:e] = decay * 0.5 * (prev + prev1)
        k = e
    out = y[L:L + n]
    fade = int(0.02 * SR)
    out[-fade:] *= np.linspace(1, 0, fade)
    return out * vel

def ney(freq, dur, vel=1.0):
    n = int(SR * dur)
    x = np.arange(n) / SR
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.2 * x) * np.clip((x - 0.25) / 0.4, 0, 1)
    ph = 2 * np.pi * np.cumsum(freq * vib) / SR
    tone = np.sin(ph) + 0.15 * np.sin(2 * ph) + 0.03 * np.sin(3 * ph)
    breath = rng.normal(0, 1, n)
    for _ in range(6): breath = 0.5 * (breath + np.roll(breath, 1))  # soft, airy
    att = np.clip(x / 0.12, 0, 1); rel = np.clip((dur - x) / 0.25, 0, 1)
    return (tone * 0.8 + breath * 0.12) * att * rel * vel

def drone(sec, roots):
    """Harmonium drone: D and A held, two detuned voices, slow breathing swell."""
    x = np.arange(int(SR * sec)) / SR
    out = np.zeros_like(x)
    for m, a in roots:
        f0 = hz(m)
        for det in (0.9985, 1.0015):
            f = round(f0 * det * sec) / sec                           # whole cycles: seamless
            for h in range(1, 5):
                out += a * np.sin(2 * np.pi * f * h * x + h) / h ** 2.2
    swell = 0.75 + 0.25 * np.sin(2 * np.pi * x * 2 / sec)
    return out * swell

def dum(vel=1.0):
    n = int(0.45 * SR); x = np.arange(n) / SR
    f = 70 + 50 * np.exp(-x / 0.03)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-x / 0.16) * vel

def tek(vel=1.0, dark=2):
    n = int(0.12 * SR); x = np.arange(n) / SR
    s = rng.uniform(-1, 1, n)

    for _ in range(dark): s = 0.5 * (s + np.roll(s, 1))
    body = np.sin(2 * np.pi * 300 * x) * 0.6
    return (s * 0.6 + body) * np.exp(-x / 0.025) * vel

def reverb_ir(sec=2.4, seed=0):
    r = np.random.default_rng(seed)
    n = int(SR * sec); x = np.arange(n) / SR
    ir = r.normal(0, 1, n) * np.exp(-x / 0.55)
    for _ in range(3): ir = 0.5 * (ir + np.roll(ir, 1))               # stone, not glass: soften the highs
    ir[: int(0.012 * SR)] = 0                                         # pre-delay
    return ir / np.sqrt(np.sum(ir ** 2))

def convolve(a, b):
    n = len(a) + len(b) - 1
    size = 1 << (n - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(a, size) * np.fft.rfft(b, size), size)[:n]

def place(buf, sig, at, pan=0.0):
    i = int(at * SR)
    if i < 0: return
    e = min(len(buf), i + len(sig))
    l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
    buf[i:e, 0] += sig[: e - i] * l
    buf[i:e, 1] += sig[: e - i] * r

def compose(bpm, bars, drums, counter_from, title=False):
    beat = 60.0 / bpm
    loop = bars * 4 * beat
    tail = 5.0
    dry = np.zeros((int(SR * (loop + tail)), 2))
    human = lambda: rng.normal(0, 0.006)
    for rep in range(bars // 8):
        t0 = rep * 8 * 4 * beat
        # oud melody; the repeat goes up an octave on the answer for lift
        t = t0
        for i, (name, ln) in enumerate(MELODY):
            m = N[name] - 12                                            # oud register (D3-C4): warm, not piercing
            vel = 0.55 + 0.15 * rng.random() + (0.1 if ln >= 1 else 0)
            place(dry, pluck(hz(m), max(ln * beat * 1.6, 0.9), bright=0.0, decay=0.994, vel=vel), t + human(), -0.25)
            if ln >= 1.5:                                               # oud tremolo on long notes, like a player would
                for k in range(1, int(ln * 4)):
                    place(dry, pluck(hz(m), 0.4, bright=0.0, decay=0.99, vel=vel * 0.25), t + k * beat / 4 + human(), -0.25)
            t += ln * beat
        # bass pluck: root on beats 1 and 3
        for b, name in enumerate(BASS):
            for beat_i in (0, 2):
                place(dry, pluck(hz(N[name]), 2 * beat, bright=0.3, decay=0.998, vel=0.55), t0 + (b * 4 + beat_i) * beat + human(), 0.0)
        # ney answer
        if rep * 8 >= counter_from:
            t = t0
            for name, ln in COUNTER:
                if name: place(dry, ney(hz(N[name] - 12), ln * beat * 0.95, vel=0.3), t + 0.03, 0.35)
                t += ln * beat
        # frame drum: maqsum  D T . T D . T .  on eighths
        if drums:
            full = rep * 8 >= counter_from
            pattern = "DT.TD.T."
            for bar in range(8):
                for k, ch in enumerate(pattern):
                    at = t0 + (bar * 4 + k * 0.5) * beat + human()
                    if ch == "D": place(dry, dum(0.75 if k == 0 else 0.55), at, 0.05)
                    elif ch == "T" and (full or k == 1): place(dry, tek(0.14 + 0.03 * rng.random(), dark=8), at, 0.15)
    # drone under everything (already a whole-cycle loop)
    dr = drone(loop, [(D3, 0.12), (N["A3"], 0.07), (D4, 0.035)])
    dry[: len(dr), 0] += dr; dry[: len(dr), 1] += dr
    # room
    wet = np.stack([convolve(dry[:, c], reverb_ir(seed=c + 1))[: len(dry)] for c in (0, 1)], axis=1)
    mixd = dry * 0.8 + wet * (0.45 if title else 0.35)
    # wrap what rings past the end onto the start: seamless loop
    n = int(SR * loop)
    out = mixd[:n].copy()
    out[: len(mixd) - n] += mixd[n:]
    # master tone: roll off the highs above ~2 kHz. Done on the whole loop in the frequency domain, which is
    # circular, so the loop stays seamless.
    f = np.fft.rfftfreq(n, 1 / SR)
    curve = 1 / np.sqrt(1 + (f / 2000.0) ** 4)
    out = np.stack([np.fft.irfft(np.fft.rfft(out[:, c]) * curve, n) for c in (0, 1)], axis=1)
    # background level: peaks at -8 dB, no limiter drive
    return out / np.max(np.abs(out)) * 10 ** (-8 / 20)

def save(path, x):
    pcm = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print("wrote", path, f"{len(x) / SR:.1f} s")

def main(out):
    os.makedirs(out, exist_ok=True)
    save(os.path.join(out, "hall_egypt_loop.wav"), compose(84, 16, drums=True, counter_from=8))
    save(os.path.join(out, "title_loop.wav"), compose(72, 8, drums=False, counter_from=0, title=True))

if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/Resources/Audio/Music")
