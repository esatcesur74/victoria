# Models the people in the streets: bodies of different sex, age and build in different attitudes, dressed for their city.
# Bodies and skins come from MakeHuman (CC0) through the MPFB add-on; the clothes and loads are modelled here.
#   blender --background --python build_people.py -- <skins folder> <output folder> <City> [figure ...]
import bpy, sys, os, json, math, random
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
args = sys.argv[sys.argv.index('--') + 1:]
SKINS, OUT, CITY, ONLY = args[0], args[1], args[2], args[3:]
if not os.environ.get('MAKEHUMAN'):     # with the plain MakeHuman files at hand the add-on is not needed
    bpy.ops.preferences.addon_enable(module='bl_ext.user_default.mpfb')
    from bl_ext.user_default.mpfb.services.humanservice import HumanService

UNIT = .25          # four metres to a unit
rng = np.random.default_rng(1600)

def tone(h):
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)) + (0.,)
OWN, SHADE = (1., 1., 1., 1.), (.66, .66, .66, 1.)     # alpha 1 takes the colour of the wearer
LINEN, LEATHER, HAIR = tone('d9cfb8'), tone('3a271b'), tone('241a14')
COTTON_CORD = tone('e6dfd0')

# ---- the body -----------------------------------------------------------------------------------------------------

def to_blender(d, side=1):
    """Directions are given as forward, up, outwards."""
    return Vector((-d[2] * side, -d[0], d[1])).normalized()

ATTITUDES = {
    'ease': dict(arms=[((0, -1, .17), (.16, -1, .04))] * 2),
    'talk': dict(arms=[((-.05, -1, .22), (.45, -.55, -.62)), ((.30, -.85, .30), (.80, .42, .10))], turn=.12),
    'hips': dict(arms=[((-.32, -.75, .62), (.42, -.42, -.80))] * 2, turn=-.1),
    'fold': dict(arms=[((.12, -1, .12), (.62, .06, -.78))] * 2),
    'back': dict(arms=[((.38, -.75, .28), (.30, .92, -.22))] * 2, lean=.42),
    'head': dict(arms=[((0, -1, .17), (.16, -1, .04)), ((.10, .62, .78), (.05, .93, -.45))]),
    'stick': dict(arms=[((-.05, -1, .14), (.35, -.9, -.1)), ((.40, -.85, .20), (.88, -.30, .10))], lean=.24),
    'hold': dict(arms=[((.10, -1, .20), (.86, -.05, -.42))] * 2),
    'yoke': dict(arms=[((0, -1, .17), (.16, -1, .04)), ((.42, -.80, .30), (.42, .78, -.42))]),
    'floor': dict(arms=[((.30, -.90, .28), (.80, -.42, -.05))] * 2, legs=((.72, -.10, .68), (-.30, -.16, -.94)), lean=.10),
    'bench': dict(arms=[((.28, -.92, .16), (.86, -.42, -.12))] * 2, legs=((.97, -.08, .22), (.10, -1, .02)), lean=.10),
}

def make_body(sex, age, weight, muscle, height, race, attitude):
    if os.environ.get('MAKEHUMAN'):
        import body_mh
        return body_mh.make_body(ATTITUDES, sex, age, weight, muscle, height, race, attitude)
    bpy.ops.wm.read_homefile(use_empty=True)
    folk = dict(asian=0., caucasian=1., african=0.)
    if race == 'south': folk = dict(asian=.25, caucasian=.55, african=.20)
    if race == 'african': folk = dict(asian=0., caucasian=0., african=1.)
    base = HumanService.create_human(mask_helpers=False, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=.1,
        macro_detail_dict=dict(gender=sex, age=age, muscle=muscle, weight=weight, proportions=.6, height=height, cupsize=.45, firmness=.4, race=folk))
    rig = HumanService.add_builtin_rig(base, 'game_engine')
    bpy.context.view_layer.update()
    pose = rig.pose.bones
    world = rig.matrix_world

    def turn(name, q):
        b = pose[name]; m = world @ b.matrix; at = m.to_translation()
        b.matrix = world.inverted() @ (Matrix.Translation(at) @ q.to_matrix().to_4x4() @ Matrix.Translation(-at) @ m)
        bpy.context.view_layer.update()
    def aim(name, d):
        b = pose[name]; here = ((world @ b.tail) - (world @ b.head)).normalized()
        turn(name, here.rotation_difference(d))

    a = ATTITUDES[attitude]
    lean = a.get('lean', 0) + (.10 if age > .85 else 0)
    # Leaning forward turns about the axis that points to the person's left.
    for name, part in (('spine_01', .4), ('spine_02', .35), ('spine_03', .25)): turn(name, Quaternion((1, 0, 0), lean * part))
    turn('neck_01', Quaternion((1, 0, 0), -lean * .9))
    turn('head', Quaternion((0, 0, 1), a.get('turn', 0) * 2))
    for side, s in (('l', -1), ('r', 1)):
        upper, lower = a['arms'][0 if s < 0 else 1]
        aim('upperarm_' + side, to_blender(upper, s)); aim('lowerarm_' + side, to_blender(lower, s)); aim('hand_' + side, to_blender(lower, s))
        thigh, calf = a.get('legs', ((.0, -1, .03), (-.03, -1, .02)))
        foot = (world @ pose['foot_' + side].tail) - (world @ pose['foot_' + side].head)
        aim('thigh_' + side, to_blender(thigh, s)); aim('calf_' + side, to_blender(calf, s))
        aim('foot_' + side, to_blender(calf if attitude == 'floor' else (.86, -.50, .12), s))
        for finger in ('index', 'middle', 'ring', 'pinky'):
            b = pose[f'{finger}_01_{side}']
            palm = to_blender((lower[0], lower[1] - .5, lower[2] - .25), s)
            aim(b.name, palm)

    shape = base.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    n = len(shape.vertices)
    co = np.empty(n * 3); shape.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    m = np.array(base.matrix_world); co = co @ m[:3, :3].T + m[:3, 3]
    p = np.stack([-co[:, 1], co[:, 2], -co[:, 0]], 1) * UNIT      # forward, up, to the right
    names = {g.index: g.name for g in base.vertex_groups}
    bones = {b.name for b in rig.data.bones}
    def part(b):
        s = 1 if b.endswith('_r') else 0
        if b in ('head', 'neck_01'): return 0
        if b.startswith(('upperarm', 'lowerarm')): return 2 + s
        if b.startswith(('hand', 'index', 'middle', 'ring', 'pinky', 'thumb')): return 4 + s
        if b.startswith(('thigh', 'calf')): return 6 + s
        if b.startswith(('foot', 'ball')): return 8 + s
        return 1
    where, joints = np.ones(n, int), {}
    for v in base.data.vertices:
        best = 0
        for g in v.groups:
            name = names[g.group]
            if name in bones and g.weight > best: best = g.weight; where[v.index] = part(name)
            elif name.startswith('joint-'): joints.setdefault(name, []).append(v.index)
    joints = {k: p[v].mean(0) for k, v in joints.items()}
    faces = [tuple(f.vertices) for f in shape.polygons]
    uv = np.zeros((n, 2)); layer = shape.uv_layers[0].data
    for l in shape.loops: uv[l.vertex_index] = layer[l.index].uv
    spots = {b.name: np.array([-(world @ b.head).y, (world @ b.head).z, -(world @ b.head).x]) * UNIT for b in pose}
    return dict(p=p, faces=faces, where=where, joints=joints, uv=uv, spots=spots)

def normals(p, faces):
    n = np.zeros_like(p)
    for f in faces:
        c = np.cross(p[f[1]] - p[f[0]], p[f[2]] - p[f[0]])
        if len(f) > 3: c = c + np.cross(p[f[2]] - p[f[0]], p[f[3]] - p[f[0]])
        for i in f: n[i] += c
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)

# ---- pieces: points, faces, a colour for each point, the limb and the number of triangles to keep --------------------

class Figure:
    def __init__(self): self.pieces = []; self.pivot = {}
    def add(self, p, faces, colour, limb=0, keep=200, u=None):
        used = sorted({i for f in faces for i in f}); at = {v: k for k, v in enumerate(used)}
        if not used: return
        p = np.asarray(p, float)[used]
        colour = np.asarray(colour, float); colour = np.tile(colour, (len(used), 1)) if colour.ndim == 1 else colour[used]
        u = np.zeros(len(used)) if u is None else np.asarray(u, float)[used]
        self.pieces.append((p, [tuple(at[i] for i in f) for f in faces], colour, limb, keep, u))

def smooth_step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def relax(p, faces, times, hold=None):
    if not faces: return p
    n = len(p); pairs = {tuple(sorted((f[i], f[(i + 1) % len(f)]))) for f in faces for i in range(len(f))}
    e = np.array(list(pairs)); count = np.bincount(e.ravel(), minlength=n)[:, None].clip(1); p = p.copy()
    for _ in range(times):
        s = np.zeros_like(p); np.add.at(s, e[:, 0], p[e[:, 1]]); np.add.at(s, e[:, 1], p[e[:, 0]])
        q = p * .4 + s / count * .6
        if hold is not None: q[hold] = p[hold]
        p = q
    return p

def hull(points):
    pts = sorted(set(map(tuple, np.round(points, 6))))
    if len(pts) < 3: return pts
    def half(seq):
        out = []
        for q in seq:
            while len(out) > 1 and (out[-1][0] - out[-2][0]) * (q[1] - out[-2][1]) - (out[-1][1] - out[-2][1]) * (q[0] - out[-2][0]) <= 0: out.pop()
            out.append(q)
        return out[:-1]
    return half(pts) + half(pts[::-1])

def reach(poly, c, angles):
    """How far the outline lies from the centre in each direction."""
    r = np.zeros(len(angles)); poly = np.array(poly) - c
    for k, t in enumerate(angles):
        d = np.array((math.cos(t), math.sin(t)))
        for a, b in zip(poly, np.roll(poly, -1, 0)):
            e = b - a; det = d[0] * -e[1] + d[1] * e[0]
            if abs(det) < 1e-12: continue
            s = (a[0] * -e[1] + a[1] * e[0]) / det; q = (d[0] * a[1] - d[1] * a[0]) / det
            if s > 0 and -.001 <= q <= 1.001: r[k] = max(r[k], s)
    return r

def drape(points, heights, ease, sides=28, hang=.99, folds=0., count=9, band=.012, flare=0.):
    """A cloth around everything at the given heights, from the top down. Rings run from the front to the right."""
    angles = np.arange(sides) / sides * 2 * math.pi
    rings, last, phase = [], None, rng.uniform(0, 6)
    centre = None
    for k, y in enumerate(heights):
        near = points[np.abs(points[:, 1] - y) < band][:, [0, 2]]
        t = k / max(1, len(heights) - 1)
        if len(near) > 2:
            poly = hull(near); c = np.mean([np.min(near, 0), np.max(near, 0)], 0)
            centre = c if centre is None else centre * .5 + c * .5
            r = reach(poly, centre, angles)
        else: r = np.zeros(sides)
        r = np.where(r > 0, r + ease, 0)
        if last is not None: r = np.maximum(r, last * hang)
        last = r
        wide = r * (1 + flare * t) + folds * t * r * (np.sin(angles * count + phase) * .6 + np.sin(angles * (count * 2 - 3) + phase * 2) * .4)
        rings.append(np.stack([centre[0] + wide * np.cos(angles), np.full(sides, y), centre[1] + wide * np.sin(angles)], 1))
    p = np.concatenate(rings); u = np.tile(np.arange(sides) / sides, len(heights))
    faces = [(k * sides + i, k * sides + (i + 1) % sides, (k + 1) * sides + (i + 1) % sides, (k + 1) * sides + i) for k in range(len(heights) - 1) for i in range(sides)]
    return p, faces, u

def lathe(centre, profile, sides=14, squash=1., tilt=0., wind=0.):
    """Profile: radius, height. Stretched a little from front to back, like a head."""
    p, faces = [], []
    for k, (r, y) in enumerate(profile):
        for i in range(sides):
            t = i / sides * 2 * math.pi
            q = r * (1 + wind * math.sin(t * 3 + y * 260))
            x, z, h = q * math.cos(t) * 1.08, q * math.sin(t) * squash, y
            p.append((centre[0] + x * math.cos(tilt) - h * math.sin(tilt), centre[1] + x * math.sin(tilt) + h * math.cos(tilt), centre[2] + z))
    for k in range(len(profile) - 1):
        for i in range(sides):
            a, b = k * sides + i, k * sides + (i + 1) % sides
            faces.append((a, a + sides, b + sides, b))
    return np.array(p), faces

def tube(points, radii, sides=6):
    points = [np.asarray(q, float) for q in points]; p, faces = [], []
    for k, q in enumerate(points):
        d = points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)]; d /= np.linalg.norm(d)
        a = np.cross(d, (0, 0, 1) if abs(d[2]) < .8 else (1, 0, 0)); a /= np.linalg.norm(a); b = np.cross(d, a)
        for i in range(sides):
            t = i / sides * 2 * math.pi; p.append(q + radii[k] * (a * math.cos(t) + b * math.sin(t)))
    for k in range(len(points) - 1):
        for i in range(sides):
            a, b = k * sides + i, k * sides + (i + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    return np.array(p), faces

def box(lo, hi):
    p = np.array([(x, y, z) for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])])
    return p, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]

images = {}
def skin_colours(name, uv, target, head):
    if name not in images:
        folder = os.path.join(SKINS, name); path = next(os.path.join(folder, f) for f in sorted(os.listdir(folder)) if f.endswith('.png') and 'thumb' not in f)
        im = bpy.data.images.load(path); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a)
        images[name] = a.reshape(h, w, 4)[:, :, :3]
    a = images[name]; h, w = a.shape[:2]
    x, y = (uv[:, 0] % 1 * (w - 1)).astype(int), (uv[:, 1] % 1 * (h - 1)).astype(int)
    c = np.zeros((len(uv), 3))
    for dx in (-4, 0, 4):
        for dy in (-4, 0, 4): c += a[(y + dy).clip(0, h - 1), (x + dx).clip(0, w - 1)] / 9
    c = (c / c[head].mean(0)).clip(.3, 1.22) * np.array(target[:3])
    return np.concatenate([c.clip(0, 1), np.zeros((len(uv), 1))], 1)

# ---- dressing --------------------------------------------------------------------------------------------------------

def dress(spec):
    s = dict(sex=1, age=.5, weight=.5, muscle=.55, height=.5, race='', pose='ease', walk=False, skin='b58560', torso=OWN, sleeve=OWN, sleeves=1., loose=.004,
             hose=None, hose_loose=.003, shoe=LEATHER, gown=None, belt=None, front=None, beard=None, hair=None, hat=None, veil=None, load=None, collar=None, apron=None, cloak=None, lapel=None, badge=None, shaved=False, wings=None, swords=None)
    s.update(spec)
    b = make_body(s['sex'], s['age'], s['weight'], s['muscle'], s['height'], s['race'], s['pose'])
    p, where, uv = b['p'], b['where'], b['uv']; n = 13380
    body = [f for f in b['faces'] if max(f) < n]
    low = p[:n][:, 1].min() if s['pose'] != 'bench' else p[:n][:, 1].min()
    shift = np.array((b['spots']['pelvis'][0] if s['pose'] in ('floor', 'bench') else b['spots']['Root'][0], low, 0)); p = p - shift
    J = {k: v - shift for k, v in b['joints'].items()}; at = {k: v - shift for k, v in b['spots'].items()}
    nor = normals(p[:n], body); q = p[:n]; part = where[:n]
    sat = s['pose'] in ('floor', 'bench'); free = not sat and s['walk']
    F = Figure(); hip = float(at['thigh_l'][1]); shoulder = float(at['upperarm_l'][1])
    F.pivot = {0: 0, 1: hip, 2: hip, 3: shoulder, 4: shoulder}
    leg = (1, 2) if free else (0, 0); arm = (3, 4) if free and s['pose'] == 'ease' else (0, 4 if s['pose'] == 'talk' else 0)
    if free and s['pose'] == 'head': arm = (3, 0)
    if free and s['pose'] in ('stick', 'yoke'): arm = (3, 0)
    region = np.array([np.bincount(part[list(f)]).argmax() for f in body])
    def of(*ids): return [f for f, r in zip(body, region) if r in ids]

    old = s['age'] > .85; child = s['age'] < .3
    years = 'old' if old else 'middleage' if s['age'] > .62 else 'young'
    sexed = 'male' if s['sex'] > .5 else 'female'
    skin = skin_colours(f'{years}_caucasian_{sexed}', uv[:n], tone(s['skin']), np.where(part == 0)[0])

    # The face. Everything is measured by the distance between the eyes and the mouth.
    eye = (J['joint-l-eye'] + J['joint-r-eye']) / 2; mouth = p[14992:15128].mean(0); d = eye[1] - mouth[1]
    x, y, z = q[:, 0], q[:, 1], np.abs(q[:, 2] - eye[2]); head = part == 0
    face = x > eye[0] - .25 * d
    colour = skin.copy()
    brow = head & face & (y > eye[1] + .24 * d) & (y < eye[1] + .50 * d) & (z > .16 * d) & (z < .85 * d)
    grey = tone('b9b2a6') if old else HAIR
    colour[brow] = colour[brow] * .35 + np.array(grey) * .65
    lips = head & face & (np.abs(y - mouth[1]) < .13 * d) & (z < .36 * d) & (s['sex'] < .5) & (not child)
    colour[lips, :3] *= (.92, .62, .60)
    heads = q.copy()
    if s['beard']:
        fur = np.array(tone(s['beard'])); length = .35 if s.get('short') else 1.25 if old else .8
        under = head & (y < mouth[1] + .55 * d) & (y > mouth[1] - 1.05 * d) & (x > eye[0] - 1.5 * d) & (y < mouth[1] + (x * 0 + .10 * d) + .45 * d * smooth_step(.45 * d, .95 * d, z) + .24 * d * (z < .5 * d) * face)
        under &= ~((np.abs(y - mouth[1]) < .10 * d) & (z < .32 * d))
        under &= ~((y > mouth[1] + .34 * d) & (z < .45 * d))
        colour[under] = fur
        chin = under & (y < mouth[1] - .1 * d)
        w = smooth_step(mouth[1], mouth[1] - .75 * d, y) * smooth_step(eye[0] - 1.5 * d, eye[0] - .1 * d, x)
        heads[under] += nor[under] * d * .10
        heads[chin] += np.outer(w[chin] * d * length, (.30, -.85, 0))
    if s['hair']:
        scalp = head & (y > mouth[1] - (.2 if s['sex'] > .5 else .9) * d) & ((y > eye[1] + 1.02 * d) | (x < eye[0] - 1.02 * d))
        if s['shaved']: scalp &= ~((z < .86 * d) & (x > eye[0] - 2.35 * d))      # the pate of a grown man in Japan
        colour[scalp] = tone(s['hair']); heads[scalp] += nor[scalp] * d * .22
    F.add(heads, of(0), colour, 0, 560 if not s['veil'] else 420)
    for first, side in ((14598, 'l'), (14670, 'r')):
        ids = range(first, first + 72); c = p[list(ids)].mean(0)
        white = np.zeros((len(p), 4)); white[:, :3] = tone('cfc6b8')[:3]
        look = p - c; look /= np.maximum(np.linalg.norm(look, axis=1, keepdims=True), 1e-9)
        white[look[:, 0] > .80] = tone('2a1c14')
        F.add(p, [f for f in b['faces'] if min(f) >= first and max(f) < first + 72], white, 0, 24)

    waist = float(at['spine_01'][1] + (at['spine_02'][1] - at['spine_01'][1]) * .5)
    # Close-fitting cloth is the body itself, let out and with its forms smoothed away.
    arms = {}
    for k, side in ((0, 'l'), (1, 'r')):
        a, e, w = at['upperarm_' + side], at['lowerarm_' + side], at['hand_' + side]
        t1 = ((q - a) @ (e - a)) / ((e - a) @ (e - a)); t2 = ((q - e) @ (w - e)) / ((w - e) @ (w - e))
        arms[k] = np.where((t2 > 0) & (t1 > .7), 1 + t2.clip(0, 1.2), t1.clip(0, 1)) / 2
    # Neighbouring pieces overlap, so that no seam opens when an arm swings.
    torso = of(1) + [f for k in (0, 1) for f in of(2 + k) if arms[k][list(f)].mean() < .13]
    hidden = s['veil'] and s['veil'][1] < waist - .03
    if hidden: pass
    elif s['torso'] is None: F.add(q, torso, skin, 0, 260)
    else:
        coat = q + nor * .0042
        coat = relax(coat, torso, 14 if s['sex'] < .5 else 8) + nor * .0022
        F.add(coat, torso, s['torso'], 0, 260, u=(np.arctan2(q[:, 2], q[:, 0]) / 6.2832) % 1)
    for k, side in ((0, 'l'), (1, 'r')):
        along = arms[k]
        cut = s['sleeves'] if s['sleeve'] is not None else 0
        faces = of(2 + k); cloth = [f for f in faces if along[list(f)].mean() <= cut and s['sleeve'] is not None]; bare = [f for f in faces if s['sleeve'] is None or along[list(f)].mean() > cut]
        F.add(q, bare, skin, arm[k], 70)
        if cloth and not (hidden and s['pose'] == 'ease'): F.add(relax(q + nor * .0045, cloth, 4) + nor * (.001 + s['loose'] * smooth_step(.25, 1., along) ** 1)[:, None], cloth, s['sleeve'], arm[k], 170)
        F.add(q, of(4 + k), skin, arm[k], 130)
        hem = s['gown']['hem'] if s['gown'] else 0
        shown = [f for f in of(6 + k) if not s['gown'] or q[list(f)][:, 1].min() < hem + .035]
        if s['pose'] == 'floor': shown = []
        if s['hose'] is None: F.add(q, shown, skin, leg[k], 120)
        else: F.add(relax(q + nor * .003, shown, 5) + nor * s['hose_loose'], shown, s['hose'], leg[k], 150)
        F.add(relax(q, of(8 + k), 9) + nor * .0035 if s['shoe'] is not None else q, of(8 + k), skin if s['shoe'] is None else s['shoe'], leg[k], 90)

    trunk = q[np.isin(part, (1, 6, 7, 8, 9) if sat else (1, 6, 7))]
    if s['gown']:
        g = s['gown']; hem = g['hem']; steps = 9
        heights = [waist + .004 + (hem - waist) * (k / (steps - 1)) for k in range(steps)]
        gp, gf, gu = drape(trunk, heights, .006, hang=.9 if sat else .995, folds=g.get('folds', .05), flare=g.get('flare', .12), count=g.get('count', 9))
        gap = {0, 27, 1, 26} if s['front'] else set()
        c = g.get('colour', OWN)
        F.add(gp, [f for j, f in enumerate(gf) if j % 28 not in gap or j // 28 < 1], c, 0, 420, gu)
        if gap:
            inner = gp.copy(); mid = gp.reshape(steps, 28, 3).mean(1).repeat(28, 0); inner[:, [0, 2]] = mid[:, [0, 2]] + (gp - mid)[:, [0, 2]] * .93
            F.add(inner, [f for j, f in enumerate(gf) if j % 28 in gap | {2, 25}], s['front'], 0, 60)
    ring = lambda y, o, colour, h=.006, keep=60: F.add(*(lambda r: (r[0], r[1], colour, 0, keep))(drape(q[part == 1], [y + h, y + h * .4, y - h * .4, y - h], o, hang=0, band=.010)[:2]))
    if s['belt']: ring(waist + .004, .0095, s['belt'], .009)
    top = float(q[head][:, 1].max()); skull = q[head & (y > eye[1] + .4 * d)][:, 0]; crown = np.array([(skull.min() + skull.max()) / 2, eye[1], eye[2]])
    girth = float(np.abs(q[head & (np.abs(y - (eye[1] + .8 * d)) < .2 * d)][:, 2] - eye[2]).max())
    if s['front']:      # the under-robe shows at the chest
        g = drape(q[part == 1], [shoulder + .004, shoulder - .015, shoulder - .035, shoulder - .055, waist], .0085, hang=0, band=.008)
        F.add(g[0], [f for j, f in enumerate(g[1]) if j % 28 in (0, 27)], s['front'], 0, 24)
    chest = q[part == 1]
    def skin_of(y, z, out=.0095):      # how far forward the chest reaches there
        near = chest[(np.abs(chest[:, 1] - y) < .010) & (np.abs(chest[:, 2] - eye[2] - z) < .012)]
        return np.array(((near[:, 0].max() if len(near) else float(chest[:, 0].max())) + out, y, eye[2] + z))
    if s['lapel']:      # the edges of a robe crossed over the breast, left over right
        base = float(at['neck_01'][1])
        for side, foot in ((1, waist + .004), (-1, waist + .034)):
            run = [skin_of(base + .004, side * girth * .62, .002)] + [skin_of(base + .002 + (foot - base) * k, side * (girth * .62 + (-.020 - girth * .62) * k), .0075 if side < 0 else .0082) for k in (.22, .45, .7, 1.)]
            F.add(*tube(run, [.0026, .0032, .0034, .0034, .0030], 5), s['lapel'], 0, 36)
        F.add(*lathe((at['neck_01'][0] - .002, base, eye[2]), [(girth * .86, -.004), (girth * .80, .010), (girth * .72, .011)], 12), s['lapel'], 0, 40)
    if s['badge']:      # square of rank on the breast
        c = skin_of(shoulder - .052, 0, .006); F.add(*box((c[0] - .010, c[1] - .021, c[2] - .021), (c[0] + .0025, c[1] + .021, c[2] + .021)), s['badge'], 0, 12)
        F.add(*box((c[0], c[1] - .011, c[2] - .011), (c[0] + .0040, c[1] + .011, c[2] + .011)), SHADE, 0, 12)
    if s['wings']:      # stiff shoulders of a kataginu, narrowing to the belt in front and behind
        deep = (float(np.percentile(chest[:, 0], 98)) - float(np.percentile(chest[:, 0], 2))) / 2 + .010; mid = float(np.percentile(chest[:, 0], [2, 98]).mean())
        tip = float(np.abs(at['upperarm_l'][2] - eye[2])) + .026; rise = shoulder + .013 - waist; n_, m_ = 17, 4
        for side in (-1, 1):
            pts, fs = [], []
            for i in range(n_):
                v = i / (n_ - 1) * 2 - 1; a_ = v * math.pi / 2; near_ = girth * .70 * (1 - abs(v)) ** .6 + .002; far = tip + (.026 - tip) * abs(v) ** 1.7
                for j in range(m_):
                    w_ = j / (m_ - 1); pts.append((mid - deep * math.sin(a_), waist + rise * math.cos(a_) ** .55 - .004 * w_ * math.cos(a_), eye[2] + side * (near_ + (far - near_) * w_)))
            for i in range(n_ - 1):
                for j in range(m_ - 1):
                    f_ = (i * m_ + j, i * m_ + j + 1, i * m_ + m_ + j + 1, i * m_ + m_ + j); fs.append(f_ if side > 0 else f_[::-1])
            up_ = len(pts); pts += [(x_, y_ - .0022, z_) for x_, y_, z_ in pts]; fs += [tuple(k_ + up_ for k_ in f_[::-1]) for f_ in fs]
            F.add(pts, fs, s['wings'], 0, 110)
    if s['swords']:     # a long and a short sword pushed through the belt at the left hip, edge upwards
        x0, z0 = float(at['pelvis'][0]), eye[2] - float(np.abs(chest[np.abs(chest[:, 1] - waist) < .02][:, 2] - eye[2]).max()) - .011
        for k_, (long_, lift_, out_) in enumerate(((1., 0., 0.), (.66, .014, .012))[:s['swords']]):
            line = lambda u_: (x0 + .066 - .200 * u_ * long_, waist + .018 + lift_ - .060 * u_ * long_ - .018 * (u_ * long_) ** 2, z0 + out_ * (1 - u_) - .006 * u_)
            F.add(*tube([line(0), line(.13), line(.27)], [.0034, .0032, .0034], 6), tone('3a4a58' if k_ else '2a2a30'), 0, 24)
            F.add(*tube([line(.265), line(.29)], [.0085, .0085], 8), tone('6d5a34'), 0, 20)
            F.add(*tube([line(.29), line(.5), line(.75), line(1.)], [.0040, .0040, .0038, .0032], 6), tone('1c1517' if not k_ else '5a1f1a'), 0, 36)
    if s['collar']:
        base = float(at['neck_01'][1]); wide, c = s['collar']
        F.add(*lathe((at['neck_01'][0] + .004, base, eye[2]), [(girth * wide, -.006), (girth * wide * .98, -.001), (girth * .72, .010), (girth * .66, .013)], 16), c, 0, 90)
    if s['apron']:
        hem = s['gown']['hem']; g = drape(trunk, [waist + .004 + (hem - waist) * k / 8 for k in range(8)], .0105, hang=.995, flare=s['gown'].get('flare', .12) * .875 + .02)
        F.add(g[0], [f for j, f in enumerate(g[1]) if j % 28 in (0, 1, 2, 25, 26, 27)], s['apron'], 0, 40)
    if s['cloak']:
        wrap = q[np.isin(part, (1, 2, 3))]
        g = drape(wrap, [shoulder + .012, shoulder - .01, shoulder - .05, shoulder - .10, s['cloak'][0]], .006, hang=1., folds=.06, flare=.05)
        F.add(g[0], [f for j, f in enumerate(g[1]) if 5 <= j % 28 <= 22], s['cloak'][1], 0, 200, g[2])
    if s['veil']:
        c, bottom, open_ = s['veil']; around = q[np.isin(part, (0, 1) + ((2, 3, 4, 5) if s['pose'] in ('ease', 'fold') and bottom < waist - .03 else ()))]
        heights = [top + .002, top - .15 * d, top - .5 * d, eye[1] + .75 * d, eye[1] + .1 * d, mouth[1], mouth[1] - .7 * d, mouth[1] - 1.5 * d, shoulder - .008]
        heights += [y for y in (shoulder - .03, shoulder - .055, shoulder - .08, waist, waist - .04) if y > bottom + .01] + [bottom]
        g = drape(around, heights, .0045 if s['pose'] in ('ease', 'fold') else .0105 if bottom > waist - .03 else .0075, hang=.985, folds=.045, count=7, band=.007)
        hood = [f for j, f in enumerate(g[1]) if not (3 <= j // 28 <= 5 and (j % 28 <= 3 or j % 28 >= 24))]
        ids = len(g[0]); pts = np.concatenate([g[0], [[crown[0], top + .005, crown[2]]]])
        hood += [(i, ids, (i + 1) % 28) for i in range(28)]
        F.add(pts, hood, c, 0, 520, np.append(g[2], 0))
        if open_ is not None:       # a face cloth from the nose down
            g = drape(q[np.isin(part, (0, 1))], [mouth[1] + .62 * d, mouth[1], mouth[1] - .8 * d, mouth[1] - 1.7 * d, shoulder - .03], .0095, hang=1., band=.007)
            F.add(g[0], [f for j, f in enumerate(g[1]) if j % 28 in (0, 1, 26, 27)], open_, 0, 40)

    # Headwear, measured by the head.
    if s['hat']:
        kind, *tones = s['hat']; g = girth; e = eye[1] + .62 * d; c = (crown[0], e, crown[2]); up = top - e; long = float(skull.max() - skull.min()) / 2 / g / 1.08
        def put(profile, colour, sides=16, keep=160, **k):
            hp, hf = lathe(c, profile, sides, **k); hp[:, 0] = c[0] + (hp[:, 0] - c[0]) * long; F.add(hp, hf, colour, 0, keep)
        if kind == 'turban':
            w = tones[2] if len(tones) > 2 else 1.
            put([(g * 1.0, -.10 * d), (g * 1.30 * w, .10 * d), (g * 1.48 * w, .50 * d), (g * 1.44 * w, .90 * d), (g * 1.18 * w, 1.22 * d), (g * .70, 1.34 * d), (.0005, 1.36 * d)], tones[0], 18, 260, wind=.035)
            put([(g * .74, 1.1 * d), (g * .66, 1.62 * d), (g * .40, 1.80 * d), (.0005, 1.84 * d)], tones[1], 10, 50)
        elif kind == 'taj':        # the tall Safavid cap with a wide roll
            put([(g, -.10 * d), (g * 1.40, .12 * d), (g * 1.66, .55 * d), (g * 1.55, 1.05 * d), (g * 1.1, 1.36 * d), (g * .5, 1.45 * d), (.0005, 1.46 * d)], tones[0], 18, 260, wind=.05)
            put([(g * .34, 1.3 * d), (g * .30, 2.1 * d), (g * .12, 2.45 * d), (.0005, 2.5 * d)], tones[1], 8, 40)
        elif kind == 'wide':
            put([(g * 1.02, 0), (g * 2.25, -.05 * d), (g * 2.28, .06 * d), (g * 1.05, .16 * d), (g * .98, 1.15 * d), (g * .86, 1.32 * d), (.0005, 1.34 * d)], tones[0], 18, 240, tilt=.05)
            put([(g * 1.09, .10 * d), (g * 1.07, .34 * d)], tones[1], 12, 30, tilt=.05)
        elif kind == 'cap':
            put([(g * 1.08, -.08 * d), (g * 1.14, .20 * d), (g * 1.10, .60 * d), (g * .78, up + .22 * d), (.0005, up + .34 * d)], tones[0], 14, 130)
        elif kind == 'flat':
            put([(g * 1.04, -.02 * d), (g * 1.10, .26 * d), (g * 1.42, .50 * d), (g * 1.36, .78 * d), (g * .8, .98 * d), (.0005, 1.02 * d)], tones[0], 14, 140)
        elif kind == 'cone':        # plaited straw or bamboo, tied under the chin
            put([(g * 1.0, .30 * d), (g * 2.45, -.12 * d), (g * 2.50, -.04 * d), (g * 1.30, .72 * d), (g * .30, 1.42 * d), (.0005, 1.52 * d)], tones[0], 18, 190)
        elif kind == 'square':      # the scholar's cap, four flat sides that widen upwards
            put([(g * 1.06, -.02 * d), (g * 1.12, .16 * d)], tones[0], 14, 40)
            for k, (hp, hf) in enumerate([lathe(c, [(g * 1.36, .02 * d), (g * 1.62, 1.34 * d), (g * 1.30, 1.36 * d), (g * 1.20, 1.16 * d), (.0005, 1.14 * d)], 4)]):
                a = math.pi / 4; x_, z_ = hp[:, 0] - c[0], hp[:, 2] - c[2]
                hp[:, 0], hp[:, 2] = c[0] + (x_ / 1.08 * math.cos(a) - z_ * math.sin(a)) * long, c[2] + x_ / 1.08 * math.sin(a) + z_ * math.cos(a); F.add(hp, hf, tones[0], 0, 40)
        elif kind == 'gauze':       # an official's black gauze: a low front, a high back and two stiff wings
            put([(g * 1.06, -.04 * d), (g * 1.12, .24 * d), (g * 1.06, .62 * d), (g * .72, .92 * d), (.0005, 1.0 * d)], tones[0], 14, 110)
            F.add(*lathe((c[0] - g * .42, c[1], c[2]), [(g * .74, .2 * d), (g * .78, 1.10 * d), (g * .62, 1.42 * d), (.0005, 1.5 * d)], 12), tones[0], 0, 80)
            for q_ in (-1, 1): F.add(*box((c[0] - g * .92, c[1] + .16 * d, c[2] + (q_ * g * 1.0 if q_ > 0 else -g * 2.35)), (c[0] - g * .82, c[1] + .52 * d, c[2] + (g * 2.35 if q_ > 0 else -g * 1.0))), tones[0], 0, 12)
        elif kind == 'melon':       # a close cap of six panels with a button
            put([(g * 1.06, -.06 * d), (g * 1.12, .22 * d), (g * 1.06, .62 * d), (g * .68, up + .22 * d), (.0005, up + .32 * d)], tones[0], 12, 110)
            F.add(*lathe((c[0], top, c[2]), [(.0005, .000), (.0052, .007), (.0005, .013)], 6), tones[1], 0, 20)
        elif kind == 'helm':
            put([(g * 1.24, -.75 * d), (g * 1.16, .04 * d)], tones[1], 14, 60)
            put([(g * 1.50, .00 * d), (g * 1.20, .14 * d), (g * 1.17, .40 * d), (g * 1.05, .62 * d), (g * .62, up + .26 * d), (g * .12, up + .48 * d), (.0005, up + .9 * d)], tones[0], 14, 130)
            F.add(*lathe((c[0], top + .006, c[2]), [(.001, .000), (.011, .006), (.006, .024), (.0005, .028)], 7), tones[2], 0, 30)
        elif kind == 'bun':         # hair pinned up, with or without a band of cloth
            big = tones[2] if len(tones) > 2 else 1.
            F.add(*lathe((c[0] - g * .35, top - .004, c[2]), [(g * .30, -.004), (g * .52 * big, .10 * d + .002), (g * .56 * big, .42 * d * big), (g * .34 * big, .74 * d * big), (.0005, .82 * d * big)], 10), tones[0], 0, 80)
            if len(tones) > 1 and tones[1]: F.add(*tube([(c[0] - g * .35, top + .30 * d, c[2] - g * .80 * big), (c[0] - g * .35, top + .36 * d, c[2] + g * .80 * big)], [.0016, .0022], 5), tones[1], 0, 14)
        elif kind == 'knot':        # a queue doubled forward over the shaved crown, or a tuft that stands like a tea whisk
            back = (c[0] - g * .95, top - .55 * d, c[2])
            if len(tones) > 1 and tones[1]: run = [back, (c[0] - g * .72, top + .02 * d, c[2]), (c[0] - g * .62, top + .50 * d, c[2]), (c[0] - g * .52, top + .85 * d, c[2])]; wide = [.0036, .0044, .0036, .0074]
            else: run = [back, (c[0] - g * .92, top + .04 * d, c[2]), (c[0] - g * .62, top + .30 * d, c[2]), (c[0] - g * .12, top + .20 * d, c[2]), (c[0] + g * .10, top + .12 * d, c[2])]; wide = [.0040, .0056, .0060, .0056, .0030]
            F.add(*tube(run, wide, 7), tones[0], 0, 60)
            F.add(*tube([run[1], tuple(np.array(run[1]) * .6 + np.array(run[2]) * .4)], [.0066, .0066], 7), COTTON_CORD, 0, 14)
        elif kind == 'kasa':        # a wide shallow hat of sedge
            put([(g * 1.0, .42 * d), (g * 2.35, .16 * d), (g * 2.40, .24 * d), (g * 1.55, .74 * d), (g * .70, 1.02 * d), (.0005, 1.10 * d)], tones[0], 20, 190)
        elif kind == 'fall':        # hair combed back and tied low, hanging down the back
            nape = (float(np.percentile(chest[:, 0], 2)) - .004, shoulder - .01, c[2])
            F.add(*tube([(c[0] - g * .75, top - .5 * d, c[2]), (c[0] - g * 1.02, eye[1], c[2]), (min(c[0] - g * .92, nape[0]), mouth[1] - 1.2 * d, c[2]), nape, (nape[0] - .003, shoulder - .055, c[2]), (nape[0] + .001, waist - .01, c[2])], [.012, .0135, .0095, .0085, .0080, .0030], 8), tones[0], 0, 90)
            F.add(*tube([(nape[0] + .000, nape[1] - .004, c[2]), (nape[0] - .001, nape[1] - .014, c[2])], [.0098, .0098], 8), tones[1], 0, 20)
        elif kind == 'band':        # a twisted towel round the brow
            put([(g * 1.10, .12 * d), (g * 1.22, .24 * d), (g * 1.18, .42 * d), (g * 1.08, .48 * d)], tones[0], 16, 70, wind=.03)
            F.add(*tube([(c[0] - g * .35, top - .1 * d, c[2]), (c[0] - g * .40, top + .55 * d, c[2])], [.0052, .0066], 7), tone(s['hair'] or '1b1715'), 0, 24)
        elif kind == 'hood':        # the cowl of a mendicant or an old nun
            put([(g * 1.12, .30 * d), (g * 1.20, .55 * d), (g * .95, up + .22 * d), (.0005, up + .34 * d)], tones[0], 14, 90)
        elif kind == 'cloth':       # a kerchief knotted round the topknot
            put([(g * 1.07, .16 * d), (g * 1.13, .40 * d), (g * 1.08, .62 * d), (g * .80, up + .16 * d), (g * .40, up + .24 * d), (g * .42, up + .60 * d), (.0005, up + .70 * d)], tones[0], 12, 110)
        elif kind in ('coif', 'scarf'):
            near = q[head]; hs = [top + .0015, top - .25 * d, eye[1] + .95 * d, eye[1] + .3 * d, mouth[1], mouth[1] - .6 * d]
            if kind == 'scarf': hs += [mouth[1] - 1.5 * d, shoulder - .01]; near = q[np.isin(part, (0, 1))]
            r = drape(near, hs, .0035, hang=.97, band=.007); gone = (0, 1, 2, 3, 24, 25, 26, 27)
            pts = np.concatenate([r[0], [[crown[0], top + .005, crown[2]]]]); ids = len(r[0])
            F.add(pts, [f for j, f in enumerate(r[1]) if not (2 <= j // 28 <= 4 and j % 28 in gone)] + [(i, ids, (i + 1) % 28) for i in range(28)], tones[0], 0, 260)

    # Loads and furniture.
    load = s['load']; hands = (at['hand_l'] + at['hand_r']) / 2
    if load == 'sack':
        m = at['spine_03'] + np.array((-.052, .040, 0))
        F.add(*tube([m + (-.03, -.10, 0), m + (-.035, -.085, 0), m + (-.02, -.03, 0), m + (.0, .035, 0), m + (.03, .072, 0), m + (.045, .080, 0)], [.012, .046, .062, .058, .030, .008], 12), tone('b09468'), 0, 200)
    elif load in ('basket', 'pot', 'bale', 'slab'):
        c = (crown[0], top + .004, crown[2])
        if load == 'basket':
            F.add(*lathe(c, [(.001, .002), (.034, .003), (.056, .020), (.063, .036), (.056, .034), (.001, .026)], 14), tone('9a7440'), 0, 170)
            for i in range(7):
                t = i * .9; F.add(*lathe((c[0] + .032 * math.cos(t), c[1] + .032, c[2] + .032 * math.sin(t)), [(.001, -.012), (.015, 0), (.012, .013), (.001, .018)], 7), tone('c98a34' if i % 2 else '8f9a3a'), 0, 28)
        elif load == 'slab':        # rock salt as it leaves the mine
            F.add(*box(c + np.array((-.030, .001, -.092)), c + np.array((.030, .016, .092))), tone('d9d6cc'), 0, 60); F.add(*box(c + np.array((-.028, .017, -.088)), c + np.array((.032, .031, .094))), tone('cbc6b8'), 0, 60)
        elif load == 'pot':
            F.add(*lathe(c, [(.012, 0), (.040, .018), (.046, .040), (.030, .062), (.016, .070), (.022, .080), (.012, .078)], 14), tone('a4572f'), 0, 190)
        else:
            F.add(*lathe(c, [(.020, 0), (.058, .012), (.064, .045), (.052, .078), (.001, .086)], 12, squash=1.15, wind=.04), tone('b79a68'), 0, 170)
    elif load == 'jug':
        c = at['hand_r'] + np.array((.012, -.055, .004))
        F.add(*lathe(c, [(.001, -.030), (.018, -.028), (.026, .0), (.018, .022), (.010, .030), (.014, .040)], 12), tone('a4623a'), 0, 130)
    elif load == 'pannier':
        c = hands + np.array((.020, -.004, 0))
        F.add(*lathe(c, [(.001, -.024), (.030, -.024), (.042, .010), (.037, .010), (.001, .002)], 14), tone('94703e'), 0, 140)
        for i in range(5): F.add(*lathe((c[0] + .018 * math.cos(i * 1.3), c[1] + .008, c[2] + .018 * math.sin(i * 1.3)), [(.001, -.008), (.012, 0), (.008, .010), (.001, .012)], 7), tone('c9b58a' if i % 2 else '7e8f3c'), 0, 24)
    elif load == 'yoke':        # a springing pole over the shoulder with a basket at either end
        h = at['upperarm_r'] + np.array((0, .016, -.012)); long_ = .30
        F.add(*tube([(h[0] - long_, h[1] - .022, h[2]), (h[0] - long_ / 2, h[1] - .004, h[2]), h, (h[0] + long_ / 2, h[1] - .004, h[2]), (h[0] + long_, h[1] - .022, h[2])], [.0034, .0046, .0052, .0046, .0034], 5), tone('8a6a3e'), 0, 40)
        for q_ in (-1, 1):
            e_ = np.array((h[0] + q_ * long_ * .97, h[1] - .022, h[2])); b_ = (e_[0], .070, e_[2])
            for w_ in (0, 2.1, 4.2): F.add(*tube([e_, (e_[0] + .043 * math.cos(w_), .108, e_[2] + .043 * math.sin(w_))], [.0011, .0011], 3), tone('6d5a3a'), 0, 6)
            F.add(*lathe(b_, [(.001, 0), (.036, .001), (.050, .038), (.044, .037), (.001, .028)], 12), tone('9a7a44'), 0, 90)
            for i in range(6): F.add(*lathe((b_[0] + .024 * math.cos(i * 1.05), b_[1] + .036, b_[2] + .024 * math.sin(i * 1.05)), [(.001, -.010), (.015, 0), (.009, .012), (.001, .014)], 6), tone('7e8f3c' if q_ > 0 else 'c98a34'), 0, 20)
    elif load == 'spear':
        h = at['hand_r'] + np.array((.012, -.008, 0)); F.add(*tube([(h[0], 0, h[2]), h, (h[0], .56, h[2])], [.0036, .0040, .0034], 5), tone('6a2f22'), 0, 24)
        F.add(*lathe((h[0], .555, h[2]), [(.004, 0), (.009, .012), (.005, .040), (.0004, .062)], 4, squash=.4), tone('b8bcc0'), 0, 20); F.add(*lathe((h[0], .535, h[2]), [(.003, .020), (.011, .004), (.007, -.018), (.002, -.016)], 7), tone('b03224'), 0, 26)
    elif load == 'staff':
        h = at['hand_r'] + np.array((.012, -.008, 0)); F.add(*tube([(h[0] + .014, 0, h[2] + .004), h, (h[0] - .008, h[1] + .055, h[2] - .002)], [.0034, .0040, .0044], 5), tone('5b3f26'), 0, 30)
    if s['pose'] == 'bench':
        seat = float(q[part == 1][:, 1].min()) - .002; b0 = at['pelvis'][0]
        F.add(*box((b0 - .034, 0, -.050), (b0 + .045, seat, .055)), tone('7a5b38'), 0, 12)
    if s['pose'] == 'floor' and s.get('mat'):
        F.add(*box((-.055, 0, -.090), (.090, .003, .090)), s['mat'], 0, 12)
    if sat: F.pieces = [(*x[:3], 5, *x[4:]) for x in F.pieces]; F.pivot[5] = 0      # nothing sways
    return F

# ---- writing -----------------------------------------------------------------------------------------------------------

def build(name, F, share):
    parts = []
    for p, faces, colour, limb, keep, u in F.pieces:
        me = bpy.data.meshes.new('piece'); me.from_pydata([tuple(v) for v in p], [], faces); me.update()
        ob = bpy.data.objects.new('piece', me); bpy.context.scene.collection.objects.link(ob)
        tri = sum(len(f) - 2 for f in faces); want = max(8, keep * share)
        if tri > want * 1.1:
            m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = want / tri; m.use_collapse_triangulate = True
        done = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); done.calc_loop_triangles()
        v = np.array([w.co[:] for w in done.vertices]).reshape(-1, 3); t = np.array([l.vertices[:] for l in done.loop_triangles]).reshape(-1, 3)
        near = np.array([np.argmin(((p - w) ** 2).sum(1)) for w in v], int) if len(v) else np.zeros(0, int)
        nn = normals(v, [tuple(f) for f in t]) if len(t) else v
        parts.append((v, t, nn, colour[near], u[near], limb)); bpy.data.objects.remove(ob)
    # Light that the figure keeps from itself.
    pts = np.concatenate([a[0] for a in parts]); offs = np.cumsum([0] + [len(a[0]) for a in parts]); tris = np.concatenate([a[1] + o for a, o in zip(parts, offs)])
    nn = np.concatenate([a[2] for a in parts]); col = np.concatenate([a[3] for a in parts]); u = np.concatenate([a[4] for a in parts]); limb = np.concatenate([np.full(len(a[0]), a[5]) for a in parts])
    tree = BVHTree.FromPolygons([Vector(v) for v in pts], [tuple(map(int, t)) for t in tris])
    rays = rng.normal(size=(28, 3)); rays /= np.linalg.norm(rays, axis=1, keepdims=True)
    open_ = np.empty(len(pts))
    for i, (v, m) in enumerate(zip(pts, nn)):
        r = np.where((rays @ m)[:, None] < 0, -rays, rays); w = np.abs(rays @ m); hit = 0
        for dirn, k in zip(r, w):
            h = tree.ray_cast(Vector(v + m * .0015), Vector(dirn), .11)
            if h[0] is not None: hit += k
        open_[i] = 1 - hit / w.sum()
    col = col.copy(); col[:, :3] *= (.42 + .58 * open_)[:, None]
    # To Blender's axes, from which the exporter turns them back.
    me = bpy.data.meshes.new(name); me.from_pydata([(v[0], -v[2], v[1]) for v in pts], [], [tuple(map(int, t)) for t in tris])
    a = me.color_attributes.new('Color', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', col.astype(np.float32).ravel())
    idx = tris.ravel(); lv = np.array([l.vertex_index for l in me.loops])
    for layer, (s_, t_) in (('fold', (u, np.zeros(len(u)))), ('limb', (limb.astype(float), np.array([F.pivot[int(l)] for l in limb])))):
        l = me.uv_layers.new(name=layer); l.data.foreach_set('uv', np.stack([s_[lv], 1 - t_[lv]], 1).astype(np.float32).ravel())
    me.normals_split_custom_set_from_vertices([(m[0], -m[2], m[1]) for m in nn])
    return me, len(tris)

from cast import CAST

made = []
os.makedirs(OUT, exist_ok=True)
for name, spec in CAST[CITY].items():
    if ONLY and name not in ONLY: continue
    F = dress(spec)
    for share, tail in ((1., ''), (.17, '_far')):
        me, n = build(name + tail, F, share); print('FIGURE', CITY, name + tail, n, 'triangles')
        me.use_fake_user = True; path = os.path.join(OUT, f'{CITY}_{name}{tail}.blend'); bpy.data.libraries.write(path, {me}); made.append((path, name + tail))
bpy.ops.wm.read_homefile(use_empty=True)
for path, name in made:
    with bpy.data.libraries.load(path) as (src, dst): dst.meshes = [name]
    bpy.context.scene.collection.objects.link(bpy.data.objects.new(name, dst.meshes[0])); os.remove(path)
bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, f'people_{CITY.lower()}.glb'), export_format='GLB', export_vertex_color='ACTIVE', export_all_vertex_colors=False,
    export_materials='NONE', export_texcoords=True, export_normals=True, export_animations=False, export_yup=True)
print('PEOPLE DONE', CITY, len(made))
