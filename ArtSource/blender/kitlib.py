"""Tiny hard-surface modelling library for the station art.

Author space matches Unity: X right, Y up, Z forward, metres. Every part is chamfered and carries:
  UV0.x  palette slot (see Station/Surface)    colour  r = AO, g = edge wear, b = panel variation
"""
import bpy, math, os, random
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

PA, PB, AC, ST, GM, RB, FL, GL, LT, AL, HZ, SC, CU, CB, WP, DG = range(16)
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
MODELS = os.path.join(ROOT, "Assets", "Art", "Models")


def T(x=0, y=0, z=0):
    m = np.eye(4); m[:3, 3] = (x, y, z); return m


def R(axis, deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); m = np.eye(4)
    i, j = {"x": (1, 2), "y": (2, 0), "z": (0, 1)}[axis]
    m[i, i] = c; m[j, j] = c; m[i, j] = -s; m[j, i] = s
    return m


def S(x, y=None, z=None):
    return np.diag([x, x if y is None else y, x if z is None else z, 1.0])


def poly_inset(poly, d):
    """Inset a CCW polygon by d (mitred)."""
    n = len(poly); out = []
    for i in range(n):
        p0, p1, p2 = (np.array(poly[k % n], float) for k in (i - 1, i, i + 1))
        e1 = p1 - p0; e2 = p2 - p1; e1 /= np.linalg.norm(e1) + 1e-12; e2 /= np.linalg.norm(e2) + 1e-12
        n1 = np.array([-e1[1], e1[0]]); n2 = np.array([-e2[1], e2[0]]); m = n1 + n2
        k = max(0.25, 1 + float(n1 @ n2)); out.append(p1 + m * d / k)
    return out


def rect(x0, y0, x1, y1, c=0, corners="1111"):
    """CCW rectangle with chamfered corners (order: bl, br, tr, tl)."""
    if c <= 0: return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    b = [ch == "1" for ch in corners]; p = []
    p += [(x0, y0 + c), (x0 + c, y0)] if b[0] else [(x0, y0)]
    p += [(x1 - c, y0), (x1, y0 + c)] if b[1] else [(x1, y0)]
    p += [(x1, y1 - c), (x1 - c, y1)] if b[2] else [(x1, y1)]
    p += [(x0 + c, y1), (x0, y1 - c)] if b[3] else [(x0, y1)]
    return p


def ngon(n, r, rot=0, cx=0, cy=0):
    return [(cx + r * math.cos(rot + 2 * math.pi * i / n), cy + r * math.sin(rot + 2 * math.pi * i / n)) for i in range(n)]


class Kit:
    def __init__(self, seed=1):
        self.v = []; self.f = []; self.r = random.Random(seed); self.M = [np.eye(4)]

    # -- transform stack ------------------------------------------------------------------------
    def push(self, *ms):
        m = self.M[-1]
        for k in ms: m = m @ k
        self.M.append(m); return self
    def pop(self): self.M.pop()
    def __enter__(self): return self
    def __exit__(self, *a): self.pop()

    # -- raw --------------------------------------------------------------------------------------
    def face(self, pts, nrm, slot, wear=None, var=None):
        """pts CCW seen from outside; nrm one normal or one per corner."""
        M = self.M[-1]; N = np.linalg.inv(M[:3, :3]).T
        P = [M[:3, :3] @ np.asarray(p, float) + M[:3, 3] for p in pts]
        ns = [nrm] * len(pts) if np.ndim(nrm) == 1 else nrm
        Q = []
        for a in ns:
            q = N @ np.asarray(a, float); Q.append(q / (np.linalg.norm(q) + 1e-12))
        w = [0.0] * len(pts) if wear is None else ([wear] * len(pts) if np.isscalar(wear) else list(wear))
        if np.linalg.det(M[:3, :3]) < 0: P.reverse(); Q.reverse(); w.reverse()
        i0 = len(self.v); self.v += P
        self.f.append((list(range(i0, i0 + len(P))), Q, slot, w, self.r.random() if var is None else var))

    # -- parts ------------------------------------------------------------------------------------
    def box(self, c, s, slot, b=0.015, skip="", var=None, w=1.0):
        """Chamfered box. skip: faces to leave out, e.g. "-z-y"."""
        var = self.r.random() if var is None else var
        h = np.array(s, float) / 2; c = np.array(c, float); b = min(b, h.min() * 0.9)
        ax = np.eye(3)
        def vert(sg, a):  # corner sign triple, face axis a
            p = sg * (h - b); p[a] = sg[a] * h[a]; return c + p
        sk = {skip[i:i + 2] for i in range(0, len(skip), 2)}
        for a in range(3):
            u, v = (a + 1) % 3, (a + 2) % 3
            for s0 in (1, -1):
                if ("+" if s0 > 0 else "-") + "xyz"[a] in sk: continue
                q = []
                for su, sv in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    sg = np.zeros(3); sg[a] = s0; sg[u] = su; sg[v] = sv; q.append(vert(sg, a))
                if s0 < 0: q.reverse()
                self.face(q, ax[a] * s0, slot, 0, var)
        if b <= 0: return
        for a in range(3):  # chamfer strips along axis a
            u, v = (a + 1) % 3, (a + 2) % 3
            for su in (1, -1):
                for sv in (1, -1):
                    if ("+" if su > 0 else "-") + "xyz"[u] in sk or ("+" if sv > 0 else "-") + "xyz"[v] in sk: continue
                    def g(sa, k):
                        sg = np.zeros(3); sg[a] = sa; sg[u] = su; sg[v] = sv; return vert(sg, k)
                    q = [g(-1, u), g(1, u), g(1, v), g(-1, v)]; n = [ax[u] * su, ax[u] * su, ax[v] * sv, ax[v] * sv]
                    if su * sv > 0: q.reverse(); n.reverse()
                    self.face(q, n, slot, w, var)
        for sx in (1, -1):
            for sy in (1, -1):
                for sz in (1, -1):
                    if any(t in sk for t in (("+" if sx > 0 else "-") + "x", ("+" if sy > 0 else "-") + "y", ("+" if sz > 0 else "-") + "z")): continue
                    sg = np.array([sx, sy, sz], float); q = [vert(sg.copy(), k) for k in range(3)]; n = [ax[k] * sg[k] for k in range(3)]
                    if sx * sy * sz < 0: q.reverse(); n.reverse()
                    self.face(q, n, slot, w, var)

    def plate(self, poly, z0, z1, slot, b=0.015, var=None, back=False, side=None, w=1.0):
        """Extrude a CCW XY polygon from z0 to z1 with a chamfered front (+Z)."""
        var = self.r.random() if var is None else var; side = slot if side is None else side
        inner = poly_inset(poly, b) if b > 0 else [np.array(p, float) for p in poly]; n = len(poly); Z = np.array([0, 0, 1.0])
        self.face([(p[0], p[1], z1) for p in inner], Z, slot, 0, var)
        if back: self.face([(p[0], p[1], z0) for p in reversed(poly)], -Z, slot, 0, var)
        for i in range(n):
            a, c = np.array(poly[i], float), np.array(poly[(i + 1) % n], float); ia, ic = inner[i], inner[(i + 1) % n]
            e = c - a; l = np.linalg.norm(e)
            if l < 1e-6: continue
            en = np.array([e[1] / l, -e[0] / l, 0])
            self.face([(a[0], a[1], z0), (c[0], c[1], z0), (c[0], c[1], z1 - b), (a[0], a[1], z1 - b)], en, side, 0, var)
            if b > 0:
                self.face([(a[0], a[1], z1 - b), (c[0], c[1], z1 - b), (ic[0], ic[1], z1), (ia[0], ia[1], z1)], [en, en, Z, Z], slot, w, var)

    def ring(self, outer, inner, z0, z1, slot, b=0.015, var=None, inside=None):
        """Frame between two CCW polygons with the same point count."""
        var = self.r.random() if var is None else var; n = len(outer); Z = np.array([0, 0, 1.0]); inside = slot if inside is None else inside
        o2 = poly_inset(outer, b); i2 = poly_inset(inner, -b)
        for i in range(n):
            j = (i + 1) % n; o, p, q, k = np.array(outer[i], float), np.array(outer[j], float), np.array(inner[i], float), np.array(inner[j], float)
            self.face([(*o2[i], z1), (*o2[j], z1), (*i2[j], z1), (*i2[i], z1)], Z, slot, 0, var)
            for a, c, ia, ic, sg, sl in ((o, p, o2[i], o2[j], 1, slot), (k, q, i2[j], i2[i], 1, inside)):
                e = c - a; l = np.linalg.norm(e)
                if l < 1e-6: continue
                en = np.array([e[1] / l, -e[0] / l, 0])
                self.face([(*a, z0), (*c, z0), (*c, z1 - b), (*a, z1 - b)], en, sl, 0, var)
                self.face([(*a, z1 - b), (*c, z1 - b), (*ic, z1), (*ia, z1)], [en, en, Z, Z], slot, 1, var)

    def lathe(self, prof, slots, seg=20, var=None, smooth=True, a0=0, a1=360, wear=None):
        """Revolve (radius, y) points about Y. slots: one per profile segment (or a single slot)."""
        var = self.r.random() if var is None else var; m = len(prof) - 1; slots = [slots] * m if np.isscalar(slots) else slots
        full = abs(a1 - a0) >= 360; A = [math.radians(a0 + (a1 - a0) * i / seg) for i in range(seg + 1)]
        for k in range(m):
            (r0, y0), (r1, y1) = prof[k], prof[k + 1]; dr, dy = r1 - r0, y1 - y0; l = math.hypot(dr, dy)
            if l < 1e-7: continue
            nr, ny = dy / l, -dr / l; wr = 0 if wear is None else wear[k]
            for i in range(seg):
                c0, s0, c1, s1 = math.cos(A[i]), math.sin(A[i]), math.cos(A[i + 1]), math.sin(A[i + 1])
                n0, n1 = np.array([c0 * nr, ny, s0 * nr]), np.array([c1 * nr, ny, s1 * nr])
                if not smooth: n0 = n1 = n0 + n1
                q = [(r0 * c0, y0, r0 * s0), (r1 * c0, y1, r1 * s0), (r1 * c1, y1, r1 * s1), (r0 * c1, y0, r0 * s1)]; n = [n0, n0, n1, n1]
                if r0 < 1e-6: q = [q[0], q[1], q[2]]; n = [np.array([0, ny, 0]), n0, n1]
                elif r1 < 1e-6: q = [q[0], q[1], q[3]]; n = [n0, np.array([0, ny, 0]), n1]
                self.face(q, n, slots[k], wr, var)

    def cyl(self, p0, p1, r, slot, seg=12, b=0.01, r1=None, cap=None, var=None):
        p0, p1 = np.array(p0, float), np.array(p1, float); d = p1 - p0; L = np.linalg.norm(d); d /= L; r1 = r if r1 is None else r1
        h = np.array([1.0, 0, 0]) if abs(d[0]) < 0.9 else np.array([0, 0, 1.0]); x = np.cross(h, d); x /= np.linalg.norm(x); z = np.cross(x, d)
        m = np.eye(4); m[:3, 0] = x; m[:3, 1] = d; m[:3, 2] = z; m[:3, 3] = p0; cap = slot if cap is None else cap; b = min(b, L * .4, r * .5, r1 * .5)
        with self.push(m): self.lathe([(0, 0), (r - b, 0), (r, b), (r1, L - b), (r1 - b, L), (0, L)], [cap, slot, slot, slot, cap], seg, var, wear=[0, 1, 0, 1, 0])

    def tube(self, pts, r, slot, seg=8, var=None, closed=False, caps=False):
        """Smooth pipe through points. r may be a list for tapering."""
        var = self.r.random() if var is None else var; P = [np.array(p, float) for p in pts]; n = len(P); rs = [r] * n if np.isscalar(r) else r
        rings = []; prev = None
        for i in range(n):
            t = (P[(i + 1) % n] - P[i - 1]) if closed or 0 < i < n - 1 else (P[1] - P[0] if i == 0 else P[-1] - P[-2]); t /= np.linalg.norm(t) + 1e-12
            if prev is None: h = np.array([0, 1.0, 0]) if abs(t[1]) < 0.9 else np.array([1.0, 0, 0]); x = np.cross(h, t)
            else: x = prev - t * (prev @ t)
            x /= np.linalg.norm(x) + 1e-12; prev = x; y = np.cross(t, x)
            rings.append([(P[i] + (x * math.cos(a) + y * math.sin(a)) * rs[i], x * math.cos(a) + y * math.sin(a)) for a in (2 * math.pi * k / seg for k in range(seg))])
        for i in range(n if closed else n - 1):
            A, B = rings[i], rings[(i + 1) % n]
            for k in range(seg):
                j = (k + 1) % seg; self.face([A[k][0], A[j][0], B[j][0], B[k][0]], [A[k][1], A[j][1], B[j][1], B[k][1]], slot, 0, var)
        if caps:
            for ringv, p, q, rev in ((rings[0], P[0], P[1], True), (rings[-1], P[-1], P[-2], False)):
                nn = p - q; pp = [a[0] for a in ringv]; self.face(pp[::-1] if rev else pp, nn, slot, 0, var)

    def ball(self, c, r, slot, seg=16, rings=10, var=None, y0=-90, y1=90):
        r = (r, r, r) if np.isscalar(r) else r
        prof = [(math.cos(math.radians(y0 + (y1 - y0) * i / rings)), math.sin(math.radians(y0 + (y1 - y0) * i / rings))) for i in range(rings + 1)]
        prof = [(max(0, a) if abs(a) > 1e-6 else 0, b) for a, b in prof]
        with self.push(T(*c), S(*r)):
            var = self.r.random() if var is None else var
            for k in range(rings):  # sphere normals = position
                for i in range(seg):
                    a, e = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
                    q = [(prof[k][0] * math.cos(a), prof[k][1], prof[k][0] * math.sin(a)), (prof[k + 1][0] * math.cos(a), prof[k + 1][1], prof[k + 1][0] * math.sin(a)),
                         (prof[k + 1][0] * math.cos(e), prof[k + 1][1], prof[k + 1][0] * math.sin(e)), (prof[k][0] * math.cos(e), prof[k][1], prof[k][0] * math.sin(e))]
                    if prof[k][0] == 0: q = q[:3]
                    elif prof[k + 1][0] == 0: q = [q[0], q[1], q[3]]
                    self.face(q, [np.array(p) for p in q], slot, 0, var)

    # -- greebles ---------------------------------------------------------------------------------
    def bolt(self, x, y, z, r=0.022, slot=ST):
        with self.push(T(x, y, z), R("x", 90)): self.lathe([(r, 0), (r, r * .5), (r * .6, r * .75), (0, r * .75)], slot, 6, smooth=False, wear=[0, 1, 0])
    def bolts(self, x0, y0, x1, y1, z, r=0.022, slot=ST):
        for x in (x0, x1):
            for y in (y0, y1): self.bolt(x, y, z, r, slot)
    def vent(self, x0, y0, x1, y1, z, n=6, slot=GM, frame=PB, d=0.05):
        self.ring(rect(x0, y0, x1, y1), rect(x0 + .03, y0 + .03, x1 - .03, y1 - .03), z - d, z, frame, .008)
        self.face([(x0, y0, z - d), (x1, y0, z - d), (x1, y1, z - d), (x0, y1, z - d)], (0, 0, 1), RB, 0)
        h = (y1 - y0 - .06) / n
        for i in range(n):
            with self.push(T((x0 + x1) / 2, y0 + .03 + h * (i + .5), z - d * .5), R("x", -35)): self.box((0, 0, 0), (x1 - x0 - .07, h * .75, .008), slot, .002)
    def louvre(self, x0, y0, x1, y1, z, n=6, slot=GM, frame=PB):
        """Raised vent for walls; z is a few mm above the panel. Everything stays in front of the panel, because slats
        level with it (as in vent, which sinks into it) flicker when seen from across a room."""
        h = (y1 - y0 - .06) / n; t = h * .375 * math.sin(math.radians(35)) + .0033; b = z + .004  # t: half a louvre's depth
        self.ring(rect(x0, y0, x1, y1), rect(x0 + .03, y0 + .03, x1 - .03, y1 - .03), z - .01, b + 2 * t + .005, frame, .008)
        self.face([(x0, y0, b), (x1, y0, b), (x1, y1, b), (x0, y1, b)], (0, 0, 1), RB, 0)
        for i in range(n):
            with self.push(T((x0 + x1) / 2, y0 + .03 + h * (i + .5), b + t + .001), R("x", -35)): self.box((0, 0, 0), (x1 - x0 - .07, h * .75, .008), slot, .002)
    def greeble(self, x0, y0, x1, y1, z, n, seed=0, slots=(GM, PB, ST, GM), hi=.05):
        r = random.Random(seed)
        for _ in range(n):
            w, h = r.uniform(.05, .22), r.uniform(.05, .2); x = r.uniform(x0 + w / 2, max(x0 + w / 2, x1 - w / 2)); y = r.uniform(y0 + h / 2, max(y0 + h / 2, y1 - h / 2)); t = r.uniform(.012, hi)
            self.plate(rect(x - w / 2, y - h / 2, x + w / 2, y + h / 2), z, z + t, r.choice(slots), .006)

    # -- output -----------------------------------------------------------------------------------
    def build(self, name, ao=0.4, rays=14, collection=None):
        V = np.array(self.v); keys = {}; verts = []; remap = []
        for p in V:
            k = (round(p[0] * 5e3), round(p[1] * 5e3), round(p[2] * 5e3))
            if k not in keys: keys[k] = len(verts); verts.append(p)
            remap.append(keys[k])
        faces = []
        for idx, ns, slot, w, var in self.f:
            q = [remap[i] for i in idx]; keep = [i for i in range(len(q)) if q[i] != q[i - 1]]
            if len({q[i] for i in keep}) >= 3 and len({q[i] for i in keep}) == len(keep): faces.append(([q[i] for i in keep], [ns[i] for i in keep], slot, [w[i] for i in keep], var))
        # Unity (X,Y,Z) -> Blender (-X,-Z,Y); that mirrors, so faces are reversed.
        conv = lambda p: (-p[0], -p[2], p[1])
        bv = [conv(p) for p in verts]; bf = [f[0][::-1] for f in faces]
        me = bpy.data.meshes.new(name); me.from_pydata(bv, [], bf); me.update()
        tree = BVHTree.FromPolygons(bv, bf); rnd = random.Random(7); dirs = []
        for i in range(rays):  # cosine-ish hemisphere, local z up
            z = math.sqrt((i + .5) / rays); a = i * 2.39996; s = math.sqrt(1 - z * z); dirs.append((s * math.cos(a), s * math.sin(a), z))
        cache = {}; cols = []; nrm = []; uv = []
        for (idx, ns, slot, w, var) in faces:
            for i in reversed(range(len(idx))):
                n = Vector(conv(ns[i])).normalized(); nrm.append(n); uv.append((slot, 0.0))
                k = (idx[i], round(n.x, 1), round(n.y, 1), round(n.z, 1))
                if k not in cache:
                    if ao > 0:
                        t = n.orthogonal().normalized(); b = n.cross(t); o = Vector(bv[idx[i]]) + n * .004; h = 0
                        for d in dirs:
                            hit = tree.ray_cast(o, t * d[0] + b * d[1] + n * d[2], ao)
                            if hit[0] is not None: h += 1 - hit[3] / ao
                        cache[k] = max(.12, 1 - 1.15 * h / rays)
                    else: cache[k] = 1.0
                cols.append((cache[k], w[i], var, 1.0))
        me.normals_split_custom_set(nrm)
        ul = me.uv_layers.new(name="UVMap"); ul.data.foreach_set("uv", np.array(uv, np.float32).ravel())
        ca = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER"); ca.data.foreach_set("color", np.array(cols, np.float32).ravel())
        ob = bpy.data.objects.new(name, me); (collection or bpy.context.scene.collection).objects.link(ob); return ob


def material(name="Station"):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)


def export(obs, path, anim=False):
    os.makedirs(os.path.dirname(path), exist_ok=True); bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    kw = dict(bake_space_transform=True) if not anim else dict(bake_space_transform=False, add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, armature_nodetype="NULL")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        object_types={"MESH", "ARMATURE"} if anim else {"MESH"}, mesh_smooth_type="OFF", colors_type="LINEAR", use_tspace=False, **({"bake_anim": False} if not anim else {}), **kw)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
