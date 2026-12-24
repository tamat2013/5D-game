"""Generates the tileable textures of both styles from noise (nothing is downloaded).
Run: blender -b --factory-startup -P art/make_textures.py -- <out dir>.  Colour alpha = smoothness; for leaves it is opacity."""
import bpy, os, sys
import numpy as np
OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1]); os.makedirs(OUT, exist_ok=True)
N = 1024; rng = np.random.default_rng(5)
Y, X = np.mgrid[0:N, 0:N] / N
def size(n):
    global N, X, Y
    N = n; Y, X = np.mgrid[0:N, 0:N] / N

def norm(a): return (a - a.min()) / (a.max() - a.min())
def noise(power=1.8, lo=1, hi=None, sx=1.0, sy=1.0):
    """Tileable fractal noise; sx and sy stretch it."""
    hi = hi or N / 2; f = np.fft.fft2(rng.standard_normal((N, N))); k = np.fft.fftfreq(N, 1 / N)
    r = np.sqrt((k[None, :] * sx) ** 2 + (k[:, None] * sy) ** 2); r[0, 0] = 1
    a = np.real(np.fft.ifft2(f * np.where((r >= lo) & (r <= hi), r ** -power, 0)))
    return np.clip(0.5 + a / a.std() * 0.18, 0, 1)
def cells(n):
    """Tileable Voronoi: distance to the nearest point, to the border, and the id of the cell."""
    pts = rng.random((n, 2)); all_ = np.concatenate([pts + (i, j) for i in (-1, 0, 1) for j in (-1, 0, 1)]); ids = np.tile(np.arange(n), 9)
    keep = ((all_ > -.25) & (all_ < 1.25)).all(1); all_, ids = all_[keep], ids[keep]
    from mathutils.kdtree import KDTree
    t = KDTree(len(all_)); [t.insert((*p, 0), i) for i, p in enumerate(all_)]; t.balance()
    M = 256; d = np.zeros((M, M, 2)); c = np.zeros((M, M), int)
    for y in range(M):
        for x in range(M):
            a, b = t.find_n(((x + .5) / M, (y + .5) / M, 0), 2); d[y, x] = a[2], b[2]; c[y, x] = ids[a[1]]
    up = lambda a: np.real(np.fft.ifft2(pad(np.fft.fft2(a)))) * (N / M) ** 2
    def pad(f):
        o = np.zeros((N, N), complex); h = M // 2; o[:h, :h] = f[:h, :h]; o[:h, -h:] = f[:h, -h:]; o[-h:, :h] = f[-h:, :h]; o[-h:, -h:] = f[-h:, -h:]; return o
    return up(d[..., 0]), up(d[..., 1] - d[..., 0]), np.repeat(np.repeat(c, N // M, 0), N // M, 1)
def mix(a, b, t): return np.asarray(a) * (1 - t[..., None]) + np.asarray(b) * t[..., None]
def save(name, rgba):
    h, w = rgba.shape[:2]; im = bpy.data.images.new(name, w, h, alpha=True); im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel()); im.filepath_raw = os.path.join(OUT, name + ".png"); im.file_format = "PNG"; im.save()
def out(name, rgb, height, smooth, depth):
    """Colour + normal map. depth = how strong the relief is."""
    depth *= N / 1024; occ = np.clip(1 + (height - blur(height, 12)) * 1.6, .45, 1.25)
    save(name, np.dstack([rgb * occ[..., None], np.broadcast_to(smooth, (N, N))]))
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * depth; dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * depth
    n = np.dstack([-dx, -dy, np.ones((N, N))]); n /= np.linalg.norm(n, axis=2, keepdims=True); save(name + "_N", np.dstack([n * .5 + .5, np.ones((N, N))]))
def blur(a, s): k = np.fft.fftfreq(N); return np.real(np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * s) ** 2 * (k[None, :] ** 2 + k[:, None] ** 2))))

# Meadow floor: soil and moss, a quarter of a million short blades, and dry fallen leaves.
size(2048); soil = noise(1.5); moss = np.clip((noise(2.3, 2, 200) - .45) * 4, 0, 1); h = soil * .35; tone = np.zeros((N, N)); n = 230000
x0, y0, a, L, b = rng.random(n) * N, rng.random(n) * N, rng.random(n) * 6.283, rng.uniform(22, 60, n), rng.random(n)
keep = rng.random(n) < .35 + .65 * moss[y0.astype(int), x0.astype(int)]; x0, y0, a, L, b = (q[keep] for q in (x0, y0, a, L, b))
for t in np.linspace(0, 1, 64):
    for o in (0, 1):
        ix, iy = (x0 + np.cos(a + t * .7) * L * t + o).astype(int) % N, (y0 + np.sin(a + t * .7) * L * t).astype(int) % N; z = .35 + .55 * b * np.sin(t * 2.6 + .3)
        np.maximum.at(h, (iy, ix), z); up = z >= h[iy, ix]; tone[iy[up], ix[up]] = b[up] * .7 + t * .3
g = mix((.07, .05, .032), (.17, .125, .08), soil); g = mix(g, np.array((.10, .15, .035)), moss * .75); blade = np.clip((h - .38) * 9, 0, 1)
g = mix(g, mix((.10, .17, .035), (.36, .45, .12), tone), blade); g = mix(g, np.array((.42, .36, .17)), blade * np.clip(tone - .74, 0, 1) * 3)
for i in range(330):
    c, s_ = np.cos(q := rng.random() * 6.283), np.sin(q); l = rng.uniform(26, 52); r_ = int(l * 1.3); gy, gx = np.mgrid[-r_:r_, -r_:r_]; u, v = (gx * c + gy * s_) / l, (-gx * s_ + gy * c) / l
    w = .42 * np.sqrt(np.clip(1 - u ** 2, 0, 1)) * (1 - .35 * u) + .02 * np.sin(u * 40); m = (np.abs(v) < w) & (np.abs(u) < 1); cx, cy = rng.integers(0, N, 2); iy, ix = (cy + gy[m]) % N, (cx + gx[m]) % N
    col = np.array([(.42, .20, .07), (.50, .33, .12), (.27, .15, .075), (.46, .12, .05)][rng.integers(4)]) * rng.uniform(.7, 1.1); vein = np.exp(-(v[m] * 34) ** 2) + .45 * np.exp(-((np.abs(v[m]) * 1.2 - (u[m] * 5 % 1) * .18) * 46) ** 2)
    g[iy, ix] = col * (1 + .3 * vein + .25 * u[m])[:, None]; h[iy, ix] = .95 + .12 * np.abs(v[m]) - .05 * vein
out("Meadow", g * 1.2, h, .22 + .25 * np.clip(h, 0, 1), 5)
size(1024)
# Soil with pebbles.
d, e, c = cells(420); peb = np.clip(1 - d * 34, 0, 1) * (rng.random(420)[c] > .62); f = noise(1.6)
s = mix((.16, .10, .06), (.36, .25, .16), f); s = mix(s, np.array((.42, .39, .35)), np.clip(peb * 2.5, 0, 1) * .8); out("Soil", s, f * .6 + peb * .6, .25, 7)
# Sand.
f, r = noise(1.2, 8), noise(3, 1, 12); out("Sand", mix((.55, .44, .30), (.80, .69, .51), f * .7 + r * .3), f * .25 + r * .5, .2, 5)
size(1024)
# Rock: layers, cracks and lichen.
f, r = noise(1.7), noise(2.0, 1, 300, 1, 2.6); ridge = 1 - np.abs(noise(1.8, 2) * 2 - 1); crack = np.clip((ridge - .93) * 14, 0, 1); hh = f * .6 + r * .5 - crack * .35
c = mix((.20, .19, .18), (.52, .50, .47), norm(hh)); c = mix(c, np.array((.36, .38, .20)), np.clip(noise(2.2) - .62, 0, 1) * 2.2); out("Rock", c, hh, .35, 9)
# Paving stone: grain, mineral specks, pits, hairline cracks, stains and lichen.
size(2048); f, big, mid = noise(1.0, 5), noise(2.4, 1, 40), noise(1.7, 4, 300); speck = noise(.25, 160); pit = np.clip(noise(1.1, 60) - .68, 0, 1) * 4; vein = 1 - np.abs(noise(1.9, 2) * 2 - 1); crack = np.clip((vein - .975) * 40, 0, 1) * np.clip((big - .4) * 4, 0, 1)
c = mix((.27, .255, .235), (.62, .585, .53), np.clip(f * .35 + big * .3 + mid * .45 - .05, 0, 1)); c = mix(c, np.array((.50, .37, .25)), np.clip(noise(2.2, 1, 90) - .55, 0, 1) * 1.4)
c *= (.82 + .36 * speck)[..., None]; c = mix(c, np.array((.82, .80, .76)), np.clip(speck - .8, 0, 1) * 3); c = mix(c, np.array((.09, .08, .07)), np.clip(speck.T - .82, 0, 1) * 3.5); c *= (1 - .55 * np.clip(pit, 0, 1) - .6 * crack)[..., None]
lic = np.clip((noise(1.5, 6, 400) - .66) * 9, 0, 1) * np.clip((noise(2.4, 1, 20) - .5) * 5, 0, 1); c = mix(c, mix((.52, .54, .42), (.70, .60, .26), noise(2, 2, 60)), lic * .75)
out("Paving", c, f * .28 + mid * .5 - pit * .55 - crack * .7 + lic * .16 + speck * .05, .34 + .22 * big - .2 * lic, 5); size(1024)
# Bark: long vertical ridges.
f = 1 - np.abs(noise(1.6, 3, 512, 1, 5) * 2 - 1); g = noise(1.5, 6); hh = f ** 2 * .8 + g * .3; out("Bark", mix((.09, .065, .045), (.36, .28, .21), norm(hh)), hh, .2, 9)
# Planks: 5 boards with grain.
bd = (X * 5) % 1; idx = (X * 5).astype(int); gap = np.clip(1 - np.minimum(bd, 1 - bd) * 45, 0, 1); gr = noise(1.3, 4, 512, 1, 22); tint = rng.random(5)[idx]
w = mix((.24, .145, .08), (.52, .35, .21), gr) * (.75 + .45 * tint[..., None]) * (1 - gap[..., None] * .8); out("Planks", w, gr * .3 - gap * .7, .4, 6)
# Plaster.
f, big = noise(1.4, 6), noise(2.6, 1, 30); out("Plaster", mix((.66, .62, .55), (.88, .85, .79), f * .4 + big * .6), f * .4, .22, 4)
# Clay roof tiles in shifted rows (v runs down the roof).
row = (Y * 8).astype(int); v = (Y * 8) % 1; u = (X * 10 + (row % 2) * .5) % 1; tid = ((X * 10 + (row % 2) * .5).astype(int) % 10) + row * 10
hh = np.sqrt(np.clip(1 - (u * 2 - 1) ** 2, 0, 1)) * .5 + v * .7 + noise(1.4, 8) * .12; tint = rng.random(100)[tid]
c = mix((.34, .13, .07), (.62, .29, .17), np.clip(tint * .7 + noise(1.6) * .4, 0, 1)); out("Tiles", c, hh, .3, 6)
# Brushed, slightly worn metal (grey: the material colours it).
f, w = noise(.7, 10, 512, 14, 1), noise(1.9); out("Metal", mix((.62,) * 3, (.95,) * 3, f * .5 + w * .5), f * .2, .55 + .4 * w, 2)
# Woven cloth (grey).
a, b = np.sin(X * 2 * np.pi * 96), np.sin(Y * 2 * np.pi * 96); wv = np.where(((X * 96).astype(int) + (Y * 96).astype(int)) % 2 == 0, np.abs(a), np.abs(b)); f = noise(1.8)
out("Cloth", mix((.55,) * 3, (.95,) * 3, wv * .5 + f * .5), wv * .25 + f * .8, .25, 4)
# Ripples.
f = noise(2.3, 2, 60); out("Ripples", np.dstack([f] * 3), f, 1, 26)

# Foliage cards: leaves or needles on twigs, with opacity.
def card(name, needles):
    M = 1024; yy, xx = np.mgrid[0:M, 0:M] / M; img = np.zeros((M, M, 4)); img[..., :3] = (.12, .2, .05) if not needles else (.07, .13, .06)
    def stroke(p, q, w, col):
        d = q - p; L2 = d @ d; lo, hi = (np.minimum(p, q) - w * 2) * M, (np.maximum(p, q) + w * 2) * M; x0_, y0_ = np.clip(lo, 0, M - 1).astype(int); x1, y1 = np.clip(hi, 1, M).astype(int) + 1
        sx, sy = xx[y0_:y1, x0_:x1], yy[y0_:y1, x0_:x1]; t = ((sx - p[0]) * d[0] + (sy - p[1]) * d[1]) / L2; s = ((sx - p[0]) * d[1] - (sy - p[1]) * d[0]) / np.sqrt(L2); return (slice(y0_, y1), slice(x0_, x1)), t, s, w, col
    def paint(reg, mask, rgb): img[reg][mask] = np.concatenate([rgb[mask], np.ones((mask.sum(), 1))], 1)
    root = np.array((.5, .02)); twigs = []
    for i in range(9 if not needles else 13):
        k = i / (8 if not needles else 12); s0 = root + (0, .1 + .72 * k) if i else root; ang = (0 if i == 0 else (1 if i % 2 else -1) * (1.05 - .35 * k)); L_ = .93 if i == 0 else .46 * (1 - .62 * k)
        twigs.append((s0, s0 + L_ * np.array((np.sin(ang), np.cos(ang)))))
    for p, q in twigs:
        reg, t, s, w, _ = stroke(p, q, .006, None); m = (np.abs(s) < w * (1.1 - t)) & (t > 0) & (t < 1); paint(reg, m, np.broadcast_to((.16, .11, .07), (*m.shape, 3)))
    items = []
    for p, q in twigs:
        L_ = np.linalg.norm(q - p); d = (q - p) / L_; cnt = int(L_ * (30 if not needles else 150))
        for j in range(cnt):
            t = (j + rng.random()) / cnt; side = 1 if j % 2 else -1; an = np.arctan2(d[0], d[1]) + side * rng.uniform(.5, 1.1) * (1 - .5 * t); l = rng.uniform(.085, .125) if not needles else rng.uniform(.035, .06)
            items.append((p + d * L_ * t, an, l, rng.random()))
    rng.shuffle(items)
    for p, an, l, b in items:
        p = np.asarray(p, float); an, l, b = float(an), float(l), float(b); q = p + l * np.array((np.sin(an), np.cos(an))); reg, t, s, w, _ = stroke(p, q, l * .36 if not needles else .0028, None)
        wid = w * (np.sin(np.clip(t, 0, 1) ** .8 * np.pi) if not needles else np.clip(1.2 - t, 0, 1)); m = (np.abs(s) < wid) & (t > 0) & (t < 1)
        base = np.array((.17, .29, .06)) * (1 - b) + np.array((.33, .45, .11)) * b if not needles else np.array((.07, .15, .07)) * (1 - b) + np.array((.17, .28, .12)) * b
        vein = np.exp(-(s / (l * .018)) ** 2) * .35 if not needles else 0; fold = 1 + .16 * np.sign(s) if not needles else 1; rib = .07 * np.sin((t * 9 + np.abs(s) / l * 7) * 6.283) if not needles else 0
        paint(reg, m, np.clip(base * (np.broadcast_to(fold + vein + rib, t.shape)[..., None] * (.75 + .35 * np.clip(t, 0, 1))[..., None]), 0, 1))
    save(name, img)
card("Leaves", False); card("Needles", True)
def fern():
    """One arching frond: leaflets on side ribs that get shorter to the tip."""
    M = 1024; img = np.zeros((M, M, 4)); img[..., :3] = (.10, .19, .05); yy, xx = np.mgrid[0:M, 0:M] / M
    rib = np.abs(xx - .5) < .006 * (1.15 - yy); img[rib] = (.22, .26, .10, 1)
    for i in range(30):
        k = i / 30; y = .1 + .86 * k; L = .44 * np.sin(np.pi * (k * .78 + .2)) * (1 - k * .55)
        for sd in (-1, 1):
            u = (xx - .5) * sd / L; v = yy - y - .16 * L * u - .1 * L * u ** 2; w = .017 * (1 - .5 * k) * np.clip(1 - u, 0, 1) ** .6 * (1 + .55 * np.sin(u * L * 330)); m = (u > 0) & (u < 1) & (np.abs(v) < w)
            t = rng.random() * .5; col = np.array((.15, .28, .07)) * (1 - t) + np.array((.30, .43, .12)) * t; img[m] = np.concatenate([col * (.8 + .35 * u[m] + .5 * np.exp(-(v[m] * 500) ** 2))[:, None], np.ones((m.sum(), 1))], 1)
    save("FernLeaves", img)
fern()

# ---------- the fun style: soft, clean materials with fine detail ----------
# Satin: almost flat grain, so that plastic, paint and stone do not look computer-smooth.
f, g = noise(.8, 24), noise(1.9, 2, 60); out("Satin", mix((.93,) * 3, (1.0,) * 3, f * .45 + g * .55), f * .10 + g * .05, .86 + .14 * g, 3)
# Path: small rounded hexagon stones, each with its own shade.
R = 12; q = np.array([(i + .5 * (j % 2), j) for j in range(14) for i in range(R)], float); q = q / (R, 14); best = np.full((N, N), 9.0); second = best.copy(); ident = np.zeros((N, N), int)
for i, (px, py) in enumerate(q):
    dx = (X - px + .5) % 1 - .5; dy = (Y - py + .5) % 1 - .5; dx, dy = np.abs(dx * R), np.abs(dy * R); d = np.maximum(dx, dx * .5 + dy * .866)
    near = d < best; second = np.where(near, best, np.minimum(second, d)); ident = np.where(near, i, ident); best = np.where(near, d, best)
edge = np.clip((second - best) * 5.5, 0, 1); dome = 1 - (1 - edge) ** 2.4; tint = rng.random(len(q))[ident]; g = noise(1.5, 5)
c = mix((.80, .80, .82), (1.0, 1.0, 1.0), np.clip(tint * .75 + g * .25, 0, 1)); warm = rng.random(len(q))[ident] > .86; c = np.where(warm[..., None], c * (1.0, .86, .70), c); c = c * (.50 + .50 * np.clip(edge * 3, 0, 1))[..., None]
out("Hex", c, dome * .9 + g * .06, .62 + .38 * dome, 10)
# Lawn: short soft tufts.
h = noise(1.9) * .3; tone = np.zeros((N, N)); n = 90000; x0, y0, a, L, b = rng.random(n) * N, rng.random(n) * N, rng.random(n) * 6.283, rng.uniform(7, 16, n), rng.random(n)
for t in np.linspace(0, 1, 18):
    for o in (0, 1):
        ix, iy = (x0 + np.cos(a) * L * t + o).astype(int) % N, (y0 + np.sin(a) * L * t).astype(int) % N; z = .3 + .5 * b * np.sin(t * 2.4 + .4); np.maximum.at(h, (iy, ix), z); up = z >= h[iy, ix]; tone[iy[up], ix[up]] = .5 * b[up] + .5 * t
out("Lawn", mix((.62, .70, .55), (1.0, 1.0, .82), blur(tone, 1.0)), blur(h, 1.2), .5, 5)
# Smooth cartoon wood: flowing growth lines.
u = X * 6 + 1.6 * (noise(2.6, 1, 12, 1, 5) - .5) * 4; ln = .5 + .5 * np.cos(u * 6.283 * 2); f = noise(1.2, 8, 512, 1, 16); out("Grain", mix((.70, .64, .60), (1.0, 1.0, 1.0), ln ** .6 * .7 + f * .3), ln * .25 + f * .12, .7 + .3 * ln, 4)
# Knitted wool: columns of V stitches.
C = 24; cx = (X * C) % 1; cy = (Y * C * 1.0 + np.abs(cx - .5) * 1.1) % 1; st = np.sqrt(np.clip(1 - ((np.abs(cx - .5) - .25) * 4.2) ** 2, 0, 1)) * np.sqrt(np.clip(1 - ((cy - .5) * 2.1) ** 2, 0, 1)); f = noise(.9, 40)
out("Knit", mix((.45,) * 3, (1.0,) * 3, st * .85 + f * .15), st * .8 + f * .15, .25, 5)
print("TEXTURES done")
