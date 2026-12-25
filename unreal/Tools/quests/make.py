"""The pictures of the quests: our own models, in the materials and the light of the items.
In Blender (5.x, free), about 20 s each:  blender -b -P make.py -- OUT [name,name or all] [SAMPLES] [WIDTH]
Then to the size of the game (pillow):    python make.py OUT ../../Interface/Quests
A picture is found by the name of the quest in small letters with _ for spaces. Without one the game draws quest/... from symbols.txt."""
import pathlib,re,sys
HERE=pathlib.Path(__file__).resolve().parent
NAMES=('command wants results','everybody comes home','before the bell rings','silence, please','clean boots','a song','command wants a report')
short=lambda n: re.sub('[^a-z]+','_',n)
if '--' in sys.argv:
    import bpy
    a=sys.argv[sys.argv.index('--')+1:]; out=pathlib.Path(a[0]).resolve(); out.mkdir(parents=True,exist_ok=True); want=a[1] if len(a)>1 else 'all'
    prefs=bpy.context.preferences.addons['cycles'].preferences
    for kind in('OPTIX','CUDA','HIP','METAL','ONEAPI'):
        try: prefs.compute_device_type=kind
        except TypeError: continue
        prefs.get_devices()
        if any(d.type==kind for d in prefs.devices):
            for d in prefs.devices: d.use=d.type==kind
            break
    read=lambda p:p.read_text(encoding='utf8'); base=read(HERE/'../items/base.py')
    for n in map(short,NAMES):
        if want!='all' and n not in want.split(','): continue
        g={'__name__':'quest'}
        for text in(base,read(HERE/'../items/forge.py'),read(HERE/'quests.py')): exec(text,g)
        g[n](); exec(base[base.index('def shoot('):].replace('width*5//6','width*298//480'),g) # as wide as the place on the page
        g['shoot'](str(out/(n+'.png')),int(a[2]) if len(a)>2 else 200,int(a[3]) if len(a)>3 else 1344); print(n,flush=True)
else:
    from PIL import Image,ImageFilter
    src,out=map(pathlib.Path,sys.argv[1:3])
    for n in NAMES:
        im=Image.open(src/(short(n)+'.png')).convert('RGB').point([round(255*(i/255)**.86) for i in range(256)]*3)
        im.resize((960,596),1).filter(ImageFilter.UnsharpMask(1,40,2)).save(out/(n.replace(' ','_')+'.jpg'),quality=90)
