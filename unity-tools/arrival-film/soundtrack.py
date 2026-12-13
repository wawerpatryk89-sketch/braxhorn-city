"""Original, deterministic film sound design; no third-party recordings/music.

Timeline matches ArrivalDirector. Engine, air brakes, gate motor, pneumatic
door, fabric/luggage and footsteps are synthesized separately then mixed.
"""
from pathlib import Path
import json
import wave
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "arrival-render"
RATE = 48000
DURATION = 60
RNG = np.random.default_rng(13122026)
MIX = np.zeros((RATE * DURATION, 2), dtype=np.float32)
EVENTS = []


def envelope(n, attack=.025, release=.06):
    e = np.ones(n, dtype=np.float32)
    a = min(n, max(1, int(attack * RATE)))
    r = min(n, max(1, int(release * RATE)))
    e[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    e[-r:] *= np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    return e


def noise(n, low=70, high=5000, power=.5):
    f = np.fft.rfftfreq(n, 1 / RATE)
    shape = (1 - np.exp(-(f / low) ** 4)) * np.exp(-(f / high) ** 4)
    shape /= np.maximum(f, low) ** power
    phase = RNG.uniform(-np.pi, np.pi, len(f))
    a = np.fft.irfft(shape * np.exp(1j * phase), n=n)
    a /= max(np.sqrt(np.mean(a * a)), 1e-8)
    return a.astype(np.float32)


def add(start, signal, gain=.1, pan=0, label=None):
    first = int(round(start * RATE))
    end = min(len(MIX), first + len(signal))
    if first < 0 or end <= first:
        raise ValueError("Invalid sound event")
    a = np.asarray(signal[:end-first], dtype=np.float32) * gain
    MIX[first:end, 0] += a * np.sqrt((1-pan) / 2)
    MIX[first:end, 1] += a * np.sqrt((1+pan) / 2)
    if label:
        EVENTS.append({"start": start, "end": end/RATE, "sound": label})


def hiss(start, seconds, gain, label, pan=0):
    n = int(seconds * RATE)
    a = noise(n, 700, 7000, .15) * envelope(n, .03, seconds*.75)
    add(start, a, gain, pan, label)


def impact(start, gain, pan=0, kind="footstep"):
    n = int(.23 * RATE)
    t = np.arange(n) / RATE
    freq = 78 + RNG.uniform(-12, 12)
    a = .72*np.sin(2*np.pi*freq*t)*np.exp(-t*24)
    a += .23*noise(n, 220, 3400)*np.exp(-t*35)
    a *= envelope(n, .002, .08)
    add(start, a, gain, pan, kind)


def main():
    OUT.mkdir(exist_ok=True)
    # Soft open-air wind, gently varying stereo, never louder than the action.
    n = RATE * DURATION
    t = np.arange(n) / RATE
    for pan in (-.75, .75):
        air = noise(n, 130, 3200, .75)
        air *= (.65 + .16*np.sin(t*.41 + pan)) * envelope(n, 2, 2)
        add(0, air, .009, pan, "quiet camp ambience")
    for start in (1.3, 5.3, 16.7, 22.4, 36.9, 54.5, 57.1):
        nt = int(.38*RATE)
        q = np.arange(nt) / RATE
        frequency = 2700 + 650*np.sin(q*10) + 120*np.sin(q*39)
        chirp = np.sin(2*np.pi*np.cumsum(frequency)/RATE)*envelope(nt,.03,.15)
        add(start,chirp,.008,float(RNG.uniform(-.8,.8)),"distant bird")
    # Four-stroke low engine harmonics. Pitch and load follow the bus route.
    speed = np.where(t < 7, np.clip(1-t/7,0,1), 0.0)
    drive = (t>=12)&(t<24)
    speed[drive] = np.sin(np.pi*(t[drive]-12)/12) ** .5
    fundamental = 27 + 19*speed
    phase = 2*np.pi*np.cumsum(fundamental)/RATE
    engine = np.zeros(n, dtype=np.float32)
    for k, level in ((1,.62),(2,.36),(3,.21),(4,.11),(6,.055),(8,.025)):
        engine += level*np.sin(k*phase + .08*np.sin(t*7.5))
    engine += .13*noise(n,45,2100,.55)
    load = .022 + .036*speed
    load[t>25] *= .65
    load[t>53] *= np.clip((55-t[t>53])/2,0,1)
    engine *= load * envelope(n,.6,1)
    add(0,engine,1,0,"bus approach, idle and entry")
    road = noise(n,180,2800,.7) * speed * .011 * envelope(n,.8,1)
    add(0,road,1,.15,"tyres on asphalt")
    hiss(6.65,.70,.035,"air brake at gate",-.15)
    hiss(23.72,.72,.035,"air brake in bus bay",.1)
    # Gate warning and electric sliding drive, exact 8–12 second interval.
    for start in (8.0,8.62,9.24):
        q=np.arange(int(.12*RATE))/RATE
        a=np.sin(2*np.pi*880*q)*envelope(len(q),.01,.035)
        add(start,a,.021,-.3,"gate signal")
    q=np.arange(4*RATE)/RATE
    motor=(.35*np.sin(2*np.pi*95*q)+.16*np.sin(2*np.pi*190*q)+.14*noise(len(q),150,1800))
    motor*=envelope(len(q),.2,.22)
    add(8,motor,.048,-.3,"sliding gate motor")
    impact(8.02,.028,-.3,"gate latch release")
    impact(11.98,.035,-.3,"gate stop")
    hiss(24.2,1.55,.032,"pneumatic front doors",.25)
    impact(25.75,.024,.25,"open door stop")
    # Eight staggered exits. Slightly different step timing avoids a march.
    for person in range(8):
        begin=26+person*2.5
        for step in range(13):
            when=begin+.36+step*.57+float(RNG.uniform(-.025,.025))
            gain=.023 if step<4 else .018
            impact(when,gain,.12+min(step/30,.43))
        hiss(begin+3.2,.35,.006,"duffel fabric",.25)
    # Original understated musical bed: warm sustained minor/add9 harmony.
    chords=((0,(110,164.8138,220,261.6256)),(15,(87.3071,130.8128,174.6141,220)),
            (30,(130.8128,195.9977,261.6256,293.6648)),(45,(110,164.8138,220,329.6276)))
    for start, notes in chords:
        length=min(17,DURATION-start)
        q=np.arange(int(length*RATE))/RATE
        pad=np.zeros(len(q),dtype=np.float32)
        for f in notes:
            pad+=(np.sin(2*np.pi*f*q)+.24*np.sin(2*np.pi*(f*1.003)*q)+.11*np.sin(2*np.pi*f*2*q))/len(notes)
        pad*=envelope(len(q),2.8,3.5)
        add(start,pad,.033,-.12,"original quiet music")
        # A subtle stereo reflection; its decay leaves the bus sounds clear.
        if start+.045+length<DURATION: add(start+.045,pad,.009,.65)
    MIX[:int(.7*RATE)] *= np.linspace(0,1,int(.7*RATE))[:,None]
    MIX[-2*RATE:] *= np.linspace(1,0,2*RATE)[:,None]
    peak=float(np.max(np.abs(MIX)))
    # Preserve headroom; final loudness normalization is part of MP4 encoding.
    if peak>.85: MIX[:]*=.85/peak
    pcm=np.int16(np.clip(MIX,-1,1)*32767)
    with wave.open(str(OUT/'arrival-soundtrack.wav'),'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(pcm.tobytes())
    receipt={'sample_rate':RATE,'channels':2,'seconds':DURATION,'source':'Original procedural sound design; no licensed recordings',
             'peak_before_master':peak,'events':EVENTS}
    (OUT/'soundtrack.json').write_text(json.dumps(receipt,indent=2),encoding='utf-8')
    print(f'ARRIVAL_AUDIO_PASS seconds={DURATION} events={len(EVENTS)} peak={peak:.3f}')


if __name__=='__main__': main()
