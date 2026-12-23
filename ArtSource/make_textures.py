"""Generates every texture the art uses (tiling surface detail, FX sprites, space skybox).
Run: python3 ArtSource/make_textures.py   (needs numpy + pillow)"""
import os, sys, math
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Art", "Textures")

def save(name, a):
    a = np.clip(a, 0, 1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name))

def spectral(n, beta, seed, lo=1, hi=1e9, aniso=(1, 1)):
    """Tileable noise with a 1/f^beta spectrum, normalised to 0..1."""
    r = np.random.default_rng(seed)
    fy = np.fft.fftfreq(n)[:, None] * n * aniso[1]
    fx = np.fft.fftfreq(n)[None, :] * n * aniso[0]
    f = np.sqrt(fx * fx + fy * fy); f[0, 0] = 1
    amp = f ** (-beta); amp[(f < lo) | (f > hi)] = 0; amp[0, 0] = 0
    x = np.fft.ifft2(np.fft.fft2(r.standard_normal((n, n))) * amp).real
    x = (x - x.mean()) / x.std()
    return np.clip(x * 0.18 + 0.5, 0, 1)

def normal_from_height(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5

def scratches(n, count, seed, lmin, lmax, wide=1):
    r = np.random.default_rng(seed)
    im = Image.new("L", (n * 2, n * 2), 0); d = ImageDraw.Draw(im)
    for _ in range(count):
        x, y = r.uniform(0, n, 2); a = r.normal(0.5, 0.9); l = r.uniform(lmin, lmax)
        bend = r.uniform(-0.15, 0.15); v = int(r.uniform(40, 255)); pts = []
        for t in np.linspace(0, 1, 6):
            pts.append((x + math.cos(a + bend * t) * l * t, y + math.sin(a + bend * t) * l * t))
        for ox in (0, n):
            for oy in (0, n):
                d.line([(p[0] + ox - n / 2, p[1] + oy - n / 2) for p in pts], fill=v, width=wide)
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(0.6)), float) / 255
    # wrap the four quadrants so it tiles
    return np.maximum.reduce([a[:n, :n], a[n:, :n], a[:n, n:], a[n:, n:]])

def detail():
    n = 1024
    grime = spectral(n, 1.55, 1, 2)
    blot = spectral(n, 1.0, 2, 5)
    grime = np.clip((grime * 0.65 + blot * 0.35 - 0.36) * 2.6, 0, 1)
    scr = np.maximum(scratches(n, 420, 3, 20, 190), scratches(n, 60, 4, 120, 420) * 0.8)
    fine = spectral(n, 0.35, 5, 20)
    wear = np.clip(spectral(n, 0.95, 6, 6) * 0.6 + spectral(n, 0.4, 7, 40) * 0.4, 0, 1)
    save("T_SurfaceDetail.png", np.dstack([grime, scr, fine, wear]))
    h = spectral(n, 1.2, 8, 6) * 0.9 + fine * 0.10 - scr * 0.25
    save("T_SurfaceNormal.png", normal_from_height(h, 2.4))

def creature():
    """Tiling skin: irregular scales + pores (height -> normal, plus a cavity mask)."""
    n = 512; r = np.random.default_rng(11); k = 260
    pts = r.uniform(0, n, (k, 2)); yy, xx = np.mgrid[0:n, 0:n]
    d1 = np.full((n, n), 1e9); d2 = np.full((n, n), 1e9)
    for p in pts:
        dx = np.abs(xx - p[0]); dx = np.minimum(dx, n - dx); dy = np.abs(yy - p[1]); dy = np.minimum(dy, n - dy)
        d = np.sqrt(dx * dx + dy * dy); m = d < d1
        d2 = np.where(m, d1, np.minimum(d2, d)); d1 = np.where(m, d, d1)
    cell = np.clip((d2 - d1) / 9, 0, 1)
    h = np.sqrt(cell) * 0.8 + spectral(n, 0.7, 12, 10) * 0.35
    save("T_SkinNormal.png", normal_from_height(h, 3.0))
    save("T_SkinDetail.png", np.dstack([cell, spectral(n, 1.4, 13, 2), spectral(n, 0.5, 14, 20)]))

# ---- FX sprites -------------------------------------------------------------------------------
def rgba(a):  # white sprite with alpha
    a = np.clip(a, 0, 1); return np.dstack([np.ones_like(a)] * 3 + [a])

def fx():
    n = 256; y, x = np.mgrid[0:n, 0:n]; u = (x + .5) / n * 2 - 1; v = (y + .5) / n * 2 - 1
    r = np.hypot(u, v); t = np.arctan2(v, u)
    save("FX_Glow.png", rgba(np.clip(1 - r, 0, 1) ** 2.4))
    save("FX_Ring.png", rgba(np.exp(-((r - 0.78) / 0.06) ** 2) + 0.35 * np.clip((r - 0.25) / 0.5, 0, 1) * (r < 0.78)))
    save("FX_Spark.png", rgba(np.exp(-(v / 0.10) ** 2) * np.clip(1 - np.abs(u), 0, 1) ** 1.3))
    rn = np.random.default_rng(3); s = np.zeros_like(r)
    for i in range(9):  # star-shaped muzzle flash
        a = i * 2 * np.pi / 9 + rn.uniform(-.2, .2); ln = rn.uniform(.45, .98); w = rn.uniform(.05, .11)
        du = u * np.cos(a) + v * np.sin(a); dv = -u * np.sin(a) + v * np.cos(a)
        s = np.maximum(s, np.clip(1 - du / ln, 0, 1) ** 1.1 * np.exp(-(dv / (w * np.clip(1.1 - du / ln, .05, 2))) ** 2) * (du > 0))
    save("FX_Flash.png", rgba(s + np.clip(1 - r * 2.4, 0, 1) ** 1.2))
    # smoke flipbook 4x4: puffs that erode over their life
    sheet = np.zeros((512, 512)); m = 128; yy, xx = np.mgrid[0:m, 0:m]; uu = (xx + .5) / m * 2 - 1; vv = (yy + .5) / m * 2 - 1
    base = [spectral(256, 1.5, 40 + i, 2) for i in range(3)]
    for f in range(16):
        k = f / 15; o = int(k * 40)
        nz = sum(b[o:o + m, 20 * i + o:20 * i + o + m] for i, b in enumerate(base)) / 3
        rr = np.hypot(uu, vv); a = np.clip(1.15 - rr * 1.25 + (nz - .5) * 2.4, 0, 1) * np.clip((1 - rr) * 4, 0, 1)
        a = np.clip((a - k * .75) / (1.02 - k * .72), 0, 1)
        sheet[(f // 4) * m:(f // 4) * m + m, (f % 4) * m:(f % 4) * m + m] = a
    save("FX_Smoke.png", rgba(sheet))
    # tileable swirl noise for portal / shield / plasma shaders (3 independent layers)
    save("T_FxNoise.png", np.dstack([np.clip((spectral(512, 1.3, 21, 2) - .5) * 1.8 + .5, 0, 1),
                                    np.clip((spectral(512, 1.0, 22, 4) - .5) * 1.8 + .5, 0, 1),
                                    1 - np.clip(np.abs(spectral(512, 1.15, 23, 3) - .5) * 9, 0, 1)]))

# ---- space skybox -----------------------------------------------------------------------------
def vnoise(p, seed):
    """3D value noise, p = (...,3)."""
    r = np.random.default_rng(seed); g = r.random((32, 32, 32)).astype(np.float32)
    i = np.floor(p).astype(int); f = (p - i).astype(np.float32); f = f * f * (3 - 2 * f); out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = np.abs(1 - dx - f[..., 0]) * np.abs(1 - dy - f[..., 1]) * np.abs(1 - dz - f[..., 2])
                out = out + w * g[(i[..., 0] + dx) & 31, (i[..., 1] + dy) & 31, (i[..., 2] + dz) & 31]
    return out

def fbm(p, seed, oct=5):
    s = 0; a = .5; t = 0
    for o in range(oct): s = s + a * vnoise(p * 2 ** o + o * 7.3, seed + o); t += a; a *= .5
    return s / t

def dirv(az, el):
    az, el = math.radians(az), math.radians(el)
    return np.array([math.sin(az) * math.cos(el), math.sin(el), math.cos(az) * math.cos(el)])

SUN = dirv(72, 28)

def planet(img, D, az, el, rad, kind, seed):
    c = dirv(az, el); cosr = math.cos(math.radians(rad)); d = D @ c
    k = 1 / math.sin(math.radians(rad)); b = d * k; disc = b * b - (k * k - 1)
    hit = (disc > 0) & (d > 0); P = D[hit] * (b[hit] - np.sqrt(disc[hit]))[:, None]; N = P - c * k
    L = SUN * 0.9 + np.array([0, .1, -0.55]); L /= np.linalg.norm(L)
    nl = N @ L; day = np.clip(nl * 1.15 + .08, 0, 1)
    if kind == "ice":
        h = fbm(N * 2.1 + 5, seed, 7); m = np.clip((h - .5) * 14, 0, 1)[:, None]
        q = fbm(N * 6 + 2, seed + 20, 5)[:, None]
        ocean = np.array([.02, .10, .22]) + q * np.array([.01, .05, .09]); land = np.array([.36, .26, .19]) * (.55 + q)
        col = ocean * (1 - m) + land * m
        cl = np.clip((fbm(N * 3 + fbm(N * 3, seed + 40, 3)[:, None] * 1.6, seed + 50, 7) - .5) * 5, 0, 1)[:, None]
        col = col * (1 - cl) + np.array([.82, .88, .95]) * cl; at = np.array([.25, .6, 1.0])
    else:
        w = fbm(N * np.array([1.2, 5, 1.2]), seed, 5); lat = N[:, 1] * 9 + w * 3.2
        s = (np.sin(lat) * .5 + .5)[:, None]; s2 = (np.sin(lat * 2.7 + 1) * .5 + .5)[:, None]
        col = np.array([.62, .36, .22]) * s + np.array([.86, .70, .52]) * (1 - s); col = col * (.72 + .28 * s2); at = np.array([1, .6, .35])
    V = -D[hit]; fr = np.clip(1 - np.abs(np.sum(N * V, 1)), 0, 1)[:, None]
    lit = col * day[:, None] * 1.05 + at * fr ** 3 * (day[:, None] * 1.1 + .02) + col * .004
    edge = np.clip(disc[hit] * 900, 0, 1)[:, None]
    img[hit] = img[hit] * (1 - edge) + lit * edge
    ang = np.degrees(np.arccos(np.clip(d, -1, 1))); halo = np.exp(-np.clip(ang - rad, 0, 99) / (rad * .055)) * (~hit)
    q = D - c * d[..., None]; q /= np.linalg.norm(q, axis=-1, keepdims=True) + 1e-6
    img += at * (halo * np.clip(q @ L * .9 + .25, 0, 1) * .55)[..., None]
    if kind == "gas":  # rings
        up = np.array([.34, .92, .20]); up /= np.linalg.norm(up); den = D @ up
        t = (c * k) @ up / np.where(np.abs(den) < 1e-5, 1e-5, den); R = np.linalg.norm(D * t[..., None] - c * k, axis=-1)
        ok = (t > 0) & (R > 1.35) & (R < 2.3); front = t < np.where(hit, 0, 1e9)
        zz = np.zeros(hit.shape); zz[hit] = np.linalg.norm(P, axis=1); ok &= (~hit) | (t < zz)
        prof = .55 + .45 * np.sin(R * 38) * np.sin(R * 91 + 2); prof *= np.clip((R - 1.35) * 12, 0, 1) * np.clip((2.3 - R) * 9, 0, 1) * (np.abs(R - 1.86) > .035)
        a = (ok * prof * .7)[..., None]; img[:] = img * (1 - a) + np.array([.85, .70, .55]) * a * .75

def skybox():
    W, H = 4096, 2048
    lon = ((np.arange(W) + .5) / W * 2 - 1) * np.pi; lat = (.5 - (np.arange(H) + .5) / H) * np.pi
    cl = np.cos(lat)[:, None]
    D = np.dstack([np.sin(lon)[None] * cl, np.repeat(np.sin(lat)[:, None], W, 1), np.cos(lon)[None] * cl]).astype(np.float32)
    small = D[::2, ::2]
    warp = np.dstack([fbm(small * 2 + s, 60 + i * 9, 4) for i, s in enumerate((0, 9, 17))])
    a = fbm(small * 1.7 + warp * 1.5, 90, 6); b = fbm(small * 2.6 + warp * 2.0 + 11, 120, 6)
    na = np.clip((a - .46) * 3.2, 0, 1) ** 1.6; nb = np.clip((b - .5) * 3.6, 0, 1) ** 1.7
    neb = na[..., None] * np.array([.05, .16, .34]) + nb[..., None] * np.array([.30, .07, .26]) + (na * nb)[..., None] * np.array([.5, .35, .3])
    neb = neb.repeat(2, 0).repeat(2, 1); img = neb * .55 + np.array([.004, .006, .012])
    r = np.random.default_rng(5); n = 9000; z = r.uniform(-1, 1, n); az = r.uniform(-np.pi, np.pi, n); el = np.arcsin(z)
    mag = r.pareto(1.6, n) * .10 + .08; tint = r.random(n)
    for i in range(n):
        cx = (az[i] / np.pi * .5 + .5) * W; cy = (.5 - el[i] / np.pi) * H; m = min(mag[i], 2.6); s = .55 + min(m, 1.4) * .75
        sx = s / max(.12, math.cos(el[i])); R = int(3 * s + 2); Rx = int(3 * sx + 2)
        ys = np.arange(int(cy) - R, int(cy) + R + 1); xs = np.arange(int(cx) - Rx, int(cx) + Rx + 1); ys = ys[(ys >= 0) & (ys < H)]
        g = np.exp(-(((xs + .5 - cx) / sx) ** 2)[None] - (((ys + .5 - cy) / s) ** 2)[:, None])
        c = np.array([1, .82, .66]) if tint[i] < .25 else np.array([.7, .83, 1]) if tint[i] > .6 else np.array([1, 1, 1])
        img[np.ix_(ys, xs % W)] += g[..., None] * c * m
    planet(img, D, 13, 15, 17, "ice", 200)
    planet(img, D, -84, 9, 13, "gas", 300)
    ang = np.degrees(np.arccos(np.clip(D @ SUN, -1, 1)))
    sun = np.exp(-(ang / 1.6) ** 4) * 3 + np.exp(-ang / 2.6) * 1.1 + np.exp(-ang / 13) * .22
    img += sun[..., None] * np.array([1, .9, .74])
    save("T_SpaceSky.png", (1 - np.exp(-img * 1.25)) ** (1 / 2.2) * 1.02)

def ui():
    """HUD / menu sprites: angular 9-slice panels and icons drawn at 4x then reduced."""
    def draw(size, fn, name):
        im = Image.new("RGBA", (size[0] * 4, size[1] * 4), (255, 255, 255, 0)); fn(ImageDraw.Draw(im)); im.resize(size, Image.LANCZOS).save(os.path.join(OUT, name))
    W = (255, 255, 255, 255)
    def chamfer(d, s, c, **k): d.polygon([(c, 0), (s - 1, 0), (s - 1, s - c), (s - c, s - 1), (0, s - 1), (0, c)], **k)
    draw((64, 64), lambda d: chamfer(d, 256, 64, fill=W), "UI_Panel.png")
    def outline(d):
        chamfer(d, 256, 64, fill=W); c = 64; s = 256; w = 8
        d.polygon([(c + 3, w), (s - w, w), (s - w, s - c - 3), (s - c - 3, s - w), (w, s - w), (w, c + 3)], fill=(255, 255, 255, 0))
    draw((64, 64), outline, "UI_PanelOutline.png")
    draw((32, 32), lambda d: d.polygon([(36, 0), (127, 0), (91, 127), (0, 127)], fill=W), "UI_Slant.png")
    g = np.linspace(0, 1, 256)[None].repeat(8, 0); save("UI_FadeLeft.png", rgba(1 - g ** 1.4))
    # sniper scope: black tube with a soft inner shadow, and the reticle that sits in it
    n = 1024; y, x = np.mgrid[0:n, 0:n]; u = (x + .5) / n * 2 - 1; v = (y + .5) / n * 2 - 1; r = np.hypot(u, v)
    a = np.clip((r - .925) / .012, 0, 1) + .75 * np.clip((r - .62) / .32, 0, 1) ** 3; rim = np.exp(-((r - .918) / .006) ** 2) * .35
    save("UI_Scope.png", np.dstack([rim, rim * 1.1, rim * 1.2, np.clip(a, 0, 1)]))
    px = 1.5 / 512; line = lambda d, w: np.clip((w - np.abs(d)) / px + .5, 0, 1)
    arm = lambda p, q: np.maximum(line(q, .0016) * (np.abs(p) > .045) * (np.abs(p) < .86), line(q, .006) * (np.abs(p) > .5) * (np.abs(p) < .86))
    ret = np.maximum(arm(u, v), arm(v, u) * ~((v < 0) & (v > -.5)))
    for k in range(1, 9): ret = np.maximum(ret, line(v - k * .055, .0014) * (np.abs(u) < (.030 if k % 2 == 0 else .016))); ret = np.maximum(ret, np.maximum(line(u - k * .055, .0014), line(u + k * .055, .0014)) * (np.abs(v) < (.022 if k % 2 == 0 else .012)))
    ret = np.maximum(ret, np.clip((.0055 - r) / px + .5, 0, 1)); ring = line(r - .30, .0014) * (np.abs(np.abs(u) - np.abs(v)) < .12) * .7
    save("UI_Reticle.png", rgba(np.maximum(ret, ring)))

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    with ProcessPoolExecutor(5) as ex:
        for f in [ex.submit(j) for j in (detail, creature, fx, skybox, ui)]: f.result()
