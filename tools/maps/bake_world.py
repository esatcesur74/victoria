"""Paints the world of 1600 for the zoomed-out map.

blender --background --factory-startup --python tools/maps/bake_world.py -- tools/maps/political_1600.jpg game/Art/UI/Maps/labels.json <out dir>

Terrain and sea floor come from game/Relief.jpg (Natural Earth II, public domain). The political map is the
earlier 1600x960 sheet; only its territories are read, and their outlines are smoothed and cut along the real coast.
The painted sheet reaches further than that one: 800 units to the west, where the Americas lie, and to both polar seas.
Writes world.jpg (painted), world_realms.png (territory numbers) and world_names.json (names along each territory).
"""
import bpy, json, os, sys
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', 'game'))
political, labels_file, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:3])
W, H = 1600, 960          # the political sheet in interface units
WEST, NORTH, FULL_W, FULL_H = 800, 112, 2400, 1248   # the painted sheet begins this far before its zero
S = 2.5                   # painted pixels per unit
X0, KX, Y0, KY = 236.863, 8.15123, 563.034, 7.50625   # fitted: sheet units per degree
rng = np.random.default_rng(1600)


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
    """Three box passes, close to a gaussian of radius r."""
    k = max(1, int(round(r)))
    for axis in (0, 1):
        for _ in range(3):
            pad = [(0, 0)] * a.ndim
            pad[axis] = (k + 1, k)
            c = np.cumsum(np.pad(a, pad, 'edge'), axis, dtype=np.float64)
            n = a.shape[axis]
            hi, lo = np.arange(2 * k + 1, n + 2 * k + 1), np.arange(n)
            a = ((np.take(c, hi, axis) - np.take(c, lo, axis)) / (2 * k + 1)).astype(np.float32)
    return a


def sample(a, u, v):
    """Bilinear, u and v in pixels; the sheet is separable so rows and columns are enough."""
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    fu, fv = (u - i).astype(np.float32), (v - j).astype(np.float32)
    h, w = a.shape[:2]
    c = lambda q, n: np.clip(q, 0, n - 1)
    shape = (1, -1) + (1,) * (a.ndim - 2)
    top = a[c(j, h)][:, c(i, w)] * (1 - fu.reshape(shape)) + a[c(j, h)][:, c(i + 1, w)] * fu.reshape(shape)
    low = a[c(j + 1, h)][:, c(i, w)] * (1 - fu.reshape(shape)) + a[c(j + 1, h)][:, c(i + 1, w)] * fu.reshape(shape)
    fv = fv.reshape((-1, 1) + (1,) * (a.ndim - 2))
    return top * (1 - fv) + low * fv


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(w, h, cell, octaves=4):
    total, gain, weight = np.zeros((h, w), np.float32), 1., 0.
    for _ in range(octaves):
        g = rng.random((int(h / cell) + 3, int(w / cell) + 3), np.float32)
        total += gain * sample(g, np.arange(w) / cell, np.arange(h) / cell)
        weight += gain
        gain, cell = gain * .5, max(1, cell / 2)
    return total / weight


def components(valid, chroma, limit):
    """Connected pixels of similar tint, by pointer jumping."""
    h, w = valid.shape
    parent = np.arange(h * w)
    index = parent.reshape(h, w)
    links = []
    for a, b in (((slice(None), slice(0, -1)), (slice(None), slice(1, None))), ((slice(0, -1), slice(None)), (slice(1, None), slice(None)))):
        ok = valid[a] & valid[b] & (np.abs(chroma[a] - chroma[b]).max(-1) < limit)
        links.append((index[a][ok], index[b][ok]))
    p, q = (np.concatenate(k) for k in zip(*links))
    while True:
        a, b = parent[p], parent[q]
        lo, hi = np.minimum(a, b), np.maximum(a, b)
        busy = lo != hi
        if not busy.any():
            break
        np.minimum.at(parent, hi[busy], lo[busy])
        while True:
            up = parent[parent]
            if (up == parent).all():
                break
            parent = up
        p, q = p[busy], q[busy]
    return parent.reshape(h, w)


# --- territories -----------------------------------------------------------
sheet = load(political)
d, e = sheet[..., 1] - sheet[..., 0], sheet[..., 1] - sheet[..., 2]
sea = (d > .01) & (d < .12) & (e < .055)
light = sheet.mean(-1)
line = light < blur(light, 5) - .055
# Cream paper is land without a mapped ruler.
bare = (blur(light, 2) > .725) & (sheet[..., 0] - sheet[..., 1] > .025) & (sheet[..., 0] - sheet[..., 2] < .26)
land = ~sea & ~line
land[:92], land[826:], land[:, :74], land[:, 1530:] = False, False, False, False
tint = blur(sheet * land[..., None], 1) / np.maximum(blur(land.astype(np.float32), 1), 1e-3)[..., None]
tint = tint / tint.sum(-1, keepdims=True)
parts = components(land & ~bare, tint, .0085)
ids, inverse, counts = np.unique(parts, return_inverse=True, return_counts=True)
inverse = inverse.reshape(parts.shape)

names = [l for l in json.load(open(labels_file, encoding='utf-8'))['old_world']['labels'] if l[4] == 'B' and l[0] != 'ORBIS TERRARUM']
# Missing on the old sheet, or written beside the territory they belong to: a point inside each.
POINTS = {'SWEDEN': (372, 112), 'H.R.E.': (350, 190), 'FRANCE': (262, 214), 'SP. NETHERLANDS': (270, 184), 'NAJD TRIBES': (600, 370), 'MAASAI': (540, 590)}
OWNED = {'OTTOMAN EMPIRE': [(290, 300), (240, 300), (415, 240), (590, 300), (500, 400), (612, 455)], 'DENMARK–NORWAY': [(300, 110), (318, 148)], 'ENGLAND': [(172, 165)]}
SKIP = {'SIBERIA', 'NOGAI HORDE', 'YEMEN', 'SHARIFATE OF MECCA', 'SWISS CONFEDERATION'}
names = [l for l in names if l[0] not in SKIP] + [['SWEDEN', 350, 105, 9, 'B', '', 0, 0, 10]]
names.sort(key=lambda l: -l[3] if l[0] not in POINTS else -99)
realm = np.zeros((H, W), np.int32)
realms = []
claimed = {}
yy, xx = np.mgrid[0:H, 0:W]
for text, x, y, size, _, ink, _, _, spacing in names:
    # The old label was drawn from its left edge; its territory is the commonest one under the word.
    wide = len(text) * size * (.62 + spacing / 100)
    box = (slice(int(y), int(y + size * 1.4) + 1), slice(int(x), min(W, int(x + wide)) + 1))
    if text in POINTS:
        px, py = POINTS[text]
        box = (slice(py - 4, py + 5), slice(px - 5, px + 6))
    under = inverse[box][(land & ~bare)[box]]
    if not len(under):
        continue
    votes = np.bincount(under)
    votes[counts[:len(votes)] < 25] = 0
    if not votes.any():
        continue
    best = votes.argmax()
    if best in claimed:
        print('SHARED', text, 'with', claimed[best])
        continue
    claimed[best] = text
    realms.append(text)
    realm[(inverse == best) & land] = len(realms)
    print('REALM', len(realms), text, counts[best])
# Large unnamed pieces of the same tint as a named neighbour belong to it (islands, exclaves).
mean = np.stack([np.bincount(inverse.ravel(), (tint[..., k] * land).ravel()) / counts for k in range(3)], -1)
centre = np.stack([np.bincount(inverse.ravel(), q.ravel().astype(float)) / counts for q in (xx, yy)], -1)
own = [(best, i) for i, t in enumerate(realms, 1) for best, n in claimed.items() if n == t]
for k in np.nonzero((counts > 8) & (counts < 20000))[0]:
    if k in claimed or not land.ravel()[ids[k]]:
        continue
    pick, score = 0, 1e9
    for best, i in own:
        far = np.hypot(*(centre[k] - centre[best])) - .7 * np.sqrt(counts[best])
        s = np.abs(mean[k] - mean[best]).max() * 900 + max(0, far) * .06
        if np.abs(mean[k] - mean[best]).max() < .010 and far < 110 and s < score:
            pick, score = i, s
    if pick:
        realm[inverse == k] = pick
for text, points in OWNED.items():
    for px, py in points:
        box = (slice(py - 3, py + 4), slice(px - 3, px + 4))
        k = inverse[box][(land & ~bare)[box]]
        if len(k) and np.bincount(k).argmax() not in claimed:
            realm[(inverse == np.bincount(k).argmax()) & land] = realms.index(text) + 1
# The steppe khanates end where the taiga begins.
realms.append('SIBERIA')
taiga = Y0 - KY * (50.5 + 5 * (noise(W, H, 90, 3) - .5))[0]
realm[(realm == realms.index('MONGOL KHANATES') + 1) & (yy < taiga)] = len(realms)
none = land & (realm == 0)

# --- natural relief on the sheet -------------------------------------------
relief = load(os.path.join(ROOT, 'Relief.jpg'))
rh, rw = relief.shape[:2]
w, h = int(FULL_W * S), int(FULL_H * S)
lon = ((np.arange(w) + .5) / S - WEST - X0) / KX
lat = (Y0 + NORTH - (np.arange(h) + .5) / S) / KY
u, v = (lon / 360 + .5) * rw - .5, (.5 - lat / 180) * rh - .5
ground = sample(relief, u, v)
del relief
water = step(.035, .19, ground[..., 2] - ground[..., 0])
wet = blur(water, 1)
dry = 1 - step(.35, .65, wet)

# Each territory spreads softly to its neighbours and to the true coast.
best = np.full((h, w), -1., np.float32)
second = np.full((h, w), -1., np.float32)
number = np.zeros((h, w), np.int32)
cu, cv = (np.arange(w) + .5) / S - WEST - .5, (np.arange(h) + .5) / S - NORTH - .5
for i in range(0, len(realms) + 1):
    m = (realm == i) if i else none
    rows, cols = np.nonzero(m.any(1))[0], np.nonzero(m.any(0))[0]
    if not len(rows):
        continue
    pad = 40 if i else 24
    r0, r1, c0, c1 = max(0, rows[0] - pad), min(H, rows[-1] + pad), max(0, cols[0] - pad), min(W, cols[-1] + pad)
    f = m[r0:r1, c0:c1].astype(np.float32)
    f = blur(f, 1.6) + .02 * blur(f, 7)
    ju, jv = np.nonzero((cu >= c0) & (cu < c1 - 1))[0], np.nonzero((cv >= r0) & (cv < r1 - 1))[0]
    part = sample(f, cu[ju] - c0, cv[jv] - r0)
    win = np.ix_(jv, ju)
    b, s2, n = best[win], second[win], number[win]
    better = part > b
    second[win] = np.where(better, b, np.maximum(s2, part))
    number[win] = np.where(better, i, n)
    best[win] = np.where(better, part, b)
number[best < 1e-4] = 0
# The north of the sheet was cut off: carry the northernmost territories up to the frame.
top, side = int((98 + NORTH) * S), int((1522 + WEST) * S)
sway = ((noise(w, top, 90) - .5) * 340).astype(int)
for j in range(top):
    reach = np.clip(np.arange(w) + (sway[j] * step(0, 60, (top - j) / S)).astype(int), 0, w - 1)
    number[j] = number[top][reach]
number[:, side:] = number[:, side - 1:side]
# Fill what the frame row left open from the nearest claimed column, then leave Greenland and the southern isles unclaimed.
row = number[:top]
for _ in range(60):
    gap = row == 0
    row[gap] = np.maximum(np.roll(row, 4, 1), np.roll(row, -4, 1))[gap]
number[:, :int((76 + WEST) * S)] = 0
# Corrections the small sheet could not hold, in longitude and latitude.
def inside(points):
    """Even-odd test for every painted pixel."""
    hit = np.zeros((h, w), bool)
    wave = 1.1 * (noise(w, h, 40, 3) - .5)
    lx, ly = lon[None, :] + wave, lat[:, None] + wave
    for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
        hit ^= ((ay > ly) != (by > ly)) & (lx < (bx - ax) * (ly - ay) / (by - ay + 1e-9) + ax)
    return hit


def numbered(name):
    return realms.index(name) + 1


GX, GY = np.meshgrid(lon, lat)
if 'SWEDEN' not in realms:
    realms.append('SWEDEN')
number[inside([(11.2, 58.9), (12, 61), (12.2, 63.5), (14.5, 66), (17, 68.3), (20.5, 69), (25, 69.4), (29, 68.4), (29.6, 66), (30.2, 63), (28.6, 60.4),
               (28.2, 59), (23, 58.9), (21.5, 59.6), (19.5, 57), (17, 55.9), (14, 56.3), (13, 56.6), (11.6, 57.6)])] = numbered('SWEDEN')
number[(GX > -26) & (GX < -12) & (GY > 62) & (GY < 67.5)] = numbered('DENMARK–NORWAY')
number[(GX > 154) & (GY < 60) & (GY > 49)] = numbered('ITELMEN')
number[(GX > 154) & (GY >= 60)] = numbered('SIBERIA')
number[(number == numbered('TUAREG')) & (GX > 13 + 3 * (noise(w, h, 90, 3) - .5))] = 0
# Gujarat, Sindh, Bengal and Orissa had come under Akbar by 1600.
number[((number == 0) | (number == numbered('GOLKONDA'))) & inside([(66.5, 23), (67, 28), (71, 31), (78, 31), (88, 27.5), (92, 26), (92, 21), (86, 19), (82, 20.2), (77, 21), (72, 20.2)])] = numbered('MUGHAL EMPIRE')
# The Americas: peoples around their own middles, then the lands the crowns of Spain and Portugal truly held by 1600.
# Approximate, like the other peoples of this sheet. Their numbers begin after the four small states of bake_start.py.
PEOPLES = {
    'INUIT': [(-70, 61.5), (-95, 66.5), (-118, 69), (-62, 57.5), (-78, 70), (-108, 72), (-46, 70), (-40, 64), (-28, 73), (-75, 79), (-95, 76), (-50, 61)],
    'CREE': [(-88, 54), (-78, 51.5), (-98, 56)], 'DENE': [(-112, 61), (-122, 63), (-122, 56.5), (-104, 60)], 'INNU': [(-65, 51.8), (-70, 53.5)], 'BEOTHUK': [(-56.3, 48.8)],
    'MI’KMAQ': [(-64.3, 46)], 'WABANAKI': [(-69.3, 45.2)], 'ALGONQUIN': [(-75.5, 47)], 'ANISHINAABE': [(-86, 48), (-82.6, 46.8)], 'WENDAT': [(-80, 44.2)], 'HAUDENOSAUNEE': [(-76, 42.7)],
    'LENAPE': [(-74.6, 40.4)], 'POWHATAN': [(-77.2, 37.6)], 'SHAWNEE': [(-83.5, 39)], 'CHEROKEE': [(-83.4, 35.4)], 'MUSCOGEE': [(-86, 32.6)], 'NATCHEZ': [(-91, 32.2)], 'CADDO': [(-94.8, 32.8)],
    'OSAGE': [(-93, 38)], 'DAKOTA': [(-95, 45.6)], 'PAWNEE': [(-98.6, 41)], 'WICHITA': [(-98, 36.4)], 'MANDAN': [(-101.4, 47.4)], 'BLACKFOOT': [(-111, 51)], 'SHOSHONE': [(-109, 43.4)],
    'APACHE': [(-102.4, 34.6), (-103.4, 31.6)], 'NAVAJO': [(-109, 35.8)], 'UTE': [(-109, 39.2)], 'PAIUTE': [(-116, 39.6)], 'O’ODHAM': [(-112, 31.6)], 'MIWOK': [(-121, 38)], 'CHUMASH': [(-119.4, 35)],
    'CHINOOK': [(-122.6, 45.4)], 'NEZ PERCE': [(-116.6, 46)], 'SALISH': [(-121, 48.8)], 'COCHIMÍ': [(-113.4, 27.6)], 'RARÁMURI': [(-107.6, 28.6)], 'COAHUILTECAN': [(-99.6, 28.4)], 'CALUSA': [(-81.6, 27)],
    'MISKITO': [(-84, 14)], 'ITZA MAYA': [(-90, 17.2)], 'KALINAGO': [(-61.4, 15)], 'ARAWAK': [(-59, 6)], 'WAYANA': [(-54, 3.4)], 'MANAO': [(-64, 0)], 'OMAGUA': [(-70.6, -3.4)], 'SHUAR': [(-77, -3.4)],
    'ASHÁNINKA': [(-73, -9.6)], 'MOJO': [(-65, -13)], 'MUNDURUKU': [(-58, -6)], 'TUPINAMBÁ': [(-47.6, -2.6)], 'KAYAPÓ': [(-52, -8)], 'TAPUIA': [(-42.4, -8.6)], 'XAVANTE': [(-50.6, -14)], 'BORORO': [(-55.6, -16.4)],
    'GUARANÍ': [(-53.6, -23.6)], 'KAINGANG': [(-51.4, -27.4)], 'GUAYCURU': [(-60.4, -22.4)], 'CHARRÚA': [(-56, -32)], 'QUERANDÍ': [(-62.6, -36)], 'MAPUCHE': [(-72.2, -39.6)], 'TEHUELCHE': [(-69, -44.6), (-70, -49)], 'SELK’NAM': [(-69, -54)],
}
CROWNS = {
    'NEW SPAIN': [
        [(-110.6, 27.2), (-107.6, 27.6), (-105.8, 28.2), (-103.4, 27.4), (-101.4, 27.2), (-100, 26.4), (-98.6, 25), (-96, 24.2), (-91, 22.6), (-86, 22), (-86, 20), (-87.4, 18), (-88.2, 18.4), (-89.1, 18.2), (-91, 18), (-91, 16.4),
         (-89, 16.4), (-88, 16.6), (-85.6, 16.4), (-85.4, 14.4), (-84.8, 12.4), (-83.6, 11), (-82.4, 9.8), (-82.9, 7.6), (-86, 8.4), (-89, 11.6), (-94, 14), (-100, 15), (-106.4, 18), (-108, 22), (-110, 25.4)],
        [(-107.5, 31.6), (-105.5, 31.6), (-105.1, 34), (-104.9, 36.8), (-106.9, 37), (-107.5, 34.5)], [(-85.6, 21), (-85.6, 23.8), (-80, 23.8), (-73.6, 20.8), (-74.4, 19.5), (-78, 19.3)],
        [(-75, 17.2), (-73.6, 20.4), (-64.8, 19), (-64.8, 17.4)], [(-79, 17.3), (-79, 18.9), (-75.8, 18.9), (-75.8, 17.3)], [(-82.4, 30.8), (-80.4, 31.3), (-79.6, 28), (-81.2, 28.4), (-81.8, 29.8)]],
    'TIERRA FIRME': [[(-82.9, 6.6), (-82.4, 9.9), (-79, 10.2), (-77.4, 9), (-76, 11.4), (-72, 13), (-68, 12.8), (-61.4, 11.2), (-62, 9.9), (-67, 9.2), (-70, 8.7), (-73, 8.3), (-75, 7.9), (-77.4, 7.7), (-78, 6.6), (-80.5, 6.4)]],
    'NEW GRANADA': [[(-75, 7.9), (-73, 8.3), (-71.8, 7.5), (-72.8, 5), (-74, 3.2), (-76, 1.2), (-80, 1), (-79, 4), (-78, 7.6)]],
    'PERU': [
        [(-80, 1), (-76, 1.2), (-77.4, -1.5), (-78.2, -4.5), (-77, -7), (-75.2, -10.5), (-72.2, -12.8), (-69, -14.8), (-65, -17), (-62.8, -18.5), (-63.5, -21.5), (-64.5, -24), (-64, -27), (-63.2, -31.8), (-65.5, -33.2), (-69, -34),
         (-70.4, -36.9), (-75, -37), (-73.4, -30), (-72.4, -22), (-78, -14.4), (-83, -6), (-82.4, -1)],
        [(-58.6, -24.6), (-56.4, -24.8), (-56.2, -27), (-58.4, -28), (-59.4, -31), (-58.2, -33.8), (-56.9, -35), (-59, -35.6), (-61.4, -32.5), (-60.6, -28), (-58.8, -26.6)]],
    'BRAZIL': [[(-36, -4.6), (-33.6, -5), (-33.6, -10), (-37, -14), (-37.6, -19), (-39.8, -23.4), (-44.5, -24.6), (-48, -26.6), (-49.2, -25.4), (-47.6, -23), (-44, -21.6), (-41.6, -19), (-40.8, -15), (-39.6, -12), (-37.8, -9.4), (-37, -6.4)]],
}
while len(realms) < 113:
    realms.append('')
first = len(realms)
realms += [*CROWNS, *PEOPLES]
near, people = np.full((h, w), 1e9, np.float32), np.zeros((h, w), np.int32)
new = GX < -30.5 + 11 * step(66, 70, GY) + 9 * step(76, 80, GY)
lx, ly = (g + 5 * (noise(w, h, 90, 4) - .5) for g in (GX, GY))
for text, seeds in PEOPLES.items():
    for a, b in seeds:
        d = ((lx - a) * np.cos(np.radians(b))) ** 2 + (ly - b) ** 2
        won = d < near
        near[won], people[won] = d[won], numbered(text)
for text, parts in CROWNS.items():
    for part in parts:
        people[inside(part)] = numbered(text)
number = np.where(new, people, number)
number[GY < -58] = 0      # the unknown land of the south
del near, people, new, lx, ly
number = np.where(dry > .5, number, 0)

# Distance to the nearest other territory, in painted pixels, up to 40.
edge = np.full((h, w), 40., np.float32)
same = np.ones((h, w), bool)
for r in (1, 2, 3, 4, 6, 8, 11, 15, 20, 27, 36):
    for a, b in ((r, 0), (-r, 0), (0, r), (0, -r), (int(r * .7), int(r * .7)), (-int(r * .7), int(r * .7)), (int(r * .7), -int(r * .7)), (-int(r * .7), -int(r * .7))):
        other = (np.roll(number, (a, b), (0, 1)) != number) & (np.roll(dry, (a, b), (0, 1)) > .5)
        edge = np.where(other & (edge > r), r, edge)
edge = blur(edge, 1)

# --- paint ------------------------------------------------------------------
PALETTE = {
    'OTTOMAN EMPIRE': 'a8352c', 'SAFAVID PERSIA': '2f7d62', 'MUGHAL EMPIRE': 'c07a2c', 'MING': 'c9a03a', 'SPAIN': 'c8962f', 'PORTUGAL': '4b7d4a',
    'FRANCE': '3f5f94', 'ENGLAND': 'a5454a', 'SCOTLAND': '5d6c96', 'MUSCOVY': '5f7b41', 'POLAND–LITHUANIA': 'b56678', 'H.R.E.': '9a8658',
    'NEW SPAIN': 'c8962f', 'TIERRA FIRME': 'b5743a', 'NEW GRANADA': 'c9a64a', 'PERU': 'b98632', 'BRAZIL': '4b7d4a',
    'JAPAN': 'b2524a', 'KAZAKH KHANATE': '8f9350', 'MONGOL KHANATES': '7f6d86', 'TIBET': '8a6f84', 'SIBERIA': '7b8790', 'SWEDEN': '4a6d8c', 'DENMARK–NORWAY': 'b0603c',
}
CYCLE = ['b5673f', '6d8a4f', '85698c', 'b98f45', '4f7f86', 'a5555a', '7f8a45', '5f6f9a', 'a8784f', '5a8a6a', '95607a', 'c0a050']
rgb = lambda t: np.array([int(t[k:k + 2], 16) / 255 for k in (0, 2, 4)], np.float32)
tones = np.stack([rgb('b9a883')] + [rgb(PALETTE.get(t, CYCLE[(i * 5) % len(CYCLE)])) for i, t in enumerate(realms)])

grey = ground.mean(-1)
shade = grey - blur(grey, 9)
fine = grey - blur(grey, 3)
paper = noise(w, h, 260) - .5
grain = rng.random((h, w), np.float32) - .5
# Land: aged natural colour, deeper relief, territory tint that gathers towards the border.
aged = ground * np.array([1.02, .93, .74], np.float32)
aged = aged.mean(-1, keepdims=True) + (aged - aged.mean(-1, keepdims=True)) * .85
snow = step(.80, .93, ground.min(-1))[..., None]
colour = tones[number]
colour = np.stack([blur(colour[..., k], 1) for k in range(3)], -1)
glow = np.exp(-edge / 9)[..., None]
mix = np.where(number[..., None] > 0, .44 + .40 * glow, .10)
soil = aged * (1 - mix) + colour * mix * (.55 + .75 * grey[..., None])
soil = soil * .86 + .04 * snow
soil *= 1 + (2.0 * shade + 1.15 * fine)[..., None] + .16 * paper[..., None]
border = np.where(number > 0, np.exp(-(edge / 1.7) ** 2), 0)[..., None]
soil = soil * (1 - .62 * border) + np.array([.16, .09, .05]) * .62 * border
# Sea: the real sea floor in ink blue, pale over the shelves, with fading coastal lines.
depth = step(.44, .72, ground[..., 1])[..., None]
deep, shelf = np.array([.075, .155, .19]), np.array([.30, .43, .43])
brine = deep + (shelf - deep) * depth
near = [blur(dry, r) for r in (3, 8, 18)]
brine = brine + np.array([.20, .21, .17]) * (near[2] ** .8 * .9)[..., None]
brine *= 1 + (1.5 * shade + .7 * fine)[..., None] + .22 * paper[..., None]
for level, width, strength in ((.30, .035, .17), (.16, .022, .12), (.075, .013, .08)):
    brine += np.array([.8, .78, .62]) * (strength * np.exp(-((near[1 if level > .1 else 2] - level) / width) ** 2))[..., None]
# Graticule and wind lines stay under the coast.
ux, uy = np.meshgrid((np.arange(w) + .5) / S - WEST, (np.arange(h) + .5) / S - NORTH)
ink = np.zeros((h, w), np.float32)
for x in (X0 + KX * q for q in range(-120, 181, 15)):
    ink = np.maximum(ink, .5 * np.exp(-((ux - x) / .42) ** 2))
for y in (Y0 - KY * q for q in range(-60, 91, 15)):
    ink = np.maximum(ink, .5 * np.exp(-((uy - y) / .42) ** 2))
for cx, cy in ((1068, 750), (150, 690)):
    for k in range(32):
        a = np.pi * k / 16
        along, off = (ux - cx) * np.cos(a) + (uy - cy) * np.sin(a), (uy - cy) * np.cos(a) - (ux - cx) * np.sin(a)
        ink = np.maximum(ink, np.where(along > 46, (.62 if k % 4 == 0 else .34) * np.exp(-(off / .40) ** 2), 0))
brine = brine * (1 - .30 * ink[..., None]) + np.array([.78, .72, .52]) * .42 * ink[..., None]
foam = np.exp(-((wet - .5) / .28) ** 2)[..., None]
cover = dry[..., None]
paint = brine * (1 - cover) + soil * cover
paint = paint * (1 - .55 * foam) + np.array([.12, .09, .07]) * .55 * foam
paint += .022 * grain[..., None]
store(os.path.join(out, 'world.jpg'), np.clip(paint, 0, 1), 'JPEG')

# --- numbers and names -------------------------------------------------------
small = np.zeros((h // 2, w // 2, 3), np.float32)
small[..., 0] = number[1::2, 1::2] / 255
small[..., 1] = 1 - dry[1::2, 1::2]
store(os.path.join(out, 'world_realms.png'), small, 'PNG')
entries = []
sy, sx = np.mgrid[-NORTH:FULL_H - NORTH:2, -WEST:FULL_W - WEST:2]
coarse = number[((sy + NORTH) * S + 1).astype(int), ((sx + WEST) * S + 1).astype(int)]
for i, text in enumerate(realms, 1):
    m = coarse == i
    if m.sum() < 6:
        entries.append(dict(name=text, x=0, y=0, area=int(m.sum() * 4), size=0, bend=0, angle=0, length=0))
        continue
    # Names follow the largest body of the territory, along its long axis, with a slight bend.
    field = blur(m.astype(np.float32), 5)
    main = components(m, np.zeros(m.shape + (1,), np.float32), 1)
    k, c = np.unique(main[m], return_counts=True)
    m = m & (main == k[c.argmax()])
    px, py, weight = sx[m].astype(float), sy[m].astype(float), field[m] ** 2 + 1e-3
    mx, my = np.average(px, weights=weight), np.average(py, weights=weight)
    cov = np.cov(np.stack([px - mx, py - my]), aweights=weight)
    angle = .5 * np.arctan2(2 * cov[0, 1], cov[0, 0] - cov[1, 1])
    round_ = np.linalg.eigvalsh(cov)
    angle = np.clip(angle, -.62, .62) * (1 if round_[1] > 1.5 * round_[0] else .3)
    a = (px - mx) * np.cos(angle) + (py - my) * np.sin(angle)
    b = (py - my) * np.cos(angle) - (px - mx) * np.sin(angle)
    lo, hi = np.percentile(a, (3, 97))
    mid = (lo + hi) / 2
    length = (hi - lo) * .84
    fit = np.polyfit(a - mid, b, 2, w=np.sqrt(weight)) if len(a) > 12 else np.zeros(3)
    bend = float(np.clip(fit[0], -.35 / max(length, 1), .35 / max(length, 1)))
    core = np.abs(a - mid) < length * .3
    height = np.percentile(b[core], 88) - np.percentile(b[core], 12) if core.any() else 6
    shift = float(np.median(b[core])) if core.any() else 0
    size = float(np.clip(min(length / (len(text) * .72), height * .55), 3.2, 27))
    entries.append(dict(name=text, x=round(mx + mid * np.cos(angle) - shift * np.sin(angle), 1), y=round(my + mid * np.sin(angle) + shift * np.cos(angle), 1),
                        area=int(m.sum() * 4), size=round(size, 1), bend=round(bend, 6), angle=round(float(angle), 3), length=round(float(length), 1)))
# The empire surrounds the sea; its name belongs on Anatolia rather than in the middle of the water.
for entry in entries:
    if entry["name"] == "OTTOMAN EMPIRE":
        entry.update(x=553, y=283, size=12.5, bend=.0004, angle=.05, length=158)
# Three names of the Andes would write over each other.
for entry in entries:
    entry.update({'SHUAR': dict(x=-390, y=590, size=9, bend=0, angle=.3, length=34), 'OMAGUA': dict(x=-343, y=583, size=13, bend=-.002, angle=.5, length=62),
                  'PERU': dict(x=-344, y=690, size=15, bend=.0012, angle=.75, length=160), 'BRAZIL': dict(x=-84, y=700, size=10, bend=-.002, angle=-.72, length=118)}.get(entry["name"], {}))
# Names set by hand on the older part of the sheet stay as they are.
kept = json.load(open(os.path.join(ROOT, 'Art/UI/Maps/world_names.json'), encoding='utf-8'))[:first]
entries[:len(kept)] = kept
json.dump(entries, open(os.path.join(out, 'world_names.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
print('DONE', len(realms))
