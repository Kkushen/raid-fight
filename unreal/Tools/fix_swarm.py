# The insects of Epic's Morigesh pack use a normal map as if it were a colour, and Unreal 5.9 refuses their materials for it.
# This sets it right. Run it once inside the Unreal editor after the pack has been added.
import unreal

FOLDER = '/Game/ParagonMorigesh/FX/Materials/Environment/Bugs'
for path in unreal.EditorAssetLibrary.list_assets(FOLDER):
    unreal.load_asset(path.split('.')[0])
mended = {}
for node in unreal.ObjectIterator(unreal.MaterialExpressionTextureBase):
    if not node.get_path_name().startswith(FOLDER): continue
    picture = node.get_editor_property('texture')
    if picture and picture.get_editor_property('compression_settings') == unreal.TextureCompressionSettings.TC_NORMALMAP and node.get_editor_property('sampler_type') != unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL:
        node.set_editor_property('sampler_type', unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
        owner = node.get_outer()
        mended[owner.get_path_name()] = owner
for path, owner in mended.items():
    unreal.MaterialEditingLibrary.recompile_material(owner)
    unreal.EditorAssetLibrary.save_loaded_asset(owner)
    unreal.log('OUT mended ' + path)
