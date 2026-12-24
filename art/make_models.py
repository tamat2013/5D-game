"""Builds all game models. Run: blender -b --factory-startup -P art/make_models.py -- <out dir>
Material names matter: the game gives every name (Dark, Metal, Glow, Grass, ...) its own colour."""
import bpy, math, os, random, sys
from mathutils import Matrix, Vector
OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1]); os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

def material(name, color, glow=0, metal=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*color, 1); b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = 0.35
    b.inputs["Emission Color"].default_value = (*color, 1); b.inputs["Emission Strength"].default_value = glow
    return m
DARK, METAL, GLOW = material("Dark", (.03, .04, .09)), material("Metal", (.35, .4, .55), metal=.9), material("Glow", (.1, .7, 1), 5)
GRASS, DIRT, WOOD, CLOUD = material("Grass", (.25, .7, .2)), material("Dirt", (.5, .28, .12)), material("Wood", (.35, .18, .08)), material("Cloud", (.95, .97, 1))
LEAF, LEAF2, PETAL = material("Leaf", (.1, .5, .2)), material("Pink", (1, .45, .65)), material("Yellow", (1, .75, .1))
ROCK, ROOF = material("Rock", (.5, .52, .58)), material("Roof", (.85, .2, .12))
models = {}

def finish(name, parts, bevel=0.02):
    for o in parts:
        if bevel:
            m = o.modifiers.new("Bevel", "BEVEL"); m.width = bevel; m.segments = 2; m.limit_method = "ANGLE"
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.select_all(action="DESELECT"); o.select_set(True)
            bpy.ops.object.modifier_apply(modifier="Bevel")
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join(); o = bpy.context.object; o.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    models[name] = o
def last(mat):
    o = bpy.context.object; o.data.materials.append(mat); return o
def cube(p, s, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p, rotation=rot); o = bpy.context.object; o.scale = s
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return last(mat)
def cyl(p, r, h, mat, n=32, r2=None, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r, radius2=r if r2 is None else r2, depth=h, location=p, rotation=rot); return last(mat)
def torus(p, R, r, mat, rot=(0, 0, 0), n=64):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=n, minor_segments=12, location=p, rotation=rot); return last(mat)

# Portal: a standing double ring with machine segments. It faces X (the walking direction).
c, face = Vector((0, 0, 1.75)), (0, math.pi / 2, 0)
parts = [torus(c, 1.5, .13, METAL, face), torus(c, 1.3, .05, GLOW, face), cube((0, 0, .1), (1.3, 2.6, .2), DARK), cube((0, 0, .22), (.9, 2.0, .05), GLOW)]
for i in range(12):
    a = i * math.tau / 12
    parts.append(cube(c + Vector((0, math.cos(a) * 1.58, math.sin(a) * 1.58)), (.42, .34, .2), DARK, (a + math.pi / 2, 0, 0)))
finish("Portal", parts)

# Choice node: pedestal, floating rings and three branching arms.
parts = [cyl((0, 0, .12), .75, .24, DARK, 6), cyl((0, 0, .27), .6, .06, GLOW, 6), cyl((0, 0, .7), .3, .85, METAL, 6, .16), torus((0, 0, 1.5), .42, .035, GLOW, (.4, .3, 0)), torus((0, 0, 1.5), .54, .025, METAL, (-.5, .5, 0))]
for i in range(3):
    a = i * math.tau / 3
    parts.append(cube((math.cos(a) * .52, math.sin(a) * .52, .62), (.09, .09, .8), METAL, (-math.sin(a) * .35, math.cos(a) * .35, a)))
finish("Node", parts)

parts = [cube((0, 0, .04), (2.4, 2.4, .08), DARK), cyl((0, 0, .1), .95, .08, METAL, 8), torus((0, 0, .14), .75, .04, GLOW, n=8)]
finish("Plate", parts)

# Cradle that carries a 4D shard.
parts = [torus((0, 0, .05), .5, .05, METAL, n=32), torus((0, 0, .1), .38, .025, GLOW, n=32)]
for i in range(4):
    a = i * math.tau / 4 + .4
    parts.append(cyl((math.cos(a) * .5, math.sin(a) * .5, .25), .05, .45, DARK, 8, .01))
finish("Cradle", parts, 0)

# End cap for lasers (1 unit wide, scaled in the game).
finish("Emitter", [cube((0, 0, 0), (1, 1, .16), DARK), cube((0, 0, .1), (.7, .7, .06), METAL)])

def ball(p, r, mat, squash=1, sub=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=r, location=p); o = bpy.context.object; o.scale = (1, 1, squash)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return last(mat)

# The landscape: trees, a bush, a rock, a cottage and clouds.
def trunk(h): return cyl((0, 0, h / 2 - .2), .16, h + .4, WOOD, 8, .11)
for name, leaf in (("Tree1", LEAF), ("Tree3", LEAF2)):
    finish(name, [trunk(1.4), ball((0, 0, 2.1), .95, leaf), ball((.6, .2, 1.7), .6, leaf), ball((-.55, -.25, 1.75), .62, leaf), ball((0, .1, 2.8), .6, leaf)], 0)
finish("Tree2", [trunk(1)] + [cyl((0, 0, 1.2 + .75 * j), 1.15 - .27 * j, 1.2, LEAF, 10, .05) for j in range(4)], 0)
finish("Bush", [ball((0, 0, .25), .5, LEAF), ball((.45, .1, .18), .36, LEAF), ball((-.4, -.1, .18), .38, LEAF), ball((.1, -.4, .45), .09, PETAL, 1, 1), ball((-.3, -.38, .35), .09, PETAL, 1, 1)], 0)
finish("Rock", [ball((0, 0, .2), .7, ROCK, .7, 1), ball((.7, .2, .1), .4, ROCK, .7, 1)], 0)
roof = cyl((0, 0, 2.95), 2.5, 1.5, ROOF, 4, .05, (0, 0, math.pi / 4))
finish("House", [cube((0, 0, 1), (2.8, 2.8, 2.6), CLOUD), roof, cube((0, -1.42, .75), (.7, .08, 1.5), WOOD), cube((.9, 0, 3.2), (.4, .4, 1.1), ROCK)]
    + [cube((x, -1.42, 1.25), (.5, .08, .5), PETAL) for x in (-.9, .9)] + [cube((x, 0, 1.25), (.08, .7, .6), PETAL) for x in (-1.42, 1.42)], 0)
finish("Cloud", [ball((x, y, z), r, CLOUD, .75, 3) for x, y, z, r in [(0, 0, 0, 1.6), (1.6, .2, -.2, 1.2), (-1.6, -.1, -.2, 1.25), (.7, .3, .7, 1.1), (-.8, 0, .6, 1), (2.7, 0, -.4, .7), (-2.7, 0, -.4, .75)]], 0)
finish("Flower", [cyl((0, 0, .14), .02, .28, LEAF, 6), ball((0, 0, .32), .06, PETAL, 1, 1)] + [ball((math.cos(i * math.tau / 5) * .1, math.sin(i * math.tau / 5) * .1, .3), .065, LEAF2, .5, 1) for i in range(5)], 0)

def frame(size, t, mat, rot):
    m = Matrix.Rotation(rot, 3, "Z") @ Matrix.Rotation(rot * .7, 3, "X"); out = []
    for ax in range(3):
        for s1 in (-1, 1):
            for s2 in (-1, 1):
                p = [0, 0, 0]; p[(ax + 1) % 3] = s1 * size; p[(ax + 2) % 3] = s2 * size
                s = [t] * 3; s[ax] = 2 * size + t
                out.append(cube(m @ Vector(p), s, mat, m.to_euler()))
    return out
finish("Hypercube", frame(3, .16, METAL, 0) + frame(1.5, .1, GLOW, 0))

for name, o in models.items():
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=True, axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, bake_anim=False)
    print("MODEL", name, len(o.data.polygons), [round(v, 2) for v in o.dimensions])

# Contact sheet for review, and an editable .blend.
x = 0
for o in models.values():
    w = max(o.dimensions.x, o.dimensions.y); o.location = (x + w / 2, 0, 0); x += w + 1
sc = bpy.context.scene; w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True
next(n for n in w.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (.12, .14, .22, 1)
bpy.ops.object.light_add(type="SUN", rotation=(.7, .3, .4)); bpy.context.object.data.energy = 4
bpy.ops.object.camera_add(location=(x / 2, -40, 16), rotation=(math.radians(69), 0, 0)); cam = bpy.context.object
cam.data.type = "ORTHO"; cam.data.ortho_scale = x + 1; sc.camera = cam
sc.render.resolution_x, sc.render.resolution_y = 1600, 420; sc.render.filepath = os.path.join(os.path.dirname(OUT), "models_preview.png")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(OUT), "models.blend"))
bpy.ops.render.render(write_still=True)
