"""Draws the Sealy Bounce UI sprites. Run:  python Tools/gen_ui.py
Output goes to Assets/UI/Sealy. Re-run after changing colours or shapes; Unity re-imports the PNGs.
"""
import math
import os
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "UI", "Sealy")
FONT = os.path.join(ROOT, "Assets", "Font", "Insanibc.ttf")
SS = 4  # supersampling factor

NAVY = (22, 36, 58, 255)


def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def finish(img, name):
    w, h = img.size
    out = img.resize((w // SS, h // SS), Image.LANCZOS)
    os.makedirs(OUT, exist_ok=True)
    out.save(os.path.join(OUT, name + ".png"))
    return out


def rrect(draw, box, r, fill):
    x0, y0, x1, y1 = [v * SS for v in box]
    draw.rounded_rectangle((x0, y0, x1, y1), radius=r * SS, fill=fill)


def vgrad(size, top, bottom):
    """Vertical gradient image."""
    w, h = size
    g = Image.new("RGBA", (1, h))
    for y in range(h):
        t = y / max(1, h - 1)
        g.putpixel((0, y), tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(4)))
    return g.resize((w, h))


def masked(fill_img, mask):
    out = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    out.paste(fill_img, (0, 0), mask)
    return out


def dilate(mask, px):
    """Grow a mask by px (in output pixels)."""
    out = mask
    left = px * SS
    while left > 0:
        step = min(left, 6)
        out = out.filter(ImageFilter.MaxFilter(step * 2 + 1))
        left -= step
    return out


def outlined(layer, px, colour=NAVY):
    """Puts a uniform outline behind any RGBA layer."""
    alpha = layer.split()[3]
    grown = dilate(alpha, px)
    base = Image.new("RGBA", layer.size, colour[:3] + (0,))
    base.putalpha(grown.point(lambda a: a * colour[3] // 255))
    return Image.alpha_composite(base, layer)


def gloss(img, box, r, alpha):
    """Blends a white highlight strip onto the image."""
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    rrect(ImageDraw.Draw(layer), box, r, (255, 255, 255, alpha))
    return Image.alpha_composite(img, layer)


def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c[:3]) + (255,)


# ---------------------------------------------------------------- buttons
def button(name, base):
    w, h = 160, 150
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    rrect(d, (0, 8, w, h), 34, NAVY)                      # outline + drop
    rrect(d, (6, 20, w - 6, h - 6), 28, shade(base, 0.62))  # lip
    rrect(d, (6, 6, w - 6, h - 22), 28, base)             # face base
    face = Image.new("L", img.size, 0)
    rrect(ImageDraw.Draw(face), (6, 6, w - 6, h - 22), 28, 255)
    grad = vgrad(img.size, shade(base, 1.22), shade(base, 0.95))
    img = Image.alpha_composite(img, masked(grad, face))
    img = gloss(img, (20, 14, w - 20, 26), 6, 120)
    finish(img, name)


# ---------------------------------------------------------------- panels
def panel_card():
    w, h = 200, 200
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    rrect(d, (0, 0, w, h), 44, NAVY)
    rrect(d, (8, 8, w - 8, h - 8), 36, (232, 208, 160, 255))
    rrect(d, (8, 8, w - 8, h - 18), 36, (255, 246, 224, 255))
    rrect(d, (20, 20, w - 20, h - 30), 26, (255, 251, 240, 255))
    finish(img, "panel_card")


def panel_ice():
    w, h = 200, 200
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    rrect(d, (0, 0, w, h), 44, NAVY)
    rrect(d, (8, 8, w - 8, h - 8), 36, (52, 110, 168, 255))
    rrect(d, (8, 8, w - 8, h - 18), 36, (78, 150, 212, 255))
    face = Image.new("L", img.size, 0)
    rrect(ImageDraw.Draw(face), (16, 16, w - 16, h - 26), 30, 255)
    img = Image.alpha_composite(img, masked(vgrad(img.size, (150, 212, 250, 255), (92, 164, 224, 255)), face))
    finish(img, "panel_ice")


def ribbon(name, base):
    w, h = 240, 110
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    rrect(d, (0, 4, w, h), 40, NAVY)
    rrect(d, (6, 16, w - 6, h - 6), 34, shade(base, 0.62))
    face = Image.new("L", img.size, 0)
    rrect(ImageDraw.Draw(face), (6, 10, w - 6, h - 18), 34, 255)
    img = Image.alpha_composite(img, masked(vgrad(img.size, shade(base, 1.2), shade(base, 0.95)), face))
    img = gloss(img, (26, 18, w - 26, 28), 5, 110)
    finish(img, name)


def pill_dark():
    w, h = 96, 96
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    rrect(d, (0, 0, w, h), 46, (255, 255, 255, 70))
    rrect(d, (3, 3, w - 3, h - 3), 43, (14, 26, 46, 215))
    finish(img, "pill_dark")


def bars():
    w, h = 72, 56
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    rrect(d, (0, 0, w, h), 26, NAVY)
    rrect(d, (6, 6, w - 6, h - 6), 20, (10, 20, 36, 255))
    rrect(d, (6, 6, w - 6, 22), 14, (30, 48, 76, 255))
    finish(img, "bar_bg")

    w, h = 48, 44
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    rrect(d, (0, 0, w, h), 20, (215, 215, 215, 255))
    rrect(d, (0, 0, w, h - 10), 20, (255, 255, 255, 255))
    rrect(d, (8, 6, w - 8, 13), 4, (255, 255, 255, 255))
    finish(img, "bar_fill")


# ---------------------------------------------------------------- icons
def icon(name, paint, size=128, outline=7):
    layer = canvas(size, size)
    paint(ImageDraw.Draw(layer), size * SS)
    finish(outlined(layer, outline), name)


def fish(d, s):
    body = (255, 150, 60, 255)
    d.polygon([(0.10 * s, 0.26 * s), (0.36 * s, 0.50 * s), (0.10 * s, 0.74 * s)], fill=(240, 112, 40, 255))
    d.ellipse((0.24 * s, 0.24 * s, 0.90 * s, 0.76 * s), fill=body)
    d.pieslice((0.30 * s, 0.30 * s, 0.86 * s, 0.86 * s), 20, 160, fill=(255, 196, 120, 255))
    d.polygon([(0.48 * s, 0.26 * s), (0.66 * s, 0.10 * s), (0.70 * s, 0.30 * s)], fill=(240, 112, 40, 255))
    d.ellipse((0.68 * s, 0.36 * s, 0.80 * s, 0.48 * s), fill=(255, 255, 255, 255))
    d.ellipse((0.72 * s, 0.39 * s, 0.79 * s, 0.46 * s), fill=NAVY)


def lock(d, s):
    w = int(0.085 * s)
    d.arc((0.28 * s, 0.10 * s, 0.72 * s, 0.62 * s), 180, 360, fill=(200, 210, 224, 255), width=w)
    d.rectangle((0.28 * s, 0.34 * s, 0.28 * s + w, 0.50 * s), fill=(200, 210, 224, 255))
    d.rectangle((0.72 * s - w, 0.34 * s, 0.72 * s, 0.50 * s), fill=(200, 210, 224, 255))
    d.rounded_rectangle((0.18 * s, 0.44 * s, 0.82 * s, 0.90 * s), radius=0.09 * s, fill=(255, 196, 50, 255))
    d.rounded_rectangle((0.18 * s, 0.44 * s, 0.82 * s, 0.56 * s), radius=0.06 * s, fill=(255, 224, 120, 255))
    d.ellipse((0.43 * s, 0.56 * s, 0.57 * s, 0.70 * s), fill=NAVY)
    d.polygon([(0.47 * s, 0.64 * s), (0.53 * s, 0.64 * s), (0.56 * s, 0.82 * s), (0.44 * s, 0.82 * s)], fill=NAVY)


def gear(d, s):
    c = s / 2
    pts = []
    teeth = 8
    for i in range(teeth * 4):
        a = 2 * math.pi * i / (teeth * 4) - math.pi / teeth / 2
        r = 0.44 * s if i % 4 in (0, 1) else 0.33 * s
        pts.append((c + r * math.cos(a), c + r * math.sin(a)))
    d.polygon(pts, fill=(236, 242, 250, 255))
    d.ellipse((c - 0.27 * s, c - 0.27 * s, c + 0.27 * s, c + 0.27 * s), fill=(196, 208, 226, 255))
    d.ellipse((c - 0.13 * s, c - 0.13 * s, c + 0.13 * s, c + 0.13 * s), fill=NAVY)


def note(d, s):
    col = (255, 255, 255, 255)
    w = int(0.07 * s)
    d.rectangle((0.36 * s, 0.18 * s, 0.36 * s + w, 0.72 * s), fill=col)
    d.rectangle((0.76 * s, 0.12 * s, 0.76 * s + w, 0.66 * s), fill=col)
    d.polygon([(0.36 * s, 0.18 * s), (0.76 * s + w, 0.12 * s), (0.76 * s + w, 0.28 * s), (0.36 * s, 0.34 * s)], fill=col)
    d.ellipse((0.16 * s, 0.62 * s, 0.44 * s, 0.84 * s), fill=col)
    d.ellipse((0.56 * s, 0.56 * s, 0.84 * s, 0.78 * s), fill=col)


def speaker(d, s):
    col = (255, 255, 255, 255)
    d.rectangle((0.14 * s, 0.38 * s, 0.32 * s, 0.62 * s), fill=col)
    d.polygon([(0.30 * s, 0.38 * s), (0.54 * s, 0.18 * s), (0.54 * s, 0.82 * s), (0.30 * s, 0.62 * s)], fill=col)
    w = int(0.065 * s)
    d.arc((0.44 * s, 0.32 * s, 0.72 * s, 0.68 * s), -55, 55, fill=col, width=w)
    d.arc((0.40 * s, 0.18 * s, 0.90 * s, 0.82 * s), -50, 50, fill=col, width=w)


def pause(d, s):
    col = (255, 255, 255, 255)
    d.rounded_rectangle((0.24 * s, 0.20 * s, 0.43 * s, 0.80 * s), radius=0.05 * s, fill=col)
    d.rounded_rectangle((0.57 * s, 0.20 * s, 0.76 * s, 0.80 * s), radius=0.05 * s, fill=col)


def back(d, s):
    col = (255, 255, 255, 255)
    d.polygon([(0.14 * s, 0.50 * s), (0.50 * s, 0.18 * s), (0.50 * s, 0.38 * s), (0.86 * s, 0.38 * s),
               (0.86 * s, 0.62 * s), (0.50 * s, 0.62 * s), (0.50 * s, 0.82 * s)], fill=col)


# ---------------------------------------------------------------- particles
def radial(name, size, colour, inner=0.0, power=1.6):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    px = img.load()
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            r = math.hypot(x - c, y - c) / c
            a = 0 if r >= 1 else (1 if r <= inner else (1 - (r - inner) / (1 - inner)) ** power)
            px[x, y] = colour + (int(255 * a),)
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, name + ".png"))


def bubble():
    s = 64
    img = canvas(s, s)
    d = ImageDraw.Draw(img)
    S = s * SS
    d.ellipse((2 * SS, 2 * SS, S - 2 * SS, S - 2 * SS), fill=(255, 255, 255, 70))
    d.ellipse((2 * SS, 2 * SS, S - 2 * SS, S - 2 * SS), outline=(255, 255, 255, 235), width=4 * SS)
    d.ellipse((0.24 * S, 0.20 * S, 0.44 * S, 0.36 * S), fill=(255, 255, 255, 235))
    finish(img, "fx_bubble")


def star4():
    s = 64
    img = canvas(s, s)
    d = ImageDraw.Draw(img)
    S = s * SS
    c = S / 2
    pts = []
    for i in range(8):
        a = math.pi / 4 * i - math.pi / 2
        r = 0.48 * S if i % 2 == 0 else 0.16 * S
        pts.append((c + r * math.cos(a), c + r * math.sin(a)))
    d.polygon(pts, fill=(255, 255, 255, 255))
    finish(img, "fx_star")


def chip():
    """Small solid rectangle for crate splinters and confetti."""
    img = canvas(20, 14)
    rrect(ImageDraw.Draw(img), (1, 1, 19, 13), 3, (255, 255, 255, 255))
    finish(img, "fx_chip")


def vignette():
    s = 256
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    px = img.load()
    c = (s - 1) / 2
    for y in range(s):
        for x in range(s):
            r = max(abs(x - c), abs(y - c)) / c * 0.55 + math.hypot(x - c, y - c) / (c * 1.414) * 0.45
            a = max(0.0, (r - 0.55) / 0.45) ** 1.8
            px[x, y] = (255, 255, 255, int(255 * min(1, a)))
    img.save(os.path.join(OUT, "fx_vignette.png"))


# ---------------------------------------------------------------- logo
def text_mask(text, size, offsets=None, spacing=6):
    font = ImageFont.truetype(FONT, size * SS)
    widths = [font.getbbox(ch)[2] for ch in text]
    total = sum(widths) + spacing * SS * (len(text) - 1)
    asc = font.getbbox("B")[3]
    pad = 60 * SS
    mask = Image.new("L", (total + pad * 2, asc + pad * 2), 0)
    d = ImageDraw.Draw(mask)
    x = pad
    for i, ch in enumerate(text):
        dy = (offsets[i] if offsets else 0) * SS
        d.text((x, pad - font.getbbox("B")[1] + dy), ch, font=font, fill=255)
        x += widths[i] + spacing * SS
    return mask


def logo_line(text, size, top, bottom, offsets=None):
    mask = text_mask(text, size, offsets)
    fill = masked(vgrad(mask.size, top, bottom), mask)
    # glossy top half
    gloss = Image.new("L", mask.size, 0)
    ImageDraw.Draw(gloss).rectangle((0, 0, mask.size[0], int(mask.size[1] * 0.46)), fill=70)
    white = Image.new("RGBA", mask.size, (255, 255, 255, 0))
    white.putalpha(ImageChops.multiply(gloss, mask))
    fill = Image.alpha_composite(fill, white)
    out = outlined(fill, 9)
    # drop shadow
    alpha = out.split()[3]
    shadow = Image.new("RGBA", out.size, (10, 20, 36, 0))
    shadow.putalpha(ImageChops.offset(alpha, 0, 12 * SS).point(lambda a: a * 200 // 255))
    out = Image.alpha_composite(shadow, out)
    return outlined(out, 5, (255, 255, 255, 255))


def logo():
    a = logo_line("SEALY", 170, (255, 255, 255, 255), (150, 214, 255, 255))
    b = logo_line("BOUNCE", 190, (255, 232, 110, 255), (255, 150, 40, 255), offsets=[0, -16, 0, -16, 0, -16])
    w = max(a.size[0], b.size[0])
    gap = -74 * SS
    h = a.size[1] + b.size[1] + gap
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    img.alpha_composite(a, ((w - a.size[0]) // 2, 0))
    img.alpha_composite(b, ((w - b.size[0]) // 2, a.size[1] + gap))
    box = img.getbbox()
    img = img.crop(box)
    out = img.resize((img.size[0] // SS, img.size[1] // SS), Image.LANCZOS)
    out.save(os.path.join(OUT, "logo.png"))


# ---------------------------------------------------------------- drag stick
def stick():
    # Base: a see-through dish with a pale rim and four small arrows.
    s = 256
    img = canvas(s, s)
    d = ImageDraw.Draw(img)
    S = s * SS
    d.ellipse((0, 0, S, S), fill=(14, 26, 46, 120))
    d.ellipse((0, 0, S, S), outline=(255, 255, 255, 150), width=7 * SS)
    d.ellipse((30 * SS, 30 * SS, S - 30 * SS, S - 30 * SS), outline=(255, 255, 255, 40), width=3 * SS)
    c = S / 2
    for ang in (0, 90, 180, 270):
        a = math.radians(ang)
        ux, uy = math.cos(a), math.sin(a)
        px, py = -uy, ux
        tip, back, half = 0.43 * S, 0.34 * S, 0.055 * S
        d.polygon([(c + ux * tip, c + uy * tip),
                   (c + ux * back + px * half, c + uy * back + py * half),
                   (c + ux * back - px * half, c + uy * back - py * half)], fill=(255, 255, 255, 170))
    finish(img, "stick_base")

    # Knob: a glossy blue ball with the same navy outline as the buttons.
    s = 128
    img = canvas(s, s)
    d = ImageDraw.Draw(img)
    S = s * SS
    d.ellipse((0, 0, S, S), fill=NAVY)
    d.ellipse((7 * SS, 7 * SS, S - 7 * SS, S - 7 * SS), fill=(52, 118, 186, 255))
    face = Image.new("L", (S, S), 0)
    ImageDraw.Draw(face).ellipse((7 * SS, 7 * SS, S - 7 * SS, S - 15 * SS), fill=255)
    img.alpha_composite(masked(vgrad((S, S), (132, 204, 255, 255), (74, 160, 236, 255)), face))
    hi = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(hi).ellipse((0.24 * S, 0.13 * S, 0.76 * S, 0.44 * S), fill=(255, 255, 255, 80))
    img.alpha_composite(hi)
    finish(img, "stick_knob")


def main():
    stick()
    button("btn_green", (98, 208, 96, 255))
    button("btn_yellow", (255, 196, 52, 255))
    button("btn_blue", (84, 172, 240, 255))
    button("btn_red", (240, 100, 92, 255))
    button("btn_grey", (170, 180, 194, 255))
    panel_card()
    panel_ice()
    ribbon("ribbon_blue", (70, 150, 228, 255))
    ribbon("ribbon_red", (232, 92, 84, 255))
    ribbon("ribbon_gold", (255, 190, 50, 255))
    pill_dark()
    bars()
    icon("icon_fish", fish)
    icon("icon_lock", lock)
    icon("icon_gear", gear)
    icon("icon_music", note)
    icon("icon_sound", speaker)
    icon("icon_pause", pause)
    icon("icon_back", back)
    radial("fx_soft", 64, (255, 255, 255))
    radial("fx_dot", 32, (255, 255, 255), inner=0.7, power=1.0)
    bubble()
    star4()
    chip()
    vignette()
    logo()
    print("UI sprites written to", OUT)


if __name__ == "__main__":
    main()
