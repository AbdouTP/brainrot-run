"""Armature creation, skinning and keyframed animations for the characters."""
import math
import bpy
from mathutils import Vector, Matrix, Euler

FPS = 30


def default_joints():
    return {
        "hip_z": 0.55, "hip_x": 0.15, "ankle_z": 0.10,
        "shoulder": (0.34, 0.92), "hand": (0.58, 0.62),
        "head_z": 1.15, "top_z": 1.5,
    }


def create_armature(name, j):
    arm = bpy.data.armatures.new(name + "_Armature")
    obj = bpy.data.objects.new("Rig", arm)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.edit_bones

    def bone(n, head, tail, parent=None):
        b = eb.new(n)
        b.head = Vector(head)
        b.tail = Vector(tail)
        b.roll = 0.0
        if parent:
            b.parent = eb[parent]
            b.use_connect = False
        return b

    hz = j["hip_z"]
    bone("Root", (0, 0, 0), (0, 0, 0.25))
    bone("Hips", (0, 0, hz), (0, 0, hz + 0.2), "Root")
    bone("Body", (0, 0, hz + 0.2), (0, 0, j["head_z"]), "Hips")
    bone("Head", (0, 0, j["head_z"]), (0, 0, j["top_z"]), "Body")
    sx, sz = j["shoulder"]
    hx, hzz = j["hand"]
    bone("Arm.L", (sx, 0, sz), (hx, -0.02, hzz), "Body")
    bone("Arm.R", (-sx, 0, sz), (-hx, -0.02, hzz), "Body")
    bone("Leg.L", (j["hip_x"], 0, hz), (j["hip_x"], -0.02, j["ankle_z"]), "Hips")
    bone("Leg.R", (-j["hip_x"], 0, hz), (-j["hip_x"], -0.02, j["ankle_z"]), "Hips")
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.select_set(False)
    return obj


def skin(mesh_obj, rig_obj):
    mesh_obj.parent = rig_obj
    mod = mesh_obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = rig_obj
    mod.use_vertex_groups = True


# --------------------------------------------------------------- posing
def _local_rot(pb, rot_deg):
    m3 = pb.bone.matrix_local.to_3x3()
    r = Euler([math.radians(a) for a in rot_deg], 'XYZ').to_matrix()
    return (m3.inverted() @ r @ m3).to_quaternion()


def _local_loc(pb, loc):
    m3 = pb.bone.matrix_local.to_3x3()
    return m3.inverted() @ Vector(loc)


def key(rig, frame, pose):
    """pose: {bone: {'r': (x,y,z) deg, 'l': (x,y,z), 's': (x,y,z)}} in armature space."""
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        p = pose.get(pb.name, {})
        pb.rotation_quaternion = _local_rot(pb, p.get('r', (0, 0, 0)))
        pb.location = _local_loc(pb, p.get('l', (0, 0, 0)))
        s = p.get('s', (1, 1, 1))
        # scale is expressed in bone-local axes; convert X/Y/Z(arm) -> X/Z/Y-ish by matrix
        m3 = pb.bone.matrix_local.to_3x3()
        sv = m3.inverted() @ Vector(s)
        pb.scale = (abs(sv.x), abs(sv.y), abs(sv.z))
        pb.keyframe_insert("rotation_quaternion", frame=frame)
        pb.keyframe_insert("location", frame=frame)
        pb.keyframe_insert("scale", frame=frame)


def make_action(rig, name, frames):
    """frames: list of (frame, pose)."""
    if rig.animation_data is None:
        rig.animation_data_create()
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data.action = act
    for f, pose in frames:
        key(rig, f, pose)
    # make interpolation smooth but keep loop ends consistent
    return act


def mirror(p):
    """Utility: swap L/R and mirror rotations for symmetrical poses."""
    out = {}
    for k, v in p.items():
        nk = k.replace('.L', '.TMP').replace('.R', '.L').replace('.TMP', '.R')
        nv = dict(v)
        if 'r' in v:
            x, y, z = v['r']
            nv['r'] = (x, -y, -z)
        if 'l' in v:
            x, y, z = v['l']
            nv['l'] = (-x, y, z)
        out[nk] = nv
    return out


def build_animations(rig, style=None):
    """Create Idle, Run, Jump, Slide, Hit, Dance actions. style tweaks amplitudes."""
    st = {"arm_swing": 45, "leg_swing": 45, "lean": 12, "bob": 0.06, "slide_raise": 0.22}
    if style:
        st.update(style)
    a, l, lean, bob = st["arm_swing"], st["leg_swing"], st["lean"], st["bob"]
    acts = {}
    _make = make_action

    def make_action_local(rig_, name, frames):
        acts[name] = _make(rig_, name, frames)
        return acts[name]

    # ---------------- Idle (loop 1..61)
    i1 = {"Hips": {'s': (1.02, 1.02, 0.98)}, "Arm.L": {'r': (0, -6, 0)}, "Arm.R": {'r': (0, 6, 0)},
          "Head": {'r': (0, 0, 3)}}
    i2 = {"Hips": {'s': (0.985, 0.985, 1.03), 'l': (0, 0, 0.02)}, "Arm.L": {'r': (4, -14, 0)},
          "Arm.R": {'r': (4, 14, 0)}, "Head": {'r': (-5, 0, -4)}, "Body": {'r': (0, 3, 0)}}
    i3 = {"Hips": {'s': (1.0, 1.0, 1.0), 'l': (0, 0, 0.01)}, "Arm.L": {'r': (-2, -8, 0)},
          "Arm.R": {'r': (-2, 8, 0)}, "Head": {'r': (2, 0, 6)}, "Body": {'r': (0, -3, 0)}}
    make_action_local(rig, "Idle", [(1, i1), (21, i2), (41, i3), (61, i1)])

    # ---------------- Run (loop 1..21)
    def run_pose(phase):
        s = math.sin(phase)
        up = abs(math.cos(phase))
        return {
            "Root": {'l': (0, 0, bob * up)},
            "Hips": {'r': (0, 0, 8 * s)},
            "Body": {'r': (lean, 0, -10 * s)},
            "Head": {'r': (-lean * 0.6, 0, 6 * s)},
            "Leg.L": {'r': (-l * s, 0, 0)},
            "Leg.R": {'r': (l * s, 0, 0)},
            "Arm.L": {'r': (a * s, -10, 0)},
            "Arm.R": {'r': (-a * s, 10, 0)},
        }
    run_frames = []
    for k in range(5):
        run_frames.append((1 + k * 5, run_pose(math.pi / 2 + k * math.pi / 2)))
    make_action_local(rig, "Run", run_frames)

    # ---------------- Jump (1..25, one shot)
    j1 = {"Hips": {'s': (1.12, 1.12, 0.82), 'l': (0, 0, -0.04)}, "Arm.L": {'r': (35, -10, 0)},
          "Arm.R": {'r': (35, 10, 0)}, "Body": {'r': (15, 0, 0)}}
    j2 = {"Hips": {'s': (0.9, 0.9, 1.15)}, "Arm.L": {'r': (0, -150, 0)}, "Arm.R": {'r': (0, 150, 0)},
          "Leg.L": {'r': (25, 0, 0)}, "Leg.R": {'r': (15, 0, 0)}, "Body": {'r': (-8, 0, 0)}}
    j3 = {"Leg.L": {'r': (-65, 0, 0)}, "Leg.R": {'r': (-40, 0, 0)}, "Body": {'r': (14, 0, 0)},
          "Arm.L": {'r': (0, -115, 0)}, "Arm.R": {'r': (0, 115, 0)}, "Head": {'r': (-10, 0, 0)}}
    j4 = {"Leg.L": {'r': (-45, 0, 0)}, "Leg.R": {'r': (-60, 0, 0)}, "Body": {'r': (10, 0, 6)},
          "Arm.L": {'r': (0, -95, 0)}, "Arm.R": {'r': (0, 125, 0)}, "Head": {'r': (-6, 0, -6)}}
    j5 = {"Leg.L": {'r': (-12, 0, 0)}, "Leg.R": {'r': (8, 0, 0)}, "Body": {'r': (6, 0, 0)},
          "Arm.L": {'r': (0, -45, 0)}, "Arm.R": {'r': (0, 45, 0)}, "Hips": {'s': (1.04, 1.04, 0.96)}}
    make_action_local(rig, "Jump", [(1, j1), (5, j2), (11, j3), (18, j4), (25, j5)])

    # ---------------- Slide (loop 1..21)
    sr = st["slide_raise"]
    s1 = {"Root": {'r': (-72, 0, 0), 'l': (0, -0.45, sr)}, "Leg.L": {'r': (-10, 0, 0)},
          "Leg.R": {'r': (18, 0, 0)}, "Arm.L": {'r': (-20, -70, 0)}, "Arm.R": {'r': (-20, 70, 0)},
          "Head": {'r': (35, 0, 0)}, "Body": {'r': (8, 0, 0)}}
    s2 = {"Root": {'r': (-70, 0, 0), 'l': (0, -0.45, sr + 0.02)}, "Leg.L": {'r': (-4, 0, 0)},
          "Leg.R": {'r': (12, 0, 0)}, "Arm.L": {'r': (-10, -80, 0)}, "Arm.R": {'r': (-10, 80, 0)},
          "Head": {'r': (38, 0, 4)}, "Body": {'r': (8, 0, 0)}}
    make_action_local(rig, "Slide", [(1, s1), (11, s2), (21, s1)])

    # ---------------- Hit (1..31, one shot)
    h1 = {}
    h2 = {"Root": {'r': (-22, 0, 0)}, "Head": {'r': (-15, 0, 30)}, "Hips": {'s': (1.18, 1.18, 0.82)},
          "Arm.L": {'r': (0, -110, 0)}, "Arm.R": {'r': (0, 110, 0)}, "Leg.L": {'r': (-30, 0, 0)}}
    h3 = {"Root": {'r': (-62, 0, 0), 'l': (0, 0.2, 0.3)}, "Head": {'r': (-20, 0, -25)},
          "Arm.L": {'r': (20, -150, 0)}, "Arm.R": {'r': (20, 150, 0)}, "Leg.L": {'r': (-50, 0, 0)},
          "Leg.R": {'r': (10, 0, 0)}}
    h4 = {"Root": {'r': (-88, 0, 0), 'l': (0, 0.45, 0.24)}, "Head": {'r': (10, 0, 20)},
          "Arm.L": {'r': (0, -85, 0)}, "Arm.R": {'r': (0, 85, 0)}, "Leg.L": {'r': (-25, 0, 0)},
          "Leg.R": {'r': (-15, 0, 0)}}
    h5 = {"Root": {'r': (-90, 0, 0), 'l': (0, 0.45, 0.22)}, "Head": {'r': (10, 0, -20)},
          "Arm.L": {'r': (0, -80, 0)}, "Arm.R": {'r': (0, 80, 0)}, "Leg.L": {'r': (-20, 0, 0)},
          "Leg.R": {'r': (-20, 0, 0)}}
    make_action_local(rig, "Hit", [(1, h1), (5, h2), (12, h3), (20, h4), (31, h5)])

    # ---------------- Dance (loop 1..41)
    d1 = {"Arm.L": {'r': (0, -150, 0)}, "Arm.R": {'r': (0, 150, 0)}}
    d2 = {"Body": {'r': (0, 14, 0)}, "Arm.L": {'r': (0, -120, 20)}, "Arm.R": {'r': (0, 165, 0)},
          "Leg.L": {'r': (-30, 0, 0)}, "Root": {'l': (0, 0, 0.09)}, "Head": {'r': (0, 12, 0)}}
    d3 = {"Arm.L": {'r': (0, -160, 0)}, "Arm.R": {'r': (0, 160, 0)}, "Hips": {'s': (1.06, 1.06, 0.94)}}
    d4 = {"Body": {'r': (0, -14, 0)}, "Arm.L": {'r': (0, -165, 0)}, "Arm.R": {'r': (0, 120, -20)},
          "Leg.R": {'r': (-30, 0, 0)}, "Root": {'l': (0, 0, 0.09)}, "Head": {'r': (0, -12, 0)}}
    make_action_local(rig, "Dance", [(1, d1), (11, d2), (21, d3), (31, d4), (41, d1)])

    rig.animation_data.action = acts["Idle"]
    return acts


def export_fbx(path, objects, animated):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    kwargs = dict(
        filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        use_mesh_modifiers=not animated, mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False,
        primary_bone_axis='Y', secondary_bone_axis='X', armature_nodetype='NULL',
        path_mode='STRIP', embed_textures=False,
    )
    if animated:
        kwargs.update(bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                      bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True,
                      bake_anim_step=1.0, bake_anim_simplify_factor=0.0, bake_space_transform=False)
    else:
        kwargs.update(bake_anim=False, bake_space_transform=True)
    bpy.ops.export_scene.fbx(**kwargs)
