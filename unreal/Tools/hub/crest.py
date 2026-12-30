"""Blender -b --factory-startup -P unreal/Tools/hub/crest.py
The watch falcon. Export the relief in centimetres, using the hall's existing metals.
"""
from pathlib import Path
import sys
from math import sin, cos, pi
sys.path.insert(0, str(Path(__file__).parent))
from metalwork import plate, export

# Broken solar ring behind the crown.
for s in (-1,1):
    def pair(name,p,d,m,b=1.1,r=None):
        plate(name,[(s*x,z) for x,z in p],d,m,b,(s*r[0],*r[1:]) if r else None)
    for radius,width,depth,metal in [(84,8,4,"black"),(82,3,6,"gold"),(74,1,6,"gold")]:
        arc = [i*pi/60 for i in range(3,58)]
        pair("Orbit",[(r*sin(a),r*cos(a)) for r,aa in [(radius,arc),(radius-width,arc[::-1])] for a in aa],depth,metal,0)
    for i in range(4):
        x,z = [(151,84),(143,44),(125,5),(100,-30)][i]
        a,h = 36-i*4,7-i*18
        p = [(a,h),(x*.71,z-13),(x,z),(x-22,z-34),(a+24,h-21),(a-5,h-25)]
        pair("Pinion",p,8+i*2,"black",1.3,(a+32,h+2,6))
        pair("Flight edge",[(a,h+1),(x*.71,z-12),(x,z),(x-24,z-18),(a+7,h-8)],15+i*2,"gold" if i==0 else "steel",.65)
        pair("Quill",[(a+2,h-12),(x-22,z-19),(x-36,z-29),(a+7,h-15)],16+i*2,"gold",.35)
    pair("Cheek",[(0,42),(57,33),(47,-31),(0,-99)],20,"gold",1.2)
    pair("Hood",[(0,39),(52,30),(43,-29),(0,-91)],22,"black",1.1)
    pair("Crown",[(0,100),(35,53),(51,63),(35,22),(0,1)],25,"graph",1,(17,43,9))
    pair("Temple",[(0,100),(37,51),(32,41),(0,83)],29,"gold",.6)
    pair("Eye",[(8,-6),(39,10),(30,-5),(16,-10)],25,"seam",.6)
    pair("Brow",[(0,14),(70,49),(47,14),(0,-6)],34,"gold",1,(34,18,8))
    pair("Gorget",[(16,-19),(44,0),(35,-30),(5,-73)],28,"steel",.8,(26,-27,6))
    pair("Beak",[(0,5),(15,-13),(0,-63)],37,"gold",.6,(4,-13,15))
plate("North",[(0,81),(11,45),(0,22),(-11,45)],36,"gold",.8,(0,47,7))
plate("Light",[(0,65),(5,46),(0,33),(-5,46)],43,"seam",.4)
export("Falcon")
