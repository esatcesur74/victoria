"""Splits the governor's heads into faces and headwear, and prepares the cloth of the body for other weaves.

blender --background --factory-startup --python tools/characters/wardrobe_layers.py -- game/Art/UI/Characters/Governor

Reads body.png and head_1..9.png (see governor_layers.py). Writes, on the canvas of each head,
face_N.png + face_N_mask.png (R -, G hair and beard, B skin), hat_N.png + hat_N_mask.png (R cap, G wrapped cloth),
body_cloth.png (R robe, G kaftan, B their light without the woven motifs) and body_trim.png (R fur, G skin, B sash).
"""
import json, os, sys
import bpy
import numpy as np

here = os.path.abspath(sys.argv[sys.argv.index('--') + 1:][0])


def load(name):
    image = bpy.data.images.load(os.path.join(here, name + '.png'))
    image.colorspace_settings.name = 'Non-Color'
    data = np.empty(len(image.pixels), np.float32)
    image.pixels.foreach_get(data)
    return data.reshape(image.size[1], image.size[0], 4)[::-1].copy()


def save(name, data):
    image = bpy.data.images.new(name, data.shape[1], data.shape[0], alpha=True)
    image.colorspace_settings.name = 'Non-Color'
    image.alpha_mode = 'CHANNEL_PACKED'
    image.pixels.foreach_set(np.clip(data, 0, 1)[::-1].astype(np.float32).ravel())
    image.filepath_raw = os.path.join(here, name + '.png')
    image.file_format = 'PNG'
    image.save()


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def blur(a, n):
    for _ in range(n):
        a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0)) / 3
        a = (a + np.roll(a, 1, 1) + np.roll(a, -1, 1)) / 3
    return a


def colour(p):
    rgb = p[..., :3]
    high, low = rgb.max(-1), rgb.min(-1)
    span = np.maximum(high - low, 1e-5)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    hue = np.where(high == r, ((g - b) / span) % 6, np.where(high == g, (b - r) / span + 2, (r - g) / span + 4)) * 60
    return np.where(hue > 180, hue - 360, hue), span / np.maximum(high, 1e-5), high


def luma(p):
    return p[..., 0] * .3 + p[..., 1] * .59 + p[..., 2] * .11


def pack(*layers):
    layers = [*layers] + [np.zeros_like(layers[0])] * (3 - len(layers))
    return np.stack([*layers, np.ones_like(layers[0])], -1)


# --- faces and headwear ----------------------------------------------------
# Place of each head on the 960x1200 body, and the lower edge of its headwear there.
HEADS = {
    1: ((349.14, 52.72, 253.79, 317.24), [(424, 226), (425, 217), (430, 214), (450, 210.7), (470, 211), (495, 216), (505, 220), (523, 228), (560, 232)]),
    2: ((343.62, 58.93, 253.79, 317.24), [(426, 221), (429, 209), (440, 206), (467, 204.5), (492, 206), (509, 208), (518, 211), (520, 220), (560, 222)]),
    3: ((365, 85.85, 223.03, 278.79), [(424, 213), (427, 206), (430, 203.5), (447, 202.8), (462, 204), (475, 207), (495, 210), (510, 212), (521, 215), (523, 220), (560, 221)]),
    4: ((371.33, 109.93, 207.91, 259.89), [(430, 223), (433, 211), (442, 208.5), (467, 208.5), (485, 210), (497, 215.5), (510, 219), (517, 221), (519, 228), (560, 229)]),
    5: ((370.83, 95.17, 219.05, 273.81), [(425, 217), (427, 210), (430, 204.5), (445, 202), (455, 203), (467, 208), (480, 211.5), (495, 214.5), (510, 217), (520, 220), (524, 227), (560, 228)]),
    6: ((357.73, 98.58, 223.03, 278.79), [(429, 230), (431, 220), (437, 214.5), (455, 211), (475, 210.5), (490, 212.5), (505, 216), (517, 220), (519, 228), (560, 229)]),
    7: ((366.18, 95.71, 216.47, 270.59), [(424, 210), (425.5, 205.5), (445, 203.5), (475, 204.5), (500, 206.5), (515, 209.5), (523, 211), (525, 216), (560, 217)]),
    8: ((354.22, 62.43, 238.96, 298.7), [(430, 214.5), (432, 210), (437, 200.5), (447, 195), (455, 193), (480, 193.5), (492, 197.5), (505, 206.5), (512, 211.5), (519, 214.5), (521, 218), (560, 219)]),
    9: ((365.69, 60.31, 253.79, 317.24), [(425, 218), (427, 210), (432, 206.5), (444, 205), (446, 209), (453, 209), (455, 205), (470, 205.5), (490, 210.5), (515, 217.5), (520, 220.5), (524, 229), (528, 230), (529, 330)]),
}
BUTTONS = {1: (283, 538, 12), 4: (294, 466, 25), 6: (301, 470, 22)}   # of the old clothes, beside the beard
REST = 207.  # all headwear is brought to this height over the middle of the brow
info = {}
for i, ((px, py, w, h), line) in HEADS.items():
    p, old = load(f'head_{i}'), load(f'head_{i}_mask')
    rows, cols = p.shape[:2]
    x = px + (np.arange(cols) + .5) / cols * w
    y = py + (np.arange(rows) + .5) / rows * h
    lx, ly = zip(*line)
    edge = np.interp(x, lx, ly)
    e = (edge - py) / h * rows                       # the edge in rows of the picture
    yy, xx = np.mgrid[0:rows, 0:cols].astype(np.float32)
    above = 1 - step(-1, 1.5, yy - e[None])
    hue, sat, value = colour(p)

    hat = p.copy()
    hat[..., 3] *= above
    cap = old[..., 0] * above
    wrap = (1 - step(.30, .42, sat)) * step(.10, .22, value) * (1 - cap) * above
    if i == 6:                                       # wrapped in red cloth: no separate cap
        wrap = np.maximum(wrap, step(.4, .6, sat) * step(.05, .1, value) * above)
        cap *= 0
    if i in (8, 9):
        wrap *= 0
    # The gap between head and cloth stays dark whatever the dye.
    save(f'hat_{i}', hat)
    save(f'hat_{i}_mask', pack(cap, blur(wrap, 1)))
    solid = lambda m: float((luma(p) * m * hat[..., 3]).sum() / max(1, (m * hat[..., 3]).sum()))

    # The brow goes on under the headwear, mirrored at the edge and falling into shade.
    source = np.where(yy < e[None] + 2, 2 * (e[None] + 2) - yy, yy)
    row = np.clip(source, 0, rows - 1).astype(int)
    col = np.broadcast_to(np.arange(cols), row.shape)
    face, hair = p[row, col].copy(), old[row, col, 1]
    reach = 15 / h * rows
    face[..., 3] *= 1 - step(reach - 3, reach, e[None] - yy)
    shade = 1 - .35 * step(0, reach * .6, e[None] - yy)
    face[..., :3] *= shade[..., None]
    fh, fs, fv = colour(face)
    by = py + (yy + .5) / rows * h
    # Buttons and collars of the old clothes beside the beard.
    if i == 9:                                       # the cap's flap is not his; the collar hides the beard of the body
        face[..., 3] *= 1 - np.maximum(step(313, 317, xx), step(284, 288, xx) * step(398, 403, yy))
        hair *= np.maximum(1 - step(300, 330, yy), 1 - step(.8, 1.1, np.hypot((xx - 196) / 66, (yy - 440) / 34)))
    if i in BUTTONS:
        cx, cy, r = BUTTONS[i]
        face[..., 3] *= step(r - 3, r + 3, np.hypot(xx - cx, yy - cy))
    skin = step(2, 8, fh) * (1 - step(32, 40, fh)) * step(.16, .30, fs) * step(.10, .24, fv) * (1 - hair)
    save(f'face_{i}', face)
    save(f'face_{i}_mask', pack(np.zeros_like(hair), hair, blur(skin, 2)))
    info[i] = dict(place=[px, py, w, h], drop=round(REST - float(np.interp(465, lx, ly)), 2), cap=round(solid(cap), 3), wrap=round(solid(wrap), 3))
print('INFO', json.dumps(info))

# --- the cloth of the body --------------------------------------------------
body, mask = load('body'), load('body_mask')
rows, cols = body.shape[:2]
y, x = np.mgrid[0:rows, 0:cols].astype(np.float32)
hue, sat, value = colour(body)
light, solid = luma(body), body[..., 3]
fall = np.clip((y - 330) / 650, 0, 1)
gold = step(22, 28, hue) * (1 - step(50, 56, hue)) * step(.42, .52, sat) * step(.14, .22, value)
left, right = 412 - 78 * fall, 536 + 62 * fall
front = step(-8, 2, x - left) * (1 - step(-2, 8, x - right))
cuff = step(328, 336, x) * (1 - step(404, 412, x)) * step(524, 532, y) * (1 - step(590, 600, y))
hand = step(8, 14, hue) * (1 - step(28, 34, hue)) * step(.28, .36, value) * (1 - step(.60, .70, sat))
near = lambda cx, cy, r: 1 - step(r * .85, r, np.hypot(x - cx, y - cy))
skin = blur((hand * np.maximum(np.maximum(near(415, 592, 62), near(508, 292, 44)), near(645, 700, 75)) > .5).astype(np.float32), 1) * solid
dagger = (np.abs((x - 487) + (y - 480) * .27) < 14) & (y > 474) & (y < 594) & ((sat > .46) | (value < .42))
dagger = blur(blur(dagger.astype(np.float32), 2) > .3, 1)
teal = np.where(hue < 0, hue + 360, hue)
sash = np.maximum(mask[..., 1], blur((step(140, 155, teal) * (1 - step(215, 235, teal)) * step(.12, .24, sat) * step(490, 494, y) * (1 - step(640, 660, y)) > .5).astype(np.float32), 1))
close = lambda m, n: step(.35, .55, blur((m > .4).astype(np.float32), n))
kaftan = close(mask[..., 2] + gold * np.maximum(front, cuff) * (1 - sash), 5) * np.maximum(front, cuff) * step(328, 336, y)
kaftan *= solid * (1 - skin) * (1 - np.clip(sash * 2, 0, 1)) * (1 - dagger)
taken = np.clip(kaftan + skin + np.clip(sash * 2, 0, 1) + dagger, 0, 1)
seed = np.maximum(close(mask[..., 0] + gold * (1 - np.maximum(front, cuff)), 5), 0) * (1 - np.maximum(front, cuff) * step(330, 340, y))
band = np.maximum(step(-50, -40, x - right) * (1 - step(26, 38, x - right)), (1 - step(24, 34, x - left)) * step(-75, -60, x - left) * (1 - step(560, 600, y)))
band = np.maximum(band, (x < 332) * step(820, 850, y) * (1 - step(.5, .65, sat)))
brown = 1 - step(.42, .54, value)
hilt = (np.abs((x - 487) + (y - 480) * .27) < 22) & (y > 468) & (y < 600)
fur = blur(band * brown * (1 - hilt) * (1 - taken) * (1 - np.clip(seed * 1.5, 0, 1)) * step(300, 306, y) * solid, 1)
belt = (x > left - 6) * (x < right + 6) * step(486, 492, y) * (1 - step(600, 640, y))
robe = (1 - taken) * (1 - fur) * (1 - belt) * solid * step(318, 326, y) * np.maximum(seed, 1 - np.maximum(front, cuff))
robe = np.maximum(robe, mask[..., 0] * (1 - taken) * solid)      # what still shows red at the collar


def plain(clean, whole):
    """Light of the cloth, with the motifs filled from the threads around them."""
    total, weight = light * clean, clean.copy()
    out, known = np.zeros_like(light), np.zeros_like(light)
    for n in (0, 2, 4, 8, 14):
        t, k = (blur(total, n), blur(weight, n)) if n else (total, weight)
        good = np.clip(k * 3, 0, 1) if n else step(.9, 1, k)
        out += (1 - known) * good * t / np.maximum(k, 1e-4)
        known += (1 - known) * good
    return blur(np.where(known > .02, out / np.maximum(known, .02), light), 1)


erode = lambda m: (blur((m > .8).astype(np.float32), 2) > .97).astype(np.float32)
threads = erode(kaftan) * (light > blur(light * kaftan, 6) / np.maximum(blur(kaftan, 6), 1e-3) * .985)
robe_light, kaftan_light = plain(erode(mask[..., 0]), robe), plain(threads, kaftan)
# The filled places take the soft light around them, the folds stay.
robe_light = blur(robe_light * robe, 3) / np.maximum(blur(robe, 3), .05)
flat = np.where(kaftan > robe, kaftan_light, robe_light)
save('body_cloth', pack(robe, kaftan, flat))
save('body_trim', pack(fur, skin, sash * solid))
mean = lambda m, l: round(float((l * m).sum() / m.sum()), 3)
print('BODY', 'robe', mean(robe, robe_light), 'kaftan', mean(kaftan, kaftan_light), 'fur', mean(fur, light), 'skin', mean(skin, light))
