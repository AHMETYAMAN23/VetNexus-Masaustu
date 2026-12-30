"""VetNexus simgesini Canva'da üretilen kaynak görselden çıkarır.

Kaynak: simge-kaynak.png (yeşil yuvarlak kare üstünde beyaz pati ve nabız çizgisi, köşeleri şeffaf).
Çıktı:  vetnexus.ico (16-256 piksel, 10 boyut) ve logo-light.png (başlık çubuğu için zeminsiz beyaz pati).
Çalıştırma: python simge_uret.py   (Pillow gerekir)
"""
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

HERE = Path(__file__).parent
SIZES = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]

source = Image.open(HERE / 'simge-kaynak.png').convert('RGBA')

# Her boyut ayrı küçültülür; küçük boyutlarda hafif keskinleştirme pati çizgilerini korur.
frames = []
for size in SIZES:
    frame = source.resize((size, size), Image.LANCZOS)
    if size <= 32:
        frame = frame.filter(ImageFilter.UnsharpMask(radius=0.6, percent=60, threshold=0))
    frames.append(frame)
frames[-1].save(HERE / 'vetnexus.ico', sizes=[(s, s) for s in SIZES], append_images=frames[:-1])

# Başlık logosu: koyu yeşil çubukta zemin gereksiz, yalnız beyaz pati alınır.
white = source.convert('RGB').convert('L').point(lambda v: 255 if v > 200 else 0)
white = ImageChops.multiply(white, source.getchannel('A').point(lambda v: 255 if v > 250 else 0)).filter(ImageFilter.GaussianBlur(1.2))
paw = Image.new('RGBA', source.size, (255, 255, 255, 0))
paw.putalpha(white)
paw = paw.crop(white.point(lambda v: 255 if v > 128 else 0).getbbox())
side = int(max(paw.size) * 1.12)
canvas = Image.new('RGBA', (side, side), (255, 255, 255, 0))
canvas.alpha_composite(paw, ((side - paw.width) // 2, (side - paw.height) // 2))
canvas.resize((96, 96), Image.LANCZOS).save(HERE / 'logo-light.png')
