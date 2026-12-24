"""Erzeugt Programmsymbol und Installer-Bilder. Aufruf: python Grafik/symbol.py (benötigt pycairo oder cairocffi, Pillow)"""
import io, math, os, struct
try: import cairo
except ImportError: import cairocffi as cairo
from PIL import Image

HIER = os.path.dirname(os.path.abspath(__file__))
WURZEL = os.path.dirname(HIER)

def verlauf(x0, y0, x1, y1, *stufen):
    g = cairo.LinearGradient(x0, y0, x1, y1)
    for p, (r, gr, b) in stufen: g.add_color_stop_rgb(p, r / 255, gr / 255, b / 255)
    return g

def zeichnen(c, s, klein=False):
    """Zeichnet das Symbol in ein Quadrat der Kantenlänge s."""
    c.save(); c.scale(s / 256, s / 256)
    # Scheibe
    c.arc(128, 128, 124, 0, 2 * math.pi)
    c.set_source(verlauf(40, 10, 216, 246, (0, (38, 58, 104)), (1, (13, 18, 38)))); c.fill()
    # Ring mit Öffnung und Drehrichtung ("giro")
    breite = 26 if klein else 20
    r = 100 if klein else 102
    farbe = verlauf(20, 30, 236, 226, (0, (96, 225, 255)), (0.55, (58, 150, 255)), (1, (150, 98, 255)))
    c.set_line_width(breite); c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_source(farbe)
    if klein:
        c.arc(128, 128, r, 0, 2 * math.pi); c.stroke()
    else:
        c.arc(128, 128, r, math.radians(-52), math.radians(278)); c.stroke()
        # Pfeilspitze am Ende des Rings
        a = math.radians(284); x, y = 128 + r * math.cos(a), 128 + r * math.sin(a)
        c.save(); c.translate(x, y); c.rotate(a + math.pi / 2)
        c.move_to(-2, -18); c.line_to(25, 0); c.line_to(-2, 18); c.close_path()
        c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_width(6); c.set_source_rgb(0.36, 0.78, 1); c.fill_preserve(); c.stroke(); c.restore()
    # Anker ("ancora")
    c.set_source_rgb(1, 1, 1); c.set_line_width(22 if klein else 15)
    c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND)
    oben = 78
    c.arc(128, oben, 13 if klein else 14, 0, 2 * math.pi); c.stroke()
    c.move_to(128, oben + 15); c.line_to(128, 182); c.stroke()
    c.move_to(100, 112); c.line_to(156, 112); c.stroke()
    c.arc(128, 132, 50, math.radians(12), math.radians(168)); c.stroke()
    if not klein:
        for v in (-1, 1):
            c.move_to(128 + v * 66, 146); c.line_to(128 + v * 47, 128); c.line_to(128 + v * 33, 151)
            c.close_path(); c.set_line_width(6); c.fill_preserve(); c.stroke()
    c.restore()

def bild(breite, hoehe, malen):
    f = cairo.ImageSurface(cairo.FORMAT_ARGB32, breite, hoehe)
    malen(cairo.Context(f))
    puffer = io.BytesIO(); f.write_to_png(puffer); puffer.seek(0)
    return Image.open(puffer).convert('RGBA')

def symbol(s): return bild(s, s, lambda c: zeichnen(c, s, s <= 32))

def ico(pfad, groessen):
    """Kleine Größen als 32-Bit-DIB (überall lesbar), 256 px als PNG."""
    daten = []
    for s in groessen:
        im = symbol(s)
        if s >= 256:
            b = io.BytesIO(); im.save(b, 'PNG'); daten.append(b.getvalue()); continue
        r, g, bl, a = im.split()
        pixel = Image.merge('RGBA', (bl, g, r, a)).transpose(Image.FLIP_TOP_BOTTOM).tobytes()
        maske = bytes(((s + 31) // 32) * 4 * s)
        daten.append(struct.pack('<IiiHHIIiiII', 40, s, s * 2, 1, 32, 0, len(pixel) + len(maske), 0, 0, 0, 0) + pixel + maske)
    kopf, ort = struct.pack('<HHH', 0, 1, len(groessen)), 6 + 16 * len(groessen)
    for s, d in zip(groessen, daten):
        kopf += struct.pack('<BBBBHHII', s % 256, s % 256, 0, 0, 1, 32, len(d), ort); ort += len(d)
    open(pfad, 'wb').write(kopf + b''.join(daten))

def seitenbild(b, h):
    def malen(c):
        c.set_source(verlauf(0, 0, b * 0.6, h, (0, (30, 46, 86)), (0.6, (20, 24, 44)), (1, (32, 32, 32)))); c.paint()
        for i, k in enumerate((1.15, 0.86, 0.60)):   # Ringe des Docks, unten rechts angeschnitten
            c.arc(b * 0.72, h * 0.80, b * k, 0, 2 * math.pi)
            c.set_source_rgba(0.38, 0.72, 1, 0.07 + 0.04 * i); c.set_line_width(b * 0.012); c.stroke()
            for n in range(8 + 3 * (2 - i)):
                a = 2 * math.pi * n / (8 + 3 * (2 - i)) + i * 0.4
                c.arc(b * 0.72 + b * k * math.cos(a), h * 0.80 + b * k * math.sin(a), b * 0.045, 0, 2 * math.pi)
                c.set_source_rgba(0.45, 0.78, 1, 0.13 + 0.06 * i); c.fill()
        s = b * 0.62
        c.translate((b - s) / 2, h * 0.13); zeichnen(c, s)
    return bild(b, h, malen).convert('RGB')

if __name__ == '__main__':
    ico(os.path.join(WURZEL, 'GirAncora', 'GirAncora.ico'), (16, 20, 24, 32, 40, 48, 64, 96, 128, 256))
    symbol(512).save(os.path.join(HIER, 'GirAncora.png'))
    ziel = os.path.join(WURZEL, 'Installer', 'Bilder'); os.makedirs(ziel, exist_ok=True)
    for prozent in (100, 150, 200, 250):
        seitenbild(164 * prozent // 100, 314 * prozent // 100).save(os.path.join(ziel, f'Seite-{prozent}.png'))
        symbol(58 * prozent // 100).save(os.path.join(ziel, f'Symbol-{prozent}.png'))
