"""Bakes the map of the new game: natural land without any flag on it, and the data the shader colours it by.

Writes start.jpg (12000x6240) and start_realms.png (6000x3120: R realm id, G distance to the frontier, B distance to the coast)
on the sheet of WorldSheet.Place, which begins 800 units west and 112 units north of its zero. Realm ids are those of world_realms.png, plus two small republics, one fortress and one pashalik that have none there.

Needs beside it, in the folder given as the argument (none of them is kept in the repository):
  dem.npy, dem.txt                    terrarium tiles of zoom 6 joined to one height field (this script fetches them)
  earth-blue-marble.jpg               NASA Blue Marble, equirectangular
  ne_10m_rivers_lake_centerlines.json, ne_10m_lakes.json   Natural Earth 1:10m as GeoJSON
"""
import io, json, math, os, sys, urllib.request
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

W, H = 12000, 6240
WEST, NORTH = 800, 112      # units of the sheet before its zero
work, maps = sys.argv[1], os.path.join(os.path.dirname(__file__), '../../game/Art/UI/Maps')
Image.MAX_IMAGE_PIXELS = None
lon = (((np.arange(W) + .5) / 5) - WEST - 236.863) / 8.15123
lat = (563.034 + NORTH - (np.arange(H) + .5) / 5) / 7.50625
at = lambda a, b: ((WEST + 236.863 + 8.15123 * a) * 5, (NORTH + 563.034 - 7.50625 * b) * 5)
rng = np.random.default_rng(5)
blur = lambda a, s: nd.gaussian_filter(a, s, truncate=3)


def heights():
    z, n = 6, 64
    column = lambda a: int((a + 180) / 360 * n)
    row = lambda a: min(n - 1, max(0, int((1 - math.asinh(math.tan(math.radians(max(-85, min(85, a))))) / math.pi) / 2 * n)))
    x0, x1, y0, y1 = column(lon[0] - .3), column(lon[-1] + .3), row(lat[0] + .3), row(lat[-1] - .3)

    def tile(t):
        data = urllib.request.urlopen(f'https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{t[0]}/{t[1]}.png', timeout=30).read()
        i = np.asarray(Image.open(io.BytesIO(data)).convert('RGB')).astype(np.float32)
        return t, i[..., 0] * 256 + i[..., 1] + i[..., 2] / 256 - 32768
    field = np.zeros(((y1 - y0 + 1) * 256, (x1 - x0 + 1) * 256), np.float32)
    with ThreadPoolExecutor(24) as pool:
        for (x, y), h in pool.map(tile, [(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)]):
            field[(y - y0) * 256:(y - y0 + 1) * 256, (x - x0) * 256:(x - x0 + 1) * 256] = h
    np.save(f'{work}/dem.npy', field)
    open(f'{work}/dem.txt', 'w').write(f'{x0} {y0} {z}')


def cloud(spec):
    """Soft noise around zero: (cell, weight) pairs."""
    return (sum(np.asarray(Image.fromarray(rng.random((H // s + 2, W // s + 2)).astype(np.float32)).resize((W, H), Image.BICUBIC)) * a for s, a in spec) - .5).astype(np.float32)


if not os.path.exists(f'{work}/dem.npy'): heights()
field = np.load(f'{work}/dem.npy')
x0, y0, z = map(int, open(f'{work}/dem.txt').read().split())
X = ((lon + 180) / 360 * 2 ** z - x0) * 256 - .5
Y = ((1 - np.arcsinh(np.tan(np.radians(lat))) / math.pi) / 2 * 2 ** z - y0) * 256 - .5


def sampled(rows):
    yy, xx = np.meshgrid(Y[rows], X, indexing='ij')
    return nd.map_coordinates(field, [yy, xx], order=1, mode='nearest')


with ThreadPoolExecutor(4) as pool: h = np.concatenate(list(pool.map(sampled, np.array_split(np.arange(H), 16)))).astype(np.float32)
LAT, LON = lat[:, None], lon[None]
box = lambda a, b, c, d: (LON > a) & (LON < b) & (LAT > c) & (LAT < d)
caspian = box(45, 56, 35, 50.5)
h = np.where(caspian, np.where(h < -27, -60, np.maximum(h, 3)), h)
# Land that lies below the sea and is dry all the same.
dry = box(3.3, 9.5, 50.8, 54) & (h > -7) | box(5, 10, 32.5, 35) | box(25, 30, 28, 30.6) | box(38, 40.9, 12, 14.6) | box(70, 100, 28, 60) | box(135, 142, -33, -26) | box(35, 36, 30.6, 33.2) | box(-117, -115, 32.4, 34)
h = np.where(dry & (h <= 0), 6, h)
# The tiles know the rock under the ice of Greenland, which lies below the sea. Here the ice lies on it.
ice = Image.new('L', (W, H))
ImageDraw.Draw(ice).polygon([at(a, b) for a, b in [(-52, 67), (-50, 64), (-45, 61.4), (-42, 64), (-35.5, 67), (-28, 69.6), (-26, 72), (-23, 75.5), (-22, 79), (-26, 81), (-36, 82), (-50, 81), (-59, 80.6), (-62, 79), (-66, 78),
                                               (-68, 77), (-60, 76.3), (-56, 74), (-53, 71.6), (-50.5, 70), (-50, 68.5)]], fill=255)
sheet_ = nd.gaussian_filter(np.asarray(ice)[:1500, 2500:5000].astype(np.float32) / 255, 18)
h[:1500, 2500:5000] = np.where(sheet_ > .3, np.maximum(h[:1500, 2500:5000], 2700 * sheet_), h[:1500, 2500:5000])
del ice, sheet_
# Nobody had seen the land of the far south: it stays water.
h = np.where(LAT < -59, np.minimum(h, -3400), h)
lab, _ = nd.label(h <= 0)
big = np.bincount(lab.ravel()) > 700
big[0] = False
sea = big[lab]
h = np.where(sea, np.minimum(h, -1), np.maximum(h, 2)).astype(np.float32)
del lab, field
coast = (nd.distance_transform_edt(sea) - nd.distance_transform_edt(~sea)).astype(np.float32)   # positive on the water
print('relief')

# Light from the north west over the relief, darker in the valleys.
ground = np.where(sea, 0, h).astype(np.float32)
soft = blur(ground, 1.15)
nx, ny = -nd.sobel(soft, 1) / 8 * .0052, -nd.sobel(soft, 0) / 8 * .0052
shade = np.clip((nx * -.52 + ny * -.52 + .68) / np.sqrt(1 + nx * nx + ny * ny) / .68, .3, 1.6)
low = np.asarray(Image.fromarray(ground).resize((W // 4, H // 4), Image.BOX))
low = np.asarray(Image.fromarray(blur(low, 4.4)).resize((W, H), Image.BILINEAR))
shade = (shade * np.clip(1 + (ground - low) / 2600, .75, 1.2)).astype(np.float32)
del nx, ny, soft, low, ground

# Colours of the land from above. The tint of the sea is replaced by the colour of the nearest inland place.
photo = Image.open(f'{work}/earth-blue-marble.jpg').convert('RGB')
iw, ih = photo.size
land = np.asarray(photo.resize((W, H), Image.BICUBIC, box=((lon[0] + 180) / 360 * iw, (90 - lat[0]) / 180 * ih, (lon[-1] + 180) / 360 * iw, (90 - lat[-1]) / 180 * ih))).astype(np.float32) / 255
for a, b, c, d in ((42.7, 43.9, 33.3, 34.7), (43.2, 44.3, 32.2, 33.4)):   # reservoirs of our own time
    (l, t), (r, b_) = at(a, d), at(b, c)
    l, t, r, b_ = map(int, (l, t, r, b_))
    mask = np.zeros((b_ - t, r - l), np.float32)
    mask[8:-8, 8:-8] = 1
    mask = blur(mask, 4)[..., None]
    land[t:b_, l:r] = land[t:b_, l:r] * (1 - mask) + land[t:b_, l - 70:r - 70] * mask
inland = coast < -10
near = nd.distance_transform_edt(~inland, return_distances=False, return_indices=True)
filled = land[near[0], near[1]]
del near
for i in range(3): land[..., i] = np.where(inland, land[..., i], blur(filled[..., i], 3.5))
del filled, inland
land = land ** .70 * 1.22
wood = blur(np.clip((land[..., 1] - np.maximum(land[..., 0], land[..., 2])) * 14 + .35, 0, 1), 3)
grey = land.mean(-1, keepdims=True)
land = (grey + (land - grey) * 1.45) * np.array([1.06, 1, .84], np.float32)
patch = cloud(((85, .4), (27, .3), (8, .3)))
land *= (1 + .2 * patch)[..., None]
# Woods: small crowns, lit from the same side as the hills.
crowns = blur((rng.random((H, W), np.float32) < .028) * rng.random((H, W), np.float32), 1.7)
crowns /= crowns.max()
crowns -= np.roll(crowns, (2, 2), (0, 1))
wood = np.clip(wood * 1.5 - .55 + patch * 1.3, 0, 1)
land = land * (1 - .3 * wood[..., None]) + (wood * crowns * 1.5)[..., None] * np.array([.75, 1, .45], np.float32)
land = np.clip(land * shade[..., None] ** 1.05, 0, 1.2)
del wood, crowns, shade
ice = (np.clip(blur((box(-58, -10, 59.6, 84) & (h > 700)).astype(np.float32), 9) * 1.2, 0, 1))[..., None]   # Greenland stays white
# The winter white of the northern plains becomes steppe; the bright deserts come down to ochre.
grey = land.mean(-1, keepdims=True)
white = np.clip((grey - .42) / .3, 0, 1) * np.clip(1 - (land.max(-1, keepdims=True) - land.min(-1, keepdims=True)) * 3.2, 0, 1) * np.clip((LAT[..., None] - 44) / 6, 0, 1) * .85 * (1 - ice)
land = land * (1 - white) + white * np.array([.40, .41, .25], np.float32) * (.55 + .6 * grey)
grey = land.mean(-1, keepdims=True)
land = land / (1 + .75 * np.clip(grey - .18, 0, None)) * .98
grey = land.mean(-1, keepdims=True)
land = (grey + (land - grey) * (1 - .22 * np.clip((grey - .3) * 3, 0, 1))).astype(np.float32)
print('land')

lines, lakes = Image.new('L', (W, H)), Image.new('L', (W, H))
pen = ImageDraw.Draw(lines)
for f in json.load(open(f'{work}/ne_10m_rivers_lake_centerlines.json'))['features']:
    rank, g = f['properties'].get('scalerank', 9), f['geometry']
    if g is None or rank > 5: continue
    for l in g['coordinates'] if g['type'] == 'MultiLineString' else [g['coordinates']]:
        pen.line([at(p[0], p[1]) for p in l], fill=255 if rank < 4 else 190, width=max(2, int(4.6 - rank * .5)), joint='curve')
pen = ImageDraw.Draw(lakes)
made = ('Nasser', 'Volta', 'Kariba', 'Assad', 'Atat', 'Rybinsk', 'Kuybyshev', 'Volgograd', 'Tsimlyansk', 'Kakhovka', 'Kremenchuk', 'Reservoir', 'Cahora', 'Bratsk', 'Kainji',
        'Guri', 'Itaip', 'Sobradinho', 'Tucuru', 'Smallwood', 'Mead', 'Powell', 'Sakakawea', 'Oahe', 'Fort Peck', 'Salton', 'Williston', 'Manicouagan', 'Caniapiscau', 'Furnas', 'Balbina')
for f in json.load(open(f'{work}/ne_10m_lakes.json'))['features']:
    p, g = f['properties'], f['geometry']
    if g is None or p.get('scalerank', 9) > 5 or 'Reserv' in str(p.get('featurecla')) or any(n in str(p.get('name')) for n in made): continue
    for q in g['coordinates'] if g['type'] == 'MultiPolygon' else [g['coordinates']]: pen.polygon([at(c[0], c[1]) for c in q[0]], fill=255)
fresh = (np.maximum(blur(np.asarray(lines).astype(np.float32) / 255, .8), blur(np.asarray(lakes).astype(np.float32) / 255, .8)) * .62)[..., None]
land = land * (1 - fresh) + fresh * np.array([.07, .27, .33], np.float32)
del fresh, lines, lakes

# Water: bright over the shelves, dark over the deep, with a slow swell and a line of foam.
off = np.clip(coast, 0, None)
deep = blur(1 - np.clip(-h / 2800, 0, 1) ** .5, 2)[..., None]
water = np.array([.020, .135, .225], np.float32) * (1 - deep) + np.array([.075, .40, .47], np.float32) * deep + np.exp(-off / 10)[..., None] * np.array([.17, .24, .19], np.float32)
swell = nd.gaussian_filter(rng.random((H, W), np.float32), (1.1, 5.5), truncate=3)
swell = (swell - swell.mean()) / swell.std()
roll = nd.gaussian_filter(rng.random((H // 8, W // 8)).astype(np.float32), (3, 9))
roll = np.asarray(Image.fromarray((roll - roll.mean()) / roll.std()).resize((W, H), Image.BICUBIC))
water *= (1 + .055 * swell + .07 * roll)[..., None]
water += np.clip(swell + .8 * roll - 2.5, 0, 1.5)[..., None] * np.array([.10, .13, .12], np.float32)
foam = (np.clip(1 - np.abs(off - 1.8) / 1.3, 0, 1) * .42)[..., None]
water = water * (1 - foam) + foam * np.array([.88, .95, .90], np.float32)
side = np.clip(coast / 1.6 + .5, 0, 1)[..., None]
sheet = np.clip(land * (1 - side) + water * side, 0, None)
sheet = sheet / (1 + .18 * sheet) * 1.16 * np.array([1.03, 1, .95], np.float32)
Image.fromarray((np.clip(sheet, 0, 1) ** .94 * 255).astype(np.uint8)).save(f'{maps}/start.jpg', quality=88)
print('sheet')
del land, water, sheet, side, swell, roll, foam, off, deep

# Realms, twice as fine as the old sheet, reaching over the sea to the nearest land.
ids = np.asarray(Image.open(f'{maps}/world_realms.png').convert('RGB'))[..., 0].copy()
half = lambda a, b: tuple(v / 4 for v in at(a, b))
holes = nd.binary_closing(ids == 17, iterations=26) & ((ids == 0) | (ids == 37))
ids[holes] = 17
reach = nd.distance_transform_edt(ids == 0, return_distances=False, return_indices=True)
ids = np.kron(ids[reach[0], reach[1]], np.ones((2, 2), np.uint8))
best, realm = np.zeros(ids.shape, np.float32), np.zeros(ids.shape, np.uint8)
for i, part in enumerate(nd.find_objects(ids), 1):
    if part is None: continue
    part = tuple(slice(max(0, s.start - 14), s.stop + 14) for s in part)
    f = blur((ids[part] == i).astype(np.float32), 3)
    won = f > best[part]
    best[part][won] = f[won]
    realm[part][won] = i
republics = {
    110: [[(9.7, 45.4), (10.3, 46.1), (11.2, 46.1), (12.2, 46.6), (13.5, 46.4), (13.4, 45.4), (12.2, 44.8), (10.8, 45.1)],
          [(14.2, 45.0), (15.6, 44.3), (17.0, 43.3), (16.6, 43.0), (14.0, 44.2)], [(23.3, 35.8), (26.5, 35.6), (26.5, 34.7), (23.3, 34.9)]],
    # The fortress of the Portuguese and the country a day's walk around it. The sultans hold the rest.
    112: [[(101.55, 2.5), (102.1, 2.95), (102.8, 2.75), (103.0, 2.1), (102.55, 1.6), (101.7, 1.85)]],
    # The pashalik along the bend of the Niger, from Djenné to Gao.
    113: [[(-5.3, 13.4), (-4.1, 13.5), (-3.6, 15.0), (-1.6, 15.7), (0.3, 15.2), (1.0, 16.2), (0.2, 17.3), (-1.7, 17.9), (-3.4, 17.9), (-4.7, 16.7), (-5.3, 15.2)]],
    111: [[(3.2, 51.35), (4.3, 51.45), (5.8, 51.6), (6.2, 52.0), (7.1, 52.4), (7.2, 53.6), (4.5, 53.7), (3.2, 51.9)]],
}
for i, parts in republics.items():
    for p in parts:
        im = Image.new('L', (W // 2, H // 2))
        ImageDraw.Draw(im).polygon([tuple(v / 2 for v in at(*c)) for c in p], fill=255)
        realm[blur(np.asarray(im).astype(np.float32) / 255, 1.6) > .5] = i
edge = np.zeros(realm.shape, bool)
edge[:, 1:] |= realm[:, 1:] != realm[:, :-1]
edge[1:] |= realm[1:] != realm[:-1]
frontier = nd.distance_transform_edt(~edge)
shore = np.asarray(Image.fromarray(coast).resize((W // 2, H // 2), Image.BOX)) / 2
Image.fromarray(np.dstack([realm, np.clip(frontier * 5, 0, 255).astype(np.uint8), np.clip(128 + shore * 8, 0, 255).astype(np.uint8)])).save(f'{maps}/start_realms.png', optimize=True)
