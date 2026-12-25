# Furniture from polyhaven.com is made for close-ups. This writes a lighter thin.fbx beside every model that is too heavy for a room seen from above,
# and import_furniture.py takes it. From the main folder, after get_furniture.py:
#   blender -b --factory-startup -P unreal/Tools/thin_furniture.py -- fetch/polyhaven
import glob, os, sys
import bpy
MOST = 14000   # triangles of one model
PLANT = 30000  # leaves are many small sheets and fall apart sooner

for file in sorted(glob.glob(os.path.abspath(sys.argv[-1]) + '/*/*.fbx')):
    folder, name = os.path.split(file); most = PLANT if 'plant' in name else MOST
    if name == 'thin.fbx': continue
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=file)
    all_ = [o for o in bpy.data.objects if o.type == 'MESH']
    count = lambda: sum(len(p.vertices) - 2 for o in all_ for p in o.data.polygons)
    was = count()
    if was < most * 1.2: continue
    for o in all_:
        m = o.modifiers.new('thin', 'DECIMATE'); m.ratio = most / was; m.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='thin')
    bpy.ops.export_scene.fbx(filepath=folder + '/thin.fbx', object_types={'MESH', 'EMPTY'}, mesh_smooth_type='FACE', use_tspace=False)
    print('THIN', name, was, count())
