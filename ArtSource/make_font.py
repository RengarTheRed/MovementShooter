"""Draws the "Station Display" typeface (chamfered stroke letters, small caps for lower case) and writes it as a TrueType file.
   python3 make_font.py  ->  Assets/UI/Fonts/StationDisplay.ttf"""
import math, os, struct, time
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/UI/Fonts/StationDisplay.ttf")
CAP, HW, CH, W = 700, 52, 112, 500   # cap height, half stroke, chamfer, default width

# Strokes: points are column+row digits. Columns 0-4 = left, left+chamfer, middle, right-chamfer, right; rows 0-6 bottom to top. "o" closes the loop.
G = {
 "A": "00 05 16 36 45 40|03 43", "B": "o00 06 36 45 44 33 42 41 30|03 33", "C": "45 36 16 05 01 10 30 41", "D": "o00 06 36 45 41 30", "E": "46 06 00 40|03 33", "F": "46 06 00|03 33",
 "G": "45 36 16 05 01 10 30 41 43 23", "H": "06 00|46 40|03 43", "I": "06 00", "J": "46 41 30 10 01 02", "K": "06 00|46 23 40|03 23", "L": "06 00 40", "M": "00 06 22 46 40", "N": "00 06 40 46", "O": "o10 30 41 45 36 16 05 01",
 "P": "00 06 36 45 44 33 03", "Q": "o10 30 41 45 36 16 05 01|22 40", "R": "00 06 36 45 44 33 03|23 40", "S": "45 36 16 05 04 13 33 42 41 30 10 01", "T": "06 46|26 20", "U": "06 01 10 30 41 46", "V": "06 02 20 42 46", "W": "06 00 24 40 46",
 "X": "06 40|00 46", "Y": "06 05 23 45 46|23 20", "Z": "06 46 00 40", "0": "o10 30 41 45 36 16 05 01|22 24", "1": "05 16 10", "2": "05 16 36 45 44 00 40", "3": "05 16 36 45 44 33 42 41 30 10 01|23 33", "4": "06 03 43|46 40",
 "5": "46 06 03 33 42 41 30 10 01", "6": "45 36 16 05 01 10 30 41 42 33 03", "7": "06 46 45 20", "8": "o13 33 44 45 36 16 05 04|o13 33 42 41 30 10 01 02", "9": "01 10 30 41 45 36 16 05 04 13 43",
 "-": "03 43", "–": "03 43", "—": "03 43", "_": "00 40", "+": "03 43|25 21", "=": "04 44|02 42", "/": "00 46", "\\": "06 40", "(": "16 05 01 10", ")": "06 15 11 00", "[": "16 06 00 10", "]": "06 16 10 00", "<": "46 03 40", ">": "06 43 00",
 "%": "00 46|o05 15 16 06|o30 40 41 31", "#": "16 10|36 30|04 44|02 42", "*": "25 21|04 42|02 44", "|": "06 00", "×": "05 41|01 45", "°": "o05 15 16 06", "&": "40 05 16 25 01 10 30 42", "@": "33 13 12 32 35 05 00 40", "$": "45 36 16 05 04 13 33 42 41 30 10 01|26 20", "~": "03 14 32 43", "^": "04 26 44",
}
WIDTH = {"I": 104, "1": 230, "M": 600, "W": 640, "(": 215, ")": 215, "[": 215, "]": 215, "|": 104, "-": 330, "–": 420, "°": 230, "*": 420, "×": 440, "+": 440, "=": 420, "T": 480, "J": 460, "L": 450, "F": 460, "E": 460, "<": 400, ">": 400, "/": 420, "\\": 420, "%": 620}
D = 2 * HW + 8  # dot size
DOTS = {".": [(0, 0, D, D)], ",": [(0, -90, D, D)], ":": [(0, 90, D, D + 90), (0, 430, D, 430 + D)], ";": [(0, 0, D, D + 90), (0, 430, D, 430 + D)], "!": [(0, 0, D, D), (0, 220, D, CAP)], "'": [(0, 470, D - 20, CAP)], "\"": [(0, 470, D - 20, CAP), (160, 470, 160 + D - 20, CAP)],
        "…": [(0, 0, D, D), (200, 0, 200 + D, D), (400, 0, 400 + D, D)], "·": [(0, 290, D, 290 + D)], "’": [(0, 470, D - 20, CAP)]}
DOTS_EXTRA = {"?": ("05 16 36 45 44 23 22", (W / 2 - D / 2, 0, W / 2 + D / 2, D))}

def pt(code, w):
    x = [HW, HW + CH, w / 2, w - HW - CH, w - HW][int(code[0])]; m = CAP / 2; y = [HW, HW + CH, m - CH, m, m + CH, CAP - HW - CH, CAP - HW][int(code[1])]; return (x, y)
def area(p): return sum(p[i - 1][0] * p[i][1] - p[i][0] * p[i - 1][1] for i in range(len(p))) / 2
def side(pts, sgn, closed):
    n = len(pts); out = []
    for i in range(n):
        a = pts[i - 1] if (closed or i) else None; b = pts[i]; c = pts[(i + 1) % n] if (closed or i < n - 1) else None
        def nrm(p, q): d = math.hypot(q[0] - p[0], q[1] - p[1]); return (-(q[1] - p[1]) / d, (q[0] - p[0]) / d)
        n1 = nrm(a, b) if a else None; n2 = nrm(b, c) if c else None; n1 = n1 or n2; n2 = n2 or n1; mx, my = n1[0] + n2[0], n1[1] + n2[1]; k = mx * mx + my * my
        if k < .55: out += [(b[0] + sgn * HW * n1[0], b[1] + sgn * HW * n1[1]), (b[0] + sgn * HW * n2[0], b[1] + sgn * HW * n2[1])] if (n1[0] * n2[1] - n1[1] * n2[0]) * sgn < 0 else [(b[0] + sgn * HW * 2 * mx / max(k, .3), b[1] + sgn * HW * 2 * my / max(k, .3))]
        else: out.append((b[0] + sgn * HW * 2 * mx / k, b[1] + sgn * HW * 2 * my / k))
    return out
def clip(p, w):
    for ax, lim, s in ((1, 0, 1), (1, CAP, -1), (0, 0, 1), (0, w, -1)):
        q = []
        for i in range(len(p)):
            a, b = p[i - 1], p[i]; da, db = (a[ax] - lim) * s, (b[ax] - lim) * s
            if (da < 0) != (db < 0): t = da / (da - db); q.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
            if db >= 0: q.append(b)
        p = q
    return p
def ends(pts):
    pts = list(pts)
    for i, j in ((0, 1), (-1, -2)):
        d = math.hypot(pts[i][0] - pts[j][0], pts[i][1] - pts[j][1]); diag = min(abs(pts[i][0] - pts[j][0]), abs(pts[i][1] - pts[j][1])) > 1; e = HW * (2.2 if diag else 1); pts[i] = (pts[i][0] + (pts[i][0] - pts[j][0]) / d * e, pts[i][1] + (pts[i][1] - pts[j][1]) / d * e)
    return pts
def strokes(spec, w):
    cs = []
    for s in spec.split("|"):
        loop = s[0] == "o"; pts = [pt(c, w) for c in s.lstrip("o").split()]
        if loop:
            a, b = side(pts, 1, True), side(pts, -1, True); a, b = sorted((a, b), key=lambda p: -abs(area(p))); cs += [a if area(a) < 0 else a[::-1], b if area(b) > 0 else b[::-1]]
        else: pts = ends(pts); p = clip(side(pts, 1, False) + side(pts, -1, False)[::-1], w); cs.append(p if area(p) < 0 else p[::-1])
    return cs
def box(b): return [(b[0], b[1]), (b[0], b[3]), (b[2], b[3]), (b[2], b[1])]

glyphs = [(500, [box((40, 0, 460, 700)), box((100, 60, 400, 640))[::-1]]), (260, [])]; cmap = {32: 1, 160: 1}; BEAR = 45
def add(ch, w, cs, scale=1.0, codes=None):
    cs = [[(round((x) * scale + BEAR), round(y * scale)) for x, y in c] for c in cs]; cmap.update({c: len(glyphs) for c in (codes or [ord(ch)])}); glyphs.append((round(w * scale + 2 * BEAR), cs))
for ch, spec in G.items():
    w = WIDTH.get(ch, W); add(ch, w, strokes(spec, w))
    if ch.isalpha(): add(ch, w, strokes(spec, w), .80, [ord(ch.lower())])
for ch, bs in DOTS.items(): add(ch, max(b[2] for b in bs), [box(b) for b in bs])
for ch, (spec, b) in DOTS_EXTRA.items(): add(ch, W, strokes(spec, W) + [box(b)])

def build():
    glyf = b""; loca = [0]; hmtx = b""; mp = mc = 0; X0 = Y0 = 9999; X1 = Y1 = -9999
    for adv, cs in glyphs:
        cs = [[p for i, p in enumerate(c) if p != c[i - 1]] for c in cs]; g = b""; x0 = 0
        if cs:
            P = [p for c in cs for p in c]; x0, y0, x1, y1 = min(p[0] for p in P), min(p[1] for p in P), max(p[0] for p in P), max(p[1] for p in P); X0, Y0, X1, Y1 = min(X0, x0), min(Y0, y0), max(X1, x1), max(Y1, y1); mp = max(mp, len(P)); mc = max(mc, len(cs))
            g = struct.pack(">hhhhh", len(cs), x0, y0, x1, y1); e = -1
            for c in cs: e += len(c); g += struct.pack(">H", e)
            g += struct.pack(">H", 0) + b"\x01" * len(P); xs = [0] + [p[0] for p in P]; ys = [0] + [p[1] for p in P]; g += b"".join(struct.pack(">h", xs[i + 1] - xs[i]) for i in range(len(P))) + b"".join(struct.pack(">h", ys[i + 1] - ys[i]) for i in range(len(P)))
            g += b"\0" * (-len(g) % 4)
        glyf += g; loca.append(len(glyf)); hmtx += struct.pack(">Hh", adv, x0)
    n = len(glyphs); codes = sorted(cmap); segs = [(c, c, cmap[c] - c) for c in codes] + [(0xFFFF, 0xFFFF, 1)]; sc = len(segs); es = int(math.log2(sc)); sr = 2 * 2 ** es
    sub = struct.pack(">HHHHHHH", 4, 16 + 8 * sc, 0, sc * 2, sr, es, sc * 2 - sr) + b"".join(struct.pack(">H", s[1]) for s in segs) + b"\0\0" + b"".join(struct.pack(">H", s[0]) for s in segs) + b"".join(struct.pack(">H", s[2] & 0xFFFF) for s in segs) + b"\0\0" * sc
    names = {0: "Drawn for this game by ArtSource/make_font.py", 1: "Station Display", 2: "Regular", 3: "StationDisplay 1.0", 4: "Station Display", 5: "Version 1.0", 6: "StationDisplay-Regular"}; ns = b""; nr = b""
    for k, v in names.items(): u = v.encode("utf-16-be"); nr += struct.pack(">HHHHHH", 3, 1, 0x409, k, len(u), len(ns)); ns += u
    now = 3849984000; ab = round(sum(g[0] for g in glyphs) / n)
    t = {"head": struct.pack(">IIIIHHQQhhhhHHhhh", 0x10000, 0x10000, 0, 0x5F0F3CF5, 3, 1000, now, now, X0, Y0, X1, Y1, 0, 8, 2, 1, 0),
         "hhea": struct.pack(">IhhhHhhhhhhhhhhhH", 0x10000, 850, -200, 0, max(g[0] for g in glyphs), 0, 0, X1, 1, 0, 0, 0, 0, 0, 0, 0, n), "maxp": struct.pack(">IHHHHHHHHHHHHHH", 0x10000, n, mp, mc, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0),
         "OS/2": struct.pack(">HhHHHhhhhhhhhhhh", 4, ab, 700, 5, 0, 650, 600, 0, 75, 650, 600, 0, 350, 50, 300, 0) + b"\0" * 10 + struct.pack(">IIII", 3, 0, 0, 0) + b"STN " + struct.pack(">HHHhhhHHIIhhHHH", 0x40, 32, max(codes), 850, -200, 0, 850, 200, 1, 0, 560, 700, 0, 32, 1),
         "hmtx": hmtx, "cmap": struct.pack(">HHHHI", 0, 1, 3, 1, 12) + sub, "loca": b"".join(struct.pack(">I", o) for o in loca), "glyf": glyf, "name": struct.pack(">HHH", 0, len(names), 6 + 12 * len(names)) + nr + ns, "post": struct.pack(">IIhhIIIII", 0x30000, 0, -100, 50, 0, 0, 0, 0, 0)}
    csum = lambda b: sum(struct.unpack(">%dI" % (len(b + b"\0" * (-len(b) % 4)) // 4), b + b"\0" * (-len(b) % 4))) & 0xFFFFFFFF
    k = len(t); e = int(math.log2(k)); head = struct.pack(">IHHHH", 0x10000, k, 16 * 2 ** e, e, 16 * k - 16 * 2 ** e); off = 12 + 16 * k; rec = b""; body = b""
    for tag in sorted(t): d = t[tag]; rec += tag.encode() + struct.pack(">III", csum(d), off + len(body), len(d)); body += d + b"\0" * (-len(d) % 4)
    f = head + rec + body; adj = (0xB1B0AFBA - csum(f)) & 0xFFFFFFFF; i = f.index(t["head"]); f = f[:i + 8] + struct.pack(">I", adj) + f[i + 12:]; open(OUT, "wb").write(f); print("font", n, "glyphs", len(f), "bytes")
build()
