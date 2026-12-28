"""
Every pack of Epic's figures brings its own copy of the same leather, metal and cloth. This finds the copies and writes a list of
which one the game uses for all of them, so that the packed game holds each only once. The packs themselves stay as they are.

  1. What is in the packed game, from the main folder. Its hashes say which textures are the same:
     D:/UE_5.9/Engine/Binaries/Win64/UnrealPak.exe <full path>/unreal/Packed/RaidFight/Content/Paks/RaidFight-Windows.utoc -List -csv=<full path>/list.csv
  2. In the editor, with RAID_LIST set to the full path of that list:
     UnrealEditor-Cmd.exe <full path>/unreal/RaidFight.uproject -run=pythonscript -script=<full path>/unreal/Tools/share_textures.py

Only needed again when figures are added. Copies that are shared already are not in the packed game any more, so what the list has stays in it.
"""
import os
import re
from collections import defaultdict

import unreal

LEAST = 200_000  # smaller ones are not worth a line
INI = os.path.join(unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_config_dir()), "Windows", "WindowsEngine.ini")
HEAD = """; Written by unreal/Tools/share_textures.py. The same texture is in many of Epic's packs, and the game uses one of them for all.
[CoreRedirects]
"""
# the same pixels can still be read in another way
SETTINGS = ["srgb", "compression_settings", "filter", "address_x", "address_y", "lod_group", "lod_bias", "mip_gen_settings", "never_stream",
            "virtual_texture_streaming", "flip_green_channel", "power_of_two_mode", "max_texture_size"]


def settings(path):
    texture = unreal.load_asset(path)
    if not isinstance(texture, unreal.Texture2D):
        return None
    return tuple(str(texture.get_editor_property(name)) for name in SETTINGS)


def known():
    if not os.path.exists(INI):
        return {}
    return dict(re.findall(r'OldName="([^"]+)",NewName="([^"]+)"', open(INI, encoding="utf-8").read()))


def main():
    same = defaultdict(list)
    for line in open(os.environ["RAID_LIST"], encoding="utf-8"):
        part = line.rstrip().split(", ")
        found = re.match(r"\.\./\.\./\.\./RaidFight/Content/(Paragon.+)\.ubulk$", part[0])
        if found and int(part[2]) >= LEAST:
            # the name inside has to be the same too, or nothing would be found in the other file
            same[part[3], found[1].split("/")[-1]].append((found[1], int(part[2])))
    shared, saved, other = known(), 0, 0
    for copies in same.values():
        if len(copies) < 2:
            continue
        kept = {}
        for path, size in sorted(copies):
            path = "/Game/" + path
            how = settings(path)
            if how is None:
                continue
            if how in kept:
                shared[path] = kept[how]
                saved += size
            else:
                other += bool(kept)
                kept[how] = path
    # never by way of a third one
    for old in shared:
        while shared[old] in shared:
            shared[old] = shared[shared[old]]
    os.makedirs(os.path.dirname(INI), exist_ok=True)
    with open(INI, "w", encoding="utf-8", newline="\n") as out:
        out.write(HEAD + "".join(f'+PackageRedirects=(OldName="{old}",NewName="{new}")\n' for old, new in sorted(shared.items())))
    unreal.log(f"SHARED {len(shared)} copies, {saved / 1e9:.2f} GB less, {other} with other settings stay")


main()
