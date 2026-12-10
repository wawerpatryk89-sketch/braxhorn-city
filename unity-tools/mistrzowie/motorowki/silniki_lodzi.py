#!/usr/bin/env python3
"""MIASTO MISTRZÓW - every marina motorboat its own engine (owner 9.12.2026 21:31: "I daje im takie zajebiste dźwięki, nie? Pod
te konie. Każda inne"). Synthesised from the engines themselves, as the owner's car V8 (synth_v8_engine.py: no licensed
recording needed): each berth's card (BraxChampionsMotorowkiKarty: engines x horsepower) sets the engine -
  * the classics (2 x 320-400 KM): small-block marine V8s, cross-plane (the burble), wet exhaust through the water -
    muffled, a gurgle riding on the firing;
  * the RACER (2 x 600 / 700 KM): big-block V8s through the transom - deeper pipes, harder, the black one supercharged
    (the blower's whine);
  * the APEX X12 (2 x 1100 / 1350 KM): twin-turbo V12s - twelve even firings, high revs, the turbos' whistle;
  * the SPEEDSTER (2 x 450 / 550 KM): straight sixes, smooth and singing; the GRAN TURISMO (2 x 500 KM): a long-piped V8;
  * two engines on every boat, a few rpm apart (their beat), the bigger the power the louder and rougher the drive.
Three seamless loops per boat (idle, cruise, full: whole engine cycles, the tail crossfaded into the head), mono OGG, into
Assets/Source/Mistrzowie/Audio/Motorowki/lodz_NN_{bieg,sredni,pelny}.ogg; BraxVessel crossfades and pitches them with
the speed. Never starts Unity, a build or a workflow.

    python3 silniki_lodzi.py
"""
import subprocess
import sys
import tempfile
import wave
from pathlib import Path

import numpy as np
from scipy.signal import butter, iirpeak, lfilter, sosfilt

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "unity-city/Assets/Source/Mistrzowie/Audio/Motorowki"
SR = 32000
V8 = [1, 8, 4, 3, 6, 5, 7, 2]
# berth (L01 = 0) -> cylinders, cross-plane, pipe resonance Hz, wet exhaust share, blower/turbo whine, drive, rpm idle/cruise/full
LODZIE = [
    # (10.12 the berths mixed, five models two of each - BraxChampionsHarbour.Motorowki; the Vortex R12's twin supercharged
    # outboards: a V10 howl through the propeller hubs (little wet exhaust), the blower's whine, high revs)
    dict(cyl=8, cross=True, pipe=100, mokry=.75, swist=0., drive=1.6, rpm=(650, 2300, 4100)),    # KLASYK MAHOŃ 2x320
    dict(cyl=8, cross=True, pipe=92, mokry=.25, swist=0., drive=2.4, rpm=(720, 2700, 5000)),     # RACER CZERWONY 2x600
    dict(cyl=12, cross=False, pipe=128, mokry=.12, swist=.45, drive=2.2, rpm=(850, 3200, 6200)), # APEX X12 KOBALT 2x1100
    dict(cyl=6, cross=False, pipe=118, mokry=.45, swist=0., drive=1.9, rpm=(700, 2600, 4800)),   # SPEEDSTER MAHOŃ 2x450
    dict(cyl=10, cross=False, pipe=146, mokry=.06, swist=.32, drive=2.3, rpm=(700, 3500, 6300)), # VORTEX R12 KOBALT 2x400
    dict(cyl=8, cross=True, pipe=106, mokry=.70, swist=0., drive=1.7, rpm=(680, 2400, 4300)),    # KLASYK HEBAN 2x360
    dict(cyl=8, cross=True, pipe=96, mokry=.22, swist=.35, drive=2.6, rpm=(760, 2800, 5300)),    # RACER CZARNY 2x700 (blower)
    dict(cyl=12, cross=False, pipe=138, mokry=.10, swist=.65, drive=2.5, rpm=(900, 3400, 6600)), # APEX X12 POMARAŃCZ 2x1350
    dict(cyl=8, cross=True, pipe=86, mokry=.50, swist=0., drive=2.0, rpm=(680, 2500, 4600)),     # GRAN TURISMO HEBAN 2x500
    dict(cyl=10, cross=False, pipe=152, mokry=.05, swist=.40, drive=2.4, rpm=(720, 3600, 6400)), # VORTEX R12 GRAFIT 2x550
]
NAZWY = ("bieg", "sredni", "pelny")


def kolejnosc(cyl, cross):
    """(the firing's place in the cycle 0..1, its bank) - a cross-plane V8's uneven bank pattern, else even firings"""
    if cyl == 8 and cross:
        return [(k / 8, 0 if c % 2 else 1) for k, c in enumerate(V8)]
    return [(k / cyl, k % 2) for k in range(cyl)]


def silnik(p, rpm, seconds, seed):
    rng = np.random.default_rng(seed)
    cycle = 120.0 / rpm
    cycles = max(6, int(round(seconds / cycle)))
    n = int(round(cycles * cycle * SR)); pad = int(.25 * SR)
    banks = np.zeros((2, n + pad))
    tau = np.interp(rpm, [600, 6600], [.0065, .0018])
    pl = int(8 * tau * SR); t = np.arange(pl) / SR
    pulse = (1 - np.exp(-t / .00025)) * np.exp(-t / tau)
    lope = 1 + (.20 if rpm < 1000 and p["cross"] else .05 if rpm < 1000 else 0.) * np.sin(2 * np.pi * np.arange(cycles) / 3.0)
    for c in range(cycles):
        for k, (faza, bank) in enumerate(kolejnosc(p["cyl"], p["cross"])):
            i = int((c * cycle + faza * cycle + rng.normal(0, .00004)) * SR)
            amp = lope[c] * (1 + .06 * np.sin(k * 1.7)) * (1 + rng.normal(0, .04))
            seg = banks[bank, i:i + pl]; seg += amp * pulse[:len(seg)]
    out = np.zeros(n + pad)
    f1 = p["pipe"]
    for b, (f, delay, gain) in enumerate(((f1, 0, 1.0), (f1 * 1.05, int(.0005 * SR), .8))):
        x = banks[b]; y = np.zeros_like(x)
        for mult, q, g in ((1, 1.4, .55), (3, 1.8, .30), (5, 2.2, .16)):
            bb, aa = iirpeak(min(f * mult, SR / 2 - 100), q, fs=SR)
            y += g * lfilter(bb, aa, x)
        y += x
        out[delay:] += gain * y[:len(y) - delay]
    cutoff = np.interp(rpm, [600, 6600], [850, 3600]) * (1 - .55 * p["mokry"])          # the water muffles the exhaust
    out = sosfilt(butter(4, cutoff, "low", fs=SR, output="sos"), out)
    drive = p["drive"] * np.interp(rpm, [600, 6600], [1.2, .75])
    out = np.tanh(drive * out / (np.max(np.abs(out)) + 1e-9))
    env = sosfilt(butter(2, 40, "low", fs=SR, output="sos"), np.abs(banks.sum(0))); env /= env.max() + 1e-9
    # the wet exhaust's gurgle: low bubbling noise riding on the firing
    if p["mokry"] > 0:
        bul = sosfilt(butter(2, [60, 420], "band", fs=SR, output="sos"), rng.normal(0, 1, n + pad))
        out += p["mokry"] * .35 * bul * env
    hiss = sosfilt(butter(2, [1500, min(9000, SR / 2 - 500)], "band", fs=SR, output="sos"), rng.normal(0, 1, n + pad))
    out += np.interp(rpm, [600, 6600], [.02, .07]) * hiss * env
    # a blower's or the turbos' whine: its pitch with the revs (crank-driven, or the turbines spinning up)
    if p["swist"] > 0:
        tt = np.arange(n + pad) / SR
        f = rpm / 60 * (9.5 if p["cyl"] == 8 else 14.0)
        out += p["swist"] * np.interp(rpm, [600, 6600], [.03, .22]) * (np.sin(2 * np.pi * f * tt) + .35 * np.sin(2 * np.pi * 2.01 * f * tt))
    out = sosfilt(butter(2, 28, "high", fs=SR, output="sos"), out)
    fade = int(.06 * SR); loop = out[:n].copy(); w = np.linspace(0, 1, fade)
    loop[:fade] = loop[:fade] * w + out[n:n + fade] * (1 - w)
    return loop, cycle * cycles


def lodz(i, p, seconds=3.0):
    """the boat's two engines (the second a few rpm off: their beat), each loop a whole number of both engines' cycles"""
    wynik = []
    for j, rpm in enumerate(p["rpm"]):
        a, dl = silnik(p, rpm, seconds, 100 * i + j)
        b, _ = silnik(p, rpm * (1 + .006), dl, 100 * i + j + 50)
        m = min(len(a), len(b))
        x = a[:m] + .85 * b[:m]
        x *= .89 / (np.max(np.abs(x)) + 1e-9)
        wynik.append(x.astype(np.float32))
    return wynik


def ogg(samples, path):
    with tempfile.TemporaryDirectory() as tmp:
        wav = Path(tmp) / "x.wav"
        with wave.open(str(wav), "wb") as f:
            f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
            f.writeframes((samples * 32767).astype("<i2").tobytes())
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(wav), "-c:a", "libvorbis", "-q:a", "4", str(path)], check=True)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for i, p in enumerate(LODZIE):
        for nazwa, x, rpm in zip(NAZWY, lodz(i, p), p["rpm"]):
            plik = OUT / ("lodz_%02d_%s.ogg" % (i + 1, nazwa))
            ogg(x, plik)
            print("SILNIK_LODZI %02d %-6s rpm=%d %.2f s" % (i + 1, nazwa, rpm, len(x) / SR), flush=True)


if __name__ == "__main__":
    main()
