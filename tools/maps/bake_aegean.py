"""Paints the provinces around Izmir for the closer map.

blender --background --factory-startup --python tools/maps/bake_aegean.py -- <out dir> [pixels per unit, 2.5]

Heights and sea floor come from game/Aegean.png (Mapzen Terrain Tiles, zoom 8). The provinces are read from
tools/maps/sanjaks_1600.png and cut along the real coast. Rivers follow the fall of the land, roads the easiest ground
between towns. Writes aegean.jpg (painted), aegean_realms.png (red province number, green water) and aegean.json.
"""
import bpy, heapq, json, os, sys, time
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..', 'game')
args = sys.argv[sys.argv.index('--') + 1:]
out = os.path.abspath(args[0])
W, H, S = 1600, 960, float(args[1]) if len(args) > 1 else 2.5
begun = time.time()


def tell(*words):
    print(round(time.time() - begun), *words, flush=True)


rng = np.random.default_rng(1600)

# Towns: longitude, latitude, rank (3 seat of a great province, 2 seat, 1 market town), province seat first.
TOWNS = {
    'Izmir': (27.14, 38.42, 3), 'Manisa': (27.43, 38.61, 3), 'Aydın': (27.84, 37.85, 3), 'Kuşadası': (27.26, 37.86, 1), 'Foça': (26.75, 38.67, 1),
    'Çeşme': (26.31, 38.32, 1), 'Bergama': (27.18, 39.12, 2), 'Balıkesir': (27.88, 39.65, 2), 'Bursa': (29.06, 40.19, 3), 'Denizli': (29.09, 37.78, 2),
    'Muğla': (28.36, 37.22, 2), 'Kütahya': (29.98, 39.42, 3), 'Isparta': (30.55, 37.76, 2), 'Antalya': (30.71, 36.90, 2), 'Gelibolu': (26.67, 40.41, 2),
    'Eskişehir': (30.52, 39.77, 2), 'Biga': (27.24, 40.23, 1), 'Karahisar': (30.54, 38.76, 2), 'Uşak': (29.41, 38.68, 1), 'Tire': (27.73, 38.09, 1),
    'Akhisar': (27.84, 38.92, 1), 'Edremit': (27.02, 39.60, 1), 'Milas': (27.78, 37.32, 1), 'Bodrum': (27.44, 37.05, 1), 'Menemen': (27.07, 38.61, 1),
    'Alaşehir': (28.52, 38.35, 1), 'Midilli': (26.54, 39.11, 2), 'Sakız': (26.12, 38.37, 2), 'Rodos': (28.20, 36.43, 2), 'Eğriboz': (23.63, 38.46, 2),
    'Atina': (23.73, 37.98, 2), 'Nakşa': (25.39, 37.10, 1), 'Limni': (25.07, 39.87, 1), 'Sisam': (26.95, 37.75, 1),
}
ROADS = ['Izmir Manisa', 'Manisa Akhisar', 'Akhisar Balıkesir', 'Balıkesir Bursa', 'Izmir Menemen', 'Menemen Foça', 'Menemen Bergama', 'Bergama Edremit', 'Edremit Biga',
         'Izmir Çeşme', 'Izmir Tire', 'Tire Aydın', 'Aydın Kuşadası', 'Aydın Denizli', 'Aydın Milas', 'Milas Muğla', 'Milas Bodrum', 'Muğla Denizli', 'Denizli Isparta',
         'Isparta Antalya', 'Manisa Alaşehir', 'Alaşehir Uşak', 'Uşak Karahisar', 'Karahisar Kütahya', 'Kütahya Eskişehir', 'Eskişehir Bursa', 'Alaşehir Denizli', 'Isparta Karahisar']
# Points of the old sheet and their places on earth.
FIT = {'Manisa': (796.5, 432.5), 'Aydın': (870.5, 605.5), 'Kuşadası': (765.5, 603.5), 'Foça': (674.5, 418.5), 'Çeşme': (593.5, 498.5), 'Bergama': (751.5, 315.5),
       'Balıkesir': (877.5, 194.5), 'Bursa': (1089.5, 70.5), 'Denizli': (1094.5, 621.5), 'Muğla': (963.5, 752.5), 'Kütahya': (1254.5, 246.5)}


def load(path):
    im = bpy.data.images.load(path)
    im.colorspace_settings.name = 'Non-Color'
    w, h = im.size
    a = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(a)
    return a.reshape(h, w, 4)[::-1, :, :3].copy()


def store(path, a, kind):
    h, w = a.shape[:2]
    im = bpy.data.images.new(os.path.basename(path), w, h, alpha=False)
    im.colorspace_settings.name = 'Non-Color'
    p = np.ones((h, w, 4), np.float32)
    p[..., :3] = a if a.ndim == 3 else a[..., None]
    im.pixels.foreach_set(p[::-1].ravel())
    im.filepath_raw, im.file_format = path, kind
    im.save(quality=93) if kind == 'JPEG' else im.save()


def blur(a, r):
    k = max(1, int(round(r)))
    for axis in (0, 1):
        for _ in range(3):
            pad = [(0, 0)] * a.ndim
            pad[axis] = (k + 1, k)
            c = np.cumsum(np.pad(a, pad, 'edge'), axis, dtype=np.float64)
            n = a.shape[axis]
            a = ((np.take(c, np.arange(2 * k + 1, n + 2 * k + 1), axis) - np.take(c, np.arange(n), axis)) / (2 * k + 1)).astype(np.float32)
    return a


def sample(a, u, v):
    """Smooth lookup with separable coordinates (Catmull-Rom)."""
    def weights(q, n):
        i = np.floor(q).astype(int)
        t = (q - i).astype(np.float32)
        w = np.stack([-.5 * t + t * t - .5 * t ** 3, 1 - 2.5 * t * t + 1.5 * t ** 3, .5 * t + 2 * t * t - 1.5 * t ** 3, -.5 * t * t + .5 * t ** 3])
        return [np.clip(i + k, 0, n - 1) for k in (-1, 0, 1, 2)], w
    ui, uw = weights(u, a.shape[1])
    vi, vw = weights(v, a.shape[0])
    rows = sum(a[:, ui[k]] * uw[k][None, :] for k in range(4))
    return sum(rows[vi[k]] * vw[k][:, None] for k in range(4))


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(w, h, cell, octaves=4):
    total, gain, weight = np.zeros((h, w), np.float32), 1., 0.
    for _ in range(octaves):
        g = rng.random((int(h / cell) + 4, int(w / cell) + 4), np.float32)
        total += gain * sample(g, np.arange(w) / cell + 1, np.arange(h) / cell + 1)
        weight += gain
        gain, cell = gain * .5, max(1.01, cell / 2)
    return total / weight


def pieces(mask):
    """Connected parts of a mask: label per pixel (its smallest index), by pointer jumping."""
    h, w = mask.shape
    parent = np.arange(h * w)
    index = parent.reshape(h, w)
    a, b = mask[:, :-1] & mask[:, 1:], mask[:-1] & mask[1:]
    p = np.concatenate([index[:, :-1][a], index[:-1][b]])
    q = np.concatenate([index[:, 1:][a], index[1:][b]])
    while len(p):
        x, y = parent[p], parent[q]
        lo, hi = np.minimum(x, y), np.maximum(x, y)
        busy = lo != hi
        np.minimum.at(parent, hi[busy], lo[busy])
        while True:
            up = parent[parent]
            if (up == parent).all():
                break
            parent = up
        p, q = p[busy], q[busy]
    return parent.reshape(h, w)


# --- where the sheet lies -------------------------------------------------------
lonlat = np.array([TOWNS[k][:2] for k in FIT])
at = np.array(list(FIT.values()))
KX, X0 = np.polyfit(lonlat[:, 0], at[:, 0], 1)
KY, Y0 = np.polyfit(lonlat[:, 1], at[:, 1], 1)
KY = -KY
tell('FIT x = %.3f + %.4f lon, y = %.3f - %.4f lat' % (X0, KX, Y0, KY), 'miss', np.abs(np.stack([X0 + KX * lonlat[:, 0] - at[:, 0], Y0 - KY * lonlat[:, 1] - at[:, 1]])).max().round(2))
place = lambda lon, lat: (X0 + KX * lon, Y0 - KY * lat)

tiles = load(os.path.join(ROOT, 'Aegean.png'))
height = (tiles[..., 0] * 255 * 256 + tiles[..., 1] * 255 + tiles[..., 2] * 255 / 256 - 32768).astype(np.float32)
del tiles


def onto(px_w, px_h, scale):
    """Heights on the sheet; the tiles are Mercator."""
    lon = ((np.arange(px_w) + .5) / scale - X0) / KX
    lat = np.radians((Y0 - (np.arange(px_h) + .5) / scale) / KY)
    u = ((lon + 180) / 360 * 256 - 143) * 256 - .5
    v = ((1 - np.arcsinh(np.tan(lat)) / np.pi) / 2 * 256 - 94) * 256 - .5
    return sample(height, u, v)


w, h = int(W * S), int(H * S)
low = onto(W, H, 1)
land_low = low > .5
gx, gy = np.gradient(blur(low, 1), axis=1), np.gradient(blur(low, 1), axis=0)
# Lakes are the perfectly level ground above the sea.
rough = np.abs(np.diff(low, axis=1, append=low[:, -1:])) + np.abs(np.diff(low, axis=0, append=low[-1:]))
level = (blur(rough, 1) < .35) & (low > 1.5)
part = pieces(level)
ids, count = np.unique(part[level], return_counts=True)
lake_low = level & np.isin(part, ids[count > 60])
tell('LAKES', sorted(count[count > 60])[::-1][:12], [tuple(np.round([(i % W - X0) / KX, (Y0 - i // W) / KY], 2)) for i in ids[np.argsort(-count)][:12]])

# --- rivers: water runs down from every pixel ------------------------------------
# Lagoons in the river mouths do not swallow the river.
part = pieces(~land_low)
ids, count = np.unique(part[~land_low], return_counts=True)
land_low = land_low | (np.isin(part, ids[count < 2500]) & ~land_low)
N8 = [(-1, 0, 1.), (1, 0, 1.), (0, -1, 1.), (0, 1, 1.), (-1, -1, 1.414), (-1, 1, 1.414), (1, -1, 1.414), (1, 1, 1.414)]
z = (blur(low, 1) + low).astype(np.float64) / 2 + rng.random(low.shape) * .01
flat = z.ravel().tolist()
seen, order, down, heap = bytearray(W * H), [], [-1] * (W * H), []
for i in np.nonzero(~land_low.ravel())[0].tolist():
    seen[i] = 1
shore = land_low & ~(blur((~land_low).astype(np.float32), 1) < 1e-4)
rim = np.zeros_like(land_low)
rim[0], rim[-1], rim[:, 0], rim[:, -1] = True, True, True, True
for i in np.nonzero(((shore) | (rim & land_low)).ravel())[0].tolist():
    heapq.heappush(heap, (flat[i], i))
    seen[i] = 1
while heap:
    top, i = heapq.heappop(heap)
    order.append(i)
    x, y = i % W, i // W
    for dx, dy, _ in N8:
        a, b = x + dx, y + dy
        if 0 <= a < W and 0 <= b < H:
            j = b * W + a
            if not seen[j]:
                seen[j] = 1
                down[j] = i
                heapq.heappush(heap, (max(top + 1e-4, flat[j]), j))
flow = [1.] * (W * H)
for i in reversed(order):
    if down[i] >= 0:
        flow[down[i]] += flow[i]
flow = np.array(flow, np.float32).reshape(H, W) * land_low
river = np.zeros((h, w), np.float32)
SOURCE = 2600
starts = np.nonzero((flow.ravel() > SOURCE))[0]
fed = np.zeros(W * H, bool)
for i in starts.tolist():
    if down[i] >= 0:
        fed[down[i]] = True


def stamp(canvas, points, width, power=1.):
    """A soft round pen along a polyline in sheet units."""
    points = np.asarray(points, float) * S
    far = np.hypot(*np.diff(points, axis=0).T)
    t = np.concatenate([[0], np.cumsum(far)])
    n = max(2, int(t[-1] * 1.4))
    s = np.linspace(0, t[-1], n)
    px, py = np.interp(s, t, points[:, 0]), np.interp(s, t, points[:, 1])
    r = np.interp(s, t, np.broadcast_to(width, len(points)) * S)
    reach = int(np.ceil(r.max() + 1.5))
    for dy in range(-reach, reach + 1):
        for dx in range(-reach, reach + 1):
            ix, iy = np.floor(px).astype(int) + dx, np.floor(py).astype(int) + dy
            ok = (ix >= 0) & (iy >= 0) & (ix < canvas.shape[1]) & (iy < canvas.shape[0])
            d = np.hypot(ix + .5 - px, iy + .5 - py)
            np.maximum.at(canvas, (iy[ok], ix[ok]), (power * np.clip(r - d + .5, 0, 1))[ok])


def smooth(points, times=3):
    p = np.asarray(points, float)
    for _ in range(times):
        if len(p) > 4:
            p[1:-1] = p[:-2] * .25 + p[1:-1] * .5 + p[2:] * .25
    return p


used = set()
for i in [k for k in starts.tolist() if not fed[k]]:
    path = []
    while i >= 0:
        path.append(i)
        if i in used:
            break
        used.add(i)
        i = down[i]
    if len(path) > 14:
        p = smooth([(q % W + .5, q // W + .5) for q in path], 5)
        size = np.sqrt(flow.ravel()[path])
        if i < 0:
            p, size = np.vstack([p, p[-1] + (p[-1] - p[-5]) * 1.2]), np.append(size, size[-1])
        stamp(river, p, np.clip(.16 + (size - 50) * .0035, .2, .95))
tell('RIVERS', len(used))

# --- provinces -------------------------------------------------------------------
old = np.rint(load(os.path.join(HERE, 'sanjaks_1600.png'))[..., 0] * 255).astype(int)
main = old.copy()
for i in range(1, old.max() + 1):
    m = old == i
    if not m.any():
        continue
    p = pieces(m)
    k, c = np.unique(p[m], return_counts=True)
    # Crumbs inside a neighbour come from the old tracing, islands stay.
    for q in k[(c < 1500) & (c < c.max() * .5)]:
        ys, xs = np.nonzero((p == q) & m)
        win = np.s_[max(0, ys.min() - 5):ys.max() + 6, max(0, xs.min() - 5):xs.max() + 6]
        spot = (p[win] == q) & m[win]
        near = old[win][(blur(spot.astype(np.float32), 1) > 1e-4) & ~spot]
        if (near > 0).mean() > .55:
            main[win][spot] = 0
# Manisa is the seat of Saruhan; the old tracing left it across the border.
mx, my = place(*TOWNS['Manisa'][:2])
yy, xx = np.mgrid[0:H, 0:W]
main[(np.hypot(xx - mx - 22, (yy - my + 4) * 1.5) < 62) & (main == 1)] = 2
best, number = np.zeros((h, w), np.float32), np.zeros((h, w), np.int32)
cu, cv = (np.arange(w) + .5) / S - .5, (np.arange(h) + .5) / S - .5
wob = 5
for i in range(1, old.max() + 1):
    m = (main == i).astype(np.float32)
    if not m.any():
        continue
    f = blur(m, 5) + .05 * blur(m, 14) + .002 * blur(m, 45)
    f = sample(f, cu, cv)
    better = f > best
    number[better], best = i, np.maximum(best, f)
number[best < 1e-6] = 0

tell('PROVINCES')

# --- terrain on the painting --------------------------------------------------------
tall = onto(w, h, S)
dry = step(-1.5, 2.5, tall + (noise(w, h, 5, 2) - .5) * 1.5)
lake = step(.4, .6, sample(blur(lake_low.astype(np.float32), 1), cu, cv))
wet = np.maximum(1 - dry, lake)
number[dry < .5] = 0
rock = np.clip(tall, 0, None)
# Finer ridges than the measurements hold, only where the ground is steep.
steep = np.hypot(np.gradient(rock, axis=1), np.gradient(rock, axis=0))
steep = blur(steep, 3)
ridge = 1 - np.abs(noise(w, h, 8.8 * S, 4) * 2 - 1)
form = rock + ridge * np.clip(steep * S / 2.5, 0, 60) * 3.2 * (1 - lake)
METRE = KX * S / (111320 * np.cos(np.radians(38.6)))


def lit(z, lift, azimuth, altitude=.75):
    nx, ny = -np.gradient(z, axis=1) * METRE * lift, -np.gradient(z, axis=0) * METRE * lift
    n = 1 / np.sqrt(nx * nx + ny * ny + 1)
    return (nx * np.cos(azimuth) * np.cos(altitude) + ny * np.sin(azimuth) * np.cos(altitude) + np.sin(altitude)) * n


broad = blur(rock, 6)
shade = .46 * lit(form, 3.2, np.radians(225)) + .28 * lit(broad, 6, np.radians(225)) + .15 * lit(form, 3.2, np.radians(290)) + .11 * lit(form, 3.2, np.radians(160))
shade = shade / np.sin(.75)
hollow = np.clip((broad - rock) / 260, -1, 1)        # valleys gather shadow, crests catch light

# --- colour of the land ---------------------------------------------------------------
rgb = lambda t: np.array([int(t[k:k + 2], 16) / 255 for k in (0, 2, 4)], np.float32)
def ramp(x, stops):
    xs = [s[0] for s in stops]
    cols = np.stack([rgb(s[1]) for s in stops])
    return np.stack([np.interp(x, xs, cols[:, k]) for k in range(3)], -1).astype(np.float32)


east = ((np.arange(w) / S)[None, :] / W)
patch = noise(w, h, 36 * S, 5)
fine = noise(w, h, 3.6 * S, 3)
elev = rock + (patch - .5) * 420
coastland = ramp(elev, [(0, '98a35a'), (120, '8b9a4f'), (420, '7d8747'), (900, '877f4e'), (1500, '9c8a66'), (2100, 'b5a68c'), (2700, 'd6cdbb')])
inland = ramp(elev, [(0, 'a39a5a'), (500, 'a8965a'), (950, 'b39a62'), (1400, 'a78c62'), (2000, 'b5a486'), (2700, 'd9d0be')])
dryness = step(.55, .95, east + (patch - .5) * .5 - .12 * step(700, 200, rock))[..., None]
soil = coastland * (1 - dryness) + inland * dryness
# Ploughland on the level ground along the rivers.
gentle = (1 - step(1.2, 4.5, steep * S / 2.5)) * step(1, 8, rock) * (1 - step(900, 1300, rock)) * (1 - lake)
seeds = 9000
fx, fy = rng.random(seeds) * w, rng.random(seeds) * h
cell = 14
grid = {}
owner = np.zeros((h // 2, w // 2), np.int32)
near = np.full((h // 2, w // 2), 1e9, np.float32)
R = 34
for k in range(seeds):
    x, y = fx[k] / 2, fy[k] / 2
    a, b, c, d = max(0, int(x) - R), min(w // 2, int(x) + R), max(0, int(y) - R), min(h // 2, int(y) + R)
    if a >= b or c >= d:
        continue
    turn = (k * 2.399) % 3.14
    dx, dy = np.arange(a, b)[None, :] - x, np.arange(c, d)[:, None] - y
    q = np.abs(dx * np.cos(turn) + dy * np.sin(turn)) * 1.35 + np.abs(dy * np.cos(turn) - dx * np.sin(turn))
    win = near[c:d, a:b]
    hit = q < win
    owner[c:d, a:b][hit] = k
    win[hit] = q[hit]
crop = np.stack([rgb(t) for t in ('b7a253', '8f9a4a', 'a88f4c', 'c4ab62', '7f8f45', '9c8348')])
field = np.repeat(np.repeat(crop[owner % 6], 2, 0), 2, 1)
hedge = np.repeat(np.repeat(((np.roll(owner, 1, 0) != owner) | (np.roll(owner, 1, 1) != owner)).astype(np.float32), 2, 0), 2, 1)
farmed = (gentle * step(.32, .50, noise(w, h, 24 * S, 3) + .10 * step(0, 1, blur(river, 14) * 9)))[..., None]
soil = soil * (1 - .80 * farmed) + field * .80 * farmed
soil *= 1 - .34 * (hedge * farmed[..., 0])[..., None]
# Bare rock on steep high ground, snow on the highest peaks.
bare = (step(7, 17, steep * S / 2.5) * step(700, 1500, rock))[..., None]
soil = soil * (1 - .55 * bare) + rgb('a59c8c') * .55 * bare
snow = (step(1850, 2350, rock + (fine - .5) * 500 + (shade - 1) * -250))[..., None]
soil = soil * (1 - snow) + rgb('f0ece2') * snow
soil *= (.90 + .20 * fine)[..., None]

tell('LAND')
# --- provinces wash over it -------------------------------------------------------------
TONE = {1: 'a8332b', 2: 'd59a35', 3: '7d9a3c', 4: '3f8f78', 5: 'c56f35', 6: '5a7f9c', 7: 'c9a83e', 8: 'b98048', 9: '6f8b52', 10: '8c6282', 11: '9c9a48', 12: '9a7a52'}
EXTRA = ['a08a5a', '8a7f9a', '9a6f5a', '6f8f8a', 'a5925f']
tones = np.stack([rgb('b9a883')] + [rgb(TONE.get(i, EXTRA[i % 5])) for i in range(1, old.max() + 1)])
wash = np.stack([blur(tones[number][..., k], 1) for k in range(3)], -1)
edge = np.full((h, w), 40., np.float32)
for r in (1, 2, 3, 4, 6, 8, 11, 15, 20, 27, 36):
    e = int(r * .7)
    for a, b in ((r, 0), (-r, 0), (0, r), (0, -r), (e, e), (-e, e), (e, -e), (-e, -e)):
        other = (np.roll(number, (a, b), (0, 1)) != number) & (np.roll(dry, (a, b), (0, 1)) > .5)
        edge = np.where(other & (edge > r), r, edge)
edge = blur(edge, 1)
glow = np.exp(-edge / (3.6 * S))[..., None]
mix = np.where(number[..., None] > 0, np.where(number[..., None] == 1, .36, .24) + .44 * glow, 0)
grey = soil.mean(-1, keepdims=True)
soil = soil * (1 - mix) + wash * (.42 + 1.05 * grey) * mix
light = np.clip(shade, .2, 1.45) ** 1.25
soil *= (light * (1 - .28 * hollow))[..., None]
soil = soil * (1 + (light[..., None] - 1) * np.array([.10, .02, -.12]))
border = np.where(number > 0, np.exp(-(edge / (.72 * S)) ** 2), 0)[..., None]
soil = soil * (1 - .60 * border) + np.array([.15, .08, .05]) * .60 * border

# --- woods: thousands of small crowns on the damp slopes ------------------------------------
wood = step(.45, .56, noise(w, h, 18 * S, 5) + .10 * step(250, 700, rock) - .16 * dryness[..., 0]) * step(60, 260, rock) * (1 - step(1500, 1800, rock)) * (1 - farmed[..., 0]) * (1 - lake)
tx, ty = (rng.random((2, int(62000 * S * S))) * [[w - 12], [h - 12]] + 6).astype(int)
keep = rng.random(len(tx)) < wood[ty, tx] * .95
tx, ty = tx[keep], ty[keep]
o = np.argsort(ty)
tx, ty = tx[o], ty[o]
tone = rng.random(len(tx)).astype(np.float32)
crown = rgb('39491f') * (1 - tone[:, None] * .45) + rgb('66743a') * tone[:, None] * .75
crown *= (np.clip(light[ty, tx], .5, 1.35) * .95)[:, None]
for dy, dx, k in [(2, 1, .0), (2, 2, .0), (1, 3, .0), (2, 3, .0)] :
    soil[ty + dy, tx + dx] *= .72
for dy, dx, k in [(1, -1, .66), (1, 0, .60), (1, 1, .52), (0, -2, .95), (0, -1, 1.), (0, 0, .85), (0, 1, .70), (0, 2, .58), (-1, -2, 1.25), (-1, -1, 1.4), (-1, 0, 1.15), (-1, 1, .85), (-2, -1, 1.45), (-2, 0, 1.2)]:
    soil[ty + dy, tx + dx] = crown * k
tell('TREES', len(tx))

# --- roads --------------------------------------------------------------------------------
half = low[::2, ::2]
hw, hh = half.shape[1], half.shape[0]
slope = blur(np.hypot(np.gradient(half, axis=1), np.gradient(half, axis=0)), 1)
cost = (1 + (slope / 26) ** 1.5 + 60 * ((half < 1) | lake_low[::2, ::2])).ravel().tolist()
roads = []
for pair in ROADS:
    a, b = (TOWNS[t] for t in pair.split())
    (ax, ay), (bx, by) = ((np.array(place(*q[:2])) / 2).astype(int) for q in (a, b))
    start, goal = int(ay * hw + ax), int(by * hw + bx)
    dist, prev, heap = {start: 0.}, {}, [(0., start)]
    while heap:
        d, i = heapq.heappop(heap)
        if i == goal:
            break
        x, y = i % hw, i // hw
        d = dist[i]
        for dx, dy, far in N8:
            p, q = x + dx, y + dy
            if 0 <= p < hw and 0 <= q < hh:
                j = q * hw + p
                e = d + cost[j] * far
                if e < dist.get(j, 1e18):
                    dist[j], prev[j] = e, i
                    heapq.heappush(heap, (e + ((p - bx) ** 2 + (q - by) ** 2) ** .5, j))
    path, i = [], goal
    while i != start:
        path.append((i % hw * 2 + 1., i // hw * 2 + 1.))
        i = prev[i]
        cost[i] = min(cost[i], .55)       # later roads join the ones already trodden
    path.append((ax * 2 + 1., ay * 2 + 1.))
    roads.append(smooth(path[::-1], 6))
track, verge = np.zeros((h, w), np.float32), np.zeros((h, w), np.float32)
for r in roads:
    stamp(verge, r, .95)
    stamp(track, r, .48)
soil = soil * (1 - .55 * verge[..., None]) + rgb('3a2a18') * .55 * verge[..., None]
soil = soil * (1 - .9 * track[..., None]) + rgb('d9bf8a') * .9 * track[..., None]

tell('ROADS')
# --- water --------------------------------------------------------------------------------
paper = noise(w, h, 260) - .5
deep = np.clip(-tall, 0, None)
floor = blur(tall, 4)
brine = ramp(deep ** .5, [(0, '6fa39a'), (4, '4d8a88'), (8, '35707a'), (14, '255a69'), (22, '1a4757'), (34, '133849'), (48, '0e2b3a')])
under = blur(lit(np.minimum(floor, 0), 7, np.radians(225)) / np.sin(.75), 2)
brine *= (np.clip(under, .55, 1.5) ** .9)[..., None]
brine *= (1 + .26 * paper + .06 * (noise(w, h, 14, 3) - .5))[..., None]
shoal = blur(dry, 14)
near = [blur(dry, 3), shoal]
brine += (np.array([.16, .20, .15]) * (shoal ** .9 * .8)[..., None])
for level_, width, strength in ((.30, .035, .16), (.16, .022, .11), (.075, .013, .07)):
    brine += np.array([.85, .85, .70]) * (strength * np.exp(-((near[1 if level_ < .2 else 0] - level_) / width) ** 2))[..., None]
ux, uy = np.meshgrid((np.arange(w) + .5) / S, (np.arange(h) + .5) / S)
ink = np.zeros((h, w), np.float32)
for q in range(23, 33):
    ink = np.maximum(ink, .55 * np.exp(-((ux - X0 - KX * q) / .42) ** 2))
for q in range(36, 42):
    ink = np.maximum(ink, .55 * np.exp(-((uy - Y0 + KY * q) / .42) ** 2))
ROSE = (455, 578)
for k in range(32):
    a = np.pi * k / 16
    along, off = (ux - ROSE[0]) * np.cos(a) + (uy - ROSE[1]) * np.sin(a), (uy - ROSE[1]) * np.cos(a) - (ux - ROSE[0]) * np.sin(a)
    ink = np.maximum(ink, np.where(along > 62, (.62 if k % 4 == 0 else .32) * np.exp(-(off / .40) ** 2), 0))
brine = brine * (1 - .30 * ink[..., None]) + np.array([.78, .72, .52]) * .36 * ink[..., None]
soil = soil * (1 - lake[..., None]) + rgb('3f7f86') * (.9 + .3 * fine[..., None]) * lake[..., None]
stream = (river * (1 - lake))[..., None]
bank = np.clip(blur(river, 1) * 1.6, 0, 1)[..., None]
soil *= 1 - .30 * bank
soil = soil * (1 - .92 * stream) + rgb('4b8f96') * .92 * stream

cover = dry[..., None]
paint = brine * (1 - cover) + soil * cover
lip = np.exp(-((blur(dry, 1) - .5) / .30) ** 2)[..., None]
paint = paint * (1 - .45 * lip) + np.array([.14, .11, .08]) * .45 * lip
sand = (np.exp(-((blur(dry, 2) - .62) / .10) ** 2) * dry * step(8, 2, steep * S / 2.5))[..., None]
paint = paint * (1 - .45 * sand) + rgb('dccb98') * .45 * sand
paint += .02 * (rng.random((h, w), np.float32) - .5)[..., None]
store(os.path.join(out, 'aegean.jpg'), np.clip(paint, 0, 1), 'JPEG')

small = np.zeros((h // 2, w // 2, 3), np.float32)
small[..., 0] = number[1::2, 1::2] / 255
small[..., 1] = wet[1::2, 1::2]
store(os.path.join(out, 'aegean_realms.png'), small, 'PNG')

# --- names along each province -------------------------------------------------------------
entries = {}
sy, sx = np.mgrid[0:H:2, 0:W:2]
coarse = number[(sy * S + 1).astype(int), (sx * S + 1).astype(int)]
for i in range(1, old.max() + 1):
    m = coarse == i
    if m.sum() < 6:
        continue
    p = pieces(m)
    k, c = np.unique(p[m], return_counts=True)
    m = m & (p == k[c.argmax()])
    px, py, weight = sx[m].astype(float), sy[m].astype(float), blur(m.astype(np.float32), 5)[m] ** 2 + 1e-3
    mx, my = np.average(px, weights=weight), np.average(py, weights=weight)
    cov = np.cov(np.stack([px - mx, py - my]), aweights=weight)
    turn = .5 * np.arctan2(2 * cov[0, 1], cov[0, 0] - cov[1, 1])
    e = np.linalg.eigvalsh(cov)
    turn = np.clip(turn, -.5, .5) * (1 if e[1] > 1.5 * e[0] else .4)
    a = (px - mx) * np.cos(turn) + (py - my) * np.sin(turn)
    lo, hi = np.percentile(a, (4, 96))
    entries[i] = dict(x=round(mx, 1), y=round(my, 1), angle=round(float(turn), 3), length=round(float(hi - lo) * .8, 1), area=int(m.sum() * 4))
json.dump(dict(fit=[round(float(v), 4) for v in (X0, KX, Y0, KY)], provinces=entries,
               towns=[dict(name=n, x=round(place(*t[:2])[0], 1), y=round(place(*t[:2])[1], 1), rank=t[2]) for n, t in TOWNS.items()],
               roads={n: np.round(r[::6], 1).ravel().tolist() + np.round(r[-1], 1).tolist() for n, r in zip(ROADS, roads)}),
          open(os.path.join(out, 'aegean.json'), 'w', encoding='utf-8'), ensure_ascii=False)
tell('DONE')
