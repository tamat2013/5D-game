"""Models of the two graphics styles. Run: blender -b --factory-startup -P art/make_looks.py -- <out dir>
Toy_*, Kid_* = the soft, finely detailed fun style with a young explorer; Real_*, Man_* = the realistic one with a hiker. Both heroes are 6 parts whose origin is the joint."""
import bpy, math, os, random, sys
import numpy as np
from mathutils import Matrix, Vector, noise
OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1]); os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mats, models = {}, []
def M(n):
    if n not in mats: mats[n] = bpy.data.materials.new(n)
    return mats[n]
def sel(o):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
def put(o, mat): o.data.materials.append(M(mat)); return o
def smooth(o, angle=40): sel(o); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle)); return o
def mod(o, kind, **k):
    sel(o); m = o.modifiers.new("m", kind)
    for a, v in k.items(): setattr(m, a, v)
    bpy.ops.object.modifier_apply(modifier="m"); return o
def join(name, parts):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    o = bpy.context.object; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); o.name = name; models.append(o); return o
def box(p, s, mat, r=.04, rot=(0, 0, 0), seg=3):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p, rotation=rot); o = bpy.context.object; o.scale = s
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if r: mod(o, "BEVEL", width=min(r, min(s) * .49), segments=seg)
    return smooth(put(o, mat))
def ball(p, r, mat, seg=24, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, radius=1, location=p, rotation=rot); o = bpy.context.object; o.scale = r if hasattr(r, "__len__") else (r,) * 3
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return smooth(put(o, mat), 180)
def cyl(p, r, h, mat, r2=None, n=24, rot=(0, 0, 0), bevel=0):
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r, radius2=r if r2 is None else r2, depth=h, location=p, rotation=rot); o = put(bpy.context.object, mat)
    if bevel: mod(o, "BEVEL", width=bevel, segments=3, limit_method="ANGLE")
    return smooth(o)
def ring(p, R, r, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=40, minor_segments=10, location=p, rotation=rot); return smooth(put(bpy.context.object, mat), 180)

# ---------- natural things ----------
class Mesh:
    """Own mesh data, so that leaf cards keep their UVs and soft, tree-shaped normals."""
    def __init__(s): s.v, s.f, s.n, s.uv, s.m = [], [], [], [], []
    def tube(s, pts, radii, mat, sides):
        base = len(s.v); up = Vector((.3, .9, .2))
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a = d.cross(up).normalized(); b = d.cross(a)
            for k in range(sides):
                t = k * math.tau / sides; n = a * math.cos(t) + b * math.sin(t); s.v.append(p + n * radii[i] * (1 + .12 * math.sin(3 * t + i))); s.n.append(n); s.uv.append((0, 0))
        for i in range(len(pts) - 1):
            for k in range(sides):
                q = (k + 1) % sides; s.f.append((base + i * sides + k, base + i * sides + q, base + (i + 1) * sides + q, base + (i + 1) * sides + k)); s.m.append(mat)
    def card(s, p, d, side, w, l, nrm, mat, bend=.12):
        b = len(s.v); mid = p + d * l * .5 + d.cross(side) * l * bend; end = p + d * l
        for q, y in ((p, 0), (mid, .5), (end, 1)):
            for x in (-.5, .5): s.v.append(q + side * w * x); s.n.append(nrm); s.uv.append((x + .5, y))
        for i in (0, 2): s.f.append((b + i, b + i + 1, b + i + 3, b + i + 2)); s.m.append(mat)
    def done(s, name, names):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); uv = me.uv_layers.new()
        for l in me.loops: uv.data[l.index].uv = s.uv[l.vertex_index]
        for p, m in zip(me.polygons, s.m): p.material_index = m; p.use_smooth = True
        for n in names: me.materials.append(M(n))
        me.normals_split_custom_set_from_vertices([n.normalized() for n in s.n]); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); models.append(o); return o
rnd = random.Random(11)
def rv(): return Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized()
def broad(name, h, spread, cards, seed, leaf, size=.62, low=False):
    rnd.seed(seed); m = Mesh(); tips = []
    def grow(p, d, l, r, level):
        n = 5 if level < 2 else 3; pts, rad = [p.copy()], [r * (1.5 if level == 0 else 1)]
        for i in range(n): d = (d + rv() * (.12 if level == 0 else .25) + Vector((0, 0, .1 if level else .05))).normalized(); p = p + d * l / n; pts.append(p.copy()); rad.append(r * (1 - .5 * (i + 1) / n))
        if not low or level < 2: m.tube(pts, rad, 0, (4 if low else 12, 4 if low else 7, 4, 3)[level])
        if level >= 2: tips.extend(pts[1:])
        if level < 3:
            for i in range((7, 4, 3)[level]):
                t = .45 + .55 * (i + rnd.random()) / (7, 4, 3)[level]; q = pts[min(n, int(t * n + .5))]; a = i * 2.4 + rnd.random(); out = Vector((math.cos(a), math.sin(a), .35 + .3 * rnd.random()))
                grow(q, (d * .35 + out).normalized(), l * (.52 if level else spread) * rnd.uniform(.8, 1.2), r * .42, level + 1)
    grow(Vector((0, 0, -.2)), Vector((0, 0, 1)), h, .17, 0); c = Vector((0, 0, h * .95))
    for i in range(cards):
        p = rnd.choice(tips) + rv() * .13; n = (p - c + Vector((0, 0, .5))).normalized(); d = (n + rv() * .8).normalized(); m.card(p, d, d.cross(rv()).normalized(), size, size * 1.1, (n * 2 + rv() * .5), 1)
    m.done(name + ("_Low" if low else ""), ["Bark", leaf])
for n, sz, lw in ((1000, .5, False), (90, 1.5, True)): broad("Real_Tree1", 1.9, .72, n, 3, "Leaves", sz, lw); broad("Real_Tree3", 1.6, .85, n, 8, "Blossom", sz, lw)
for low in (False, True):
    rnd.seed(4); m = Mesh(); H = 4.6
    m.tube([Vector((.03 * math.sin(i), .03 * math.cos(i * 1.7), -.2 + H * i / 8)) for i in range(9)], [.17 * (1 - i / 8.4) for i in range(9)], 0, 8)
    for i in range(60 if low else 330):
        k = i / (60 if low else 330); z = .75 + (H - .8) * k; a = i * 2.399; L = (1.55 * (1 - k) ** .85 + .22) * rnd.uniform(.85, 1.1); d = Vector((math.cos(a), math.sin(a), -.22 + .5 * k)).normalized(); side = Vector((-math.sin(a), math.cos(a), 0)); p = Vector((0, 0, z))
        nr = Vector((math.cos(a), math.sin(a), .7))
        m.card(p, d, side, L * (1.5 if low else .8), L, nr, 1, -.1); low or m.card(p + Vector((0, 0, .02)), d, (side + Vector((0, 0, .9))).normalized(), L * .5, L * .95, nr, 1, -.08)
    m.card(Vector((0, 0, H - .55)), Vector((0, 0, 1)), Vector((1, 0, 0)), .3, .6, Vector((0, 0, 1)), 1, 0); m.card(Vector((0, 0, H - .55)), Vector((0, 0, 1)), Vector((0, 1, 0)), .3, .6, Vector((0, 0, 1)), 1, 0)
    m.done("Real_Tree2" + ("_Low" if low else ""), ["Bark", "Needles"])
rnd.seed(9); m = Mesh()
for i in range(120):
    n = rv(); n.z = abs(n.z); p = Vector((n.x * .5, n.y * .5, n.z * .42)); d = (n + rv() * .6 + Vector((0, 0, .3))).normalized(); m.card(p * .7, d, d.cross(rv()).normalized(), .42, .46, n, 1)
for i in range(6): a = i * 1.05; m.tube([Vector((0, 0, -.1)), Vector((math.cos(a) * .25, math.sin(a) * .25, .4))], [.02, .008], 0, 4)
m.done("Real_Bush", ["Bark", "Leaves"])
def stone(p, r, seed, sq=.7, sub=4):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=1, location=(0, 0, 0)); o = bpy.context.object; off = Vector((seed * 7.3, seed * 3.1, 1))
    cuts = [(Vector((math.sin(seed + i * 2.1), math.cos(seed * 1.7 + i * 2.7), math.sin(i * 1.3 + seed) * .8)).normalized(), .62 + .2 * abs(math.sin(i * 5 + seed))) for i in range(9)]
    for v in o.data.vertices:
        c = v.co.copy()
        for n, d in cuts:
            e = c.dot(n) - d
            if e > 0: c -= n * e * .92
        c *= 1 + .16 * noise.noise(c * 1.6 + off) + .07 * noise.noise(c * 5 + off) + .03 * noise.noise(c * 13 + off); v.co = Vector((c.x, c.y, c.z * sq)) * r
    o.location = p; return smooth(put(o, "Rock"), 50)
join("Real_Rock", [stone((0, 0, .15), .8, 1, .75), stone((.85, .25, .02), .42, 2, .7, 3), stone((-.5, -.6, 0), .28, 3, .7, 3)])
rs = random.Random(2)
def gable(x0, x1, y, z0, z1, mat, t=.14):
    """Two sloping roof slabs with a ridge along X."""
    L = math.hypot(y, z1 - z0); a = math.atan2(z1 - z0, y); return [box((((x0 + x1) / 2), s * y / 2, (z0 + z1) / 2), (x1 - x0, L + .1, t), mat, .02, (-s * a, 0, 0), 1) for s in (-1, 1)]
def win(x, y, z, rz):
    m4 = Matrix.Translation((x, y, z)) @ Matrix.Rotation(rz, 4, "Z"); P = lambda a, b, c: m4 @ Vector((a, b, c)); r = (0, 0, rz)
    return [box(P(0, .01, 0), (.62, .04, .74), "Window", 0, r), box(P(0, -.03, .4), (.8, .1, .08), "Wood", .01, r, 1), box(P(0, -.06, -.41), (.86, .16, .07), "Paving", .01, r, 1)] + [box(P(a, -.03, 0), (w, .07, .76), "Wood", .008, r, 1) for a, w in ((-.34, .08), (.34, .08), (0, .04))] + [box(P(0, -.03, .05), (.62, .06, .035), "Wood", .005, r, 1)] + [box(P(s * .56, -.03, 0), (.34, .05, .78), "Shutter", .01, r, 1) for s in (-1, 1)]
bpy.ops.mesh.primitive_cube_add(size=1); g = bpy.context.object; bpy.ops.object.delete()
wall = bpy.data.meshes.new("g"); wall.from_pydata([(-1.55, -1.4, 0), (-1.55, 1.4, 0), (-1.55, 1.4, 2.2), (-1.55, 0, 3.3), (-1.55, -1.4, 2.2), (1.55, -1.4, 0), (1.55, 1.4, 0), (1.55, 1.4, 2.2), (1.55, 0, 3.3), (1.55, -1.4, 2.2)], [], [(4, 3, 2, 1, 0), (5, 6, 7, 8, 9), (0, 5, 9, 4), (1, 2, 7, 6)])
w = bpy.data.objects.new("w", wall); bpy.context.collection.objects.link(w); put(w, "Plaster"); smooth(w, 20)
beams = [box((x, y, 1.1), (.15, .15, 2.3), "Wood", .015, seg=1) for x in (-1.55, 1.55) for y in (-1.4, 1.4)] + [box((0, y, 2.18), (3.25, .13, .15), "Wood", .015, seg=1) for y in (-1.42, 1.42)] + [box((x, 0, 2.18), (.12, 2.9, .14), "Wood", .015, seg=1) for x in (-1.56, 1.56)] + [box((x, 0, 2.75), (.1, .12, 1.0), "Wood", .015, seg=1) for x in (-1.57, 1.57)]
base = [stone((x, y, .1), .3, i, .9, 2) for i, (x, y) in enumerate([(-1.5 + i * .43, s * 1.42) for i in range(8) for s in (-1, 1) if not (s == -1 and 3 <= i <= 4)] + [(s * 1.57, -1.1 + i * .45) for i in range(6) for s in (-1, 1)])]
chim = [box((.9, .45, 3.1), (.5, .5, 1.7), "Rock", .03), box((.9, .45, 3.98), (.6, .6, .12), "Paving", .02)]
join("Real_House", [w] + gable(-1.85, 1.85, 1.75, 2.0, 3.42, "Tiles") + [cyl((0, 0, 3.47), .1, 3.74, "Tiles", n=10, rot=(0, math.pi / 2, 0))] + beams + base + chim + [box((0, -1.42, .95), (.85, .08, 1.8), "Planks", .01, seg=1), box((0, -1.42, 1.9), (1.1, .16, .14), "Wood", .02), box((0, -1.75, .03), (1.2, .6, .16), "Paving", .03), ball((.3, -1.49, .95), .04, "Metal", 10)]
    + win(-1.0, -1.43, 1.25, 0) + win(1.0, -1.43, 1.25, 0) + win(1.58, 0, 1.25, math.pi / 2) + win(-1.58, 0, 1.25, -math.pi / 2))
m = Mesh(); rnd.seed(6)
for i in range(3):
    x, y = rnd.uniform(-.08, .08), rnd.uniform(-.08, .08); h = rnd.uniform(.24, .36); top = Vector((x * 1.5, y * 1.5, h)); m.tube([Vector((x, y, -.03)), Vector((x * 1.1, y * 1.1, h * .5)), top], [.006, .005, .004], 0, 4); c = len(m.v)
    m.tube([top - Vector((0, 0, .008)), top + Vector((0, 0, .012))], [.02, .014], 1, 7)
    for k in range(11): a = k * math.tau / 11; d = Vector((math.cos(a), math.sin(a), .25)).normalized(); m.card(top + d * .012, d, Vector((-math.sin(a), math.cos(a), 0)), .024, .058, Vector((d.x * .3, d.y * .3, 1)), 2, .1)
m.done("Real_Flower", ["Stem", "Yellow", "Petal"])

# The hiker: a hooded jacket, scarf, beanie, goggles, trousers, boots and a rucksack. Shapes are blended with a remesh and given folds.
def blend(mat, items, voxel=.011, folds=.012, scale=9, stretch=.45, rounds=6, limit=5200):
    obs = []
    for p, r, *rot in items: obs.append(ball(p, r, mat, 20, rot[0] if rot else (0, 0, 0)))
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = bpy.context.object; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); mod(o, "REMESH", mode="VOXEL", voxel_size=voxel); mod(o, "SMOOTH", factor=.6, iterations=rounds)
    if folds:
        nr = [v.normal.copy() for v in o.data.vertices]
        for v, n in zip(o.data.vertices, nr):
            q = Vector((v.co.x * stretch, v.co.y * stretch, v.co.z)) * scale; f = 1 - abs(noise.noise(q + Vector((3, 1, 7))) * 2); v.co += n * folds * (f - .5 + .5 * noise.noise(q * 2.3))
    if len(o.data.polygons) > limit: mod(o, "DECIMATE", ratio=limit / len(o.data.polygons))
    return smooth(o, 180)
def limb(keys, n=7):
    """Many overlapping balls between the key shapes, so a limb has a smooth outline."""
    out = []
    for (p, r), (q, s) in zip(keys, keys[1:]):
        for i in range(n): t = i / n; e = t * t * (3 - 2 * t); out.append((Vector(p).lerp(Vector(q), t), tuple(a + (b - a) * e for a, b in zip(r, s))))
    return out + [keys[-1]]
J, P, S = "Jacket", "Trousers", "Leather"
pack = [blend("Pack", [((0, .2, .32), (.15, .095, .23)), ((0, .21, .15), (.155, .1, .12))], folds=.008), box((0, .295, .22), (.2, .07, .2), "Pack", .035, seg=4), box((0, .19, .53), (.27, .17, .09), "Pack", .042, seg=4), cyl((0, .2, .015), .06, .36, "Roll", n=18, rot=(0, math.pi / 2, 0), bevel=.012)]
straps = [box((x, -.128, .33), (.045, .016, .3), S, .006, (.12, 0, 0), 1) for x in (-.105, .105)] + [box((x, .285, .3), (.022, .11, .34), S, .006, seg=1) for x in (-.06, .06)] + [cyl((x, .2, .015), .064, .025, S, n=18, rot=(0, math.pi / 2, 0)) for x in (-.1, .1)]
join("Man_Body", [blend(J, [((0, 0, .06), (.165, .115, .12)), ((0, 0, .2), (.16, .115, .17)), ((0, -.01, .38), (.185, .125, .15)), ((.13, 0, .47), (.09, .08, .07)), ((-.13, 0, .47), (.09, .08, .07)), ((0, .01, .53), (.085, .08, .07)), ((0, .075, .55), (.12, .075, .06))]),
    ring((0, 0, .03), .148, .018, S)] + pack + straps + [blend("Scarf", [((0, -.01, .575), (.1, .1, .045)), ((0, -.02, .62), (.092, .098, .04)), ((.05, -.105, .5), (.035, .02, .09))], folds=.014, scale=16)])
join("Man_Head", [blend("Skin", [((0, -.005, .13), (.078, .092, .11)), ((0, -.04, .07), (.052, .055, .05)), ((0, 0, .02), (.055, .055, .07)), ((0, -.1, .115), (.014, .02, .024)), ((.078, .005, .12), (.012, .02, .03)), ((-.078, .005, .12), (.012, .02, .03))], .008, 0, rounds=4),
    blend("Wool", [((0, .008, .19), (.094, .108, .075)), ((0, .012, .225), (.08, .09, .06)), ((0, .005, .165), (.098, .112, .025))], .008, .006, 30, 1, 3), ring((0, .006, .163), .096, .016, "Wool"), ball((0, .012, .298), .028, "Wool", 14)]
    + [box((0, -.082, .13), (.15, .05, .062), S, .024, seg=4), box((0, -.092, .13), (.132, .046, .046), "Visor", .02, seg=4), ring((0, .002, .13), .092, .009, S)]
    + [blend("Scarf", [((0, -.045, .045), (.072, .07, .045))], .009, .008, 20, rounds=3)])
join("Man_Arm", [blend(J, [((0, 0, -.02), (.068, .068, .075)), ((0, 0, -.13), (.055, .058, .13)), ((0, 0, -.26), (.05, .052, .06))], folds=.007, scale=9, stretch=1.1)])
join("Man_Fore", [blend(J, [((0, 0, 0), (.05, .052, .055)), ((0, -.01, -.11), (.045, .047, .13)), ((0, -.015, -.21), (.042, .042, .03))], folds=.006, scale=10, stretch=1.1), blend(S, [((0, -.015, -.225), (.034, .038, .04)), ((0, -.02, -.275), (.027, .042, .045)), ((0, -.028, -.325), (.023, .036, .04)), ((-.02, -.052, -.27), (.013, .014, .035))], .007, .003, 30, rounds=2)])
join("Man_Thigh", [blend(P, [((0, 0, 0), (.09, .1, .1)), ((0, 0, -.18), (.08, .088, .22)), ((0, 0, -.32), (.068, .074, .2)), ((0, 0, -.45), (.062, .067, .08))], folds=.008, scale=8, stretch=1.1)])
join("Man_Shin", [blend(P, [((0, 0, 0), (.062, .067, .08)), ((0, .008, -.12), (.062, .068, .18)), ((0, .005, -.25), (.06, .066, .09))], folds=.009, scale=9, stretch=1.1), blend(S, [((0, .005, -.33), (.052, .06, .09)), ((0, -.03, -.415), (.05, .1, .042)), ((0, -.1, -.425), (.048, .06, .036))], .008, .004, 24, rounds=3), box((0, -.035, -.462), (.108, .29, .032), "Sole", .012, seg=2), ring((0, .004, -.27), .058, .011, S)])

# ---------- hands for the first person view: the wrist is the origin, fingers point forward (-Y), a right hand (thumb at +X) ----------
def chain(pts, r0, r1, step=.45):
    """Balls along a bent line, for fingers."""
    out = []; L = sum((pts[i + 1] - pts[i]).length for i in range(len(pts) - 1)); done = 0
    for a, b in zip(pts, pts[1:]):
        l = (b - a).length; n = max(2, int(l / (r0 * step)))
        for i in range(n): t = i / n; r = r0 + (r1 - r0) * (done + l * t) / L; out.append((a.lerp(b, t), (r, r, r)))
        done += l
    return out + [(pts[-1], (r1,) * 3)]
def fingers(r, curl, spread, length=1.0):
    items = []
    for i, (l, x) in enumerate(((.069, .031), (.077, .0105), (.071, -.0105), (.056, -.031))):
        p = Vector((x, -.088 + abs(x) * .22, .004)); a = curl * (1 + .12 * i); pts = [p]; ang = .1
        for k in (.45, .32, .27): ang += a; p = p + Vector((x * spread * k, -math.cos(ang), -math.sin(ang))) * l * k * length; pts.append(p)
        items.append(chain(pts, r * (1 if i < 3 else .88), r * .8))
    thumb = chain([Vector((.026, -.028, -.004)), Vector((.05, -.056, -.012)), Vector((.059, -.088, -.02)), Vector((.055, -.112, -.028))], r * 1.35, r * .95)
    return items, thumb
F, T = fingers(.0092, .3, 1.2)
hide = [blend("Leather", [((0, -.05, 0), (.041, .052, .0165)), ((0, -.018, 0), (.033, .034, .02)), ((.018, -.03, -.008), (.022, .034, .016))] + sum(F, []) + T, .0028, .0011, 70, 1, 2, limit=15000)]
pads = [ball((x, -.082 + abs(x) * .22, .0135), (.0092, .0115, .006), "Leather", 14) for x in (.031, .0105, -.0105, -.031)]
seams = [ball(q[0] + Vector((0, 0, q[1][2] * .93)), .0011, "Scarf", 6) for f in F for q in f[2::1]] + [ball((x, -.066 + .0022 * i, .0178 - .00006 * i * i), .0011, "Scarf", 6) for x in (.02, 0, -.02) for i in range(0, 22, 2)]
sleeve = blend(J, chain([Vector((0, .03, 0)), Vector((0, .2, -.004)), Vector((0, .38, -.012))], .040, .056, .5), .0045, .0085, 22, .8, 4, limit=9000)
join("Real_Hand", hide + pads + seams + [blend("Leather", [((0, .012, 0), (.037, .036, .0275)), ((0, .034, 0), (.04, .016, .031))], .003, .0016, 60, 1, 2), box((0, .006, .024), (.03, .02, .008), "Metal", .002), box((0, .006, .0215), (.078, .014, .009), "Leather", .003), sleeve, ring((0, .043, 0), .0405, .0045, J, (math.pi / 2, 0, 0))])
F, T = fingers(.0115, .26, 1.5, .92)
join("Toy_Hand", [blend("Skin", [((0, -.05, 0), (.043, .052, .02)), ((0, -.015, 0), (.032, .034, .023)), ((.02, -.032, -.006), (.024, .034, .019))] + sum(F, []) + T, .0032, 0, rounds=5, limit=9000),
    blend("Coat", chain([Vector((0, .055, 0)), Vector((0, .2, -.004)), Vector((0, .38, -.012))], .046, .062, .5), .005, .004, 13, .8, 5), blend("Lining", [((0, .03, 0), (.046, .02, .036)), ((0, .044, 0), (.048, .018, .038))], .004, .002, 40, 1, 3), ring((0, .072, 0), .048, .0035, "Glow", (math.pi / 2, 0, 0))])

# ---------- the fun style: soft, finely detailed shapes ----------
class Soft(Mesh):
    def leaf(s, p, d, side, w, l, nrm, mat, droop=.3):
        """A small rounded, bent leaf made of real geometry."""
        b = len(s.v); up = side.cross(d).normalized()
        for t, k in ((0, .16), (.3, .95), (.68, .86), (1, .12)):
            c = p + d * l * t - up * l * droop * t * t; n = (nrm + d * (t - .5) * droop).normalized()
            for x in (-.5, .5): s.v.append(c + side * w * k * x + up * abs(x) * w * .12); s.n.append(n + side * x * .35); s.uv.append((x + .5, t))
        for i in (0, 2, 4): s.f.append((b + i, b + i + 1, b + i + 3, b + i + 2)); s.m.append(mat)
    def blob(s, c, r, mat, seg=14):
        b = len(s.v); rings = seg // 2
        for i in range(rings + 1):
            for j in range(seg): a, e = j * math.tau / seg, math.pi * i / rings; n = Vector((math.sin(e) * math.cos(a), math.sin(e) * math.sin(a), math.cos(e))); s.v.append(c + Vector((n.x * r[0], n.y * r[1], n.z * r[2]))); s.n.append(n); s.uv.append((0, 0))
        for i in range(rings):
            for j in range(seg): q = (j + 1) % seg; s.f.append((b + i * seg + j, b + (i + 1) * seg + j, b + (i + 1) * seg + q, b + i * seg + q)); s.m.append(mat)
    def crown(s, c, r, n, size, mats, low=.35):
        """A round bunch of leaves: a dark heart and overlapping leaves that point outward and down."""
        s.blob(c, [v * .84 for v in r], mats[0], 12)
        for i in range(n):
            z = 1 - (1 + low) * (i + .5) / n; a = i * 2.39996 + rnd.random() * .5; q = math.sqrt(max(0, 1 - z * z)); o = Vector((q * math.cos(a), q * math.sin(a), z)); nr = Vector((o.x / r[0], o.y / r[1], o.z / r[2])).normalized()
            p = c + Vector((o.x * r[0], o.y * r[1], o.z * r[2])) * rnd.uniform(.82, .97); down = Vector((0, 0, -1)); d = (down - nr * down.dot(nr)); d = (d.normalized() if d.length > .05 else rv()) + nr * rnd.uniform(.35, .8) + rv() * .28; d.normalize()
            sd = d.cross(nr).normalized(); z_ = size * rnd.uniform(.8, 1.25); s.leaf(p, d, sd, z_ * .62, z_, (nr * 1.6 + Vector((0, 0, .25))).normalized(), mats[1 if rnd.random() < .68 else 2])
def curved(m, h, lean, r, sides, mat=0):
    pts = [Vector((lean * math.sin(i / 8 * 2.4), lean * .5 * math.sin(i / 8 * 3.3), -.2 + (h + .2) * i / 8)) for i in range(9)]; m.tube(pts, [r * (1.55 if i == 0 else 1.15 if i == 1 else 1 - .055 * i) for i in range(9)], mat, sides); return pts[-1]
def toytree(name, h, lobes, seed, names, lean):
    for low in (False, True):
        rnd.seed(seed); m = Soft(); top = curved(m, h, lean, .15, 6 if low else 14)
        for x, y, z, r in lobes:
            c = top + Vector((x, y, z)); m.crown(c, (r, r, r * .84), int((60 if low else 330) * r * r) + 10, .42 if low else .19, (1, 2, 3))
            if not low and (x or y): m.tube([top * .72, top * .72 + (c - top * .72) * .5 + Vector((0, 0, -.06)), c], [.07, .05, .03], 0, 8)
        m.done(name + ("_Low" if low else ""), ["Wood"] + names)
G = ["LeafDark", "Leaf", "LeafB"]; Q = ["PinkDark", "Pink", "PinkB"]
toytree("Toy_Tree1", 1.75, [(0, 0, .45, .95), (.72, .15, .05, .62), (-.66, -.2, .12, .68), (.1, .66, .1, .56), (-.05, -.62, 0, .55), (.1, 0, 1.15, .58)], 3, G, .16)
toytree("Toy_Tree3", 1.5, [(0, 0, .4, .8), (.78, -.1, .22, .6), (-.74, .2, .3, .62), (.1, -.62, .1, .5), (0, .6, .15, .52), (.32, .1, .95, .5), (-.3, -.05, .9, .46)], 5, Q, .24)
for low in (False, True):
    rnd.seed(8); m = Soft(); top = curved(m, 1.0, .05, .14, 6 if low else 14); tiers = 7
    for j in range(tiers):
        k = j / tiers; z = .75 + 2.55 * k; R = 1.12 * (1 - k) ** .8 + .2; n = int((10 if low else 34) * R) + 5
        m.tube([Vector((0, 0, z - .1)), Vector((0, 0, z + .5))], [R * .74, .05], 1, 8 if low else 12)
        for lay in range(1 if low else 3):
            for i in range(n):
                a = (i + .5 * lay) * math.tau / n + j; o = Vector((math.cos(a), math.sin(a), 0)); rr = R * (.42 + .24 * lay); d = (o + Vector((0, 0, -.5 + rnd.uniform(-.1, .1)))).normalized()
                m.leaf(o * rr + Vector((0, 0, z + .36 - .26 * lay)), d, Vector((-o.y, o.x, 0)), (.4 if low else .15), R * (.6 if low else .42), (o + Vector((0, 0, .7))).normalized(), 2 if (i + j) % 3 else 3, .22)
    m.done("Toy_Tree2" + ("_Low" if low else ""), ["Wood", "PineDark", "Pine", "PineB"])
def blossom(m, p, r, mat, eye, n=6, nrm=Vector((0, 0, 1))):
    x = nrm.cross(Vector((.3, 1, .2))).normalized(); y = nrm.cross(x)
    for k in range(n): a = k * math.tau / n; o = x * math.cos(a) + y * math.sin(a); m.leaf(p, (o + nrm * .45).normalized(), nrm.cross(o).normalized(), r * .85, r, (nrm + o * .4).normalized(), mat, .35)
    m.blob(p + nrm * r * .16, (r * .27,) * 3, eye, 8)
rnd.seed(2); m = Soft()
for x, y, z, r in ((0, 0, .26, .46), (.42, .1, .16, .32), (-.38, -.1, .18, .34)): m.crown(Vector((x, y, z)), (r, r, r * .9), int(430 * r * r) + 40, .15, (0, 1, 2), .2)
for i in range(11): o = rv(); o.z = abs(o.z) * .8 + .2; o.normalize(); m_c = Vector((0, 0, .26)) + Vector((o.x * .5, o.y * .5, o.z * .45)); blossom(m, m_c, .06, 3, 4, 5, o)
m.done("Toy_Bush", G + ["White", "Yellow"])
# One metre of a low flower border.
rnd.seed(21); m = Soft()
for i in range(5): x = -.42 + .21 * i; m.crown(Vector((x, rnd.uniform(-.07, .07), .04)), (.17, .19, rnd.uniform(.17, .25)), 42, .1, (0, 1, 2), 0)
for i in range(9): x = rnd.uniform(-.46, .46); y = rnd.uniform(-.13, .13); z = rnd.uniform(.25, .33); m.tube([Vector((x, y, .1)), Vector((x, y, z))], [.006, .005], 1, 4); blossom(m, Vector((x, y, z)), .043, 3 + i % 3, 6, 6, (Vector((0, 0, 1)) + rv() * .35).normalized())
m.done("Toy_Border", G + ["White", "Pink", "Lilac", "Yellow"])
rnd.seed(6); m = Soft()
for i in range(3): x, y, h = rnd.uniform(-.09, .09), rnd.uniform(-.09, .09), rnd.uniform(.2, .32); t = Vector((x * 1.4, y * 1.4, h)); m.tube([Vector((x, y, -.03)), Vector((x, y, h * .5)), t], [.007, .006, .005], 0, 5); m.leaf(Vector((x, y, h * .25)), Vector((.7, .3, .5)).normalized(), Vector((-.3, .7, 0)).normalized(), .035, .1, Vector((0, 0, 1)), 0); blossom(m, t, .062, 1 + i % 2, 3, 7)
m.done("Toy_Flower", ["Leaf", "Pink", "White", "Yellow"])
def pebble(p, r, seed, sq): o = stone(p, r, seed, sq, 4); mod(o, "SMOOTH", factor=.6, iterations=9); return smooth(o, 180)
join("Toy_Rock", [pebble((0, 0, .15), .85, 4, .72), pebble((.85, .28, .02), .46, 6, .7), pebble((-.55, -.62, .0), .3, 9, .7)])
rnd.seed(3); puffs = [((0, 0, 0), (1.9, 1.3, .95)), ((1.7, .2, -.2), (1.3, 1, .7)), ((-1.75, -.1, -.2), (1.4, 1, .72))]
for i in range(26): a = rnd.random() * math.tau; q = rnd.uniform(.3, 1); r = rnd.uniform(.42, .78); puffs.append(((2.5 * q * math.cos(a), 1.05 * q * math.sin(a), rnd.uniform(-.1, .95) * (1.1 - q * .7)), (r, r, r * .92)))
join("Toy_Cloud", [blend("Cloud", puffs, .09, 0, rounds=5, limit=6500)])

# A cottage: soft walls, a curved roof of single shingles, a round door, framed windows and flower boxes.
def copies(o, places):
    out = []
    for p, r, s in places: c = o.copy(); c.data = o.data.copy(); c.location = p; c.rotation_euler = r; c.scale = s; bpy.context.collection.objects.link(c); out.append(c)
    bpy.data.objects.remove(o); return out
def roofline(t): return 1.95 * t, 3.55 - 2.05 * t + .52 * t * t      # (distance from the ridge, height)
wl = bpy.data.meshes.new("t"); wl.from_pydata([(x, y, z) for x in (-1.5, 1.5) for y, z in ((-1.35, -.2), (1.35, -.2), (1.35, 1.95), (0, 3.15), (-1.35, 1.95))], [], [(4, 3, 2, 1, 0), (5, 6, 7, 8, 9), (0, 5, 9, 4), (1, 2, 7, 6), (2, 3, 8, 7), (3, 4, 9, 8), (0, 1, 6, 5)])
w = bpy.data.objects.new("t", wl); bpy.context.collection.objects.link(w); put(w, "Wall"); mod(w, "BEVEL", width=.13, segments=4); smooth(w, 50); parts = [w]; rs.seed(4); places = {"Roof": [], "RoofB": []}
for j in range(11):
    t = (j + .5) / 11; y, z = roofline(t); y2, z2 = roofline(t + .02); a = math.atan2(z - z2, y2 - y)
    for i in range(14 + j % 2):
        x = (i - 6.5 - .5 * (j % 2)) * .27
        for s in (-1, 1): places["Roof" if rs.random() < .72 else "RoofB"].append(((x, s * y, z + .05), (-s * (a - .13) + rs.uniform(-.02, .02), 0, rs.uniform(-.03, .03)), (1, 1, 1)))
for n, pl in places.items(): parts += copies(box((0, 0, 0), (.262, .3, .05), n, .018, seg=1), pl)
parts += [cyl((0, 0, 3.6), .09, 3.95, "Roof", n=16, rot=(0, math.pi / 2, 0), bevel=.03)] + [ball((s * 2.0, 0, 3.6), .12, "Trim", 16) for s in (-1, 1)]
parts += [cyl((0, -1.37, 1.35), .5, .14, "Frame", n=32, rot=(math.pi / 2, 0, 0), bevel=.03), box((0, -1.37, .65), (1.0, .14, 1.4), "Frame", .03), cyl((0, -1.41, 1.35), .4, .14, "Door", n=32, rot=(math.pi / 2, 0, 0), bevel=.02), box((0, -1.41, .65), (.8, .14, 1.4), "Door", .02), ball((.27, -1.52, .85), .04, "Metal", 14), cyl((0, -1.47, 1.35), .15, .06, "Window", n=24, rot=(math.pi / 2, 0, 0)), ring((0, -1.49, 1.35), .15, .022, "Frame", (math.pi / 2, 0, 0)), box((0, -1.75, -.02), (1.25, .75, .16), "Stone", .05, seg=4)]
parts += [box((x, -1.475, .62), (.012, .02, 1.3), "Frame", 0) for x in (-.2, 0, .2)]
fb = Soft(); rnd.seed(5)
def pane(x, y, z, rz):
    m4 = Matrix.Translation((x, y, z)) @ Matrix.Rotation(rz, 4, "Z"); P = lambda a, b, c: m4 @ Vector((a, b, c)); r = (0, 0, rz)
    for i in range(6): c = P(-.3 + .12 * i, -.17, -.33); fb.crown(c, (.09, .09, .09), 14, .075, (0, 1, 2), 0); blossom(fb, c + Vector((0, 0, .1)) + rv() * .03, .045, 3 + i % 2, 5, 6)
    return [box(P(0, 0, 0), (.6, .07, .72), "Window", .03, r), box(P(0, -.17, -.46), (.84, .2, .17), "Wood", .035, r)] + [box(P(a, -.03, 0), (b_, .1, .84), "Frame", .02, r) for a, b_ in ((-.33, .085), (.33, .085), (0, .04))] + [box(P(0, -.03, a), (.74, .1, h_), "Frame", .02, r) for a, h_ in ((.38, .085), (-.38, .085), (.04, .04))]
parts += pane(-1.0, -1.37, 1.25, 0) + pane(1.0, -1.37, 1.25, 0) + pane(1.52, 0, 1.25, math.pi / 2) + pane(-1.52, 0, 1.25, -math.pi / 2)
parts += [pebble((x, s * 1.4, -.02), .24, i * 3 + s, .75) for i, x in enumerate([-1.35, -1.05, -.72, .75, 1.05, 1.36]) for s in (-1, 1)]
for o in parts[-12:]: o.data.materials.clear(); put(o, "Stone")
parts += [box((.85, .55, 3.25), (.46, .46, 1.5), "Stone", .07, seg=4), box((.85, .55, 4.0), (.58, .58, .14), "Trim", .05, seg=4)]
join("Toy_House", parts); fb.done("Toy_HouseFlowers", G + ["White", "Pink", "Yellow"])

# The young explorer: a hooded coat, a scarf, boots, flying goggles in the hair and a glowing clock on the back. Front = -Y.
C, H = "Coat", "Hair"; back = (math.pi / 2, 0, 0)
join("Kid_Body", [blend(C, limb([((0, 0, .0), (.162, .13, .06)), ((0, 0, .13), (.146, .118, .08)), ((0, 0, .27), (.13, .104, .08)), ((0, 0, .36), (.115, .088, .06))]) + limb([((0, 0, .4), (.06, .06, .045)), ((.128, 0, .355), (.054, .056, .052))]) + limb([((0, 0, .4), (.06, .06, .045)), ((-.128, 0, .355), (.054, .056, .052))]), .008, .006, 9, .6, 5),
    blend("Lining", [((0, 0, -.052), (.163, .134, .026))], .008, 0), blend(C, [((0, .085, .405), (.135, .085, .062)), ((.085, .03, .41), (.05, .07, .045)), ((-.085, .03, .41), (.05, .07, .045))], .008, .004, 12), blend("Lining", [((0, .07, .437), (.105, .062, .035))], .007, 0),
    blend("Scarf", [((.082 * math.cos(a * .5236), .078 * math.sin(a * .5236), .425 + .008 * math.sin(a)), (.042, .042, .036)) for a in range(12)] + [((.055, -.112, .36), (.032, .018, .07)), ((.066, -.128, .28), (.034, .015, .06))], .006, .004, 20), box((0, -.121, .19), (.016, .02, .34), "Metal", .006, (-.05, 0, 0))]
    + [box((s * .078, -.112, .1), (.085, .03, .075), C, .013, (0, 0, s * .28), 4) for s in (-1, 1)] + [box((s * .078, -.121, .135), (.088, .03, .024), "Lining", .008, (0, 0, s * .28), 3) for s in (-1, 1)]
    + [cyl((0, .135, .2), .112, .05, "Metal", n=40, rot=back, bevel=.012), cyl((0, .158, .2), .092, .02, "Visor", n=40, rot=back), ring((0, .165, .2), .08, .006, "Glow", back), box((0, .172, .228), (.009, .008, .056), "Glow", .003), box((.018, .172, .2), (.04, .008, .009), "Glow", .003), ball((0, .172, .2), .011, "Metal", 12)]
    + [ball((.066 * math.cos(i * math.pi / 6), .169, .2 + .066 * math.sin(i * math.pi / 6)), .0045, "White", 8) for i in range(12)])
face = blend("Skin", [((0, .0, .225), (.168, .165, .172)), ((.062, -.055, .155), (.085, .085, .075)), ((-.062, -.055, .155), (.085, .085, .075)), ((0, -.075, .1), (.05, .055, .035)), ((0, .01, .03), (.05, .05, .07)), ((0, -.172, .182), (.021, .022, .018)), ((.166, .01, .19), (.022, .032, .04)), ((-.166, .01, .19), (.022, .032, .04))], .007, 0, rounds=7)
eyes = sum([[ball((s * .066, -.132, .232), (.043, .032, .052), "Eye", 28), ball((s * .062, -.155, .23), (.027, .0125, .034), "Iris", 24), ball((s * .061, -.1625, .23), (.0145, .007, .02), "Visor", 18), ball((s * .061 + .01, -.169, .243), (.0065, .003, .008), "Eye", 10)] for s in (-1, 1)], [])
brow = [blend(H, [((s * (.036 + .02 * i), -.157 + .004 * i * i, .3 + .007 * math.sin(i * 1.1)), (.013, .008, .0075)) for i in range(4)], .004, 0, rounds=2) for s in (-1, 1)]
smile = [blend("Mouth", [((.0024 * i, -.143 + .000048 * i * i, .115 + .00007 * i * i), (.005, .006, .0042 - .00001 * i * i)) for i in range(-13, 14)], .0017, 0, rounds=3)]
hair = [((0, .03, .285), (.176, .165, .135)), ((0, .075, .2), (.16, .115, .13)), ((.15, .0, .245), (.035, .05, .07)), ((-.15, .0, .245), (.035, .05, .07))]; rs.seed(12)
for i in range(15): x = -.13 + .26 * (i % 5) / 4; y = (-.095, -.02, .07)[i // 5]; hair.append(((x, y, .375 - 1.6 * x * x - (0, 0, .01)[i // 5]), (.036, .08, .04), (rs.uniform(-.5, -.2) - .3 * (i < 5), rs.uniform(-.2, .2), .5 + x * 4 + rs.uniform(-.2, .2))))
hair += [((.02, -.05, .42), (.026, .035, .06), (-.6, .25, 0)), ((-.03, -.03, .42), (.024, .03, .055), (-.5, -.35, 0))]
gog = [ring((0, .01, .33), .168, .009, "Leather", (-.22, 0, 0))] + sum([[cyl((s * .058, -.147, .357), .047, .04, "Metal", n=32, rot=(math.pi / 2 - .5, 0, s * .22), bevel=.01), ball((s * .06, -.163, .366), (.037, .012, .037), "Window", 24, (-.5, 0, s * .22))] for s in (-1, 1)], [])
join("Kid_Head", [face, blend(H, hair, .007, .008, 26, .35, 2)] + eyes + brow + smile + gog)
join("Kid_Arm", [blend(C, limb([((0, 0, 0), (.054, .056, .054)), ((0, 0, -.08), (.049, .051, .045)), ((0, 0, -.165), (.046, .048, .04))]), .006, .004, 11, 1, 5)])
join("Kid_Fore", [blend(C, limb([((0, 0, 0), (.046, .048, .044)), ((0, 0, -.06), (.0455, .0475, .04)), ((0, 0, -.105), (.049, .051, .025))]), .006, .004, 11, 1, 5), blend("Lining", [((0, 0, -.128), (.05, .052, .018))], .006, 0),
    blend("Skin", [((0, 0, -.17), (.026, .038, .036))] + sum([chain([Vector((0, -.024 + .016 * i, -.19)), Vector((-.004, -.025 + .0165 * i, -.215)), Vector((-.012, -.025 + .0165 * i, -.236))], .0098, .008) for i in range(4)], []) + chain([Vector((0, -.03, -.16)), Vector((-.008, -.052, -.185)), Vector((-.012, -.054, -.202))], .012, .0095), .0036, 0, rounds=3)])
join("Kid_Thigh", [blend("Shorts", limb([((0, 0, .01), (.079, .09, .07)), ((0, 0, -.1), (.07, .077, .06)), ((0, 0, -.215), (.063, .067, .055))]), .007, .005, 9, 1, 5)])
join("Kid_Shin", [blend("Shorts", limb([((0, 0, 0), (.063, .067, .055)), ((0, 0, -.07), (.061, .065, .05))]), .007, .005, 9, 1, 5), blend("Leather", limb([((0, 0, -.115), (.064, .068, .035)), ((0, 0, -.19), (.062, .066, .05)), ((0, -.02, -.25), (.066, .084, .056))]) + [ ((0, -.09, -.262), (.068, .078, .048)), ((0, 0, -.27), (.066, .072, .045))], .007, 0, rounds=6), blend("Lining", [((0, 0, -.092), (.071, .075, .024))], .006, 0), box((0, -.045, -.305), (.142, .262, .036), "Sole", .017, seg=4)] + [box((0, -.085 - .02 * i, -.214 - .008 * i), (.066, .012, .012), "White", .005, (.6, 0, 0)) for i in range(3)])

# ---------- small things on the ground and simple far versions, realistic ----------
rnd.seed(31); m = Mesh()
for i in range(9): a = i * 2.4; d = Vector((math.cos(a), math.sin(a), .85 + .25 * rnd.random())).normalized(); s = Vector((-math.sin(a), math.cos(a), 0)); m.card(Vector((0, 0, -.02)), d, s, .3, rnd.uniform(.5, .72), (Vector((0, 0, 1)) + d * .4).normalized(), 0, -.34)
m.done("Real_Fern", ["Fern"])
rnd.seed(8); join("Real_Border", [stone((-.42 + .28 * i + rnd.uniform(-.04, .04), rnd.uniform(-.09, .09), .1), rnd.uniform(.2, .25), 40 + i, .62, 3) for i in range(4)] + [stone((-.3 + .33 * i + rnd.uniform(-.05, .05), rnd.uniform(-.05, .05), .34), rnd.uniform(.17, .21), 50 + i, .55, 3) for i in range(3)])
rnd.seed(31)
join("Real_Pebbles", [stone((rnd.uniform(-.35, .35), rnd.uniform(-.35, .35), .005), rnd.uniform(.02, .075), i, .62, 2) for i in range(9)])
rnd.seed(17); m = Mesh()
for i in range(3): p = Vector((rnd.uniform(-.2, .2), rnd.uniform(-.2, .2), .015)); d = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), .04)).normalized(); m.tube([p, p + d * .16 + rv() * .015, p + d * .34 + rv() * .02], [.011, .008, .003], 0, 6); m.tube([p + d * .16, p + d * .2 + rv() * .09], [.006, .002], 0, 4)
m.done("Real_Twigs", ["Bark"])
rnd.seed(40); m = Mesh()
for i in range(330):
    f = rnd.random(); z = rnd.random() ** 1.3 * 2.4
    if f < .55: x = 1.62 - abs(rnd.gauss(0, .5)) * (1.15 - z * .3); p, n, up = Vector((x, -1.47, z)), Vector((0, -1, 0)), Vector((rnd.gauss(0, .5), 0, 1))
    else: y = -1.45 + abs(rnd.gauss(0, .7)) * (1.15 - z * .3); p, n, up = Vector((1.62, y, z)), Vector((1, 0, 0)), Vector((0, rnd.gauss(0, .5), 1))
    if f < .55 and abs(p.x - 1) < .55 and .75 < z < 1.75: continue
    if f >= .55 and abs(p.y) < .5 and .75 < z < 1.75: continue
    d = (up.normalized() * rnd.choice((1, -1)) + n * .28).normalized(); m.card(p + n * rnd.uniform(0, .06), d, d.cross(n).normalized(), .3, .34, (n + rv() * .35).normalized(), 0, .15)
m.done("Real_Ivy", ["Ivy"])

for o in models:
    sel(o); bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, o.name + ".fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, bake_anim=False, mesh_smooth_type="OFF")
    print("MODEL", o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(v, 2) for v in o.dimensions])
