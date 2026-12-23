"""Sculpting, rigging and animation helpers for the aliens.

Bodies are signed-distance sculpts (smooth-blended capsules and ellipsoids) meshed with surface nets, reduced,
and joined with hard parts made by kitlib. Author space is Unity's: X right, Y up, Z forward, metres.
  UV0 = (slot, bind x)  UV1 = (bind y, bind z)  UV2/UV3 = bind normal   colour r=AO g=convexity b=back/belly a=1
"""
import bpy, math, random
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from kitlib import Kit, T, R, S, rect, ngon, export, reset, material, MODELS

SKIN, SHELL, GLOW, METAL, ARMOR, CLAW, MOUTH, CABLE = range(8)
C = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float)  # Unity -> Blender


class Sculpt:
    """A block of distance values that primitives are blended into."""
    def __init__(self, lo, hi, h):
        self.lo = np.array(lo, float); self.h = h; self.n = np.ceil((np.array(hi) - self.lo) / h).astype(int) + 1
        self.f = np.full(self.n, 1.0, np.float32)

    def _block(self, lo, hi):
        a = np.clip(np.floor((np.array(lo) - self.lo) / self.h).astype(int), 0, self.n - 1); b = np.clip(np.ceil((np.array(hi) - self.lo) / self.h).astype(int) + 1, 1, self.n)
        ax = [self.lo[i] + self.h * np.arange(a[i], b[i], dtype=np.float32) for i in range(3)]
        return tuple(slice(a[i], b[i]) for i in range(3)), np.meshgrid(*ax, indexing="ij", copy=False)

    def _mix(self, sl, d, k, cut):
        f = self.f[sl]
        if cut: self.f[sl] = self._smax(f, -d, k)
        else: h = np.clip(k - np.abs(f - d), 0, None) / k; self.f[sl] = np.minimum(f, d) - h * h * k * .25
    @staticmethod
    def _smax(a, b, k): h = np.clip(k - np.abs(a - b), 0, None) / k; return np.maximum(a, b) + h * h * k * .25

    def cap(self, a, b, ra, rb=None, k=.05, cut=False):
        rb = ra if rb is None else rb; a, b = np.array(a, float), np.array(b, float); m = max(ra, rb) + k * 1.6
        sl, (X, Y, Z) = self._block(np.minimum(a, b) - m, np.maximum(a, b) + m); d = b - a; L = max(1e-9, d @ d)
        t = np.clip(((X - a[0]) * d[0] + (Y - a[1]) * d[1] + (Z - a[2]) * d[2]) / L, 0, 1)
        self._mix(sl, np.sqrt((X - a[0] - d[0] * t) ** 2 + (Y - a[1] - d[1] * t) ** 2 + (Z - a[2] - d[2] * t) ** 2) - (ra + (rb - ra) * t), k, cut); return self

    def chain(self, pts, rs, k=.05):
        for i in range(len(pts) - 1): self.cap(pts[i], pts[i + 1], rs[i], rs[i + 1], k)
        return self

    def ell(self, c, r, k=.05, rot=None, cut=False):
        c, r = np.array(c, float), np.array(r, float); m = r.max() + k * 1.6; sl, (X, Y, Z) = self._block(c - m, c + m)
        P = [X - c[0], Y - c[1], Z - c[2]]
        if rot is not None: M = rot[:3, :3].T; P = [M[i, 0] * P[0] + M[i, 1] * P[1] + M[i, 2] * P[2] for i in range(3)]
        k0 = np.sqrt((P[0] / r[0]) ** 2 + (P[1] / r[1]) ** 2 + (P[2] / r[2]) ** 2); k1 = np.sqrt((P[0] / r[0] ** 2) ** 2 + (P[1] / r[1] ** 2) ** 2 + (P[2] / r[2] ** 2) ** 2) + 1e-9
        self._mix(sl, k0 * (k0 - 1) / k1, k, cut); return self

    def displace(self, fn):
        """fn(X, Y, Z) -> outward offset in metres, only evaluated near the surface."""
        idx = np.nonzero(np.abs(self.f) < self.h * 6); P = [self.lo[i] + self.h * idx[i] for i in range(3)]; self.f[idx] -= fn(*P).astype(np.float32); return self

    def sample(self, P, field=None):
        f = self.f if field is None else field; q = np.clip((P - self.lo) / self.h, 0, self.n - 1.001); i = q.astype(int); t = q - i; r = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): r = r + f[i[:, 0] + a, i[:, 1] + b, i[:, 2] + c] * (t[:, 0] if a else 1 - t[:, 0]) * (t[:, 1] if b else 1 - t[:, 1]) * (t[:, 2] if c else 1 - t[:, 2])
        return r

    def grad(self, P, e=1.0):
        e *= self.h; g = np.stack([self.sample(P + d) - self.sample(P - d) for d in np.eye(3) * e], 1); return g / (np.linalg.norm(g, axis=1, keepdims=True) + 1e-9)

    def mesh(self):
        """Naive surface nets."""
        f = self.f; s = f < 0; nx, ny, nz = f.shape; corners = np.zeros((nx - 1, ny - 1, nz - 1), np.int8)
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): corners += s[a:nx - 1 + a, b:ny - 1 + b, c:nz - 1 + c]
        cells = np.stack(np.nonzero((corners > 0) & (corners < 8)), 1); ids = np.full(corners.shape, -1, np.int64); ids[tuple(cells.T)] = np.arange(len(cells))
        acc = np.zeros((len(cells), 3)); cnt = np.zeros(len(cells))
        for ax in range(3):
            for a in (0, 1):
                for b in (0, 1):
                    o = [0, 0, 0]; o[(ax + 1) % 3] = a; o[(ax + 2) % 3] = b; p = cells + o; q = p.copy(); q[:, ax] += 1
                    fa, fb = f[tuple(p.T)], f[tuple(q.T)]; m = (fa < 0) != (fb < 0); t = np.where(m, fa / (fa - fb + 1e-20), 0); pt = np.array(o, float)[None] + 0; pt = np.repeat(pt, len(cells), 0); pt[:, ax] += t; acc[m] += pt[m]; cnt[m] += 1
        V = self.lo + self.h * (cells + acc / cnt[:, None]); F = []
        for ax in range(3):
            u, w = (ax + 1) % 3, (ax + 2) % 3; sl0 = [slice(None)] * 3; sl1 = [slice(None)] * 3; sl0[ax] = slice(0, -1); sl1[ax] = slice(1, None)
            e = np.stack(np.nonzero(s[tuple(sl0)] != s[tuple(sl1)]), 1); e = e[(e[:, u] > 0) & (e[:, w] > 0) & (e[:, u] < f.shape[u] - 1) & (e[:, w] < f.shape[w] - 1)]
            q = []
            for a, b in ((1, 1), (0, 1), (0, 0), (1, 0)): c = e.copy(); c[:, u] -= a; c[:, w] -= b; q.append(ids[tuple(c.T)])
            q = np.stack(q, 1); inside = s[tuple(e.T)]; q[~inside] = q[~inside][:, ::-1]; F.append(q)
        return V, np.concatenate(F)


def fbm(X, Y, Z, scale, seed=0, octaves=3):
    """Cheap band-limited noise from rotated sines (about -1..1)."""
    r = random.Random(seed); out = 0; amp = 1; tot = 0
    for o in range(octaves):
        v = 0
        for _ in range(5): a = np.array([r.gauss(0, 1) for _ in range(3)]); a /= np.linalg.norm(a); v = v + np.sin((X * a[0] + Y * a[1] + Z * a[2]) * scale * 6.283 * r.uniform(.7, 1.3) + r.uniform(0, 6.283))
        out = out + v / 2.6 * amp; tot += amp; amp *= .5; scale *= 2.1
    return out / tot


class Creature:
    def __init__(self, name):
        self.name = name; self.bones = {}; self.order = []; self.V = []; self.F = []; self.N = []; self.slot = []; self.g = []; self.b = []; self.W = []; self.kits = []

    def bone(self, name, head, tail, parent=None, r=.1):
        self.bones[name] = (np.array(head, float), np.array(tail, float), parent, r); self.order.append(name)
    def limb(self, s, names, pts, parent, r):
        for i, n in enumerate(names): self.bone(n + s, pts[i], pts[i + 1], parent if i == 0 else names[i - 1] + s, r[i])

    def weights(self, P, only=None):
        names = [n for n in self.order if only is None or n in only]; D = []
        for n in names:
            a, b, _, r = self.bones[n]; d = b - a; t = np.clip(((P - a) @ d) / (d @ d), 0, 1)[:, None]; D.append(np.linalg.norm(P - a - d * t, axis=1) / r)
        W = 1 / (np.array(D).T ** 5 + 1e-4); top = np.sort(W, 1)[:, -4][:, None] if W.shape[1] >= 4 else 0; W = np.where(W >= top, W, 0); W = W / W.sum(1, keepdims=True); W[W < .03] = 0; W = W / W.sum(1, keepdims=True)
        full = np.zeros((len(P), len(self.order))); full[:, [self.order.index(n) for n in names]] = W; return full

    def add_sculpt(self, sc, tris, slot, only=None, slotfn=None, relax=2):
        V, F = sc.mesh(); me = bpy.data.meshes.new("t"); me.from_pydata(V.tolist(), [], F.tolist()); ob = bpy.data.objects.new("t", me); bpy.context.scene.collection.objects.link(ob)
        bpy.context.view_layer.objects.active = ob
        if relax: m = ob.modifiers.new("s", "SMOOTH"); m.factor = .5; m.iterations = relax
        m = ob.modifiers.new("d", "DECIMATE"); m.ratio = min(1, tris / (len(F) * 2)); ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        P = np.empty(len(ev.vertices) * 3); ev.vertices.foreach_get("co", P); P = P.reshape(-1, 3); tri = [tuple(p.vertices) for p in ev.polygons]
        G = sc.grad(P, 1.2); e = sc.h * 2.5; lap = sum(sc.sample(P + d) + sc.sample(P - d) for d in np.eye(3) * e) - 6 * sc.sample(P); conv = np.clip(.5 + lap / e * .55, 0, 1)
        off = sum(len(v) for v in self.V); self.V.append(P); self.W.append(self.weights(P, only)); sl = np.full(len(P), slot) if slotfn is None else slotfn(P, G)
        for t in tri: self.F.append([i + off for i in t]); self.N.append([G[i] for i in t]); self.slot.append(sl[t[0]] if slotfn is None else int(np.median([sl[i] for i in t]))); self.g.append([conv[i] for i in t]); self.b.append([np.clip(.5 + G[i][1] * .35 - G[i][2] * .3, 0, 1) for i in t])
        bpy.data.objects.remove(ob)

    def kit(self, bone, seed=1): k = Kit(seed); self.kits.append((bone, k)); return k

    def _flush(self):
        for bone, k in self.kits:
            if not k.v: continue
            off = sum(len(v) for v in self.V); P = np.array(k.v); self.V.append(P); W = np.zeros((len(P), len(self.order))); W[:, self.order.index(bone)] = 1; self.W.append(W)
            for idx, ns, slot, w, var in k.f: self.F.append([i + off for i in idx]); self.N.append([np.array(n, float) for n in ns]); self.slot.append(slot); self.g.append(list(w)); self.b.append([var] * len(idx))
        self.kits = []

    def build(self, ao=.35, rays=20):
        self._flush(); V = np.concatenate(self.V); W = np.concatenate(self.W); BV = V @ C.T; faces = [f[::-1] for f in self.F]
        me = bpy.data.meshes.new(self.name); me.from_pydata(BV.tolist(), [], faces); me.update()
        tree = BVHTree.FromPolygons(BV.tolist(), faces); dirs = [(math.sqrt(1 - (i + .5) / rays) * math.cos(i * 2.4), math.sqrt(1 - (i + .5) / rays) * math.sin(i * 2.4), math.sqrt((i + .5) / rays)) for i in range(rays)]
        cache = {}; col = []; nr = []; u0 = []; u1 = []; u2 = []; u3 = []
        for f, ns, sl, g, b in zip(self.F, self.N, self.slot, self.g, self.b):
            for i in reversed(range(len(f))):
                n = Vector(C @ ns[i]).normalized(); key = (f[i], round(n.x, 1), round(n.y, 1), round(n.z, 1))
                if key not in cache:
                    t = n.orthogonal().normalized(); bt = n.cross(t); o = Vector(BV[f[i]]) + n * ao * .02; h = 0
                    for d in dirs:
                        hit = tree.ray_cast(o, t * d[0] + bt * d[1] + n * d[2], ao)
                        if hit[0] is not None: h += 1 - hit[3] / ao
                    cache[key] = max(.1, 1 - 1.25 * h / rays)
                p = V[f[i]]; nr.append(n); col.append((cache[key], g[i], b[i], 1)); u0.append((sl, p[0])); u1.append((p[1], p[2])); u2.append((ns[i][0], ns[i][1])); u3.append((ns[i][2], 0))
        me.normals_split_custom_set(nr)
        for nm, u in (("UVMap", u0), ("Bind", u1), ("BindN", u2), ("BindN2", u3)): me.uv_layers.new(name=nm).data.foreach_set("uv", np.array(u, np.float32).ravel())
        me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER").data.foreach_set("color", np.array(col, np.float32).ravel()); me.materials.append(material("Alien"))
        ob = bpy.data.objects.new(self.name, me); bpy.context.scene.collection.objects.link(ob)
        # armature
        ad = bpy.data.armatures.new("Rig"); rig = bpy.data.objects.new("Rig", ad); bpy.context.scene.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode="EDIT")
        for n in self.order:
            h, t, p, _ = self.bones[n]; eb = ad.edit_bones.new(n); eb.head = C @ h; eb.tail = C @ t
            if p: eb.parent = ad.edit_bones[p]
        bpy.ops.object.mode_set(mode="OBJECT"); groups = [ob.vertex_groups.new(name=n) for n in self.order]
        for j, g in enumerate(groups):
            for i in np.nonzero(W[:, j])[0]: g.add([int(i)], float(W[i, j]), "REPLACE")
        ob.parent = rig; m = ob.modifiers.new("Armature", "ARMATURE"); m.object = rig; self.rig, self.ob = rig, ob
        print("CREATURE", self.name, "verts", len(V), "tris", sum(len(f) - 2 for f in faces)); return ob

    def clip(self, name, length, fn, fps=30):
        """fn(t 0..1) -> {bone: (rx, ry, rz[, dx, dy, dz])}: degrees about, and metres along, the model axes."""
        rig = self.rig; bpy.context.scene.render.fps = fps; rig.animation_data_create(); act = bpy.data.actions.new(name); rig.animation_data.action = act; n = round(length * fps)
        for b in rig.pose.bones: b.rotation_mode = "QUATERNION"
        prev = {}
        for f in range(n + 1):
            pose = fn(f / n)
            for b in rig.pose.bones:
                r = pose.get(b.name, (0, 0, 0)); M = C @ (R("y", r[1]) @ R("x", r[0]) @ R("z", r[2]))[:3, :3] @ C.T; L = np.array(b.bone.matrix_local.to_3x3()); q = Matrix((L.T @ M @ L).tolist()).to_quaternion()
                if b.name in prev and prev[b.name].dot(q) < 0: q.negate()
                prev[b.name] = q; b.rotation_quaternion = q; b.keyframe_insert("rotation_quaternion", frame=f)
                if len(r) > 3: b.location = Vector((L.T @ (C @ np.array(r[3:6], float))).tolist()); b.keyframe_insert("location", frame=f)
        act.use_fake_user = True; return act

    def save(self, path): 
        for o in (self.rig, self.ob): o.hide_set(False)
        export([self.rig, self.ob], path, anim=True)


def spike(k, a, b, r, slot, bend=(0, 0, 0), seg=7):
    a, b, m = np.array(a, float), np.array(b, float), np.array(bend, float); pts = [a + (b - a) * t + m * math.sin(t * math.pi) for t in (0, .25, .5, .75, 1)]
    k.tube([tuple(p) for p in pts], [r, r * .86, r * .64, r * .36, r * .04], slot, seg)

def ease(x): x = min(1, max(0, x)); return x * x * (3 - 2 * x)
def seg(t, a, b): return ease((t - a) / (b - a))
