"""Procedural modelling toolkit for BRAINROT RUN (Blender 5.x, bpy module).

Every model is assembled from shaped parts into ONE mesh that uses a single
palette texture (8x8 colour swatches with a vertical gradient). This keeps each
model at one material / one draw call, which is ideal for mobile.
"""
import math
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

GRID = 8  # swatches per row/column


# ----------------------------------------------------------------- primitives
def _new():
    return bmesh.new()


def lathe(profile, segments=24, cap_bottom=True, cap_top=True):
    """Surface of revolution around Z. profile = [(radius, z), ...] bottom -> top."""
    bm = _new()
    rings = []
    for r, z in profile:
        ring = []
        if r <= 1e-5:
            ring = [bm.verts.new((0, 0, z))]
        else:
            for i in range(segments):
                a = 2 * math.pi * i / segments
                ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z)))
        rings.append(ring)
    for a, b in zip(rings[:-1], rings[1:]):
        if len(a) == 1 and len(b) == 1:
            continue
        if len(a) == 1:
            for i in range(segments):
                bm.faces.new((a[0], b[i], b[(i + 1) % segments]))
        elif len(b) == 1:
            for i in range(segments):
                bm.faces.new((a[i], b[0], a[(i + 1) % segments]))
        else:
            for i in range(segments):
                bm.faces.new((a[i], a[(i + 1) % segments], b[(i + 1) % segments], b[i]))
    if cap_bottom and len(rings[0]) > 1:
        bm.faces.new(list(reversed(rings[0])))
    if cap_top and len(rings[-1]) > 1:
        bm.faces.new(rings[-1])
    return bm


def sphere(radius=1.0, seg=24, rings=14):
    prof = []
    for i in range(rings + 1):
        t = math.pi * i / rings
        prof.append((radius * math.sin(t), -radius * math.cos(t)))
    return lathe(prof, seg, False, False)


def ellipsoid(sx, sy, sz, seg=24, rings=14):
    bm = sphere(1.0, seg, rings)
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    return bm


def cylinder(r1, r2, h, seg=16, caps=True):
    return lathe([(r1, 0.0), (r2, h)], seg, caps, caps)


def capsule(r, h, seg=16, rings=6):
    """Capsule along Z from 0 to h (total height)."""
    prof = []
    body = max(h - 2 * r, 0.0)
    for i in range(rings + 1):
        t = (math.pi / 2) * i / rings
        prof.append((r * math.sin(t), r - r * math.cos(t)))
    for i in range(rings + 1):
        t = (math.pi / 2) * i / rings
        prof.append((r * math.cos(t), r + body + r * math.sin(t)))
    return lathe(prof, seg, False, False)


def torus(R, r, seg=24, rseg=10, arc=2 * math.pi):
    bm = _new()
    full = abs(arc - 2 * math.pi) < 1e-4
    nseg = seg if full else seg + 1
    rings = []
    for i in range(nseg):
        a = arc * i / seg
        c, s = math.cos(a), math.sin(a)
        ring = []
        for j in range(rseg):
            b = 2 * math.pi * j / rseg
            x = (R + r * math.cos(b))
            ring.append(bm.verts.new((x * c, x * s, r * math.sin(b))))
        rings.append(ring)
    count = seg if full else seg
    for i in range(count):
        a = rings[i]
        b = rings[(i + 1) % nseg]
        for j in range(rseg):
            bm.faces.new((a[j], b[j], b[(j + 1) % rseg], a[(j + 1) % rseg]))
    if not full:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    return bm


def box(sx, sy, sz, bevel=0.0, bevel_seg=2):
    """Box centred on origin with full size (sx, sy, sz)."""
    bm = _new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts), offset=bevel, offset_type='OFFSET',
                        segments=bevel_seg, profile=0.5, affect='EDGES', clamp_overlap=True)
    return bm


def cone(r, h, seg=16):
    return lathe([(r, 0.0), (0.0, h)], seg, True, False)


def sweep(points, radii, seg=12, cap=True):
    """Tube along a polyline. radii: scalar or list matching points."""
    pts = [Vector(p) for p in points]
    if not isinstance(radii, (list, tuple)):
        radii = [radii] * len(pts)
    bm = _new()
    rings = []
    prev_n = None
    for i, p in enumerate(pts):
        if i == 0:
            t = (pts[1] - pts[0]).normalized()
        elif i == len(pts) - 1:
            t = (pts[-1] - pts[-2]).normalized()
        else:
            t = ((pts[i + 1] - pts[i]).normalized() + (pts[i] - pts[i - 1]).normalized()).normalized()
        if prev_n is None:
            up = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
            n = t.cross(up).normalized()
        else:
            n = (prev_n - t * prev_n.dot(t)).normalized()
        b = t.cross(n).normalized()
        prev_n = n
        ring = []
        for j in range(seg):
            a = 2 * math.pi * j / seg
            off = (n * math.cos(a) + b * math.sin(a)) * radii[i]
            ring.append(bm.verts.new(p + off))
        rings.append(ring)
    for a, b2 in zip(rings[:-1], rings[1:]):
        for j in range(seg):
            bm.faces.new((a[j], a[(j + 1) % seg], b2[(j + 1) % seg], b2[j]))
    if cap:
        # pointed/rounded caps: fan to end point
        c0 = bm.verts.new(pts[0] - (pts[1] - pts[0]).normalized() * radii[0] * 0.5)
        c1 = bm.verts.new(pts[-1] + (pts[-1] - pts[-2]).normalized() * radii[-1] * 0.5)
        for j in range(seg):
            bm.faces.new((rings[0][(j + 1) % seg], rings[0][j], c0))
            bm.faces.new((rings[-1][j], rings[-1][(j + 1) % seg], c1))
    return bm


def arc_points(center, radius, a0, a1, n, plane="XZ"):
    pts = []
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n
        c, s = math.cos(a) * radius, math.sin(a) * radius
        if plane == "XZ":
            pts.append((center[0] + c, center[1], center[2] + s))
        elif plane == "YZ":
            pts.append((center[0], center[1] + c, center[2] + s))
        else:
            pts.append((center[0] + c, center[1] + s, center[2]))
    return pts


def prism(points2d, h):
    """Extrude a 2D polygon (XY, CCW) along Z from 0 to h."""
    bm = _new()
    bot = [bm.verts.new((x, y, 0)) for x, y in points2d]
    top = [bm.verts.new((x, y, h)) for x, y in points2d]
    n = len(points2d)
    bm.faces.new(list(reversed(bot)))
    bm.faces.new(top)
    for i in range(n):
        bm.faces.new((bot[i], bot[(i + 1) % n], top[(i + 1) % n], top[i]))
    return bm


def star2d(n, r_out, r_in, rot=math.pi / 2):
    pts = []
    for i in range(n * 2):
        r = r_out if i % 2 == 0 else r_in
        a = rot + math.pi * i / n
        pts.append((r * math.cos(a), r * math.sin(a)))
    return pts


def text_mesh(text, font_path, size=1.0, extrude=0.1, bevel=0.02):
    """Create bmesh from a text string (centered)."""
    curve = bpy.data.curves.new("txt", type='FONT')
    curve.body = text
    curve.font = bpy.data.fonts.load(font_path, check_existing=True)
    curve.size = size
    curve.extrude = extrude
    curve.bevel_depth = bevel
    curve.bevel_resolution = 2
    curve.align_x = 'CENTER'
    curve.align_y = 'CENTER'
    curve.resolution_u = 4
    obj = bpy.data.objects.new("txt", curve)
    bpy.context.scene.collection.objects.link(obj)
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg)
    me = ev.to_mesh()
    bm = bmesh.new()
    bm.from_mesh(me)
    ev.to_mesh_clear()
    bpy.data.objects.remove(obj)
    bpy.data.curves.remove(curve)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    return bm


# ------------------------------------------------------------- transforms
def xform(bm, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    """rot in degrees (XYZ euler). Applies scale, then rotation, then translation."""
    m = Matrix.Translation(Vector(loc)) @ Euler([math.radians(a) for a in rot], 'XYZ').to_matrix().to_4x4() \
        @ Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)
    return bm


def bend_z(bm, amount):
    """Bend geometry along Y as a function of Z (banana-like curve)."""
    for v in bm.verts:
        v.co.y += amount * v.co.z * v.co.z
    return bm


def noise_displace(bm, strength=0.02, seed=1):
    import random
    rnd = random.Random(seed)
    for v in bm.verts:
        v.co += Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))) * strength
    return bm


# ---------------------------------------------------------------- builder
class Builder:
    """Accumulates parts into one mesh with palette UVs and bone vertex groups."""

    def __init__(self, name, palette_keys):
        self.name = name
        self.keys = list(palette_keys)
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.deform = self.bm.verts.layers.deform.verify()
        self.bones = []

    def swatch_index(self, key):
        if isinstance(key, int):
            return key
        if key not in self.keys:
            raise KeyError(f"{self.name}: unknown palette key '{key}'")
        return self.keys.index(key)

    def bone_index(self, bone):
        if bone is None:
            return None
        if bone not in self.bones:
            self.bones.append(bone)
        return self.bones.index(bone)

    def add(self, part, color, bone=None, smooth=True, grad=True, flip_grad=False):
        idx = self.swatch_index(color)
        col, row = idx % GRID, idx // GRID
        u = (col + 0.5) / GRID
        v_bot = 1.0 - (row + 1) / GRID
        zs = [v.co.z for v in part.verts]
        zmin, zmax = (min(zs), max(zs)) if zs else (0, 1)
        span = max(zmax - zmin, 1e-5)
        bi = self.bone_index(bone)
        vmap = {}
        for v in part.verts:
            nv = self.bm.verts.new(v.co)
            if bi is not None:
                nv[self.deform][bi] = 1.0
            vmap[v] = nv
        for f in part.faces:
            try:
                nf = self.bm.faces.new([vmap[v] for v in f.verts])
            except ValueError:
                continue
            nf.smooth = smooth
            for loop in nf.loops:
                h = (loop.vert.co.z - zmin) / span if grad else 0.6
                if flip_grad:
                    h = 1.0 - h
                loop[self.uv].uv = (u, v_bot + (0.18 + 0.64 * h) / GRID)
        part.free()
        return self

    def build(self, material_name=None):
        me = bpy.data.meshes.new(self.name)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.to_mesh(me)
        self.bm.free()
        obj = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(obj)
        for b in self.bones:
            obj.vertex_groups.new(name=b)
        mat = bpy.data.materials.get(material_name or ("M_" + self.name))
        if mat is None:
            mat = bpy.data.materials.new(material_name or ("M_" + self.name))
        me.materials.append(mat)
        return obj


# ------------------------------------------------------------ palette image
def hex_to_rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


def palette_pixels(colors, size=256):
    """Return a flat list of RGBA pixels (bottom-up rows, Blender order) and also a PIL-ready top-down list."""
    cell = size // GRID
    rows = []
    for py in range(size):  # top-down image row index
        row = []
        r_idx = py // cell
        local = (py % cell) / (cell - 1)
        t = 1.0 - local  # 1 at top of swatch, 0 at bottom
        for px in range(size):
            c_idx = px // cell
            i = r_idx * GRID + c_idx
            base = hex_to_rgb(colors[i]) if i < len(colors) else (1, 0, 1)
            k = 0.80 + 0.32 * t  # darker at bottom, lighter at top
            row.append(tuple(min(1.0, ch * k + (0.06 * t if k > 1 else 0)) for ch in base))
        rows.append(row)
    return rows
