#!/usr/bin/env python3
"""Synthesise the Restoration Lab sounds that are not in all_sounds.zip, plus a calm
ambient loop for Hall I. Everything is generated from maths, so it is your own work.

    pip install numpy
    python Tools/audio/make_sfx.py Assets/Resources/Audio

Writes 16-bit mono 44.1 kHz WAV files into <out>/Sfx and <out>/Music.
Re-run any time; change the numbers below to taste. ChipTone or Bfxr2 versions can
replace any file later as long as the file name stays the same.
"""
import os, sys, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(7)


def t(sec):
    return np.arange(int(SR * sec)) / SR


def env(n, attack=0.005, decay=0.2):
    x = np.arange(n) / SR
    a = np.clip(x / max(attack, 1e-4), 0, 1)
    return a * np.exp(-x / max(decay, 1e-4))


def tone(freq, sec, decay=0.2, shape="sine", attack=0.004):
    x = t(sec)
    ph = 2 * np.pi * freq * x
    w = np.sin(ph) if shape == "sine" else (2 / np.pi) * np.arcsin(np.sin(ph))
    return w * env(len(x), attack, decay)


def noise(sec, decay=0.05, lp=0.2):
    n = rng.standard_normal(int(SR * sec))
    out = np.zeros_like(n); y = 0.0
    for i, v in enumerate(n):  # one-pole low-pass
        y += lp * (v - y); out[i] = y
    return out * env(len(out), 0.001, decay)


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def save(path, x, gain=0.8):
    x = x / (np.max(np.abs(x)) + 1e-9) * gain
    fade = min(len(x), int(SR * 0.004))
    x[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())
    print("wrote", path, "%.2fs" % (len(x) / SR))


def main(out):
    sfx, mus = os.path.join(out, "Sfx"), os.path.join(out, "Music")
    os.makedirs(sfx, exist_ok=True); os.makedirs(mus, exist_ok=True)
    # slot snap: short wooden click
    save(os.path.join(sfx, "slot_snap.wav"), mix(noise(0.08, 0.012, 0.6), tone(1400, 0.08, 0.015) * 0.6), 0.7)
    # correct chime: two soft rising notes (E5, B5)
    save(os.path.join(sfx, "chime.wav"), mix(tone(659, 0.6, 0.25), np.pad(tone(988, 0.6, 0.3), (int(SR * 0.09), 0))), 0.55)
    # wrong thud: muted low thump, no harshness
    save(os.path.join(sfx, "thud.wav"), mix(tone(90, 0.3, 0.08) * 1.0, noise(0.15, 0.03, 0.05) * 0.5), 0.7)
    # forgery stamp: heavy rubber stamp = low thump + paper slap
    save(os.path.join(sfx, "stamp.wav"), mix(tone(70, 0.35, 0.1), noise(0.12, 0.02, 0.35) * 0.8, np.pad(noise(0.05, 0.01, 0.7) * 0.4, (int(SR * 0.02), 0))), 0.8)
    # cash register: bell + drawer rattle
    bell = mix(tone(1568, 0.7, 0.35), tone(2093, 0.7, 0.25) * 0.5)
    drawer = np.pad(noise(0.25, 0.08, 0.25) * 0.5, (int(SR * 0.12), 0))
    save(os.path.join(sfx, "register.wav"), mix(bell, drawer), 0.6)
    # UI sounds
    save(os.path.join(sfx, "ui_tap.wav"), tone(880, 0.06, 0.012), 0.35)
    save(os.path.join(sfx, "panel_open.wav"), mix(tone(523, 0.12, 0.04), np.pad(tone(784, 0.12, 0.05), (int(SR * 0.035), 0))), 0.35)
    save(os.path.join(sfx, "panel_close.wav"), mix(tone(784, 0.12, 0.04), np.pad(tone(523, 0.12, 0.05), (int(SR * 0.035), 0))), 0.35)
    # hint: soft single bell
    save(os.path.join(sfx, "hint.wav"), tone(1046, 0.5, 0.2), 0.4)
    # stage 3: dig = a trowel biting into dry earth (two gritty scrapes over a soft thump)
    scrape = mix(noise(0.16, 0.05, 0.35), np.pad(noise(0.14, 0.04, 0.5) * 0.7, (int(SR * 0.09), 0)))
    save(os.path.join(sfx, "dig.wav"), mix(scrape, tone(110, 0.2, 0.06) * 0.6), 0.6)
    # splash = water sloshing in the basin: soft noise wash with a few rising bubble blips
    x = t(0.12)
    bubbles = [np.pad(np.sin(2 * np.pi * (500 + 2600 * x) * x) * env(len(x), 0.002, 0.03), (int(SR * d), 0)) * a
               for d, a in ((0.05, 0.5), (0.13, 0.35), (0.22, 0.3))]
    save(os.path.join(sfx, "splash.wav"), mix(noise(0.45, 0.14, 0.15), *bubbles), 0.5)
    # The music is made by make_sfx.py's sibling make_music.py (oud, ney, drone, frame drum). This old pad is
    # only written if you pass --old-pad, so re-running this script never overwrites the real music.
    if "--old-pad" not in sys.argv:
        return
    # Hall I ambient loop: 24 s, slow pad on D dorian roots, seamless (whole cycles)
    sec = 24.0
    x = t(sec)
    pad = np.zeros_like(x)
    for f, a in ((73.42, 0.5), (110.0, 0.35), (146.83, 0.25), (164.81, 0.12), (220.0, 0.10)):
        f = round(f * sec) / sec  # whole number of cycles = seamless loop
        lfo = 0.6 + 0.4 * np.sin(2 * np.pi * (1 / sec) * x * 2 + f)
        pad += a * np.sin(2 * np.pi * f * x) * lfo
    save(os.path.join(mus, "hall_egypt_loop.wav"), pad, 0.35)
    # title: same pad, brighter, 12 s
    sec = 12.0; x = t(sec); pad = np.zeros_like(x)
    for f, a in ((146.83, 0.4), (220.0, 0.3), (293.66, 0.2), (329.63, 0.1)):
        f = round(f * sec) / sec
        pad += a * np.sin(2 * np.pi * f * x) * (0.7 + 0.3 * np.sin(2 * np.pi * x / sec))
    save(os.path.join(mus, "title_loop.wav"), pad, 0.3)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/Resources/Audio")
