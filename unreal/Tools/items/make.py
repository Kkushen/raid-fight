"""Models items and takes their picture. Runs inside Blender (5.x, free):
blender -b -P make.py -- OUT [BOSS or "Item;Item" or all] [SAMPLES] [WIDTH] [blend]
OUT gets one PNG for each item. With `blend` at the end the models are saved beside them, to open and turn around."""
import pathlib,re,sys,time
import bpy
HERE=pathlib.Path(__file__).resolve().parent; sys.path.insert(0,str(HERE))
from names import SETS
a=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:]
out=pathlib.Path(a[0]).resolve(); out.mkdir(parents=True,exist_ok=True); want=a[1] if len(a)>1 else 'all'; samples=int(a[2]) if len(a)>2 else 200; width=int(a[3]) if len(a)>3 else 896
def short(n): return re.sub('_+','_',re.sub('[^a-z0-9]','_',n.lower())).strip('_')
prefs=bpy.context.preferences.addons['cycles'].preferences
for kind in('OPTIX','CUDA','HIP','METAL','ONEAPI'):
    try: prefs.compute_device_type=kind
    except TypeError: continue
    prefs.get_devices()
    if any(d.type==kind for d in prefs.devices):
        for d in prefs.devices: d.use=d.type==kind
        break
read=lambda p:p.read_text(encoding='utf8')
for boss,items in SETS.items():
    for item in items:
        if want!='all' and boss not in want.split(';') and item not in want.split(';'): continue
        t=time.time(); n=short(item); alone=HERE/'single'/(n+'.py'); g={'HERE':HERE,'__name__':'item'}
        exec(read(HERE/'base.py'),g)
        if alone.exists(): exec(read(alone),g)
        else: exec(read(HERE/'forge.py'),g); exec(read(HERE/'bosses'/(boss+'.py')),g); g[n]()
        g['shoot'](str(out/(n+'.png')),samples,width)
        if 'blend' in a: bpy.ops.wm.save_as_mainfile(filepath=str(out/(n+'.blend')),copy=True)
        print(f'{item}: {time.time()-t:.0f} s',flush=True)
