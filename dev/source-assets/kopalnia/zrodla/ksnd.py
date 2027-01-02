"""Dźwięki kopalni z prawdziwych nagrań CC0 (FSD50K / Freesound). Numery to identyfikatory nagrań na freesound.org."""
import numpy as np, scipy.io.wavfile as W, scipy.signal as sg, os
SR = 44100; SRC = '/home/claude/work/snd_src/wav/'; OUT = '/home/claude/work/Assets/Kopalnia/Audio/'; R = np.random.default_rng(5); os.makedirs(OUT, exist_ok=True)
def rd(i, a=0, b=None, rate=1.):
    sr, x = W.read(f'{SRC}{i}.wav'); x = x.astype(float) / 32768; x = x.mean(1) if x.ndim > 1 else x; x = x[int(a * sr):int(b * sr) if b else None]
    return sg.resample(x, int(len(x) / rate)) if rate != 1 else x
def flt(x, lo=None, hi=None):
    if lo: x = sg.sosfiltfilt(sg.butter(2, lo, 'high', fs=SR, output='sos'), x)
    if hi: x = sg.sosfiltfilt(sg.butter(2, hi, 'low', fs=SR, output='sos'), x)
    return x
def norm(x, r=.12): return x * r / (np.sqrt((x ** 2).mean()) + 1e-9)
def loop(x, dur, fade=1.2):
    """seamless loop: overlapping copies with equal-power crossfades, wrapped round the end"""
    n = int(dur * SR); f = min(int(fade * SR), len(x) // 3); o = np.zeros(n); w = np.ones(len(x)); t = np.linspace(0, np.pi / 2, f); w[:f] = np.sin(t); w[-f:] = np.cos(t); k = max(1, round(n / (len(x) - f))); st = n / k; L = len(x)
    if st > L - f: x = np.interp(np.linspace(0, L - 1, int(st + f)), np.arange(L), x); w = np.ones(len(x)); w[:f] = np.sin(t); w[-f:] = np.cos(t)
    else: x = x[:int(st + f)]; w = np.ones(len(x)); w[:f] = np.sin(t); w[-f:] = np.cos(t)
    for i in range(k): idx = (int(i * st) + np.arange(len(x))) % n; np.add.at(o, idx, x * w)
    return o
def save(n, x, pk=.85):
    x = x - x.mean(); m = np.abs(x).max(); lim = np.quantile(np.abs(x), .9995); x = np.tanh(x / lim * .9) / np.tanh(.9) * pk if m > 1.6 * lim else x / m * pk; W.write(OUT + n + '.wav', SR, (np.clip(x, -1, 1) * 32767).astype(np.int16)); print(n, round(len(x) / SR, 2), 'rms %.3f' % np.sqrt((x ** 2).mean()), 'szew %.4f' % abs(x[0] - x[-1]))
rocks = np.concatenate([flt(rd(204110), 150), flt(rd(386145), 120)]); cuts = [i for i in range(0, len(rocks) - 9000, 1500) if np.sqrt((rocks[i:i + 4000] ** 2).mean()) > .03]
def pour(dur, rate, wrap=True):
    """coal: many short grains of recorded stones shaken in a bucket and shovelled coal"""
    n = int(dur * SR); o = np.zeros(n + 12000)
    for _ in range(int(dur * rate)):
        i = cuts[R.integers(len(cuts))]; L = int(R.uniform(1500, 7000)); g = rocks[i:i + L] * np.hanning(L) ** .5; q = R.uniform(.55, 1.05); g = np.interp(np.arange(0, L - 1, q), np.arange(L), g) * R.uniform(.2, 1) ** 2; p = R.integers(n); g = g[:12000]; o[p:p + len(g)] += g
    if wrap: o[:12000] += o[n:]
    return flt(o[:n], 60, 7000)
def clang(i, a=0, b=None, lo=90, hi=6000, rate=.8): x = flt(rd(i, a, b, rate), lo, hi); x[-400:] *= np.linspace(1, 0, 400); return x
def mix(n, *p):
    o = np.zeros(int(n * SR))
    for t, x, g in p: i = int(t * SR); x = x[:len(o) - i]; o[i:i + len(x)] += x / (np.abs(x).max() + 1e-9) * g
    return o
def tail(x, s=.5, g=.35):
    """short reverberation of a rock gallery"""
    n = int(s * 3 * SR); ir = R.normal(size=n) * np.exp(-np.arange(n) / SR / s * 3); ir = flt(ir, 120, 3200); ir /= np.sqrt((ir ** 2).sum()); w = sg.fftconvolve(np.concatenate([x, np.zeros(n)]), ir)[:len(x) + n]; return np.concatenate([x, np.zeros(n)]) + w * g
save('petla_tasma', norm(loop(flt(rd(232882), 45, 5200), 12)) + norm(loop(flt(rd(398675, 0, 8.5), 30, 900), 12), .07) + norm(loop(flt(rd(395042, rate=.9), 300, 4200), 12, .4), .018))
save('petla_wentylator', norm(loop(rd(241701, rate=.9), 14)) + norm(loop(flt(rd(372548, rate=.8), 60), 14), .08))
save('petla_maszyna_wyciagowa', norm(loop(flt(rd(398675, 0, 8.8, 1.25), 40, 3500), 7)) + norm(loop(flt(rd(340657, .1, 1.7, .75), 80, 3000), 7, .5), .05))
save('petla_kolejka', norm(loop(flt(rd(346957, .4, 9.2, .8), 50, 3800), 10)) + norm(loop(flt(rd(341275, 5, 8.6, .9), 40, 1600), 10, 1.), .07))
save('petla_krople', norm(loop(rd(392668, .2, 19.4), 18), .05) + np.pad(tail(rd(249806), .9, .8) * .6, (int(2 * SR), 0))[:18 * SR][:18 * SR] if False else loop(rd(392668, .2, 19.4), 18), .5)
save('petla_las', loop(flt(rd(405140, .3, 19.3), 60), 18), .5)
save('petla_sypanie', pour(6, 130))
save('mlot_pneumatyczny', tail(flt(rd(273697, 0, 6.4), 60, 5200), .35, .5)[:int(7 * SR)])
e = lambda n, a, b: np.interp(np.arange(n) / n, [0, a, b, 1], [0, 1, .5, 0])
p = pour(4.2, 120, False); save('wozek_wysyp', tail(mix(4.4, (0, clang(386218), .5), (.35, p * e(len(p), .12, .6), .9), (3.2, clang(386213), .35)), .4, .35))
p = pour(2.6, 110, False); save('wozek_zaladunek', tail(mix(3, (0, p * e(len(p), .15, .7), .9), (.1, clang(340574), .25)), .4, .35))
save('szarpniecie', tail(mix(1.1, (0, clang(386218, rate=.7), .8), (.16, clang(386213, rate=.75), .4), (.33, clang(386218, rate=.9), .35)), .35, .35))
save('zasuwa', mix(2.2, (0, clang(340574, rate=.6, hi=3500), .8), (.9, clang(386218, rate=.55), .6)))
save('brama_otworz', tail(mix(2.6, (0, flt(rd(399453, 0, 2.2), 120, 5000) * np.linspace(1, .2, int(2.2 * SR))[:len(rd(399453, 0, 2.2))], .6), (2.0, clang(386213, rate=.7), .6)), .3, .2))
save('brama_zamknij', tail(mix(2.6, (0, flt(rd(399453, .8, 3.0), 120, 5000) * np.linspace(.4, 1, len(rd(399453, .8, 3.0))), .5), (1.9, clang(386218, rate=.6), .9)), .3, .25))
b = rd(353232, .2, 2.7); save('dzwonek', b * np.interp(np.arange(len(b)), [0, 30, len(b) - 9000, len(b)], [0, 1, 1, 0]))
b = rd(323238, .1, 1.5); save('dzwonek_ciagly', b * np.interp(np.arange(len(b)), [0, 200, len(b) - 3000, len(b)], [0, 1, 1, 0]), .7)
save('wentylator_stop', flt(rd(395881, 5.5, 13), 40) * np.interp(np.arange(int(7.5 * SR)), [0, 2000, 7.2 * SR, 7.5 * SR], [0, 1, 1, 0])[:len(rd(395881, 5.5, 13))], .8)
# misja
b = flt(rd(405320, 0, 1.6), 200); save('papier', b * np.interp(np.arange(len(b)), [0, 300, len(b) - 9000, len(b)], [0, 1, 1, 0]), .7)
save('skrzynia_otworz', tail(mix(3.2, (0, clang(340574, rate=.9), .35), (.25, flt(rd(402464, .6, 3., .9), 70, 6000), .9), (2.3, clang(386218, rate=.6, hi=2500), .25)), .3, .25))
r = flt(rd(399326, 4.4, 11.4, .8), 25, 1800); p = pour(5, 26, False); save('wstrzas', mix(8.6, (0, r * np.interp(np.arange(len(r)) / len(r), [0, .05, .7, 1], [0, 1, .7, 0]), 1.), (.5, p * e(len(p), .2, .6), .35)))
x = flt(rd(367622, 0, 5, .72), 25, 5000); r = flt(rd(399326, 4.4, 20, .8), 25, 900); save('wybuch', tail(mix(15, (0, x, 1.), (.12, flt(rd(132929, 0, 2.5, .6), 30, 2500), .6), (.5, r * np.interp(np.arange(len(r)) / len(r), [0, .05, .5, 1], [0, 1, .6, 0]), .6), (1.2, pour(5, 60, False) * e(int(5 * SR), .1, .5), .3)), .9, .3)[:17 * SR], .95)
