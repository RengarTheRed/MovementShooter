"""blender -b --factory-startup -P build_kit.py -- [part/total] [name-filter]"""
import sys, os, time; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, traceback, kitlib
from kitlib import *
import kit_structure, kit_props, kit_guns
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
part, total = (int(x) for x in args[0].split("/")) if args else (0, 1); flt = args[1] if len(args) > 1 else ""
names = [n for n in sorted(kit_structure.MODELS_REG) if flt in n][part::total]; reset(); mat = material(); tris = {}
for n in names:
    fn, ao, rays, folder = kit_structure.MODELS_REG[n]
    try:
        k = Kit(hash(n) % 1000 if False else sum(map(ord, n))); fn(k); ob = k.build(n, ao, rays); ob.data.materials.append(mat)
        export([ob], f"{MODELS}/{folder}/{n}.fbx"); tris[n] = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    except Exception: print("KITFAIL", n); traceback.print_exc()
print("KIT", tris)
