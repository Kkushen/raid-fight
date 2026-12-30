"""Blender -b --factory-startup -P unreal/Tools/hub/crest.py
The watch falcon. Export the relief in centimetres, using the hall's existing metals.
"""
from pathlib import Path
import bpy
import bmesh
from math import sin, cos, pi

bpy.ops.wm.read_factory_settings(use_empty=True)
out = Path(__file__).resolve().parents[2] / "Interface" / "Hall"
out.mkdir(exist_ok=True)
metals = dict(black="161b22", graph="424957", gold="d29a48", steel="a7bacc", seam="ffcc65")
for name, tint in metals.items():
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = [int(tint[j:j+2],16)/255 for j in (0,2,4)] + [1]
    mat.metallic = .78

def plate(name, outline, depth, metal, bevel=1.1, rise=0):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(bpy.data.materials[metal])
    bm = bmesh.new()
    rows = [[bm.verts.new((x, -h, z)) for x,z in outline] for h in (depth-4,depth)]
    lo, hi = rows
    bm.faces.new(lo[::-1])
    if rise:
        peak = bm.verts.new((rise[0], -depth-rise[2], rise[1]))
        for i,v in enumerate(hi):
            bm.faces.new([hi[i-1],v,peak])
    else:
        bm.faces.new(hi)
    for i,v in enumerate(hi):
        bm.faces.new([lo[i-1],lo[i],v,hi[i-1]])
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    if bevel:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=1, affect='EDGES', clamp_overlap=True)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()

# Broken solar ring behind the crown.
for s in (-1,1):
    def pair(name,p,d,m,b=1.1,r=None):
        plate(name,[(s*x,z) for x,z in p],d,m,b,(s*r[0],*r[1:]) if r else None)
    for radius,width,depth,metal in [(84,8,4,"black"),(82,3,6,"gold"),(74,1,6,"gold")]:
        arc = [i*pi/60 for i in range(3,58)]
        pair("Orbit",[(r*sin(a),r*cos(a)) for r,aa in [(radius,arc),(radius-width,arc[::-1])] for a in aa],depth,metal,0)
    for i in range(4):
        x,z = [(151,84),(143,44),(125,5),(100,-30)][i]
        a,h = 36-i*4,7-i*18
        p = [(a,h),(x*.71,z-13),(x,z),(x-22,z-34),(a+24,h-21),(a-5,h-25)]
        pair("Pinion",p,8+i*2,"black",1.3,(a+32,h+2,6))
        pair("Flight edge",[(a,h+1),(x*.71,z-12),(x,z),(x-24,z-18),(a+7,h-8)],15+i*2,"gold" if i==0 else "steel",.65)
        pair("Quill",[(a+2,h-12),(x-22,z-19),(x-36,z-29),(a+7,h-15)],16+i*2,"gold",.35)
    pair("Cheek",[(0,42),(57,33),(47,-31),(0,-99)],20,"gold",1.2)
    pair("Hood",[(0,39),(52,30),(43,-29),(0,-91)],22,"black",1.1)
    pair("Crown",[(0,100),(35,53),(51,63),(35,22),(0,1)],25,"graph",1,(17,43,9))
    pair("Temple",[(0,100),(37,51),(32,41),(0,83)],29,"gold",.6)
    pair("Eye",[(8,-6),(39,10),(30,-5),(16,-10)],25,"seam",.6)
    pair("Brow",[(0,14),(70,49),(47,14),(0,-6)],34,"gold",1,(34,18,8))
    pair("Gorget",[(16,-19),(44,0),(35,-30),(5,-73)],28,"steel",.8,(26,-27,6))
    pair("Beak",[(0,5),(15,-13),(0,-63)],37,"gold",.6,(4,-13,15))
plate("North",[(0,81),(11,45),(0,22),(-11,45)],36,"gold",.8,(0,47,7))
plate("Light",[(0,65),(5,46),(0,33),(-5,46)],43,"seam",.4)
with (out/"falcon.mesh").open("w",newline="\n") as f:
    for obj in bpy.context.scene.objects:
        mesh = obj.data
        f.write(f"{list(metals).index(mesh.materials[0].name)} {len(mesh.vertices)} {len(mesh.polygons)}\n")
        for v in mesh.vertices:
            f.write("%.3f %.3f %.3f\n" % (v.co.x,-v.co.y,v.co.z))
        for tri in mesh.polygons:
            f.write("%d %d %d\n" % tuple(tri.vertices))
work = out.parents[2]/"captures"
work.mkdir(exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(work/"Falcon.blend"))
