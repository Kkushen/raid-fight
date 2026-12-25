# Takes the models of missiles.py into Unreal, as /Game/Raid/Spells/SM_Spell_...
# Run it inside the Unreal editor, with the folder of the .fbx files behind it.
import glob, sys
import unreal

paint = unreal.load_asset('/Game/Raid/M_Missile')
for file in sorted(glob.glob(sys.argv[1] + '/SM_Spell_*.fbx')):
    how = unreal.FbxImportUI()
    how.import_mesh, how.import_materials, how.import_textures, how.import_as_skeletal = True, False, False, False
    how.mesh_type_to_import = unreal.FBXImportType.FBXIT_STATIC_MESH
    how.static_mesh_import_data.combine_meshes = True
    how.static_mesh_import_data.auto_generate_collision = False
    how.static_mesh_import_data.vertex_color_import_option = unreal.VertexColorImportOption.REPLACE
    how.static_mesh_import_data.normal_import_method = unreal.FBXNormalImportMethod.FBXNIM_IMPORT_NORMALS
    task = unreal.AssetImportTask()
    task.filename, task.destination_path, task.options = file, '/Game/Raid/Spells', how
    task.automated = task.replace_existing = task.save = True
    unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])
    for path in task.imported_object_paths:
        mesh = unreal.load_asset(path.split('.')[0])
        if not isinstance(mesh, unreal.StaticMesh): continue
        for slot in range(len(mesh.static_materials)): mesh.set_material(slot, paint)
        box = mesh.get_bounding_box()
        unreal.EditorAssetLibrary.save_loaded_asset(mesh)
        unreal.log('OUT %s from %s to %s' % (path, box.min.to_tuple(), box.max.to_tuple()))
