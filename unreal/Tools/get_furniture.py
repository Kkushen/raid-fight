# Downloads the furniture and surfaces of the lounge from polyhaven.com (CC0), 2k, checked against the listed md5. From the main folder:
#   python unreal/Tools/get_furniture.py fetch/polyhaven
import hashlib, json, os, sys, urllib.request
OUT = sys.argv[1]
MODELS = 'mid_century_lounge_chair modern_wooden_cabinet potted_plant_01 potted_plant_02 bronze_whale_statue steel_frame_shelves_03 book_encyclopedia_set_01 chess_set brass_goblets vintage_wooden_drawer_01 lion_head wine_bottles_01 brass_vase_03'.split()
SURFACES = 'smoked_walnut_veneer flamed_black_veneer herringbone_parquet smooth_concrete_floor granular_concrete brushed_concrete_03 blue_metal_plate seaworn_stone_tiles dark_brick_wall brown_leather poly_wool_herringbone'.split()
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
