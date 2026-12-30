"""Blender -b --factory-startup -P unreal/Tools/hub/chest.py
The guild strongbox. The latch and lid seam share the light switched by the game.
"""
from pathlib import Path
import sys
from mathutils import Matrix
sys.path.insert(0, str(Path(__file__).parent))
from metalwork import plate, export

def cut(w,h,c):
    return [(-w+c,-h),(w-c,-h),(w,-h+c),(w,h-c),(w-c,h),(-w+c,h),(-w,h-c),(-w,-h+c)]

def base(w,h,z,t,mat):
    plate("Plinth",cut(w,h,21),z,mat,.6,thickness=t,transform=Matrix.Rotation(-1.570796327,4,'X'))

def band(name,shape,x,width,mat,b=1):
    plate(name,shape,x+width/2,mat,b,thickness=width,transform=Matrix.Rotation(1.570796327,4,'Z'))

base(124,79,7,7,"black")
base(123,78,9,2,"gold")
base(120,75,14,5,"graph")
base(115,70,15,1,"black")

body = [(-46,16),(46,16),(53,27),(53,68),(-53,68),(-53,27)]
lid = [(-54,71),(54,71),(54,84),(40,102),(23,109),(-23,109),(-40,102),(-54,84)]
band("Coffer",body,0,186,"black",2)
band("Light",[(-52,67),(52,67),(52,73),(-52,73)],0,184,"seam",.4)
band("Vault",lid,0,186,"graph",1.5)
for z in (21,64,75):
    band("Lip",[(-55,z-2),(55,z-2),(55,z+2),(-55,z+2)],0,189,"gold",.6)
for s in (-1,1):
    for x,w in [(84,20),(46,11)]:
        for shape in [body,lid]:
            def rim(amount):
                return [(y+amount*(1 if y>0 else -1), z+amount*(1 if z>80 else -0.3)) for y,z in shape]
            band("Rib",rim(4),s*x,w,"black",1)
            for edge in (-1,1):
                band("Binding",rim(5),s*x+edge*(w/2-1),2.6,"gold",.45)
            band("Cap",rim(5),s*x,w-6,"steel" if x==84 else "graph",1)
    def pair(name,p,d,m,r=None):
        plate(name,[(s*x,z) for x,z in p],d,m,.6,(s*r[0],*r[1:]) if r else None)
    for i in range(3):
        x,z = 79-i*7,90-i*15
        pair("Wing",[(14,69-i*8),(x,z),(x-10,z-11),(18,54-i*8)],63+i,"gold" if i==0 else "steel",(41,72-i*11,5))
    pair("Foot",[(71,16),(97,16),(97,47),(84,35),(71,41)],61,"gold",(86,28,5))
    pair("Brow",[(0,68),(34,86),(23,67),(0,56)],75,"gold",(15,69,5))
    pair("Eye",[(5,56),(20,63),(14,55),(8,53)],74,"seam")
    pair("Beak",[(0,61),(7,53),(0,34)],77,"gold",(2,52,6))
    pair("Crown",[(0,102),(24,84),(0,69)],70,"steel",(10,84,5))
    band("End plate",[(y,z+44) for y,z in cut(34,17,7)],s*96,5,"gold")
    band("Handle",[(y,z+44) for y,z in cut(28,12,5)],s*100,7,"black")
plate("Shield",[(0,106),(35,73),(0,21),(-35,73)],68,"gold",1,thickness=16)
plate("Enamel",[(0,101),(31,73),(0,26),(-31,73)],70,"black",.7)
plate("Key",[(0,97),(6,84),(0,73),(-6,84)],76,"seam",.5,(0,84,4))
export("Strongbox")
