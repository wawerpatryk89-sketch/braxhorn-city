#!/usr/bin/env python3
"""MIASTO MISTRZÓW - PULS: the kick drums' map of a track (owner 8.12.2026 21:12: "Tu masz muzykę, którą musimy dać do
pulsa"): the light show (BraxChampionsPulsSwiatla) runs on the music's beat - its map of kick drum times, as the set
from R1's balcony has (uderzenia.json: {"bpm": ..., "uderzenia": [t0, t1, ...]} in seconds from the track's start).

    python3 mapa_uderzen.py UTWÓR.mp3 WYJŚCIE.json

How: the track decoded to mono 11 025 Hz (ffmpeg), its bass band (40-160 Hz, where the kick is) as a log-energy
envelope every 128 samples (11.6 ms), its rises as the onset strength; the tempo from the onset strength's
autocorrelation (100-170 BPM, the octave above preferred for fast electro); the beats by dynamic programming (Ellis 2007:
each beat on a strong onset, the next one a period later within +-12 %, so a DJ set's slow tempo changes are followed);
each beat moved onto its onset peak within +-35 ms; the map's tempo a straight line through all its beats.
Deterministic, no network. (8.12, checked: the onset strength on the beats ~5x a random place's, the off-beat's 0.3-0.9.)"""
import json
import subprocess
import sys

import numpy as np
from scipy.signal import butter, sosfiltfilt

SR, HOP = 11025, 128


def dekoduj(sciezka):
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", sciezka, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True)
    return np.frombuffer(r.stdout, dtype=np.float32)


def onset(x):
    sos = butter(4, [40, 160], btype="band", fs=SR, output="sos")
    b = sosfiltfilt(sos, x.astype(np.float64))
    n = len(b) // HOP
    e = np.sqrt(np.mean(b[:n * HOP].reshape(n, HOP) ** 2, axis=1) + 1e-12)
    le = np.log(e + 1e-4)
    d = np.maximum(0.0, np.diff(le, prepend=le[0]))
    # remove the slow level (a moving mean of 1 s), normalise
    k = int(SR / HOP)
    sr = np.convolve(d, np.ones(k) / k, mode="same")
    o = np.maximum(0.0, d - sr)
    return o / (o.std() + 1e-9)


def tempo(o):
    fps = SR / HOP
    best, bestv = 120.0, -1.0
    oc = o - o.mean()
    # autocorrelation over the whole track (FFT)
    n = 1 << int(np.ceil(np.log2(2 * len(oc))))
    f = np.fft.rfft(oc, n)
    ac = np.fft.irfft(f * np.conj(f), n)[:len(oc)]
    for bpm in np.arange(100.0, 170.0, .05):
        lag = 60.0 * fps / bpm
        i = int(lag); fr = lag - i
        v = (1 - fr) * ac[i] + fr * ac[i + 1]
        if v > bestv: bestv, best = v, bpm
    return float(best)


def bity(o, bpm):
    fps = SR / HOP
    p = 60.0 * fps / bpm
    lo, hi = int(np.floor(p * .88)), int(np.ceil(p * 1.12))
    n = len(o)
    score = o.copy(); back = np.full(n, -1)
    lags = np.arange(lo, hi + 1)
    kara = -6.0 * (np.log(lags / p)) ** 2 * 40.0
    for t in range(hi, n):
        c = score[t - lags] + kara
        j = int(np.argmax(c))
        if c[j] > 0:
            score[t] += c[j]; back[t] = t - lags[j]
    # the last beat: the best score in the last period
    t = n - hi + int(np.argmax(score[n - hi:]))
    out = []
    while t >= 0:
        out.append(t); t = back[t]
    out = np.array(out[::-1], dtype=float)
    # onto the onset peak within +-35 ms
    w = int(.035 * fps)
    for i, b in enumerate(out):
        a, z = max(0, int(b) - w), min(n, int(b) + w + 1)
        out[i] = a + int(np.argmax(o[a:z]))
    return out / fps


def main(wej, wyj):
    x = dekoduj(wej)
    o = onset(x)
    bpm = tempo(o)
    t = bity(o, bpm)
    d = np.diff(t)
    bpm_med = 60.0 / float(np.polyfit(np.arange(len(t)), t, 1)[0])      # the tempo over the whole track (a fit: below the frame's 11.6 ms)
    with open(wyj, "w", encoding="utf-8") as f:
        json.dump({"bpm": round(bpm_med, 2), "uderzenia": [round(float(v), 3) for v in t]}, f, separators=(",", ":"))
    print("MAPA %s: %.1f s, bpm %.2f (autokorelacja %.2f), uderzeń %d, odstęp med %.3f s (p5 %.3f, p95 %.3f)" % (
        wej, len(x) / SR, bpm_med, bpm, len(t), float(np.median(d)), float(np.percentile(d, 5)), float(np.percentile(d, 95))))


if __name__ == "__main__":
    if len(sys.argv) != 3: raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2])
