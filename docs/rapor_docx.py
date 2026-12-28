"""docs/RAPOR.md dosyasından ders şablonundaki düzende docs/RAPOR.docx üretir.

Çalıştırma (depo kökünden): python docs/rapor_docx.py
Gerekenler: python-docx, Pillow
"""
import re
from pathlib import Path

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.text import WD_ALIGN_PARAGRAPH as A, WD_BREAK
from docx.image.image import Image
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

DOCS = Path(__file__).parent
BLACK = RGBColor(0, 0, 0)
# Şablondaki bölüm başlığı şeritlerinin renkleri (1. GİRİŞ ... 7. KAYNAKLAR)
BANDS = {"1": "9BC2E5", "2": "F3B083", "3": "FFD965", "4": "FE60DC", "5": "ADB9CA", "6": "C4E0B2", "7": "A6A6A6"}

d = Document()
s = d.sections[0]
s.page_width, s.page_height = Cm(21), Cm(29.7)
s.left_margin, s.right_margin, s.top_margin, s.bottom_margin = Cm(2.5), Cm(2.0), Cm(2.2), Cm(2.2)
W = s.page_width - s.left_margin - s.right_margin
H = s.page_height - s.top_margin - s.bottom_margin

n = d.styles["Normal"]
n.font.name = "Times New Roman"; n.font.size = Pt(12)
n.element.rPr.rFonts.set(qn("w:eastAsia"), "Times New Roman")
n.paragraph_format.space_after = Pt(6); n.paragraph_format.line_spacing = 1.15
lang = OxmlElement("w:lang"); lang.set(qn("w:val"), "tr-TR"); n.element.get_or_add_rPr().append(lang)
for level, size in ((1, 14), (2, 12), (3, 12)):
    h = d.styles[f"Heading {level}"]
    h.font.name = "Times New Roman"; h.font.size = Pt(size); h.font.bold = True; h.font.color.rgb = BLACK; h.font.italic = False
    for a in ("w:asciiTheme", "w:hAnsiTheme", "w:eastAsiaTheme", "w:cstheme"):
        h.element.rPr.rFonts.attrib.pop(qn(a), None)
    h.paragraph_format.space_before = Pt(14 if level == 1 else 10); h.paragraph_format.space_after = Pt(6)
    h.paragraph_format.keep_with_next = True


def shade(cell, fill):
    x = OxmlElement("w:shd"); x.set(qn("w:val"), "clear"); x.set(qn("w:fill"), fill); cell._tc.get_or_add_tcPr().append(x)


def runs(p, text, color=None, size=None):
    text = re.sub(r"\[([^\]]+)\]\((http[^)]+)\)", r"\1 (\2)", text)
    for part in re.split(r"(\*\*.+?\*\*|`[^`]+`)", text):
        if not part:
            continue
        if part.startswith("**"):
            r = p.add_run(part[2:-2]); r.bold = True
        elif part.startswith("`"):
            r = p.add_run(part[1:-1]); r.font.name = "Consolas"; r.font.size = Pt(10)
        else:
            r = p.add_run(part)
        if "[DOLDURULACAK" in part:
            r.font.highlight_color = 7
        if color is not None:
            r.font.color.rgb = color
        if size is not None and not part.startswith("`"):
            r.font.size = size


def table(rows):
    k = len(rows[0])
    widths = {2: [.3, .7], 3: [.24, .26, .5]}.get(k, [1 / k] * k)
    if k == 2 and rows[0][0] in ("Zorluk", "Belge"):
        widths = [.45, .55]
    t = d.add_table(len(rows), k); t.style = "Table Grid"; t.autofit = False
    for i, row in enumerate(rows):
        for j, v in enumerate(row):
            c = t.cell(i, j); c.width = int(W * widths[j]); p = c.paragraphs[0]
            p.paragraph_format.space_after = Pt(2); p.paragraph_format.line_spacing = 1.0
            if i == 0:
                shade(c, "D9D9D9"); runs(p, f"**{v}**", size=Pt(10.5))
            else:
                runs(p, v, size=Pt(10.5))
        trp = t.rows[i]._tr.get_or_add_trPr(); trp.append(OxmlElement("w:cantSplit"))
        if i == 0:
            trp.append(OxmlElement("w:tblHeader"))
    d.add_paragraph().paragraph_format.space_after = Pt(0)


def field(p, code):
    for kind, text in (("begin", None), (None, code), ("separate", None), (None, None), ("end", None)):
        r = p.add_run()
        if kind:
            e = OxmlElement("w:fldChar"); e.set(qn("w:fldCharType"), kind); r._r.append(e)
        elif text:
            e = OxmlElement("w:instrText"); e.set(qn("xml:space"), "preserve"); e.text = text; r._r.append(e)
        else:
            r.text = "İçindekiler tablosunu güncellemek için sağ tıklayıp \"Alanı Güncelleştir\" seçin."


def band(p, fill):
    """Şablondaki gibi başlığı renkli, çerçeveli bir şeride koyar."""
    ppr = p._p.get_or_add_pPr()
    borders = OxmlElement("w:pBdr")
    for side in ("top", "left", "bottom", "right"):
        e = OxmlElement(f"w:{side}"); e.set(qn("w:val"), "single"); e.set(qn("w:sz"), "4"); e.set(qn("w:space"), "2"); e.set(qn("w:color"), "808080")
        borders.append(e)
    ppr.append(borders)
    x = OxmlElement("w:shd"); x.set(qn("w:val"), "clear"); x.set(qn("w:fill"), fill); ppr.append(x)


def page_break():
    d.add_paragraph().add_run().add_break(WD_BREAK.PAGE)


def centered(text, size, bold=False, before=0, after=6, color=None):
    p = d.add_paragraph(); p.alignment = A.CENTER
    p.paragraph_format.space_before = Pt(before); p.paragraph_format.space_after = Pt(after)
    r = p.add_run(text); r.font.size = Pt(size); r.bold = bold
    if color is not None:
        r.font.color.rgb = color
    if "[DOLDURULACAK" in text:
        r.font.highlight_color = 7


text = (DOCS / "RAPOR.md").read_text(encoding="utf-8")
front, body = re.match(r"---\n(.*?)\n---\n(.*)", text, re.S).groups()
meta = {k.strip(): v.strip().strip('"') for k, v in (line.split(":", 1) for line in front.splitlines())}

# Kapak: şablondaki sırayla (her satır 14 punto, Times New Roman, siyah)
p = d.add_paragraph(); p.alignment = A.CENTER; p.paragraph_format.space_after = Pt(18)
p.add_run().add_picture(str(DOCS / "sema" / "firat-logo.png"), width=Cm(4.9))
centered(meta["universite"], 14, True, after=10)
centered(meta["fakulte"], 14, after=0)
centered(meta["bolum"], 14, after=0)
centered(meta["ders"], 14, True, before=36, after=0)
centered(meta["alt"], 14, after=0)
centered(meta["proje"], 14, True, before=90, after=0)
centered("Geliştiren", 14, True, before=60, after=0)
centered(meta["gelistiren"], 14, after=0)
centered("Proje Yürütücüleri", 14, True, before=60, after=0)
for name in meta["yurutuculer"].split(";"):
    centered(name.strip(), 14, after=0)
centered(meta["tarih"], 14, True, before=48)
SIGNATURE = meta["gelistiren"].split(" ", 1)[1]

L = body.split("\n"); i = 0; fig = 0; first = True; number = 0; prev_numbered = False


def block(pred):
    global i
    out = []
    while i < len(L) and pred(L[i]):
        out.append(L[i]); i += 1
    return out


while i < len(L):
    line = L[i]
    if not line.strip():
        i += 1; continue
    if not re.match(r"\d+\. ", line):
        prev_numbered = False
    if line.startswith("## "):
        title = line[3:]
        page_break()
        h = d.add_heading(title, 1); i += 1
        if title[0].isdigit():
            band(h, BANDS[title[0]])
        else:
            h.alignment = A.CENTER
        if title == "İÇİNDEKİLER":
            field(d.add_paragraph(), 'TOC \\o "1-3" \\h \\z \\u')
        first = False
    elif line.startswith("### "):
        d.add_heading(line[4:], 2); i += 1
    elif line.startswith("#### "):
        d.add_heading(line[5:], 3); i += 1
    elif line.startswith("|"):
        rows = [[c.strip() for c in r.strip().strip("|").split(" | ")] for r in block(lambda x: x.startswith("|"))]
        table([r for k, r in enumerate(rows) if k != 1])
    elif line.startswith("!["):
        m = re.match(r"!\[(.+?)\]\((.+?)\)", line); f = DOCS / m[2]
        im = Image.from_file(str(f)); ratio = im.px_height / im.px_width
        width = min(W, int(H * (0.85 if m[2].startswith("sema/") else 0.62) / ratio))
        if im.px_width < 900:  # küçük pencereleri (giriş, kurulum) büyütme
            width = min(width, int(Cm(12) * im.px_width / 800))
        fig += 1
        p = d.add_paragraph(); p.alignment = A.CENTER
        p.paragraph_format.keep_with_next = True; p.paragraph_format.space_after = Pt(2)
        pic = p.add_run().add_picture(str(f), width=width); pic._inline.docPr.set("descr", m[1])
        p = d.add_paragraph(); p.alignment = A.CENTER; p.paragraph_format.space_after = Pt(10)
        q = p.add_run(f"Şekil {fig}. {m[1]}"); q.italic = True; q.font.size = Pt(10)
        i += 1
    elif re.match(r"(- |\d+\. )", line):
        numbered = line[0].isdigit()
        t = re.sub(r"^(- |\d+\. )", "", line); i += 1
        while i < len(L) and L[i].startswith("  "):
            t += " " + L[i].strip(); i += 1
        if numbered:  # numara her listede 1'den başlar; Word'ün ortak numaralandırması kullanılmaz
            number = number + 1 if prev_numbered else 1
            p = d.add_paragraph(); p.paragraph_format.left_indent = Cm(0.9); p.paragraph_format.first_line_indent = Cm(-0.6)
            p.add_run(f"{number}.\t"); p.paragraph_format.tab_stops.add_tab_stop(Cm(0.9))
        else:
            p = d.add_paragraph(style="List Bullet")
        p.paragraph_format.space_after = Pt(3); runs(p, t); prev_numbered = numbered; continue
    else:
        t = " ".join(block(lambda x: x.strip() and not re.match(r"[#|!]|- |\d+\. ", x)))
        p = d.add_paragraph(); p.alignment = A.JUSTIFY
        if t == SIGNATURE:  # önsözün altındaki imza, şablondaki gibi sağda ve kalın
            p.alignment = A.RIGHT; p.paragraph_format.space_before = Pt(24); t = f"**{t}**"
        runs(p, t)
        nxt = next((x for x in L[i:] if x.strip()), "")
        p.paragraph_format.keep_with_next = nxt.startswith(("![", "|"))

# Sayfa numarası (kapakta yok)
s.different_first_page_header_footer = True
f = s.footer.paragraphs[0]; f.alignment = A.CENTER
for kind, code in (("begin", None), (None, "PAGE"), ("end", None)):
    r = f.add_run()
    if kind:
        e = OxmlElement("w:fldChar"); e.set(qn("w:fldCharType"), kind)
    else:
        e = OxmlElement("w:instrText"); e.text = code
    r._r.append(e)

# Word açılışta içindekiler tablosunu güncellemeyi önersin
upd = OxmlElement("w:updateFields"); upd.set(qn("w:val"), "true"); d.settings.element.append(upd)
d.core_properties.title = f"{meta['proje']}: Proje Raporu"; d.core_properties.author = ""
d.save(DOCS / "RAPOR.docx")
print(f"{fig} şekil -> {DOCS / 'RAPOR.docx'}")
