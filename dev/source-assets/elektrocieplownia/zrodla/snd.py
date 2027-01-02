"""Synthesised sounds, 48 kHz 16-bit mono. Loops are built in the frequency domain, so they are periodic and loop without a click."""
import numpy as np, wave, os
SR = 48000; OUT = '/home/claude/work/Assets/Elektrocieplownia/Audio'; os.makedirs(OUT, exist_ok=True)
R = np.random.default_rng(5)
def save(n, x, peak=.8):
    x = x - (x.mean() if n.startswith('petla') else 0); x = x / (np.abs(x).max() + 1e-9) * peak
    w = wave.open(f'{OUT}/{n}.wav', 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes()); w.close()
def noise(N, shape):
    """periodic noise with spectrum shape(f)"""
    f = np.fft.rfftfreq(N, 1 / SR); x = np.fft.irfft(shape(np.maximum(f, 1)) * np.exp(2j * np.pi * R.random(len(f))), N); return x / x.std()
def band(lo, hi, s=1.): return lambda f: 1 / (1 + (lo / f) ** 4) / (1 + (f / hi) ** 4) * f ** -s
def lfo(N, k, d): t = np.arange(N) / N; return 1 + d * sum(np.sin(2 * np.pi * (q * t + R.random())) / (i + 1) for i, q in enumerate(k))
def tones(N, L):
    """(freq, amp) snapped to whole cycles in the loop"""
    t = np.arange(N) / N; T = N / SR; return sum(a * np.sin(2 * np.pi * (round(f * T) * t + R.random())) for f, a in L)
def env(n, a, d): t = np.arange(n) / SR; return np.minimum(1, t / a) * np.exp(-t / d)

N = SR * 10
save('petla_transformator', tones(N, [(100, 1), (200, .55), (300, .32), (400, .2), (500, .1), (600, .12), (800, .05)]) * lfo(N, (1, 3), .06) + .05 * noise(N, band(60, 900, .5)), .5)
save('petla_maszynownia', (tones(N, [(50, .9), (100, .6), (150, .4), (200, .22), (1480, .05), (1487, .05), (2960, .025)]) * lfo(N, (2, 5), .1) + .75 * noise(N, band(40, 500, .9)) + .22 * noise(N, band(700, 5000, .4))), .7)
save('petla_syk_pary', noise(N, band(1800, 9000, .25)) * lfo(N, (3, 7, 13, 29), .18) + .35 * noise(N, band(300, 1500, .5)), .7)
save('petla_chlodnia_woda', noise(N, band(350, 4200, .6)) * lfo(N, (1, 4), .05) + .5 * noise(N, band(60, 300, .8)), .6)
M = SR * 16; g = lfo(M, (1, 2, 3, 5), .32)
save('petla_wiatr', noise(M, band(90, 420, .9)) * np.clip(g, .15, None) + .30 * noise(M, band(500, 1100, .5)) * np.clip(g, 0, None) ** 3, .7)
H = SR * 12
save('petla_komin_para', noise(H, band(55, 700, .8)) * lfo(H, (2, 5, 11), .12) + .15 * noise(H, band(900, 4000, .5)), .7)
# valve: three squeaky turns, then the flow opens
n = int(SR * 2.4); x = np.zeros(n)
for k, t0 in enumerate((.05, .62, 1.15)):
    m = int(SR * .42); t = np.arange(m) / SR; f = 620 + 170 * np.sin(2 * np.pi * 2.1 * t + k) + 35 * k; ph = 2 * np.pi * np.cumsum(f) / SR
    s = (np.sin(ph) + .5 * np.sin(2.01 * ph) + .3 * np.sin(3.98 * ph)) * np.sin(np.pi * t / t[-1]) ** .7 * (.6 + .4 * np.sign(np.sin(2 * np.pi * 47 * t))); i = int(t0 * SR); x[i:i + m] += .45 * s + .12 * R.standard_normal(m) * np.sin(np.pi * t / t[-1])
h = noise(n, band(1500, 9000, .25)); x += .35 * h * np.clip((np.arange(n) / SR - 1.2) / .8, 0, 1) ** 2 * np.clip((2.4 - np.arange(n) / SR) / .3, 0, 1); save('zawor', x)
# breaker: metal slam + mains hum winding down
n = int(SR * 2.8); t = np.arange(n) / SR
slam = sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t / d) for f, a, d in ((62, 1.2, .22), (143, .7, .14), (391, .35, .09), (917, .25, .06), (2210, .14, .035))) + .9 * R.standard_normal(n) * np.exp(-t / .012)
ph = 2 * np.pi * np.cumsum(100 * np.exp(-t / 1.1)) / SR; save('zasilanie_wylacz', slam + .33 * (np.sin(ph) + .5 * np.sin(2 * ph) + .25 * np.sin(3 * ph)) * np.exp(-t / .8))
ph = 2 * np.pi * np.cumsum(100 * (1 - np.exp(-t / .45))) / SR; save('zasilanie_wlacz', .8 * slam + .33 * (np.sin(ph) + .5 * np.sin(2 * ph) + .25 * np.sin(3 * ph)) * (1 - np.exp(-t / .4)) * np.clip((2.8 - t) / .9, 0, 1))
# siren: slow industrial wail, 6 s periodic
n = SR * 6; t = np.arange(n) / SR; f = 430 + 190 * (.5 - .5 * np.cos(2 * np.pi * t / 6)); f *= round(f.sum() / SR) / (f.sum() / SR); ph = 2 * np.pi * np.cumsum(f) / SR
y = np.tanh(2.2 * (np.sin(ph) + .4 * np.sin(2 * ph) + .25 * np.sin(3 * ph))); d = int(.19 * SR); save('petla_syrena', y + .35 * np.roll(y, d) + .18 * np.roll(y, int(.43 * SR)), .7)
t = np.arange(int(SR * .9)) / SR; save('cel_zaliczony', sum(np.where(t >= s, np.sin(2 * np.pi * f * (t - s)) * np.exp(-np.clip(t - s, 0, None) / .22) * np.clip((t - s) / .004, 0, 1), 0) for s, f in ((0, 659.3), (.13, 880), (.26, 1318.5))), .55)
for k in range(4):
    n = int(SR * .34); t = np.arange(n) / SR; b = noise(n, band(140 + 20 * k, 1700, .7)); g = noise(n, band(2200, 7000, .2)); hit = lambda t0, a, q: np.where(t >= t0, np.clip((t - t0) / a, 0, 1) * np.exp(-np.clip(t - t0 - a, 0, None) / q), 0)
    save(f'krok_{k + 1}', b * hit(.0, .004, .030) + .55 * b * hit(.085 + .008 * k, .006, .035) + .16 * g * hit(.03, .02, .05) + .6 * np.sin(2 * np.pi * (82 + 5 * k) * t) * hit(0, .003, .03), .6)
# ---- lorry
def engine(rpm, dur, rough, top):
    n = int(SR * dur); f0 = rpm / 120; L = [(f0 * k, (1.0 if k % 6 == 0 else .42 if k % 3 == 0 else .15) / (1 + (f0 * k / top) ** 1.6)) for k in range(1, 90)]
    x = tones(n, L) * lfo(n, (int(dur * 1.3) + 1, int(dur * 3) + 1), rough); pulse = np.clip(np.sin(2 * np.pi * round(f0 * 6 * dur) * np.arange(n) / n), 0, 1) ** 3
    return np.tanh(x / x.std() * .8) + .16 * noise(n, band(700, 5200, .5)) * (.35 + pulse) + .25 * noise(n, band(50, 260, .7))
save('petla_silnik_jalowy', engine(600, 8, .05, 150), .7); save('petla_silnik_jazda', engine(1350, 8, .03, 330), .75)
n = SR * 8; save('petla_toczenie', noise(n, band(90, 1300, .6)) * lfo(n, (3, 8, 17), .15) + .25 * noise(n, band(2000, 6000, .3)) * np.clip(lfo(n, (23, 41, 67), .5), 0, None), .6)
n = SR; t = np.arange(n) / SR; g = np.clip(np.minimum(t / .008, (.5 - t) / .008), 0, 1); save('petla_cofanie', (np.sin(2 * np.pi * 1180 * t) + .35 * np.sin(2 * np.pi * 2360 * t) + .2 * np.sin(2 * np.pi * 3540 * t)) * g, .5)
n = SR * 6; save('petla_hydraulika', tones(n, [(212, .8), (424, .6), (636, .5), (848, .28), (1272, .2), (1908, .12)]) * lfo(n, (2, 5), .08) + .35 * noise(n, band(900, 5000, .4)), .6)
n = SR * 8; x = noise(n, band(120, 2400, .7)) * np.clip(lfo(n, (5, 11, 19, 31), .35), .1, None) + .5 * noise(n, band(2200, 8000, .3)) * np.clip(lfo(n, (13, 29, 47), .6), 0, None)
for _ in range(420):   # single lumps hitting steel and each other
    i = int(R.integers(n)); m = int(SR * .05); q = np.arange(m) / SR; f = R.uniform(260, 1500); k = R.uniform(.5, 2.6) * np.sin(2 * np.pi * f * q) * np.exp(-q / R.uniform(.004, .014)); x[(i + np.arange(m)) % n] += k
save('petla_wysyp', x, .8)
n = int(SR * 1.5); t = np.arange(n) / SR; save('hamulec_powietrze', noise(n, band(1500, 9500, .15)) * (np.clip(t / .01, 0, 1) * np.exp(-t / .30) + .25 * np.exp(-((t - .75) / .05) ** 2)) + .5 * noise(n, band(200, 900, .5)) * np.exp(-t / .05), .8)
n = int(SR * 1.3); t = np.arange(n) / SR; g = np.clip(t / .03, 0, 1) * np.clip((1.3 - t) / .12, 0, 1); x = sum(a * np.sin(2 * np.pi * f * k * t) / k for f, a in ((233, 1), (294, .8), (349, .6)) for k in range(1, 9)); save('klakson', np.tanh(x * .9) * g, .8)
n = int(SR * 1.4); t = np.arange(n) / SR; save('klapa', sum(a * np.sin(2 * np.pi * f * t + f) * np.exp(-t / d) for f, a, d in ((74, 1.3, .2), (187, .9, .3), (413, .55, .38), (761, .4, .3), (1290, .28, .2), (2470, .15, .1))) + 1.1 * R.standard_normal(n) * np.exp(-t / .008) + .6 * np.where(t > .16, np.sin(2 * np.pi * 210 * t) * np.exp(-np.clip(t - .16, 0, None) / .12), 0), .85)
if __name__ == '__main__':
    for f in sorted(os.listdir(OUT)):
        if not f.endswith('.wav'): continue
        w = wave.open(f'{OUT}/{f}'); x = np.frombuffer(w.readframes(w.getnframes()), '<i2') / 32768; j = abs(x[0] - x[-1]); typ = np.percentile(np.abs(np.diff(x)), 99)
        print(f'{f:28s} {len(x) / SR:5.2f} s  rms {x.std():.3f}  peak {np.abs(x).max():.2f}' + (f'  szew {j:.4f} / typowy skok {typ:.4f} {"OK" if j <= typ * 2 else "KLIK"}' if f.startswith('petla') else ''))

# ---- cab: door latch, door slam, indicator relay, starter, wipers
n = int(SR * .55); t = np.arange(n) / SR; clk = lambda s, f, d_, a=1.: a * np.where(t >= s, (np.sin(2 * np.pi * f * (t - s)) + .5 * np.sin(2 * np.pi * f * 2.7 * (t - s)) + .7 * R.standard_normal(n)) * np.exp(-np.clip(t - s, 0, None) / d_), 0)
save('drzwi_otworz', clk(.01, 620, .012) + clk(.07, 340, .020, .8) + .25 * noise(n, band(300, 1800, .6)) * np.clip((t - .09) / .1, 0, 1) * np.exp(-np.clip(t - .2, 0, None) / .09), .6)
n = int(SR * .7); t = np.arange(n) / SR; save('drzwi_zamknij', 1.5 * np.sin(2 * np.pi * 68 * t) * np.exp(-t / .07) + .8 * np.sin(2 * np.pi * 145 * t) * np.exp(-t / .05) + .5 * np.sin(2 * np.pi * 390 * t) * np.exp(-t / .03) + 1.2 * R.standard_normal(n) * np.exp(-t / .006) + .35 * np.where(t > .035, np.sin(2 * np.pi * 900 * t) * np.exp(-np.clip(t - .035, 0, None) / .012), 0), .85)
n = int(SR * .74); t = np.arange(n) / SR; save('petla_kierunkowskaz', sum(a * np.where(t >= s, (np.sin(2 * np.pi * f * (t - s)) + .6 * R.standard_normal(n)) * np.exp(-np.clip(t - s, 0, None) / .006), 0) for s, f, a in ((.002, 2100, 1), (.372, 1550, .8))), .45)
n = int(SR * 2.0); t = np.arange(n) / SR; cr = np.clip(t / .03, 0, 1) * np.clip((1.15 - t) / .1, 0, 1); p = 1 + .35 * np.sin(2 * np.pi * 7.5 * t); ph = 2 * np.pi * np.cumsum(210 * p) / SR; fire = np.clip((t - .95) / .15, 0, 1) * np.clip((2.0 - t) / .5, 0, 1)
save('rozruch', cr * (.6 * np.sin(ph) + .3 * np.sin(2 * ph) + .5 * noise(n, band(150, 2200, .5)) * p) + fire * (1.1 * np.sin(2 * np.pi * 33 * t) + .8 * np.sin(2 * np.pi * 66 * t + .4) + .8 * noise(n, band(50, 700, .8))), .8)
n = int(SR * 1.5); t = np.arange(n) / SR; sw = np.sin(np.pi * np.clip(t / .68, 0, 1)) ** .6 * (t < .68) + np.sin(np.pi * np.clip((t - .75) / .68, 0, 1)) ** .6 * (t > .75) * (t < 1.43); save('petla_wycieraczki', sw * (.8 * noise(n, band(250, 1600, .6)) + .12 * noise(n, band(1800, 4200, .2))) + .5 * (np.exp(-((t - .70) / .012) ** 2) + np.exp(-((t - 1.46) / .012) ** 2)) * noise(n, band(80, 600, .5)), .4)
n = SR; t = np.arange(n) / SR; save('petla_klakson', np.tanh(sum(a * np.sin(2 * np.pi * f * k * t) / k for f, a in ((233, 1), (294, .8), (349, .6)) for k in range(1, 9)) * .9), .8)
