"""Environment props, obstacles, pickups and shop items (palette PROP_PALETTE).

Convention: Blender -Y == Unity +Z (forward / run direction). Fronts face -Y unless
noted. Pivot at ground centre.
"""
import os
import math
import random
import bmesh
import bpy
from bmlib import (lathe, sphere, ellipsoid, cylinder, capsule, torus, box, cone, sweep, prism, star2d,
                   text_mesh, xform, noise_displace, Builder)
from game_data import PROP_COLORS

KEYS = sorted(PROP_COLORS, key=lambda k: PROP_COLORS[k])
FONT = os.path.join(os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..")), "Assets", "Resources", "Fonts", "LilitaOne-Regular.ttf")


def B(name):
    return Builder(name, KEYS)


# ================================================================= ROAD
def road_segment(name, length=30.0):
    """3-lane road (x in [-3.75,3.75]) + curbs to |x|=5 + ground to |x|=40. Two materials."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    rep = length / 7.5

    def quad(pts, uvs, mat, smooth=False):
        vs = [bm.verts.new(p) for p in pts]
        f = bm.faces.new(vs)
        f.material_index = mat
        f.smooth = smooth
        for loop, t in zip(f.loops, uvs):
            loop[uv].uv = t
        return f

    L = -length
    nseg = 4
    for k in range(nseg):
        y0 = L * k / nseg
        y1 = L * (k + 1) / nseg
        v0, v1 = rep * k / nseg, rep * (k + 1) / nseg
        # road surface
        quad([(-3.75, y0, 0), (3.75, y0, 0), (3.75, y1, 0), (-3.75, y1, 0)],
             [(0.125, v0), (0.875, v0), (0.875, v1), (0.125, v1)], 0)
        for side in (-1, 1):
            xa, xb = (3.75, 5.0) if side > 0 else (-5.0, -3.75)
            ua = 0.875 if side > 0 else 0.0
            ub = 1.0 if side > 0 else 0.125
            # curb top
            quad([(xa, y0, 0.15), (xb, y0, 0.15), (xb, y1, 0.15), (xa, y1, 0.15)],
                 [(ua, v0), (ub, v0), (ub, v1), (ua, v1)], 0)
            # curb inner face
            xi = 3.75 * side
            uf = 0.875 if side > 0 else 0.125
            if side > 0:
                quad([(xi, y0, 0), (xi, y1, 0), (xi, y1, 0.15), (xi, y0, 0.15)],
                     [(uf, v0), (uf, v1), (uf + 0.01, v1), (uf + 0.01, v0)], 0)
            else:
                quad([(xi, y1, 0), (xi, y0, 0), (xi, y0, 0.15), (xi, y1, 0.15)],
                     [(uf, v1), (uf, v0), (uf - 0.01, v0), (uf - 0.01, v1)], 0)
            # ground strip (slightly below curb)
            xo = 40.0 * side
            xg = 5.0 * side
            if side > 0:
                quad([(xg, y0, 0.1), (xo, y0, 0.1), (xo, y1, 0.1), (xg, y1, 0.1)],
                     [(xg / 7.5, v0), (xo / 7.5, v0), (xo / 7.5, v1), (xg / 7.5, v1)], 1)
            else:
                quad([(xo, y0, 0.1), (xg, y0, 0.1), (xg, y1, 0.1), (xo, y1, 0.1)],
                     [(xo / 7.5, v0), (xg / 7.5, v0), (xg / 7.5, v1), (xo / 7.5, v1)], 1)
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    me.materials.append(bpy.data.materials.get("Road") or bpy.data.materials.new("Road"))
    me.materials.append(bpy.data.materials.get("Ground") or bpy.data.materials.new("Ground"))
    return obj


# ================================================================= CITY
def window_grid(b, w, d, h, floors, cols, frame, glass, z0=1.2, face=-1, x_center=0.0):
    fh = (h - z0 - 0.6) / floors
    cw = w / cols
    for fl in range(floors):
        for c in range(cols):
            x = x_center - w / 2 + cw * (c + 0.5)
            z = z0 + fh * (fl + 0.5)
            y = face * (d / 2 + 0.02)
            b.add(xform(box(cw * 0.62, 0.08, fh * 0.62, bevel=0.03, bevel_seg=1), (x, y, z)), frame, smooth=False)
            b.add(xform(box(cw * 0.5, 0.1, fh * 0.5), (x, y + face * 0.01, z)), glass, smooth=False)


def building_a(name, body="peach", trim="white"):
    b = B(name)
    w, d, h = 8.0, 8.0, 14.0
    b.add(xform(box(w, d, h, bevel=0.25, bevel_seg=2), (0, 0, h / 2)), body, smooth=False)
    b.add(xform(box(w + 0.3, d + 0.3, 0.5, bevel=0.1, bevel_seg=1), (0, 0, h + 0.15)), trim, smooth=False)
    b.add(xform(box(w + 0.2, d + 0.2, 1.0), (0, 0, 0.5)), "charcoal", smooth=False)
    window_grid(b, w - 1.0, d, h, 4, 3, trim, "glass")
    window_grid(b, w - 1.0, d, h, 4, 3, trim, "glass", face=1)
    for side in (-1, 1):
        for fl in range(4):
            z = 1.2 + (h - 1.8) / 4 * (fl + 0.5)
            for c in range(3):
                yy = -d / 2 + 0.5 + (d - 1.0) / 3 * (c + 0.5)
                b.add(xform(box(0.1, 1.2, 1.4), (side * (w / 2 + 0.03), yy, z)), "glass", smooth=False)
    b.add(xform(box(1.6, 0.4, 2.2, bevel=0.1), (0, -d / 2 - 0.05, 1.1)), "dark_wood", smooth=False)
    b.add(xform(box(2.4, 0.9, 0.12), (0, -d / 2 - 0.4, 2.4), (8, 0, 0)), "red", smooth=False)
    b.add(xform(box(1.6, 1.2, 1.0, bevel=0.1), (1.8, 1.0, h + 0.9)), "light_gray", smooth=False)
    b.add(xform(cylinder(0.8, 0.8, 1.6, 12), (-2.0, -1.0, h + 0.4)), "wood")
    b.add(xform(cone(0.95, 0.6, 12), (-2.0, -1.0, h + 2.0)), "dark_wood")
    return b


def building_b(name, body="sky", awning="red"):
    b = B(name)
    w, d, h = 7.0, 7.0, 8.0
    b.add(xform(box(w, d, h, bevel=0.2, bevel_seg=2), (0, 0, h / 2)), body, smooth=False)
    b.add(xform(box(w + 0.4, d + 0.4, 0.4, bevel=0.1), (0, 0, h)), "white", smooth=False)
    b.add(xform(box(w - 1.0, 0.3, 2.6), (0, -d / 2 - 0.05, 1.5)), "glass", smooth=False)
    b.add(xform(box(1.2, 0.35, 2.3), (0, -d / 2 - 0.1, 1.15)), "dark_wood", smooth=False)
    stripes = 6
    for i in range(stripes):
        x = -w / 2 + 0.5 + (w - 1.0) / stripes * (i + 0.5)
        b.add(xform(box((w - 1.0) / stripes, 1.4, 0.12), (x, -d / 2 - 0.65, 3.2), (-18, 0, 0)),
              awning if i % 2 == 0 else "white", smooth=False)
    b.add(xform(box(4.0, 0.3, 1.1, bevel=0.15), (0, -d / 2 - 0.15, 4.4)), "yellow", smooth=False)
    b.add(xform(box(3.5, 0.32, 0.6, bevel=0.1), (0, -d / 2 - 0.17, 4.4)), "hot_pink", smooth=False)
    window_grid(b, w - 1.0, d, h, 1, 3, "white", "glass", z0=5.2)
    b.add(xform(box(1.2, 1.0, 0.8), (-2, 1.5, h + 0.6)), "light_gray", smooth=False)
    return b


def building_c(name, body="lavender", stripe="violet"):
    b = B(name)
    w, d, h = 6.0, 6.0, 22.0
    b.add(xform(box(w, d, h, bevel=0.3, bevel_seg=2), (0, 0, h / 2)), body, smooth=False)
    for k in range(6):
        b.add(xform(box(w + 0.15, d + 0.15, 0.35), (0, 0, 3.0 + k * 3.3)), stripe, smooth=False)
    window_grid(b, w - 1.0, d, h, 6, 2, "white", "glass", z0=1.6)
    window_grid(b, w - 1.0, d, h, 6, 2, "white", "glass", z0=1.6, face=1)
    b.add(xform(lathe([(2.4, 0), (2.4, 0.6), (1.2, 2.2), (0.3, 3.2), (0.1, 5.0), (0, 5.2)], 8), (0, 0, h)), stripe)
    b.add(xform(sphere(0.35, 10, 8), (0, 0, h + 5.2)), "red")
    return b


def lamp_post(name):
    b = B(name)
    b.add(cylinder(0.18, 0.12, 4.2, 10), "charcoal")
    b.add(xform(cylinder(0.3, 0.3, 0.25, 12), (0, 0, 0)), "charcoal")
    b.add(sweep([(0, 0, 4.1), (0, -0.4, 4.6), (0, -1.0, 4.7), (0, -1.4, 4.5)], 0.08, 8), "charcoal")
    b.add(xform(lathe([(0.0, 0), (0.35, 0.05), (0.25, 0.35), (0, 0.4)], 12), (0, -1.45, 4.1)), "dark_gray")
    b.add(xform(sphere(0.2, 10, 8), (0, -1.45, 4.12)), "light_yellow")
    return b


def tree_round(name, leaf="green", leaf2="mid_green"):
    b = B(name)
    b.add(cylinder(0.25, 0.18, 2.4, 10), "wood")
    for (x, y, z, r, c) in ((0, 0, 3.0, 1.4, leaf), (0.7, 0.2, 2.5, 0.9, leaf2), (-0.6, -0.3, 2.6, 0.95, leaf2),
                            (0.1, -0.5, 3.6, 0.9, leaf)):
        b.add(xform(sphere(r, 16, 10), (x, y, z)), c)
    return b


def hydrant(name):
    b = B(name)
    b.add(lathe([(0.25, 0), (0.25, 0.1), (0.18, 0.12), (0.18, 0.7), (0.22, 0.75), (0.15, 0.95), (0, 1.0)], 12), "red")
    for side in (-1, 1):
        b.add(xform(cylinder(0.07, 0.07, 0.15, 8), (side * 0.18, 0, 0.55), (0, side * 90, 0)), "dark_red")
    return b


def bench(name):
    b = B(name)
    for i in range(3):
        b.add(xform(box(2.2, 0.16, 0.06, bevel=0.02), (0, -0.2 + i * 0.2, 0.5)), "wood", smooth=False)
    for i in range(2):
        b.add(xform(box(2.2, 0.06, 0.16, bevel=0.02), (0, 0.32, 0.75 + i * 0.22)), "wood", smooth=False)
    for side in (-1, 1):
        b.add(xform(box(0.08, 0.6, 0.5), (side * 0.95, 0, 0.25)), "charcoal", smooth=False)
        b.add(xform(box(0.08, 0.06, 0.6), (side * 0.95, 0.32, 0.75)), "charcoal", smooth=False)
    return b


# ================================================================= TROPICAL
def palm_tree(name, seed=1):
    rnd = random.Random(seed)
    b = B(name)
    h = 6.5
    pts = []
    lean = rnd.uniform(0.6, 1.2)
    for i in range(9):
        t = i / 8
        pts.append((lean * t * t, 0, h * t))
    b.add(sweep(pts, [0.32 - 0.12 * i / 8 for i in range(9)], 10), "wood")
    for i in range(1, 8):
        p = pts[i]
        b.add(xform(torus(0.3 - 0.12 * i / 8, 0.06, 10, 5), p), "dark_wood")
    top = pts[-1]
    for k in range(8):
        a = 2 * math.pi * k / 8 + rnd.uniform(-0.1, 0.1)
        fl = []
        for j in range(7):
            t = j / 6
            r = 3.2 * t
            fl.append((top[0] + r * math.cos(a), top[1] + r * math.sin(a), top[2] + 0.6 * t - 1.8 * t * t))
        rad = [0.08 + 0.35 * math.sin(math.pi * j / 6) for j in range(7)]
        leaf = sweep(fl, rad, 6)
        for v in leaf.verts:
            dz = v.co.z - top[2]
            v.co.z = top[2] + dz * 0.6 + (v.co.z - top[2]) * 0.0
        b.add(leaf, "mid_green" if k % 2 else "green")
    for k in range(3):
        a = 2 * math.pi * k / 3
        b.add(xform(sphere(0.25, 10, 8), (top[0] + 0.3 * math.cos(a), top[1] + 0.3 * math.sin(a), top[2] - 0.3)), "brown")
    return b


def beach_hut(name):
    b = B(name)
    for (x, y) in ((-1.4, -1.4), (1.4, -1.4), (-1.4, 1.4), (1.4, 1.4)):
        b.add(xform(cylinder(0.12, 0.12, 2.6, 8), (x, y, 0)), "wood")
    b.add(xform(box(3.4, 3.4, 0.2, bevel=0.05), (0, 0, 0.8)), "tan", smooth=False)
    b.add(xform(box(3.0, 0.1, 1.2), (0, 1.4, 1.5)), "wood", smooth=False)
    b.add(xform(cone(2.8, 2.0, 12), (0, 0, 2.5)), "desert_sand")
    b.add(xform(torus(2.6, 0.12, 24, 6), (0, 0, 2.55)), "tan")
    b.add(xform(box(1.2, 0.2, 0.5, bevel=0.05), (0, -1.7, 2.2)), "orange", smooth=False)
    return b


def umbrella(name, c1="red", c2="white"):
    b = B(name)
    b.add(cylinder(0.05, 0.05, 2.4, 8), "white")
    n = 8
    for i in range(n):
        a0 = 2 * math.pi * i / n
        a1 = 2 * math.pi * (i + 1) / n
        tri = [(0, 0), (1.6 * math.cos(a0), 1.6 * math.sin(a0)), (1.6 * math.cos(a1), 1.6 * math.sin(a1))]
        p = prism(tri, 0.04)
        for v in p.verts:
            rr = math.hypot(v.co.x, v.co.y)
            v.co.z += 2.5 - 0.25 * rr * rr / 2.56 * 2
        b.add(p, c1 if i % 2 == 0 else c2, smooth=False)
    b.add(xform(box(1.0, 2.0, 0.04), (0.9, -0.6, 0.02), (0, 0, 20)), "sky", smooth=False)
    return b


def rock_cluster(name, c1="gray", c2="dark_gray", seed=3, mossy=False):
    rnd = random.Random(seed)
    b = B(name)
    for k in range(4):
        r = rnd.uniform(0.6, 1.2) * (1.4 if k == 0 else 1.0)
        x, y = rnd.uniform(-1.2, 1.2), rnd.uniform(-1.0, 1.0)
        s = noise_displace(ellipsoid(r, r * 0.85, r * 0.7, 12, 8), 0.12 * r, seed + k)
        xform(s, (x * (k > 0), y * (k > 0), r * 0.45))
        b.add(s, c1 if k % 2 == 0 else c2, smooth=False)
        if mossy:
            m = ellipsoid(r * 0.8, r * 0.7, r * 0.25, 10, 6)
            xform(m, (x * (k > 0), y * (k > 0), r * 0.45 + r * 0.55))
            b.add(m, "mid_green")
    return b


def surfboard(name, c="cyan", c2="white"):
    b = B(name)
    s = ellipsoid(0.32, 0.08, 1.2, 16, 10)
    xform(s, (0, 0, 1.15), (8, 0, 0))
    b.add(s, c)
    b.add(xform(box(0.06, 0.1, 2.0), (0, -0.02, 1.15), (8, 0, 0)), c2, smooth=False)
    return b


# ================================================================= DESERT
def cactus_a(name):
    b = B(name)
    b.add(capsule(0.45, 4.2, 12, 4), "mid_green")
    for side, z0, hh in ((1, 1.4, 1.4), (-1, 2.0, 1.2)):
        pts = [(side * 0.3, 0, z0), (side * 1.1, 0, z0), (side * 1.25, 0, z0 + 0.3), (side * 1.25, 0, z0 + hh)]
        b.add(sweep(pts, 0.28, 10), "mid_green")
    for k in range(10):
        a = 2 * math.pi * k / 10
        b.add(xform(cylinder(0.02, 0.0, 0.18, 4), (0.45 * math.cos(a), 0.45 * math.sin(a), 1.0 + (k % 4) * 0.7),
                    (0, 90, math.degrees(a))), "cream")
    b.add(xform(sphere(0.2, 10, 8), (0, 0, 4.25)), "hot_pink")
    return b


def cactus_b(name):
    b = B(name)
    b.add(xform(sphere(0.7, 14, 10), (0, 0, 0.6), scale=(1, 1, 0.9)), "green")
    for k in range(8):
        a = 2 * math.pi * k / 8
        b.add(xform(ellipsoid(0.12, 0.12, 0.6, 8, 6), (0.62 * math.cos(a), 0.62 * math.sin(a), 0.6)), "mid_green")
    for k in range(5):
        a = 2 * math.pi * k / 5
        b.add(xform(ellipsoid(0.12, 0.05, 0.2, 8, 6), (0.12 * math.cos(a), 0.12 * math.sin(a), 1.32), (40, 0, math.degrees(a) + 90)), "yellow")
    return b


def mesa(name):
    b = B(name)
    prof = [(6.0, 0), (5.6, 2.5), (5.0, 3.0), (4.8, 5.5), (4.0, 6.0), (3.8, 8.5), (3.2, 9.0), (0, 9.0)]
    m = lathe(prof, 10)
    noise_displace(m, 0.25, 7)
    b.add(m, "terracotta", smooth=False)
    for z, r in ((2.6, 5.45), (5.7, 4.6)):
        b.add(xform(torus(r, 0.25, 10, 4), (0, 0, z)), "clay", smooth=False)
    return b


def adobe_house(name):
    b = B(name)
    b.add(xform(box(5.0, 4.5, 3.5, bevel=0.4, bevel_seg=3), (0, 0, 1.75)), "desert_sand")
    b.add(xform(box(3.0, 3.0, 2.0, bevel=0.3, bevel_seg=2), (0.8, 0.5, 4.2)), "beige")
    for i in range(5):
        b.add(xform(cylinder(0.12, 0.12, 0.9, 6), (-2.0 + i * 1.0, -2.2, 3.1), (90, 0, 0)), "dark_wood")
    b.add(xform(box(1.2, 0.3, 2.0, bevel=0.1), (-1.0, -2.25, 1.0)), "dark_wood", smooth=False)
    b.add(xform(box(0.9, 0.3, 0.9, bevel=0.1), (1.4, -2.25, 2.0)), "deep_navy", smooth=False)
    b.add(xform(box(1.0, 0.32, 0.12), (1.4, -2.3, 1.5)), "terracotta", smooth=False)
    return b


def wooden_sign(name):
    b = B(name)
    b.add(xform(box(0.15, 0.15, 2.2), (0, 0, 1.1)), "wood", smooth=False)
    b.add(xform(box(1.6, 0.1, 0.5, bevel=0.03), (0.35, -0.1, 1.8), (0, -6, 0)), "tan", smooth=False)
    b.add(xform(prism([(0, 0.3), (0.4, 0), (0, -0.3)], 0.1), (1.15, -0.05, 1.8), (90, 0, 0)), "tan", smooth=False)
    b.add(xform(box(1.3, 0.1, 0.4, bevel=0.03), (-0.2, -0.1, 1.2), (0, 8, 0)), "wood", smooth=False)
    return b


# ================================================================= CANDY
def lollipop_tree(name, c1="hot_pink", c2="white"):
    b = B(name)
    b.add(cylinder(0.12, 0.12, 3.6, 8), "white")
    for i in range(6):
        b.add(xform(torus(0.25 + i * 0.2, 0.11, 24, 6), (0, 0, 4.5), (90, 0, 0)), c1 if i % 2 == 0 else c2)
    b.add(xform(cylinder(1.45, 1.45, 0.08, 24), (0, 0.16, 4.5), (90, 0, 0)), c2)
    return b


def candy_cane(name):
    b = B(name)
    pts = [(0, 0, 0), (0, 0, 3.0)] + [(0.5 - 0.5 * math.cos(a), 0, 3.0 + 0.5 * math.sin(a)) for a in
                                      [math.pi * k / 8 for k in range(1, 9)]]
    n = 16
    for i in range(len(pts) - 1):
        p0, p1 = pts[i], pts[i + 1]
        steps = 4 if i == 0 else 1
        for s in range(steps):
            t0, t1 = s / steps, (s + 1) / steps
            q0 = tuple(p0[k] + (p1[k] - p0[k]) * t0 for k in range(3))
            q1 = tuple(p0[k] + (p1[k] - p0[k]) * t1 for k in range(3))
            seg = sweep([q0, q1], 0.2, 12, cap=(i == 0 and s == 0) or i == len(pts) - 2)
            b.add(seg, "red" if (i * steps + s) % 2 == 0 else "white")
    return b


def gumdrop_house(name):
    b = B(name)
    b.add(xform(lathe([(2.2, 0), (2.2, 2.0), (1.9, 2.8), (1.0, 3.6), (0, 3.8)], 20), (0, 0, 0)), "light_pink")
    b.add(xform(torus(2.15, 0.25, 24, 8), (0, 0, 2.0)), "white")
    for k in range(10):
        a = 2 * math.pi * k / 10
        b.add(xform(lathe([(0.35, 0), (0.3, 0.3), (0, 0.45)], 10), (2.0 * math.cos(a), 2.0 * math.sin(a), 2.1)),
              ["red", "yellow", "green", "blue", "purple"][k % 5])
    b.add(xform(box(1.0, 0.4, 1.6, bevel=0.3, bevel_seg=3), (0, -2.1, 0.8)), "chocolate")
    for side in (-1, 1):
        b.add(xform(sphere(0.4, 12, 8), (side * 1.2, -1.9, 1.5), scale=(1, 0.4, 1)), "sky")
    b.add(xform(lathe([(0.4, 0), (0.3, 0.3), (0, 0.5)], 10), (0, 0, 3.75)), "red")
    return b


def cupcake(name):
    b = B(name)
    b.add(lathe([(0.9, 0), (1.25, 1.2), (1.3, 1.25)], 16), "sky", smooth=False)
    for i, (r, z) in enumerate(((1.25, 1.35), (1.0, 1.75), (0.7, 2.1), (0.4, 2.4))):
        b.add(xform(torus(r, 0.32 - i * 0.04, 20, 8), (0, 0, z)), "frosting")
    b.add(xform(sphere(0.3, 12, 8), (0, 0, 2.75)), "red")
    b.add(sweep([(0, 0, 2.95), (0.1, 0, 3.2), (0.25, 0, 3.35)], 0.03, 5), "dark_green")
    return b


def donut(name):
    b = B(name)
    b.add(xform(torus(1.0, 0.55, 24, 12), (0, 0, 1.6), (90, 0, 0)), "tan")
    b.add(xform(torus(1.0, 0.57, 24, 12, ), (0, -0.05, 1.6), (90, 0, 0), (1.0, 0.75, 1.0)), "hot_pink")
    rnd = random.Random(5)
    for k in range(26):
        a = rnd.uniform(0, 2 * math.pi)
        rr = 1.0 + rnd.uniform(-0.35, 0.35)
        b.add(xform(capsule(0.04, 0.22, 6, 2), (rr * math.cos(a), -0.45, 1.6 + rr * math.sin(a)),
                    (90, rnd.uniform(0, 180), 0)), ["yellow", "cyan", "white", "lime", "purple"][k % 5])
    b.add(xform(box(0.5, 0.6, 0.6, bevel=0.1), (0, 0, 0.3)), "chocolate")
    return b


# ================================================================= OBSTACLES
def obs_barrier_low(name):
    b = B(name)
    w = 2.2
    for side in (-1, 1):
        x = side * (w / 2 - 0.15)
        b.add(xform(box(0.1, 0.1, 1.0), (x, -0.2, 0.47), (-12, 0, 0)), "white", smooth=False)
        b.add(xform(box(0.1, 0.1, 1.0), (x, 0.2, 0.47), (12, 0, 0)), "white", smooth=False)
        b.add(xform(box(0.3, 0.6, 0.08), (x, 0, 0.04)), "charcoal", smooth=False)
    n = 6
    for i in range(n):
        x = -w / 2 + w / n * (i + 0.5)
        b.add(xform(box(w / n, 0.1, 0.32), (x, -0.25, 0.75)), "orange" if i % 2 == 0 else "white", smooth=False)
        b.add(xform(box(w / n, 0.1, 0.18), (x, -0.25, 0.4)), "white" if i % 2 == 0 else "orange", smooth=False)
    b.add(xform(sphere(0.1, 10, 8), (w / 2 - 0.15, -0.25, 1.0)), "yellow")
    b.add(xform(sphere(0.1, 10, 8), (-w / 2 + 0.15, -0.25, 1.0)), "yellow")
    return b


def obs_barrier_high(name):
    b = B(name)
    w = 2.3
    for side in (-1, 1):
        x = side * (w / 2 - 0.1)
        b.add(xform(cylinder(0.09, 0.09, 2.0, 10), (x, 0, 0)), "light_gray")
        b.add(xform(cylinder(0.25, 0.28, 0.15, 12), (x, 0, 0)), "charcoal")
    n = 7
    for i in range(n):
        x = -w / 2 + w / n * (i + 0.5)
        b.add(xform(box(w / n, 0.14, 0.45), (x, 0, 1.6)), "red" if i % 2 == 0 else "white", smooth=False)
    b.add(xform(box(w, 0.16, 0.06), (0, 0, 1.36)), "charcoal", smooth=False)
    b.add(xform(box(w, 0.16, 0.06), (0, 0, 1.84)), "charcoal", smooth=False)
    b.add(xform(cylinder(0.14, 0.14, 0.12, 12), (0, -0.1, 2.0), (0, 0, 0)), "yellow")
    return b


def obs_crate(name):
    b = B(name)
    s = 1.3
    h = 1.05
    b.add(xform(box(s, s, h, bevel=0.04, bevel_seg=1), (0, 0, h / 2)), "wood", smooth=False)
    for face in (-1, 1):
        y = face * (s / 2 + 0.02)
        for z in (0.08, h - 0.08):
            b.add(xform(box(s + 0.02, 0.06, 0.14), (0, y, z)), "dark_wood", smooth=False)
        for x in (-s / 2 + 0.07, s / 2 - 0.07):
            b.add(xform(box(0.14, 0.06, h), (x, y, h / 2)), "dark_wood", smooth=False)
        b.add(xform(box(0.14, 0.06, math.hypot(s, h) * 0.85), (0, y, h / 2), (0, 38, 0)), "dark_wood", smooth=False)
    for face in (-1, 1):
        x = face * (s / 2 + 0.02)
        for z in (0.08, h - 0.08):
            b.add(xform(box(0.06, s + 0.02, 0.14), (x, 0, z)), "dark_wood", smooth=False)
    b.add(xform(box(0.5, 0.07, 0.3), (0.0, -s / 2 - 0.05, h * 0.62)), "cream", smooth=False)
    return b


def obs_wall(name):
    b = B(name)
    w, d, h = 2.3, 0.7, 2.9
    b.add(xform(box(w, d, h, bevel=0.05), (0, 0, h / 2)), "terracotta", smooth=False)
    rows = 9
    bh = h / rows
    for r in range(rows):
        off = 0.25 if r % 2 else 0.0
        bw = 0.5
        x = -w / 2 - off + bw / 2
        while x < w / 2:
            x0, x1 = max(x - bw / 2 + 0.03, -w / 2), min(x + bw / 2 - 0.03, w / 2)
            if x1 - x0 > 0.1:
                for face in (-1, 1):
                    b.add(xform(box(x1 - x0, 0.06, bh - 0.06), ((x0 + x1) / 2, face * (d / 2 + 0.02), bh * (r + 0.5))),
                          "rust" if (r + int(x * 4)) % 3 else "clay", smooth=False)
            x += bw
    b.add(xform(box(w + 0.15, d + 0.15, 0.18, bevel=0.03), (0, 0, h + 0.05)), "light_gray", smooth=False)
    return b


def obs_tunnel(name):
    """Low tunnel spanning one lane - slide under. Opening height 1.1m, length 3m."""
    b = B(name)
    w, L = 2.4, 3.0
    for side in (-1, 1):
        b.add(xform(box(0.3, L, 1.2, bevel=0.05), (side * (w / 2 - 0.15), 0, 0.6)), "dark_gray", smooth=False)
    b.add(xform(box(w + 0.1, L + 0.1, 0.5, bevel=0.08), (0, 0, 1.35)), "royal", smooth=False)
    n = 8
    for i in range(n):
        x = -w / 2 + w / n * (i + 0.5)
        for face in (-1, 1):
            b.add(xform(box(w / n, 0.06, 0.3), (x, face * (L / 2 + 0.06), 1.35)), "yellow" if i % 2 == 0 else "black", smooth=False)
    b.add(xform(box(w - 0.6, L - 0.2, 0.04), (0, 0, 1.08)), "black", smooth=False)
    for side in (-1, 1):
        b.add(xform(sphere(0.09, 8, 6), (side * 0.7, -L / 2 - 0.05, 1.62)), "red")
    return b


def obs_rock(name):
    b = B(name)
    s = noise_displace(ellipsoid(0.95, 0.8, 0.62, 14, 10), 0.08, 11)
    xform(s, (0, 0, 0.5))
    b.add(s, "gray", smooth=False)
    s2 = noise_displace(ellipsoid(0.5, 0.45, 0.4, 10, 8), 0.05, 12)
    xform(s2, (0.55, -0.3, 0.32))
    b.add(s2, "dark_gray", smooth=False)
    s3 = noise_displace(ellipsoid(0.4, 0.4, 0.3, 10, 8), 0.05, 13)
    xform(s3, (-0.6, 0.2, 0.25))
    b.add(s3, "charcoal", smooth=False)
    return b


def obs_hole(name):
    b = B(name)
    w, L = 2.3, 3.0
    pit = lathe([(1.0, 0.0), (0.0, 0.0)], 24, False, False)
    xform(pit, (0, 0, 0.015), scale=(w / 2, L / 2, 1))
    b.add(pit, "black", smooth=False)
    rnd = random.Random(21)
    for k in range(18):
        a = 2 * math.pi * k / 18
        x, y = math.cos(a) * w / 2, math.sin(a) * L / 2
        ch = noise_displace(box(rnd.uniform(0.3, 0.5), rnd.uniform(0.3, 0.5), 0.12), 0.03, k)
        xform(ch, (x * 1.02, y * 1.02, 0.06), (0, 0, math.degrees(a)))
        b.add(ch, "asphalt" if k % 2 else "charcoal", smooth=False)
    inner = lathe([(0.82, 0.0), (0.0, 0.0)], 24, False, False)
    xform(inner, (0, 0, 0.02), scale=(w / 2, L / 2, 1))
    b.add(inner, "night", smooth=False)
    return b


def obs_car(name, body="red", body2="dark_red", taxi=False):
    """Cartoon car, FRONT facing +Y (towards the player)."""
    b = B(name)
    W, Lc = 2.0, 4.2
    b.add(xform(box(W, Lc, 0.9, bevel=0.3, bevel_seg=3), (0, 0, 0.75)), body)
    b.add(xform(box(W * 0.86, Lc * 0.55, 0.85, bevel=0.3, bevel_seg=3), (0, -0.25, 1.55)), body)
    b.add(xform(box(W * 0.88, Lc * 0.5, 0.55, bevel=0.15, bevel_seg=2), (0, -0.25, 1.55)), "glass")
    b.add(xform(box(W + 0.06, 0.25, 0.25, bevel=0.08), (0, Lc / 2, 0.45)), "light_gray")
    b.add(xform(box(W + 0.06, 0.25, 0.25, bevel=0.08), (0, -Lc / 2, 0.45)), "light_gray")
    for side in (-1, 1):
        b.add(xform(sphere(0.2, 12, 8), (side * 0.65, Lc / 2 + 0.02, 0.85), scale=(1, 0.5, 1)), "light_yellow")
        b.add(xform(sphere(0.14, 10, 6), (side * 0.7, -Lc / 2 - 0.02, 0.85), scale=(1, 0.5, 1)), "red")
        for yy in (Lc * 0.3, -Lc * 0.3):
            b.add(xform(cylinder(0.42, 0.42, 0.3, 16), (side * (W / 2 - 0.05), yy, 0.42), (0, 90, 0)), "black")
            b.add(xform(cylinder(0.2, 0.2, 0.32, 12), (side * (W / 2 - 0.04), yy, 0.42), (0, 90, 0)), "light_gray")
    b.add(xform(box(0.9, 0.12, 0.1), (0, Lc / 2 + 0.05, 0.62)), "charcoal", smooth=False)
    if taxi:
        b.add(xform(box(0.8, 0.35, 0.28, bevel=0.06), (0, -0.25, 2.1)), "yellow")
        b.add(xform(box(0.6, 0.37, 0.12), (0, -0.25, 2.1)), "black", smooth=False)
    else:
        b.add(xform(box(1.4, 1.6, 0.1, bevel=0.03), (0, -0.25, 2.0)), body2)
        b.add(xform(box(0.6, 0.4, 0.3, bevel=0.08), (0, -0.4, 2.2)), "sky")
    return b


# ================================================================= PICKUPS
def coin(name):
    b = B(name)
    disc = cylinder(0.36, 0.36, 0.08, 28)
    xform(disc, (0, 0.04, 0), (90, 0, 0))
    b.add(disc, "gold")
    b.add(xform(torus(0.34, 0.035, 28, 6), (0, 0, 0), (90, 0, 0)), "yellow")
    for face in (-1, 1):
        st = prism(star2d(5, 0.18, 0.08), 0.03)
        xform(st, (0, face * 0.04 + (0.03 if face > 0 else 0.0), 0), (90 if face < 0 else -90, 0, 0))
        b.add(st, "light_yellow", smooth=False)
    return b


def pu_magnet(name):
    b = B(name)
    b.add(xform(torus(0.3, 0.13, 20, 10, math.pi), (0, 0, 0.0), (-90, 0, 0)), "red")
    for side in (-1, 1):
        b.add(xform(cylinder(0.13, 0.13, 0.24, 14), (side * 0.3, 0, 0.0)), "red")
        b.add(xform(cylinder(0.135, 0.135, 0.16, 14), (side * 0.3, 0, 0.24)), "light_gray")
    return b


def pu_shield(name):
    b = B(name)
    pts = [(-0.38, 0.32), (0.0, 0.42), (0.38, 0.32), (0.36, -0.05), (0.2, -0.32), (0.0, -0.46), (-0.2, -0.32), (-0.36, -0.05)]
    pts = list(reversed(pts))
    sh = prism(pts, 0.12)
    xform(sh, (0, 0.06, 0), (90, 0, 0))
    b.add(sh, "royal", smooth=False)
    inner = [(x * 0.75, y * 0.75) for x, y in pts]
    s2 = prism(inner, 0.04)
    xform(s2, (0, -0.06, 0.0), (90, 0, 0))
    b.add(s2, "sky", smooth=False)
    st = prism(star2d(5, 0.15, 0.07), 0.04)
    xform(st, (0, -0.1, 0.02), (90, 0, 0))
    b.add(st, "white", smooth=False)
    return b


def pu_turbo(name):
    b = B(name)
    body = lathe([(0, -0.35), (0.14, -0.3), (0.17, -0.1), (0.17, 0.15), (0.12, 0.32), (0, 0.45)], 16)
    b.add(body, "white")
    b.add(xform(sphere(0.08, 10, 8), (0, -0.16, 0.12), scale=(1, 0.6, 1)), "sky")
    b.add(xform(torus(0.17, 0.02, 16, 5), (0, 0, 0.05)), "red")
    for k in range(3):
        a = 120 * k
        fin = prism([(0.0, 0.0), (0.18, -0.12), (0.18, 0.05), (0.0, 0.12)], 0.03)
        xform(fin, (0, 0, 0), (90, 0, 0))
        xform(fin, (0.13, 0.0, -0.22), (0, 0, a))
        b.add(fin, "red", smooth=False)
    b.add(xform(cone(0.12, 0.3, 12), (0, 0, -0.38), (180, 0, 0)), "orange")
    b.add(xform(cone(0.07, 0.2, 10), (0, 0, -0.42), (180, 0, 0)), "yellow")
    return b


def pu_multiplier(name):
    b = B(name)
    st = prism(star2d(5, 0.45, 0.22), 0.12)
    xform(st, (0, 0.06, 0), (90, 0, 0))
    b.add(st, "gold", smooth=False)
    try:
        t = text_mesh("x2", FONT, 0.32, 0.04, 0.008)
        xform(t, (0, -0.1, -0.02), (90, 0, 0))
        b.add(t, "white", smooth=False)
    except Exception as e:  # font missing -> simple disc
        print("text fallback", e)
        b.add(xform(cylinder(0.15, 0.15, 0.05, 16), (0, -0.08, 0), (90, 0, 0)), "white")
    return b


# ================================================================= SHOP / MENU
def podium(name):
    b = B(name)
    b.add(lathe([(1.5, 0), (1.5, 0.25), (1.35, 0.3), (0, 0.3)], 32), "violet")
    b.add(xform(lathe([(1.2, 0), (1.2, 0.2), (1.1, 0.25), (0, 0.25)], 32), (0, 0, 0.3)), "hot_pink")
    b.add(xform(torus(1.48, 0.05, 32, 6), (0, 0, 0.25)), "gold")
    for k in range(16):
        a = 2 * math.pi * k / 16
        b.add(xform(sphere(0.06, 8, 6), (1.42 * math.cos(a), 1.42 * math.sin(a), 0.15)), "light_yellow")
    return b


def chest(name):
    b = B(name)
    w, d, h = 1.2, 0.8, 0.6
    b.add(xform(box(w, d, h, bevel=0.06), (0, 0, h / 2)), "wood")
    cylz = cylinder(d / 2, d / 2, w, 16)
    xform(cylz, (-w / 2, 0, h), (0, 90, 0))
    b.add(cylz, "dark_wood")
    for x in (-w / 2 + 0.12, 0, w / 2 - 0.12):
        b.add(xform(box(0.1, d + 0.04, h + 0.02), (x, 0, h / 2)), "gold", smooth=False)
        b.add(xform(torus(d / 2 + 0.01, 0.04, 16, 4, math.pi), (x, 0, h), (90, 0, 90)), "gold")
    b.add(xform(box(0.22, 0.08, 0.26, bevel=0.03), (0, -d / 2 - 0.04, h)), "yellow")
    return b


def coin_pile(name):
    b = B(name)
    rnd = random.Random(4)
    for k in range(14):
        c = cylinder(0.3, 0.3, 0.06, 20)
        z = 0.03 + (k // 4) * 0.07
        a = rnd.uniform(0, 2 * math.pi)
        r = 0.0 if k % 4 == 0 else rnd.uniform(0.15, 0.4)
        xform(c, (r * math.cos(a), r * math.sin(a), z), (rnd.uniform(-10, 10), rnd.uniform(-10, 10), 0))
        b.add(c, "gold")
    return b


def gift_box(name):
    b = B(name)
    b.add(xform(box(1.0, 1.0, 0.8, bevel=0.05), (0, 0, 0.4)), "hot_pink")
    b.add(xform(box(1.08, 1.08, 0.2, bevel=0.05), (0, 0, 0.85)), "hot_pink")
    b.add(xform(box(0.18, 1.1, 0.96), (0, 0, 0.48)), "yellow", smooth=False)
    b.add(xform(box(1.1, 0.18, 0.96), (0, 0, 0.48)), "yellow", smooth=False)
    for side in (-1, 1):
        b.add(xform(torus(0.18, 0.06, 14, 6), (side * 0.18, 0, 1.05), (90, 0, side * 30)), "yellow")
    return b


def tunnel_arch(name):
    """Decorative tunnel / gate over the whole road (inner width 11m)."""
    b = B(name)
    W, H, D = 13.0, 7.5, 6.0
    for side in (-1, 1):
        b.add(xform(box(1.5, D, H, bevel=0.15), (side * (W / 2 - 0.75), 0, H / 2)), "light_gray", smooth=False)
        for k in range(5):
            b.add(xform(box(1.56, D + 0.06, 0.12), (side * (W / 2 - 0.75), 0, 0.8 + k * 1.4)), "gray", smooth=False)
    b.add(xform(box(W, D, 1.6, bevel=0.15), (0, 0, H - 0.8)), "gray", smooth=False)
    n = 14
    for i in range(n):
        x = -W / 2 + W / n * (i + 0.5)
        for face in (-1, 1):
            b.add(xform(box(W / n, 0.08, 0.35), (x, face * (D / 2 + 0.04), H - 1.45)), "yellow" if i % 2 == 0 else "black", smooth=False)
    b.add(xform(torus(5.6, 0.3, 24, 6, math.pi), (0, -D / 2 - 0.1, 1.4), (90, 0, 0), (1, 1, 0.8)), "orange")
    try:
        t = text_mesh("BRAINROT RUN", FONT, 1.0, 0.12, 0.02)
        xform(t, (0, -D / 2 - 0.12, H - 0.75), (90, 0, 0))
        b.add(t, "hot_pink", smooth=False)
    except Exception as e:
        print("text fallback", e)
    for side in (-1, 1):
        for k in range(3):
            b.add(xform(sphere(0.18, 10, 8), (side * 4.5, -D / 2 - 0.15, H - 0.3 - k * 0.0)), "light_yellow")
    return b


PROPS = {
    # environment / decorations
    "Environment/env_building_a": lambda n: building_a(n, "peach", "white"),
    "Environment/env_building_a2": lambda n: building_a(n, "mint", "white"),
    "Environment/env_building_b": lambda n: building_b(n, "sky", "red"),
    "Environment/env_building_b2": lambda n: building_b(n, "light_yellow", "teal"),
    "Environment/env_building_c": lambda n: building_c(n, "lavender", "violet"),
    "Environment/env_lamp_post": lamp_post,
    "Environment/env_tree_round": tree_round,
    "Environment/env_hydrant": hydrant,
    "Environment/env_bench": bench,
    "Environment/env_palm_tree": lambda n: palm_tree(n, 1),
    "Environment/env_palm_tree2": lambda n: palm_tree(n, 7),
    "Environment/env_beach_hut": beach_hut,
    "Environment/env_umbrella": umbrella,
    "Environment/env_rock_tropical": lambda n: rock_cluster(n, "gray", "dark_gray", 3, True),
    "Environment/env_surfboard": surfboard,
    "Environment/env_cactus_a": cactus_a,
    "Environment/env_cactus_b": cactus_b,
    "Environment/env_mesa": mesa,
    "Environment/env_adobe_house": adobe_house,
    "Environment/env_wooden_sign": wooden_sign,
    "Environment/env_rock_desert": lambda n: rock_cluster(n, "clay", "terracotta", 9, False),
    "Environment/env_lollipop_tree": lambda n: lollipop_tree(n, "hot_pink", "white"),
    "Environment/env_lollipop_tree2": lambda n: lollipop_tree(n, "cyan", "light_yellow"),
    "Environment/env_candy_cane": candy_cane,
    "Environment/env_gumdrop_house": gumdrop_house,
    "Environment/env_cupcake": cupcake,
    "Environment/env_donut": donut,
    "Environment/env_tunnel_arch": tunnel_arch,
    # obstacles
    "Obstacles/obs_barrier_low": obs_barrier_low,
    "Obstacles/obs_barrier_high": obs_barrier_high,
    "Obstacles/obs_crate": obs_crate,
    "Obstacles/obs_wall": obs_wall,
    "Obstacles/obs_tunnel": obs_tunnel,
    "Obstacles/obs_rock": obs_rock,
    "Obstacles/obs_hole": obs_hole,
    "Obstacles/obs_car_red": lambda n: obs_car(n, "red", "dark_red", False),
    "Obstacles/obs_car_taxi": lambda n: obs_car(n, "yellow", "dark_gold", True),
    # pickups
    "Pickups/coin": coin,
    "Pickups/pu_magnet": pu_magnet,
    "Pickups/pu_shield": pu_shield,
    "Pickups/pu_turbo": pu_turbo,
    "Pickups/pu_multiplier": pu_multiplier,
    # shop / menu
    "Props/podium": podium,
    "Props/chest": chest,
    "Props/coin_pile": coin_pile,
    "Props/gift_box": gift_box,
}
