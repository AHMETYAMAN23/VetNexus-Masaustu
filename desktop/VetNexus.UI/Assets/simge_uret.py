"""VetNexus simgesi: yeşil yuvarlak kare üstünde krem yaprak. Her boyut ayrı çizilir (küçükte kalın çizgi)."""
import sys
from PIL import Image, ImageDraw

GREEN_TOP, GREEN_BOTTOM = (46, 92, 67), (28, 56, 42)
CREAM, ACCENT, VEIN = (246, 242, 232), (214, 118, 82), (31, 61, 46)
SS = 8  # süper örnekleme


def bezier(p0, p1, p2, p3, n=200):
    return [tuple((1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t ** 2 * c + t ** 3 * d
                  for a, b, c, d in zip(p0, p1, p2, p3)) for t in (i / n for i in range(n + 1))]


def leaf(cx, top, bottom, half):
    """Sivri uçlu, altı yuvarlak yaprak."""
    h = bottom - top
    right = bezier((cx, top), (cx + half * 0.35, top + h * 0.10), (cx + half * 1.12, top + h * 0.45), (cx + half * 0.95, top + h * 0.72)) + \
        bezier((cx + half * 0.95, top + h * 0.72), (cx + half * 0.8, top + h * 0.95), (cx + half * 0.25, bottom), (cx, bottom))
    left = [(2 * cx - x, y) for x, y in reversed(right)]
    return right + left[1:]


def draw(size, tile=True, light_header=False):
    S = size * SS
    img = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    small = size <= 24
    if tile:
        m = S * (0.03 if small else 0.05)
        r = S * 0.22
        mask = Image.new('L', (S, S), 0)
        ImageDraw.Draw(mask).rounded_rectangle((m, m, S - m, S - m), r, fill=255)
        grad = Image.new('RGBA', (S, S))
        gd = ImageDraw.Draw(grad)
        for y in range(S):
            t = y / S
            gd.line([(0, y), (S, y)], fill=tuple(int(a + (b - a) * t) for a, b in zip(GREEN_TOP, GREEN_BOTTOM)) + (255,))
        img.paste(grad, (0, 0), mask)
        if not small:  # koyu duvar kağıdında ayrılsın diye ince açık kenar
            ImageDraw.Draw(img).rounded_rectangle((m, m, S - m, S - m), r, outline=(255, 255, 255, 70), width=max(SS, int(S * 0.012)))
    d = ImageDraw.Draw(img)
    cx = S / 2
    top, bottom = S * (0.12 if small else 0.13), S * (0.80 if small else 0.74)
    half = S * (0.32 if small else 0.27)
    d.polygon(leaf(cx, top, bottom, half), fill=CREAM)
    vein = VEIN if not light_header else VEIN
    w = S * (0.11 if size <= 16 else 0.09 if small else 0.06)
    h = bottom - top
    fork = top + h * 0.72  # V'nin birleştiği yer
    for sx in (-1, 1):
        d.line([(cx + sx * half * 0.62, top + h * 0.30), (cx, fork)], fill=vein, width=int(w))
    d.line([(cx, fork), (cx, bottom + (S * 0.02))], fill=vein, width=int(w))
    d.ellipse((cx - w / 2, fork - w / 2, cx + w / 2, fork + w / 2), fill=vein)
    if not small:
        rr = S * 0.045
        dy = bottom + S * 0.075
        d.ellipse((cx - rr, dy - rr, cx + rr, dy + rr), fill=ACCENT)
    return img.resize((size, size), Image.LANCZOS)


if __name__ == '__main__':
    out = sys.argv[1]
    sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    frames = {s: draw(s) for s in sizes}
    for s, f in frames.items():
        f.save(f'{out}/yeni-{s}.png')
    frames[256].save(f'{out}/vetnexus.ico', sizes=[(s, s) for s in sizes], append_images=[frames[s] for s in sizes[:-1]])
    # Başlık logosu: koyu yeşil başlık çubuğunda zeminsiz krem yaprak
    draw(96, tile=False).save(f'{out}/logo-light.png')
