from pathlib import Path
import bpy
import bmesh

bpy.ops.wm.read_factory_settings(use_empty=True)
out = Path(__file__).resolve().parents[2] / "Interface" / "Hall"
out.mkdir(exist_ok=True)
metals = dict(black="161b22", graph="424957", gold="d29a48", steel="a7bacc", seam="ffcc65", walnut="76442e", warm="ffdf99")
for name, tint in metals.items():
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = [int(tint[j:j+2],16)/255 for j in (0,2,4)] + [1]
    mat.metallic = .78

def plate(name, outline, depth, metal, bevel=1.1, rise=0, thickness=4, transform=None):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(bpy.data.materials[metal])
    bm = bmesh.new()
    rows = [[bm.verts.new((x, -h, z)) for x,z in outline] for h in (depth-thickness,depth)]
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
    if transform is not None:
        bm.transform(transform)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    if bevel:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=1, affect='EDGES', clamp_overlap=True)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()

def export(name, objects=None):
    with (out/(name.lower()+".mesh")).open("w",newline="\n") as f:
        for obj in objects if objects is not None else bpy.context.scene.objects:
            mesh = obj.data
            f.write(f"{list(metals).index(mesh.materials[0].name)} {len(mesh.vertices)} {len(mesh.polygons)}\n")
            for v in mesh.vertices:
                f.write("%.3f %.3f %.3f\n" % (v.co.x,-v.co.y,v.co.z))
            for tri in mesh.polygons:
                f.write("%d %d %d\n" % tuple(tri.vertices))
    if objects is None:
        save_scene(name)

def save_scene(name):
    work = out.parents[2]/"captures"
    work.mkdir(exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(work/(name+".blend")))
