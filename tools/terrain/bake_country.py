"""Bakes the eroded country around each city.

blender --background --factory-startup --python tools/terrain/bake_country.py -- <city> <output folder>

The PNG covers 720 x 720 world units around the city at 1024 x 1024 pixels.
R, G: height as 16 bits (0 = -12, 65535 = +116 units). B: running water. A: loose sediment.
Everything is generated here from noise and simulated rainfall; no survey data is used.
"""
import struct
import sys
import zlib
import numpy as np

SPAN, SIZE, LOW, HIGH = 720.0, 1024, -12.0, 116.0


def fade(t):
    return t * t * t * (t * (t * 6 - 15) + 10)


def noise(x, z, seed):
    rng = np.random.default_rng(seed)
    angle = rng.uniform(0, 2 * np.pi, (256, 256))
    gx, gz = np.cos(angle), np.sin(angle)
    i, j = np.floor(x).astype(int), np.floor(z).astype(int)
    u, v = x - i, z - j

    def corner(a, b):
        p, q = (i + a) & 255, (j + b) & 255
        return gx[q, p] * (u - a) + gz[q, p] * (v - b)
    s, t = fade(u), fade(v)
    top = corner(0, 0) * (1 - s) + corner(1, 0) * s
    low = corner(0, 1) * (1 - s) + corner(1, 1) * s
    return 1.5 * (top * (1 - t) + low * t)


def fbm(x, z, scale, seed, octaves=6, gain=.5):
    total, amp, norm = 0, 1, 0
    for k in range(octaves):
        f = 2.03 ** k / scale
        total = total + amp * noise(x * f + 17.3 * k, z * f - 9.1 * k, seed + k)
        norm += amp
        amp *= gain
    return total / norm


def ridged(x, z, scale, seed, octaves=6):
    total, amp, weight, norm = 0, 1, 1, 0
    for k in range(octaves):
        f = 2.07 ** k / scale
        r = (1 - np.abs(noise(x * f - 5.7 * k, z * f + 3.9 * k, seed + k))) ** 2
        r = r * weight
        weight = np.clip(r * 1.7, 0, 1)
        total = total + amp * r
        norm += amp
        amp *= .5
    return total / norm


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def blur(a):
    p = np.pad(a, 1, mode='edge')
    p = p[:-2] * .25 + p[1:-1] * .5 + p[2:] * .25
    return p[:, :-2] * .25 + p[:, 1:-1] * .5 + p[:, 2:] * .25


def resize(a, n):
    m = a.shape[0]
    p = np.clip((np.arange(n) + .5) * m / n - .5, 0, m - 1.001)
    i = p.astype(int)
    t = p - i
    a = a[i] * (1 - t)[:, None] + a[i + 1] * t[:, None]
    return a[:, i] * (1 - t) + a[:, i + 1] * t


def erode(h, cell, drops, steps, rng, rate=.32, soft=None):
    """Batches of water drops carry soil downhill. Heights and cell size share the same unit."""
    n = h.shape[0]
    h = h / cell
    water, silt = np.zeros(n * n), np.zeros(n * n)
    batch = max(2048, n * n // 20)
    for _ in range(max(1, drops // batch)):
        x, z = rng.uniform(1, n - 2.01, batch), rng.uniform(1, n - 2.01, batch)
        dx, dz = np.zeros(batch), np.zeros(batch)
        speed, wet, load = np.ones(batch), np.ones(batch), np.zeros(batch)
        for _ in range(steps):
            i, j = x.astype(int), z.astype(int)
            u, v = x - i, z - j
            at = j * n + i
            f = h.ravel()
            a, b, c, d = f[at], f[at + 1], f[at + n], f[at + n + 1]
            gx = (b - a) * (1 - v) + (d - c) * v
            gz = (c - a) * (1 - u) + (d - b) * u
            here = (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + d * u) * v
            dx, dz = dx * .08 - gx * .92, dz * .08 - gz * .92
            size = np.sqrt(dx * dx + dz * dz) + 1e-9
            dx, dz = dx / size, dz / size
            nx, nz = np.clip(x + dx, 1, n - 2.01), np.clip(z + dz, 1, n - 2.01)
            p, q = nx.astype(int), nz.astype(int)
            s, t = nx - p, nz - q
            to = q * n + p
            there = (f[to] * (1 - s) + f[to + 1] * s) * (1 - t) + (f[to + n] * (1 - s) + f[to + n + 1] * s) * t
            fall = there - here
            hold = np.maximum(-fall, .012) * speed * wet * 5
            drop = np.where(fall > 0, np.minimum(fall, load), np.where(load > hold, (load - hold) * .28, 0))
            dig = np.where((fall <= 0) & (load <= hold), np.minimum((hold - load) * rate, np.maximum(-fall, 0)), 0)
            if soft is not None:
                dig = dig * soft.ravel()[at]
            # Drops sharing a cell share its soil, otherwise one step could dig a bottomless pit.
            crowd = np.maximum(1, np.bincount(at, minlength=n * n)[at] * .9)
            dig, drop = dig / crowd, drop / crowd
            load = load + dig - drop
            change = drop - dig
            delta = np.zeros(n * n)
            for off, w in ((0, (1 - u) * (1 - v)), (1, u * (1 - v)), (n, (1 - u) * v), (n + 1, u * v)):
                delta += np.bincount(at + off, change * w, n * n)
            water += np.bincount(at, wet, n * n)
            silt += np.bincount(at, drop, n * n)
            h = h + .55 * delta.reshape(n, n) + .45 * blur(delta.reshape(n, n))
            speed = np.sqrt(np.maximum(speed * speed - fall * 2, .01))
            speed = np.minimum(speed, 6)
            wet = wet * .975
            x, z = nx, nz
    return h * cell, water.reshape(n, n), silt.reshape(n, n)


def slump(h, cell, limit, rounds):
    for _ in range(rounds):
        for axis, sign in ((0, 1), (0, -1), (1, 1), (1, -1)):
            d = h - np.roll(h, sign, axis)
            edge = [slice(None)] * 2
            edge[axis] = 0 if sign > 0 else -1
            d[tuple(edge)] = 0
            move = np.maximum(d - limit * cell, 0) * .22
            h = h - move + np.roll(move, -sign, axis)
    return h


# Coast and river lines repeat the formulas of Port.cs and Port.Regions.cs.
def izmir_shore(x):
    x = np.clip(x, -96, 96)
    cape = step(18, 39, np.abs(x))
    return 12 + 3 * np.sin(x * .115) + .004 * x * x + cape * 7


def izmir_stream(z):
    return -19.4 + 1.05 * np.sin(z * .44) + step(26, 44, -z) * 7 * np.sin(.20 * z)


def massif(x, z, scale, seed):
    """Broad summits joined by sharp crests, without the closed basins of a pure ridge pattern."""
    broad = np.clip(fbm(x, z, scale, seed + 60, 3) * .9 + .52, 0, 1.2)
    return broad * (.42 + .75 * ridged(x, z, scale * .55, seed, 6))


def country(city, x, z):
    """Initial relief before rain, and the steepest stable slope."""
    wx = x + 26 * fbm(x, z, 120, 900, 3)
    wz = z + 26 * fbm(x, z, 120, 950, 3)
    if city == 'Izmir':
        back = step(48, 175, -z)
        side = step(62, 170, np.abs(x)) * step(75, 0, z)
        far = step(180, 262, z + 16 * fbm(x, z, 90, 40, 4))
        valley = 1 - .80 * np.exp(-((x - izmir_stream(np.maximum(z, -150))) / 26) ** 2) * step(290, 130, -z)
        mass = np.maximum(back * valley, side)
        crest = massif(wx, wz, 150, 11)
        land = mass * (10 + 74 * crest ** 1.15) + 4.5 * step(35, 90, np.hypot(x, z + 4)) * (fbm(x, z, 38, 71, 5) + .35)
        across = far * (5 + 50 * massif(wx, wz, 170, 31) ** 1.2) - 9 * (1 - far)
        # The sea floor falls away smoothly, a step here would be carved into false gullies.
        return np.where(z > 120, across, land * step(118, 75, z) - 9 * step(75, 118, z)), 1.05
    if city == 'Isfahan':
        river = np.abs(z - (31 + 1.7 * np.sin(x * .12) - .03 * x))
        edge = np.hypot(x * .92, z + 4)
        mass = step(58, 190, edge) * step(16, 95, river)
        near = 1 - .55 * step(20, 80, z) * step(210, 130, z)
        # Isolated limestone fins stand on the plain in front of the main chain.
        fin = np.zeros_like(x)
        for cx, cz, long, wide, turn, tall in ((-78, -78, 40, 11, .35, 30), (52, -92, 46, 12, -.22, 36), (108, -36, 26, 9, .7, 20), (-118, -30, 26, 10, -.5, 19), (4, -128, 52, 13, .1, 34)):
            u = (x - cx) * np.cos(turn) + (z - cz) * np.sin(turn)
            v = -(x - cx) * np.sin(turn) + (z - cz) * np.cos(turn) + 7 * fbm(x, z, 26, 61, 4)
            fin = np.maximum(fin, tall * np.exp(-(u / long) ** 4) * np.maximum(0, 1 - np.abs(v) / wide) ** .8 * (.72 + .6 * fbm(x, z, 17, 63, 4)))
        crest = massif(wx, wz, 120, 211)
        return mass * near * (4 + 84 * crest ** 1.25) + fin + 2.2 * step(38, 80, edge) * (fbm(x, z, 30, 231, 5) + .3), 1.12
    if city == 'Surat':
        river = np.abs(z - (14 + .10 * x + 2.4 * np.sin(x * .11)))
        edge = np.hypot(x * .85, z + 9)
        open_land = step(34, 95, edge) * step(9, 34, river)
        hills = 15 * np.maximum(0, fbm(wx, wz, 58, 321, 6) + .22) ** 1.15
        ghats = step(125, 290, edge) * step(20, 90, river) * (5 + 78 * massif(wx, wz, 130, 341) ** 1.25)
        return open_land * hills + ghats, .85
    if city == 'Amsterdam':
        r = np.hypot(x, z - 15)
        shore = 15 + .04 * x - z
        inland = step(4, 40, shore)
        # Parallel dune ridges, then the wooded moraine behind the polders.
        dune = np.abs(noise(wx / 24, wz / 9.5, 421))
        dunes = step(60, 100, r) * step(168, 125, r) * (1 + 10 * np.maximum(0, .62 - dune) * (.7 + fbm(x, z, 45, 431, 4)))
        moraine = step(120, 250, r) * (3 + 21 * np.maximum(0, fbm(wx, wz, 95, 441, 6) + .38) ** 1.2)
        return inland * (dunes + moraine), .62
    if city == 'Venice':
        north = -z - 178 + 14 * fbm(x, z, 70, 521, 4)
        plain = step(0, 26, north) * 1.6 + 3 * step(20, 60, north) * (fbm(x, z, 32, 531, 5) + .4)
        alps = step(38, 140, north) * (8 + 82 * massif(wx, wz, 92, 547) ** 1.45)
        return np.where(north > 0, plain + alps, -4 * step(0, 12, -north)), 1.25
    raise SystemExit('unknown city ' + city)


def bake(city):
    rng = np.random.default_rng(1600)
    cell = SPAN / 256
    grid = (np.arange(SIZE) + .5) * SPAN / SIZE - SPAN / 2
    x, z = np.meshgrid(grid, grid)
    h, limit = country(city, x, z)
    first = h
    # Broad valleys at low resolution, gullies at full resolution.
    low = resize(h, 256)
    carved, _, _ = erode(low, cell, 26000, 50, rng, .2)
    h = h + resize(carved - low, SIZE)
    mid = resize(h, 512)
    carved, flow, silt = erode(mid, SPAN / 512, 110000, 48, rng, .26)
    h = h + resize(carved - mid, SIZE)
    flow, silt = resize(flow, SIZE), resize(silt, SIZE)
    h, fine, fresh = erode(h, SPAN / SIZE, 330000, 34, rng, .3)
    h = slump(h, SPAN / SIZE, limit, 10)
    h = h * .8 + blur(h) * .2
    flow = np.log1p(flow * .5 + fine)
    silt = np.sqrt(silt * .5 + fresh)
    flow = np.clip((flow - np.percentile(flow, 40)) / (np.percentile(flow, 99.6) - np.percentile(flow, 40)), 0, 1)
    silt = np.clip(blur(silt) / np.percentile(silt, 98.5), 0, 1)
    # Flat water and plain keep their level.
    h = np.where(first < -1, first, h)
    print(city, 'height', h.min().round(1), h.max().round(1), 'mean', h.mean().round(1))
    return h, flow, silt


def write_png(path, rgba):
    rows = b''.join(b'\x01' + (np.diff(np.concatenate([np.zeros((1, 4), int), r.astype(int)]), axis=0) & 255).astype(np.uint8).tobytes() for r in rgba)

    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', rgba.shape[1], rgba.shape[0], 8, 6, 0, 0, 0))
                + chunk(b'IDAT', zlib.compress(rows, 9)) + chunk(b'IEND', b''))


def preview(path, h):
    gx, gz = np.gradient(h, SPAN / SIZE, axis=1), np.gradient(h, SPAN / SIZE, axis=0)
    size = np.sqrt(gx * gx + gz * gz + 1)
    light = np.clip((gx * .6 + gz * .5 + .62) / size, 0, 1)
    grey = (255 * light ** .8).astype(np.uint8)
    write_png(path, np.dstack([grey, grey, np.where(h < 0, 160, grey), np.full_like(grey, 255)]))


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]
    height, flow, silt = bake(args[0])
    level = np.clip((height - LOW) / (HIGH - LOW) * 65535, 0, 65535).astype(int)
    write_png(f'{args[1]}/country_{args[0].lower()}.png', np.dstack([level >> 8, level & 255, (flow * 255).astype(int), (silt * 255).astype(int)]))
    if len(args) > 2:
        preview(f'{args[2]}/{args[0]}.png', height)
