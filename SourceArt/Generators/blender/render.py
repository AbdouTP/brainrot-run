"""Rendering helpers: palette images, preview materials, cameras, Cycles renders."""
import math
import bpy
from mathutils import Vector
from bmlib import palette_pixels


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = 30
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0


def make_palette_image(name, colors, path=None, size=256):
    rows = palette_pixels(colors, size)
    img = bpy.data.images.get(name)
    if img is None:
        img = bpy.data.images.new(name, size, size, alpha=True)
    flat = []
    for row in reversed(rows):  # Blender stores bottom row first
        for r, g, b in row:
            flat.extend((r, g, b, 1.0))
    img.pixels.foreach_set(flat)
    if path:
        img.filepath_raw = path
        img.file_format = 'PNG'
        img.save()
    return img


def preview_material(obj, image, rough=0.5, emission=0.0):
    mat = obj.data.materials[0] if obj.data.materials else bpy.data.materials.new("M")
    mat.use_nodes = True
    nt = mat.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = image
    tex.interpolation = 'Closest'
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.35
    if emission > 0:
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = emission
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    if not obj.data.materials:
        obj.data.materials.append(mat)
    return mat


def setup_render(res=(512, 512), samples=24, transparent=True, world=(0.85, 0.9, 1.0), world_strength=0.9,
                 outline=False, outline_thick=2.0):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    try:
        sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception:
        pass
    sc.cycles.max_bounces = 4
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = transparent
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    if sc.world is None:
        sc.world = bpy.data.worlds.new("World")
    w = sc.world
    w.use_nodes = True
    bg = w.node_tree.nodes.get("Background")
    if bg is None:
        bg = w.node_tree.nodes.new("ShaderNodeBackground")
        out = w.node_tree.nodes.get("World Output") or w.node_tree.nodes.new("ShaderNodeOutputWorld")
        w.node_tree.links.new(bg.outputs[0], out.inputs[0])
    bg.inputs[0].default_value = (*world, 1.0)
    bg.inputs[1].default_value = world_strength
    sc.render.use_freestyle = outline
    if outline:
        sc.render.line_thickness_mode = 'ABSOLUTE'
        sc.render.line_thickness = outline_thick
        vl = bpy.context.view_layer
        vl.use_freestyle = True
        fs = vl.freestyle_settings
        if not fs.linesets:
            fs.linesets.new("Lines")
        ls = fs.linesets[0]
        ls.select_by_visibility = True
        ls.select_by_edge_types = True
        ls.select_silhouette = True
        ls.select_border = True
        ls.select_crease = False
        ls.linestyle.color = (0.08, 0.06, 0.1)
        ls.linestyle.thickness = outline_thick


def add_lights(key=3.5, fill=1.2, rim=2.0):
    def sun(name, rot, energy, color=(1, 1, 1)):
        ld = bpy.data.lights.new(name, 'SUN')
        ld.energy = energy
        ld.color = color
        ld.angle = math.radians(8)
        ob = bpy.data.objects.new(name, ld)
        ob.rotation_euler = [math.radians(a) for a in rot]
        bpy.context.scene.collection.objects.link(ob)
        return ob
    sun("Key", (50, 10, -35), key, (1.0, 0.97, 0.92))
    sun("Fill", (60, -10, 140), fill, (0.85, 0.9, 1.0))
    sun("Rim", (-60, 0, 180), rim, (1.0, 1.0, 1.0))


def camera(loc, target, lens=50, ortho=None):
    cd = bpy.data.cameras.new("Cam")
    cd.lens = lens
    if ortho:
        cd.type = 'ORTHO'
        cd.ortho_scale = ortho
    cam = bpy.data.objects.new("Cam", cd)
    bpy.context.scene.collection.objects.link(cam)
    cam.location = Vector(loc)
    d = Vector(target) - Vector(loc)
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = cam
    return cam


def render(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
