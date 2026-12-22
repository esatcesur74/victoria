"""Music and effects of the game that are made from nothing but arithmetic.
blender -b --python tools/audio/compose.py -- game/Audio [name ...]
Oud: plucked string (Karplus-Strong) through a wooden body. Ney: harmonics and breath. Frame drum: two modes and a slap.
"""
import sys, os, numpy as np, aud
R = 44100
args = sys.argv[sys.argv.index('--') + 1:]
out, only = os.path.abspath(args[0]), args[1:]
rng = np.random.default_rng(1600)

def fft_filter(x, shape):
    f = np.fft.rfftfreq(len(x), 1 / R)
    return np.fft.irfft(np.fft.rfft(x) * shape(f), len(x))
def band(lo, hi, soft=.25):
    return lambda f: 1 / (1 + (lo / np.maximum(f, 1)) ** (2 / soft)) / (1 + (f / hi) ** (2 / soft))
def convolve(x, ir):
    n = len(x) + len(ir)
    return np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(ir, n), n)[:len(x)]

# ---------- instruments ----------
def body():
    t = np.arange(int(.16 * R)) / R
    ir = np.zeros_like(t); ir[0] = 1
    for f, a, d in ((104, .055, .050), (172, .050, .040), (238, .034, .032), (355, .026, .022), (520, .018, .015), (890, .010, .010)):
        ir += a * np.sin(2 * np.pi * f * t) * np.exp(-t / d)
    return ir
BODY = body()

def pluck(freq, length, vel=1., bright=.55, ring=1.):
    """One stroke of the risha on a double course."""
    n = int(length * R)
    total = np.zeros(n)
    for course, detune in ((0, 0.), (1, rng.uniform(-3.5, 3.5))):
        f = freq * 2 ** (detune / 1200)
        period = max(2, int(R / f - .5))
        real = R / (period + .5)
        m = int(n * f / real) + period + 4
        burst = rng.uniform(-1, 1, period)
        # A softer stroke has fewer high partials; the plucking point takes some of them away.
        k = np.fft.rfftfreq(period); burst = np.fft.irfft(np.fft.rfft(burst) * np.exp(-k * (9 - 7 * bright * (.6 + .4 * vel))), period)
        at = max(1, int(period * .14)); burst = burst - .85 * np.roll(burst, at)
        burst /= np.abs(burst).max() + 1e-9
        loss = .5 ** (1 / (real * (.16 + 62 / f) * ring))
        blocks = [burst]
        last = 0.
        for _ in range(m // period + 1):
            p = blocks[-1]
            q = np.empty(period); q[0] = .5 * (p[0] + last); q[1:] = .5 * (p[1:] + p[:-1]); last = p[-1]
            blocks.append(q * loss)
        s = np.concatenate(blocks)
        s = np.interp(np.arange(n) * f / real, np.arange(len(s)), s)
        lag = int(course * .004 * R)
        total[lag:] += s[:n - lag] * (1 - .25 * course)
    tail = min(n, int(.03 * R)); total[-tail:] *= np.linspace(1, 0, tail)
    return total * vel * .5

def ney(freqs, times, length, vel=1., breath=.10):
    """A line in one breath: pitch glides between the notes."""
    n = int(length * R); t = np.arange(n) / R
    logf = np.zeros(n); v = np.log2(np.array(freqs))
    logf[:] = v[0]
    for i in range(1, len(v)):
        glide = .055; a = times[i]
        logf += (v[i] - v[i - 1]) / (1 + np.exp(-(t - a) / glide * 5))
    since = np.zeros(n)
    for a in times: since = np.where(t >= a, t - a, since)
    depth = np.clip((since - .30) / .5, 0, 1) * .0085
    vib = np.sin(2 * np.pi * np.cumsum(4.6 + .5 * np.sin(2 * np.pi * .3 * t)) / R)
    logf += depth * vib
    f = 2 ** logf; phase = 2 * np.pi * np.cumsum(f) / R
    env = np.clip(t / .11, 0, 1) ** 1.4 * np.clip((length - t) / .20, 0, 1)
    env *= 1 - .16 * np.exp(-since / .05) * (since < t)
    env *= 1 + .12 * depth / .0085 * vib
    s = np.zeros(n)
    for k, a in ((1, 1.), (2, .42), (3, .30), (4, .09), (5, .07), (6, .02)): s += a * env ** (1 + .35 * k) * np.sin(k * phase + k * .7)
    air = fft_filter(rng.standard_normal(n), band(500, 5200)) * breath
    puff = np.zeros(n)
    for a in times: puff += np.where(t >= a, np.exp(-(t - a) / .035), 0)
    tone = np.interp(f, (250, 1100), (1.1, .7))
    return (s * .30 * tone + air * env * (.55 + .45 * np.sin(phase)) + air * puff * .5 * env ** .3) * vel

def dum(vel=1.):
    t = np.arange(int(.9 * R)) / R
    f = 74 + 34 * np.exp(-t / .03)
    s = np.sin(2 * np.pi * np.cumsum(f) / R) * np.exp(-t / .19) + .35 * np.sin(2 * np.pi * 163 * t) * np.exp(-t / .07)
    return (s + .25 * fft_filter(rng.standard_normal(len(t)), band(200, 1500)) * np.exp(-t / .012)) * .62 * vel
def tek(vel=1.):
    t = np.arange(int(.35 * R)) / R
    s = fft_filter(rng.standard_normal(len(t)), band(1500, 6500)) * np.exp(-t / .028) * .8
    s += .35 * np.sin(2 * np.pi * 420 * t) * np.exp(-t / .035) + .16 * np.sin(2 * np.pi * 690 * t) * np.exp(-t / .03)
    for k in range(5): # small cymbals of the frame drum
        s += .035 * np.sin(2 * np.pi * rng.uniform(5200, 9800) * t) * np.exp(-t / .07)
    return s * .42 * vel

# ---------- room ----------
def room(length=1.9):
    t = np.arange(int(length * R)) / R
    ear = []
    for _ in range(2):
        x = rng.standard_normal(len(t)) * np.exp(-t / (length * .19))
        x[:int(.012 * R)] = 0
        ear.append(fft_filter(x, band(180, 4200)) * .035)
    return ear

class Tape:
    def __init__(self, seconds): self.n = int(seconds * R); self.dry = np.zeros((self.n, 2)); self.wet = np.zeros(self.n)
    def put(self, s, at, pan=0., send=.3, gain=1.):
        i = max(0, int(at * R)); s = s[:max(0, self.n - i)] * gain
        a = (pan + 1) * np.pi / 4
        self.dry[i:i + len(s), 0] += s * np.cos(a); self.dry[i:i + len(s), 1] += s * np.sin(a)
        self.wet[i:i + len(s)] += s * send
    def finish(self, level=.062, peak=.78):
        x = self.dry.copy()
        for c, ir in enumerate(room()): x[:, c] += convolve(self.wet, ir)
        x *= level / np.sqrt((x.mean(1) ** 2).mean())
        x = np.tanh(x / peak) * peak
        fade = int(.05 * R); x[:fade] *= np.linspace(0, 1, fade)[:, None]
        tail = int(2.5 * R); x[-tail:] *= np.linspace(1, 0, tail)[:, None] ** 1.5
        return x

def save(name, x, bitrate=128000):
    if x.ndim == 1: x = x[:, None]
    path = os.path.join(out, name + '.ogg')
    aud.Sound.buffer(x.astype(np.float32), R).write(path, R, x.shape[1], aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, bitrate)
    print('WROTE %s %.1fs peak %.2f' % (name, len(x) / R, np.abs(x).max()))

# ---------- modes, in cents above the tonic; degree 8 is the octave ----------
USSAK = [0, 158, 294, 498, 702, 792, 996]
NIHAVEND = [0, 204, 294, 498, 702, 792, 1088]
HUSEYNI = [0, 170, 294, 498, 702, 882, 996]
def pitch(mode, tonic, degree):
    o, d = divmod(degree - 1, 7)
    return tonic * 2 ** (o + mode[d] / 1200)

def line(text):
    """'5:2 4 3:1.5 -:1' gives (degree or None, beats)."""
    r, last = [], 1.
    for w in text.split():
        d, _, l = w.partition(':')
        last = float(l) if l else 1.
        r.append((None if d == '-' else int(d), last))
    return r

def oud_line(tape, notes, start, beat, mode, tonic, vel=.8, pan=-.25, ornament=.25, send=.32):
    t = start
    for i, (d, l) in enumerate(notes):
        if d is not None:
            f = pitch(mode, tonic, d); at = t + rng.normal(0, .006)
            v = vel * rng.uniform(.82, 1.08) * (1.12 if abs((t - start) / beat % 4) < .01 else 1)
            if l >= 1.5 and rng.random() < ornament * 1.6: # tremolo on a held note
                k, step = 0, .098
                while k * step < l * beat - .05:
                    tape.put(pluck(f, .5, v * (.5 + .3 * np.sin(np.pi * k * step / (l * beat))), .5), at + k * step, pan, send); k += 1
            else:
                if rng.random() < ornament and l >= .5: # a quick note from above
                    tape.put(pluck(pitch(mode, tonic, d + 1), .12, v * .55), at - .062, pan, send)
                tape.put(pluck(f, max(.7, l * beat * 1.7), v), at, pan, send)
                if l >= 1 and rng.random() < .30: tape.put(pluck(f / 2, 1.2, v * .42, .35), at + .5 * beat, pan, send)
        t += l * beat
    return t

def ney_line(tape, notes, start, beat, mode, tonic, vel=.8, pan=.22, send=.6):
    t, phrase, begin = start, [], None
    def blow():
        if not phrase: return
        end = phrase[-1][1] + phrase[-1][2]
        tape.put(ney([p[0] for p in phrase], [p[1] - begin for p in phrase], end - begin + .1, vel * rng.uniform(.9, 1.05)), begin, pan, send)
    for d, l in notes:
        if d is None: blow(); phrase, begin = [], None
        else:
            if begin is None: begin = t
            phrase.append((pitch(mode, tonic, d), t, l * beat))
        t += l * beat
    blow()
    return t

def usul(tape, start, end, beat, cycle, strokes, vel=.5):
    t = start
    while t < end - .01:
        for at, kind, v in strokes:
            if t + at * beat >= end: break
            s = dum(v * rng.uniform(.85, 1.1)) if kind == 'd' else tek(v * rng.uniform(.75, 1.15))
            tape.put(s, t + at * beat + rng.normal(0, .004), .08 if kind == 'd' else .18, .25, vel)
        t += cycle * beat

def drone(tape, start, end, freq, beat, vel=.3):
    t, i = start, 0
    while t < end:
        tape.put(pluck(freq * (1, 1.5, 2, 1.5)[i % 4], beat * 3, vel * rng.uniform(.8, 1.1), .3), t, -.05, .4); t += beat; i += 1

# ---------- pieces ----------
def market():
    """Uşşak, düyek: the bazaar in the forenoon."""
    b, T = 60 / 108, 110.
    a1 = line('1:1 2:.5 3:.5 4:1 3:.5 2:.5 3:1 4:.5 5:.5 4:2 5:1 4:.5 3:.5 4:.5 3:.5 2:.5 3:.5 2:1.5 1:.5 1:2')
    a2 = line('5:1 6:.5 5:.5 4:1 5:.5 4:.5 3:1 4:.5 3:.5 2:2 4:.5 3:.5 2:.5 1:.5 2:.5 3:.5 2:.5 0:.5 1:2 -:2')
    c1 = line('8:1.5 7:.5 6:.5 5:.5 6:.5 7:.5 5:1 6:.5 5:.5 4:2 7:1 6:.5 5:.5 4:.5 5:.5 6:.5 4:.5 5:3 -:1')
    c2 = line('5:.5 6:.5 7:.5 8:.5 9:1 8:.5 7:.5 8:1 7:.5 6:.5 5:2 6:.5 5:.5 4:.5 3:.5 4:.5 3:.5 2:.5 3:.5 1:3 -:1')
    s = Tape(136); t = .4
    t = oud_line(s, line('1:2 4:1 5:3 4:.5 3:.5 4:.5 5:.5 6:1 5:3 4:.5 3:.5 2:.5 3:.5 2:1 1:4'), t, .62, USSAK, T, .7, ornament=.5)
    s0 = t
    def both(notes, oud=.8, wind=0., high=0.):
        nonlocal t
        e = oud_line(s, notes, t, b, USSAK, T * 2, oud)
        if high: oud_line(s, notes, t, b, USSAK, T, high, .3, .1)
        if wind: ney_line(s, notes, t, b, USSAK, T * 4, wind)
        t = e
    for part in (a1, a2, a1, a2): both(part, high=.35 if t > s0 + 15 else 0)
    for part in (c1, c2): both(part, .7, .55)
    for part in (a1, a2): both(part, .8, .5, .35)
    e = t; ney_line(s, line('8:3 7:.5 6:.5 7:1 5:3 -:1 6:1 5:.5 4:.5 5:1 4:.5 3:.5 2:2.5 -:.5'), t, b, USSAK, T * 4, .7)
    drone(s, t, t + 16 * b, T, b, .5); t += 16 * b
    for part in (c1, c2, a1, a2): both(part, .85, .5, .4)
    oud_line(s, line('1:1 2:.5 1:.5 0:.5 1:3'), t, b * 1.15, USSAK, T, .8)
    usul(s, s0, t, b, 4, ((0, 'd', .8), (.5, 't', .5), (1.5, 't', .75), (2, 'd', .95), (3, 't', .85), (3.5, 't', .3)), .42)
    save('music_market', Tape.finish(s)[:int((t + 6) * R)])

def roads():
    """Nihavend, slow three: ships at anchor in the roads."""
    b, T = 60 / 76, 98.
    v1 = line('5:2 4:1 3:2 2:1 1:2 2:.5 3:.5 2:3 3:2 4:1 5:2 6:1 5:3 -:3')
    v2 = line('8:2 7:1 8:1 9:1 8:1 6:2 5:1 6:3 5:1 4:1 3:1 4:1 3:1 2:1 1:3 -:3')
    v3 = line('10:2 9:1 8:2 7:1 8:1 6:1 5:1 6:3 4:2 5:.5 6:.5 5:1 3:1 2:1 1:4 -:2')
    s = Tape(150); t = .4
    def under(start, bars, seq):
        for i in range(bars):
            r = seq[i % len(seq)]
            for k, (d, v) in enumerate(((r - 7, .75), (r, .42), (r + 2, .46), (r + 4, .42), (r + 2, .4), (r + 4, .34))):
                s.put(pluck(pitch(NIHAVEND, T * 2, d), 2.4, v * rng.uniform(.85, 1.05), .32, 1.3), start + (i * 3 + k * .5) * b + rng.normal(0, .007), -.3 + .08 * k, .4)
    seq = (1, 1, 4, 1, 4, 1, 5, 1)
    under(t, 4, (1, 4, 5, 1)); t += 12 * b
    for part, vel in ((v1, .62), (v2, .7)):
        under(t, 8, seq); t = ney_line(s, part, t, b, NIHAVEND, T * 4, vel)
    under(t, 8, seq); e = oud_line(s, v1, t, b, NIHAVEND, T * 2, .8, .2, .4); t = e
    for part, vel in ((v3, .72), (v1, .6)):
        under(t, 8, seq); oud_line(s, part, t, b, NIHAVEND, T * 2, .4, .3, .3); t = ney_line(s, part, t, b, NIHAVEND, T * 4, vel)
    under(t, 2, (4, 1)); t += 6 * b
    usul(s, .4 + 36 * b, t - 8 * b, b, 3, ((0, 'd', .55), (1, 't', .3), (2, 't', .4)), .24)
    save('music_roads', Tape.finish(s)[:int((t + 4) * R)])

def vigil():
    """Hüseyni taksim for ney over a low string: late night."""
    T = 82.4; s = Tape(150); t = 1.
    phrases = ('5:3 6:.5 5:.5 4:.7 5:4', '5:.6 6:.6 7:.6 8:3.5 7:.5 6:.5 5:3', '8:.5 9:1.5 8:.6 7:.4 8:.4 7:.4 6:.5 5:4', '4:.5 5:.5 6:.4 5:.4 4:1.2 3:.5 4:.4 3:.4 2:3.5',
        '3:.5 4:.5 5:2.5 4:.4 3:.4 2:.6 1:5', '8:3 10:.8 9:.5 8:.5 9:.4 8:2.5', '7:.5 8:.5 7:.4 6:.4 5:2.8 6:.3 5:.3 4:.4 3:.4 4:3', '5:1 4:.5 3:.5 2:.8 3:.3 2:.3 1:6')
    for i, p in enumerate(phrases):
        begin = t; t = ney_line(s, line(p), t, 1.05, HUSEYNI, T * 4, .72, .1, .85)
        if i in (1, 3, 4, 6): t = oud_line(s, line(('5:.5 4:.5 3:.5 4:.5 5:2', '3:.4 2:.4 1:.4 2:.4 1:.4 0:.4 1:3', '1:.5 5:.5 8:1 7:.3 6:.3 5:2', '4:.4 3:.4 2:.4 3:.3 2:.3 1:3')[(1, 3, 4, 6).index(i)]), t + .5, .95, HUSEYNI, T * 2, .62, -.3, .5)
        t += 1.6
    k = .2
    while k < t: s.put(pluck(T * (1 if rng.random() < .7 else 1.5), 5, .42, .22, 1.8), k, -.1, .6); k += rng.uniform(3.2, 4.6)
    save('music_vigil', Tape.finish(s, .050)[:int((t + 4) * R)])

# ---------- effects ----------
def decay(n, d): return np.exp(-np.arange(n) / R / d)
def hammer():
    x = np.zeros(int(1.5 * R))
    for at, v in ((.0, .8), (.36, 1.), (.72, .9)):
        n = int(.35 * R); t = np.arange(n) / R; s = np.zeros(n)
        for f, a, d in ((410, 1, .035), (655, .7, .028), (1120, .5, .018), (2050, .25, .010)): s += a * np.sin(2 * np.pi * f * rng.uniform(.985, 1.015) * t) * np.exp(-t / d)
        s += fft_filter(rng.standard_normal(n), band(900, 6000)) * np.exp(-t / .006) * 1.2
        i = int(at * R); x[i:i + n] += s * v
    save('hammer', stereo(x, .5))
def stereo(x, peak, wet=.5):
    y = np.stack([x + wet * convolve(x, ir) for ir in room(1.0)], 1)
    n = int(.02 * R); y[-n:] *= np.linspace(1, 0, n)[:, None]
    return y * peak / np.abs(y).max()
def anvil():
    x = np.zeros(int(3.2 * R))
    for at, v in ((0, 1.), (.17, .35), (.62, .9), (.79, .3), (1.24, 1.), (1.41, .3)):
        n = int(.9 * R); t = np.arange(n) / R; s = np.zeros(n)
        for f, a, d in ((1480, .5, .20), (2790, .8, .16), (4130, .6, .10), (5960, .4, .06), (7700, .2, .04)): s += a * np.sin(2 * np.pi * f * t) * np.exp(-t / d)
        i = int(at * R); x[i:i + n] += s * v
    save('anvil', stereo(fft_filter(x, band(300, 5200)), .30, 1.2))
def hooves():
    x = np.zeros(int(5 * R)); t0 = .1; k = 0
    while t0 < 4.6:
        n = int(.12 * R); t = np.arange(n) / R; f = (610, 540, 660, 500)[k % 4]
        s = (np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 2.3 * t)) * np.exp(-t / .013) + fft_filter(rng.standard_normal(n), band(300, 2600)) * np.exp(-t / .009)
        i = int(t0 * R); x[i:i + n] += s * rng.uniform(.6, 1) * np.sin(np.pi * t0 / 4.8) ** .7
        t0 += (.15, .24, .15, .27)[k % 4] * rng.uniform(.95, 1.06); k += 1
    save('hooves', stereo(x, .40, .6))
def denied():
    n = int(.4 * R); t = np.arange(n) / R
    x = np.sin(2 * np.pi * (150 - 40 * t) * t) * np.exp(-t / .06) + .5 * np.sin(2 * np.pi * 262 * t) * np.exp(-t / .03) + .4 * fft_filter(rng.standard_normal(n), band(150, 1200)) * np.exp(-t / .015)
    i = int(.13 * R); y = x.copy(); y[i:] += .7 * x[:-i]
    save('denied', stereo(y, .42, .4))
def slip():
    """Cloth or paper sliding: the sound of a small change."""
    n = int(.24 * R); t = np.arange(n) / R
    x = fft_filter(rng.standard_normal(n), band(900, 5200)) * np.sin(np.pi * t / t[-1]) ** 2 * (1 + .5 * np.sin(2 * np.pi * 31 * t))
    save('slip', stereo(x, .20, .3))
def loop(x, seconds, cross=2.):
    """Folds the end over the beginning, so that the sound can go round."""
    n, c = int(seconds * R), int(cross * R); w = np.linspace(0, 1, c)[:, None]
    y = x[:n].copy(); y[:c] = y[:c] * np.sqrt(w) + x[n:n + c] * np.sqrt(1 - w); return y
def rain():
    n = int(32 * R); y = np.zeros((n, 2))
    for c in range(2):
        t = np.arange(n) / R
        y[:, c] = fft_filter(rng.standard_normal(n), band(700, 7500, .6)) * .16 * (1 + .18 * np.sin(2 * np.pi * t / 7.5 + c)) + fft_filter(rng.standard_normal(n), band(120, 500, .5)) * .10
    for _ in range(2600): # single drops on tiles and leaves
        i = rng.integers(0, n - 3000); k = rng.integers(500, 2400); f = rng.uniform(900, 4200); t = np.arange(k) / R
        s = np.sin(2 * np.pi * f * t * (1 + 3 * t)) * np.exp(-t / rng.uniform(.002, .008)) * rng.uniform(.03, .16); p = rng.uniform(.2, .8)
        y[i:i + k, 0] += s * p; y[i:i + k, 1] += s * (1 - p)
    y = loop(y, 30); save('rain', y * .045 / np.sqrt((y ** 2).mean()))
def lap():
    """Water slapping on stone piers, with timbers working now and then."""
    n = int(34 * R); y = np.zeros((n, 2)); t0 = 0.
    while t0 < 33:
        k = int(rng.uniform(.5, 1.3) * R); t = np.arange(k) / R; d = t / t[-1]
        s = fft_filter(rng.standard_normal(k), band(220, rng.uniform(900, 2200), .5)) * d ** .5 * (1 - d) ** 2.2 * 3
        for _ in range(rng.integers(2, 7)): # bubbles
            j = rng.integers(0, k - 2000); q = np.arange(1800) / R; f = rng.uniform(380, 1300)
            s[j:j + 1800] += .28 * np.sin(2 * np.pi * f * q * (1 + 5 * q)) * np.exp(-q / .010)
        i = min(int(t0 * R), n - k - 1); p = rng.uniform(.2, .8); v = rng.uniform(.35, 1)
        y[i:i + k, 0] += s * p * v; y[i:i + k, 1] += s * (1 - p) * v; t0 += rng.uniform(.18, .8)
    y = loop(y, 31); save('lap', np.tanh(y * .035 / np.sqrt((y ** 2).mean()) * 2) / 2)

for make in (market, roads, vigil, hammer, anvil, hooves, denied, slip, rain, lap):
    if not only or make.__name__ in only: make()
