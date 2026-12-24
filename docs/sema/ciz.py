"""Gantt ve sıralı (sequence) diyagramlarını çizer: python docs/sema/ciz.py"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

KOK = Path(__file__).parent
YESIL, KREM, CIZGI, GRI = (31, 61, 46), (246, 241, 230), (154, 167, 159), (90, 90, 90)
F = "C:/Windows/Fonts/"
def font(boyut, kalin=False): return ImageFont.truetype(F + ("segoeuib.ttf" if kalin else "segoeui.ttf"), boyut)

def gantt():
    # Tarihler git geçmişinden (commit saatleri) ve kurulum/rapor çalışmasından alınmıştır.
    gunler = ["20 Ara", "21 Ara", "22 Ara", "23 Ara"]
    isler = [("Web uygulamasının analizi", 0, 1, "Analiz"),
             ("Masaüstü mimarisi ve solution iskeleti", 1, 1, "Tasarım"),
             ("Varlıklar, veritabanı ve örnek veri", 1, 1, "Tasarım"),
             ("Giriş, yetki ve arayüz altyapısı", 1, 1, "Geliştirme"),
             ("Modüller (31 sayfa)", 1, 1, "Geliştirme"),
             ("Yapay zeka özellikleri", 1, 1, "Geliştirme"),
             ("Gösterge paneli ve raporlar", 1, 1, "Geliştirme"),
             ("Görsel tutarlılık, web ile karşılaştırma", 1, 1, "Test"),
             ("Otomatik testler (233 test)", 1, 1, "Test"),
             ("Kurulum paketi (Inno Setup)", 2, 1, "Teslim"),
             ("Windows'ta deneme ve hata düzeltme", 2, 2, "Test"),
             ("Rapor ve belgeler", 1, 3, "Teslim")]
    renk = {"Analiz": (120, 150, 130), "Tasarım": (70, 110, 90), "Geliştirme": YESIL, "Test": (176, 120, 60), "Teslim": (130, 60, 50)}
    sol, ust, sat, gw = 430, 90, 44, 260
    W, H = sol + gw * len(gunler) + 40, ust + sat * len(isler) + 110
    im = Image.new("RGB", (W, H), "white"); d = ImageDraw.Draw(im)
    d.text((20, 20), "VetNexus geliştirme takvimi (Aralık 2026)", font=font(26, True), fill=YESIL)
    for k, g in enumerate(gunler):
        x = sol + k * gw
        d.rectangle((x, ust - 36, x + gw, ust - 4), fill=KREM, outline=CIZGI); d.text((x + gw / 2, ust - 20), g, font=font(18, True), fill=YESIL, anchor="mm")
        d.line((x, ust, x, ust + sat * len(isler)), fill=CIZGI)
    d.line((sol + gw * len(gunler), ust, sol + gw * len(gunler), ust + sat * len(isler)), fill=CIZGI)
    for i, (ad, bas, sure, tur) in enumerate(isler):
        y = ust + i * sat
        if i % 2 == 0: d.rectangle((0, y, W, y + sat), fill=(250, 248, 243))
        d.text((20, y + sat / 2), ad, font=font(18), fill="black", anchor="lm")
        d.rounded_rectangle((sol + bas * gw + 8, y + 9, sol + (bas + sure) * gw - 8, y + sat - 9), 6, fill=renk[tur])
    for k in range(len(gunler) + 1): d.line((sol + k * gw, ust, sol + k * gw, ust + sat * len(isler)), fill=CIZGI)
    x = 20
    for tur, c in renk.items():
        d.rectangle((x, H - 50, x + 24, H - 30), fill=c); d.text((x + 32, H - 40), tur, font=font(17), fill="black", anchor="lm"); x += 170
    im.save(KOK / "gantt.png")

def sirali():
    katilim = ["Sekreter", "AppointmentDialog\n(UI)", "AppointmentService\n(Business)", "Validator", "VeterinarianAgenda", "IUnitOfWork\n(DataAccess)", "SQL Server\nLocalDB"]
    mesaj = [(0, 1, "Müşteri, hayvan, veteriner, saat girer; Kaydet", False),
             (1, 2, "Save(AppointmentForm)", False),
             (2, 2, "Write(): yetki denetimi (EditRecords)", False),
             (2, 3, "Check(...) zorunlu alanlar, süre, geçmiş tarih", False),
             (3, 2, "IsValid", True),
             (2, 4, "Load(veteriner) → IsWorking, HasAppointment", False),
             (4, 2, "müsait / dolu", True),
             (2, 5, "Add(appointment) / ExpectVersion", False),
             (5, 6, "SaveChanges (tek işlem)", False),
             (6, 5, "kayıt yazıldı", True),
             (2, 1, "Result.Ok(\"Randevu oluşturuldu ...\")", True),
             (1, 0, "Mesaj gösterilir, takvim yenilenir", True)]
    aralik, sol, ust, adim = 240, 130, 150, 62
    W, H = sol + aralik * (len(katilim) - 1) + 150, ust + adim * len(mesaj) + 110
    im = Image.new("RGB", (W, H), "white"); d = ImageDraw.Draw(im)
    d.text((20, 18), "sd Randevu oluştur", font=font(26, True), fill=YESIL)
    xs = [sol + i * aralik for i in range(len(katilim))]
    for x, ad in zip(xs, katilim):
        d.rounded_rectangle((x - 105, 64, x + 105, 124), 8, fill=KREM, outline=YESIL, width=2)
        d.multiline_text((x, 94), ad, font=font(17, True), fill=YESIL, anchor="mm", align="center")
        for y in range(124, H - 40, 14): d.line((x, y, x, y + 7), fill=CIZGI, width=2)
    for i, (a, b, metin, donus) in enumerate(mesaj):
        y = ust + i * adim + 20
        if a == b:
            x = xs[a]; d.line((x, y, x + 60, y, x + 60, y + 26, x + 6, y + 26), fill=YESIL, width=2)
            d.polygon([(x + 6, y + 26), (x + 18, y + 20), (x + 18, y + 32)], fill=YESIL)
            d.text((x + 70, y + 12), metin, font=font(16), fill="black", anchor="lm"); continue
        x1, x2 = xs[a], xs[b]; yon = 1 if x2 > x1 else -1
        if donus:
            for x in range(min(x1, x2), max(x1, x2), 14): d.line((x, y, x + 7, y), fill=GRI, width=2)
            d.line((x2, y, x2 - 14 * yon, y - 7), fill=GRI, width=2); d.line((x2, y, x2 - 14 * yon, y + 7), fill=GRI, width=2)
        else:
            d.line((x1, y, x2, y), fill=YESIL, width=2); d.polygon([(x2, y), (x2 - 14 * yon, y - 7), (x2 - 14 * yon, y + 7)], fill=YESIL)
        d.text(((x1 + x2) / 2, y - 6), metin, font=font(16), fill="black", anchor="mb")
    im.save(KOK / "sirali.png")

gantt(); sirali(); print("gantt.png, sirali.png")
