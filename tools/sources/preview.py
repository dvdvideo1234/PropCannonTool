"""
Draws the Workshop preview image for Prop Cannon (512 x 512 JPEG).

  pip install cairocffi pillow
  python preview.py out.png ../pictures/preview.jpg

Fonts: Anton (title) and Montserrat (subtitle), both from Google Fonts.
"""
import math, random, sys
import cairocffi as cairo
from PIL import Image

W = H = 512
surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
c = cairo.Context(surf)
random.seed(7)

# ---- sky
g = cairo.LinearGradient(0, 0, 0, 400)
g.add_color_stop_rgb(0, 0.24, 0.52, 0.86)
g.add_color_stop_rgb(1, 0.70, 0.86, 0.97)
c.set_source(g); c.rectangle(0, 0, W, H); c.fill()

# soft clouds
def cloud(x, y, s):
    c.set_source_rgba(1, 1, 1, 0.75)
    for dx, dy, r in [(-0.9, 0.1, 0.55), (-0.3, -0.25, 0.7), (0.35, -0.1, 0.6), (0.9, 0.15, 0.45), (0, 0.2, 0.6)]:
        c.arc(x + dx * s, y + dy * s, r * s, 0, 2 * math.pi); c.fill()
cloud(400, 300, 34)
cloud(90, 250, 26)

# ---- ground
g = cairo.LinearGradient(0, 395, 0, H)
g.add_color_stop_rgb(0, 0.42, 0.66, 0.27)
g.add_color_stop_rgb(1, 0.22, 0.42, 0.14)
c.set_source(g)
c.move_to(0, 410)
c.curve_to(150, 392, 350, 402, W, 395)
c.line_to(W, H); c.line_to(0, H); c.close_path(); c.fill()

# ---- muzzle direction
cx, cy = 175, 375          # drum centre
ang = math.radians(-38)     # barrel tilt (pointing up-right)
L, R = 172, 54              # drum length, radius
ux, uy = math.cos(ang), math.sin(ang)
mx, my = cx + ux * L / 2, cy + uy * L / 2   # muzzle centre

# ---- motion trail from muzzle to melon
melx, mely = 395, 228
c.set_line_cap(cairo.LINE_CAP_ROUND)
for i, off in enumerate([-26, -9, 9, 26]):
    nx, ny = -(mely - my), (melx - mx)
    n = math.hypot(nx, ny); nx, ny = nx / n * off, ny / n * off
    sx, sy = mx + (melx - mx) * 0.18 + nx, my + (mely - my) * 0.18 + ny
    ex, ey = mx + (melx - mx) * 0.72 + nx, my + (mely - my) * 0.72 + ny
    gr = cairo.LinearGradient(sx, sy, ex, ey)
    gr.add_color_stop_rgba(0, 1, 1, 1, 0)
    gr.add_color_stop_rgba(1, 1, 1, 1, 0.85)
    c.set_source(gr); c.set_line_width(7 if i in (1, 2) else 4)
    c.move_to(sx, sy); c.line_to(ex, ey); c.stroke()

# ground shadow
c.save(); c.translate(cx + 5, 440); c.scale(1, 0.18)
c.arc(0, 0, 95, 0, 2 * math.pi); c.restore()
c.set_source_rgba(0, 0, 0, 0.28); c.fill()

# ---- drum (oil drum cannon)
c.save()
c.translate(cx, cy); c.rotate(ang)
# shadow on ground drawn later; body
body = cairo.LinearGradient(0, -R, 0, R)
body.add_color_stop_rgb(0.0, 0.16, 0.17, 0.19)
body.add_color_stop_rgb(0.28, 0.42, 0.45, 0.49)
body.add_color_stop_rgb(0.45, 0.26, 0.28, 0.31)
body.add_color_stop_rgb(1.0, 0.10, 0.11, 0.12)
c.set_source(body)
c.rectangle(-L / 2, -R, L, 2 * R); c.fill()
# back cap ellipse
c.save(); c.translate(-L / 2, 0); c.scale(0.32, 1)
c.arc(0, 0, R, math.pi / 2, 3 * math.pi / 2); c.restore()
c.set_source(body); c.fill()
# ridges
for t in (-0.22, 0.22):
    x = t * L
    rg = cairo.LinearGradient(0, -R, 0, R)
    rg.add_color_stop_rgb(0, 0.12, 0.12, 0.13)
    rg.add_color_stop_rgb(0.3, 0.58, 0.61, 0.65)
    rg.add_color_stop_rgb(1, 0.08, 0.08, 0.09)
    c.set_source(rg); c.rectangle(x - 5, -R - 2, 10, 2 * R + 4); c.fill()
# rim stripes (orange hazard band)
c.set_source_rgb(0.86, 0.42, 0.10)
c.rectangle(L * 0.33, -R, 14, 2 * R); c.fill()
# muzzle opening
c.save(); c.translate(L / 2, 0); c.scale(0.32, 1)
c.arc(0, 0, R, 0, 2 * math.pi); c.restore()
c.set_source_rgb(0.35, 0.37, 0.40); c.fill_preserve()
c.set_source_rgb(0.08, 0.08, 0.09); c.set_line_width(3); c.stroke()
c.save(); c.translate(L / 2 + 2, 0); c.scale(0.26, 0.82)
c.arc(0, 0, R, 0, 2 * math.pi); c.restore()
c.set_source_rgb(0.05, 0.05, 0.06); c.fill()
# highlight
c.set_source_rgba(1, 1, 1, 0.18)
c.rectangle(-L / 2 + 6, -R * 0.55, L - 20, 8); c.fill()
c.restore()

# ---- muzzle blast (starburst)
def star(x, y, r1, r2, n, rot, col):
    c.set_source_rgb(*col)
    for i in range(n * 2):
        r = r1 if i % 2 == 0 else r2
        a = rot + i * math.pi / n
        px, py = x + math.cos(a) * r, y + math.sin(a) * r
        (c.move_to if i == 0 else c.line_to)(px, py)
    c.close_path(); c.fill()
bx, by = mx + ux * 40, my + uy * 40
star(bx, by, 62, 32, 11, 0.2, (0.98, 0.55, 0.12))
star(bx, by, 44, 24, 11, 0.5, (1.0, 0.82, 0.22))
star(bx, by, 24, 14, 9, 0.1, (1.0, 0.97, 0.75))

# ---- smoke puffs
for i in range(7):
    a = ang + random.uniform(-1.1, 1.1)
    d = random.uniform(70, 110)
    c.set_source_rgba(0.86, 0.86, 0.88, 0.8)
    c.arc(bx + math.cos(a) * d * 0.6, by + math.sin(a) * d * 0.6, random.uniform(12, 20), 0, 2 * math.pi); c.fill()

# ---- watermelon
c.save()
c.translate(melx, mely); c.rotate(math.radians(-30))
ra, rb = 50, 38
mel = cairo.RadialGradient(-15, -14, 6, 0, 0, ra)
mel.add_color_stop_rgb(0, 0.45, 0.78, 0.30)
mel.add_color_stop_rgb(1, 0.13, 0.40, 0.12)
c.save(); c.scale(1, rb / ra); c.arc(0, 0, ra, 0, 2 * math.pi); c.restore()
c.set_source(mel); c.fill_preserve()
c.save(); c.clip()
c.set_source_rgba(0.07, 0.28, 0.07, 0.9); c.set_line_width(7)
for k in range(-3, 4):
    c.move_to(k * 15, -rb - 5)
    c.curve_to(k * 15 + 10, -rb * 0.3, k * 15 - 10, rb * 0.3, k * 15, rb + 5)
    c.stroke()
c.restore()
c.new_path()
c.set_source_rgba(1, 1, 1, 0.35)
c.save(); c.translate(-18, -18); c.scale(1, 0.55); c.arc(0, 0, 14, 0, 2 * math.pi); c.restore(); c.fill()
c.restore()

# little spin marks
c.set_source_rgba(1, 1, 1, 0.9); c.set_line_width(4)
c.arc(melx, mely, 66, math.radians(-80), math.radians(-35)); c.stroke()
c.arc(melx, mely, 66, math.radians(100), math.radians(145)); c.stroke()

# ---- title
def outlined_text(text, font, size, x, y, fill, outline, ow):
    c.select_font_face(font, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD)
    c.set_font_size(size)
    xb, yb, tw, th, xa, ya = c.text_extents(text)
    tx = x - tw / 2 - xb
    # drop shadow
    c.move_to(tx + 4, y + 5); c.text_path(text)
    c.set_source_rgba(0, 0, 0, 0.35); c.fill()
    c.move_to(tx, y); c.text_path(text)
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    c.set_source_rgb(*outline); c.set_line_width(ow); c.stroke_preserve()
    c.set_source_rgb(*fill); c.fill()

outlined_text("PROP CANNON", "Anton", 80, W / 2, 104, (1, 1, 1), (0.10, 0.13, 0.20), 10)
outlined_text("SANDBOX ADDON", "Montserrat", 26, W / 2, 148, (1.0, 0.82, 0.22), (0.10, 0.13, 0.20), 6)

out_png = sys.argv[1]
surf.write_to_png(out_png)
Image.open(out_png).convert("RGB").save(sys.argv[2], "JPEG", quality=92)
print("saved")
