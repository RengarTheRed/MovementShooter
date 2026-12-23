"""Cleans and shrinks the baked lightmaps after StationLighting.Run (about 40 MB -> 2 MB each).
   blender -b -P compress_lightmaps.py -- <scene lighting folder>
Isolated dark texels (surfaces that poke into each other) are replaced by their neighbours' light, then
the image is stored as half-float RGB with DWAA compression."""
import sys, glob, os
import numpy as np, OpenImageIO as oiio

def clean(a):
    L = a.mean(2); off = [(y, x) for y in (-2, 0, 2) for x in (-2, 0, 2) if (y, x) != (0, 0)]
    N = np.stack([np.roll(L, o, (0, 1)) for o in off]); med = np.median(N, 0); bad = (L < med * .4) & (med > .004)
    acc = np.zeros_like(a); w = np.zeros_like(L)
    for o in off: n = np.roll(a, o, (0, 1)); k = (n.mean(2) > med * .7).astype(np.float32); acc += n * k[..., None]; w += k
    fix = bad & (w > 2); a[fix] = acc[fix] / w[fix][:, None]; return int(fix.sum())

for path in sorted(glob.glob(os.path.join(sys.argv[sys.argv.index("--") + 1], "Lightmap-*_light.exr"))):
    before = os.path.getsize(path); inp = oiio.ImageInput.open(path); spec = inp.spec(); a = np.array(inp.read_image("float"), np.float32).reshape(spec.height, spec.width, spec.nchannels)[..., :3]; inp.close()
    n = clean(a) + clean(a); a = np.ascontiguousarray(np.clip(a, 0, 1000)); out = oiio.ImageSpec(spec.width, spec.height, 3, "half"); out.attribute("compression", "dwaa:30"); o = oiio.ImageOutput.create(path); o.open(path, out); o.write_image(a); o.close()
    print(f"LIGHTMAP {os.path.basename(path)} {spec.width}px {before/1e6:.1f} -> {os.path.getsize(path)/1e6:.1f} MB, {n} texels cleaned")
