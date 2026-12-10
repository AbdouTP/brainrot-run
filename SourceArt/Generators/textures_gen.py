"""Tileable environment textures (roads + grounds per biome) and FX textures."""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter, ImageChops

PROJ = os.path.join(os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..")), "Assets")
ENV = PROJ + "/Art/Textures/Environment"
FX = PROJ + "/Art/Textures/FX"
os.makedirs(ENV, exist_ok=True)
os.makedirs(FX, exist_ok=True)
S = 512


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def noise_layer(size, base, amp, seed, scale=1, blur=0):
    rnd = random.Random(seed)
    w = size // scale
    img = Image.new("RGB", (w, w))
    px = img.load()
    for y in range(w):
        for x in range(w):
            d = rnd.randint(-amp, amp)
            px[x, y] = tuple(max(0, min(255, c + d)) for c in base[:3])
    img = img.resize((size, size), Image.BILINEAR if scale > 1 else Image.NEAREST)
    if blur:
        img = img.filter(ImageFilter.GaussianBlur(blur))
    return img.convert("RGBA")


def wrap_draw(draw_fn, img):
    """Call draw_fn(draw, dx, dy) for the 9 wrapped offsets so shapes tile."""
    d = ImageDraw.Draw(img, "RGBA")
    for dx in (-S, 0, S):
        for dy in (-S, 0, S):
            draw_fn(d, dx, dy)


def u2x(u):
    return int(u * S)


def dashes(d, u, color, width_m=0.16, dash=171, gap=85, phase=0):
    w = int(width_m * 51.2)
    x = u2x(u)
    y = phase
    while y < S + dash:
        d.rounded_rectangle([x - w // 2, y, x + w // 2, y + dash], radius=w // 2, fill=color)
        y += dash + gap


# =========================================================== ROADS (u: 0-0.125 curb, 0.125-0.875 road)
def road_city():
    img = noise_layer(S, hexc("#3E414B"), 10, 1, 1, 0.6)
    d = ImageDraw.Draw(img, "RGBA")
    rnd = random.Random(2)
    for _ in range(260):
        x, y = rnd.randint(64, 448), rnd.randint(0, S)
        r = rnd.randint(1, 2)
        c = rnd.choice([(255, 255, 255, 12), (0, 0, 0, 30)])
        d.ellipse([x - r, y - r, x + r, y + r], fill=c)
    # curbs (sidewalk tiles)
    for x0 in (0, u2x(0.875)):
        d.rectangle([x0, 0, x0 + 64, S], fill=hexc("#C9CDD6"))
        for y in range(0, S, 85):
            d.line([x0, y, x0 + 64, y], fill=hexc("#A9AEB9"), width=3)
        d.line([x0 + 32, 0, x0 + 32, S], fill=hexc("#A9AEB9"), width=2)
    d.rectangle([u2x(0.125) - 6, 0, u2x(0.125), S], fill=hexc("#8E939E"))
    d.rectangle([u2x(0.875), 0, u2x(0.875) + 6, S], fill=hexc("#8E939E"))
    # edge lines + lane dashes
    for u in (0.14, 0.86):
        d.rectangle([u2x(u) - 4, 0, u2x(u) + 4, S], fill=hexc("#F4F4F0"))
    for u in (0.375, 0.625):
        dashes(d, u, hexc("#FFF6D0"))
    return img


def road_tropical():
    img = Image.new("RGBA", (S, S), hexc("#C98B4F"))
    d = ImageDraw.Draw(img, "RGBA")
    rnd = random.Random(3)
    y = 0
    plank = 32
    cols = ["#C98B4F", "#B97A40", "#D49A5C", "#BF8448", "#CF9256"]
    while y < S:
        c = hexc(rnd.choice(cols))
        d.rectangle([u2x(0.125), y, u2x(0.875), y + plank - 3], fill=c)
        d.rectangle([u2x(0.125), y + plank - 3, u2x(0.875), y + plank], fill=hexc("#7A4A24"))
        for _ in range(6):
            gx = rnd.randint(70, 440)
            d.line([gx, y + 6, gx + rnd.randint(20, 60), y + 6 + rnd.randint(-2, 2)], fill=(90, 50, 20, 70), width=2)
        for nx in (u2x(0.2), u2x(0.5), u2x(0.8)):
            d.ellipse([nx - 3, y + 12, nx + 3, y + 18], fill=hexc("#6B4A2A"))
        y += plank
    for x0 in (0, u2x(0.875)):
        d.rectangle([x0, 0, x0 + 64, S], fill=hexc("#F2D9A0"))
        for _ in range(60):
            px, py = x0 + rnd.randint(2, 62), rnd.randint(0, S)
            d.ellipse([px - 2, py - 2, px + 2, py + 2], fill=(200, 160, 100, 120))
    for u in (0.375, 0.625):
        dashes(d, u, hexc("#2EC5FF"), 0.14, 120, 136)
    for u in (0.135, 0.865):
        d.rectangle([u2x(u) - 3, 0, u2x(u) + 3, S], fill=hexc("#5A3420"))
    return img


def road_desert():
    img = noise_layer(S, hexc("#D9A066"), 14, 4, 2, 1.2)
    d = ImageDraw.Draw(img, "RGBA")
    rnd = random.Random(5)
    for lane_u in (0.25, 0.5, 0.75):
        for off in (-0.04, 0.04):
            x = u2x(lane_u + off)
            d.rectangle([x - 8, 0, x + 8, S], fill=(150, 95, 50, 60))
    for _ in range(140):
        x, y = rnd.randint(70, 440), rnd.randint(0, S)
        r = rnd.randint(1, 4)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(120, 75, 40, 90))
    for x0 in (0, u2x(0.875)):
        d.rectangle([x0, 0, x0 + 64, S], fill=hexc("#B5674A"))
        yy = 0
        while yy < S:
            h = rnd.randint(30, 60)
            d.rounded_rectangle([x0 + 3, yy + 2, x0 + 61, yy + h - 2], radius=10, fill=hexc(rnd.choice(["#C07A55", "#A65A3E", "#B96E4D"])))
            yy += h
        d.rectangle([x0, S - 4, x0 + 64, S], fill=hexc("#B5674A"))
    for u in (0.375, 0.625):
        dashes(d, u, hexc("#FF7A1A"), 0.18)
    return img


def road_candy():
    img = Image.new("RGBA", (S, S), hexc("#6B3B22"))
    d = ImageDraw.Draw(img, "RGBA")
    # chocolate bar grid
    for y in range(0, S, 128):
        d.rectangle([u2x(0.125), y, u2x(0.875), y + 120], fill=hexc("#7A4429"))
        d.rectangle([u2x(0.125), y + 4, u2x(0.875), y + 30], fill=(255, 255, 255, 22))
    for x in (u2x(0.375), u2x(0.625)):
        d.rectangle([x - 4, 0, x + 4, S], fill=hexc("#4E2A16"))
    rnd = random.Random(8)
    # candy-stripe curbs (diagonal, tileable in V)
    for x0 in (0, u2x(0.875)):
        d.rectangle([x0, 0, x0 + 64, S], fill=hexc("#FFFFFF"))
        for k in range(-4, 12):
            y = k * 64
            d.polygon([(x0, y), (x0 + 64, y - 64), (x0 + 64, y - 32), (x0, y + 32)], fill=hexc("#FF4FA0"))
    for u in (0.375, 0.625):
        dashes(d, u, hexc("#FFC2E2"), 0.22)
    for _ in range(160):
        x, y = rnd.randint(70, 440), rnd.randint(0, S)
        a = rnd.uniform(0, math.pi)
        c = hexc(rnd.choice(["#FFE066", "#2EE6FF", "#FFFFFF", "#A8E86A", "#FF5FA2"]))
        dx, dy = 6 * math.cos(a), 6 * math.sin(a)
        d.line([x - dx, y - dy, x + dx, y + dy], fill=c, width=4)
    return img


# =========================================================== GROUNDS (tile both ways)
def ground_city():
    img = noise_layer(S, hexc("#6CCB5F"), 16, 11, 4, 2)
    rnd = random.Random(12)
    pts = [(rnd.randint(0, S), rnd.randint(0, S), rnd.choice(["#FFFFFF", "#FFE066", "#FF8FC2"])) for _ in range(70)]
    grass = [(rnd.randint(0, S), rnd.randint(0, S)) for _ in range(500)]

    def draw(d, dx, dy):
        for gx, gy in grass:
            d.line([gx + dx, gy + dy, gx + dx + 2, gy + dy - 7], fill=(60, 140, 50, 140), width=2)
        for x, y, c in pts:
            for k in range(5):
                a = k * 2 * math.pi / 5
                d.ellipse([x + dx + 4 * math.cos(a) - 3, y + dy + 4 * math.sin(a) - 3,
                           x + dx + 4 * math.cos(a) + 3, y + dy + 4 * math.sin(a) + 3], fill=hexc(c))
            d.ellipse([x + dx - 2, y + dy - 2, x + dx + 2, y + dy + 2], fill=hexc("#FFC531"))
    wrap_draw(draw, img)
    return img


def ground_tropical():
    img = noise_layer(S, hexc("#F5DCA0"), 12, 13, 2, 1.5)
    rnd = random.Random(14)
    shells = [(rnd.randint(0, S), rnd.randint(0, S), rnd.uniform(0, 6.28)) for _ in range(40)]
    dots = [(rnd.randint(0, S), rnd.randint(0, S)) for _ in range(700)]

    def draw(d, dx, dy):
        for x, y in dots:
            d.point((x + dx, y + dy), fill=(190, 150, 90, 180))
        for x, y, a in shells:
            d.pieslice([x + dx - 7, y + dy - 7, x + dx + 7, y + dy + 7], math.degrees(a), math.degrees(a) + 180,
                       fill=hexc("#FFD3C9"), outline=hexc("#E0A090"))
    wrap_draw(draw, img)
    return img


def ground_desert():
    img = noise_layer(S, hexc("#EAB47A"), 14, 15, 4, 2)
    rnd = random.Random(16)
    cracks = []
    for _ in range(26):
        x, y = rnd.randint(0, S), rnd.randint(0, S)
        pts = [(x, y)]
        for _ in range(5):
            x += rnd.randint(-22, 22)
            y += rnd.randint(-22, 22)
            pts.append((x, y))
        cracks.append(pts)
    pebbles = [(rnd.randint(0, S), rnd.randint(0, S), rnd.randint(2, 5)) for _ in range(90)]

    def draw(d, dx, dy):
        for pts in cracks:
            d.line([(p[0] + dx, p[1] + dy) for p in pts], fill=(170, 110, 60, 150), width=2)
        for x, y, r in pebbles:
            d.ellipse([x + dx - r, y + dy - r, x + dx + r, y + dy + r], fill=(180, 120, 80, 200))
    wrap_draw(draw, img)
    return img


def ground_candy():
    img = noise_layer(S, hexc("#FFB8DD"), 8, 17, 8, 4)
    rnd = random.Random(18)
    spr = [(rnd.randint(0, S), rnd.randint(0, S), rnd.uniform(0, math.pi),
            rnd.choice(["#FFE066", "#2EE6FF", "#FFFFFF", "#A8E86A", "#B455F2", "#FF4A3D"])) for _ in range(260)]
    blobs = [(rnd.randint(0, S), rnd.randint(0, S), rnd.randint(18, 40)) for _ in range(14)]

    def draw(d, dx, dy):
        for x, y, r in blobs:
            d.ellipse([x + dx - r, y + dy - r, x + dx + r, y + dy + r], fill=(255, 255, 255, 50))
        for x, y, a, c in spr:
            ddx, ddy = 6 * math.cos(a), 6 * math.sin(a)
            d.line([x + dx - ddx, y + dy - ddy, x + dx + ddx, y + dy + ddy], fill=hexc(c), width=4)
    wrap_draw(draw, img)
    return img


# =========================================================== FX
def radial(size, inner=(255, 255, 255, 255), outer=(255, 255, 255, 0), power=1.6):
    img = Image.new("RGBA", (size, size))
    px = img.load()
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            r = min(1.0, math.hypot(x - c, y - c) / c)
            t = (1 - r) ** power
            px[x, y] = tuple(int(o + (i - o) * t) for i, o in zip(inner, outer))
    return img


def fx_textures():
    radial(128).save(f"{FX}/fx_soft_circle.png")
    radial(128, (0, 0, 0, 200), (0, 0, 0, 0), 1.2).save(f"{FX}/fx_blob_shadow.png")
    # star
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = []
    for i in range(10):
        r = 240 if i % 2 == 0 else 100
        a = -math.pi / 2 + i * math.pi / 5
        pts.append((256 + r * math.cos(a), 256 + r * math.sin(a)))
    d.polygon(pts, fill=(255, 255, 255, 255))
    img.resize((128, 128), Image.LANCZOS).save(f"{FX}/fx_star.png")
    # sparkle (4-point)
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.polygon([(256, 10), (290, 222), (502, 256), (290, 290), (256, 502), (222, 290), (10, 256), (222, 222)],
              fill=(255, 255, 255, 255))
    glow = radial(512, (255, 255, 255, 160), (255, 255, 255, 0), 3)
    img = Image.alpha_composite(glow, img)
    img.resize((128, 128), Image.LANCZOS).save(f"{FX}/fx_sparkle.png")
    # ring
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([30, 30, 482, 482], outline=(255, 255, 255, 255), width=36)
    img = img.filter(ImageFilter.GaussianBlur(6))
    img.resize((128, 128), Image.LANCZOS).save(f"{FX}/fx_ring.png")
    # speed line
    img = Image.new("RGBA", (32, 256), (0, 0, 0, 0))
    px = img.load()
    for y in range(256):
        for x in range(32):
            a = math.sin(math.pi * y / 255) * max(0, 1 - abs(x - 15.5) / 16) ** 2
            px[x, y] = (255, 255, 255, int(255 * a))
    img.save(f"{FX}/fx_speedline.png")
    # cloud
    img = Image.new("RGBA", (512, 256), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for (x, y, r) in ((140, 160, 80), (230, 120, 100), (330, 150, 85), (400, 175, 60), (90, 185, 55), (260, 185, 80)):
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, 255))
    d.rectangle([90, 185, 420, 235], fill=(255, 255, 255, 255))
    img = img.filter(ImageFilter.GaussianBlur(3))
    shade = Image.new("RGBA", img.size, (220, 230, 255, 0))
    img.save(f"{FX}/fx_cloud.png")
    # confetti square
    img = Image.new("RGBA", (64, 64), (255, 255, 255, 255))
    img.save(f"{FX}/fx_confetti.png")


def main():
    for name, fn in [("road_city", road_city), ("road_tropical", road_tropical), ("road_desert", road_desert),
                     ("road_candy", road_candy), ("ground_city", ground_city), ("ground_tropical", ground_tropical),
                     ("ground_desert", ground_desert), ("ground_candy", ground_candy)]:
        fn().convert("RGB").save(f"{ENV}/T_{name}.png")
        print("tex", name)
    fx_textures()
    print("fx done")


if __name__ == "__main__":
    main()
