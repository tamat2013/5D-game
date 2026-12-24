"""Plants, animals, people, homes and bosses for the worlds of the regular mode, in both graphics styles.
Run: blender -b --factory-startup -P art/make_worlds.py -- <out dir> <Toy|Real> [preview.png]
Reuses the helpers of make_looks.py. Forward is -Y (Unity +Z). Limbs are child objects named Leg*, Arm*, Wing* whose origin is the joint."""
import ast, os, sys
args = sys.argv[sys.argv.index("--") + 1:]; STYLE = args[1]; REAL = STYLE == "Real"
src = ast.parse(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "make_looks.py"), encoding="utf-8").read())
def helper(n):
    if isinstance(n, (ast.Import, ast.ImportFrom, ast.FunctionDef, ast.ClassDef)): return True
    if isinstance(n, ast.Assign): return ast.unparse(n.targets[0]) in ("OUT", "(mats, models)", "mats, models", "rnd", "rs")
    return isinstance(n, ast.Expr) and "read_factory_settings" in ast.unparse(n)
exec(compile(ast.Module([n for n in src.body if helper(n)], []), "helpers", "exec"))
rnd = random.Random(1); shown = []
V = Vector
def pick(toy, real): return real if REAL else toy
def flesh(mat, items, voxel=.03, folds=None, scale=6, rounds=5, limit=None): return blend(mat, items, voxel, pick(0, .012) if folds is None else folds, scale, .8, rounds, limit or pick(1500, 2600))
def eye(p, r, to=(0, -1, 0)): d = V(to).normalized(); return [ball(p, r, "Eye", 14), ball(V(p) + d * r * .5, r * .64, "Visor", 12), ball(V(p) + d * r * 1.05 + V((r * .22, 0, r * .28)), r * .17, "Eye", 6)]   # white, pupil, spark
def export(name, root, kids=()):
    """Write one model; kids are (name, object, joint)."""
    name = STYLE + "_" + name; root.name = name
    for n, o, at in kids: o.name = n; o.parent = root; o.location = at
    bpy.context.view_layer.update(); bpy.ops.object.select_all(action="DESELECT"); every = [root] + [k[1] for k in kids]
    for o in every: o.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, bake_anim=False, mesh_smooth_type="OFF")
    pts = [o.matrix_world @ V(c) for o in every for c in o.bound_box]; size = [round(max(p[i] for p in pts) - min(p[i] for p in pts), 2) for i in range(3)]
    print("MODEL", name, sum(len(p.vertices) - 2 for o in every for p in o.data.polygons), size, "bottom", round(min(p.z for p in pts), 2))
    for o in every: o.name = "x" + o.name
    shown.append((root, max(size)))
def one(name, parts): export(name, join(name, parts))
def grown(name, m, names): m.done(name, names); export(name, models[-1])

class Plant(Soft):
    def ribbed(s, pts, radii, mat, ribs, deep=.16):
        sides = ribs * 2; base = len(s.v)
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a = d.cross(V((.31, .9, .21))).normalized(); b = d.cross(a)
            for k in range(sides): t = k * math.tau / sides; n = a * math.cos(t) + b * math.sin(t); s.v.append(p + n * radii[i] * (1 if k % 2 == 0 else 1 - deep)); s.n.append((n + d * (.0 if i < len(pts) - 2 else .8)).normalized()); s.uv.append((k / sides, i / len(pts)))
        for i in range(len(pts) - 1):
            for k in range(sides): q = (k + 1) % sides; s.f.append((base + i * sides + k, base + i * sides + q, base + (i + 1) * sides + q, base + (i + 1) * sides + k)); s.m.append(mat)
def line(a, b, bend, n):
    """A bent line from a to b."""
    return [a.lerp(b, i / n) + bend * math.sin(math.pi * i / n) for i in range(n + 1)]

# ---------- plants (about 3.6 high) ----------
def pine():
    rnd.seed(8); m = Plant(); m.tube([V((0, 0, -.2)), V((0, 0, .3)), V((0, 0, 3.2))], [.17, .11, .02], 0, 8); tiers = pick(7, 11)
    for j in range(tiers):
        k = j / tiers; z = .55 + 2.75 * k; R = 1.15 * (1 - k) ** .85 + .14; n = int(pick(11, 9) * R) + 5
        if not REAL: m.tube([V((0, 0, z - .1)), V((0, 0, z + .5))], [R * .74, .04], 1, 10)
        for i in range(n):
            a = (i + .5 * (j % 2)) * math.tau / n + rnd.uniform(-.1, .1); o = V((math.cos(a), math.sin(a), 0)); side = V((-o.y, o.x, 0))
            if REAL:
                d = (o + V((0, 0, rnd.uniform(-.38, -.1)))).normalized(); q = V((0, 0, z + .2)); l = R * rnd.uniform(.85, 1.12); m.card(q, d, (side + V((0, 0, .35))).normalized(), l * .62, l, (o + V((0, 0, .8))).normalized(), 1, .1); m.card(q, d, (side - V((0, 0, .5))).normalized(), l * .5, l * .92, (o + V((0, 0, .5))).normalized(), 1, .1)
            else:
                for lay in (0, 1): d = (o + V((0, 0, -.5 + rnd.uniform(-.1, .1)))).normalized(); m.leaf(o * R * (.42 + .3 * lay) + V((0, 0, z + .36 - .26 * lay)), d, side, .3, R * .5, (o + V((0, 0, .7))).normalized(), 2 if (i + j) % 3 else 3, .22)
    grown("Pine", m, pick(["Wood", "PineDark", "Pine", "PineB"], ["Bark", "Needles"]))
def cactus():
    rnd.seed(4); m = Plant(); arms = [([V((0, 0, -.15)), V((0, 0, .5)), V((.02, 0, 1.3)), V((0, .03, 2.2)), V((0, .02, 2.95)), V((0, .02, 3.25)), V((0, .02, 3.36))], [.3, .34, .36, .35, .3, .19, .02])]
    for s, z, h, y in ((1, 1.25, 1.35, .1), (-1, 1.65, 1.0, -.12)): arms.append(([V((0, 0, z)), V((s * .5, y, z + .03)), V((s * .72, y * 1.3, z + .22)), V((s * .77, y * 1.4, z + h * .6)), V((s * .76, y * 1.4, z + h)), V((s * .76, y * 1.4, z + h + .2)), V((s * .76, y * 1.4, z + h + .27))], [.2, .21, .22, .22, .19, .12, .02]))
    for pts, r in arms:
        m.ribbed(pts, r, 0, 9 if r[1] > .3 else 7)
        for i in range(pick(20, 90)):   # thorns
            k = rnd.randrange(1, len(pts) - 2); t = rnd.random(); p = pts[k].lerp(pts[k + 1], t); rr = r[k] + (r[k + 1] - r[k]) * t; d = (pts[k + 1] - pts[k]).normalized(); o = rv(); o = (o - d * o.dot(d)).normalized(); m.tube([p + o * rr * .9, p + o * (rr + pick(.09, .07))], [pick(.014, .006), .001], 1, 3)
        top = pts[-1]
        for k in range(7): a = k * math.tau / 7; o = V((math.cos(a), math.sin(a), 0)); m.leaf(top - V((0, 0, .03)), (o + V((0, 0, .8))).normalized(), V((-o.y, o.x, 0)), .13, .2, (V((0, 0, 1)) + o * .4).normalized(), 2, .3)
        m.blob(top + V((0, 0, .03)), (.05,) * 3, 3, 8)
    grown("Cactus", m, ["Cactus", "Bone", pick("Pink", "Petal"), "Yellow"])
def palm():
    rnd.seed(12); m = Plant(); pts = line(V((-.25, 0, -.2)), V((.35, .1, 3.0)), V((-.25, .05, 0)), 14)
    for i in range(14): d = pts[i + 1] - pts[i]; r = .19 - .007 * i; m.tube([pts[i], pts[i] + d * .7, pts[i] + d * 1.02], [r * .86, r * 1.14, r * .84], 0, 10)
    top = pts[-1]; m.blob(top, (.2, .2, .17), 0, 10)
    for i in range(4): a = i * 1.7; m.blob(top + V((math.cos(a) * .2, math.sin(a) * .2, -.14)), (.12, .12, .13), 1, 8)
    for i in range(12):
        a = i * math.tau / 12 + rnd.uniform(-.12, .12); o = V((math.cos(a), math.sin(a), 0)); up = .75 if i % 2 else .3; L = rnd.uniform(1.5, 1.8); n = 13; spine = [top + o * L * t + V((0, 0, up * 1.9 * t * (1 - t) * 1.5 + up * .5 * t - 1.0 * t ** 2.2)) for t in [k / n for k in range(n + 1)]]; m.tube(spine, [.032 - .002 * k for k in range(n + 1)], 2, 4); side = V((-o.y, o.x, 0))
        for k in range(1, n + 1):
            t = k / n; d = (spine[k] - spine[k - 1]).normalized(); l = .62 * math.sin(math.pi * (.14 + .8 * t)) + .1
            for s in (-1, 1): q = (side * s + d * .75 + V((0, 0, -.28))).normalized(); m.leaf(spine[k], q, d, .115, l, (V((0, 0, 1)) + o * .25 + side * s * .3).normalized(), 3 if (k + i) % 4 else 4, .28)
    grown("Palm", m, ["Bark", "Wood", "LeafDark", "Leaf", "LeafB"])
def spike():
    parts = []; rnd.seed(3)
    for i in range(pick(7, 11)):
        a = i * 2.4; q = 0 if i == 0 else rnd.uniform(.3, .75); h = 3.4 if i == 0 else rnd.uniform(.8, 2.3) * (1.1 - q * .4); r = .1 + h * .11; tilt = q * .75; o = cyl((0, 0, h * .42), r, h * .84, "Gem", r * .92, 6); tip = cyl((0, 0, h * .92), r * .92, h * .16 + r * .6, "Gem", .01, 6); tip.location.z = h * .84 + (h * .16 + r * .6) / 2
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); tip.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.join(); o = bpy.context.object; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        o.rotation_euler = (tilt * math.sin(a) * -1, tilt * math.cos(a), i * 1.1); o.location = (q * math.cos(a), q * math.sin(a), -.15); mod(o, "BEVEL", width=.025, segments=2, limit_method="ANGLE", angle_limit=.4); parts.append(smooth(o, 20))
    one("Spike", parts + [stone((.1, 0, 0), .55, 4, .4, 3), stone((-.5, .3, 0), .35, 7, .5, 2)])
def coral():
    rnd.seed(10); m = Plant()
    def grow(p, d, r, l, deep, mat):
        n = 4; pts = [p]
        for i in range(n): d = (d + rv() * .22 + V((0, 0, .1))).normalized(); p = p + d * l / n; pts.append(p)
        m.tube(pts, [r * (1 - .28 * i / n) for i in range(n + 1)], mat, pick(9, 8)); m.blob(p, (r * .8,) * 3, 1 if deep == 0 else mat, 8)
        if deep:
            for i in range(3 if deep > 1 else 2): grow(p, (d + rv() * .85 + V((0, 0, .15))).normalized(), r * .68, l * .72, deep - 1, mat)
    for x, y in ((0, 0), (.35, .2), (-.3, .25)): grow(V((x, y, -.15)), V((x * .9, y * .9, 1)).normalized(), .2 if x == 0 else .14, 1.0 if x == 0 else .7, 3 if x == 0 else 2, 0)
    for i in range(6): a = i * 1.05; m.blob(V((math.cos(a) * .5, math.sin(a) * .5, .02)), (.2, .2, .15), i % 2, 10)
    grown("Coral", m, ["Coral", "CoralB"])
def dead():
    rnd.seed(6); m = Plant()
    def grow(p, d, r, l, deep):
        n = 5; pts = [p]
        for i in range(n): d = (d + rv() * .2 + V((0, 0, .04))).normalized(); p = p + d * l / n; pts.append(p)
        m.tube(pts, [r * (1.5 if deep == 4 and i == 0 else 1 - .36 * i / n) if i < n or deep else .003 for i in range(n + 1)], 0, max(4, 3 + deep * 2))
        if deep:
            for i in range(3 if deep in (4, 2) else 2): grow(pts[-1 - (i > 0 and deep > 1)], (d + rv() * .95).normalized(), r * .6, l * .68, deep - 1)
    grow(V((0, 0, -.2)), V((.05, 0, 1)), .17, 1.35, 4)
    for i in range(5): a = i * 1.26; o = V((math.cos(a), math.sin(a), 0)); m.tube([V((0, 0, .15)), o * .28 + V((0, 0, .03)), o * .6 + V((0, 0, -.12))], [.1, .07, .01], 0, 6)
    grown("DeadTree", m, ["Bark"])
def mushroom():
    stem = blend("Mush", limb([((0, 0, .1), (.62, .62, .3)), ((0, 0, 1), (.42, .42, .5)), ((.03, 0, 2.2), (.36, .36, .5)), ((.03, 0, 2.7), (.42, .42, .3))], 5), .07, pick(0, .05), 3, .3, 5, pick(700, 1100)); ph = pick(0, .1)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=18, radius=1); cap = bpy.context.object
    for v in cap.data.vertices:
        x, y, z = v.co; r = math.hypot(x, y); w = 1 + ph * noise.noise(V((x, y, z)) * 2.2)
        v.co = V((x * 1.55 * w, y * 1.55 * w, 2.62 + z * 1.4)) if z >= -.02 else V((x * 1.55 * w, y * 1.55 * w, 2.62 - .16 * math.sin(min(1, (1 - r) * 6) * 3.1) + (1 - r) * .3))
    smooth(put(cap, "Cap"), 60); m = Plant(); rnd.seed(2)
    for i in range(36):
        a = i * math.tau / 36; o = V((math.cos(a), math.sin(a), 0)); b = len(m.v); s = V((-o.y, o.x, 0))
        for q, z0, z1 in ((.38, 2.75, 2.95), (1.0, 2.48, 2.8), (1.46, 2.52, 2.62)):
            for z in (z0, z1): m.v.append(o * q + V((0, 0, z))); m.n.append((V((0, 0, -1)) + s * .6).normalized()); m.uv.append((0, 0))
        for k in (0, 2): m.f += [(b + k, b + k + 2, b + k + 3, b + k + 1), (b + k + 1, b + k + 3, b + k + 2, b + k)]; m.m += [0, 0]
    m.done("gills", ["Mush"]); g = models.pop(); spots = []
    for i in range(pick(13, 24)):
        z = 1 - .86 * (i + .3) / pick(13, 24); a = i * 2.4; q = math.sqrt(1 - z * z); n = V((q * math.cos(a) / 1.55, q * math.sin(a) / 1.55, z / 1.4)).normalized(); r = rnd.uniform(.13, .27) * pick(1, .7)
        b = ball((q * math.cos(a) * 1.56, q * math.sin(a) * 1.56, 2.62 + z * 1.41), (r, r, .05), "Spots", 12); b.rotation_euler = n.to_track_quat("Z", "Y").to_euler(); spots.append(b)
    one("Mushroom", [stem, cap, g, ring((.03, 0, 2.2), .42, .07, "Mush")] + spots)

# ---------- homes ----------
def nest():
    rnd.seed(5); m = Plant()
    for i in range(pick(120, 230)):
        a = rnd.random() * math.tau; q = rnd.gauss(.62, .07); z = rnd.uniform(.03, .4); q += z * .12; l = rnd.uniform(.35, .6); pts = [V((math.cos(a + t) * (q + rnd.uniform(-.03, .03)), math.sin(a + t) * (q + rnd.uniform(-.03, .03)), z + rnd.uniform(-.05, .05))) for t in (-l * .6, 0, l * .6)]; m.tube(pts, [.006, pick(.022, .014), .005], 0 if i % 4 else 1, 4)
    m.blob(V((0, 0, .04)), (.62, .62, .1), 0, 16)
    for x, y, s in ((.12, .18, 1), (-.24, .02, .92), (.13, -.2, .96), (.32, .02, .8)):
        c = V((x, y, .27)); m.blob(c, (.16 * s, .16 * s, .23 * s), 2, 16)
        for i in range(9): o = rv(); o = o if o.length else V((0, 0, 1)); o.normalize(); m.blob(c + V((o.x * .15, o.y * .15, o.z * .215)) * s, (.022, .022, .022), 3, 6)
    grown("Nest", m, ["Straw", "Wood", "Bone", "Spots"])
def hut():
    seg, rings = 40, 9; v, f = [], []; door = .42
    for i in range(rings + 1):
        t = i / rings; z = 2.0 * t; R = 1.18 * (1 - t) ** .92 + .13
        for k in range(seg): a = k * math.tau / seg - math.pi / 2; fold = 1 + .035 * math.cos(a * 10) + pick(0, .03) * noise.noise(V((math.cos(a) * 3, math.sin(a) * 3, z * 3))); v.append((math.cos(a) * R * fold, math.sin(a) * R * fold, z))
    for i in range(rings):
        for k in range(seg):
            w = min(k, seg - k - (0 if k == 0 else 1)); w = k if k < seg / 2 else seg - 1 - k
            if i < 6 and w < 3 - i * .45: continue
            q = (k + 1) % seg; f.append((i * seg + k, i * seg + q, (i + 1) * seg + q, (i + 1) * seg + k))
    me = bpy.data.meshes.new("h"); me.from_pydata(v, [], f); o = bpy.data.objects.new("h", me); bpy.context.collection.objects.link(o); put(o, "Tent"); mod(o, "SOLIDIFY", thickness=.05, offset=-1); smooth(o, 50); parts = [o]
    for i in range(10): a = (i + .5) * math.tau / 10 - math.pi / 2; d = V((-math.cos(a) * 1.05, -math.sin(a) * 1.05, 2.0)).normalized(); L = 2.75 + .1 * (i % 3); c = V((math.cos(a) * 1.2, math.sin(a) * 1.2, 0)) + d * L / 2; e = d.to_track_quat("Z", "Y").to_euler(); parts.append(cyl(c, .035, L, "Wood", .022, 7, tuple(e)))
    parts += [ring((0, 0, 1.93), .2, .035, "Straw"), ring((0, 0, 1.87), .22, .03, "Straw"), box((0, -.35, .02), (1.2, 1.6, .04), "Tent", .01)]
    for i in range(7):   # patches and stitches
        a = .9 + i * .75; t = .22 + .1 * (i % 3); R = 1.18 * (1 - t) ** .92 + .175; n = V((math.cos(a), math.sin(a), .6)).normalized(); p = box((math.cos(a) * R, math.sin(a) * R, 2 * t), (.36, .3, .02), "Leather", .008, tuple(n.to_track_quat("Z", "Y").to_euler()), 1); parts.append(p)
    parts += [stone((math.cos(a) * 1.3, math.sin(a) * 1.3, .03), .13, int(a * 10), .7, 1) for a in [i * .42 - 1.0 for i in range(13)]]
    one("Hut", parts)

# ---------- living things ----------
SK, CL, TR = "Skin", "Cloth", pick("Lining", "Trousers")
def person():
    h = pick(1.16, 1)   # the fun style has a bigger head
    body = [flesh(CL, [((0, 0, .72), (.178, .135, .13)), ((0, 0, .8), (.162, .12, .15)), ((0, 0, .9), (.152, .112, .16)), ((0, 0, 1.0), (.155, .112, .17)), ((0, 0, 1.1), (.165, .112, .16)), ((0, 0, 1.18), (.17, .11, .13)), ((.12, 0, 1.24), (.08, .07, .06)), ((-.12, 0, 1.24), (.08, .07, .06)), ((0, 0, .64), (.19, .15, .1))], .02, scale=9), ring((0, 0, .87), .155, .018, "Leather"), blend("Scarf", [((0, -.01, 1.33), (.1, .095, .05)), ((.05, -.11, 1.24), (.035, .02, .08))], .016, .006, 14, 1, 3, 600)]
    c = V((0, -.01, 1.49)); head = [flesh(SK, [(c, (.092 * h, .1 * h, .118 * h)), (c + V((0, -.035, -.07)), (.06, .06, .05)), ((0, 0, 1.36), (.05, .05, .07)), (c + V((0, -.105 * h, -.01)), (.015, .02, .024)), (c + V((.09 * h, .005, 0)), (.012, .022, .03)), (c + V((-.09 * h, .005, 0)), (.012, .022, .03))], .012, 0, 6, 3, pick(1200, 2000))]
    head += [flesh(pick("Wood", "Hair"), [(c + V((0, .025, .05)), (.1 * h, .1 * h, .1 * h)), (c + V((0, .06, -.03)), (.085 * h, .06, .09))], .014, pick(.008, .01), 26, 2, 1000)]
    for x in (-.037, .037): head += eye(c + V((x, -.087 * h, .012)), pick(.021, .0125), (x * 1.5, -1, 0)) + [box(c + V((x, pick(-.103, -.083), pick(.05, .037))), (.036, .012, .009), "Hair", .004, (0, x * 3, 0))]
    head += [ball(c + V((0, pick(-.104, -.09), -.058)), (.027, .009, .0065), "Mouth", 12)]
    # Not everyone has these; the game takes some off, so that people differ.
    hat = join("h", [cyl((0, 0, 0), .19, .015, "Straw", .17, 24, (-.08, 0, 0), .006), cyl((0, .005, .06 * h), .1, .11, "Straw", .075, 20, (-.08, 0, 0), .02), cyl((0, .002, .018), .104, .028, "Scarf", .101, 20, (-.08, 0, 0), .004)])
    long = join("o", [flesh(pick("Wood", "Hair"), [((0, .07, -.04), (.095 * h, .05, .12)), ((0, .075, -.15), (.085 * h, .042, .09)), ((.085 * h, .03, -.05), (.026, .045, .1)), ((-.085 * h, .03, -.05), (.026, .045, .1))], .014, pick(.008, .01), 26, 2, 900)])
    beard = join("b", [flesh(pick("Wood", "Hair"), [((0, -.062, -.098), (.062, .045, .042)), ((.052, -.035, -.07), (.026, .04, .045)), ((-.052, -.035, -.07), (.026, .04, .045))], .011, pick(.006, .008), 26, 2, 700)])
    root = join("p", body + head)
    def leg(): return join("l", [flesh(TR, limb([((0, 0, 0), (.08, .085, .08)), ((0, 0, -.32), (.06, .065, .07)), ((0, 0, -.55), (.055, .06, .06))], 5), .02, scale=9, limit=pick(500, 900)), flesh("Leather", [((0, .005, -.62), (.055, .06, .08)), ((0, -.04, -.7), (.052, .11, .045))], .016, 0, 6, 3, 500)])
    def arm(): return join("a", [flesh(CL, limb([((0, 0, 0), (.062, .062, .065)), ((0, 0, -.26), (.046, .048, .05)), ((0, -.03, -.46), (.043, .043, .04))], 5), .018, scale=10, limit=pick(500, 900)), flesh(SK, [((0, -.035, -.52), (.034, .042, .05)), ((0, -.05, -.57), (.026, .034, .034))], .012, 0, 6, 2, 300)])
    export("Person", root, [("LegA", leg(), (-.085, 0, .74)), ("LegB", leg(), (.085, 0, .74)), ("ArmA", arm(), (-.2, 0, 1.22)), ("ArmB", arm(), (.2, 0, 1.22)), ("Hat", hat, c + V((0, .01, .1 * h))), ("Long", long, c), ("Beard", beard, c)])
def robot():
    shell = pick("White", "Steel"); body = [box((0, 0, 1.0), (.44, .34, .5), shell, .13, seg=5), box((0, -.165, 1.05), (.26, .03, .2), "Dark", .014), ball((0, -.18, 1.05), .055, "Glow", 14), cyl((0, 0, .72), .13, .12, "Metal", bevel=.02), ring((0, 0, .77), .16, .02, "Metal"), cyl((0, 0, 1.29), .06, .1, "Metal")]
    body += [box((0, 0, 1.47), (.4, .33, .29), shell, .12, seg=5), box((0, -.135, 1.47), (.32, .09, .16), "Visor", .04, seg=4), cyl((.22, 0, 1.47), .065, .06, "Metal", rot=(0, math.pi / 2, 0), bevel=.015), cyl((-.22, 0, 1.47), .065, .06, "Metal", rot=(0, math.pi / 2, 0), bevel=.015), cyl((.12, .03, 1.7), .008, .2, "Metal", n=8), ball((.12, .03, 1.81), .028, "Glow", 12)]
    body += [ball((x, -.182, 1.48), (.028, .012, .042), "Glow", 12) for x in (-.075, .075)] + [box((0, .2, 1.02), (.3, .12, .34), "Metal", .04)] + ([cyl((x, -.172, z), .012, .012, "Metal", n=8, rot=(math.pi / 2, 0, 0)) for x in (-.16, .16) for z in (.84, 1.18)] + [box((0, -.168, .86), (.24, .012, .008), "Dark", 0)] if REAL else [])
    root = join("r", body)
    def leg(): return join("l", [ball((0, 0, 0), .075, "Metal", 16), cyl((0, 0, -.17), .045, .28, "Metal", .05, 16), box((0, 0, -.4), (.13, .15, .26), shell, .05, seg=4), box((0, -.04, -.6), (.16, .28, .12), "Dark", .045, seg=4)])
    def arm(): return join("a", [ball((0, 0, 0), .085, shell, 18), cyl((0, 0, -.17), .038, .26, "Metal", n=14), box((0, -.01, -.37), (.12, .13, .22), shell, .05, seg=4), box((.035, -.02, -.52), (.03, .07, .11), "Dark", .012), box((-.035, -.02, -.52), (.03, .07, .11), "Dark", .012)])
    export("Robot", root, [("LegA", leg(), (-.12, 0, .68)), ("LegB", leg(), (.12, 0, .68)), ("ArmA", arm(), (-.3, 0, 1.17)), ("ArmB", arm(), (.3, 0, 1.17))])
def dino():
    c = V((0, -1.02, 1.62)); g = pick(1.2, 1)
    items = limb([((0, .1, 1.0), (.3, .42, .34)), ((0, -.35, 1.12), (.24, .3, .27)), ((0, -.72, 1.36), (.15, .18, .18)), (c, (.17 * g, .2 * g, .17 * g))], 6) + limb([((0, .3, 1.0), (.24, .3, .26)), ((0, .85, .95), (.14, .28, .15)), ((.05, 1.35, 1.0), (.075, .25, .08)), ((.12, 1.8, 1.12), (.03, .16, .03))], 6)
    items += [(c + V((0, -.24, -.03)), (.125 * g, .22, .085)), (c + V((0, -.2, -.13)), (.1 * g, .2, .045)), (c + V((.1, -.03, .1)), (.06, .08, .05)), (c + V((-.1, -.03, .1)), (.06, .08, .05))]
    body = [flesh("Hide", items, .035, pick(0, .02), 7, 5, pick(2600, 4200)), flesh("HideB", limb([((0, .1, .86), (.24, .36, .24)), ((0, -.42, 1.04), (.17, .24, .2)), ((0, -.72, 1.28), (.1, .15, .15))], 5), .035, pick(0, .012), 7, 4, 900)]
    body += [q for s in (-1, 1) for q in eye(c + V((s * .135 * g, -.06, .065)), pick(.05, .036), (s, -.5, 0))] + [ball(c + V((s * .045, -.44, .0)), .014, "Dark", 8) for s in (-1, 1)]
    for i in range(12):   # plates along the back
        t = i / 11; y = -.75 + 2.2 * t; z = (1.55 - .19 * min(1, (y + .75) / .65) if y < -.1 else 1.36 - .27 * min(1, (y + .1) / .9)) - (.02 if y > .8 else 0); r = .05 + .1 * math.sin(math.pi * min(1, t * 1.15)); body.append(cyl((.0, y, z + r * .55), r * .8, r * 2.4, "HideB" if not REAL else "Bone", .008, 7, (-.35, 0, 0)))
    if REAL: body += [cyl(c + V((s * .1 * math.cos(k * .28), -.2 - .042 * k, -.085)), .011, .05, "Bone", .002, 6, (math.pi, 0, 0)) for s in (-1, 1) for k in range(6)]
    root = join("d", body)
    def leg(): return join("l", [flesh("Hide", limb([((0, 0, 0), (.15, .24, .24)), ((0, -.06, -.36), (.09, .12, .12)), ((0, .1, -.62), (.055, .065, .08)), ((0, .02, -.86), (.06, .06, .06))], 5) + [((0, -.09, -.92), (.1, .17, .05))], .032, pick(0, .014), 8, 4, pick(700, 1300))] + [cyl((x, -.27, -.93), .028, .11, "Bone", .004, 7, (math.pi / 2, 0, 0)) for x in (-.06, 0, .06)])
    def arm(): return join("a", [flesh("Hide", limb([((0, 0, 0), (.06, .07, .08)), ((0, .02, -.18), (.04, .045, .05)), ((0, -.12, -.27), (.035, .06, .035))], 4), .022, 0, 8, 3, 400)] + [cyl((x, -.2, -.29), .014, .07, "Bone", .003, 6, (math.pi / 2 + .4, 0, 0)) for x in (-.022, .022)])
    export("Dino", root, [("LegA", leg(), (-.22, .12, .97)), ("LegB", leg(), (.22, .12, .97)), ("ArmA", arm(), (-.2, -.52, 1.12)), ("ArmB", arm(), (.2, -.52, 1.12))])
def mammoth():
    f = pick(.02, .05); body = [blend("Fur", limb([((0, .75, 1.55), (.55, .5, .62)), ((0, .1, 1.7), (.62, .65, .72)), ((0, -.6, 1.95), (.52, .5, .62)), ((0, -1.1, 2.15), (.42, .42, .5))], 4) + [((0, -1.15, 2.55), (.28, .28, .22)), ((0, .1, 1.05), (.5, .85, .25))] + limb([((0, -1.45, 1.95), (.24, .22, .3)), ((0, -1.68, 1.45), (.16, .16, .24)), ((0, -1.7, .95), (.12, .12, .2)), ((0, -1.86, .6), (.09, .1, .09)), ((0, -2.02, .62), (.07, .07, .07))], 5), .07, f, 6, .35, 4, pick(3000, 5000))]
    body += [blend("Fur", [((s * .5, -1.0, 2.1), (.1, .24, .3)), ((s * .62, -.92, 1.95), (.07, .2, .24))], .05, 0, 6, 1, 4, 400) for s in (-1, 1)] + [q for s in (-1, 1) for q in eye((s * .36, -1.42, 2.2), pick(.07, .05), (s, -1, 0))]
    m = Plant()
    for s in (-1, 1): m.tube([V((s * x, y, z)) for x, y, z in ((.24, -1.4, 1.75), (.36, -1.7, 1.4), (.46, -2.05, 1.12), (.46, -2.45, 1.05), (.36, -2.75, 1.25), (.24, -2.85, 1.52))], [.1, .1, .09, .075, .05, .008], 0, 12)
    rnd.seed(9)
    for i in range(pick(70, 230)):   # hanging hair
        a = rnd.random(); s = rnd.choice((-1, 1)); y = -1.0 + 2.0 * a; p = V((s * rnd.uniform(.42, .58), y, rnd.uniform(1.1, 1.5))); l = rnd.uniform(.3, .55); m.tube([p, p + V((s * .05, rnd.uniform(-.04, .04), -l * .5)), p + V((-s * .02, rnd.uniform(-.08, .08), -l))], [pick(.06, .035), pick(.045, .022), .004], 1, 4)
    m.tube([V((0, 1.2, 1.75)), V((0, 1.38, 1.5)), V((0, 1.42, 1.05))], [.06, .04, .07], 1, 6); m.done("t", ["Bone", "Fur"]); root = join("m", body + [models.pop()])
    def leg(): return join("l", [blend("Fur", limb([((0, 0, .1), (.24, .28, .35)), ((0, 0, -.5), (.18, .2, .3)), ((0, 0, -1.02), (.19, .21, .12))], 4), .06, f, 6, .35, 3, pick(500, 900))] + [ball((x, -.18, -1.08), (.05, .04, .05), "Bone", 8) for x in (-.09, 0, .09)])
    export("Mammoth", root, [("LegA1", leg(), (-.34, -.62, 1.15)), ("LegB1", leg(), (.34, -.62, 1.15)), ("LegB2", leg(), (-.34, .75, 1.15)), ("LegA2", leg(), (.34, .75, 1.15))])
def bird():
    body = [flesh("Feather", limb([((0, .28, 0), (.07, .14, .06)), ((0, 0, 0), (.12, .2, .115)), ((0, -.28, .06), (.075, .1, .08)), ((0, -.4, .1), (.075, .085, .075))], 5), .02, 0, 6, 4, 900), cyl((0, -.53, .09), .032, .16, "Yellow", .002, 8, (math.pi / 2, 0, 0))] + [ball((s * .055, -.43, .125), .016, "Eye", 8) for s in (-1, 1)]
    m = Plant()
    for i in range(5): a = (i - 2) * .2; d = V((math.sin(a), math.cos(a), -.05)); m.tube([V((0, .32, 0)), V((0, .32, 0)) + d * .2, V((0, .32, 0)) + d * .38], [.03, .045, .008], 0, 5)
    for v in m.v: v.z *= .35
    m.done("t", ["Feather"]); root = join("b", body + [models.pop()])
    def wing(s):
        m = Plant()
        def flat(pts, r, mat):
            b = len(m.v); m.tube(pts, r, mat, 6)
            for i in range(b, len(m.v)): c = pts[(i - b) // 6]; m.v[i] = V((m.v[i].x, m.v[i].y, c.z + (m.v[i].z - c.z) * .16))
        flat([V((0, 0, 0)), V((s * .35, -.09, .03)), V((s * .62, -.05, .02)), V((s * .9, .08, 0))], [.1, .1, .07, .015], 0)
        for i in range(11): t = i / 10; p = V((s * (.06 + .8 * t), -.08 + .14 * t * t, .012)); d = V((s * (.12 + .75 * t * t), 1 - .45 * t, 0)).normalized(); l = .34 - .06 * abs(t - .6); flat([p, p + d * l * .6, p + d * l], [.045, .05, .008], 0 if i % 3 else 1)
        m.done("w", ["Feather", "Dark"]); return models.pop()
    export("Bird", root, [("WingA", wing(-1), (-.07, -.05, .05)), ("WingB", wing(1), (.07, -.05, .05))])

# ---------- the bosses (radius 1) ----------
def boss():
    f, B = pick(.012, .05), "BossSkin"
    face = [((0, .1, .1), (.82, .8, .82)), ((0, -.35, -.35), (.62, .5, .42)), ((0, -.62, .3), (.66, .25, .15)), ((.38, -.66, .36), (.3, .2, .13)), ((-.38, -.66, .36), (.3, .2, .13)), ((0, -.8, .02), (.16, .16, .2)), ((.62, -.2, -.1), (.22, .35, .3)), ((-.62, -.2, -.1), (.22, .35, .3)), ((0, -.62, -.62), (.5, .3, .16))]
    head = [blend(B, face, .055, f, 3.5, .8, 3, pick(3500, 6000))] + [ball((s * .33, -.73, .13), (.16, .1, .1), "Glow", 16) for s in (-1, 1)] + [box((0, -.8, -.36), (.72, .16, .2), "Dark", .07, seg=3)]
    m = Plant()
    for s in (-1, 1):
        m.tube([V((s * x, y, z)) for x, y, z in ((.5, -.05, .62), (.78, -.02, .86), (1.02, -.12, 1.12), (1.06, -.34, 1.42), (.92, -.52, 1.62))], [.2, .18, .14, .085, .01], 0, 12)
    for i in range(7): x = (i - 3) * .1; m.tube([V((x, -.86, -.27)), V((x, -.89, -.36)), V((x, -.89, -.44))], [.045, .035, .004], 0, 6); m.tube([V((x + .05, -.88, -.5)), V((x + .05, -.91, -.4)), V((x + .05, -.91, -.32))], [.05, .038, .004], 0, 6)
    m.done("t", ["Bone"]); one("BossHead", head + [models.pop()] + [stone((x, y, z), r, i + 3, .8, 2) for i, (x, y, z, r) in enumerate(((.5, .4, .6, .3), (-.4, .55, .5, .33), (.1, .6, .75, .28), (-.65, .4, .0, .28), (.7, .35, -.1, .26)))])
    items = [((0, .1, 0), (.72, .62, .6)), ((0, .65, .05), (.48, .4, .45))]
    for i in range(4): x = -.54 + .36 * i; items += [((x, -.42, .32), (.2, .26, .22)), ((x, -.66, 0), (.19, .2, .26)), ((x, -.45, -.3), (.18, .26, .18))]
    items += limb([((.66, .1, -.15), (.22, .3, .22)), ((.52, -.45, -.42), (.18, .22, .17)), ((.2, -.72, -.4), (.16, .16, .15))], 3)
    one("BossFist", [blend(B, items, .05, f, 4, .8, 2, pick(2600, 4800)), ring((0, .78, .05), .5, .09, "Metal", (math.pi / 2, 0, 0))] + [cyl((-.54 + .36 * i, -.56, .5), .09, .3, "Bone", .01, 10, (.5, 0, 0)) for i in range(4)])
    v, fc = [], []; n, k = 40, 20
    for j in range(k + 1):
        e = math.pi * j / k
        for i in range(n):
            t = i * math.tau / n; x = 16 * math.sin(t) ** 3 / 17; z = (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 17 + .12; s = math.sin(e) ** .75; v.append((x * s, -math.cos(e) * .5, z * s))
    for j in range(k):
        for i in range(n): q = (i + 1) % n; fc.append((j * n + i, j * n + q, (j + 1) * n + q, (j + 1) * n + i))
    me = bpy.data.meshes.new("h"); me.from_pydata(v, [], fc); o = bpy.data.objects.new("h", me); bpy.context.collection.objects.link(o); put(o, "Glow"); mod(o, "WELD", merge_threshold=.004); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT"); one("Heart", [smooth(o, 180)])
    orb = [ball((0, 0, 0), .78, "Glow", 24)]
    for i in range(14): z = 1 - 2 * (i + .5) / 14; a = i * 2.4; q = math.sqrt(1 - z * z); d = V((q * math.cos(a), q * math.sin(a), z)); orb.append(cyl(d * .8, .34, .3, B, .02, 7, tuple(d.to_track_quat("Z", "Y").to_euler())))
    one("BossOrb", orb)
for make in (pine, cactus, palm, spike, coral, dead, mushroom, nest, hut, person, robot, dino, mammoth, bird, boss):
    if make.__name__ in os.environ.get("ONLY", make.__name__).split(","): make()

if len(args) > 2:   # a contact sheet
    tint = dict(Cloth=(.75, .3, .15), Tent=(.8, .65, .45), Bark=(.3, .2, .13), Wood=(.5, .32, .18), Leaf=(.25, .55, .2), LeafB=(.45, .7, .25), LeafDark=(.12, .3, .12), Pine=(.12, .42, .3), PineB=(.25, .55, .35), PineDark=(.06, .22, .18), Needles=(.1, .3, .15), Cactus=(.25, .5, .28), Bone=(.9, .85, .7), Pink=(1, .4, .6), Petal=(1, .6, .7), Yellow=(1, .8, .2), Gem=(.5, .4, .95), Coral=(1, .45, .4), CoralB=(1, .7, .4), Mush=(.9, .85, .75), Cap=(.8, .15, .12), Spots=(1, .95, .85), Straw=(.85, .7, .35), Hide=(.62, .42, .26), HideB=(.4, .55, .3), Fur=(.4, .25, .15), Glow=(1, .8, .3), Skin=(.9, .65, .5), Coat=(.95, .5, .15), Jacket=(.6, .25, .12), Lining=(.95, .9, .8), Trousers=(.25, .27, .32), Scarf=(.2, .5, .8), Leather=(.35, .2, .12), Dark=(.06, .06, .08), Eye=(.02, .02, .03), Visor=(.05, .08, .15), Metal=(.55, .57, .6), Steel=(.7, .72, .75), White=(.95, .95, .95), BossSkin=(.35, .32, .4), Rock=(.45, .43, .4), Feather=(.95, .95, .92), Hair=(.2, .12, .07))
    for n, m in mats.items(): m.diffuse_color = tint.get(n, (1, 0, 1)) + (1,)
    for m in bpy.data.materials: m.diffuse_color = tint.get(m.name.split(".")[0], (1, 0, 1)) + (1,)
    for i, (o, s) in enumerate(shown): o.scale = (2.2 / s,) * 3; low = min(c[2] for c in o.bound_box); o.location = ((i % 6) * 2.7, 0, -(i // 6) * 2.9 - (min(0, low) if low > -.3 else -1.1) * 2.2 / s); o.rotation_euler.z = -.6
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); bpy.context.collection.objects.link(cam); cam.data.type = "ORTHO"; cam.data.ortho_scale = 16.8; cam.location = (6.75, -30, -1.7 + 6); cam.rotation_euler = (math.radians(78.5), 0, 0); s = bpy.context.scene; s.camera = cam; s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.color_type = "MATERIAL"; s.display.shading.light = "STUDIO"; s.display.shading.show_cavity = True; s.render.resolution_x, s.render.resolution_y = 1680, 950; s.render.filepath = os.path.abspath(args[2]); bpy.ops.render.render(write_still=True)
