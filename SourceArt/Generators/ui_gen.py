"""UI sprites, icons, logo, app icon and marketing art for BRAINROT RUN (Pillow)."""
import math
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

PROJ = os.path.join(os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..")), "Assets")
UI = PROJ + "/UI/Resources/UI"
APPICON = PROJ + "/UI/AppIcon"
MARKET = PROJ + "/UI/Marketing"
RENDERS = os.path.join(os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..")), "SourceArt", "Renders")
FONT = PROJ + "/Resources/Fonts/LilitaOne-Regular.ttf"
FONT2 = PROJ + "/Resources/Fonts/Fredoka-SemiBold.ttf"
OUTLINE = (42, 27, 61, 255)
for d in ("Logo", "Icons", "Buttons", "Panels", "Characters", "PowerUps", "Backgrounds", "FX"):
    os.makedirs(f"{UI}/{d}", exist_ok=True)
os.makedirs(APPICON, exist_ok=True)
os.makedirs(MARKET, exist_ok=True)


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def font(size, f=FONT):
    return ImageFont.truetype(f, size)


# ------------------------------------------------------------------ helpers
def dilate(alpha, r):
    if r <= 0:
        return alpha
    size = 2 * r + 1
    out = alpha
    # MaxFilter needs odd size <= ~ 51 for speed; iterate for large radii
    step = min(size, 31)
    remaining = r
    while remaining > 0:
        k = min(remaining, (step - 1) // 2)
        out = out.filter(ImageFilter.MaxFilter(2 * k + 1))
        remaining -= k
    return out


def add_outline(img, r, color=OUTLINE, soft=0):
    a = img.split()[3]
    big = dilate(a, r)
    if soft:
        big = big.filter(ImageFilter.GaussianBlur(soft))
    base = Image.new("RGBA", img.size, color)
    base.putalpha(big)
    return Image.alpha_composite(base, img)


def drop_shadow(img, offset=(0, 10), blur=8, color=(0, 0, 0, 110)):
    a = img.split()[3]
    sh = Image.new("RGBA", img.size, color[:3] + (0,))
    sh_a = a.point(lambda v: v * color[3] // 255)
    sh.putalpha(sh_a)
    sh = sh.filter(ImageFilter.GaussianBlur(blur))
    canvas = Image.new("RGBA", img.size, (0, 0, 0, 0))
    canvas.alpha_composite(sh, offset)
    return Image.alpha_composite(canvas, img)


def pad(img, p):
    out = Image.new("RGBA", (img.width + 2 * p, img.height + 2 * p), (0, 0, 0, 0))
    out.alpha_composite(img, (p, p))
    return out


def crop_alpha(img, margin=4):
    bb = img.split()[3].getbbox()
    if not bb:
        return img
    x0, y0, x1, y1 = bb
    return img.crop((max(0, x0 - margin), max(0, y0 - margin), min(img.width, x1 + margin), min(img.height, y1 + margin)))


def fit(img, size, margin=0.06):
    img = crop_alpha(img)
    s = size * (1 - 2 * margin)
    k = min(s / img.width, s / img.height)
    im = img.resize((max(1, int(img.width * k)), max(1, int(img.height * k))), Image.LANCZOS)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.alpha_composite(im, ((size - im.width) // 2, (size - im.height) // 2))
    return out


def vgradient(size, top, bottom):
    w, h = size
    g = Image.new("RGBA", (1, h))
    for y in range(h):
        t = y / max(h - 1, 1)
        g.putpixel((0, y), tuple(int(a + (b - a) * t) for a, b in zip(top, bottom)))
    return g.resize((w, h))


def rays(size, c1, c2, n=18, center=None, rot=0):
    w, h = size
    img = Image.new("RGBA", size, c1)
    d = ImageDraw.Draw(img)
    cx, cy = center or (w / 2, h / 2)
    R = math.hypot(w, h)
    for i in range(n):
        if i % 2:
            continue
        a0 = rot + 2 * math.pi * i / n
        a1 = rot + 2 * math.pi * (i + 1) / n
        d.polygon([(cx, cy), (cx + R * math.cos(a0), cy + R * math.sin(a0)), (cx + R * math.cos(a1), cy + R * math.sin(a1))], fill=c2)
    return img


def radial_glow(size, color, power=1.8):
    img = Image.new("RGBA", (size, size))
    px = img.load()
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            r = min(1.0, math.hypot(x - c, y - c) / c)
            a = int(color[3] * (1 - r) ** power)
            px[x, y] = color[:3] + (a,)
    return img


# ------------------------------------------------------------------ sprites (tintable white)
def rounded_sprite(size, radius, outline=8, lip=0, highlight=True, fill=(255, 255, 255, 255)):
    S4 = 4
    W = size * S4
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    o = outline * S4
    r = radius * S4
    d.rounded_rectangle([0, 0, W - 1, W - 1], radius=r, fill=OUTLINE if outline else fill)
    inner = [o, o, W - 1 - o, W - 1 - o - lip * S4]
    if lip:
        d.rounded_rectangle([o, o, W - 1 - o, W - 1 - o], radius=max(r - o, 1), fill=(178, 178, 186, 255))
    d.rounded_rectangle(inner, radius=max(r - o, 1), fill=fill)
    if highlight:
        hl = Image.new("RGBA", (W, W), (0, 0, 0, 0))
        hd = ImageDraw.Draw(hl)
        hd.rounded_rectangle([o + 10 * S4 // 2, o + 6 * S4 // 2, W - 1 - o - 10 * S4 // 2, o + (W - 2 * o) * 0.38],
                             radius=max(r - o - 8, 1), fill=(255, 255, 255, 90))
        # darken lower half slightly so tint shows depth
        sh = Image.new("RGBA", (W, W), (0, 0, 0, 0))
        sd = ImageDraw.Draw(sh)
        sd.rounded_rectangle([inner[0], inner[1] + (inner[3] - inner[1]) * 0.55, inner[2], inner[3]],
                             radius=max(r - o, 1), fill=(225, 225, 232, 255))
        img = Image.alpha_composite(img, sh)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle([inner[0], inner[1], inner[2], inner[1] + (inner[3] - inner[1]) * 0.6],
                            radius=max(r - o, 1), fill=fill)
        img = Image.alpha_composite(img, hl)
    return img.resize((size, size), Image.LANCZOS)


def circle_sprite(size, outline=8, lip=8):
    S4 = 4
    W = size * S4
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    o = outline * S4
    d.ellipse([0, 0, W - 1, W - 1], fill=OUTLINE)
    d.ellipse([o, o, W - 1 - o, W - 1 - o], fill=(178, 178, 186, 255))
    d.ellipse([o, o, W - 1 - o, W - 1 - o - lip * S4], fill=(255, 255, 255, 255))
    d.ellipse([o + W * 0.12, o + W * 0.06, W - 1 - o - W * 0.12, W * 0.42], fill=(255, 255, 255, 255))
    hl = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ImageDraw.Draw(hl).ellipse([W * 0.22, W * 0.1, W * 0.78, W * 0.36], fill=(255, 255, 255, 80))
    img = Image.alpha_composite(img, hl)
    return img.resize((size, size), Image.LANCZOS)


def make_sprites():
    rounded_sprite(160, 44, 8, 14).save(f"{UI}/Buttons/btn_rounded.png")       # border 56
    rounded_sprite(160, 44, 8, 0).save(f"{UI}/Buttons/btn_flat.png")           # border 56
    circle_sprite(160).save(f"{UI}/Buttons/btn_circle.png")
    rounded_sprite(192, 52, 9, 0, highlight=False).save(f"{UI}/Panels/panel.png")  # border 64
    rounded_sprite(128, 34, 0, 0, highlight=False).save(f"{UI}/Panels/panel_soft.png")  # border 40
    rounded_sprite(96, 46, 6, 0, highlight=False).save(f"{UI}/Panels/pill.png")  # border 46
    rounded_sprite(96, 40, 0, 0, highlight=False).save(f"{UI}/Panels/pill_fill.png")  # border 44
    # tab / ribbon
    rounded_sprite(160, 30, 7, 10).save(f"{UI}/Buttons/btn_tab.png")
    # badge dot
    b = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    ImageDraw.Draw(b).ellipse([2, 2, 61, 61], fill=OUTLINE)
    ImageDraw.Draw(b).ellipse([8, 8, 55, 55], fill=hexc("#FF3B4F"))
    b.save(f"{UI}/Icons/badge_dot.png")
    # rays + glow
    r = rays((512, 512), (255, 255, 255, 0), (255, 255, 255, 140), 24)
    mask = radial_glow(512, (255, 255, 255, 255), 0.9).split()[3]
    r.putalpha(ImageChops.multiply(r.split()[3], mask))
    r.save(f"{UI}/FX/ui_rays.png")
    radial_glow(256, (255, 255, 255, 230), 1.6).save(f"{UI}/FX/ui_glow.png")
    # white pixel for plain images
    Image.new("RGBA", (8, 8), (255, 255, 255, 255)).save(f"{UI}/Panels/white.png")
    # vertical gradient overlay (for readability over 3D)
    g = vgradient((8, 256), (0, 0, 0, 0), (0, 0, 0, 255))
    g.save(f"{UI}/Panels/gradient_v.png")
    # pattern background
    pat = Image.new("RGBA", (256, 256), (255, 255, 255, 0))
    d = ImageDraw.Draw(pat)
    for (x, y, k) in ((40, 40, 0), (170, 100, 1), (90, 190, 2), (220, 220, 0), (10, 150, 1)):
        if k == 0:
            pts = [(x + 18 * math.cos(-math.pi / 2 + i * math.pi / 5) * (1 if i % 2 == 0 else 0.45),
                    y + 18 * math.sin(-math.pi / 2 + i * math.pi / 5) * (1 if i % 2 == 0 else 0.45)) for i in range(10)]
            d.polygon(pts, fill=(255, 255, 255, 40))
        elif k == 1:
            d.ellipse([x - 10, y - 10, x + 10, y + 10], fill=(255, 255, 255, 34))
        else:
            d.rounded_rectangle([x - 14, y - 6, x + 14, y + 6], radius=6, fill=(255, 255, 255, 30))
    pat.save(f"{UI}/Backgrounds/pattern.png")


# ------------------------------------------------------------------ glyph icons
def glyph(name, draw_fn, size=128, outline=26, color=(255, 255, 255, 255)):
    W = 512
    mask = Image.new("L", (W, W), 0)
    d = ImageDraw.Draw(mask)
    draw_fn(d)
    fill = Image.new("RGBA", (W, W), color)
    fill.putalpha(mask)
    # subtle lower shade
    shade = vgradient((W, W), (255, 255, 255, 0), (0, 0, 0, 45))
    shade.putalpha(ImageChops.multiply(shade.split()[3], mask))
    fill = Image.alpha_composite(fill, shade)
    img = add_outline(pad(fill, 40), outline)
    img = img.resize((size, size), Image.LANCZOS)
    img.save(f"{UI}/Icons/icon_{name}.png")


def star_pts(cx, cy, ro, ri, n=5, rot=-math.pi / 2):
    return [(cx + (ro if i % 2 == 0 else ri) * math.cos(rot + i * math.pi / n),
             cy + (ro if i % 2 == 0 else ri) * math.sin(rot + i * math.pi / n)) for i in range(2 * n)]


def arrow_arc(d, cx, cy, r, w, a0, a1, head=True):
    d.arc([cx - r, cy - r, cx + r, cy + r], a0, a1, fill=255, width=w)
    if head:
        a = math.radians(a1)
        hx, hy = cx + r * math.cos(a), cy + r * math.sin(a)
        tang = a + math.pi / 2
        s = w * 1.3
        d.polygon([(hx + s * math.cos(tang), hy + s * math.sin(tang)),
                   (hx + s * 0.9 * math.cos(a), hy + s * 0.9 * math.sin(a)),
                   (hx - s * 0.9 * math.cos(a), hy - s * 0.9 * math.sin(a))], fill=255)


def make_icons():
    G = {}
    G["play"] = lambda d: d.polygon([(170, 110), (400, 256), (170, 402)], fill=255)
    G["pause"] = lambda d: (d.rounded_rectangle([150, 120, 230, 392], 24, fill=255), d.rounded_rectangle([282, 120, 362, 392], 24, fill=255))

    def gear(d):
        for i in range(8):
            a = i * math.pi / 4
            cx, cy = 256 + 150 * math.cos(a), 256 + 150 * math.sin(a)
            pts = []
            for dx, dy in ((-38, -40), (38, -40), (38, 40), (-38, 40)):
                pts.append((cx + dx * math.cos(a) - dy * math.sin(a), cy + dx * math.sin(a) + dy * math.cos(a)))
            d.polygon(pts, fill=255)
        d.ellipse([110, 110, 402, 402], fill=255)
        d.ellipse([200, 200, 312, 312], fill=0)
    G["settings"] = gear

    def cart(d):
        d.line([(70, 120), (130, 120), (180, 330), (390, 330)], fill=255, width=40, joint="curve")
        d.polygon([(150, 170), (430, 170), (390, 290), (180, 290)], fill=255)
        d.ellipse([170, 350, 240, 420], fill=255)
        d.ellipse([330, 350, 400, 420], fill=255)
    G["shop"] = cart

    def person(d):
        d.ellipse([186, 80, 326, 220], fill=255)
        d.rounded_rectangle([120, 240, 392, 440], 110, fill=255)
    G["character"] = person

    def missions(d):
        d.rounded_rectangle([110, 90, 402, 440], 40, fill=255)
        d.rounded_rectangle([190, 60, 322, 130], 26, fill=255)
        for k in range(3):
            y = 190 + k * 80
            d.line([(150, y), (180, y + 25), (225, y - 20)], fill=0, width=22, joint="curve")
            d.rounded_rectangle([250, y - 10, 360, y + 14], 12, fill=0)
    G["missions"] = missions

    def gift(d):
        d.rounded_rectangle([100, 220, 412, 440], 24, fill=255)
        d.rounded_rectangle([80, 160, 432, 240], 24, fill=255)
        d.rectangle([235, 160, 277, 440], fill=0)
        d.ellipse([150, 70, 260, 170], outline=255, width=34)
        d.ellipse([252, 70, 362, 170], outline=255, width=34)
    G["gift"] = gift

    def home(d):
        d.polygon([(256, 70), (450, 250), (390, 250), (390, 430), (122, 430), (122, 250), (62, 250)], fill=255)
        d.rounded_rectangle([220, 300, 292, 430], 14, fill=0)
    G["home"] = home

    def restart(d):
        arrow_arc(d, 256, 266, 140, 54, -60, 250)
    G["restart"] = restart

    def close(d):
        d.line([(140, 140), (372, 372)], fill=255, width=70)
        d.line([(372, 140), (140, 372)], fill=255, width=70)
    G["close"] = close

    def speaker(d):
        d.polygon([(90, 200), (170, 200), (270, 110), (270, 402), (170, 312), (90, 312)], fill=255)

    def sound_on(d):
        speaker(d)
        d.arc([220, 170, 360, 342], -50, 50, fill=255, width=36)
        d.arc([220, 110, 430, 402], -50, 50, fill=255, width=36)
    G["sound_on"] = sound_on

    def sound_off(d):
        speaker(d)
        d.line([(320, 200), (430, 310)], fill=255, width=40)
        d.line([(430, 200), (320, 310)], fill=255, width=40)
    G["sound_off"] = sound_off

    def note(d):
        d.ellipse([110, 320, 230, 420], fill=255)
        d.ellipse([290, 280, 410, 380], fill=255)
        d.rectangle([195, 120, 230, 370], fill=255)
        d.rectangle([375, 90, 410, 330], fill=255)
        d.polygon([(195, 120), (410, 80), (410, 150), (195, 190)], fill=255)
    G["music"] = note

    def note_off(d):
        note(d)
        d.line([(90, 90), (430, 430)], fill=0, width=70)
        d.line([(100, 100), (420, 420)], fill=255, width=36)
    G["music_off"] = note_off

    def back(d):
        d.polygon([(90, 256), (250, 110), (250, 200), (420, 200), (420, 312), (250, 312), (250, 402)], fill=255)
    G["back"] = back

    def lock(d):
        d.rounded_rectangle([110, 220, 402, 440], 40, fill=255)
        d.arc([160, 70, 352, 330], 180, 360, fill=255, width=50)
        d.line([(160, 200), (160, 230)], fill=255, width=50)
        d.line([(352, 200), (352, 230)], fill=255, width=50)
        d.ellipse([226, 280, 286, 340], fill=0)
        d.rectangle([244, 320, 268, 390], fill=0)
    G["lock"] = lock

    G["check"] = lambda d: d.line([(110, 260), (210, 370), (410, 140)], fill=255, width=80, joint="curve")
    G["star"] = lambda d: d.polygon(star_pts(256, 270, 210, 90), fill=255)

    def trophy(d):
        d.rounded_rectangle([150, 90, 362, 290], 60, fill=255)
        d.arc([70, 110, 210, 250], 90, 270, fill=255, width=34)
        d.arc([302, 110, 442, 250], 270, 90, fill=255, width=34)
        d.rectangle([230, 280, 282, 370], fill=255)
        d.rounded_rectangle([160, 360, 352, 430], 18, fill=255)
    G["trophy"] = trophy

    def video(d):
        d.rounded_rectangle([70, 130, 360, 382], 40, fill=255)
        d.polygon([(360, 220), (450, 160), (450, 352), (360, 292)], fill=255)
        d.polygon([(170, 190), (280, 256), (170, 322)], fill=0)
    G["video"] = video

    def heart(d):
        d.ellipse([90, 110, 270, 290], fill=255)
        d.ellipse([242, 110, 422, 290], fill=255)
        d.polygon([(100, 240), (412, 240), (256, 430)], fill=255)
    G["heart"] = heart

    G["arrow_left"] = lambda d: d.line([(320, 100), (170, 256), (320, 412)], fill=255, width=80, joint="curve")
    G["arrow_right"] = lambda d: d.line([(190, 100), (340, 256), (190, 412)], fill=255, width=80, joint="curve")

    def info(d):
        d.ellipse([216, 80, 296, 160], fill=255)
        d.rounded_rectangle([216, 200, 296, 430], 30, fill=255)
    G["info"] = info

    def vibrate(d):
        d.rounded_rectangle([180, 90, 332, 422], 30, fill=255)
        d.rounded_rectangle([205, 130, 307, 360], 10, fill=0)
        for s in (-1, 1):
            x = 256 + s * 120
            d.line([(x, 170), (x + s * 30, 210), (x, 250), (x + s * 30, 290), (x, 330)], fill=255, width=26)
    G["vibrate"] = vibrate

    def speed(d):
        d.pieslice([70, 110, 442, 482], 180, 360, fill=255)
        d.pieslice([140, 180, 372, 412], 180, 360, fill=0)
        d.line([(256, 300), (360, 180)], fill=255, width=40)
        d.ellipse([226, 270, 286, 330], fill=255)
    G["fps"] = speed

    def calendar(d):
        d.rounded_rectangle([90, 120, 422, 430], 40, fill=255)
        d.rectangle([90, 190, 422, 215], fill=0)
        for x in (170, 342):
            d.rounded_rectangle([x - 18, 80, x + 18, 160], 14, fill=255)
        for r in range(2):
            for c in range(3):
                d.rounded_rectangle([140 + c * 85, 250 + r * 75, 190 + c * 85, 295 + r * 75], 8, fill=0)
    G["calendar"] = calendar

    def crown(d):
        d.polygon([(80, 380), (100, 150), (190, 260), (256, 110), (322, 260), (412, 150), (432, 380)], fill=255)
        d.rounded_rectangle([80, 370, 432, 430], 16, fill=255)
    G["crown"] = crown

    G["plus"] = lambda d: (d.rounded_rectangle([216, 100, 296, 412], 30, fill=255), d.rounded_rectangle([100, 216, 412, 296], 30, fill=255))

    def bolt(d):
        d.polygon([(290, 60), (130, 290), (240, 290), (210, 450), (380, 210), (270, 210)], fill=255)
    G["bolt"] = bolt

    def upgrade(d):
        d.polygon([(256, 80), (420, 260), (320, 260), (320, 430), (192, 430), (192, 260), (92, 260)], fill=255)
    G["upgrade"] = upgrade

    def palette(d):
        d.ellipse([80, 90, 432, 420], fill=255)
        for (x, y) in ((170, 190), (250, 150), (330, 190), (350, 280)):
            d.ellipse([x - 30, y - 30, x + 30, y + 30], fill=0)
        d.ellipse([150, 280, 240, 370], fill=0)
    G["skin"] = palette

    def shield_g(d):
        d.polygon([(256, 70), (420, 130), (400, 300), (256, 440), (112, 300), (92, 130)], fill=255)
    G["shield"] = shield_g

    def privacy(d):
        shield_g(d)
        d.line([(180, 260), (240, 320), (340, 200)], fill=0, width=40, joint="curve")
    G["privacy"] = privacy

    def distance(d):
        d.polygon([(256, 60), (380, 250), (310, 250), (330, 450), (182, 450), (202, 250), (132, 250)], fill=255)
    G["distance"] = distance

    for name, fn in G.items():
        glyph(name, fn)


# ------------------------------------------------------------------ renders -> icons
def make_render_icons():
    import glob
    for f in glob.glob(f"{RENDERS}/char_*.png"):
        name = os.path.basename(f)[:-4]  # char_<id>_<skin>
        img = Image.open(f).convert("RGBA")
        img = fit(img, 480, 0.04)
        img = add_outline(pad(img, 16), 10)
        img = img.resize((256, 256), Image.LANCZOS)
        img.save(f"{UI}/Characters/{name}.png")
    for name in ("pu_magnet", "pu_shield", "pu_turbo", "pu_multiplier"):
        img = Image.open(f"{RENDERS}/icon_{name}.png").convert("RGBA")
        img = add_outline(pad(fit(img, 460, 0.05), 20), 12).resize((256, 256), Image.LANCZOS)
        img.save(f"{UI}/PowerUps/{name}.png")
    for name, size in (("coin", 128), ("chest", 256), ("gift_box", 256), ("coin_pile", 256)):
        img = Image.open(f"{RENDERS}/icon_{name}.png").convert("RGBA")
        img = add_outline(pad(fit(img, 460, 0.05), 20), 14).resize((size, size), Image.LANCZOS)
        img.save(f"{UI}/Icons/icon_{name}.png")


# ------------------------------------------------------------------ logo
def text_layer(text, size, top, bottom, f=FONT, extrude=0, extrude_color=None):
    fnt = font(size, f)
    bbox = fnt.getbbox(text)
    w, h = bbox[2] - bbox[0] + 40, bbox[3] - bbox[1] + 40
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).text((20 - bbox[0], 20 - bbox[1]), text, font=fnt, fill=255)
    grad = vgradient((w, h), top, bottom)
    grad.putalpha(mask)
    hl = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    hm = Image.new("L", (w, h), 0)
    ImageDraw.Draw(hm).rectangle([0, 0, w, int(h * 0.42)], fill=70)
    hl.putalpha(ImageChops.multiply(hm, mask))
    layer = Image.alpha_composite(grad, hl)
    return layer, mask


def make_logo():
    W, H = 1900, 980
    l1, m1 = text_layer("BRAINROT", 300, hexc("#FF7AE0"), hexc("#FF3E8A"))
    l2, m2 = text_layer("RUN!", 420, hexc("#FFE45C"), hexc("#FF8A1F"))
    l2 = l2.rotate(6, resample=Image.BICUBIC, expand=True)

    def stamp(layer, pos, extr=22, extr_col=hexc("#7A1E5A")):
        a = layer.split()[3]
        ex = Image.new("RGBA", layer.size, extr_col)
        ex.putalpha(a)
        tmp = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for k in range(extr, 0, -2):
            tmp.alpha_composite(ex, (pos[0], pos[1] + k))
        tmp.alpha_composite(layer, pos)
        return tmp

    x1 = (W - l1.width) // 2 - 120
    t1 = stamp(l1, (x1, 150))
    t2 = stamp(l2, ((W - l2.width) // 2 - 30, 430), 26, hexc("#9A3A00"))
    combo = Image.alpha_composite(t1, t2)
    # speed lines left of RUN
    sl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(sl)
    for k, (y, ln) in enumerate(((600, 260), (680, 330), (760, 220))):
        x0 = (W - l2.width) // 2 - 60 - ln
        d.rounded_rectangle([x0, y, x0 + ln, y + 34], 17, fill=(255, 255, 255, 255))
    combo = Image.alpha_composite(sl, combo)
    # cartoon brain mascot top-right
    br = Image.new("RGBA", (300, 300), (0, 0, 0, 0))
    bd = ImageDraw.Draw(br)
    for (x, y, r) in ((110, 120, 70), (170, 100, 72), (210, 150, 62), (90, 170, 60), (150, 175, 70), (205, 195, 50)):
        bd.ellipse([x - r, y - r, x + r, y + r], fill=hexc("#FF9AC8"))
    for pts in (((90, 110), (120, 90), (150, 120), (180, 95), (215, 125)), ((80, 170), (115, 150), (150, 175), (190, 160), (225, 180)),
                ((150, 60), (150, 230))):
        bd.line(pts, fill=hexc("#E05A9A"), width=10, joint="curve")
    for ex in (125, 185):
        bd.ellipse([ex - 26, 120 - 26, ex + 26, 120 + 26], fill=(255, 255, 255, 255))
        bd.ellipse([ex - 11, 126 - 13, ex + 13, 126 + 13], fill=hexc("#1B1B24"))
        bd.ellipse([ex + 2, 115, ex + 10, 123], fill=(255, 255, 255, 255))
    bd.arc([125, 165, 195, 215], 10, 170, fill=hexc("#4A1520"), width=9)
    br = br.rotate(-12, resample=Image.BICUBIC, expand=True)
    combo.alpha_composite(br, (x1 + l1.width - 60, 10))
    combo = add_outline(combo, 16)
    combo = drop_shadow(combo, (0, 16), 10, (40, 10, 50, 120))
    combo = crop_alpha(combo, 10)
    combo.save(f"{UI}/Logo/logo.png")
    small = combo.copy()
    small.thumbnail((800, 800), Image.LANCZOS)
    small.save(f"{UI}/Logo/logo_small.png")
    return combo


# ------------------------------------------------------------------ scenes / marketing
def road_perspective(img, horizon_y, color_road="#3E414B", color_side="#6CCB5F", lines="#FFF6D0"):
    W, H = img.size
    d = ImageDraw.Draw(img)
    d.rectangle([0, horizon_y, W, H], fill=hexc(color_side))
    cx = W / 2
    d.polygon([(cx - W * 0.05, horizon_y), (cx + W * 0.05, horizon_y), (cx + W * 0.75, H), (cx - W * 0.75, H)], fill=hexc(color_road))
    for s in (-1, 1):
        d.polygon([(cx + s * W * 0.05, horizon_y), (cx + s * W * 0.058, horizon_y), (cx + s * W * 0.86, H), (cx + s * W * 0.75, H)], fill=hexc("#C9CDD6"))
    for lane in (-1 / 3, 1 / 3):
        for k in range(10):
            t0 = (k / 10) ** 1.8
            t1 = ((k + 0.5) / 10) ** 1.8
            y0 = horizon_y + (H - horizon_y) * t0
            y1 = horizon_y + (H - horizon_y) * t1
            x0 = cx + lane * (W * 0.1 + (W * 1.5 - W * 0.1) * t0) / 2
            x1 = cx + lane * (W * 0.1 + (W * 1.5 - W * 0.1) * t1) / 2
            w0 = 2 + 18 * t0
            w1 = 2 + 18 * t1
            d.polygon([(x0 - w0, y0), (x0 + w0, y0), (x1 + w1, y1), (x1 - w1, y1)], fill=hexc(lines))
    return img


def city_skyline(img, horizon_y, seed=3):
    import random
    rnd = random.Random(seed)
    W, H = img.size
    d = ImageDraw.Draw(img)
    cols = ["#FFB3A6", "#9AD9FF", "#FFE58A", "#C9A8FF", "#9AF0C9", "#FF9EC8"]
    x = -20
    while x < W:
        w = rnd.randint(60, 140)
        h = rnd.randint(120, 360)
        if abs(x + w / 2 - W / 2) < W * 0.12:
            h = rnd.randint(40, 120)
        c = hexc(rnd.choice(cols))
        d.rounded_rectangle([x, horizon_y - h, x + w, horizon_y + 5], 10, fill=c, outline=OUTLINE, width=5)
        for wy in range(int(horizon_y - h + 20), int(horizon_y - 20), 40):
            for wx in range(x + 14, x + w - 20, 30):
                d.rectangle([wx, wy, wx + 14, wy + 20], fill=(255, 255, 255, 170))
        x += w + rnd.randint(-10, 20)


def lineup_img():
    li = Image.open(f"{RENDERS}/lineup.png").convert("RGBA")
    li = crop_alpha(li, 8)
    return add_outline(li, 6)


def make_marketing(logo):
    lineup = lineup_img()
    # ---- loading screen 1080x1920
    W, H = 1080, 1920
    bg = vgradient((W, H), hexc("#5BB8FF"), hexc("#FFD6F0"))
    r = rays((W, H), (255, 255, 255, 0), (255, 255, 255, 40), 22, (W / 2, 640))
    bg = Image.alpha_composite(bg, r)
    city_skyline(bg, 1180)
    road_perspective(bg, 1180)
    li = lineup.copy()
    li.thumbnail((W * 1.0, 600), Image.LANCZOS)
    bg.alpha_composite(li, ((W - li.width) // 2, 1300))
    lg = logo.copy()
    lg.thumbnail((int(W * 0.9), 700), Image.LANCZOS)
    bg.alpha_composite(lg, ((W - lg.width) // 2, 230))
    d = ImageDraw.Draw(bg)
    f = font(34, FONT2)
    txt = "Created by AbdouTP"
    tw = d.textlength(txt, font=f)
    d.text(((W - tw) / 2 + 2, H - 78 + 2), txt, font=f, fill=(0, 0, 0, 90))
    d.text(((W - tw) / 2, H - 78), txt, font=f, fill=(255, 255, 255, 230))
    bg.convert("RGB").save(f"{UI}/Backgrounds/loading_screen.png", quality=92)
    # ---- menu background (no logo, softer)
    mb = vgradient((W, H), hexc("#5BB8FF"), hexc("#FFE3F5"))
    mb = Image.alpha_composite(mb, rays((W, H), (255, 255, 255, 0), (255, 255, 255, 34), 22, (W / 2, 900)))
    mb.convert("RGB").save(f"{UI}/Backgrounds/menu_background.png", quality=90)
    # ---- Google Play feature graphic 1024x500
    W, H = 1024, 500
    bn = vgradient((W, H), hexc("#7B3FD6"), hexc("#FF4FA0"))
    bn = Image.alpha_composite(bn, rays((W, H), (255, 255, 255, 0), (255, 255, 255, 38), 26, (300, 250)))
    lg = logo.copy()
    lg.thumbnail((520, 360), Image.LANCZOS)
    bn.alpha_composite(lg, (20, (H - lg.height) // 2))
    li = lineup.copy()
    li = li.crop((li.width * 0.3, 0, li.width, li.height))
    li.thumbnail((560, 400), Image.LANCZOS)
    bn.alpha_composite(li, (W - li.width - 6, H - li.height - 10))
    bn.convert("RGB").save(f"{MARKET}/feature_graphic_1024x500.png", quality=94)
    bn.convert("RGB").save(f"{MARKET}/banner_promo.png", quality=94)
    # ---- presentation / key art 1920x1080
    W, H = 1920, 1080
    ka = vgradient((W, H), hexc("#4FB0FF"), hexc("#FFD9F2"))
    ka = Image.alpha_composite(ka, rays((W, H), (255, 255, 255, 0), (255, 255, 255, 36), 28, (W / 2, 380)))
    city_skyline(ka, 700, 9)
    road_perspective(ka, 700)
    li = lineup.copy()
    li.thumbnail((W * 0.92, 520), Image.LANCZOS)
    ka.alpha_composite(li, ((W - li.width) // 2, H - li.height - 30))
    lg = logo.copy()
    lg.thumbnail((900, 470), Image.LANCZOS)
    ka.alpha_composite(lg, ((W - lg.width) // 2, 30))
    ka.convert("RGB").save(f"{MARKET}/key_art_1920x1080.png", quality=94)


def make_app_icon():
    S = 1024
    bg = rays((S, S), hexc("#FF4FA0"), hexc("#FF7CC4"), 20)
    glow = radial_glow(S, (255, 240, 120, 210), 1.3)
    bg = Image.alpha_composite(bg, glow)
    bg.convert("RGB").save(f"{APPICON}/app_icon_background.png")
    ch = Image.open(f"{RENDERS}/jump_pomodoro.png").convert("RGBA")
    ch = add_outline(pad(fit(ch, 1000, 0.02), 30), 18)
    # adaptive foreground: content inside central ~62%
    fg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    c = ch.copy()
    c.thumbnail((int(S * 0.62), int(S * 0.62)), Image.LANCZOS)
    fg.alpha_composite(c, ((S - c.width) // 2, (S - c.height) // 2 + 10))
    fg.save(f"{APPICON}/app_icon_foreground.png")
    full = bg.copy()
    c2 = ch.copy()
    c2.thumbnail((int(S * 0.86), int(S * 0.86)), Image.LANCZOS)
    # speed lines
    d = ImageDraw.Draw(full)
    for k, (y, ln) in enumerate(((330, 260), (470, 330), (610, 230))):
        d.rounded_rectangle([40, y, 40 + ln, y + 40], 20, fill=(255, 255, 255, 200))
    full.alpha_composite(c2, ((S - c2.width) // 2 + 40, (S - c2.height) // 2 + 20))
    full.convert("RGB").save(f"{APPICON}/app_icon_1024.png")
    full.convert("RGB").resize((512, 512), Image.LANCZOS).save(f"{MARKET}/play_store_icon_512.png")
    # round variant
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).ellipse([0, 0, S - 1, S - 1], fill=255)
    rnd = full.copy()
    rnd.putalpha(m)
    rnd.save(f"{APPICON}/app_icon_round.png")


if __name__ == "__main__":
    make_sprites()
    print("sprites")
    make_icons()
    print("icons")
    make_render_icons()
    print("render icons")
    logo = make_logo()
    print("logo")
    make_app_icon()
    print("app icon")
    make_marketing(logo)
    print("marketing")
