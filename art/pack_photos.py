"""Packs the Poly Haven photos (art/photos) for the realistic style: colour with smoothness in alpha, and a normal map.
Run after make_textures.py, it replaces five of its textures: blender -b --factory-startup -P art/pack_photos.py -- <out dir>"""
import bpy, os, sys
import numpy as np
OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1]); HERE = os.path.dirname(os.path.abspath(__file__))
# name: (photo, average brightness the materials in Look.cs expect)
PHOTOS = {"Meadow": ("leafy_grass", .30), "Rock": ("mossy_rock", .36), "Paving": ("cobblestone_floor_04", .40), "Planks": ("weathered_brown_planks", .36), "Bark": ("bark_brown_02", .21)}

def load(name):
    im = bpy.data.images.load(os.path.join(HERE, "photos", name + ".jpg")); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)[..., :3]
def save(name, rgb, alpha):
    h, w = rgb.shape[:2]; im = bpy.data.images.new(name, w, h, alpha=True); im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.dstack([np.clip(rgb, 0, 1), np.broadcast_to(alpha, (h, w))]).astype(np.float32).ravel()); im.filepath_raw = os.path.join(OUT, name + ".png"); im.file_format = "PNG"; im.save()

for name, (photo, bright) in PHOTOS.items():
    c, r, n = load(photo + "_Diffuse"), load(photo + "_Rough")[..., 0], load(photo + "_nor_gl")
    if name == "Planks": c, r, n = c.swapaxes(0, 1), r.T, n.swapaxes(0, 1)[..., [1, 0, 2]]     # boards stand upright, like the doors and beams need
    save(name, c * bright / c.mean(), 1 - r); save(name + "_N", n, 1)
