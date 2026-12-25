"""Brings the pictures of make.py to the size and the names the game wants: python cards.py IN OUT (needs pillow)"""
import pathlib,re,sys
from PIL import Image,ImageFilter
from names import SETS
src,out=map(pathlib.Path,sys.argv[1:3]); missing=[]
for n in [n for s in SETS.values() for n in s]:
    p=src/(re.sub('_+','_',re.sub('[^a-z0-9]','_',n.lower())).strip('_')+'.png')
    if not p.exists(): missing.append(n); continue
    im=Image.open(p).convert('RGB').resize((896,746),1).point([round(255*(i/255)**.86) for i in range(256)]*3)
    im.resize((448,373),1).filter(ImageFilter.UnsharpMask(1,40,2)).save(out/(n.lower().replace(' ','_')+'.jpg'),quality=90)
print('without a new picture:',missing or 'none')
