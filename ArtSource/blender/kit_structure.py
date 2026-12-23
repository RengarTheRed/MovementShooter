"""Walls, floors, ceilings, doors, platforms: the modular shell of the station."""
import math
from kitlib import *

MODELS_REG = {}
def model(name, ao=0.4, rays=14, folder="Kit"):
    def d(fn): MODELS_REG[name] = (fn, ao, rays, folder); return fn
    return d

def back(k, x0, y0, x1, y1, z=0, slot=GM):
    """Flat rectangle. Screens stand 8 mm off their panel: closer than about 5 mm flickers from across a big room."""
    k.face([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], (0, 0, 1), slot, 0, .2)

# ---- wall modules: 4 m wide, origin bottom centre, front = +Z --------------------------------------
@model("Wall_Base_1")
def _(k):
    back(k, -2, 0, 2, 1)
    with k.push(T(0, 0, 0), R("y", 90)):  # kick plate profile extruded along X
        k.plate([(-.13, 0), (0, 0), (0, .3), (-.05, .3), (-.13, .16)], -1.99, 1.99, GM, 0)
    for x in (-1.5, -.5, .5, 1.5): k.box((x, .13, .115), (.62, .1, .03), RB, .008)
    k.plate(rect(-1.98, .34, -.02, .93, .05), 0, .055, PB, .012); k.plate(rect(.02, .34, 1.98, .93, .05), 0, .055, PB, .012)
    k.louvre(.9, .46, 1.72, .8, .062, 5); k.plate(rect(-1.8, .56, -.9, .6), .055, .062, AC, .002); k.plate(rect(-.82, .56, -.74, .6), .055, .062, AC, .002)
    k.bolts(-1.9, .41, -.1, .86, .055); k.box((0, .965, .035), (3.98, .05, .07), ST, .01)

@model("Wall_PanelA_3")
def _(k):
    back(k, -2, 0, 2, 3)
    k.plate([(-1.98, .02), (.62, .02), (.62, 1.0), (.92, 1.3), (.92, 2.98), (-1.68, 2.98), (-1.98, 2.68)], 0, .06, PA, .014)
    k.plate(rect(-1.62, 1.75, .56, 2.62, .12), .06, .085, PA, .012); k.plate(rect(-1.62, .34, .3, 1.45, .12, "1010"), .06, .078, PA, .010)
    k.plate([(-1.62, 1.55), (-.7, 1.55), (-.62, 1.63), (-1.62, 1.63)], .06, .07, AC, .003); k.bolts(-1.88, .12, .52, 2.86, .06)
    # tech recess
    k.ring([(.66, .02), (1.98, .02), (1.98, 2.98), (.96, 2.98), (.96, 1.28), (.66, .98)], [(.76, .12), (1.88, .12), (1.88, 2.88), (1.06, 2.88), (1.06, 1.24), (.76, .94)], 0, .07, PB, .012)
    k.greeble(.82, .2, 1.84, 1.1, 0, 14, 3); k.greeble(1.12, 1.4, 1.84, 2.2, 0, 10, 4)
    for i, x in enumerate((1.16, 1.27, 1.38)): k.tube([(x, .12, .03), (x, 2.88, .03)], .024, (CB, RB, CU)[i], 6)
    k.box((1.63, 2.5, .03), (.36, .5, .05), GM, .01); back(k, 1.49, 2.32, 1.77, 2.68, .063, SC)
    for i in range(3): k.box((1.52 + i * .1, 2.29, .058), (.05, .02, .012), GL, .002)

@model("Wall_PanelB_3")
def _(k):
    back(k, -2, 0, 2, 3)
    k.plate([(-1.98, .02), (1.98, .02), (1.98, .84), (.5, .84), (.3, 1.04), (-1.98, 1.04)], 0, .05, PB, .014)
    k.plate([(-1.98, 1.08), (.32, 1.08), (.52, .88), (1.98, .88), (1.98, 2.3), (-1.4, 2.3), (-1.6, 2.5), (-1.98, 2.5)], 0, .075, PA, .016)
    k.plate([(-1.98, 2.54), (-1.58, 2.54), (-1.38, 2.34), (1.98, 2.34), (1.98, 2.98), (-1.98, 2.98)], 0, .05, PA, .014)
    k.plate(rect(-1.75, 1.3, -.35, 2.1, .14, "0101"), .075, .095, PA, .01); k.plate(rect(.75, 1.05, 1.8, 2.12, .1), .075, .09, PB, .01)
    k.louvre(.9, 1.2, 1.65, 1.95, .093, 8); k.plate([(-1.98, .4), (.0, .4), (.16, .56), (-1.98, .56)], .05, .06, AC, .003)
    k.louvre(-1.2, 2.58, .9, 2.88, .056, 4); k.bolts(-1.88, 1.18, 1.88, 2.2, .075); k.bolts(-1.88, .1, 1.88, .74, .05)
    k.box((-.02, 1.7, .08), (.05, .6, .02), GL, .004)

@model("Wall_PanelC_3")
def _(k):
    back(k, -2, 0, 2, 3)
    k.ring(rect(-1.98, .02, 1.98, 2.98, .22), rect(-1.76, .34, 1.76, 2.66, .16), 0, .1, PB, .02, inside=GM)
    for i, (y, r, s) in enumerate(((.62, .075, CU), (.86, .05, ST), (1.02, .05, ST), (2.28, .09, PA), (2.05, .04, CB))):
        k.tube([(-1.76, y, .06 if r < .08 else .03), (1.76, y, .06 if r < .08 else .03)], r, s, 10)
        for x in (-1.2, 0, 1.2): k.box((x, y, .05), (.07, r * 2.5, .11), GM, .01)
    k.plate(rect(-1.5, 1.2, .1, 1.9, .1), 0, .06, PA, .012); k.greeble(.2, 1.2, 1.6, 1.9, 0, 18, 9)
    k.box((-.7, 1.55, .075), (1.1, .35, .03), GM, .008); back(k, -1.2, 1.41, -.2, 1.69, .098, SC)
    k.plate(rect(-1.6, 2.76, 1.6, 2.88), .1, .108, AC, .003)

@model("Wall_Window_3")
def _(k):
    o = rect(-1.98, .02, 1.98, 2.98, .15); i = rect(-1.62, .36, 1.62, 2.64, .42)
    # sealed ring: straight run of frames through the wall depth
    n = 8; o = rect(-1.98, .02, 1.98, 2.98, .15)
    k.ring(o, i, 0, .1, PB, .02, inside=GM)
    i2 = rect(-1.5, .48, 1.5, 2.52, .4)
    with k.push(T(0, 0, -.12)): k.ring(rect(-1.66, .32, 1.66, 2.68, .42), i2, -.08, .1, GM, .015)
    with k.push(T(0, 0, -.32)): k.ring(rect(-1.6, .38, 1.6, 2.62, .42), rect(-1.44, .54, 1.44, 2.46, .38), -.18, .06, ST, .015)
    for c in ((-2, 0, -1.98, 3), (1.98, 0, 2, 3), (-2, 0, 2, .02), (-2, 2.98, 2, 3)): back(k, *c)
    for x in (-1.8, 1.8):
        for y in (.7, 1.5, 2.3): k.bolt(x, y, .1, .03)
    k.box((0, .19, .1), (1.4, .06, .03), GL, .006); k.plate(rect(-1.5, 2.76, -.4, 2.84), .1, .106, AC, .002)

@model("Glass_Window", 0, 1)
def _(k):
    back(k, -1.62, .36, 1.62, 2.64, -.24, DG)

@model("Wall_PanelD_2")
def _(k):
    back(k, -2, 0, 2, 2)
    k.plate(rect(-1.98, .02, -.02, 1.98, .1, "0100"), 0, .055, PA, .014); k.plate(rect(.02, .02, 1.98, 1.98, .1, "1000"), 0, .055, PA, .014)
    k.plate(rect(-1.72, .5, -.28, 1.72, .14), .055, .075, PA, .012); k.louvre(.34, 1.18, 1.68, 1.68, .062, 6)
    k.plate(rect(.3, .3, 1.7, .98, .1), .055, .07, PB, .01); k.bolts(-1.88, .12, -.12, 1.88, .055); k.bolts(.12, .12, 1.88, 1.88, .055)
    k.plate(rect(-1.7, .24, -.9, .32), .055, .062, AC, .002)

@model("Wall_PanelE_2")
def _(k):
    back(k, -2, 0, 2, 2)
    k.plate(rect(-1.98, .02, 1.98, .7, .06), 0, .05, PB, .014); k.plate(rect(-1.98, 1.5, 1.98, 1.98, .06), 0, .05, PA, .014)
    k.box((0, 1.1, .09), (3.98, .34, .2), GM, .03)
    for x in (-1.5, -.5, .5, 1.5): k.box((x, 1.1, .1), (.12, .5, .24), PB, .02)
    k.tube([(-2, .82, .05), (2, .82, .05)], .045, CU, 8); k.tube([(-2, 1.4, .04), (2, 1.4, .04)], .03, CB, 6)
    k.bolts(-1.85, .14, 1.85, .58, .05)

@model("Wall_Top_1")
def _(k):
    back(k, -2, 0, 2, 1)
    k.plate(rect(-1.98, .02, 1.98, .44, .04), 0, .05, PA, .012)
    with k.push(R("y", 90)): k.plate([(-.26, .5), (0, .46), (0, .98), (-.26, .98)], -2, 2, PB, 0)
    k.box((0, .5, .13), (3.9, .035, .13), GM, .01); k.box((0, .478, .13), (3.8, .03, .07), GL, .004)
    for x in (-1, 1): k.box((x, .74, .27), (.9, .3, .03), PA, .01)
    k.box((0, .74, .27), (.5, .12, .025), AC, .006)

@model("Wall_Plain_1")
def _(k):
    back(k, -2, 0, 2, 1)
    for x0, x1 in ((-1.98, -.68), (-.64, .64), (.68, 1.98)): k.plate(rect(x0, .02, x1, .98, .06), 0, .05, PB, .014)
    k.bolts(-1.88, .12, 1.88, .88, .05)

@model("Wall_Fascia_3")
def _(k):  # heavy cladding for pits, catwalk sides and block faces
    back(k, -2, 0, 2, 3)
    for i, x in enumerate((-1, 1)):
        k.plate(rect(x - .98, .02, x + .98, 2.4, .2, "1100"), 0, .07, PB, .02); k.plate(rect(x - .7, .4, x + .7, 2.0, .16), .07, .1, PB, .014); k.bolts(x - .85, .28, x + .85, 2.25, .07, .03)
    k.plate(rect(-1.98, 2.44, 1.98, 2.98), 0, .11, GM, .02); k.plate(rect(-1.9, 2.6, 1.9, 2.8), .11, .125, HZ, .004)
    k.louvre(-1.45, .9, -.55, 1.5, .108, 7); k.box((1, 1.2, .11), (.08, 1.0, .03), GL, .006)

def rib(H):
    def fn(k):
        prof = [(-.24, 0), (.24, 0), (.24, .1), (.15, .2), (-.15, .2), (-.24, .1)]
        with k.push(T(0, 0, 0), R("x", -90)): k.plate([(x, -z) for x, z in reversed(prof)], .55, H - .5, GM, 0)
        for s in (-1, 1): k.box((s * .2, H / 2, .11), (.05, H - 1.3, .14), PB, .012)
        y = .75
        while y < H - .9:
            h = min(1.35, H - .75 - y); k.box((0, y + h / 2, .205), (.2, h - .1, .04), PB if h > .6 else GM, .012)
            if h > .9: k.box((0, y + h / 2, .23), (.035, h * .55, .012), GL, .003)
            y += 1.4
        with k.push(R("y", 90)): k.plate([(-.36, 0), (0, 0), (0, .62), (-.2, .62), (-.36, .36)], -.33, .33, PB, .02, back=True)
        with k.push(R("y", 90)): k.plate([(-.22, H - .62), (0, H - .62), (0, H), (-.62, H), (-.62, H - .16)], -.27, .27, PB, .02, back=True)
        for s in (-1, 1): k.bolt(s * .2, .2, .36, .03); k.bolt(s * .2, .2, .36, .03)
    return fn
for h in (5, 6, 7, 9, 14, 20, 28): MODELS_REG[f"Rib_{h}"] = (rib(h), .5, 12, "Kit")

# ---- floors: 4x4, top at y = 0 ------------------------------------------------------------------------
def floor_plate(k, poly, slot=FL, b=.012, d=.06, top=0):
    with k.push(T(0, top, 0), R("x", -90)): k.plate([(x, -z) for x, z in reversed(poly)], -d, 0, slot, b)
def under(k, w=2, d=2, y=-.05, slot=RB):
    k.face([(-w, y, d), (w, y, d), (w, y, -d), (-w, y, -d)], (0, 1, 0), slot, 0, .2)
def fbolt(k, x, z):
    with k.push(T(x, 0, z), S(1, .35, 1)): k.lathe([(.035, -.02), (.035, 0), (.025, .012), (0, .012)], ST, 6, smooth=False)

@model("Floor_A_4", .15, 8)
def _(k):
    under(k)
    for x in (-1, 1):
        for z in (-1, 1):
            floor_plate(k, rect(x - .985, z - .985, x + .985, z + .985, .09))
            for a in (-.82, .82):
                for c in (-.82, .82): fbolt(k, x + a, z + c)

@model("Floor_B_4", .15, 8)
def _(k):
    under(k)
    floor_plate(k, rect(-1.985, -1.985, 1.985, -1.02, .08)); floor_plate(k, rect(-1.985, 1.02, 1.985, 1.985, .08))
    floor_plate(k, rect(-1.985, -.985, .3, .985, .16)); floor_plate(k, rect(.34, -.985, 1.985, .985, .16), PB)
    for i in range(9): k.box((1.16, 0, -.78 + i * .195), (1.3, .024, .05), ST, .006)  # raised 12 mm: level with the plate they flicker
    for x in (-1.85, .16): 
        for z in (-.85, .85): fbolt(k, x, z)

@model("Floor_C_4", .2, 10)
def _(k):  # grated service channel with light underneath
    under(k, y=-.3)
    floor_plate(k, rect(-1.985, -1.985, -.72, 1.985, .1), d=.3); floor_plate(k, rect(.72, -1.985, 1.985, 1.985, .1), d=.3)
    for x in (-.66, .66): k.box((x, -.03, 0), (.08, .06, 3.97), ST, .012)
    for i in range(26): k.box((0, -.02, -1.9 + i * .152), (1.26, .03, .035), GM, .006)
    for x in (-.3, .3): k.box((x, -.045, 0), (.04, .04, 3.97), GM, .006)
    k.tube([(-.35, -.2, -2), (-.35, -.2, 2)], .07, CU, 8); k.tube([(.1, -.22, -2), (.1, -.22, 2)], .05, CB, 8); k.box((.42, -.24, 0), (.08, .05, 3.6), GL, .01)
    for z in (-1.8, 1.8):
        for x in (-1.85, -.9, .9, 1.85): fbolt(k, x, z)

@model("Floor_Hazard_4", .15, 8)
def _(k):
    under(k)
    floor_plate(k, rect(-1.985, -1.985, 1.985, 1.985, .3))
    with k.push(R("x", -90)): k.ring(rect(-1.9, -1.9, 1.9, 1.9, .28), rect(-1.62, -1.62, 1.62, 1.62, .2), -.01, .004, HZ, .002)

# ---- ceilings: 4x4, visible face is +Y (dresser flips them) -------------------------------------------
@model("Ceiling_A_4", .5, 12)
def _(k):
    k.face([(-2, 0, 2), (2, 0, 2), (2, 0, -2), (-2, 0, -2)], (0, 1, 0), GM, 0, .2)
    for x in (-1, 1):
        for z in (-1, 1): 
            floor_plate(k, rect(x - .9, z - .9, x + .9, z + .9, .16), PB, .02, .1, .07)
            floor_plate(k, rect(x - .6, z - .6, x + .6, z + .6, .12), PA, .014, .05, .10)
    k.box((0, .1, 0), (.2, .2, 4), GM, .03); k.box((0, .08, 0), (4, .16, .16), GM, .03)

@model("Ceiling_B_4", .5, 12)
def _(k):  # ducts and conduit
    k.face([(-2, 0, 2), (2, 0, 2), (2, 0, -2), (-2, 0, -2)], (0, 1, 0), GM, 0, .2)
    floor_plate(k, rect(-1.96, -1.96, -.9, 1.96, .1), PB, .02, .1, .07)
    k.box((.1, .16, 0), (.9, .32, 4), PA, .05)
    for z in (-1.5, -.5, .5, 1.5): k.box((.1, .17, z), (.98, .36, .08), GM, .02)
    for x, r, s in ((.86, .1, CU), (1.12, .07, ST), (1.3, .07, ST), (1.55, .045, CB), (1.66, .045, RB)): k.tube([(x, r + .06, -2), (x, r + .06, 2)], r, s, 10)
    for z in (-1, 1): k.box((1.26, .05, z), (1.1, .1, .1), GM, .015)
    k.box((-1.4, .1, 0), (.5, .1, 1.2), GM, .02)

@model("Lamp_Big", .5, 12)
def _(k):  # hangs under a ceiling, visible face +Y
    with k.push(R("x", -90)):
        k.ring(rect(-1.15, -1.75, 1.15, 1.75, .3), rect(-.86, -1.46, .86, 1.46, .2), 0, .4, PA, .03, inside=GM); k.plate(rect(-1, -1.6, 1, 1.6), 0, .22, GM, 0)
        k.ring(rect(-1.2, -1.8, 1.2, 1.8, .32), rect(-1.1, -1.7, 1.1, 1.7, .3), 0, .26, GM, .02)
    for x in (-.42, .42): k.box((x, .27, 0), (.56, .08, 2.64), LT, .02)
    k.box((0, .33, 0), (.1, .14, 2.86), GM, .02)
    for z in (-1, 0, 1): k.box((0, .37, z), (1.68, .04, .05), GM, .01)

@model("Lamp_Hall")
def _(k):
    with k.push(R("x", -90)): k.ring(rect(-.75, -1.1, .75, 1.1, .2), rect(-.5, -.85, .5, .85, .1), 0, .14, PB, .02)
    k.box((0, .05, 0), (.9, .06, 1.6), LT, .02)
    for z in (-.4, .4): k.box((0, .1, z), (1.0, .04, .05), GM, .01)

# ---- doors --------------------------------------------------------------------------------------------
@model("Door_Frame")
def _(k):  # wraps a 4 x 4 opening; both faces
    inner = [(-2, 0), (2, 0), (2, 4), (-2, 4)]
    for ry in (0, 180):
        with k.push(R("y", ry)):
            for s in (-1, 1):
                p = [(2.24, 0), (2.72, 0), (2.72, 3.6), (2.5, 3.9), (2.5, 4.34), (2.24, 4.34)]
                if s < 0: p = [(-x, y) for x, y in reversed(p)]
                k.plate(p, .2, .36, PB, .025); q = [(2.32, .5), (2.62, .5), (2.62, 1.7), (2.32, 1.7)]
                if s < 0: q = [(-x, y) for x, y in reversed(q)]
                k.plate(q, .36, .385, AC, .008); k.box((s * 2.47, 2.4, .37), (.12, .9, .03), GL, .006)
                k.box((s * 2.47, .22, .36), (.5, .44, .1), GM, .025); k.box((s * 2.47, 3.2, .37), (.3, .4, .04), GM, .01)
            k.plate([(-2.5, 4.06), (2.5, 4.06), (2.5, 4.36), (2.2, 4.62), (-2.2, 4.62), (-2.5, 4.36)], .2, .4, PB, .025)
            k.plate(rect(-1.7, 4.18, 1.7, 4.44, .06), .4, .42, HZ, .004); k.box((-2.0, 4.31, .41), (.16, .14, .03), AL, .006); k.box((2.0, 4.31, .41), (.16, .14, .03), AL, .006)
    k.box((0, 4.13, 0), (4.4, .16, .5), GM, .02)

@model("Door_Panel")
def _(k):  # 4 x 4 x 0.3 blast door, origin at centre
    for ry in (0, 180):
        with k.push(R("y", ry)):
            back(k, -2, -2, 2, 2, .08)
            k.plate([(-1.99, -1.99), (-.1, -1.99), (-.1, -.62), (-.62, -.1), (-.62, .1), (-.1, .62), (-.1, 1.99), (-1.99, 1.99)], .08, .14, PB, .018)
            k.plate([(.1, -1.99), (1.99, -1.99), (1.99, 1.99), (.1, 1.99), (.1, .62), (.62, .1), (.62, -.1), (.1, -.62)], .08, .14, PB, .018)
            for s in (-1, 1):
                for y0, y1 in ((-1.8, -.95), (.95, 1.8)): k.plate(rect(min(s * .35, s * 1.8), y0, max(s * .35, s * 1.8), y1, .14), .14, .165, PA, .014)
                k.plate(rect(min(s * .95, s * 1.8), -.75, max(s * .95, s * 1.8), .75, .16), .14, .16, GM, .014); k.box((s * 1.375, 0, .165), (.5, 1.1, .02), AC, .006)
                k.plate(rect(min(s * .35, s * 1.8), -1.99, max(s * .35, s * 1.8), -1.84), .14, .15, HZ, .003)
            with k.push(T(0, 0, .08), R("x", 90)):
                k.lathe([(.56, 0), (.56, .07), (.5, .1), (.4, .1), (.36, .06), (.3, .06), (.26, .11), (0, .11)], [GM, GM, ST, GM, GL, ST, GM], 24, wear=[0, 1, 0, 1, 0, 1, 0])
            for a in range(0, 360, 60):
                with k.push(R("z", a)): k.box((0, .45, .185), (.07, .12, .03), ST, .008)
            for y in (-1.4, 1.4): k.box((0, y, .1), (.12, .5, .06), GL, .008)

# ---- platforms ------------------------------------------------------------------------------------------
def platform(w, h, d, glow=True):
    def fn(k):
        top = h / 2; nx, nz = max(1, round(w / 2)), max(1, round(d / 2)); m = .14; cw, cd = (w - 2 * m) / nx, (d - 2 * m) / nz
        with k.push(T(0, top - .05, 0)): under(k, w / 2 - .05, d / 2 - .05, 0)
        for i in range(nx):
            for j in range(nz):
                x, z = -w / 2 + m + cw * (i + .5), -d / 2 + m + cd * (j + .5); sl = PB if (i + j) % 3 == 1 else FL
                floor_plate(k, rect(x - cw / 2 + .012, z - cd / 2 + .012, x + cw / 2 - .012, z + cd / 2 - .012, .1), sl, .012, .06, top)
                if (i + j) % 3 == 1:
                    for t in range(5): k.box((x, top + .001, z + (t - 2) * cd * .16), (cw * .6, .014, .05), ST, .004)
        with k.push(T(0, 0, 0), R("x", -90)):  # rim
            k.ring(rect(-w / 2, -d / 2, w / 2, d / 2), rect(-w / 2 + m - .01, -d / 2 + m - .01, w / 2 - m + .01, d / 2 - m + .01), top - .12, top + .012, GM, .02)
        for s in (-1, 1):  # fascia with an inset light line
            for ax, L, off in (("x", w, d / 2), ("z", d, w / 2)):
                with k.push(R("y", (0 if s > 0 else 180) + (0 if ax == "x" else 90))):
                    k.box((0, 0, off - .06), (L - .02, h * .96, .1), PB, .02, "-z")
                    if glow: k.box((0, top - .1, off - .004), (L - .3, .035, .02), GL, .004)
                    n = max(1, round(L / 1.6))
                    for i in range(n):
                        x = -L / 2 + L * (i + .5) / n; k.box((x, -h * .1, off - .008), (L / n * .72, h * .42, .03), PA if i % 2 else GM, .012)
                    for e in (-1, 1): k.box((e * (L / 2 - .1), 0, off - .02), (.22, h + .02, .08), GM, .02)
        # underside: beams, tank, thruster glow
        y = -h / 2
        k.box((0, y - .02, 0), (w - .3, .08, d - .3), GM, .03)
        for i in range(max(2, round(d / 2)) + 1): k.box((0, y - .1, -d / 2 + .3 + (d - .6) * i / max(2, round(d / 2))), (w - .5, .16, .14), PB, .02)
        for s in (-1, 1): k.box((s * w * .3, y - .16, 0), (.18, .2, d - .4), GM, .03)
        if w < 6 and d < 8:
            with k.push(T(0, y - .34, 0)): k.lathe([(0, 0), (min(w, d) * .12, 0), (min(w, d) * .16, .06), (min(w, d) * .22, .3), (0, .3)], [GL, ST, GM, GM], 20, wear=[0, 1, 0, 0])
    return fn
for w, h, d in ((4, .5, 4), (5, .5, 4), (3.5, 1, 6), (5, 1, 10), (3, .8, 3), (4.5, 1, 10), (4.5, 1, 9), (12.8, 1, 7), (3.5, .6, 12), (3.5, .6, 11), (22, 1, 5)):
    MODELS_REG[f"Platform_{w:g}x{h:g}x{d:g}"] = (platform(w, h, d), .4, 10, "Kit")

@model("Ramp_4x8.54")
def _(k):
    L = 8.54; k.box((0, -.02, 0), (3.9, .3, L - .02), GM, .03)
    for i in range(6):
        z = -L / 2 + L * (i + .5) / 6; floor_plate(k, rect(-1.7, z - L / 12 + .015, 1.7, z + L / 12 - .015, .1), FL, .012, .06, .2)
        for t in (-1, 0, 1): k.box((0, .204, z + t * .4), (2.6, .016, .06), ST, .005)
    for s in (-1, 1):
        k.box((s * 1.86, .1, 0), (.26, .24, L), PB, .03); k.box((s * 1.86, .222, 0), (.12, .015, L - .2), HZ, .003); k.box((s * 1.995, .06, 0), (.02, .04, L - .3), GL, .004)

def runwall(L, H):
    def fn(k):  # free-standing 0.6 m slab, long axis Z; energy surfaces are added in Unity
        for s in (-1, 1):
            with k.push(R("y", 90 * s)):
                o = rect(-L / 2, 0, L / 2, H); i = rect(-L / 2 + .3, .42, L / 2 - .3, H - .34); k.ring(o, i, .1, .32, PB, .03, inside=GM)
                k.ring(rect(-L / 2 + .3, .42, L / 2 - .3, H - .34), rect(-L / 2 + .34, .46, L / 2 - .34, H - .38), .1, .27, GL, .004)
                n = round(L / 1.5)
                for t in range(n):
                    x = -L / 2 + L * (t + .5) / n; k.box((x, .2, .325), (L / n * .7, .2, .03), PA if t % 2 else GM, .01); k.box((x, H - .17, .325), (L / n * .55, .1, .03), AC, .006)
        k.box((0, H, 0), (.56, .08, L), GM, .02, "-y"); k.box((0, H + .03, 0), (.16, .03, L - .3), GL, .006)
        for z in (-1, 1): k.box((0, H / 2, z * (L / 2 + .005)), (.5, H - .2, .06), GM, .02); k.box((0, .2, z * (L / 2 - .3)), (.9, .4, .8), PB, .05, "-y"); k.box((0, H * .55, z * (L / 2 + .04)), (.08, H * .5, .02), GL, .005)
    return fn
for L, H in ((9, 5), (12, 5), (10, 6)): MODELS_REG[f"RunWall_{L}x{H}"] = (runwall(L, H), .4, 10, "Kit")

@model("RunFrame_4")
def _(k):  # frame around wall-mounted run panels: a 4 m run, tiled along the wall (y 0 = centre, height set by dresser)
    k.box((0, 0, .04), (4, .16, .1), PB, .02); k.box((0, 0, .095), (3.9, .04, .02), GL, .004)
    for x in (-1.9, 1.9): k.box((x, 0, .06), (.14, .22, .12), GM, .02)

def pillar(H, w):
    def fn(k):
        c = w * .2; k.push(R("x", -90)); k.plate(rect(-w * .42, -w * .42, w * .42, w * .42, c), 0, H, PB, 0); k.pop()
        for a in range(4):
            with k.push(R("y", a * 90)):
                y = .7
                while y < H - 1: 
                    h = min(1.9, H - .8 - y); k.plate(rect(-w * .27, y, w * .27, y + h - .06, w * .06), w * .42, w * .49, PA, .02); y += 1.9
                k.box((0, H * .5, w * .49), (.07, H * .6, .04), GL, .008); k.box((-w * .2, 1.5, w * .495), (.06, .6, .02), AC, .004)
        with k.push(R("x", -90)): k.plate(rect(-w * .59, -w * .59, w * .59, w * .59, w * .2), 0, .6, GM, .06)
        with k.push(R("x", -90)): k.plate(rect(-w * .56, -w * .56, w * .56, w * .56, w * .2), H - .5, H, GM, 0, back=True)
        with k.push(R("x", -90)): k.ring(rect(-w * .5, -w * .5, w * .5, w * .5, w * .18), rect(-w * .45, -w * .45, w * .45, w * .45, w * .16), .6, .68, HZ, .01)
    return fn
for H, w in ((7, 1.6), (9, 1.6), (14, 2.0)): MODELS_REG[f"Pillar_{H}"] = (pillar(H, w), .5, 12, "Kit")

@model("Beam_4")
def _(k):
    k.box((0, 0, 0), (4, .1, .6), GM, .02); k.box((0, .25, 0), (4, .1, .6), GM, .02); k.box((0, -.25, 0), (4, .1, .6), GM, .02); k.box((0, 0, 0), (4, .5, .12), PB, .02)
    for i in range(4): k.box((-1.5 + i, 0, 0), (.08, .46, .5), PB, .015)
    k.tube([(-2, .36, .12), (2, .36, .12)], .05, CB, 8)

@model("Sill_4", .15, 8)
def _(k):  # doorway threshold 4 x .5
    k.box((0, -.03, 0), (3.98, .07, .5), GM, .015)
    for i in range(14): k.box((-1.8 + i * .277, .004, 0), (.12, .012, .4), HZ if i % 2 else ST, .003)

@model("Edge_4", .15, 8)
def _(k):  # hazard lip for pit edges, 4 long along X, front (+Z) hangs over the drop
    k.box((0, -.04, 0), (4, .12, .3), GM, .02); k.box((0, .0215, -.02), (3.96, .006, .2), HZ, .001); k.box((0, -.02, .15), (3.9, .04, .02), GL, .004)

@model("Ramp_Skirt")
def _(k):  # triangular sides for the hangar ramp; origin on the floor, high end towards -Z
    for s in (-1, 1):
        with k.push(R("y", 90)):
            p = [(-3.7, 0), (4.0, 0), (4.0, 2.78)]
            if s > 0: k.plate(p, 1.78, 1.86, PB, .02)
            else: k.push(S(1, 1, -1)); k.plate(p, 1.78, 1.86, PB, .02); k.pop()

def viewport(W, H, n, side, lo, hi):
    def fn(k):
        """Panoramic window: slanted mullions, deep frame, open middle."""
        x0, x1, y0, y1 = -W / 2 + side, W / 2 - side, lo, H - hi
        o = rect(-W / 2, 0, W / 2, H); i = rect(x0, y0, x1, y1, .7)
        o8 = [(-W / 2, .7), (-W / 2 + .7, 0), (W / 2 - .7, 0), (W / 2, .7), (W / 2, H - .7), (W / 2 - .7, H), (-W / 2 + .7, H), (-W / 2, H - .7)]
        o8 = [(-W / 2, y0 + .7), (x0 + .7, 0), (x1 - .7, 0), (W / 2, y0 + .7), (W / 2, y1 - .7), (x1 - .7, H), (x0 + .7, H), (-W / 2, y1 - .7)]
        i8 = i[0:1] + i[1:]
        k.ring(o8, [i[0], i[1], i[2], i[3], i[4], i[5], i[6], i[7]], 0, .14, PB, .03, inside=GM)
        for sx in (-1, 1):
            for ya, yb, c in ((0, y0 + .7, 1), (y1 - .7, H, -1)):
                p = [(-W / 2, ya), (x0 + .7, ya), (-W / 2, yb)] if c > 0 else [(-W / 2, ya), (x0 + .7, yb), (-W / 2, yb)]
                if sx > 0: p = [(-a, b) for a, b in reversed(p)]
                k.plate(p, 0, .12, PB, .02)
        with k.push(T(0, 0, -.3)): k.ring(rect(x0 - .1, y0 - .1, x1 + .1, y1 + .1, .7), rect(x0 + .16, y0 + .16, x1 - .16, y1 - .16, .7), -.3, .3, GM, .03)
        k.box((0, y0 - .16, .16), (x1 - x0 - 1.6, .06, .05), GL, .01); k.box((0, y1 + .16, .16), (x1 - x0 - 1.6, .06, .05), GL, .01)
        for m in range(1, n):
            x = x0 + (x1 - x0) * m / n; lean = (x / (W / 2)) * .9
            with k.push(np.array([[1, -lean / (y1 - y0), 0, x + lean / 2 + lean * y0 / (y1 - y0)], [0, 1, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1.0]])):
                k.box((0, (y0 + y1) / 2, -.2), (.34, y1 - y0 + .1, .5), GM, .05); k.box((0, (y0 + y1) / 2, .07), (.2, y1 - y0 - .3, .06), PB, .02); k.box((0, (y0 + y1) / 2, .11), (.03, (y1 - y0) * .6, .02), GL, .004)
        nb = round(W / 2.6)
        for b in range(nb): k.box((-W / 2 + W * (b + .5) / nb, lo * .3, .15), (W / nb * .7, lo * .3, .05), PA if b % 3 else AC, .015)
    return fn
MODELS_REG["Viewport_Bridge"] = (viewport(40, 8, 6, 2.2, .8, .7), .6, 12, "Kit")
MODELS_REG["Viewport_Command"] = (viewport(14, 4, 3, .8, .5, .45), .6, 12, "Kit")
