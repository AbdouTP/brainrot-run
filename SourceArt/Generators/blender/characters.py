"""The 8 original BRAINROT RUN characters, built procedurally (facing -Y, Z up)."""
import math
from bmlib import (lathe, sphere, ellipsoid, cylinder, capsule, torus, box, cone, sweep, prism,
                   xform, bend_z, Builder)

COMMON_KEYS = ["eye_white", "pupil", "shine", "mouth", "tongue", "glove", "teeth", "brow"]


def profile_radius(profile, z):
    for (r0, z0), (r1, z1) in zip(profile[:-1], profile[1:]):
        if z0 <= z <= z1 and z1 > z0:
            t = (z - z0) / (z1 - z0)
            return r0 + (r1 - r0) * t
    return 0.0


def surf_y(profile, x, z, sy=1.0, out=0.0):
    r = profile_radius(profile, z)
    if r <= abs(x):
        return -0.01
    return -math.sqrt(r * r - x * x) * sy - out


# ------------------------------------------------------------ face parts
def eyes(b, x, z, y, size=0.11, bone="Body", look=(0.0, 0.0), squash=1.0, tilt=0.0):
    for side in (1, -1):
        ex = side * x
        b.add(xform(ellipsoid(size, size * 0.55, size * 1.15 * squash, 16, 10), (ex, y, z), (0, side * tilt, 0)),
              "eye_white", bone)
        px = ex + look[0] * size
        pz = z + look[1] * size - size * 0.05
        b.add(xform(ellipsoid(size * 0.52, size * 0.3, size * 0.62 * squash, 12, 8), (px, y - size * 0.42, pz)),
              "pupil", bone)
        b.add(xform(sphere(size * 0.16, 8, 6), (px + size * 0.17, y - size * 0.62, pz + size * 0.22)),
              "shine", bone)


def brows(b, x, z, y, length=0.1, angle=12, thick=0.025, bone="Body", key="brow"):
    for side in (1, -1):
        b.add(xform(box(length, thick * 1.2, thick, bevel=thick * 0.4, bevel_seg=1), (side * x, y, z),
                    (0, side * angle, 0)), key, bone, smooth=False)


def open_mouth(b, z, y, w=0.11, h=0.09, bone="Body", teeth=True, tongue=True, depth=0.06):
    pts = [(w * math.cos(a), h * math.sin(a)) for a in [math.pi + math.pi * i / 12 for i in range(13)]]
    b.add(xform(prism(pts, depth), (0, y + depth * 0.5, z), (90, 0, 0)), "mouth", bone, grad=False)
    if teeth:
        b.add(xform(box(w * 1.2, 0.02, h * 0.28, bevel=0.008, bevel_seg=1), (0, y - depth * 0.55, z - h * 0.12)),
              "teeth", bone, smooth=False)
    if tongue:
        b.add(xform(ellipsoid(w * 0.5, 0.025, h * 0.32, 10, 6), (0, y - depth * 0.45, z - h * 0.7)), "tongue", bone)


def smile(b, z, y, w=0.09, thick=0.018, bone="Body", frown=False):
    b.add(xform(torus(w, thick, 14, 6, math.pi), (0, y, z), (90 if frown else -90, 0, 0)), "mouth", bone)


# ------------------------------------------------------------ limbs
def arm(b, side, shoulder, hand, limb="limb", r=0.045, glove="glove", bone_prefix="Arm"):
    sx, sz = shoulder
    hx, hz = hand
    s = (side * sx, 0.0, sz)
    h = (side * hx, -0.04, hz)
    m = ((s[0] + h[0]) / 2 + side * 0.04, -0.04, (s[2] + h[2]) / 2 + 0.02)
    bone = f"{bone_prefix}.{'L' if side > 0 else 'R'}"
    b.add(sweep([s, m, h], [r, r * 0.95, r * 0.9], 10), limb, bone)
    if glove:
        b.add(xform(sphere(r * 2.1, 14, 10), (h[0] + side * 0.015, h[1], h[2] - r * 0.6)), glove, bone)
        b.add(xform(ellipsoid(r * 0.9, r * 0.9, r * 1.3, 10, 6), (h[0] - side * r * 0.9, h[1] - r * 1.4, h[2] - r * 0.1),
                    (0, side * 30, 0)), glove, bone)
        b.add(xform(torus(r * 1.55, r * 0.5, 12, 6), (h[0] * 0.98, h[1], h[2] + r * 0.9), (0, side * 20, 0)), glove, bone)


def leg(b, side, hip_x, hip_z, ankle_z=0.12, limb="limb", r=0.05, shoe="shoe", accent="shoe_accent",
        shoe_scale=1.0, sock=True):
    x = side * hip_x
    bone = f"Leg.{'L' if side > 0 else 'R'}"
    b.add(sweep([(x, 0, hip_z), (x * 1.02, -0.01, (hip_z + ankle_z) / 2), (x * 1.05, -0.02, ankle_z)], r, 10),
          limb, bone)
    if sock:
        b.add(xform(torus(r * 1.2, r * 0.45, 12, 6), (x * 1.05, -0.02, ankle_z + 0.02)), "glove", bone)
    k = shoe_scale
    b.add(xform(ellipsoid(0.105 * k, 0.17 * k, 0.085 * k, 16, 10), (x * 1.05, -0.07 * k, 0.085 * k)), shoe, bone)
    b.add(xform(ellipsoid(0.11 * k, 0.18 * k, 0.035 * k, 16, 6), (x * 1.05, -0.075 * k, 0.03 * k)), accent, bone)
    b.add(xform(ellipsoid(0.06 * k, 0.07 * k, 0.03 * k, 10, 6), (x * 1.05, -0.17 * k, 0.12 * k), (30, 0, 0)), accent, bone)


# ======================================================================== CHARACTERS
def build_pomodoro(name):
    keys = COMMON_KEYS + ["body", "body_dark", "leaf", "leaf_dark", "limb", "shoe", "shoe_accent", "accent", "accent2"]
    b = Builder(name, keys)
    prof = [(0, 0.52), (0.2, 0.555), (0.35, 0.66), (0.445, 0.85), (0.435, 1.0), (0.37, 1.12),
            (0.2, 1.21), (0.08, 1.2), (0, 1.17)]
    b.add(xform(lathe(prof, 32), scale=(1, 0.95, 1)), "body", "Body")
    # calyx leaves + stem on head
    for i in range(5):
        a = i * 72 + 10
        leaf_b = ellipsoid(0.055, 0.19, 0.022, 12, 6)
        xform(leaf_b, (0, -0.13, 0), (0, 0, 0))
        xform(leaf_b, (0, 0, 1.2), (-18, 0, a))
        b.add(leaf_b, "leaf" if i % 2 == 0 else "leaf_dark", "Head")
    b.add(xform(cylinder(0.035, 0.025, 0.14, 8), (0, 0, 1.18), (8, 0, 0)), "leaf_dark", "Head")
    # sweatband
    b.add(xform(torus(0.385, 0.04, 32, 8), (0, 0, 1.075), scale=(1, 0.95, 1)), "accent", "Body")
    b.add(xform(torus(0.388, 0.012, 32, 6), (0, 0, 1.075), scale=(1, 0.952, 1)), "accent2", "Body")
    y = surf_y(prof, 0.14, 0.93, 0.95) + 0.035
    eyes(b, 0.14, 0.93, y, 0.12, look=(0.05, 0.05))
    brows(b, 0.15, 1.04, y - 0.02, 0.11, -10)
    open_mouth(b, 0.79, surf_y(prof, 0, 0.79, 0.95) + 0.03, 0.11, 0.09)
    for side in (1, -1):
        arm(b, side, (0.39, 0.86), (0.62, 0.6))
        leg(b, side, 0.15, 0.56)
    return b, {"hip_z": 0.56, "hip_x": 0.15, "shoulder": (0.39, 0.86), "hand": (0.62, 0.6), "head_z": 1.12, "top_z": 1.4}


def build_baguettino(name):
    keys = COMMON_KEYS + ["body", "body_dark", "cut", "limb", "shoe", "shoe_accent", "accent", "scarf", "scarf2"]
    b = Builder(name, keys)
    body = capsule(0.235, 1.18, 24, 8)
    xform(body, (0, 0, 0.42), scale=(1.12, 1.0, 1.0))
    b.add(body, "body", "Body")
    for z, ang in ((0.62, -28), (0.82, -28)):
        b.add(xform(ellipsoid(0.15, 0.05, 0.045, 12, 6), (0.0, -0.225, z), (0, ang, 0)), "cut", "Body")
    for z, ang in ((0.75, 28), (1.05, 28), (1.32, 28)):
        b.add(xform(ellipsoid(0.15, 0.05, 0.045, 12, 6), (0.0, 0.225, z), (0, ang, 0)), "cut", "Body")
    y = -0.235 + 0.02
    eyes(b, 0.095, 1.3, y, 0.085, squash=0.75, look=(0, -0.1))
    brows(b, 0.1, 1.39, y - 0.025, 0.12, -22, thick=0.035)
    smile(b, 1.13, -0.24, 0.075, 0.02, frown=True)
    b.add(xform(box(0.11, 0.02, 0.035, bevel=0.008, bevel_seg=1), (0, -0.25, 1.1)), "teeth", "Body", smooth=False)
    # beret
    b.add(xform(ellipsoid(0.27, 0.25, 0.07, 24, 10), (0.04, 0.02, 1.6), (0, 14, 0)), "accent", "Head")
    b.add(xform(cylinder(0.02, 0.012, 0.06, 6), (0.05, 0.02, 1.66), (0, 14, 0)), "accent", "Head")
    # scarf with stripe + tail
    b.add(xform(torus(0.255, 0.058, 28, 8), (0, 0, 1.0), scale=(1.1, 1, 1)), "scarf", "Body")
    b.add(xform(torus(0.262, 0.03, 28, 6), (0, 0, 1.055), scale=(1.1, 1, 1)), "scarf2", "Body")
    b.add(sweep([(0.12, -0.24, 0.98), (0.17, -0.3, 0.86), (0.2, -0.29, 0.74)], [0.05, 0.05, 0.04], 8), "scarf", "Body")
    for side in (1, -1):
        arm(b, side, (0.25, 1.0), (0.52, 0.72))
        leg(b, side, 0.12, 0.5)
    return b, {"hip_z": 0.5, "hip_x": 0.12, "shoulder": (0.25, 1.0), "hand": (0.52, 0.72), "head_z": 1.45, "top_z": 1.7}


def build_gattino(name):
    keys = COMMON_KEYS + ["body", "body_dark", "cone", "cone_dark", "limb", "shoe", "shoe_accent", "nose", "ear_in", "accent"]
    b = Builder(name, keys)
    cprof = [(0.04, 0.42), (0.34, 1.02), (0.37, 1.05), (0.3, 1.06)]
    b.add(lathe(cprof, 28), "cone", "Body")
    for z in (0.58, 0.72, 0.86):
        r = profile_radius(cprof, z) + 0.006
        b.add(xform(torus(r, 0.012, 28, 5), (0, 0, z)), "cone_dark", "Body")
    for i in range(10):
        a = 2 * math.pi * i / 10
        pts = []
        for k in range(6):
            z = 0.47 + k * 0.105
            r = profile_radius(cprof, z) + 0.006
            aa = a + k * 0.12
            pts.append((r * math.cos(aa), r * math.sin(aa), z))
        b.add(sweep(pts, 0.011, 5, cap=False), "cone_dark", "Body")
    # scoop head
    b.add(xform(sphere(0.385, 28, 18), (0, 0, 1.33), scale=(1, 0.96, 0.92)), "body", "Head")
    for i in range(9):
        a = 2 * math.pi * i / 9 + 0.3
        ln = 0.07 + 0.05 * ((i * 37) % 3)
        b.add(xform(ellipsoid(0.07, 0.07, ln, 10, 6), (0.33 * math.cos(a), 0.33 * math.sin(a), 1.08)), "body", "Head")
    for side in (1, -1):
        b.add(xform(cone(0.12, 0.22, 12), (side * 0.2, 0.02, 1.58), (0, side * 24, 0)), "body", "Head")
        b.add(xform(cone(0.07, 0.15, 10), (side * 0.205, -0.03, 1.6), (0, side * 24, 0)), "ear_in", "Head")
    sy = 0.96
    y = -0.385 * sy * math.cos(math.asin(0.14 / 0.385)) * 0.97 + 0.04
    eyes(b, 0.14, 1.36, y, 0.12, bone="Head", look=(0.0, 0.08))
    b.add(xform(ellipsoid(0.05, 0.035, 0.035, 10, 6), (0, -0.37, 1.26)), "nose", "Head")
    for side in (1, -1):
        b.add(xform(torus(0.035, 0.01, 10, 5, math.pi), (side * 0.035, -0.37, 1.22), (-90, 0, 0)), "mouth", "Head")
        for k, ang in enumerate((-12, 0, 12)):
            b.add(xform(cylinder(0.006, 0.004, 0.2, 5), (side * 0.13, -0.33, 1.24 + k * 0.03 - 0.03),
                        (0, side * (90 + ang), 0)), "accent", "Head")
    # tail on hips
    b.add(sweep([(0, 0.18, 0.72), (0.02, 0.42, 0.8), (0.0, 0.52, 1.0), (-0.04, 0.48, 1.2)], [0.05, 0.05, 0.05, 0.045], 8),
          "body", "Hips")
    for side in (1, -1):
        arm(b, side, (0.3, 0.95), (0.56, 0.68), limb="cone_dark")
        leg(b, side, 0.1, 0.46, limb="cone_dark")
    return b, {"hip_z": 0.46, "hip_x": 0.1, "shoulder": (0.3, 0.95), "hand": (0.56, 0.68), "head_z": 1.08, "top_z": 1.6}


def build_bananito(name):
    keys = COMMON_KEYS + ["body", "body_dark", "tip", "mask", "hat", "hat_band", "limb", "shoe", "shoe_accent", "scarf", "stache"]
    b = Builder(name, keys)
    prof = [(0, 0.42), (0.06, 0.44), (0.17, 0.55), (0.235, 0.8), (0.245, 1.05), (0.22, 1.3), (0.15, 1.5),
            (0.07, 1.6), (0, 1.62)]
    body = lathe(prof, 7)
    for v in body.verts:
        v.co.y += 0.38 * (v.co.z - 1.0) ** 2
    b.add(body, "body", "Body")

    def bend(z):
        return 0.38 * (z - 1.0) ** 2

    b.add(xform(cylinder(0.05, 0.035, 0.14, 7), (0, bend(1.6), 1.58), (-12, 0, 0)), "tip", "Head")
    b.add(xform(sphere(0.05, 8, 6), (0, bend(0.44), 0.44)), "tip", "Body")
    # bandit mask band
    b.add(xform(torus(0.225, 0.05, 20, 8), (0, bend(1.27), 1.27), scale=(1, 1, 1.5)), "mask", "Body")
    y = -0.235 + bend(1.27) + 0.02
    eyes(b, 0.085, 1.27, y, 0.08, look=(0.1, 0))
    brows(b, 0.09, 1.36, y - 0.02, 0.09, -15, key="mask")
    # handlebar mustache
    for side in (1, -1):
        pts = [(0.0, y - 0.03, 1.13), (side * 0.07, y - 0.035, 1.11), (side * 0.13, y - 0.02, 1.13), (side * 0.15, y, 1.18)]
        b.add(sweep(pts, [0.03, 0.028, 0.02, 0.012], 8), "stache", "Body")
    smile(b, 1.06, y - 0.01, 0.05, 0.014)
    # cowboy hat on head
    hz = 1.52
    hy = bend(hz) + 0.02
    b.add(xform(cylinder(0.32, 0.32, 0.025, 28), (0, hy, hz), (-8, 0, 0)), "hat", "Head")
    b.add(xform(torus(0.31, 0.03, 28, 6), (0, hy, hz + 0.04), (-8, 0, 0), (1, 1, 1.4)), "hat", "Head")
    b.add(xform(lathe([(0.15, 0), (0.15, 0.17), (0.1, 0.21), (0.0, 0.18)], 20), (0, hy - 0.01, hz + 0.02), (-8, 0, 0)), "hat", "Head")
    b.add(xform(torus(0.152, 0.02, 20, 5), (0, hy - 0.01, hz + 0.06), (-8, 0, 0)), "hat_band", "Head")
    # neckerchief
    b.add(xform(torus(0.245, 0.045, 24, 6), (0, bend(0.97), 0.97)), "scarf", "Body")
    b.add(xform(prism([(-0.1, 0), (0.1, 0), (0, -0.14)], 0.03), (0, bend(0.95) - 0.24, 0.96), (90, 0, 0)), "scarf", "Body")
    for side in (1, -1):
        arm(b, side, (0.23, 0.95), (0.5, 0.68))
        leg(b, side, 0.11, 0.48)
    return b, {"hip_z": 0.48, "hip_x": 0.11, "shoulder": (0.23, 0.95), "hand": (0.5, 0.68), "head_z": 1.4, "top_z": 1.75}


def build_pinguino(name, font_path=None):
    keys = COMMON_KEYS + ["body", "body_dark", "belly", "beak", "hat", "scarf", "limb", "shoe", "shoe_accent",
                          "crust", "sauce", "cheese", "pepperoni"]
    b = Builder(name, keys)
    prof = [(0, 0.3), (0.25, 0.33), (0.41, 0.5), (0.45, 0.74), (0.41, 1.03), (0.31, 1.24), (0.16, 1.36), (0, 1.38)]
    b.add(lathe(prof, 32), "body", "Body")
    b.add(xform(ellipsoid(0.33, 0.2, 0.42, 24, 14), (0, -0.25, 0.72)), "belly", "Body")
    b.add(xform(ellipsoid(0.27, 0.14, 0.17, 20, 12), (0, -0.27, 1.12)), "belly", "Body")
    y = -0.405
    eyes(b, 0.11, 1.15, y, 0.095, look=(0, 0.05))
    b.add(xform(cone(0.075, 0.17, 12), (0, y + 0.01, 1.03), (92, 0, 0), (1, 1, 1)), "beak", "Body")
    b.add(xform(ellipsoid(0.07, 0.08, 0.025, 10, 6), (0, y - 0.04, 0.99)), "beak", "Body")
    # chef hat
    b.add(xform(cylinder(0.2, 0.21, 0.13, 24), (0, 0.02, 1.3)), "hat", "Head")
    for (dx, dy, dz, r) in ((0, 0.02, 1.53, 0.17), (0.12, 0.0, 1.48, 0.13), (-0.12, 0.03, 1.48, 0.13),
                            (0.02, 0.13, 1.48, 0.13), (0.0, -0.1, 1.49, 0.12)):
        b.add(xform(sphere(r, 16, 10), (dx, dy, dz)), "hat", "Head")
    # scarf
    b.add(xform(torus(0.4, 0.05, 32, 8), (0, 0, 0.98), (6, 0, 0)), "scarf", "Body")
    b.add(xform(prism([(-0.09, 0), (0.09, 0), (0, -0.16)], 0.03), (0.12, -0.43, 0.97), (90, 0, -10)), "scarf", "Body")
    # flippers
    for side in (1, -1):
        bone = f"Arm.{'L' if side > 0 else 'R'}"
        fl = ellipsoid(0.065, 0.14, 0.3, 14, 10)
        xform(fl, (side * 0.47, 0.0, 0.76), (0, side * 18, 0))
        b.add(fl, "body", bone)
    # pizza slice held on right flipper (tip at the flipper, pointing forward)
    tip = (-0.56, -0.06, 0.52)
    a0 = 265.0
    pz = prism([(0.0, 0.0), (0.3, 0.1), (0.3, -0.1)], 0.035)
    xform(pz, tip, (0, 0, a0))
    b.add(pz, "cheese", "Arm.R", smooth=False)
    crust_pts = []
    for t in range(5):
        ang = math.radians(a0 - 18 + 36 * t / 4)
        crust_pts.append((tip[0] + 0.3 * math.cos(ang), tip[1] + 0.3 * math.sin(ang), tip[2] + 0.02))
    b.add(sweep(crust_pts, 0.03, 8), "crust", "Arm.R")
    for (dx, dy) in ((0.12, 0.0), (0.21, 0.045), (0.21, -0.045)):
        a = math.radians(a0)
        x = tip[0] + dx * math.cos(a) - dy * math.sin(a)
        yy = tip[1] + dx * math.sin(a) + dy * math.cos(a)
        b.add(xform(cylinder(0.025, 0.025, 0.012, 10), (x, yy, tip[2] + 0.035)), "pepperoni", "Arm.R")
    # feet + short legs
    for side in (1, -1):
        bone = f"Leg.{'L' if side > 0 else 'R'}"
        b.add(sweep([(side * 0.15, 0, 0.36), (side * 0.15, -0.02, 0.1)], 0.055, 8), "body", bone)
        b.add(xform(ellipsoid(0.12, 0.19, 0.05, 14, 8), (side * 0.16, -0.08, 0.045)), "shoe", bone)
        for k in (-1, 0, 1):
            b.add(xform(ellipsoid(0.035, 0.06, 0.03, 8, 6), (side * 0.16 + k * 0.06, -0.24, 0.04)), "shoe_accent", bone)
    return b, {"hip_z": 0.36, "hip_x": 0.15, "shoulder": (0.42, 0.98), "hand": (0.55, 0.58), "head_z": 1.25, "top_z": 1.6}


def build_toasterino(name):
    keys = COMMON_KEYS + ["body", "body_dark", "metal", "slot", "toast", "crust", "limb", "shoe", "shoe_accent", "knob"]
    b = Builder(name, keys)
    b.add(xform(box(0.74, 0.44, 0.64, bevel=0.13, bevel_seg=4), (0, 0, 0.96)), "body", "Body")
    b.add(xform(box(0.76, 0.46, 0.07, bevel=0.03, bevel_seg=2), (0, 0, 0.67)), "metal", "Body")
    b.add(xform(box(0.6, 0.34, 0.03, bevel=0.012, bevel_seg=1), (0, 0, 1.275)), "metal", "Body", smooth=False)
    for dy in (-0.08, 0.08):
        b.add(xform(box(0.44, 0.075, 0.02), (0, dy, 1.29)), "slot", "Body", smooth=False)
    # toasts popping
    for dy, tilt in ((-0.08, -5), (0.08, 7)):
        t = box(0.38, 0.05, 0.34, bevel=0.035, bevel_seg=2)
        xform(t, (0, dy, 1.4), (tilt, 0, 0))
        b.add(t, "crust", "Head")
        t2 = box(0.31, 0.058, 0.27, bevel=0.02, bevel_seg=1)
        xform(t2, (0, dy, 1.39), (tilt, 0, 0))
        b.add(t2, "toast", "Head")
    y = -0.22 - 0.02
    eyes(b, 0.15, 1.03, y, 0.105, look=(0, 0.05))
    brows(b, 0.15, 1.15, y - 0.02, 0.1, -8)
    open_mouth(b, 0.86, -0.235, 0.15, 0.1)
    b.add(xform(box(0.06, 0.12, 0.05, bevel=0.015, bevel_seg=1), (0.4, 0, 1.06)), "metal", "Body")
    b.add(xform(sphere(0.045, 10, 8), (0.44, 0, 1.06)), "knob", "Body")
    b.add(xform(cylinder(0.05, 0.05, 0.04, 14), (0.25, -0.23, 0.74), (90, 0, 0)), "knob", "Body")
    b.add(xform(cylinder(0.05, 0.05, 0.04, 14), (-0.25, -0.23, 0.74), (90, 0, 0)), "metal", "Body")
    for side in (1, -1):
        arm(b, side, (0.37, 0.95), (0.6, 0.66))
        leg(b, side, 0.18, 0.66, ankle_z=0.12)
    return b, {"hip_z": 0.66, "hip_x": 0.18, "shoulder": (0.37, 0.95), "hand": (0.6, 0.66), "head_z": 1.27, "top_z": 1.6}


def build_ananas(name):
    keys = COMMON_KEYS + ["body", "body_dark", "stud", "leaf", "leaf_dark", "suit", "suit_dark", "visor", "limb",
                          "shoe", "shoe_accent", "antenna"]
    b = Builder(name, keys)
    prof = [(0, 0.5), (0.25, 0.53), (0.37, 0.69), (0.405, 0.92), (0.375, 1.12), (0.27, 1.27), (0.1, 1.33), (0, 1.33)]
    b.add(lathe(prof, 32), "body", "Body")
    row = 0
    z = 0.6
    while z < 1.24:
        r = profile_radius(prof, z)
        n = max(6, int(2 * math.pi * r / 0.1))
        for k in range(n):
            a = 2 * math.pi * (k + 0.5 * (row % 2)) / n
            # keep face area clear
            if -2.2 < a - 3 * math.pi / 2 < 2.2 and False:
                continue
            x, yv = r * math.cos(a), r * math.sin(a)
            if yv < -0.2 and abs(x) < 0.25 and 0.78 < z < 1.08:
                continue
            st = ellipsoid(0.03, 0.03, 0.03, 6, 4)
            xform(st, (x, yv, z))
            b.add(st, "stud", "Body")
        z += 0.085
        row += 1
    for i in range(10):
        a = i * 36
        ln = 0.3 if i % 2 == 0 else 0.24
        lf = ellipsoid(0.06, 0.022, ln, 10, 8)
        xform(lf, (0, 0, ln * 0.85))
        xform(lf, (0, 0, 1.28), (20 + 12 * (i % 3), 0, a))
        b.add(lf, "leaf" if i % 2 else "leaf_dark", "Head")
    b.add(xform(torus(0.2, 0.045, 24, 8), (0, 0, 1.27)), "suit", "Head")
    b.add(xform(cylinder(0.012, 0.012, 0.32, 6), (0.17, 0.05, 1.25), (0, 12, 0)), "suit_dark", "Head")
    b.add(xform(sphere(0.045, 10, 8), (0.236, 0.05, 1.56)), "antenna", "Head")
    # belt + backpack
    b.add(xform(torus(0.36, 0.05, 32, 8), (0, 0, 0.7)), "suit", "Body")
    b.add(xform(box(0.42, 0.18, 0.44, bevel=0.06, bevel_seg=2), (0, 0.42, 0.95)), "suit", "Body")
    b.add(xform(box(0.3, 0.05, 0.12, bevel=0.02, bevel_seg=1), (0, 0.52, 1.05)), "visor", "Body")
    for side in (1, -1):
        b.add(xform(cylinder(0.06, 0.08, 0.1, 12), (side * 0.12, 0.42, 0.66), (180, 0, 0)), "suit_dark", "Body")
    # visor goggles band
    y = surf_y(prof, 0.12, 0.98) + 0.03
    b.add(xform(torus(0.385, 0.03, 32, 6), (0, 0, 1.11), scale=(1, 1, 1)), "suit_dark", "Body")
    eyes(b, 0.13, 0.98, y, 0.115, look=(0.05, 0.1))
    smile(b, 0.84, surf_y(prof, 0, 0.84) + 0.01, 0.08, 0.02)
    for side in (1, -1):
        arm(b, side, (0.39, 0.9), (0.62, 0.62), limb="suit", r=0.06, glove="suit_dark")
        leg(b, side, 0.15, 0.53, limb="suit", r=0.065, shoe_scale=1.12)
    return b, {"hip_z": 0.53, "hip_x": 0.15, "shoulder": (0.39, 0.9), "hand": (0.62, 0.62), "head_z": 1.25, "top_z": 1.6}


def build_melanzana(name):
    keys = COMMON_KEYS + ["body", "body_dark", "leaf", "leaf_dark", "hat", "hat_band", "glasses", "stache", "gold",
                          "limb", "shoe", "shoe_accent"]
    b = Builder(name, keys)
    prof = [(0, 0.46), (0.28, 0.5), (0.41, 0.65), (0.43, 0.82), (0.37, 1.0), (0.26, 1.18), (0.21, 1.32),
            (0.18, 1.44), (0.0, 1.49)]
    b.add(lathe(prof, 32), "body", "Body")
    for i in range(6):
        lf = ellipsoid(0.07, 0.2, 0.025, 10, 6)
        xform(lf, (0, -0.16, 0), (25, 0, 0))
        xform(lf, (0, 0, 1.43), (0, 0, i * 60 + 15))
        b.add(lf, "leaf" if i % 2 else "leaf_dark", "Head")
    # fedora
    hz = 1.5
    b.add(xform(cylinder(0.31, 0.31, 0.025, 28), (0, 0, hz), (0, -10, 0)), "hat", "Head")
    b.add(xform(lathe([(0.18, 0), (0.175, 0.17), (0.12, 0.22), (0.05, 0.19), (0, 0.2)], 24), (0, 0, hz + 0.02), (0, -10, 0)), "hat", "Head")
    b.add(xform(torus(0.178, 0.024, 24, 6), (0, 0, hz + 0.05), (0, -10, 0)), "hat_band", "Head")
    y = surf_y(prof, 0.09, 1.2) + 0.02
    for side in (1, -1):
        b.add(xform(ellipsoid(0.095, 0.035, 0.065, 14, 8), (side * 0.095, y - 0.02, 1.2)), "glasses", "Body")
    b.add(xform(cylinder(0.01, 0.01, 0.06, 6), (-0.03, y - 0.04, 1.215), (0, 90, 0)), "glasses", "Body")
    for side in (1, -1):
        b.add(xform(cylinder(0.008, 0.008, 0.16, 5), (side * 0.18, y + 0.06, 1.21), (90, 0, side * 20)), "glasses", "Body")
    ym = surf_y(prof, 0.0, 1.07) + 0.01
    for side in (1, -1):
        pts = [(0.0, ym - 0.02, 1.08), (side * 0.08, ym - 0.02, 1.05), (side * 0.15, ym + 0.02, 1.06),
               (side * 0.2, ym + 0.06, 1.12)]
        b.add(sweep(pts, [0.045, 0.04, 0.03, 0.015], 8), "stache", "Body")
    smile(b, 0.98, surf_y(prof, 0, 0.98) + 0.01, 0.06, 0.016)
    b.add(xform(torus(0.395, 0.022, 32, 6), (0, 0, 0.93), (14, 0, 0)), "gold", "Body")
    b.add(xform(cylinder(0.065, 0.065, 0.025, 16), (0, -0.43, 0.84), (76, 0, 0)), "gold", "Body")
    for side in (1, -1):
        arm(b, side, (0.4, 0.86), (0.62, 0.6))
        leg(b, side, 0.15, 0.52, shoe="shoe", accent="shoe_accent")
    return b, {"hip_z": 0.52, "hip_x": 0.15, "shoulder": (0.4, 0.86), "hand": (0.62, 0.6), "head_z": 1.3, "top_z": 1.75}


BUILDERS = {
    "pomodoro": build_pomodoro,
    "baguettino": build_baguettino,
    "gattino": build_gattino,
    "bananito": build_bananito,
    "pinguino": build_pinguino,
    "toasterino": build_toasterino,
    "ananas": build_ananas,
    "melanzana": build_melanzana,
}
