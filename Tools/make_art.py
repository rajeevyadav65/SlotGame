"""Generates the HD artwork (Assets/UI/HD) and sound effects (Assets/Sounds).

Layers keep the geometry of the supplied 816x624 machine art, so the two sets are interchangeable.
Run from the project root: python3 Tools/make_art.py   (needs Pillow and a bold DejaVu font)
"""
import math, random, struct, wave
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ART, SND = 'Assets/UI/HD/', 'Assets/Sounds/'
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf'
S = 3  # drawing pixels per design unit

GOLD = [(0, '#fff6c2'), (.3, '#ffd34d'), (.55, '#b87a12'), (.75, '#ffdf6e'), (1, '#8a5207')]
RED = [(0, '#ff6b5e'), (.45, '#e0131a'), (1, '#6d0008')]
CHROME = [(0, '#f4f7ff'), (.25, '#9aa6c4'), (.45, '#eef2ff'), (.7, '#59658a'), (1, '#c9d1ea')]
NAVY = [(0, '#3b2f8f'), (.5, '#1c1266'), (1, '#0b0630')]


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def gradient(size, box, stops, horizontal=False):
    """Multi-stop linear gradient spanning box, on a canvas of the given size."""
    lo, hi = (box[0], box[2]) if horizontal else (box[1], box[3])
    length = size[0] if horizontal else size[1]
    line = Image.new('RGBA', (length, 1))
    for i in range(length):
        t = min(max((i - lo) / max(hi - lo, 1), 0), 1)
        for (a, ca), (b, cb) in zip(stops, stops[1:]):
            if t <= b:
                k = (t - a) / max(b - a, 1e-6)
                line.putpixel((i, 0), tuple(int(x + (y - x) * k) for x, y in zip(rgb(ca), rgb(cb))) + (255,))
                break
    if horizontal:
        return line.resize(size)
    return line.transpose(Image.Transpose.ROTATE_270).resize(size)


def mask_of(size, draw_fn):
    m = Image.new('L', size, 0)
    draw_fn(ImageDraw.Draw(m))
    return m


def blur(img, r):
    return img.filter(ImageFilter.GaussianBlur(r))


def paint(canvas, mask, stops, bevel=4, horizontal=False, shadow=0):
    """Fills mask with a gradient, lit from the top left, with an optional drop shadow."""
    box = mask.getbbox()
    if shadow:
        dropped = ImageChops.offset(blur(mask, shadow * S), shadow * S, shadow * S)
        canvas.alpha_composite(Image.merge('RGBA', [Image.new('L', mask.size, 0)] * 3 + [dropped.point(lambda v: v * 6 // 10)]))
    layer = gradient(mask.size, box, stops, horizontal)
    if bevel:
        d = bevel * S
        for dx, colour, strength in ((d, 255, .75), (-d, 0, .65)):
            edge = ImageChops.subtract(mask, ImageChops.offset(mask, dx, dx))
            edge = ImageChops.multiply(blur(edge, d / 2), mask).point(lambda v: int(v * strength))
            layer.paste((colour,) * 3 + (255,), (0, 0), edge)
    layer.putalpha(mask)
    canvas.alpha_composite(layer)


def glint(canvas, box, alpha=190, soft=3):
    m = mask_of(canvas.size, lambda d: d.ellipse([v * S for v in box], fill=alpha))
    layer = Image.new('RGBA', canvas.size, (255, 255, 255, 0))
    layer.putalpha(blur(m, soft * S))
    canvas.alpha_composite(layer)


def new(w, h):
    return Image.new('RGBA', (w * S, h * S))


def save(img, name, scale=2):
    img.resize((img.width * scale // S, img.height * scale // S), Image.Resampling.LANCZOS).save(ART + name + '.png')


def rect(c, box, radius, stops, **kw):
    paint(c, mask_of(c.size, lambda d: d.rounded_rectangle([v * S for v in box], radius * S, fill=255)), stops, **kw)


def ball(c, cx, cy, r, stops):
    paint(c, mask_of(c.size, lambda d: d.ellipse([(cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S], fill=255)),
          stops, bevel=r // 5, shadow=3)
    glint(c, (cx - r * .6, cy - r * .7, cx - r * .05, cy - r * .25), soft=r / 14)


def lettering(c, text, centre, size, stops):
    font = ImageFont.truetype(FONT, size * S)
    at = (centre[0] * S, centre[1] * S)
    for width, fill in ((size // 8, '#2a0a00'),):
        ImageDraw.Draw(c).text(at, text, font=font, anchor='mm', fill=fill, stroke_width=width * S, stroke_fill=fill)
    paint(c, mask_of(c.size, lambda d: d.text(at, text, font=font, anchor='mm', fill=255)), stops, bevel=1)


def symbols():
    # Each symbol is drawn on a 96x96 design square.
    def seven():
        c = new(96, 96)
        pts = [(14, 12), (84, 12), (84, 28), (60, 55), (53, 86), (28, 86), (36, 58), (60, 32), (30, 32), (27, 40), (14, 40)]
        m = mask_of(c.size, lambda d: d.polygon([(x * S, y * S) for x, y in pts], fill=255))
        rim = blur(m, 3 * S).point(lambda v: 255 if v > 25 else 0)
        paint(c, blur(rim, 1), GOLD, bevel=2, shadow=3)
        paint(c, m, RED, bevel=4)
        glint(c, (20, 14, 70, 21), 130, 2)
        return c

    def cherry():
        c = new(96, 96)
        d = ImageDraw.Draw(c)
        for end in ((30, 56), (66, 64)):
            stem = [(70 + (end[0] - 70) * t - math.sin(t * math.pi) * 9, 9 + (end[1] - 9) * t) for t in [i / 30 for i in range(31)]]
            d.line([(x * S, y * S) for x, y in stem], fill='#2f6b12', width=5 * S, joint='curve')
            d.line([(x * S, y * S) for x, y in stem], fill='#8fcf3a', width=2 * S, joint='curve')
        leaf = [(70, 10), (78, 3), (92, 6), (86, 17), (76, 18)]
        paint(c, mask_of(c.size, lambda q: q.polygon([(x * S, y * S) for x, y in leaf], fill=255)),
              [(0, '#b8ef5a'), (1, '#1f6a10')], bevel=2)
        ball(c, 29, 63, 22, RED)
        ball(c, 65, 69, 22, RED)
        return c

    def bell():
        c = new(96, 96)
        right = [(48, 12), (62, 16), (69, 30), (72, 52), (78, 64), (87, 72)]
        pts = right + [(96 - x, y) for x, y in reversed(right)]
        ball(c, 48, 82, 9, GOLD)
        ball(c, 48, 11, 7, GOLD)
        paint(c, mask_of(c.size, lambda d: d.polygon([(x * S, y * S) for x, y in pts], fill=255)),
              [(0, '#8a5207'), (.28, '#fff2a8'), (.5, '#ffc531'), (1, '#80480a')], bevel=4, horizontal=True, shadow=3)
        rect(c, (6, 68, 90, 80), 6, GOLD, bevel=3, shadow=2)
        glint(c, (32, 20, 45, 56), 120, 4)
        return c

    def bar():
        c = new(96, 96)
        for y in (8, 36, 64):
            rect(c, (3, y, 93, y + 25), 6, GOLD, bevel=2, shadow=2)
            rect(c, (7, y + 3, 89, y + 22), 4, [(0, '#3b3f52'), (.5, '#05060c'), (1, '#20243a')], bevel=1)
            lettering(c, 'BAR', (48, y + 13), 18, CHROME)
        return c

    for name, draw in (('seven', seven), ('cherry', cherry), ('bell', bell), ('bar', bar)):
        img = draw().resize((192, 192), Image.Resampling.LANCZOS)
        img.save(f'{ART}symbol_{name}.png')
        # Vertical smear shown while the reel is moving fast.
        smear = Image.new('RGBA', (192, 192))
        pre = img.convert('RGBa')
        acc = Image.new('RGBa', (192, 192))
        for i, dy in enumerate(range(-30, 31, 4)):
            shifted = Image.new('RGBa', (192, 192))
            shifted.paste(pre, (0, dy))
            acc = Image.blend(acc, shifted, 1 / (i + 1))
        acc.convert('RGBA').save(f'{ART}symbol_{name}_blur.png')


def cabinet():
    w, h, mid = 816, 624, 413
    c = new(w, h)
    rect(c, (690, 540, 752, 660), 10, CHROME, horizontal=True, shadow=4)
    rect(c, (133, -30, 693, 660), 26, CHROME, horizontal=True, shadow=6)
    rect(c, (145, -20, 681, 660), 18, NAVY)
    # Marquee arch and title.
    paint(c, mask_of(c.size, lambda d: d.pieslice([150 * S, 14 * S, 676 * S, 300 * S], 180, 360, fill=255)), GOLD, shadow=4)
    paint(c, mask_of(c.size, lambda d: d.pieslice([162 * S, 26 * S, 664 * S, 288 * S], 180, 360, fill=255)),
          [(0, '#c01822'), (1, '#3c0312')], bevel=5)
    lettering(c, 'JACKPOT', (mid, 108), 58, GOLD)
    rect(c, (150, 160, 676, 176), 8, CHROME)
    # Reel housing.
    rect(c, (184, 196, 642, 492), 18, CHROME, horizontal=True, shadow=5)
    rect(c, (198, 208, 628, 480), 12, [(0, '#07041c'), (.5, '#1d1560'), (1, '#07041c')], bevel=3)
    for x0 in (229, 359, 489):
        rect(c, (x0 - 7, 239, x0 + 115, 463), 9, GOLD, shadow=3)
    # Payline markers and deck.
    for x, sign in ((206, 1), (620, -1)):
        paint(c, mask_of(c.size, lambda d: d.polygon([(x * S, 340 * S), ((x + 14 * sign) * S, 351 * S), (x * S, 362 * S)], fill=255)), RED, bevel=2)
    paint(c, mask_of(c.size, lambda d: d.polygon([(v[0] * S, v[1] * S) for v in ((185, 500), (641, 500), (676, 556), (150, 556))], fill=255)),
          [(0, '#59658a'), (.5, '#dfe5f7'), (1, '#7e89ac')], bevel=5, shadow=4)
    rect(c, (150, 556, 676, 570), 7, GOLD, shadow=3)
    rect(c, (196, 588, 630, 660), 14, [(0, '#2a1d7a'), (1, '#0b0630')], shadow=3)
    # Cut the three windows through every layer.
    holes = mask_of(c.size, lambda d: [d.rectangle([x * S, 246 * S, (x + 108) * S - 1, 456 * S - 1], fill=255) for x in (229, 359, 489)])
    c.putalpha(ImageChops.subtract(c.getchannel('A'), holes))
    save(c, 'machine_frame')

    b = new(w, h)
    for x in (229, 359, 489):
        rect(b, (x, 246, x + 108, 456), 0, [(0, '#b9bccd'), (.5, '#ffffff'), (1, '#b9bccd')], bevel=0)
    save(b, 'reel_backdrop')

    # Drawn over the symbols: curvature shading of the drum plus a diagonal reflection on the glass.
    g = new(w, h)
    for x in (229, 359, 489):
        shade = Image.new('RGBA', (108 * S, 210 * S), (10, 6, 40, 0))
        curve = Image.new('L', (1, 210 * S))
        curve.putdata([int(225 * abs(i / (210 * S - 1) * 2 - 1) ** 2.6) for i in range(210 * S)])
        shade.putalpha(curve.resize(shade.size))
        g.alpha_composite(shade, (x * S, 246 * S))
        sheen = mask_of(g.size, lambda d: d.polygon([(v[0] * S, v[1] * S) for v in ((x, 262), (x + 108, 246), (x + 108, 290), (x, 322))], fill=48))
        layer = Image.new('RGBA', g.size, (255, 255, 255, 0))
        layer.putalpha(sheen)
        g.alpha_composite(layer)
    save(g, 'glass')

    for name, ball_y in (('lever_up', 342), ('lever_down', 540)):
        lever = new(w, h)
        rect(lever, (708, min(ball_y, 560), 730, 590), 10, CHROME, horizontal=True, shadow=3)
        rect(lever, (697, 568, 741, 596), 10, CHROME, shadow=3)
        ball(lever, 719, ball_y, 40, RED)
        save(lever, name)


def extras():
    random.seed(7)
    bg = gradient((1280, 720), (0, 0, 1280, 720), [(0, '#14082e'), (.6, '#3a0f3f'), (1, '#0a0312')])
    dots = Image.new('RGBA', bg.size)
    d = ImageDraw.Draw(dots)
    for _ in range(90):  # out-of-focus casino lights
        x, y, r = random.randrange(1280), random.randrange(520), random.randrange(6, 30)
        d.ellipse([x - r, y - r, x + r, y + r], fill=random.choice([(255, 190, 80), (255, 80, 130), (90, 150, 255)]) + (random.randrange(40, 110),))
    bg.alpha_composite(blur(dots, 6))
    floor = gradient(bg.size, (0, 520, 1280, 720), [(0, '#4a1c14'), (1, '#120604')])
    floor.putalpha(mask_of(bg.size, lambda q: q.rectangle([0, 600, 1280, 720], fill=255)))
    bg.alpha_composite(blur(floor, 2))
    bg.save(ART + 'background.png')

    lamp = new(32, 32)
    glint(lamp, (4, 4, 28, 28), 150, 3)
    ball(lamp, 16, 16, 7, [(0, '#ffffff'), (.6, '#ffe27a'), (1, '#e08a10')])
    save(lamp, 'lamp', 2)

    coin = new(48, 48)
    ball(coin, 24, 24, 20, GOLD)
    rect(coin, (20, 13, 28, 35), 3, GOLD, bevel=2)
    save(coin, 'coin', 2)


def sound(name, seconds, fn):
    rate = 22050
    random.seed(1)
    with wave.open(SND + name + '.wav', 'w') as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(rate)
        f.writeframes(b''.join(struct.pack('<h', int(32000 * max(-1, min(1, fn(i / rate))))) for i in range(int(rate * seconds))))


def sounds():
    tone = lambda f, t: math.sin(2 * math.pi * f * t)
    noise = lambda: random.uniform(-1, 1)
    sound('lever', .25, lambda t: (.5 * noise() + .5 * tone(140, t)) * math.exp(-18 * t) + .4 * tone(900, t) * math.exp(-60 * abs(t - .12)))
    sound('spin', .5, lambda t: (.35 * noise() + .25 * tone(1800, t)) * math.exp(-90 * (t % .0625)))
    sound('stop', .18, lambda t: (.8 * tone(95, t) + .3 * noise() * math.exp(-60 * t)) * math.exp(-22 * t))
    notes = [523, 659, 784, 1047]
    sound('win', .8, lambda t: .35 * (tone(notes[min(int(t / .12), 3)], t) + .3 * tone(2 * notes[min(int(t / .12), 3)], t)) * min(1, (.8 - t) * 4))
    sound('jackpot', 2.0, lambda t: .3 * (tone(notes[int(t / .09) % 4], t) + tone(notes[int(t / .09) % 4] * 1.5, t)) * min(1, (2 - t) * 2))


symbols()
cabinet()
extras()
sounds()
