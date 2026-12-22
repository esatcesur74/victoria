"""Cuts the character renders into layers, so that the governor can be put together in the game.

blender --background --factory-startup --python tools/characters/governor_layers.py -- game/Art/UI/Characters

Writes body.png and head_0..9.png with a mask next to each:
body mask: R robe, G sash, B kaftan. Head mask: R cap, G beard, brows and hair.
"""
import json, os, sys
import bpy
import numpy as np

folder = os.path.abspath(sys.argv[sys.argv.index('--') + 1:][0])
out = os.path.join(folder, 'Governor')
os.makedirs(out, exist_ok=True)

def load(name):
    image = bpy.data.images.load(os.path.join(folder, name + '.png'))
    image.colorspace_settings.name = 'Non-Color'
    data = np.empty(len(image.pixels), np.float32)
    image.pixels.foreach_get(data)
    return data.reshape(image.size[1], image.size[0], 4)[::-1].copy()

def save(name, data):
    image = bpy.data.images.new(name, data.shape[1], data.shape[0], alpha=True)
    image.colorspace_settings.name = 'Non-Color'
    image.alpha_mode = 'CHANNEL_PACKED'
    image.pixels.foreach_set(np.clip(data, 0, 1)[::-1].astype(np.float32).ravel())
    image.filepath_raw = os.path.join(out, name + '.png')
    image.file_format = 'PNG'
    image.save()

def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)

def colour(p):
    rgb = p[..., :3]
    high, low = rgb.max(-1), rgb.min(-1)
    span = np.maximum(high - low, 1e-5)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    hue = np.where(high == r, ((g - b) / span) % 6, np.where(high == g, (b - r) / span + 2, (r - g) / span + 4)) * 60
    hue = np.where(hue > 180, hue - 360, hue)
    return hue, span / np.maximum(high, 1e-5), high

def blur(a, n):
    for _ in range(n):
        a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0)) / 3
        a = (a + np.roll(a, 1, 1) + np.roll(a, -1, 1)) / 3
    return a

def grid(p):
    return np.mgrid[0:p.shape[0], 0:p.shape[1]].astype(np.float32)

def pack(*layers):
    layers = [*layers] + [np.zeros_like(layers[0])] * (3 - len(layers))
    return np.stack([*layers, np.ones_like(layers[0])], -1)

def cap(p, last_row):
    hue, sat, value = colour(p)
    y, _ = grid(p)
    # Near the brow only the red of the cloth counts, skin is more orange.
    brow = step(last_row - 45, last_row - 35, y) * step(9, 14, hue) * (1 - step(60, 80, hue))
    # The cloth of the cap is one strong colour, the turban is pale and the face lies lower.
    return blur(step(.38, .55, sat) * step(.05, .10, value) * (1 - step(last_row - 6, last_row + 2, y)) * (1 - brow) * p[..., 3], 1)

def hair(p, eye, left, right):
    hue, sat, value = colour(p)
    y, x = grid(p)
    size = right - left
    luma = p[..., 0] * .3 + p[..., 1] * .59 + p[..., 2] * .11
    face = step(left - size * .15, left, x) * (1 - step(right, right + size * .1, x))
    below = step(eye + size * .16, eye + size * .32, y)
    return blur((1 - step(.17, .34, luma)) * face * below * p[..., 3], 1)

governor = load('governor')
y, x = grid(governor)
hue, sat, value = colour(governor)
skin = step(8, 14, hue) * (1 - step(28, 34, hue)) * step(.45, .6, value)
robe = (1 - step(9, 17, np.abs(hue + 1))) * step(.42, .56, sat) * step(300, 312, y)
sash = step(140, 155, np.where(hue < 0, hue + 360, hue)) * (1 - step(215, 235, np.where(hue < 0, hue + 360, hue))) * step(.12, .24, sat) * step(500, 520, y) * (1 - step(640, 660, y))
kaftan = step(24, 32, hue) * (1 - step(48, 56, hue)) * (1 - step(.42, .58, sat)) * step(.22, .34, value) * step(318, 330, y)
# The kaftan shows between the fur edges and at the cuff, the gold on the robe has the same colour.
fall = np.clip((y - 330) / 650, 0, 1)
front = step(-8, 2, x - (412 - 78 * fall)) * (1 - step(-2, 8, x - (536 + 62 * fall)))
cuff = step(328, 336, x) * (1 - step(404, 412, x)) * step(524, 532, y) * (1 - step(590, 600, y))
kaftan *= np.maximum(front, cuff)
opaque = governor[..., 3]
body = governor.copy()
# Without the head: everything above the collar, the beard stays hidden behind the new one.
body[..., 3] *= step(284, 291, y)
save('body', body)
save('body_mask', pack(robe * opaque, sash * opaque, kaftan * opaque * (1 - skin)))

# Name, left cheek, right ear, height of the eyes, foot of the beard and half its width, last row of the cap.
BASE = (425.0, 525.0, 241.0)
k = 1 / .736
HEADS = [
    ('steward', 110, 255, 273, 425, 66, 100), ('debasement', 118, 263, 264, 408, 54, 105),
    ('izmir_earthquake', 99, 264, 256, 440, 70, 24), ('bad_harvest', 95, 272, 232, 395, 58, 42),
    ('murad_ban', 91, 259, 245, 442, 56, 42), ('corsairs', 111, 276, 235, 402, 50, 212),
    ('celali_migration', 100, 270, 247, 452, 66, 30), ('plague', 109, 263, 275, 440, 68, 238),
    ('crete_war', 86, 231, 262, 402, 66, 0),
]
places = []
rows = slice(40, 372); columns = slice(380, 580)
crop = governor[rows, columns].copy()
yy, xx = grid(crop)
centre = 463 - 380
jaw = 1 - step(268, 282, yy + 40 - np.abs(xx - centre) * 0)
beard = 1 - step(.86, 1.0, np.hypot((xx - centre) / 42, (yy + 40 - 262) / 86))
crop[..., 3] *= np.maximum(jaw, beard)
save('head_0', crop)
save('head_0_mask', pack(cap(crop, 90), hair(crop, 201, 45, 145)))
places.append([380, 40, 200, 332])
for i, (name, left, right, eye, foot, half, last) in enumerate(HEADS, 1):
    p = load(name)
    left, right, eye, foot, half, last = (v * k for v in (left, right, eye, foot, half, last))
    yy, xx = grid(p)
    scale = (BASE[1] - BASE[0]) / (right - left)
    middle = left + (right - left) * .40
    jaw_row = eye + (right - left) * .46
    jaw = 1 - step(jaw_row - 6, jaw_row + 8, yy)
    beard = 1 - step(.84, 1.0, np.hypot((xx - middle) / half, (yy - jaw_row) / (foot - jaw_row)))
    p[..., 3] *= np.maximum(jaw, beard)
    save(f'head_{i}', p)
    save(f'head_{i}_mask', pack(cap(p, last) if last else np.zeros(p.shape[:2]), hair(p, eye, left, right)))
    places.append([round(BASE[0] - left * scale, 2), round(BASE[2] - eye * scale, 2), round(500 * scale, 2), round(625 * scale, 2)])
print('PLACES', json.dumps(places))

if len(sys.argv) > sys.argv.index('--') + 2:
    # A sheet of all looks, only to check the joins.
    def over(base, top, place):
        px, py, w, h = place
        gy, gx = grid(base)
        u, v = (gx + .5 - px) / w * top.shape[1] - .5, (gy + .5 - py) / h * top.shape[0] - .5
        inside = (u >= 0) & (v >= 0) & (u < top.shape[1] - 1) & (v < top.shape[0] - 1)
        soft = blur(top * np.concatenate([np.repeat(top[..., 3:], 3, -1), np.ones_like(top[..., 3:])], -1), 1)
        s = np.where(inside[..., None], soft[np.clip(v, 0, top.shape[0] - 1).astype(int), np.clip(u, 0, top.shape[1] - 1).astype(int)], 0)
        return base * (1 - s[..., 3:]) + s
    def read(n):
        im = bpy.data.images.load(os.path.join(out, n + '.png')); im.colorspace_settings.name = 'Non-Color'
        d = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(d)
        return d.reshape(im.size[1], im.size[0], 4)[::-1].copy()
    cells = []
    flat = body.copy(); flat[..., :3] *= flat[..., 3:]
    for i, place in enumerate(places):
        done = over(flat, read(f'head_{i}'), place)
        done = done[20:520, 270:690]
        done[..., :3] += .3 * (1 - done[..., 3:]); done[..., 3] = 1
        cells.append(done)
    sheet = np.concatenate([np.concatenate(cells[:5], 1), np.concatenate(cells[5:], 1)], 0)
    out = os.path.dirname(os.path.abspath(sys.argv[-1]))
    save(os.path.splitext(os.path.basename(sys.argv[-1]))[0], sheet)
