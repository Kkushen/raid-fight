"""Run with blender -b --factory-startup -P unreal/Tools/hub/furniture.py.
Centimetres in the room's coordinates. The map, cushions and glass stay in the level.
"""
import sys
from pathlib import Path
from math import sin, cos, pi, radians
from mathutils import Matrix
sys.path.insert(0, str(Path(__file__).parent))
from metalwork import bpy, plate, export, save_scene

def at(x=0,y=0,z=0,a=0):
    return Matrix.Translation((x,y,z)) @ Matrix.Rotation(radians(a),4,'Z')

def cut(w,h,c):
    return [(-w+c,-h),(w-c,-h),(w,-h+c),(w,h-c),(w-c,h),(-w+c,h),(-w,h-c),(-w,-h+c)]

def front(name, p, depth, t, mat, m, bevel=.5, rise=None):
    plate(name,p,depth,mat,bevel,rise,t,m)

def top(name,p,z,t,mat,m,bevel=.5):
    front(name,p,z,t,mat,m @ Matrix.Rotation(-pi/2,4,'X'),bevel)

def octagon(r):
    return [(r*cos((i+.5)*pi/4),r*sin((i+.5)*pi/4)) for i in range(8)]

def dial(r,a):
    return (r*sin(radians(a)),r*cos(radians(a)))

def arc(r,R,a,b,n=8):
    return [dial(d,a+(b-a)*i/n) for d,seq in [(R, range(n+1)),(r,range(n,-1,-1))] for i in seq]

done=set()
def finish(name):
    parts=[o for o in bpy.context.scene.objects if o not in done]
    export(name,parts)
    done.update(parts)

# A brass azimuth dial surrounding the existing projection.
m=at(0,-75)
for r,z,t,metal in [(117,9,9,'black'),(113,12,3,'gold'),(106,18,6,'graph'),(108,19,1,'seam'),(109,21,2,'black'),
                    (81,59,41,'black'),(84,26,3,'gold'),(83,48,1,'gold'),
                    (108,63,9,'graph'),(135,73,11,'black'),(151,79,6,'gold'),
                    (153,89,10,'black'),(148,92,3,'graph')]:
    top("Chart table",octagon(r),z,t,metal,m,1)
for i in range(8):
    q=m @ at(a=i*45)
    # Knees carry the rim. Gold tips point toward the centre of the map.
    for s in (-1,1):
        side=q @ at(a=90)
        front("Strut",[(53,83),(129,83),(110,56),(88,41),(80,11),(59,12)],s*10+4,8,'graph',side,1.3)
        front("Edge",[(125,78),(105,55),(85,40),(79,17),(80,39)],s*10+5,10,'gold',side,.5)
    top("Compass",arc(116,137,-22.3,22.3),93,2,'black',q)
    top("Inlay",arc(116,118,-22.3,22.3),94,1.5,'gold',q,.25)
    top("Guide",arc(116,117,-19,19),94.5,1,"seam",q,0)
    top("Index",arc(133,135,-21,21),94,1.5,'gold',q,.25)
    for j in (-3,-2,-1,1,2,3):
        top("Scale",arc(125 if abs(j)==2 else 129,133,j*5-.45,j*5+.45,1),94,1,'steel',q,0)
    top("Pointer",[(-10,138),(0,114),(10,138),(0,132)],96,3,'gold',q,.4)
    q=q @ at(a=22.5)
    top("Lock",cut(11,17,5),96,17,'graph',q @ at(0,-141),1)
    top("Lock inset",cut(6,12,3),97,1,'gold',q @ at(0,-141),.3)
    top("Stud",cut(3,6,2),98,1,'black',q @ at(0,-141),0)
    # The outer knees step back to the feet of the pedestal.
    for side in (-1,1):
        front("Heel", [(-149,71),(-130,26),(-109,7),(-98,9),(-127,71)],side*7+3,6,'graph',q @ at(a=90),.7)
    front("Shield",[(0,28),(-20,75),(0,91),(20,75)],147,8,'black',q,1)
    front("Shield rim",[(0,35),(-16,74),(0,88),(16,74)],149,3,'gold',q,.6,(0,71,5))
    front("Keystone",[(0,47),(-9,73),(0,82),(9,73)],154,2,'graph',q,.3,(0,70,3))
    front("Pin",[(0,57),(-3,72),(0,78),(3,72)],157,1.5,'seam',q,.25)
finish("Compass")

# The quartermaster's millwork sits underneath the slate counter.
m=at(555,-135,0,-14)
for w,h,z,t,mat in [(141,36,13,9,'black'),(139,35,16,3,'gold'),(138,34,93,77,'walnut'),(142,36,96,3,'gold'),(145,38,98,2,'black')]:
    top("Case",cut(w,h,8),z,t,mat,m,.75)
for s in (-1,1):
    for x in (41,132):
        front("Stile",cut(7,40,4),40,10,'black',m @ at(s*x,0,55))
        front("Stile edge",cut(2,35,1),41,2,'gold',m @ at(s*x,0,55))
    for z in (36,74):
        q=m @ at(s*86,0,z)
        front("Drawer frame",cut(36,17,4),36,4,'black',q)
        front("Drawer",cut(34,15,4),37,2,'walnut',q)
        front("Handle",cut(17,3,2),40,4,'gold',q)
        front("Grip",cut(11,.65,.5),41,2,'seam',q,0)
    for i in range(3):
        x=33-i*5
        front("Feather",[(s*4,51-i*9),(s*x,84-i*13),(s*(x-4),68-i*13)],40,4,'gold' if i==0 else 'steel',m)
front("Panel",cut(35,38,9),36,3,'black',m @ at(0,0,55))
front("Clasp",[(0,84),(12,61),(0,25),(-12,61)],43,6,'gold',m,.8,(0,61,6))
front("Inlay",[(0,75),(6,61),(0,44),(-6,61)],49,3,'graph',m)
front("Guild mark",[(0,71),(4,61),(0,51),(-4,61)],52,3,'seam',m)
for s in (-1,1):
    front("Fillet",[(s*7,53),(s*32,80),(s*28,72),(s*7,51)],41,2,'seam',m,0)
finish("Counter")

# A low reading console. The glass inclines away from the player.
m=at(-535,-100,0,14)
for w,h,z,t,mat in [(105,46,7,7,'black'),(102,44,9,2,'gold'),(92,35,19,10,'graph'),(80,29,69,50,'walnut')]:
    top("Lectern",cut(w,h,10),z,t,mat,m)
for s in (-1,1):
    front("Brace",[(s*x,z) for x,z in [(57,10),(77,10),(94,66),(79,66)]],37,12,'black',m)
    front("Brace edge",[(s*x,z) for x,z in [(62,12),(66,12),(86,62),(82,62)]],38,2,'gold',m)
    for i in range(3):
        front("Flute",[(s*8,23+7*i),(s*56,32+7*i),(s*56,33.5+7*i),(s*8,24.5+7*i)],31,3,'seam' if i==0 else 'black',m)
front("Keel",[(0,12),(14,37),(0,59),(-14,37)],36,8,'gold',m,.5,(0,36,4))
front("Seal",[(0,47),(4,37),(0,27),(-4,37)],41,2,'seam',m,.4)
finish("Lectern")

# Keep the set and cups at their original playing height.
m=at(0,345)
for w,h,z,t,mat in [(63,32,8,4,'black'),(61,30,10,2,'gold'),(50,22,32,22,'walnut'),
                    (77,43,35,4,'black'),(78,44,36,1,'gold'),(77,43,39,3,'black'),(73,39,39.2,1,'walnut')]:
    top("Games table",cut(w,h,12),z,t,mat,m,.35)
for s in (-1,1):
    for j in (-1,1):
        front("Leg",[(s*x,z) for x,z in [(41,6),(52,6),(69,34),(59,34)]],j*24+3,6,'gold',m)
    # Protect the exposed arm ends without touching the seating.
    q=at(255*s,340)
    front("Arm cap",cut(41,20,7),114,5,'black',q @ at(0,0,43),1)
    front("Arm trim",cut(39,18,6),115,2,'gold',q @ at(0,0,43))
    front("Arm inset",cut(37,16,5),116,2,'walnut',q @ at(0,0,43))
    front("Boss",[(0,57),(13,43),(0,29),(-13,43)],118,3,'gold',q,.5,(0,43,4))
    front("Inset",[(0,51),(7,43),(0,35),(-7,43)],122,2,'graph',q)
    front("Stud",[(0,47),(4,43),(0,39),(-4,43)],124,2,'gold',q,.25)
    # Paired lancet lamps at the existing light positions.
    for x,y in [(395,495),(775,-460)]:
        q=at(s*x,y)
        for r,z,t,mat in [(22,5,5,'black'),(20,7,2,'gold'),(16,12,5,'graph'),(6,125,114,'black'),(8,26,4,'gold'),(7,123,4,'gold'),(10,177,45,'warm')]:
            top("Lamp",octagon(r),z,t,mat,q)
        for a in range(0,360,90):
            u=q @ at(a=a+45)
            p=[(0,69),(21,132),(19,171),(0,205),(11,165),(12,137)]
            front("Lantern fin",p,3,6,'gold',u,.6)
            front("Lantern inset",[(3,88),(18,133),(16,167),(3,194),(13,164),(14,136)],4,2,'black',u,.2)
finish("Fireside")
save_scene("HallFurniture")
