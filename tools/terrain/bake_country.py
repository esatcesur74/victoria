"""Bakes the eroded country around each city.

blender --background --factory-startup --python tools/terrain/bake_country.py -- <city> <output folder>

The PNG covers 720 x 720 world units around the city at 1024 x 1024 pixels.
R, G: height as 16 bits (0 = -12, 65535 = +116 units). B: running water. A: loose sediment.
Everything is generated here from noise, a balance of uplift and river erosion (Izmir, Isfahan, Venice) and
simulated rainfall; no survey data is used.
"""
import heapq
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


def drain(h, sink):
    """Order of the cells from the outlets upwards, and the neighbour each one drains to. Hollows spill over their lowest rim."""
    n = h.shape[0]
    level = np.pad(h, 1, constant_values=np.inf).ravel().tolist()
    m = n + 2
    done = np.pad(sink, 1, constant_values=True).ravel()
    near = [(-1, 1.), (1, 1.), (-m, 1.), (m, 1.), (-m - 1, 1.4142), (-m + 1, 1.4142), (m - 1, 1.4142), (m + 1, 1.4142)]
    sinks = np.flatnonzero(np.pad(sink, 1).ravel()).tolist()
    done = bytearray(done.astype(np.uint8).tobytes())
    heap = [(level[k], k) for k in sinks]
    heapq.heapify(heap)
    into, order, run = list(range(m * m)), [], [1.] * (m * m)
    pop, push = heapq.heappop, heapq.heappush
    while heap:
        at, k = pop(heap)
        order.append(k)
        for d, far in near:
            q = k + d
            if not done[q]:
                done[q] = 1
                into[q] = k
                run[q] = far
                push(heap, (level[q] if level[q] > at else at + 1e-4, q))
    # Off the hollows water takes the steepest way down.
    grid = np.array(level).reshape(m, m)
    best = np.zeros((m, m))
    pick = np.array(into).reshape(m, m)
    length = np.array(run).reshape(m, m)
    rank = np.zeros(m * m, int)
    rank[order] = np.arange(len(order))
    rank = rank.reshape(m, m)
    here = np.arange(m * m).reshape(m, m)
    inner = np.pad(np.ones((n, n), bool) & ~sink, 1)
    for d, far in near:
        other = np.roll(grid, -d) if abs(d) == 1 else np.roll(grid.ravel(), -d).reshape(m, m)
        other = np.where(np.isfinite(other), other, 1e9)
        fall = (np.where(np.isfinite(grid), grid, 0) - other) / far
        take = inner & (fall > best) & (np.roll(rank.ravel(), -d).reshape(m, m) < rank)
        best = np.where(take, fall, best)
        pick = np.where(take, here + d, pick)
        length = np.where(take, far, length)
    return order, pick.ravel(), length.ravel()


def uplift(h, rise, sink, cell, rounds, cut, creep):
    """Mountains as rivers leave them: the ground rises while every stream cuts down in step with the land it drains.

    The balance of the two gives branching valleys, spurs that fall away from one crest and passes between the summits."""
    n = h.shape[0]
    m = n + 2
    for _ in range(rounds):
        order, into, run = drain(h, sink)
        area = np.pad(np.ones((n, n)) * cell * cell, 1).ravel().tolist()
        to = into.tolist()
        for k in reversed(order):
            if to[k] != k:
                area[to[k]] += area[k]
        area = np.array(area)
        k_cut = (cut * area ** .45 / (run * cell)).tolist()
        level = np.pad(h + rise, 1).ravel().tolist()
        for k in order:
            q = to[k]
            if q != k and level[k] > level[q]:
                level[k] = (level[k] + k_cut[k] * level[q]) / (1 + k_cut[k])
        new = np.array(level).reshape(m, m)[1:-1, 1:-1]
        h = np.where(sink, h, new * (1 - creep) + blur(new) * creep)
    return h, area.reshape(m, m)[1:-1, 1:-1]


def ranges(h, plain, city):
    """Carves the mountains of a first relief out of its own uplift and keeps the plain as it is."""
    tall = {'Izmir': 50, 'Isfahan': 47, 'Venice': 47}[city]
    start = resize(plain, 256)
    wish = np.maximum(resize(blur(h - plain), 256), 0)
    # Soft and hard rock in broad bodies keep the valleys from all being alike.
    grid = (np.arange(256) + .5) * SPAN / 256 - SPAN / 2
    x, z = np.meshgrid(grid, grid)
    rise = wish ** .8 * (1 + .55 * fbm(x, z, 64, 77, 3))
    rise = rise / rise.max()
    sink = wish < 1.0
    low, _ = uplift(start + wish * .15 + .4 * fbm(x, z, 14, 78, 4), rise * 1.5, sink, SPAN / 256, 90, .16, .16)
    mid_sink = resize(sink.astype(float), 512) > .5
    grid = (np.arange(512) + .5) * SPAN / 512 - SPAN / 2
    x, z = np.meshgrid(grid, grid)
    mid = resize(low, 512) + resize(rise, 512) * 3 * fbm(x, z, 9, 79, 3)
    mid, area = uplift(mid, resize(rise, 512) * 1.5, mid_sink, SPAN / 512, 16, .16, .22)
    above = np.maximum(mid - resize(plain, 512), 0)
    above = above * tall / np.percentile(above, 99.8)
    above = np.where(above > tall, tall + (above - tall) * .5, above)
    big = resize(above, SIZE)
    grid = (np.arange(SIZE) + .5) * SPAN / SIZE - SPAN / 2
    x, z = np.meshgrid(grid, grid)
    # Broken rock on the heights.
    big = big + step(10, 45, big) * (3.4 * ridged(x, z, 19, 80, 5) - 1.6)
    return plain + big, np.log1p(resize(area, SIZE) / 40)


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
        alps = step(38, 140, north) * (8 + 78 * massif(wx, wz, 105, 547) ** 1.2)
        return np.where(north > 0, plain + alps, -4 * step(0, 12, -north)), .92
    raise SystemExit('unknown city ' + city)


def bake(city):
    rng = np.random.default_rng(1600)
    cell = SPAN / 256
    grid = (np.arange(SIZE) + .5) * SPAN / SIZE - SPAN / 2
    x, z = np.meshgrid(grid, grid)
    h, limit = country(city, x, z)
    first = h
    trunk = None
    if city in ('Izmir', 'Isfahan', 'Venice'):
        # Heights under a few units stay with the formulas above, everything higher is carved anew.
        plain = np.minimum(h, 3.5 + .06 * (h - 3.5))
        plain = np.where(h < 3.5, h, plain)
        h, trunk = ranges(h, plain, city)
    # Broad valleys at low resolution, gullies at full resolution.
    if trunk is None:
        low = resize(h, 256)
        carved, _, _ = erode(low, cell, 26000, 50, rng, .2)
        h = h + resize(carved - low, SIZE)
    mid = resize(h, 512)
    carved, flow, silt = erode(mid, SPAN / 512, 110000 if trunk is None else 50000, 48, rng, .26 if trunk is None else .10)
    h = h + resize(carved - mid, SIZE)
    flow, silt = resize(flow, SIZE), resize(silt, SIZE)
    h, fine, fresh = erode(h, SPAN / SIZE, 330000 if trunk is None else 200000, 34, rng, .3 if trunk is None else .14)
    h = slump(h, SPAN / SIZE, limit if trunk is None else .82, 10 if trunk is None else 30)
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
