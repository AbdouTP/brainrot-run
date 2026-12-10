"""Build every 3D asset of BRAINROT RUN: FBX models, palette textures and renders.

Usage: python run_bpy.py build_all.py -- [chars] [props] [icons] [preview]
"""
import sys
import os
import math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.dirname(HERE))
import bpy
from mathutils import Vector
import render as R
import rig
import props as P
from characters import BUILDERS
from game_data import CHARACTERS, COMMON_SLOTS, PROP_PALETTE

PROJ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
MODELS = PROJ + "/Assets/Resources/Models"
TEX = PROJ + "/Assets/Art/Textures"
UI = PROJ + "/Assets/UI/Resources/UI"
WORK = os.path.join(os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..")), "SourceArt", "Renders")
os.makedirs(WORK, exist_ok=True)

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["chars", "props", "icons"]


def char_palette(cid, skin_idx, keys):
    c = next(x for x in CHARACTERS if x["id"] == cid)
    colors = dict(COMMON_SLOTS)
    colors.update(c["skins"][skin_idx]["colors"])
    return [colors.get(k, "#FF00FF") for k in keys]


def build_character(cid):
    b, joints = BUILDERS[cid]("CH_" + cid)
    obj = b.build("M_Char_" + cid)
    j = rig.default_joints()
    j.update(joints)
    r = rig.create_armature(cid, j)
    rig.skin(obj, r)
    acts = rig.build_animations(r)
    build_character.acts = acts
    return b, obj, r


# ------------------------------------------------------------------ characters
def do_chars():
    os.makedirs(MODELS + "/Characters", exist_ok=True)
    os.makedirs(TEX + "/Characters", exist_ok=True)
    layout = {}
    for c in CHARACTERS:
        cid = c["id"]
        R.reset()
        b, obj, r = build_character(cid)
        layout[cid] = list(b.keys)
        for si, skin in enumerate(c["skins"]):
            R.make_palette_image(f"T_{cid}_{skin['id']}", char_palette(cid, si, b.keys),
                                 f"{TEX}/Characters/T_Char_{cid}_{skin['id']}.png")
        r.animation_data.action = build_character.acts["Idle"]
        bpy.context.scene.frame_set(1)
        rig.export_fbx(f"{MODELS}/Characters/CH_{cid}.fbx", [r, obj], animated=True)
        print("EXPORTED", cid, len(obj.data.polygons))
    with open(WORK + "/char_layout.txt", "w") as f:
        for k, v in layout.items():
            f.write(k + ":" + ",".join(v) + "\n")


# ------------------------------------------------------------------ props
def do_props(preview=False):
    R.reset()
    os.makedirs(TEX + "/Props", exist_ok=True)
    pal_img = R.make_palette_image("T_Props_Palette", PROP_PALETTE, f"{TEX}/Props/T_Props_Palette.png")
    for rel_name, fn in P.PROPS.items():
        R.reset()
        name = os.path.basename(rel_name)
        b = fn(name)
        obj = b.build("M_Props")
        os.makedirs(os.path.dirname(f"{MODELS}/{rel_name}.fbx"), exist_ok=True)
        rig.export_fbx(f"{MODELS}/{rel_name}.fbx", [obj], animated=False)
        dims = obj.dimensions
        print("PROP", rel_name, len(obj.data.polygons), "dims %.2f %.2f %.2f" % (dims.x, dims.y, dims.z))
        if preview:
            img = R.make_palette_image("pal", PROP_PALETTE)
            R.preview_material(obj, img)
            R.setup_render((220, 220), 8, False, world=(0.8, 0.86, 0.95))
            R.add_lights()
            size = max(dims.x, dims.y, dims.z)
            ctr = Vector((0, 0, dims.z / 2))
            R.camera(ctr + Vector((1.0, -1.6, 0.8)).normalized() * size * 2.3, ctr, 50)
            R.render(f"{WORK}/prev_{name}.png")
    R.reset()
    obj = P.road_segment("env_road")
    rig.export_fbx(f"{MODELS}/Environment/env_road.fbx", [obj], animated=False)
    print("ROAD exported")


# ------------------------------------------------------------------ icons / renders
def do_icons():
    os.makedirs(UI + "/Characters", exist_ok=True)
    for c in CHARACTERS:
        cid = c["id"]
        for si, skin in enumerate(c["skins"]):
            R.reset()
            b, obj, r = build_character(cid)
            img = R.make_palette_image("pal", char_palette(cid, si, b.keys))
            R.preview_material(obj, img, rough=0.45)
            r.animation_data.action = build_character.acts["Idle"]
            bpy.context.scene.frame_set(21)
            R.setup_render((512, 512), 24, True)
            R.add_lights(3.2, 1.4, 2.5)
            R.camera((1.6, -4.2, 1.35), (0, 0, 0.82), 52)
            R.render(f"{WORK}/char_{cid}_{skin['id']}.png")
            if si == 0:
                # action shot for marketing (run pose)
                r.animation_data.action = build_character.acts["Run"]
                bpy.context.scene.frame_set(1)
                R.camera((2.0, -4.0, 1.3), (0, 0, 0.8), 50)
                R.render(f"{WORK}/run_{cid}.png")
                r.animation_data.action = build_character.acts["Jump"]
                bpy.context.scene.frame_set(11)
                R.render(f"{WORK}/jump_{cid}.png")
    # pickups & shop icons
    for rel_name in ["Pickups/coin", "Pickups/pu_magnet", "Pickups/pu_shield", "Pickups/pu_turbo",
                     "Pickups/pu_multiplier", "Props/chest", "Props/coin_pile", "Props/gift_box"]:
        R.reset()
        name = os.path.basename(rel_name)
        b = P.PROPS[rel_name](name)
        obj = b.build("M_Props")
        img = R.make_palette_image("pal", PROP_PALETTE)
        R.preview_material(obj, img, rough=0.3)
        dims = obj.dimensions
        bb = [obj.matrix_world @ Vector(v) for v in obj.bound_box]
        ctr = sum(bb, Vector()) / 8
        size = max(dims.x, dims.y, dims.z)
        R.setup_render((512, 512), 24, True)
        R.add_lights(3.2, 1.4, 2.5)
        tilt = 0.25 if name.startswith("pu_") or name == "coin" else 0.7
        R.camera(ctr + Vector((0.55, -1.6, tilt)).normalized() * size * 2.6, ctr, 50)
        R.render(f"{WORK}/icon_{name}.png")
    do_lineup()


def do_lineup():
    # character lineup for key art (all 8, run/jump poses)
    R.reset()
    rigs = []
    order = ["melanzana", "toasterino", "gattino", "pomodoro", "bananito", "pinguino", "baguettino", "ananas"]
    xs = [-5.25, -3.75, -2.25, -0.75, 0.75, 2.25, 3.75, 5.25]
    for k, cid in enumerate(order):
        b, obj, r = build_character(cid)
        img = R.make_palette_image("pal_" + cid, char_palette(cid, 0, b.keys))
        R.preview_material(obj, img, rough=0.45)
        r.location = (xs[k], 0.4 * abs(xs[k]) * 0.3, 0)
        r.rotation_euler = (0, 0, math.radians(-xs[k] * 4))
        act = "Run" if k % 2 == 0 else "Jump"
        r.animation_data.action = build_character.acts[act]
        rigs.append((r, act))
    bpy.context.scene.frame_set(11)
    R.setup_render((1920, 820), 32, True)
    R.add_lights(3.2, 1.4, 2.5)
    R.camera((0, -15.5, 1.7), (0, 0, 0.9), 50)
    R.render(f"{WORK}/lineup.png")


if "props" in args or "preview" in args:
    do_props(preview="preview" in args)
if "chars" in args:
    do_chars()
if "icons" in args:
    do_icons()
elif "lineup" in args:
    do_lineup()
print("DONE", args)
