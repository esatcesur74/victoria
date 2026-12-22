"""Draws the repeating motifs of the robes: weave_<name>.png, 256x256 (R metal thread, G second colour).

blender --background --factory-startup --python tools/characters/weaves.py -- game/Art/UI/Characters/Governor
"""
import math, os, sys
import bpy
import numpy as np

out = os.path.abspath(sys.argv[sys.argv.index('--') + 1])
N, K = 256, 3
g = (np.arange(N * K) + .5) / (N * K)
X, Y = np.meshgrid(g, g)          # one repeat, Y down


def tile(f):
    """Largest of f over the neighbouring repeats, so motifs cross the seams."""
    return np.max([f(X + i, Y + j) for i in (-1, 0, 1) for j in (-1, 0, 1)], 0)


def ink(d, soft=.004):
    return np.clip(.5 - d / soft, 0, 1)


def disc(x, y, cx, cy, r):
    return np.hypot(x - cx, y - cy) - r


def petal(x, y, cx, cy, angle, length, width):
    c, s = math.cos(angle), math.sin(angle)
    u, v = (x - cx) * c + (y - cy) * s, -(x - cx) * s + (y - cy) * c
    t = np.clip(u / length, 0, 1)
    return np.maximum(np.abs(v) - width * np.sin(np.pi * t ** .8), np.maximum(-u, u - length))


def striped():
    second = ink(np.abs((X * 2) % 1 - .25) - .13, .02)
    thread = np.maximum(ink(np.abs((X * 2) % 1 - .25) - .155, .02) - second, ink(np.abs((X * 2) % 1 - .75) - .012, .02))
    # Small sprigs run down the broad stripe.
    sprig = tile(lambda x, y: np.max([ink(petal(x, y, .375 + i * .5, .27 + k * .5, -math.pi / 2 + t, .11, .016)) for i in (0, 1) for k in (0, 1) for t in (-.7, 0, .7)], 0))
    return np.maximum(thread, sprig), second


def sprigs():
    def f(x, y):
        o = []
        for cx, cy, s in ((.25, .30, 1), (.75, .80, 1)):
            for t in (-1.05, -.52, 0, .52, 1.05):
                o.append(ink(petal(x, y, cx, cy, -math.pi / 2 + t, .15 * (1 - .14 * abs(t)), .026)))
            o.append(ink(np.maximum(np.abs(x - cx - .02 * np.sin((y - cy) * 16)) - .006, np.maximum(cy - y, y - cy - .15))))
            o.append(ink(petal(x, y, cx, cy + .13, -.55, .11, .02)))
            o.append(ink(petal(x, y, cx, cy + .13, math.pi + .55, .11, .02)))
        return np.max(o, 0)
    def dots(x, y):
        return np.max([ink(disc(x, y, *c, .024)) for c in ((.25, .80), (.75, .30))], 0)
    return np.maximum(tile(f), tile(dots)), tile(lambda x, y: np.max([ink(disc(x, y, cx, cy - .005, .034)) for cx, cy in ((.25, .30), (.75, .80))], 0))


def ogival():
    # Two wavy stems that meet and part: the lattice of court brocades.
    wave = .25 - .235 * np.cos(2 * np.pi * Y)
    d = np.abs(np.abs(X - .5) - wave)
    lattice = ink(np.abs(d - .016) - .0065, .006)
    leaves = tile(lambda x, y: np.max([ink(petal(x, y, .5 + s * (.25 - .235 * math.cos(2 * math.pi * v)), v, a, .085, .018))
                                       for s in (-1, 1) for v, a in ((.18, -s * 1.1 - math.pi / 2 + s * .3), (.36, -s * .5 - math.pi / 2), (.64, s * .5 + math.pi / 2), (.82, s * 1.1 + math.pi / 2 - s * .3))], 0))
    def tulip(x, y):
        o = []
        for cx, cy in ((.5, .60), (0, .10), (1, .10)):
            o += [ink(petal(x, y, cx, cy, -math.pi / 2 + t, l, w)) for t, l, w in ((-.42, .24, .040), (.42, .24, .040), (0, .27, .036))]
            o.append(ink(np.maximum(np.abs(x - cx) - .007, np.maximum(cy - y, y - cy - .14))))
            o += [ink(petal(x, y, cx, cy + .13, a, .17, .022)) for a in (-.95, math.pi + .95)]
        return np.max(o, 0)
    heart = tile(lambda x, y: np.max([ink(petal(x, y, cx, cy - .03, -math.pi / 2, .17, .016)) for cx, cy in ((.5, .60), (0, .10), (1, .10))], 0))
    t = tile(tulip)
    return np.maximum(np.maximum(lattice, leaves), t * (1 - heart)), heart


def cintamani():
    def balls(x, y):
        o, i = [], []
        for cx, cy in ((.25, .25), (.75, .75)):
            for a in (-math.pi / 2, math.pi / 6, math.pi * 5 / 6):
                bx, by = cx + .078 * math.cos(a), cy + .078 * math.sin(a)
                o.append(ink(disc(x, y, bx, by, .056)) * (1 - ink(disc(x, y, bx, by + .016, .032))))
                i.append(ink(disc(x, y, bx, by + .022, .017)))
        return np.max(o + i, 0)
    def tiger(x, y):
        o = []
        for cx, cy in ((.75, .25), (.25, .75)):
            for k in (-.045, .045):
                w = .022 * np.sin(np.pi * np.clip((x - cx + .19) / .38, 0, 1)) ** .7
                o.append(ink(np.maximum(np.abs(y - cy - k - .022 * np.sin((x - cx) * 26)) - w, np.abs(x - cx) - .19)))
        return np.max(o, 0)
    return np.maximum(tile(balls), tile(tiger)), np.zeros_like(X)


def crescents():
    def f(x, y):
        o = []
        for cx, cy in ((.25, .25), (.75, .75)):
            o.append(ink(disc(x, y, cx, cy, .115)) * (1 - ink(disc(x, y, cx + .035, cy - .035, .088))))
        for cx, cy in ((.75, .25), (.25, .75)):
            a = np.arctan2(y - cy, x - cx)
            o.append(ink(np.hypot(x - cx, y - cy) - (.034 + .030 * np.abs(np.cos(a * 4)) ** 2)))
        return np.max(o, 0)
    return tile(f), np.zeros_like(X)


for name, f in dict(striped=striped, sprigs=sprigs, ogival=ogival, cintamani=cintamani, crescents=crescents).items():
    a = np.stack([*f(), np.zeros_like(X), np.ones_like(X)], -1)
    a = a.reshape(N, K, N, K, 4).mean((1, 3))
    im = bpy.data.images.new(name, N, N)
    im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(np.clip(a, 0, 1)[::-1].astype(np.float32).ravel())
    im.filepath_raw, im.file_format = os.path.join(out, f'weave_{name}.png'), 'PNG'
    im.save()
