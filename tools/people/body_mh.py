# Bodies straight from the MakeHuman data files (CC0), for a Blender without the MPFB add-on.
# MAKEHUMAN names a folder with base.obj, default.mhskel, default_weights.mhw and targets.npz.
import json, os
import numpy as np

FOLDER = os.environ.get('MAKEHUMAN', '')
UNIT = .25 * .1         # decimetres to units of four metres
_data = {}
NEXT = {'upperarm01': ('lowerarm01', 'head'), 'lowerarm01': ('wrist', 'head'), 'upperleg01': ('lowerleg01', 'head'), 'lowerleg01': ('foot', 'head')}

def _load():
    if _data: return _data
    points, uvs, faces, corners, groups, group = [], [], [], [], {}, None
    for line in open(os.path.join(FOLDER, 'base.obj')):
        w = line.split()
        if not w: continue
        if w[0] == 'v': points.append([float(a) for a in w[1:4]])
        elif w[0] == 'vt': uvs.append([float(a) for a in w[1:3]])
        elif w[0] == 'g': group = w[1]
        elif w[0] == 'f':
            ids = [a.split('/') for a in w[1:]]; f = tuple(int(a[0]) - 1 for a in ids)
            faces.append(f); corners += [(int(a[0]) - 1, int(a[1]) - 1) for a in ids]
            groups.setdefault(group, set()).update(f)
    uv = np.zeros((len(points), 2))
    for v, t in corners: uv[v] = uvs[t]
    rig = json.load(open(os.path.join(FOLDER, 'default.mhskel')))
    weights = json.load(open(os.path.join(FOLDER, 'default_weights.mhw')))['weights']
    _data.update(points=np.array(points), uv=uv, faces=faces, groups={k: sorted(v) for k, v in groups.items()}, bones=rig['bones'], joints=rig['joints'],
        weights={b: np.array(l) for b, l in weights.items()}, targets=np.load(os.path.join(FOLDER, 'targets.npz')))
    return _data

def _share(x, low, mid, high): return {low: max(0, 1 - 2 * x), mid: 1 - abs(2 * x - 1), high: max(0, 2 * x - 1)}

def _shape(d, sex, age, weight, muscle, height, races):
    p = d['points'].copy(); z = d['targets']
    def add(name, k):
        key = f'targets/macrodetails/{name}'
        if k > .001 and key + '.index' in z.files: p[z[key + '.index']] += k * 1e-3 * z[key + '.vector']
    if age < .5: young = max(0, (age - .1875) * 3.2); ages = dict(baby=max(0, 1 - age * 5.333), child=max(0, min(1, 5.333 * age) - young), young=young)
    else: ages = dict(young=2 - 2 * age, old=2 * age - 1)
    for s, ks in (('male', sex), ('female', 1 - sex)):
        for a, ka in ages.items():
            for r, kr in races.items(): add(f'{r}-{s}-{a}', ks * ka * kr)
            for m, km in _share(muscle, 'minmuscle', 'averagemuscle', 'maxmuscle').items():
                for w, kw in _share(weight, 'minweight', 'averageweight', 'maxweight').items():
                    k = ks * ka * km * kw; add(f'universal-{s}-{a}-{m}-{w}', k)
                    for h, kh in (('minheight', max(0, 1 - 2 * height)), ('maxheight', max(0, 2 * height - 1))): add(f'height/{s}-{a}-{m}-{w}-{h}', k * kh)
    return p

def _between(a, b):
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); v = np.cross(a, b); k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + k + k @ k / (1 + a @ b + 1e-9)

def _about(axis, t):
    x, y, z = axis; k = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]]); return np.eye(3) + np.sin(t) * k + (1 - np.cos(t)) * k @ k

def make_body(attitudes, sex, age, weight, muscle, height, race, attitude):
    """The same answer as make_body in build_people.py: points forward, up and to the right."""
    d = _load()
    races = dict(asian=1.) if race == 'east' else dict(asian=.25, caucasian=.55, african=.20) if race == 'south' else dict(african=1.) if race == 'african' else dict(caucasian=1.)
    p = _shape(d, sex, age, weight, muscle, height, races)
    bones, joints = d['bones'], d['joints']
    def end(b, e, limb=None):       # a limb is aimed from joint to joint, whatever bones lie between
        if limb: b, e = (b + limb[-2:], 'head') if b else (limb, 'tail')
        return p[joints[bones[b][e]]].mean(0)
    a = attitudes[attitude]; lean = a.get('lean', 0) + (.10 if age > .85 else 0)
    aim, turn = {}, {}
    for bone, part in (('spine04', .4), ('spine03', .35), ('spine02', .25), ('neck01', -.9)): turn[bone] = ((1, 0, 0), lean * part)
    turn['head'] = ((0, 1, 0), a.get('turn', 0) * 2)
    for side, s in (('L', 1), ('R', -1)):
        way = lambda v: np.array((v[2] * s, v[1], v[0]), float)
        upper, lower = a['arms'][0 if s > 0 else 1]
        aim['upperarm01.' + side] = way(upper); aim['lowerarm01.' + side] = way(lower); aim['wrist.' + side] = way(lower)
        thigh, calf = a.get('legs', ((.0, -1, .03), (-.03, -1, .02)))
        aim['upperleg01.' + side] = way(thigh); aim['lowerleg01.' + side] = way(calf); aim['foot.' + side] = way(calf if attitude == 'floor' else (.86, -.50, .12))
    moved = {}
    def frame(b):
        if b is None: return np.eye(3), np.zeros(3)
        if b not in moved:
            r, t = frame(bones[b]['parent']); h = end(b, 'head'); m = np.eye(3)
            if b in aim: m = _between(r @ (end(*NEXT.get(b[:-2], ('', '')), b) - h), aim[b])
            if b in turn: m = _about(*turn[b]) @ m
            q = m @ r; moved[b] = (q, r @ h + t - q @ h)
        return moved[b]
    for b in bones: frame(b)
    out, total, best = np.zeros_like(p), np.zeros(len(p)), np.zeros(len(p)); where = np.ones(len(p), int)
    def part(b):
        s = 1 if b.endswith('.R') else 0; n = b.split('.')[0]
        if n.startswith(('upperarm', 'lowerarm')): return 2 + s
        if n.startswith(('wrist', 'finger', 'metacarpal')): return 4 + s
        if n.startswith(('upperleg', 'lowerleg')): return 6 + s
        if n.startswith(('foot', 'toe')): return 8 + s
        if n.startswith(('spine', 'root', 'clavicle', 'shoulder', 'breast', 'pelvis')): return 1
        return 0
    kinds = np.zeros((len(p), 10))
    for b, l in d['weights'].items():
        i, w = l[:, 0].astype(int), l[:, 1]; r, t = moved[b]
        out[i] += (p[i] @ r.T + t) * w[:, None]; total[i] += w; kinds[i, part(b)] += w
    held = total > 1e-6; out[held] /= total[held][:, None]; where[held] = kinds[held].argmax(1)
    neck = end('neck01', 'head')[1]; r, t = moved['head']; loose = ~held & (p[:, 1] > neck); out[loose] = p[loose] @ r.T + t; stay = ~held & ~loose; out[stay] = p[stay]
    to = lambda v: np.stack([v[..., 2], v[..., 1], -v[..., 0]], -1) * UNIT
    head = lambda b: to(moved[b][0] @ end(b, 'head') + moved[b][1])
    names = dict(pelvis='root', spine_01='spine04', spine_02='spine03', spine_03='spine02', neck_01='neck01')
    for side in 'lr':
        for ours, theirs in (('upperarm', 'upperarm01'), ('lowerarm', 'lowerarm01'), ('hand', 'wrist'), ('thigh', 'upperleg01')): names[f'{ours}_{side}'] = f'{theirs}.{side.upper()}'
    spots = {k: head(b) for k, b in names.items()}; spots['Root'] = np.zeros(3)
    q = to(out); seen = {k: q[v].mean(0) for k, v in d['groups'].items() if k.startswith('joint-')}
    return dict(p=q, faces=d['faces'], where=where, joints=seen, uv=d['uv'], spots=spots)
