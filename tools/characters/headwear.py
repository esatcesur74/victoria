"""Models headwear of about 1600 and renders each piece to fit the faces of the governor.

blender --background --factory-startup --python tools/characters/headwear.py -- <out dir> [names...]

Writes cap_<name>.png and cap_<name>_mask.png (R dyed cap, G wrapped cloth), 480x640, covering
x 354..594 and y -20..300 of the 960x1200 body. Shapes follow miniatures and costume albums; they are not reconstructions.
Units: 1 = 1 cm, 6 body pixels. The brow ring lies at the origin, the face looks towards -Y.
"""
import math, os, sys
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

args = sys.argv[sys.argv.index('--') + 1:]
out = os.path.abspath(args[0])
rng = np.random.default_rng(1600)
TAU = math.tau
HEAD = (8.0, 9.6)      # half width and half depth of the head at the brow


# --- materials ---------------------------------------------------------------
def material(name, colour, rough=.85, weave=0., fuzz=0., metal=0., pattern=None, coat=0.):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    b = t.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    b.inputs['Sheen Weight'].default_value = fuzz
    b.inputs['Sheen Roughness'].default_value = .4
    b.inputs['Coat Weight'].default_value = coat
    tex = t.nodes.new('ShaderNodeTexNoise')
    tex.inputs['Scale'].default_value = .35
    tex.inputs['Detail'].default_value = 6
    coord = t.nodes.new('ShaderNodeTexCoord')
    t.links.new(coord.outputs['Object'], tex.inputs['Vector'])
    ramp = t.nodes.new('ShaderNodeMix')
    ramp.data_type = 'RGBA'
    c = np.array(colour)
    ramp.inputs['A'].default_value = (*(c * .8), 1)
    ramp.inputs['B'].default_value = (*np.minimum(c * 1.12, 1), 1)
    t.links.new(tex.outputs['Fac'], ramp.inputs['Factor'])
    last = ramp.outputs['Result']
    if pattern:
        last = pattern(t, last)
    t.links.new(last, b.inputs['Base Color'])
    if weave:
        fine = t.nodes.new('ShaderNodeTexNoise')
        fine.inputs['Scale'].default_value = weave
        fine.inputs['Detail'].default_value = 4
        t.links.new(coord.outputs['Object'], fine.inputs['Vector'])
        bump = t.nodes.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value = .35
        bump.inputs['Distance'].default_value = .08
        t.links.new(fine.outputs['Fac'], bump.inputs['Height'])
        t.links.new(bump.outputs['Normal'], b.inputs['Normal'])
    return m


def stripes(colours, count):
    """Coloured threads along the wrapped cloth, by the V of the surface."""
    def add(t, last):
        uv = t.nodes.new('ShaderNodeUVMap')
        sep = t.nodes.new('ShaderNodeSeparateXYZ')
        t.links.new(uv.outputs['UV'], sep.inputs[0])
        for k, (colour, width, shift) in enumerate(colours):
            f = t.nodes.new('ShaderNodeMath'); f.operation = 'MULTIPLY_ADD'
            f.inputs[1].default_value, f.inputs[2].default_value = count, shift
            t.links.new(sep.outputs['Y'], f.inputs[0])
            r = t.nodes.new('ShaderNodeMath'); r.operation = 'FRACT'
            t.links.new(f.outputs[0], r.inputs[0])
            q = t.nodes.new('ShaderNodeMath'); q.operation = 'LESS_THAN'
            q.inputs[1].default_value = width
            t.links.new(r.outputs[0], q.inputs[0])
            mix = t.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'
            t.links.new(q.outputs[0], mix.inputs['Factor'])
            t.links.new(last, mix.inputs['A'])
            mix.inputs['B'].default_value = (*colour, 1)
            last = mix.outputs['Result']
        return last
    return add


def flat(name, colour):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    e, o = t.nodes.new('ShaderNodeEmission'), t.nodes.new('ShaderNodeOutputMaterial')
    e.inputs[0].default_value = (*colour, 1)
    t.links.new(e.outputs[0], o.inputs[0])
    return m


# --- shapes ------------------------------------------------------------------
def surface(name, point, nu, nv, mat, part, closed=True, thick=0.):
    """A grid over u (around) and v (up). point(u, v) gives the place."""
    verts = [point(TAU * i / nu if closed else i / (nu - 1), j / (nv - 1)) for j in range(nv) for i in range(nu)]
    faces, uvs = [], []
    for j in range(nv - 1):
        for i in range(nu if closed else nu - 1):
            k = (i + 1) % nu
            faces.append((j * nu + i, j * nu + k, (j + 1) * nu + k, (j + 1) * nu + i))
            uvs += [(i / nu, j / (nv - 1)), ((i + 1) / nu, j / (nv - 1)), ((i + 1) / nu, (j + 1) / (nv - 1)), (i / nu, (j + 1) / (nv - 1))]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    layer = mesh.uv_layers.new(name='UVMap')
    layer.data.foreach_set('uv', np.array(uvs, np.float32).ravel())
    mesh.polygons.foreach_set('use_smooth', [True] * len(faces))
    mesh.materials.append(mat)
    o = bpy.data.objects.new(name, mesh)
    o['part'] = part
    bpy.context.collection.objects.link(o)
    if thick:
        s = o.modifiers.new('thick', 'SOLIDIFY')
        s.thickness, s.offset = thick, 0
    return o


def profile(points):
    """Smooth radius and height along v from a few hand-set points."""
    p = np.array(points, float)
    d = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]
    d /= d[-1]
    tangent = np.gradient(p, d, axis=0)
    def at(v):
        i = min(len(d) - 2, max(0, int(np.searchsorted(d, v) - 1)))
        h = d[i + 1] - d[i]
        t = min(1, max(0, (v - d[i]) / h))
        a, b, c, e = 2*t**3 - 3*t*t + 1, t**3 - 2*t*t + t, -2*t**3 + 3*t*t, t**3 - t*t
        r = a * p[i] + b * h * tangent[i] + c * p[i + 1] + e * h * tangent[i + 1]
        return max(0, r[0]), r[1]
    return at


def around(r, z, u, deep=1.15, lean=0.):
    return Vector((r * math.cos(u), r * deep * math.sin(u) + lean * z, z))


def fold(u, v, turns, slant, seed, sharp=.75):
    """Rolled cloth: ridges that climb around the head and cross each other here and there."""
    p = Vector((math.cos(u) * 1.3, math.sin(u) * 1.3, v * 3 + seed))
    wander = noise.noise(p) * .9 + noise.noise(p * 2.3) * .35
    a = v * turns + slant * math.sin(u + 2.1 + seed) + wander
    ridge = abs(math.sin(math.pi * a)) ** sharp
    b = v * turns * 2.3 - slant * 1.4 * math.sin(u + .6) + wander * 1.8 + seed
    # Fine creases where the cloth is pulled tight.
    q = Vector((math.cos(u + slant * v) * 1.8, math.sin(u + slant * v) * 1.8, v * turns * 1.9 + .8 * math.sin(u * 2 + seed) + seed))
    crease = (1 - abs(noise.noise(q)) * 2.4) * .24 + (1 - abs(noise.noise(q * 2.1)) * 2.4) * .10
    return ridge * .62 + (abs(math.sin(math.pi * b)) ** .8) * .22 + crease


def turban(points, mat, turns=7, slant=.9, depth=.55, seed=0., deep=1.12, lean=.05):
    at = profile(points)
    def point(u, v):
        r, z = at(v)
        edge = min(1, v * 9, (1 - v) * 9)
        swell = 1 + .035 * noise.noise(Vector((math.cos(u), math.sin(u), seed + 7)))
        # Each turn of the cloth lies a little higher on one side.
        z += .45 * math.sin(u + .8 + seed) * edge
        r = r * swell + depth * edge * (fold(u, v, turns, slant, seed) - .5)
        return around(r, z, u, deep, lean)
    return surface('wrap', point, 420, 170, mat, 'wrap')


def crown(points, mat, part='cap', seams=0, soft=.12, seed=0., deep=1.12, lean=.05):
    at = profile(points)
    def point(u, v):
        r, z = at(v)
        k = soft * 2.2 * noise.noise(Vector((math.cos(u) * 1.1, math.sin(u) * 1.1, z * .12 + seed)))
        k += soft * .8 * noise.noise(Vector((math.cos(u) * 3, math.sin(u) * 3, z * .4 + seed)))
        if seams:
            k -= .16 * max(0, 1 - abs(math.sin(seams * u / 2)) * 9)
        return around(max(0, r + k * min(1, r / 2)), z, u, deep, lean)
    return surface('crown', point, 260, 120, mat, part)


def lining():
    """The dark inside, seen under the edge."""
    at = profile([(8.5, .4), (8.0, 2.5), (5, 5.5), (0, 6)])
    surface('lining', lambda u, v: around(*at(v), u, 1.08, .05), 64, 16, material('dark', (.012, .009, .007)), 'none')
    # The head itself is left out of the picture: the face lies behind this layer.
    at = profile([(4, -16), (7.0, -9), (7.35, -2), (7.3, 2), (5, 4.6), (0, 5)])
    head = surface('head', lambda u, v: around(*at(v), u, 1.12, .05), 64, 32, material('skin', (.3, .2, .14)), 'head')
    head.is_holdout = True


def strands(roots, tips, mat, thick, part='none', bend=None, steps=7):
    """Fur, feathers and tassels as real hairs. roots and tips: n x 3."""
    n = len(roots)
    h = bpy.data.hair_curves.new('hair')
    h.add_curves([steps] * n)
    t = np.linspace(0, 1, steps)[None, :, None]
    p = roots[:, None] * (1 - t) + tips[:, None] * t
    if bend is not None:
        p = p + bend[:, None] * (t * t)
    h.position_data.foreach_set('vector', p.astype(np.float32).ravel())
    rad = np.broadcast_to(thick * (1 - .85 * t[..., 0]), (n, steps)).astype(np.float32)
    a = h.attributes.get('radius') or h.attributes.new('radius', 'FLOAT', 'POINT')
    a.data.foreach_set('value', rad.ravel().copy())
    h.materials.append(mat)
    o = bpy.data.objects.new('hair', h)
    o['part'] = part
    bpy.context.collection.objects.link(o)
    return o


def fur(point, count, length, mat, flow=(0, 0, -.5), part='none', thick=.022):
    """Hairs over a surface given by point(u, v)."""
    u, v = rng.random(count) * TAU, rng.random(count)
    p = np.array([point(a, b) for a, b in zip(u, v)])
    q = np.array([point(a + .01, b) for a, b in zip(u, v)]) - p
    w = np.array([point(a, min(1, b + .01) if b < .99 else b - .01) for a, b in zip(u, v)]) - p
    w[v >= .99] *= -1
    n = np.cross(q, w)
    n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9
    clump = np.array([noise.noise_vector(Vector(x) * .55) for x in p])
    way = n + np.array(flow) + clump * .9 + rng.normal(0, .16, (count, 3))
    way /= np.linalg.norm(way, axis=1, keepdims=True)
    size = length * (.55 + .6 * rng.random((count, 1)))
    return strands(p, p + way * size, mat, thick, part, np.array([[0, 0, -.35 * length]]) * np.ones((count, 1)))


def ball(at, r, mat, squash=1.):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, radius=r, location=at)
    o = bpy.context.object
    o.scale.y = squash
    bpy.ops.object.shade_smooth()
    o.data.materials.append(mat)
    o['part'] = 'none'
    return o


def plume(foot, height, lean, count, mat, spread=1.6, droop=2.2):
    """An egret plume: thin quills that part and nod at the top."""
    foot = np.array(foot, float)
    r = rng.normal(0, .12, (count, 3))
    side = rng.normal(0, 1, (count, 1)) * spread
    size = height * (.62 + .4 * rng.random((count, 1)))
    tips = foot + np.array([[0, 0, 1.]]) * size + side * np.array([[1, .25, 0]]) + np.array([lean]) * size
    bend = side * np.array([[.8, 0, -.25]]) + np.array([[0, .4, -droop * .35]]) * rng.random((count, 1))
    return strands(foot + r, tips, mat, .05, 'none', bend, 14)


# --- the pieces --------------------------------------------------------------
LINEN = (.62, .56, .46)
gold = lambda: material('gold', (.62, .38, .10), .32, metal=1.)
BULGE = [(8.9, -.6), (10.6, .3), (13.2, 2.6), (14.2, 6), (13.0, 9.6), (9.6, 11.8), (6.5, 11.6)]


def mucevveze():
    turban(BULGE, material('linen', LINEN, .9, 9, .3), 7, .9, .6, 1)
    crown([(7.2, 8), (7.6, 14), (8.1, 20), (8.1, 24), (7.2, 25.4), (3.5, 25.9), (0, 25.9)], material('velvet', (.36, .02, .025), .75, 14, .9), seams=0)
    ball((-2.6, -16.3, 6.4), 1.0, material('ruby', (.45, .003, .012), .06, coat=1.), .6)
    ring = ball((-2.6, -15.9, 6.4), 1.4, gold(), .35)
    plume((-2.6, -15.6, 7.4), 13, (-.03, .1, 0), 420, material('egret', (.75, .72, .66), .6))


def kallavi():
    """The tall muslin cap of a vizier with its slanting gold band."""
    m = material('muslin', (.66, .61, .52), .85, 8, .3)
    def point(u, v):
        z = v * 27
        r = 9.3 + 2.6 * v + .5 * math.sin(math.pi * v)
        top = max(0, (v - .93) / .07)
        r *= math.sqrt(max(0, 1 - top * top))
        k = 1 - .05 * (.5 + .5 * math.cos(4 * u)) + .02 # four soft corners
        r = r * k + .3 * (fold(u, v, 13, .5, 3.) - .5) * (1 - top)
        return around(r, z - .6, u, 1.08, .06)
    surface('wrap', point, 420, 260, m, 'wrap')
    def band(u, v):                                      # slants from the brow to the crown
        a = -math.pi * .98 + u * math.pi * 1.05
        z = 2.5 + 20 * u + (v - .5) * 3.4
        w = z / 27
        r = (9.3 + 2.6 * w + .5 * math.sin(math.pi * w)) * (1.02 - .05 * (.5 + .5 * math.cos(4 * a))) + .3
        return around(r, z - .6, a, 1.08, .06)
    surface('band', band, 160, 16, material('cloth of gold', (.58, .36, .09), .38, 18, metal=.85), 'none', False, .1)


def kalpak():
    """Lambskin with a cloth top."""
    base = profile([(8.8, -.8), (10.4, 1), (11, 6), (11.2, 10), (10.6, 12.2), (9, 12.4)])
    point = lambda u, v: around(*base(v), u, 1.12, .05)
    surface('hide', point, 120, 40, material('hide', (.02, .014, .01), .9), 'none')
    fur(point, 60000, 1.5, material('lamb', (.05, .032, .022), .55, fuzz=.3), (0, 0, .15), thick=.03)
    crown([(9.4, 10), (9.7, 14), (8.8, 18), (5.5, 20.6), (0, 21.2)], material('broadcloth', (.36, .02, .025), .85, 12, .7), seams=4, soft=.3)


def felt():
    """White felt cap of the western mountains."""
    crown([(8.6, -.9), (9, 0), (9.1, 4), (8.6, 8), (6.8, 11), (3.6, 12.7), (0, 13.2)], material('felt', (.62, .57, .48), .95, 5, .8), 'wrap', soft=.18)
    at = profile([(9.0, -1.1), (9.45, -.5), (9.4, 1.2), (9.1, 1.6)])
    surface('rim', lambda u, v: around(*at(v), u, 1.12, .05), 200, 14, material('rim', (.5, .45, .37), .95, 5, .8), 'wrap')


def sikke():
    """The tall honey-coloured felt of the dervish lodges."""
    crown([(8.7, -.8), (9, .2), (8.8, 8), (8.3, 17), (7.4, 23), (4.6, 26), (0, 26.8)], material('camel felt', (.36, .21, .09), .95, 6, .9), soft=.2)
    turban([(8.9, -.9), (9.9, -.2), (10.4, 1.6), (9.9, 3.4), (9.0, 3.8)], material('linen', LINEN, .9, 9, .3), 3, .5, .35, 4)


def barata():
    """Red cap of the palace gardeners: a long sack that falls to the side."""
    def spine(t):
        a = t * 2.75
        return Vector((9.5 * (1 - math.cos(a)) * .62 * t ** .4 if t > 0 else 0, 1.5 * t, 11.5 * math.sin(min(a, 2.75)) * (1.12 - .1 * t) + (0 if a < 1.57 else -3.5 * (a - 1.57))))
    def point(u, v):
        t = v
        c, d = spine(t), spine(min(1, t + .01)) - spine(max(0, t - .01))
        d.normalize()
        side = Vector((d.z, 0, -d.x)).normalized()
        back = d.cross(side)
        r = 9.0 * (1 - t) ** .45 * (1 - .12 * t) + .0
        wrinkle = .42 * min(1, t * 5) * (fold(u, t * .8, 9, .8, 5.) - .5)
        r = max(0, r + wrinkle * min(1, r / 3))
        return c + side * (r * math.cos(u)) - back * (r * (1.14 if t < .3 else 1.14 - .4 * (t - .3)) * math.sin(u)) + Vector((0, 0, -.8))
    surface('sack', point, 300, 200, material('broadcloth', (.36, .02, .025), .88, 10, .8), 'cap')
    at = profile([(8.9, -1.3), (9.45, -.7), (9.6, .7), (9.3, 1.5)])
    surface('rim', lambda u, v: around(*at(v), u, 1.12, .05), 200, 16, material('hem', (.30, .017, .02), .88, 10, .8), 'cap')


def maghribi():
    """Striped cloth of the western harbours, one end over the shoulder."""
    m = material('striped', (.55, .47, .35), .9, 10, .3, pattern=stripes([((.05, .09, .2), .16, .1), ((.3, .03, .03), .05, .52)], 9))
    turban([(8.9, -.9), (10.4, 0), (12.3, 2.2), (12.6, 5.2), (11, 8.2), (8, 9.8), (5, 9.9)], m, 6, 1.3, .75, 8)
    crown([(6, 8), (5.6, 10.4), (3.4, 11.6), (0, 11.9)], material('broadcloth', (.36, .02, .025), .88, 10, .8))
    def tail(u, v):
        w = (u - .5) * (5.5 + 1.5 * v)
        z = 6 - 25 * v
        ripple = .7 * math.sin(u * 9 + v * 2) * (.3 + v) + .5 * noise.noise(Vector((u * 3, v * 3, 2)))
        return Vector((11.0 + 1.2 * math.sin(v * 2.6) + w * .45, 5.5 + w * .9 + ripple, z))
    surface('tail', tail, 60, 90, m, 'none', False, .12)


def yemeni():
    """A printed kerchief wound round a low red cap, as craftsmen and boatmen wore it."""
    crown([(8.4, 0), (8.7, 6), (8.2, 10.5), (5.4, 12.6), (0, 13)], material('broadcloth', (.36, .02, .025), .9, 10, .8))
    m = material('kerchief', (.5, .42, .3), .9, 11, .2, pattern=stripes([((.32, .05, .03), .3, .1), ((.06, .1, .07), .1, .6)], 5))
    turban([(8.8, -1.1), (10, -.3), (11, 1.8), (10.7, 4.2), (9.3, 5.8), (8.2, 5.9)], m, 4, 1.6, .7, 11)


def capotain():
    """The tall felt hat of the northern merchants, with a band and a plume."""
    m = material('beaver', (.022, .019, .018), .8, 9, .9)
    crown([(8.5, -.6), (8.5, 3), (8.0, 9), (7.2, 14.5), (5.4, 16.2), (0, 16.6)], m, 'none', soft=.2)
    def brim(u, v):
        r = 8.4 + v * 7.4
        z = -.5 + v * (.8 + 1.5 * math.cos(2 * u + .4)) + .35 * noise.noise(Vector((math.cos(u) * 1.6, math.sin(u) * 1.6, 3))) * v * 2
        return around(r, z, u, 1.1, .05)
    surface('brim', brim, 200, 24, m, 'none', True, .28)
    at = profile([(8.75, -.3), (8.95, .3), (8.75, 2.2), (8.5, 2.6)])
    surface('band', lambda u, v: around(*at(v), u, 1.12, .05), 200, 12, material('silk', (.12, .03, .03), .5, 14, .5), 'none')
    feather((6.0, -9.0, 1.2), 17, material('ostrich', (.62, .58, .5), .7, fuzz=.4))


def feather(foot, length, mat):
    """An ostrich feather lying back over the brim."""
    n, t = 9000, None
    t = rng.random(n) ** .8
    foot = np.array(foot, float)
    a = t[:, None]
    stem = foot + a * length * np.array([[.40, .50, .72]]) + (a ** 2) * np.array([[4.5, 2.5, -6.5]])
    side = np.where(rng.random((n, 1)) < .5, -1., 1.)
    wide = 3.4 * np.sin(np.pi * (.12 + .84 * a)) ** .7
    way = side * np.array([[.75, -.35, .1]]) + np.array([[.3, .55, .15]]) + rng.normal(0, .22, (n, 3))
    way /= np.linalg.norm(way, axis=1, keepdims=True)
    return strands(stem, stem + way * wide, mat, .035, 'none', np.array([[.3, .4, -1.8]]) * wide / 2.4, 9)


def bonnet():
    """The black velvet cap of a Venetian secretary."""
    m = material('velvet', (.02, .016, .018), .7, 12, 1.)
    crown([(8.6, -.8), (9.0, .2), (11.4, 3.4), (12.0, 5.6), (10.4, 7.6), (6, 8.8), (0, 9)], m, 'none', seams=8, soft=.5, lean=.12)
    at = profile([(8.8, -1.2), (9.35, -.6), (9.3, 1.6), (8.9, 2)])
    surface('band', lambda u, v: around(*at(v), u, 1.12, .05), 200, 12, material('grosgrain', (.03, .024, .024), .6, 16, .5), 'none')


def fez_shawl():
    """A cashmere shawl wound wide and flat, the fashion of rich merchants."""
    m = material('shawl', (.34, .06, .04), .85, 10, .4, pattern=stripes([((.5, .33, .1), .12, .2), ((.05, .11, .09), .2, .55), ((.55, .45, .3), .04, .8)], 7))
    turban([(8.9, -.8), (11, .2), (14.6, 2.4), (15.2, 5), (13.2, 7.6), (9, 9), (6, 9)], m, 5, 1.1, .7, 14)
    crown([(6.6, 7), (6.6, 11.5), (5.6, 13.4), (2.6, 14), (0, 14)], material('broadcloth', (.36, .02, .025), .88, 10, .8), seams=6)


ALL = dict(mucevveze=mucevveze, kallavi=kallavi, kalpak=kalpak, felt=felt, sikke=sikke, barata=barata,
           maghribi=maghribi, yemeni=yemeni, shawl=fez_shawl, capotain=capotain, bonnet=bonnet)


# --- studio ------------------------------------------------------------------
def light(name, at, size, power, colour):
    l = bpy.data.lights.new(name, 'AREA')
    l.size, l.energy, l.color = size, power, colour
    o = bpy.data.objects.new(name, l)
    o.location = at
    o.rotation_euler = (Vector((0, 0, 8)) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
    o['part'] = 'light'
    bpy.context.collection.objects.link(o)


def studio():
    s = bpy.context.scene
    s.render.engine = 'CYCLES'
    p = bpy.context.preferences.addons['cycles'].preferences
    for kind in ('OPTIX', 'CUDA'):
        try:
            p.compute_device_type = kind
            p.get_devices()
            for d in p.devices:
                d.use = d.type == kind
            s.cycles.device = 'GPU'
            break
        except TypeError:
            pass
    s.cycles.samples, s.cycles.use_denoising = 256, True
    s.render.film_transparent = True
    s.render.resolution_x, s.render.resolution_y = 480, 640
    s.view_settings.view_transform = 'Standard'
    s.render.image_settings.color_mode = 'RGBA'
    # Seen from below, the head turned a little to the left and leaning a little to the right.
    c = bpy.data.cameras.new('camera')
    c.type, c.ortho_scale = 'ORTHO', 320 / 6
    o = bpy.data.objects.new('camera', c)
    bpy.context.collection.objects.link(o)
    turn, up = math.radians(18), math.radians(-13)
    look = Vector((math.sin(turn) * math.cos(up), math.cos(turn) * math.cos(up), -math.sin(up)))
    m = look.to_track_quat('-Z', 'Y').to_matrix().to_4x4() @ Matrix.Rotation(math.radians(3.5), 4, 'Z')
    # The ring (0,0,0) stands at x 474, y 216 of the body; the picture centre is x 474, y 140.
    m.translation = -look * 200 + (m.to_3x3() @ Vector((0, 1, 0))) * (76 / 6)
    o.matrix_world = m
    s.camera = o
    w = bpy.data.worlds.new('w')
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.05, .042, .035, 1)
    s.world = w
    light('key', (-75, -70, 50), 40, 70000, (1, .80, .56))
    light('fill', (60, -90, 5), 80, 13000, (1, .74, .52))
    light('rim', (55, 70, 60), 30, 30000, (1, .62, .34))


for name in args[1:] or ALL:
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    lining()
    ALL[name]()
    studio()
    scene = bpy.context.scene
    scene.render.filepath = os.path.join(out, f'cap_{name}.png')
    bpy.ops.render.render(write_still=True)
    # The same view with the parts in flat colours.
    kinds = {'cap': flat('r', (1, 0, 0)), 'wrap': flat('g', (0, 1, 0)), 'none': flat('k', (0, 0, 0))}
    kinds['head'] = kinds['none']
    for o in scene.objects:
        if o.type in ('MESH', 'CURVES'):
            o.data.materials.clear()
            o.data.materials.append(kinds[o.get('part', 'none')])
    scene.cycles.samples, scene.cycles.use_denoising = 24, False
    scene.render.film_transparent = False
    scene.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    scene.render.image_settings.color_mode = 'RGB'
    scene.render.filepath = os.path.join(out, f'cap_{name}_mask.png')
    bpy.ops.render.render(write_still=True)
    def pixels(path):
        im = bpy.data.images.load(path)
        im.colorspace_settings.name = 'Non-Color'
        d = np.empty(len(im.pixels), np.float32)
        im.pixels.foreach_get(d)
        return d.reshape(-1, 4)
    p, q = pixels(os.path.join(out, f'cap_{name}.png')), pixels(os.path.join(out, f'cap_{name}_mask.png'))
    luma = p[:, :3] @ np.array([.3, .59, .11], np.float32)
    # Mean light of the dyed parts: the game divides by it.
    print('DONE', name, *(round(float((luma * q[:, k]).sum() / max(1, q[:, k].sum())), 3) for k in (0, 1)))
