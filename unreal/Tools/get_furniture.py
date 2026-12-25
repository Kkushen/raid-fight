# Downloads the furniture of the lounge from polyhaven.com (CC0), 2k, checked against the listed md5. From the main folder:
#   python unreal/Tools/get_furniture.py fetch/polyhaven
import hashlib, json, os, sys, urllib.request
OUT = sys.argv[1]
MODELS = 'treasure_chest book_encyclopedia_set_01 round_wooden_table_01 WoodenTable_02 gothic_coffee_table ArmChair_01 painted_wooden_bench wooden_stool_02 wooden_bookshelf_worn GothicCabinet_01 wine_barrel_01 brass_candleholders brass_goblets kite_shield antique_estoc wooden_axe_02 lantern_chandelier_01 wooden_lantern_01 seadogs_compass jug_01'.split()
SURFACES = 'old_wood_floor medieval_blocks_05 dark_wooden_planks quatrefoil_jacquard_fabric'.split()
def get(url):
    assert url.startswith(('https://api.polyhaven.com/', 'https://dl.polyhaven.org/')), url
    return urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'asset-fetch'}), timeout=120).read()
total = 0
def save(entry, path):
    global total
    path = os.path.join(OUT, path)
    assert os.path.abspath(path).startswith(os.path.abspath(OUT)) and path.endswith(('.fbx', '.exr', '.jpg', '.png')), path
    total += entry['size']
    if os.path.exists(path) and os.path.getsize(path) == entry['size']: return
    data = get(entry['url'])
    assert hashlib.md5(data).hexdigest() == entry['md5'], path
    os.makedirs(os.path.dirname(path), exist_ok=True)
    open(path, 'wb').write(data)
for name in MODELS:
    try:
        f = json.loads(get('https://api.polyhaven.com/files/' + name))['fbx']['2k']['fbx']
        save(f, f'{name}/{name}.fbx')
        for rel, e in f.get('include', {}).items(): save(e, f'{name}/' + os.path.basename(rel))
        print('ok', name, flush=True)
    except Exception as e: print('FAILED', name, e, flush=True)
for name in SURFACES:
    try:
        files = json.loads(get('https://api.polyhaven.com/files/' + name))
        for kind in ('Diffuse', 'nor_dx', 'arm'):
            f = files[kind]['2k']; f = f.get('jpg') or f.get('png')
            save(f, f'{name}/{name}_{kind.lower()}.' + f['url'].rsplit('.', 1)[1])
        print('ok', name, flush=True)
    except Exception as e: print('FAILED', name, repr(e), flush=True)
print('%.0f MB' % (total / 1e6))
