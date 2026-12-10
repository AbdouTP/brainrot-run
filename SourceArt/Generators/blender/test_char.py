import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy
import render as R
import rig
from characters import BUILDERS, COMMON_KEYS
from game_data import CHARACTERS, COMMON_SLOTS

ids = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["pomodoro"]
out = os.path.join(os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..")), "SourceArt", "Previews")
os.makedirs(out, exist_ok=True)
for cid in ids:
    R.reset()
    cdata = next(c for c in CHARACTERS if c["id"] == cid)
    b, joints = BUILDERS[cid]("CH_" + cid)
    colors = dict(COMMON_SLOTS)
    colors.update(cdata["skins"][0]["colors"])
    pal = [colors.get(k, "#FF00FF") for k in b.keys]
    obj = b.build("M_Char_" + cid)
    img = R.make_palette_image("pal_" + cid, pal)
    R.preview_material(obj, img)
    j = rig.default_joints(); j.update(joints)
    r = rig.create_armature(cid, j)
    rig.skin(obj, r)
    rig.build_animations(r)
    R.setup_render((400, 400), 16, False, world=(0.75, 0.85, 1.0))
    R.add_lights()
    R.camera((2.2, -3.6, 1.6), (0, 0, 0.8), 50)
    pose = sys.argv[-1] if False else None
    for act, frame in (("Idle", 1), ("Run", 1), ("Jump", 11), ("Slide", 1)):
        r.animation_data.action = bpy.data.actions[act]
        bpy.context.scene.frame_set(frame)
        R.render(f"{out}/{cid}_{act}.png")
    print("TRIS", cid, sum(len(p.vertices) - 2 for p in obj.data.polygons))
