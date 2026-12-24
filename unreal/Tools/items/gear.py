"""Models every item of the game from what its boss is made of. gear.py OUT SAMPLES WIDTH [name;name ...]"""
import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__)))
from kit import *
import kit,zlib,os
V=Vector; pi=math.pi
def hexmix(a,b,t): f=lambda h,i:int(h[i:i+2],16); return ''.join('%02x'%round(f(a,i)*(1-t)+f(b,i)*t) for i in(0,2,4))
def cracked(name,base,hi,glow,power,scale=3.2,width=.05,metal=0.,rough=.6):
    m=mat(name,rgb(base),metal,rough,rgb(hi),rgb(hexmix(base,'000000',.7)),.7,5); t=m.node_tree; n=t.nodes; l=t.links; b=n['Principled BSDF']
    co=n.new('ShaderNodeTexCoord'); no=n.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=2.2; mx=n.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.inputs[0].default_value=.25; l.new(co.outputs['Object'],no.inputs['Vector']); l.new(co.outputs['Object'],mx.inputs[6]); l.new(no.outputs['Color'],mx.inputs[7])
    v=n.new('ShaderNodeTexVoronoi'); v.feature='DISTANCE_TO_EDGE'; v.inputs['Scale'].default_value=scale; l.new(mx.outputs[2],v.inputs['Vector'])
    r=n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color=(1,1,1,1); r.color_ramp.elements[1].color=(0,0,0,1); r.color_ramp.elements[1].position=width; l.new(v.outputs[0],r.inputs[0])
    n2=n.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value=1.3; l.new(co.outputs['Object'],n2.inputs['Vector']); r2=n.new('ShaderNodeMapRange'); r2.inputs[1].default_value=.42; r2.inputs[2].default_value=.62; l.new(n2.outputs[0],r2.inputs[0])
    mu=n.new('ShaderNodeMath'); mu.operation='MULTIPLY'; l.new(r.outputs[0],mu.inputs[0]); l.new(r2.outputs[0],mu.inputs[1]); m2=n.new('ShaderNodeMath'); m2.operation='MULTIPLY'; m2.inputs[1].default_value=power; l.new(mu.outputs[0],m2.inputs[0])
    b.inputs['Emission Color'].default_value=rgb(glow); l.new(m2.outputs[0],b.inputs['Emission Strength']); return m
MADE={}
def M(k):
    if k in MADE: return MADE[k]
    S={'steel':lambda:mat(k,rgb('8d98a6'),1,.44,rgb('e9f1f8'),rgb('363c46'),.3,5),'iron':lambda:mat(k,rgb('62656e'),1,.48,rgb('b4bcc8'),rgb('17181c'),.5,6),'gold':lambda:mat(k,rgb('b08444'),1,.46,rgb('ffe0a0'),rgb('5a3411'),.3,7),
    'bronze':lambda:mat(k,rgb('8a5a34'),1,.40,rgb('e8b47c'),rgb('2e1a0e'),.45,7),'blued':lambda:mat(k,rgb('4a6a8c'),1,.46,rgb('b8dcff'),rgb('131f30'),.45,4),'red':lambda:mat(k,rgb('8a1c20'),.7,.36,rgb('f0a080'),rgb('2c0608'),.45,5),
    'leather':lambda:mat(k,rgb('6b4226'),0,.6,rgb('b98a5c'),rgb('2a170c'),.5,14),'darkleather':lambda:mat(k,rgb('33261f'),0,.55,rgb('8a6c54'),rgb('100b08'),.5,14),'hide':lambda:mat(k,rgb('6c6058'),0,.85,rgb('b8aa98'),rgb('241e1a'),1.2,20,streak=(3,3,.7)),'whitehide':lambda:mat(k,rgb('b8bcc4'),0,.85,rgb('ffffff'),rgb('565c6a'),1.2,20,streak=(3,3,.7)),
    'wood':lambda:mat(k,rgb('6a4a30'),0,.66,rgb('b08a60'),rgb('20140c'),.8,4,streak=(5,5,.8)),'darkwood':lambda:mat(k,rgb('3e2c22'),0,.66,rgb('8a6a4c'),rgb('120b07'),.8,4,streak=(5,5,.8)),'moss':lambda:mat(k,rgb('4a5c28'),0,.85,rgb('9ab050'),rgb('161f0c'),1.1,16),'leaf':lambda:mat(k,rgb('4f8a26'),0,.5,rgb('c8f070'),rgb('173008'),.4,8),
    'bone':lambda:mat(k,rgb('d8caa8'),0,.5,rgb('fff6dc'),rgb('77603c'),.5,6,streak=(3,3,1)),'stone':lambda:mat(k,rgb('7c7a78'),0,.85,rgb('c4c0b8'),rgb('2e2d2e'),1.1,7),'slate':lambda:mat(k,rgb('4c5058'),.1,.7,rgb('a0a8b4'),rgb('1c1e24'),1.0,6),
    'ember':lambda:cracked(k,'33241f','8a6a58','ff5a10',1.5),'stormy':lambda:cracked(k,'28345e','90a8e0','6f8cff',1.3,2.6,.04,.6,.4),'soulful':lambda:cracked(k,'2c3a3a','88b0a8','38ffc0',1.1,2.6,.04,.6,.4),
    'pearl':lambda:mat(k,rgb('d8cfe0'),.15,.16,rgb('ffffff'),rgb('8c86b0'),.12,3,coat=.6),'coral':lambda:mat(k,rgb('b04a48'),0,.6,rgb('ffb8a0'),rgb('4c1818'),.7,12),'barnacle':lambda:mat(k,rgb('a8b0a0'),0,.8,rgb('f0f4e4'),rgb('3c4a48'),.9,10),'verdigris':lambda:mat(k,rgb('3f7a74'),.7,.5,rgb('d0a070'),rgb('16302e'),.6,6),
    'sole':lambda:mat(k,rgb('1e1815'),0,.75,rgb('4a3a30'),rgb('0c0908'),.4,10),'cork':lambda:mat(k,rgb('a87a4c'),0,.8,None,rgb('5a3a1e'),.7,18),'glass':lambda:mat(k,(.95,.98,1,1),0,.03,None,(.9,.95,1,1),0,4,None,0,1,1.10),'paper':lambda:mat(k,rgb('cdb88c'),0,.8,rgb('f4e6c0'),rgb('6e5430'),.35,5)}
    C1={'cred':('7c1c22','d86a5c'),'cblue':('2c4a78','9cc0f0'),'cwhite':('b8b6c0','ffffff'),'cpurple':('3c2c68','a898e8'),'cgreen':('3c5028','a0b868'),'cblack':('24242c','7c8090'),'cteal':('1f5c62','8ce0dc'),'cgold':('a88440','ffe8b0'),'csoot':('4a3028','b88468'),'cbrown':('5e4630','b89870'),'cice':('88a8c8','f0f8ff'),'cghost':('4a7068','c0f0dc')}
    if k in C1: a,b=C1[k]; MADE[k]=mat(k,rgb(a),0,.72,rgb(b),rgb(hexmix(a,'000000',.65)),.35,9,streak=(4,4,1)); return MADE[k]
    if k.startswith('gem:'): h=k[4:]; MADE[k]=mat(k,rgb(hexmix(h,'ffffff',.25)),0,.07,None,rgb(hexmix(h,'000000',.55)),.06,3,rgb(h),.10,.35); return MADE[k]
    if k.startswith('ice:'): h=k[4:]; MADE[k]=mat(k,rgb(hexmix(h,'ffffff',.45)),0,.12,None,rgb(h),.25,4,rgb(h),.08,.5,1.31); return MADE[k]
    MADE[k]=S[k](); return MADE[k]
# plate, second metal, trim, leather, cloth, handle, energy, what grows on it, white fur
T=dict(old=('iron','iron','iron','leather','cwhite','wood','8f8a80','rivet'),brannoch=('iron','bronze','bronze','leather','cbrown','wood','ff9a3c','rivet'),morvane=('ember','iron','gold','darkleather','csoot','darkwood','ff5a14','shard'),ysolde=('blued','steel','steel','whitehide','cblue','darkwood','3f9cff','ice'),gravemaw=('bone','iron','iron','hide','cwhite','bone','9fe060','spike'),
voltharax=('stormy','steel','gold','darkleather','cpurple','darkwood','6f7cff','bolt'),ashka=('iron','steel','bone','hide','cblack','darkwood','6f8cff','fur'),gorrum=('stone','slate','iron','leather','cwhite','wood','ffb040','rock'),halvard=('blued','iron','gold','hide','cice','darkwood','55c0ff','ice'),edric=('iron','blued','bronze','darkleather','cblue','darkwood','6fd8e0','ice'),
ordane=('gold','steel','pearl','leather','cgold','wood','ffd060','ray'),osric=('soulful','iron','gold','darkleather','cghost','darkwood','30f0b0','wisp'),brothers=('red','bronze','iron','leather','cred','wood','ff3c30','horn'),nettle=('wood','moss','leaf','darkleather','cgreen','darkwood','90f030','thorn'),lisbeth=('verdigris','bronze','pearl','darkleather','cteal','darkwood','38e0e0','shell'))
T.update({k:T['old'][:6]+(e,'rivet') for k,e in dict(stew='ff9430',potions='ff3828',salts='c890ff',ale='ffc040').items()}) # what the merchant sells for one fight
def th(b): return dict(zip(('A','B','trim','lea','clo','han','e','grow'),T[b]))
def G(t): return M('gem:'+t['e'])
def grow(t,at,way,z,rnd,i=0):
    """what grows on things from this boss, z about its length"""
    if i>1 or t['grow'] in('bolt','ray','rock','rivet','wisp'): return # two at most: the thing itself is what counts
    z*=.75
    at=V(at); way=V(way).normalized(); k=t['grow']
    if k=='ice': crystal(at,way+V((rnd.uniform(-.3,.3),rnd.uniform(-.4,.1),rnd.uniform(-.2,.4))),z*rnd.uniform(.8,1.5),z*rnd.uniform(.13,.22),M('ice:'+t['e']),seed=i)
    elif k=='shard': crystal(at,way,z*rnd.uniform(.7,1.2),z*.22,M('ember') if i%2 else G(t),5,i,.6)
    elif k in('spike','thorn'): 
        s=way.cross(V((0,1,0))); tube(spline([at,at+way*z*.5+s*z*.05,at+way*z+s*z*.28],12),lambda q:z*.17*(1-q)+.004,M('bone') if k=='spike' else M('darkwood'),10)
        if k=='thorn' and i%2: leaf(at,way+s*.8,z*1.3,t)
    elif k=='horn': tube(spline([at,at+way*z*.5,at+way*z*.9+V((0,0,z*.5)),at+way*z*.8+V((0,0,z*1.1))],16),lambda q:z*.2*(1-q)**.8+.005,M('bone'),12)
    elif k=='bolt': crystal(at,way,z*1.1,z*.13,G(t) if i%2 else M('gold'),4,i,.8,.5)
    elif k=='ray': crystal(at,way,z*(1.25 if i%2 else .8),z*.12,M('gold'),4,i,.85,.4)
    elif k=='rock': crystal(at-way*z*.1,way,z*.55,z*.33,M('stone'),5,i,.4)
    elif k=='shell': lathe([(z*.30,0),(z*.24,z*.2),(z*.13,z*.36),(z*.09,z*.36),(z*.07,z*.18)],M('barnacle'),14,'Z',at=(0,0,0),wave=.08,waves=7).matrix_local=Matrix.Translation(at)@way.to_track_quat('Z','Y').to_matrix().to_4x4()
    elif k=='fur': 
        for j in range(3): d=(way+V((rnd.uniform(-.5,.5),rnd.uniform(-.5,.1),rnd.uniform(-.5,.3)))).normalized(); tube([at,at+d*z*.5,at+d*z*.9-V((0,0,z*.2))],lambda q:z*.14*(1-q)+.003,M('hide'),6)
    elif k=='wisp': crystal(at,way,z*.9,z*.12,G(t),5,i,.7)
    else: ball(at,z*.16,M(t['trim']),n=20)
def leaf(at,way,z,t,m=None):
    w=V(way).normalized(); s=w.cross(V((0,1,0))); s=s.normalized() if s.length>.01 else V((1,0,0)); at=V(at); u=V((0,-1,0)); v=[];f=[]
    P=[0,.25,.5,.75,1]; Q=[.02,.26,.32,.2,.0]
    for p,q in zip(P,Q): c=at+w*p*z+u*(.12*math.sin(p*pi)*z); v+=[c-s*q*z+u*-.05*z,c+u*.04*z,c+s*q*z+u*-.05*z]
    for i in range(4):
        for j in range(2): f.append((i*3+j,i*3+j+1,i*3+j+4,i*3+j+3))
    o=obj('leaf',v,f,m or M('leaf')); q=o.modifiers.new('s','SOLIDIFY'); q.thickness=.02; return o
def vine(path,t,r=.05,rnd=None,leaves=6,m='darkwood'):
    p=spline(path,60); tube(p,lambda q:r*(1-q*.6),M(m),10,ridge=.15,ridges=3,twist=3)
    for i in range(leaves): q=p[int((i+.5)/leaves*(len(p)-1))]; leaf(q,(rnd.uniform(-1,1),-.4,rnd.uniform(-1,1)),r*5,t)
def band(c,d,r,m,h=.05,flat=.9): d=V(d).normalized(); c=V(c); tube([c-d*h,c+d*h],r,M(m),24,flat)
def boss(at,r,t,ring='trim',stone=True,sides=8):
    x,y,z=at; lathe([(0,.0),(r*1.45,0),(r*1.55,.06),(r*1.3,.14),(r*1.05,.1)],M(t.get(ring,ring)),48 if sides>6 else sides,'Y',at=at)
    if stone: gem((x,y-.13,z),r,G(t),.55,sides)
def wrap(z0,z1,r,m,x=0,y=0,n=14,flat=.9):
    for i in range(n): z=z0+(z1-z0)*(i+.5)/n; h=abs(z1-z0)/n*.46; tube([(x,y,z-h),(x+.006,y,z+h)],r,M(m),16,flat)
def mirror(h): return h+[(-x,z) for x,z in h[::-1] if abs(x)>1e-6]
def smooth(o,n=140): return [(p.x,p.z) for p in spline([(x,0,z) for x,z in o],n,True)]
def scale(o,k,dz=0): return [(x*k,z*k+dz) for x,z in o]
def edge(o,r,m,y=-.02,flat=1.2,**a): return tube([(x,y,z) for x,z in o],r,M(m),14,flat,close=True,**a)
def lit(t,turn,wide=4.8,at=(0,-1.2,0),power=14,cz=0,cx=0):
    c=rgb(t['e']); glow(at,c,power*.12); studio(tuple(.75+.25*x for x in c[:3]),wide,turn); C.scene.camera.location.z=cz; C.scene.camera.location.x=cx

# ------------------------------------------------------------------ shields
SH={'heater':[(0,1.42),(.34,1.30),(.74,1.24),(1.14,1.36),(1.2,.9),(1.17,.3),(1.0,-.38),(.66,-1.02),(.3,-1.42),(0,-1.68)],'round':[(math.sin(a)*1.45,math.cos(a)*1.45) for a in [pi*i/9 for i in range(10)]],'tower':[(0,1.66),(.5,1.6),(.98,1.42),(1.05,.8),(1.05,-.6),(.98,-1.35),(.5,-1.6),(0,-1.7)],
'kite':[(0,1.5),(.6,1.42),(1.08,1.1),(1.12,.5),(.85,-.3),(.45,-1.15),(0,-1.85)],'coffin':[(0,1.7),(.5,1.7),(1.02,.85),(1.0,.7),(.62,-1.6),(.55,-1.7),(0,-1.7)],'slab':[(0,1.5),(.7,1.6),(1.1,1.25),(1.22,.2),(1.02,-.9),(1.12,-1.3),(.5,-1.62),(0,-1.5)]}
def shield(b,shape,face,look,rnd):
    t=th(b); hard=shape in('coffin','slab','tower'); h=SH[shape]; o=mirror(h[:-1])+[h[-1]] if False else h+[(-x,z) for x,z in h[1:-1][::-1]]
    if not hard: o=smooth(o)
    else: o=[p for i in range(len(o)) for p in [(o[i][0]*(1-q)+o[(i+1)%len(o)][0]*q,o[i][1]*(1-q)+o[(i+1)%len(o)][1]*q) for q in(0,.25,.5,.75)]]
    if shape=='slab': o=[(x+rnd.uniform(-.05,.05),z+rnd.uniform(-.05,.05)) for x,z in o]
    dome=.14 if hard else .42; plate(o,M(face),.14,dome,10,bevel=0)
    if look=='planks':
        w=max(x for x,z in o)
        def span(x):
            zs=[]
            for (x1_,z1_),(x2_,z2_) in zip(o,o[1:]+o[:1]):
                if (x1_-x)*(x2_-x)<=0 and x1_!=x2_: zs.append(z1_+(z2_-z1_)*(x-x1_)/(x2_-x1_))
            return (max(zs),min(zs)) if zs else (0,0)
        w*=.93
        for i in range(7):
            x0=-w+2*w*i/7+.015; x1=-w+2*w*(i+1)/7-.015; mid=(x0+x1)/2; (ta,la),(tb_,lb)=span(x0),span(x1)
            plate([(x0,ta*.97),(x1,tb_*.97),(x1,lb*.97),(x0,la*.97)],M(face),.08,at=(0,-.12-dome*(1-(mid/w)**2)*.9,0),bevel=.025)
        for z in(.72,-.62): tube(spline([(-w*.97,-.12,z),(0,-.3-dome*.95,z),(w*.97,-.12,z)],30),.1,M(t['B']),4,.35); [ball((x*w,-.27-dome*(1-x*x)*.9,z),.05,M(t['trim'])) for x in(-.75,-.38,.38,.75)]
    if look in('ribs','plates'):
        for s in(-1,1):
            for i,(z0,z1,w0,w1) in enumerate([(.98,.52,.93,.92),(.44,-.02,.90,.84),(-.10,-.52,.80,.62),(-.60,-1.0,.57,.32)]):
                q=[(s*.2,z0),(s*w0*.98,z0+.13),(s*w1*.98,z1+.09),(s*.2,z1-.06)]; plate(q,M(t['B'] if i%2==0 else t['A']),.05,at=(0,-.30-dome*.1+.05*abs(i-1),0),bevel=.03).rotation_euler=(0,0,s*math.radians(17 if not hard else 6))
    if look=='rays':
        for k in range(16): a=2*pi*k/16; c=V((math.cos(a),0,math.sin(a))); crystal(c*.42+V((0,-.12-dome,0)),c+V((0,.3,0)),.85 if k%2 else .6,.1,M(t['trim'] if k%2 else t['B']),4,k,.8,.4)
    if look=='rings':
        for q in(.45,.72): tube([(x*q,-.06-dome*(1-q*q),z*q) for x,z in o],.05,M(t['trim']),10,close=True)
        for k in range(8): a=2*pi*k/8; x,z=math.cos(a),math.sin(a); tube([(x*.4,-.06-dome*.85,z*.4),(x*1.2,-.08-dome*.3,z*1.2)],.035,M(t['trim']),8)
    if look=='skull':
        ball((0,-.35-dome*.5,.28),.52,M('bone'),(1,.55,.95)); ball((0,-.42-dome*.5,-.18),.3,M('bone'),(1,.6,.8))
        for s in(-1,1): ball((s*.2,-.66-dome*.5,.22),.14,M('iron'),(1,.5,1)); ball((s*.2,-.72-dome*.5,.22),.06,G(t)); 
        for i in range(5): tube([(-.17+i*.085,-.6-dome*.5,-.22),(-.17+i*.085,-.6-dome*.5,-.44)],.035,M('bone'),8)
        ball((0,-.68-dome*.5,.0),.06,M('iron'))
    if look=='wheel': 
        tube([(math.cos(a)*.62,-.2-dome*.75,math.sin(a)*.62) for a in [2*pi*i/60 for i in range(60)]],.075,M(t['B']),12,close=True)
        for k in range(8): a=2*pi*k/8; c=V((math.cos(a),0,math.sin(a))); tube([c*.1+V((0,-.25-dome,0)),c*.95+V((0,-.2-dome*.6,0))],lambda q:.05,M(t['B']),10); ball(c*.98+V((0,-.2-dome*.6,0)),.075,M(t['B']),n=20)
    if look=='crackslab':
        for i in range(9): crystal((rnd.uniform(-.8,.8),-.1-dome*.6,rnd.uniform(-1.2,1.2)),(rnd.uniform(-1,1),-1.2,rnd.uniform(-1,1)),.34,.3,M(face),5,i,.3)
        tube(spline([(-1.1,-.33,.9),(-.3,-.42,.3),(.4,-.42,-.3),(1.05,-.33,-1.0)],30),.09,M(t['trim']),4,.4)
    if look=='door':
        for s in(-1,1): plate([(s*.08,1.3),(s*.88,1.15),(s*.88,.1),(s*.08,.1)],M(t['B']),.06,at=(0,-.27,0),bevel=.04); plate([(s*.08,-.05),(s*.88,-.05),(s*.84,-1.2),(s*.08,-1.4)],M(t['B']),.06,at=(0,-.27,0),bevel=.04)
        tube([(math.cos(a)*.27,-.45,math.sin(a)*.27-.25) for a in [2*pi*i/40 for i in range(40)]],.05,M(t['trim']),12,close=True); ball((0,-.42,.03),.11,M(t['trim']))
    rim=.105 if t['A'] not in('stone',) else .08
    if shape!='slab': edge(o,rim,t['trim'] if look in('door','rays','rings') else t['B'],-.02,1.25,ridge=.12 if b=='nettle' else 0,ridges=3 if b=='nettle' else 0,twist=30)
    if look not in('skull','door','wheel'): boss((0,-.24-dome,0 if shape!='kite' else .15),.26 if look!='planks' else .2,t,sides=6 if b!='ordane' else 8)
    if look=='wheel': boss((0,-.3-dome,0),.13,t)
    n=18; 
    for i in range(n):
        if t['grow']=='rivet' and False: break
        q=rnd.choice(o); 
        if t['grow'] in('ice','spike','shard','thorn','shell','wisp','fur','rock'): grow(t,(q[0]*.97,rnd.uniform(-.15,.05),q[1]*.97),(q[0],-.2,q[1]+.3),rnd.uniform(.24,.46),rnd,i)
    if t['grow']=='horn': [grow(t,(s*1.1,-.1,z),(s,-.2,.1),.62,rnd) for s in(-1,1) for z in(.75,.1)]
    if t['grow']=='bolt': [grow(t,(s*1.1,-.05,z),(s,-.1,.5),.6,rnd,i) for i,(s,z) in enumerate((s,z) for s in(-1,1) for z in(1.0,.5,0,-.5))]
    if t['grow'] in('rivet',): [ball((x*1.0,-.16,z*1.0),.045,M('steel')) for x,z in o[::max(1,len(o)//16)]]
    if b=='nettle': vine([(-1.0,-.35,-1.0),(-.4,-.6,-.2),(.3,-.62,.2),(.9,-.4,1.1)],t,.06,rnd,9)
    lit(t,(4,0,-22),4.9,(0,-1.4,0),18)
# ------------------------------------------------------------------ things on a long handle
def pole(t,z0,z1,r,grip=(-1.6,-.6),m=None):
    p=spline([(0,0,z0),(.02,0,(z0+z1)/2),(0,0,z1)],40); tube(p,r,M(m or t['han']),16,ridge=.06,ridges=5,twist=.6); wrap(grip[0],grip[1],r*1.16,t['lea'],n=16,flat=1)
    for z in(z0,grip[0],grip[1],z1-.1): band((0,0,z),(0,0,1),r*1.35,t['trim'],.05,1)
    lathe([(0,-.28),(r*1.1,-.2),(r*1.5,-.05),(r*1.2,.05)],M(t['trim']),24,at=(0,0,z0))
def twohander(b,kind,rnd):
    t=th(b); Z=1.15; A,B,tr=t['A'],t['B'],t['trim']
    if kind not in('fist','jaw','club','arm','anchor','sword'): pole(t,-2.15,1.75,.10)
    if kind=='axe':
        for s in(-1,1):
            k=1 if s>0 else .72; h=[(.08,.42),(.42,.36),(.86,.86),(1.02,.4),(1.06,0),(1.02,-.46),(.82,-.98),(.42,-.32),(.08,-.42)]; o=[(s*x*k,z*k+Z) for x,z in h]; plate(o,M(A),.13,at=(0,-.07,0),bevel=.06); plate([(s*(x*k*.72+.03),z*k*.62+Z) for x,z in h],M(tr),.2,at=(0,-.10,0),bevel=.03); 
            q=spline([(s*x*k*1.0,-.0,z*k+Z) for x,z in h[2:7]],24); tube(q,.045,M('steel') if A!='steel' else M(B),10,.5)
            if t['grow'] in('ice','bolt','shard'): [grow(t,V((s*.9*k,-.02,Z+zz*k)),(s,-.1,zz),.35,rnd,i) for i,zz in enumerate((-.6,-.3,0,.3,.6))]
        boss((0,-.14,Z),.17,t,sides=6); crystal((0,0,Z+.42),(0,0,1),.75,.13,M(B),4,3,.9,.6)
    if kind=='mace':
        lathe([(0,-.62),(.34,-.5),(.52,-.18),(.52,.18),(.34,.5),(0,.62)],M(A),8,at=(0,0,Z))
        for k in range(8):
            a=2*pi*k/8+.2; d=V((math.cos(a),math.sin(a),0)); 
            for z,L in((.3,.42),(-.05,.62),(-.38,.38)): crystal(d*.42+V((0,0,Z+z)),d+V((0,0,z*.8)),L,.13,M('ice:'+t['e']) if t['grow']=='ice' and k%2 else M(B),4,k,.9)
        crystal((0,0,Z+.5),(0,0,1),.7,.16,M('ice:'+t['e']) if t['grow']=='ice' else M(B),4,1,.9)
    if kind in('hammer','gavel','beam'):
        L=1.12 if kind!='beam' else 1.75; R=.46 if kind!='beam' else .36; n=8 if kind=='hammer' else 40
        prof=[(0,-L),(R*.9,-L),(R*1.12,-L+.08),(R*1.12,-L+.34),(R*.82,-L+.44),(R*.72,0),(R*.82,L-.44),(R*1.12,L-.34),(R*1.12,L-.08),(R*.9,L),(0,L)] if kind!='beam' else [(0,-L),(R*.95,-L),(R,-L+.05),(R,L-.05),(R*.95,L),(0,L)]
        o=lathe(prof,M(A if kind!='gavel' else 'wood') if kind!='beam' else M('wood'),n,'Z'); o.rotation_euler=(0,pi/2,0); o.location=(0,0,Z)
        for x in((-L+.2,L-.2) if kind!='beam' else (-1.45,-.75,.75,1.45)): band((x,0,Z),(1,0,0),R*1.16 if kind!='beam' else R*1.06,tr if kind!='beam' else 'iron',.07,1)
        if kind=='beam': 
            o=lathe([(0,-.5),(.12,-.48),(.34,-.12),(.42,.1),(.4,.3),(0,.3)],M('iron'),8); o.rotation_euler=(0,-pi/2,0); o.location=(-L-.05,0,Z); [ball((x,-R*1.05,Z+.02),.06,M('bronze')) for x in(-1.45,-.75,.75,1.45)]
        boss((0,-R*.80,Z),.2,t,sides=6)
        if t['grow'] in('shard',): [grow(t,(s*(L-.1),rnd.uniform(-.4,.1),Z+rnd.uniform(-.3,.4)),(s,-.2,.6),.4,rnd,i) for i,s in enumerate((-1,1,-1,1,1,-1))]
        crystal((0,0,Z+R*.6),(0,0,1),.62,.15,M(tr),4,3,.9)
    if kind=='scythe':
        h=[(-.1,1.45),(.5,1.72),(1.2,1.62),(1.85,1.05),(2.05,.55),(1.55,1.0),(1.0,1.22),(.5,1.25),(-.1,1.12)]; o=[(x-.05,z) for x,z in smooth(h,90)]; plate(o,M('steel'),.09,at=(0,-.05,0),bevel=.04); tube(spline([(x-.05,0,z+.02) for x,z in h[:5]],50),lambda q:.10*(1-q)+.02,M('bone'),12,ridge=.2,ridges=2,twist=6)
        for i in range(6): p=spline([(x-.05,0,z) for x,z in h[:5]],50)[4+i*7]; tube([p,p+V((-.05,0,.26))],lambda q:.05*(1-q)+.004,M('bone'),8)
        ball((0,-.12,1.35),.3,M('bone'),(1,.8,1.05)); [ball((s*.11,-.34,1.36),.075,M('iron')) for s in(-1,1)]; [ball((s*.11,-.39,1.36),.03,G(t)) for s in(-1,1)]; ball((0,-.2,1.12),.16,M('bone'),(1,.8,.8))
    if kind=='bell':
        lathe([(0,.72),(.2,.7),(.34,.52),(.4,.1),(.52,-.22),(.68,-.42),(.64,-.5),(.5,-.46),(.3,.1),(0,.4)],M(tr),64,at=(0,0,Z+.1)); 
        for z,r in((-.25,.56),(.38,.385),(.3,.40)): band((0,0,Z+z),(0,0,1),r,B,.03,1)
        ball((0,0,Z-.42),.22,G(t)); [boss((0,-.44,Z+.1),.12,t)]
    if kind=='arm': # stone
        p=spline([(-.1,0,-2.2),(-.05,0,-1.2),(0,0,-.4),(.05,0,.2),(0,0,.75)],50); tube(p,lambda q:.26+.16*math.sin(q*pi*1.3)**2-.06*q,M('stone'),14); band((0,0,-.55),(0,0,1),.42,'iron',.1,1); band((0,0,.62),(0,0,1),.36,'gold',.06,1); ball((0,0,1.05),.44,M('stone'),(1,.6,1))
        for i in range(4): x=-.32+i*.21; q=spline([(x,-.1,1.35),(x*1.1,-.25,1.75),(x*1.05,-.52,1.72),(x,-.55,1.4)],20); tube(q,.115,M('stone'),12)
        tube(spline([(.38,-.1,.95),(.55,-.35,1.2),(.3,-.55,1.38)],20),.12,M('stone'),12); boss((0,-.30,.95),.15,t)
    if kind=='jaw':
        p=spline([(-.35,0,-2.1),(-.2,0,-1.2),(0,0,-.2),(.45,0,.8),(.2,0,1.6),(-.35,0,2.0)],70); tube(p,lambda q:.13+.17*math.sin(min(1,q*1.15)*pi)**1.5*(q>.2 or q*5),M('bone'),14,.7)
        for i in range(9): c=p[26+i*4]; d=V((-1,-.1,.35)); tube(spline([c,c+d*.22,c+d*.5+V((0,0,.12))],10),lambda q:.085*(1-q)+.006,M('pearl'),10)
        wrap(-2.0,-1.05,.17,'leather',-.27,0,14); band((-.17,0,-.95),(.1,0,1),.21,'iron',.06); band((.0,0,-.2),(.4,0,1),.26,'iron',.05); [grow(t,(-.02,-.1,-.4),(.5,-.5,-1),.5,rnd,i) for i in range(3)]; boss((.1,-.3,.1),.12,t)
    if kind=='club':
        for k in range(5):
            r=rnd.uniform(.08,.14); tube(spline([(math.cos(k*1.3)*.1,math.sin(k*1.3)*.1,-2.1),(math.cos(k*1.3+1.5)*.13,math.sin(k*1.3+1.5)*.13,-.8),(math.cos(k*1.3+3)*.24,math.sin(k*1.3+3)*.24,.5),(math.cos(k*1.3+4.2)*.42,math.sin(k*1.3+4.2)*.3,1.2),(math.cos(k*1.3+5)*.25,math.sin(k*1.3+5)*.25,1.9)],60),lambda q,r=r:r*(.7+1.2*q)*(1 if q<.9 else 1-(q-.9)*7),M('wood' if k%2 else 'darkwood'),12,ridge=.12,ridges=4,twist=2)
        for i in range(11): a=rnd.uniform(0,2*pi); z=rnd.uniform(.5,1.7); grow(t,(math.cos(a)*.42,math.sin(a)*.4,z),(math.cos(a),math.sin(a),.5),.42,rnd,i)
        gem((0,-.42,1.1),.2,G(t),.6,6); wrap(-1.8,-.9,.24,'leather',n=12); band((0,0,-.85),(0,0,1),.27,'moss')
    if kind=='sword':
        o=[(-.27,-.85),(.27,-.85),(.25,.9),(.21,1.95),(0,2.45),(-.21,1.95),(-.25,.9)]; plate(o,M('steel'),.13,at=(0,-.065,0),bevel=.06); plate([(-.06,-.8),(.06,-.8),(.045,1.3),(0,1.55),(-.045,1.3)],M(B),.16,at=(0,-.08,0),bevel=.01)
        g=spline([(-.82,-.02,-.72),(-.5,0,-.98),(0,0,-.95),(.5,0,-.98),(.82,-.02,-.72)],40); tube(g,lambda q:.07+.07*math.sin(q*pi),M(tr),14); [ball(g[i],.12,M(tr)) for i in(0,-1)]; boss((0,-.14,-.95),.15,t,sides=6)
        tube([(0,0,-2.0),(0,0,-.95)],.11,M(t['han']),14); wrap(-1.92,-1.08,.125,t['lea'],n=13,flat=1); band((0,0,-1.5),(0,0,1),.15,tr,.04,1); lathe([(0,-.24),(.14,-.22),(.24,-.04),(.2,.1),(.1,.16)],M(tr),8,at=(0,0,-2.06))
        # the lake has kept some of it
        for i in range(11): z=rnd.uniform(-.75,.35); s=1 if i%2 else -1; crystal((s*rnd.uniform(.05,.24),-.08,z),(s*rnd.uniform(.5,1),-.5,rnd.uniform(-.3,.9)),rnd.uniform(.22,.5),rnd.uniform(.07,.12),M('ice:'+t['e']),6,i,.6)
        r=spline([(-.2,-.2,-.9),(-.42,-.3,-1.3),(-.3,-.3,-1.75),(-.5,-.25,-2.2)],24); tube(r,.05,M('cblue'),8,.35)
    if kind=='anchor':
        pole(t,-1.0,1.75,.11,(-.5,.5),'iron'); tube([(math.cos(a)*.3,0,2.05+math.sin(a)*.3) for a in [2*pi*i/40 for i in range(40)]],.075,M('bronze'),12,close=True); tube([(-.62,0,1.35),(.62,0,1.35)],.1,M('wood'),12)
        q=spline([(-1.35,0,-.55),(-1.05,0,-1.25),(0,0,-1.7),(1.05,0,-1.25),(1.35,0,-.55)],60); tube(q,lambda u:.13+.1*math.sin(u*pi),M('verdigris'),14)
        for s in(-1,1): plate([(s*1.35,-.1),(s*1.75,-.75),(s*1.35,-.62),(s*1.0,-.85)],M('verdigris'),.14,at=(0,-.07,0),bevel=.04)
        tube([(0,0,-1.0),(0,0,-1.7)],.16,M('verdigris'),14); boss((0,-.2,-1.62),.17,t); [grow(t,q[rnd.randrange(8,52)]+V((0,-.12,0)),(0,-1,.4),.36,rnd,i) for i in range(12)]
        r=spline([(-.1,-.15,1.3),(.35,-.18,.8),(-.3,-.18,.2),(.3,-.15,-.4),(-.2,-.2,-1.0)],70); tube(r,.05,M('leather'),10,ridge=.25,ridges=3,twist=16)
    if kind=='fist':
        lathe([(.30,-1.7),(.52,-1.65),(.50,-1.3),(.42,-.7),(.46,-.2),(.4,.05),(.2,.1)],M(t['lea']),40)
        for i in range(3): lathe([(.50-.03*i,-1.5+.42*i),(.60-.04*i,-1.45+.42*i),(.55-.03*i,-1.08+.42*i),(.44,-1.05+.42*i)],M(B if i%2 else 'iron'),32,wave=.02,waves=6)
        ball((0,0,.62),.66,M('iron'),(1,.75,.85)); 
        for i in range(4): x=-.48+i*.32; q=spline([(x,-.2,1.0),(x,-.62,1.12),(x,-.78,.8),(x,-.62,.45)],20); tube(q,.17,M('iron'),14); band((x,-.72,.95),(0,-.5,-1),.19,B,.05); crystal((x,-.58,1.08),(0,-.55,1),.48,.12,M(tr if tr!='iron' else 'steel'),4,i,.9)
        tube(spline([(.55,-.25,.45),(.55,-.7,.4),(.2,-.85,.45)],16),.17,M('iron'),14); boss((0,-.55,-.05),.2,t)
    lit(t,(4,38 if kind not in('fist','anchor') else (18 if kind=='fist' else 12),-16),dict(fist=4.8,beam=6.0,anchor=5.3).get(kind,5.5),(.4,-1.3,.8),15,.12)
    if kind=='fist': kit.ROOT.location=(0,0,.25)
    if kind=='scythe': C.scene.camera.location.x=.35
# ------------------------------------------------------------------ blades
def one(t,kind,rnd,parent_turn,x,flip=1,y=0):
    r=bpy.data.objects.new('hand',None); C.scene.collection.objects.link(r); r.parent=kit.ROOT; old=kit.ROOT; kit.ROOT=r
    A=t['A'] if t['A'] not in('gold','wood','red') else 'steel'
    if kind=='claw':
        for k in range(3): p=spline([((k-1)*.24,-.1,-.2),((k-1)*.34,-.35,.6),((k-1)*.36,-.35,1.3),((k-1)*.22,-.05,2.0)],30); tube(p,lambda q:.13*(1-q)**.7+.006,M(A) if k!=1 else M(A),12,.6)
        lathe([(.34,-.95),(.46,-.9),(.42,-.2),(.36,.0),(.2,.05)],M(t['lea']),30); [band((0,0,z),(0,0,1),.47,t['trim'],.06,1) for z in(-.8,-.3)]; boss((0,-.46,-.55),.15,t)
    elif kind=='icicle': 
        crystal((0,0,-.15),(0,0,1),2.25,.24,M('ice:'+t['e']),6,2,.75); [crystal((math.cos(a)*.16,math.sin(a)*.16,-.1),(math.cos(a)*.3,math.sin(a)*.3,1),rnd.uniform(.5,1.2),.11,M('ice:'+t['e']),6,i,.7) for i,a in enumerate([k*1.1 for k in range(6)])]
    elif kind=='tooth': tube(spline([(0,0,-.1),(-.1,0,.6),(-.05,0,1.3),(.35,0,1.95)],40),lambda q:.27*(1-q)**.75+.006,M('bone'),16,.75)
    elif kind=='hook':
        p=spline([(0,0,-.1),(0,0,1.1),(.15,0,1.75),(.62,0,1.95),(.98,0,1.55),(.86,0,1.1),(.62,0,1.12)],70); tube(p,lambda q:.085*(1-q*.75)+.01,M('iron'),12); lathe([(.05,.45),(.2,.4),(.24,.3),(.2,.25),(.2,-.1),(.24,-.15),(.24,-.25),(0,-.28)],M('gold'),6,at=(.66,0,.72)); ball((.66,0,.8),.15,G(t)); [tube([(.66+.21*math.cos(a),.21*math.sin(a),.5),(.66+.21*math.cos(a),.21*math.sin(a),1.0)],.018,M('iron'),6) for a in [k*pi/3 for k in range(6)]]
    elif kind=='shardblade': crystal((0,0,-.1),(.03,0,1),2.0,.3,mat('obsidian',rgb('1a1420'),0,.08,rgb('b080a0'),rgb('050406'),.15,2.5),5,3,.6,.45); crystal((.1,-.06,0),(.1,0,1),1.2,.14,G(t),4,6,.7,.5)
    elif kind=='glassblade': plate([(-.17,-.1),(.17,-.1),(.22,.9),(.12,1.6),(-.12,2.1),(-.2,1.0)],M('ice:'+t['e']),.09,at=(0,-.04,0),bevel=.04); [plate([(-.2,z),(-.36,z+.1),(-.19,z+.16)],M('ice:'+t['e']),.06,at=(0,-.03,0),bevel=.01) for z in(.4,.7,1.0)]
    else:
        O={'knife':[(-.16,-.1),(.15,-.1),(.21,.5),(.2,1.2),(.02,1.95),(-.12,1.3),(-.18,.5)],'saw':[(-.2,-.1),(.2,-.1),(.22,1.75),(-.06,2.0)]+[(-.2-(.09 if i%2 else 0),1.8-i*.17) for i in range(11)],'thin':[(-.09,-.1),(.09,-.1),(.13,.8),(.08,1.7),(0,2.3),(-.10,1.6),(-.12,.7)],'snuff':[(-.11,-.1),(.11,-.1),(.13,.9),(.27,1.15),(.0,2.0),(-.27,1.15),(-.13,.9)],'zig':[(-.14,-.1),(.14,-.1),(.3,.5),(.12,.62),(.34,1.2),(.14,1.28),(.12,2.1),(-.2,1.12),(0,1.05),(-.26,.45),(-.06,.4)],'cleaver':[(-.2,-.1),(.1,-.1),(.14,1.9),(-.1,1.75),(-.34,1.4),(-.38,.6)]}[kind]
        m=M('steel') if A in('soulful','iron','verdigris') else M(A); plate(O,m,.1,at=(0,-.05,0),bevel=.05); cx=lambda q:sum(a for a,z in O if abs(z-q)<.6)/max(1,len([1 for a,z in O if abs(z-q)<.6])); plate([(-.045,0),(.045,0),(.03,1.2),(0,1.4),(-.03,1.2)],G(t),.14,at=(0,-.07,0),bevel=.01)
    if kind not in('claw',):
        wrap(-1.0,-.22,.13,t['lea'],n=11); lathe([(0,-.22),(.1,-.2),(.19,-.06),(.13,.05)],M(t['trim']),20,at=(0,0,-1.02))
        if kind not in('hook',):
            g=spline([(-.52,-.02,.06),(-.3,0,-.16),(0,0,-.14),(.3,0,-.16),(.52,-.02,.06)],30); tube(g,lambda q:.05+.07*math.sin(q*pi),M(t['trim']),12); gem((0,-.17,-.14),.12,G(t),.6,6); [ball(g[i],.08,M(t['trim'])) for i in(0,-1)]
        if t['grow'] not in('rivet','ray','horn') : [grow(t,(rnd.uniform(-.3,.3),-.06,-.12),(rnd.uniform(-1,1),-.3,rnd.uniform(-.2,.8)),.3,rnd,i) for i in range(5)]
    kit.ROOT=old; r.rotation_euler=(0,math.radians(parent_turn),0); r.location=(x,y,-.35); return r
def blades(b,kind,rnd):
    t=th(b); one(t,kind,rnd,34,-.30,y=.25); one(t,kind,rnd,-34,.30,y=-.25); lit(t,(3,4,-8),4.3,(0,-1.4,.4),14,0)
# ------------------------------------------------------------------ bows
def bow(b,kind,rnd):
    t=th(b); up=dict(recurve=[(0,0,0),(.10,0,.35),(.34,0,.85),(.36,0,1.35),(.10,0,1.78),(-.22,0,2.02),(-.42,0,2.0)],long=[(0,0,0),(.05,0,.5),(.18,0,1.1),(.42,0,1.7),(.6,0,2.05)],horn=[(0,0,0),(-.12,0,.3),(.0,0,.8),(.22,0,1.3),(.18,0,1.75),(-.12,0,2.05)],sharp=[(0,0,0),(.12,0,.5),(-.05,0,.95),(.22,0,1.35),(.4,0,1.95)])[kind]
    m={'gravemaw':'bone','ordane':'gold','voltharax':'stormy','lisbeth':'steel','gorrum':'slate','osric':'bone','ysolde':'blued'}.get(b,t['han']); n2={'gravemaw':'red','morvane':'ember','nettle':'moss','brothers':'bone','ashka':'bone'}.get(b,t['B'])
    for d in(1,-1):
        P=[(-x,y,z*d) for x,y,z in up]; p=spline(P,60); tube(p,lambda q:.16*(1-q*.6),M(m),16 if kind!='sharp' else 6,.75,ridge=.08 if m in('wood','darkwood') else 0,ridges=5 if m in('wood','darkwood') else 0,twist=1.2)
        q=spline([(x-.06,-.08,z) for x,y,z in P[1:-1]],40); tube(q,lambda u:.08*math.sin(pi*min(1,u*1.02+.02))**.5+.01,M(n2),12,.6)
        at=lambda u:p[int(u*(len(p)-1))]
        for i,u in enumerate((.2,.45,.7,.88)): c=at(u); e=p[min(len(p)-1,int(u*(len(p)-1))+1)]; r=.18*(1-u*.52); band(c,e-c,r,t['trim'] if i%2 else t['B'],.055,.85)
        for i,u in enumerate((.3,.42,.55,.66,.78)): grow(t,at(u)+V((-.08,0,0)),(-1,-.15,.5*d),.36-.03*i,rnd,i)
        crystal(p[-1],(.6 if kind=='recurve' else -.4,0,.8*d),.3,.07,G(t)); boss((-.02+P[1][0]*.5,-.06,.42*d),.12,t,sides=6)
    wrap(-.3,.3,.175,t['lea'],n=11); x=-up[-1][0]; sm=mat('string',rgb(hexmix(t['e'],'ffffff',.8)),0,.3,None,None,0,5,rgb(t['e']),1.4); tube([(x,0,up[-1][2]),(x+.02,0,0),(x,0,-up[-1][2])],.013,sm,8)
    if b=='lisbeth': tube([(-1.0,-.1,0),(1.7,-.1,0)],.04,M('wood'),10); plate([(-1.55,0),(-1.1,.2),(-1.2,0),(-1.1,-.2)],M('steel'),.07,at=(0,-.13,0),bevel=.02); tube(spline([(.2,-.12,-.03),(.4,-.2,-.6),(.0,-.2,-.9),(.35,-.2,-1.3)],30),.025,M('leather'),8)
    lit(t,(0,38,-14),5.6 if kind!='recurve' else 5.0,(.5,-1,0),12,0,-.1)
# ------------------------------------------------------------------ staffs
def staff(b,kind,rnd):
    t=th(b); g=t['trim'] if t['trim'] not in('leaf','bone') else 'gold'
    if kind=='twisted':
        bd=spline([(0,0,-2.7),(.05,0,-1.8),(-.05,0,-.9),(.03,0,0),(0,0,.6)],80)
        for k in range(3): tube([p+V((math.cos(i*.13+k*2.09)*.075,math.sin(i*.13+k*2.09)*.075,0)) for i,p in enumerate(bd)],lambda q:.085*(.45+.6*q),M('darkwood' if k else 'wood'),12,ridge=.12,ridges=4,twist=2)
    else: tube([(0,0,-2.7),(0,0,.55)],lambda q:.075+.035*q,M({'gravemaw':'bone','voltharax':'steel','halvard':'blued','ordane':'gold','osric':'iron'}.get(b,t['han'])),14 if b!='halvard' else 6)
    for z,r in((.42,.19),(-.55,.16),(-1.9,.13)): band((0,0,z),(0,0,1),r,g,.04,1)
    wrap(-.5,.35,.15,t['lea'],n=14,flat=1); H=1.2
    hd={'claw':'claw','twisted':'claw'}.get(kind,kind)
    if hd=='claw':
        for k in range(5):
            a=2*pi*k/5+.5; d=V((math.cos(a),math.sin(a),0)); s=1 if k%2 else .84; p=spline([V((0,0,.45)),d*.32+V((0,0,.68)),d*.62*s+V((0,0,1.12)),d*.5*s+V((0,0,1.62*s+.1)),d*.12+V((0,0,2.05*s))],50); tube(p,lambda q:.10*(1-q)+.012,M(t['han'] if kind=='twisted' else t['B']),12,ridge=.15,ridges=4,twist=1.5); [grow(t,p[int(q*49)],(d.x,d.y,.6),.24,rnd,i) for i,q in enumerate((.35,.55,.75))]
        m=M('ember') if b=='morvane' else G(t); crystal((0,0,.8),(.04,0,1),1.0,.28,m,6,5,.42); [crystal((math.cos(a)*.14,math.sin(a)*.14,.8),(math.cos(a)*.7,math.sin(a)*.7,1),rnd.uniform(.3,.55),.09,G(t),6,i,.45) for i,a in enumerate([k*1.05 for k in range(6)])]
    if hd=='orbring':
        tube([(math.cos(a)*.72,0,math.sin(a)*.72+H+.1) for a in [2*pi*i/80 for i in range(80)]],.075,M(g),14,close=True); ball((0,0,H+.1),.36,G(t)); 
        for k in range(12): a=2*pi*k/12; d=V((math.cos(a),0,math.sin(a))); grow(t,d*.74+V((0,0,H+.1)),d,.34,rnd,k) if k!=9 else None
        [tube(spline([(s*.68,-.05,H-.1),(s*.45,-.3,H-.25),(s*.3,-.25,H)],14),lambda q:.05*(1-q)+.01,M(g),10) for s in(-1,1)]
    if hd=='crown':
        lathe([(.1,.4),(.3,.6),(.52,.95),(.56,1.15),(.48,1.15),(.3,.8)],M(g),32); 
        for k in range(7): a=2*pi*k/7; d=V((math.cos(a),math.sin(a),0)); crystal(d*.5+V((0,0,1.1)),d*.35+V((0,0,1)),.75 if k%2 else .55,.09,M(g) if k%2 else M('ice:'+t['e']),4,k,.8)
        crystal((0,0,.9),(0,0,1),1.25,.25,M('ice:'+t['e']) if t['grow']=='ice' else G(t),6,3,.5); [gem((math.cos(a)*.55,math.sin(a)*.55,1.02),.08,G(t),.6,6) for a in(-1.2,-1.9)]
    if hd=='standard': # what is left of the flag
        tube([(-.12,0,1.75),(1.5,0,1.75)],.055,M(g),12); [ball((x,0,1.75),.09,M(g)) for x in(-.12,1.5)]; tube([(0,0,.5),(0,0,2.0)],.085,M(t['han']),14); crystal((0,0,1.98),(0,0,1),.62,.13,M('steel'),4,3,.9,.45); band((0,0,1.98),(0,0,1),.12,g,.05,1)
        n=26; ends=[-.55-.22*math.sin(i*.9)-rnd.uniform(0,.32)+(.75*max(0,(i/n-.72)/.28)) for i in range(n+1)]; v=[]; f=[]; m=18
        for i in range(n+1):
            x=.1+1.32*i/n
            for j in range(m+1): q=j/m; z=1.70+(ends[i]-1.70)*q; v.append(V((x+.05*q*math.sin(3*q+i*.2),-.02-.15*q*math.sin(i*.55+2.2*q),z)))
        for i in range(n):
            for j in range(m): f.append((i*(m+1)+j,(i+1)*(m+1)+j,(i+1)*(m+1)+j+1,i*(m+1)+j+1))
        o=obj('flag',v,f,M(t['clo'])); q=o.modifiers.new('s','SOLIDIFY'); q.thickness=.03
        sign=M('cwhite'); [tube([(.76+s*.34,-.24,.62),(.76-s*.30,-.27,1.36)],.045,sign,8,.5) for s in(-1,1)]; [tube([(.76+s*.32,-.25,.86),(.76+s*.14,-.25,.70)],.04,sign,8,.5) for s in(-1,1)] # two swords
        for i in range(9): x=.15+1.25*i/8; crystal((x,-.02,1.70),(rnd.uniform(-.1,.1),-.1,-1),rnd.uniform(.16,.42),.05,M('ice:'+t['e']),6,i,.8)
        for i in range(5): a=2*pi*i/5; crystal((math.cos(a)*.1,math.sin(a)*.1,.45),(math.cos(a),math.sin(a),.8),rnd.uniform(.25,.45),.08,M('ice:'+t['e']),6,i,.6)
    if hd=='lantern':
        tube(spline([(0,0,.5),(0,0,1.6),(.2,0,2.05),(.62,0,2.05),(.78,0,1.75)],40),lambda q:.09*(1-q*.4),M(t['B']),12); o=(.78,0,1.1); lathe([(.03,.62),(.12,.55),(.36,.36),(.38,.28),(.05,.3)],M(g),6,at=o); lathe([(0,-.42),(.34,-.4),(.38,-.3),(.3,-.24),(0,-.26)],M(g),6,at=o); [tube([(o[0]+.3*math.cos(a),.3*math.sin(a),o[2]-.3),(o[0]+.3*math.cos(a),.3*math.sin(a),o[2]+.32)],.028,M(t['B']),8) for a in [k*pi/3 for k in range(6)]]; ball((o[0],0,o[2]),.21,G(t),(1,1,1.2))
    if hd=='skull':
        for s in(-1,1): tube(spline([(s*.15,0,1.25),(s*.65,0,1.35),(s*.95,0,1.75),(s*.75,0,2.2)],30),lambda q:.13*(1-q)+.01,M('bone'),12,ridge=.1,ridges=1)
        ball((0,0,1.25),.42,M('bone'),(1,.9,1.0)); ball((0,-.18,.88),.26,M('bone'),(1,.9,.9)); [ball((s*.16,-.34,1.24),.12,M('iron')) for s in(-1,1)]; [ball((s*.16,-.42,1.24),.055,G(t)) for s in(-1,1)]; [tube([(-.14+i*.07,-.39,.86),(-.14+i*.07,-.36,.68)],.03,M('bone'),8) for i in range(5)]
    if hd=='bone':
        for s in(-1,1): ball((s*.24,0,1.05),.3,M('bone'),(1,.85,1.05))
        lathe([(.12,.3),(.2,.6),(.34,.9),(.2,1.1)],M('bone'),20); boss((0,-.3,.95),.14,t); [grow(t,(math.cos(a)*.3,math.sin(a)*.2,1.15),(math.cos(a),math.sin(a),1.6),.6,rnd,k) for k,a in enumerate([j*1.05 for j in range(6)])]
    if hd=='horn':
        for s in(-1,1): tube(spline([(0,0,.6),(s*.35,0,.95),(s*.62,0,1.4),(s*.35,0,1.95),(s*.62,0,2.25)],40),lambda q:.12*(1-q*.8),M(t['B'] if b!='ashka' else 'bone'),12,ridge=.08,ridges=3,twist=2); [tube([(s*.6,0,z),(s*.95,-.05,z+.35)],lambda q:.06*(1-q)+.006,M('bone'),8) for z in(1.3,1.7)]
        ball((0,0,1.25),.26,G(t)); [tube(spline([(s*.08,-.1,.8),(s*.32,-.25,1.1),(s*.12,-.25,1.45)],14),lambda q:.04*(1-q)+.01,M(g),8) for s in(-1,1)]
    if hd=='fork':
        for s in(-1,0,1): p=spline([(0,0,.55),(s*.42,0,.9),(s*.5,0,1.4),(s*.36,0,1.7),(s*.5,0,2.2-.15*abs(s))],40); tube(p,lambda q:.09*(1-q)+.015,M('gold' if s else 'steel'),10)
        ball((0,-.05,1.15),.22,G(t)); tube([(math.cos(a)*.55,0,math.sin(a)*.2+1.15) for a in [2*pi*i/60 for i in range(60)]],.03,M('gold'),8,close=True)
    if hd=='hourglass':
        for z in(.72,1.85): lathe([(0,-.05),(.42,-.05),(.46,0),(.42,.06),(0,.06)],M(g),32,at=(0,0,z))
        lathe([(.02,-.5),(.33,-.42),(.32,-.2),(.05,0),(.32,.2),(.33,.42),(.02,.5)],M('glass'),48,at=(0,0,1.28)); lathe([(0,-.47),(.29,-.42),(.24,-.22),(0,-.1)],G(t),32,at=(0,0,1.28)); lathe([(0,.02),(.18,.14),(.2,.2),(0,.22)],G(t),32,at=(0,0,1.28)); [tube([(math.cos(a)*.38,math.sin(a)*.38,.75),(math.cos(a)*.38,math.sin(a)*.38,1.82)],.035,M(t['B']),8) for a in(.3,1.87,3.44,5.0)]
    crystal((0,0,-2.55),(0,0,-1),.35,.09,M(g),4,1,.9); lit(t,(8,40,0),4.9,(.0,-1.1,1.3),18); C.scene.camera.location=(.05,-11,-.05); kit.ROOT.location=(-.42,0,-.45)
# ------------------------------------------------------------------ armour
def body(rows,m,fold=0,folds=0,n=72,front=None,cut=0):
    """a torso as rings: z, half width, half depth"""
    v=[];f=[]; R=spline([(a,b,c) for a,b,c in rows],44)
    for q in R:
        for k in range(n):
            a=2*pi*(k+.5)/n-pi/2; w=1+fold*math.cos(folds*a)*max(0,min(1,(rows[0][0]-q.x)/2.2)) if fold else 1; open_=cut*max(0,min(1,(rows[0][0]-q.x-.4)))
            v.append(V((math.cos(a)*q.y*w,math.sin(a)*q.z*w,q.x)))
    for i in range(len(R)-1):
        for k in range(n):
            if cut and k in(n-1,): continue
            f.append((i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k))
    o=obj('body',v,f,m); s=o.modifiers.new('s','SOLIDIFY'); s.thickness=.07; s.offset=-1; return o,R
def ring3(R,i,g=.04,a0=0,a1=2*pi,n=60): q=R[int(i*(len(R)-1))]; return [(math.cos(a)*(q.y+g),math.sin(a)*(q.z+g),q.x) for a in [a0+(a1-a0)*k/n for k in range(n)]]
def sleeve(s,t,m,long=False,puff=0):
    p=spline([(s*.95,0,1.12),(s*1.35,0,.85),(s*1.62,-.05,.25)]+([(s*1.78,-.15,-.55)] if long else []),30); tube(p,lambda q:.36-(.10*q)+(puff*q**3),m,20); return p
def upper(b,kind,rnd):
    t=th(b)
    if kind=='plate':
        A=t['A'] if t['A']!='wood' else 'wood'; tr=t['trim'] if t['trim']!='leaf' else 'moss'
        o,R=body([(1.42,.42,.36),(1.28,.78,.46),(.95,1.02,.62),(.45,1.0,.68),(-.1,.84,.56),(-.45,.80,.52),(-.8,.94,.6)],M(A))
        for s in(-1,1): # chest halves
            c=[(s*.06,1.05),(s*.62,1.12),(s*.9,.72),(s*.82,.22),(s*.42,.02),(s*.06,.12)]; o=plate(c,M(t['B']),.06,.12,5,at=(0,-.68,0),bevel=.03); o.rotation_euler=(0,0,s*.22)
            for i in range(3): # shoulders
                L=[(.62-.05*i,.0),(.60-.05*i,.18),(.42-.04*i,.40),(.0,.50-.03*i)]; q=lathe(L,M(A if i%2==0 else t['B']),36); q.location=(s*(1.12+.12*i),-.02,1.0-.24*i); q.rotation_euler=(0,s*(.5+.18*i),0); e=tube([(math.cos(a)*(.63-.05*i),math.sin(a)*(.63-.05*i),0) for a in [2*pi*k/48 for k in range(48)]],.045,M(tr),10,close=True); e.location=q.location; e.rotation_euler=q.rotation_euler
            [grow(t,(s*(1.25+.12*k),-.15*k,1.38-.12*k),(s*(.5+.3*k),-.2,1),.5-.05*k,rnd,k) for k in range(3)]
        for i in range(3): z=-.12-.24*i; tube(ring3(R,.60+.12*i,.05),.1,M(A if i%2 else t['B']),6,.4,close=True)
        for k in range(5): x=-.72+.36*k; plate([(x-.17,-.75),(x+.17,-.75),(x+.15,-1.35+.1*abs(k-2)),(x,-1.5+.12*abs(k-2)),(x-.15,-1.35+.1*abs(k-2))],M(A if k%2 else t['B']),.05,at=(0,-.62+.12*abs(k-2),0),bevel=.03)
        tube(ring3(R,0,.03),.08,M(tr),12,close=True); tube(ring3(R,.98,.05),.07,M(tr),12,close=True); boss((0,-.82,.62),.2,t,sides=6)
        [grow(t,(rnd.uniform(-.8,.8),-.55,rnd.uniform(-.7,-.3)),(rnd.uniform(-1,1),-1,rnd.uniform(-.5,.5)),.26,rnd,i) for i in range(5)] if t['grow'] in('ice','shell','shard','thorn') else None
        if b=='gravemaw': [tube(spline([(0,-.72,z),(s*.5,-.72,z+.08),(s*.95,-.35,z-.02)],20),lambda q:.075,M('bone'),10) for s in(-1,1) for z in(.45,.2,-.05,-.3)]
        if b=='nettle': vine([(-.9,-.6,-.7),(-.3,-.85,0),(.3,-.88,.6),(1.0,-.5,1.3)],t,.06,rnd,9)
    if kind=='leather':
        m=M(t['lea']); o,R=body([(1.4,.44,.36),(1.25,.80,.44),(.9,.98,.56),(.35,.90,.58),(-.2,.80,.52),(-.55,.86,.56),(-1.1,1.05,.68),(-1.6,1.18,.76)],m,.05,9)
        for s in(-1,1):
            p=sleeve(s,t,m,True); band(p[-3],p[-1]-p[-4],.32,t['trim'] if t['trim'] not in('leaf',) else 'moss',.07); band(p[-9],p[-8]-p[-9],.33,t['B'],.03); band(p[-12],p[-11]-p[-12],.335,t['B'],.03)
            tube(spline([(s*.12,-.42,1.3),(s*.16,-.64,.8),(s*.10,-.66,0),(s*.14,-.62,-.6),(s*.26,-.82,-1.62)],40),.06,M(t['trim'] if t['trim']!='leaf' else 'moss'),10,.5)
            q=lathe([(.56,0),(.54,.16),(.36,.36),(0,.44)],M(t['B'] if t['grow']!='fur' else 'hide'),24); q.location=(s*1.08,-.02,1.0); q.rotation_euler=(0,s*.6,0)
            [grow(t,(s*(1.2+.1*k),-.3+.15*k,1.3-.1*k),(s,-.3,.9),.34,rnd,k) for k in range(3)]
        F={'hide','whitehide'}; fur=t['lea'] in F or b in('ashka','brannoch','morvane','brothers') 
        if fur:
            fm=M('whitehide') if b=='ysolde' else M('hide')
            for i in range(130): a=rnd.uniform(0,2*pi); r=rnd.uniform(.9,1.1); at=V((math.cos(a)*.62*r,math.sin(a)*.42*r,1.34+rnd.uniform(-.1,.1))); d=V((math.cos(a),math.sin(a)*1.1,rnd.uniform(-.6,.5))); tube([at,at+d*.2,at+d*.36-V((0,0,.12))],lambda q:.055*(1-q)+.004,fm,6)
        else: lathe([(.50,-.05),(.62,.12),(.56,.34),(.48,.32),(.46,0)],M(t['lea']),32,at=(0,0,1.3))
        tube(ring3(R,.60,.05),.085,M('darkleather' if t['lea']!='darkleather' else 'leather'),6,.5,close=True); boss((0,-.66,-.32),.13,t); tube(spline([(-.95,-.3,1.0),(-.3,-.68,.4),(.4,-.66,-.1),(.86,-.35,-.4)],30),.09,M('darkleather' if t['lea']!='darkleather' else 'leather'),6,.35)
        for i in range(3): ball((-.55+.36*i,-.70,.62-.27*i),.05,M(t['B'])); 
        for i in range(4): z=.75-i*.26; tube([(-.13,-.70,z),(.13,-.70,z)],.03,M(t['B']),8)
        [ball((s*.5,-.62,-.72),.17,M(t['lea']),(1,.6,1)) for s in(-1,1)]
        if b=='nettle': vine([(-.9,-.5,-1.2),(-.3,-.8,-.4),(.4,-.8,.5),(.9,-.5,1.1)],t,.05,rnd,8)
        if b=='osric': [ball((s*.13,-.35,1.62),.05,G(t)) for s in(-1,1)]; ball((0,0,1.55),.36,M('cblack'),(1,1,1.1))
        if b=='lisbeth': [grow(t,(rnd.uniform(-.9,.9),-.6,rnd.uniform(-1.4,.9)),(0,-1,.2),.3,rnd,i) for i in range(9)]
    if kind=='cloth':
        m=M(t['clo']); o,R=body([(1.38,.40,.32),(1.22,.74,.42),(.85,.86,.5),(.3,.74,.47),(-.1,.70,.45),(-.6,.92,.6),(-1.4,1.16,.78),(-2.35,1.42,.96)],m,.10,11)
        tr=M(t['trim'] if t['trim'] not in('leaf','iron','steel') else 'gold' if b!='nettle' else 'moss')
        for s in(-1,1):
            p=spline([(s*.82,0,1.08),(s*1.2,0,.72),(s*1.5,-.08,.15),(s*1.72,-.12,-.55)],30); tube(p,lambda q:.30+.30*q**2.2,m,24,ridge=.06,ridges=7); d=(p[-1]-p[-2]).normalized(); tube([p[-1]+V((math.cos(a)*.6*d.z,math.sin(a)*.6,-math.cos(a)*.6*d.x)) for a in [2*pi*k/40 for k in range(40)]],.05,tr,10,close=True)
            tube(spline([(s*.14,-.40,1.28),(s*.2,-.52,.8),(s*.10,-.50,.1),(s*.12,-.56,-.5),(s*.24,-.98,-2.33)],40),.06,tr,10,.5)
            q=lathe([(.52,-.02),(.5,.1),(.34,.24),(0,.32)],m if b not in('ordane','voltharax') else tr,24,wave=.03,waves=8); q.location=(s*.92,-.02,1.08); q.rotation_euler=(0,s*.55,0); [grow(t,(s*(1.0+.12*k),-.25+.12*k,1.32-.1*k),(s,-.2,1),.38,rnd,k) for k in range(3)]
        plate([(-.15,.95),(.15,.95),(.13,-.2),(.24,-2.3),(-.24,-2.3),(-.13,-.2)],M(t['lea'] if b not in('ordane','ysolde','halvard') else 'cwhite'),.03,at=(0,-.60,0),bevel=.01).rotation_euler=(-.16,0,0)
        tube(ring3(R,.99,.03),.06,tr,10,close=True); tube(ring3(R,.55,.05),.09,tr,8,.5,close=True); boss((0,-.58,.02),.16,t,sides=6); lathe([(.42,-.05),(.6,.14),(.62,.42),(.54,.42),(.4,.05)],m,32,at=(0,.05,1.3),wave=.04,waves=2); [tube(spline([(s*.12,-.6,0),(s*.28,-.75,-.5),(s*.2,-.9,-1.1)],16),.035,tr,8) for s in(-1,1)]; [crystal((s*.2,-.9,-1.08),(0,0,-1),.24,.06,G(t),5,1,.6) for s in(-1,1)]
        if b=='nettle': vine([(-.9,-.6,-1.6),(-.4,-.85,-.7),(.2,-.7,.1),(.8,-.4,1.1)],t,.045,rnd,10)
    lit(t,(4,0,-20),(5.2 if kind!='cloth' else 6.0)+(.35 if b=='brothers' else 0),(0,-1.6,.5),12,(-.05 if kind!='cloth' else -.42)+(.12 if b=='brothers' else 0))
# ------------------------------------------------------------------ boots
# height, front, back, half the width: the foot is one piece with the shaft
FOOT=[(-1.62,-1.30,.40,.37),(-1.50,-1.36,.43,.40),(-1.38,-1.31,.43,.405),(-1.26,-1.14,.42,.39),(-1.12,-.90,.41,.37),(-.96,-.68,.39,.35),(-.78,-.52,.38,.335),(-.55,-.42,.38,.33),(-.2,-.41,.43,.37),(.25,-.45,.50,.43),(.65,-.48,.53,.46),(1.05,-.49,.50,.47),(1.3,-.50,.49,.48)]
def along(z,k):
    """front, back or width at this height, without corners"""
    F=FOOT; z=max(F[0][0],min(F[-1][0],z)); i=max(j for j in range(len(F)-1) if F[j][0]<=z); g=lambda j:F[max(0,min(len(F)-1,j))]; q=(z-g(i)[0])/(g(i+1)[0]-g(i)[0])
    m0=(g(i+1)[k]-g(i-1)[k])/(g(i+1)[0]-g(i-1)[0]) if i else 0; m1=(g(i+2)[k]-g(i)[k])/(g(i+2)[0]-g(i)[0]); h=g(i+1)[0]-g(i)[0]
    return g(i)[k]*(2*q**3-3*q*q+1)+g(i+1)[k]*(3*q*q-2*q**3)+h*(m0*(q**3-2*q*q+q)+m1*(q**3-q*q))
def skin(z,a,out=0.,side=1):
    """on the leather at this height. a: 0 is the toe, pi the heel"""
    f,k,w=along(z,1)-out,along(z,2)+out,along(z,3)+out; long=max(0,min(1,(-f-.55)/.6)); c,s=math.cos(a),math.sin(a); mid=k-w*1.02*(1-long*.12)
    y=mid+(k-mid)*-c if c<0 else mid+(f-mid)*c; ww=w*(1-.20*long*max(0,-c)-.06*long*max(0,c)**2)
    x=ww*math.copysign(abs(s)**(1-.22*long),s)+side*-.10*long*max(0,c)**2
    return V((x,y,z+.09*min(0,y+.1)))
def sheath(z0,z1,m,out=.0,a0=0,a1=2*pi,nz=60,na=72,thick=0.,bevel=0.,side=1,wave=None,top=None):
    """a piece laid on the boot: all around, or from one angle to another. top(q): how much higher or lower its edge is"""
    whole=abs(a1-a0-2*pi)<1e-6; v=[];f=[]; n=na if whole else na+1
    for i in range(nz+1):
        for k in range(n):
            q=k/na; hi=z1+(top(q) if top else 0); z=z0+(hi-z0)*i/nz; a=a0+(a1-a0)*q; v.append(skin(z,a,out+(wave(z,a) if wave else 0),side))
    for i in range(nz):
        for k in range(na): f.append((i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k))
    o=obj('sheath',v,f,m)
    if thick: q=o.modifiers.new('s','SOLIDIFY'); q.thickness=thick; q.offset=1
    if bevel: q=o.modifiers.new('b','BEVEL'); q.width=bevel; q.segments=3; q.limit_method='ANGLE'
    return o
def buckle(at,way,r,m):
    n=V(way).normalized(); u=V((0,0,1)); u=(u-n*u.dot(n)).normalized(); s=u.cross(n); c=V(at); w=[c+s*x*r*1.0+u*z*r for x,z in((-1,-.85),(1,-.85),(1,.85),(-1,.85))]; P=[]
    for i in range(4): p,q=w[i],w[(i+1)%4]; P+=[p.lerp(q,k/8) for k in range(8)]
    tube(P,r*.17,M(m),8,close=True); tube([c-s*r*.9,c+s*r*.9],r*.12,M(m),8)
def boots(t,b,kind,small=0):
    metal={'ember':'iron','stormy':'steel','soulful':'iron','moss':'leaf'}; A=metal.get(t['A'],t['A']); B=metal.get(t['B'],t['B']); tr={'leaf':'bronze','pearl':'steel'}.get(t['trim'],t['trim']); L=t['lea']; D='darkleather' if L!='darkleather' else 'leather'
    if A in('wood','stone','bone','verdigris','gold','red','bronze','iron','steel','blued','leaf','slate'): pass
    else: A='iron'
    for s in(1,-1):
        old=kit.ROOT; r=bpy.data.objects.new('boot',None); C.scene.collection.objects.link(r); r.parent=old; kit.ROOT=r
        folds=lambda z,a: .016*math.sin(z*17+1.2*math.cos(a+.6))*math.exp(-((z+.72)/.26)**2)*(1.1-.5*math.cos(a))+.010*math.sin(z*9+2*math.sin(a))*math.exp(-((z-.1)/.5)**2)
        sheath(-1.62,1.3,M(L),wave=folds,side=s,nz=150)
        sheath(1.0,1.29,M('darkwood'),-.05,side=s,nz=6) # dark inside
        sheath(-1.64,-1.58,M(D),.05,side=s,nz=3,thick=.02) # welt
        S=[]; F=[]; N=72 # sole and heel
        for z,o in((-1.80,.01),(-1.78,.035),(-1.64,.045),(-1.60,.03)): S+=[skin(-1.60,2*pi*k/N,o,s)+V((0,0,z+1.60)) for k in range(N)]
        for i in range(3): F+=[(i*N+k,i*N+(k+1)%N,(i+1)*N+(k+1)%N,(i+1)*N+k) for k in range(N)]
        obj('sole',S,F+[tuple(range(N))[::-1],tuple(range(3*N,4*N))],M('sole'),smooth=True)
        H=[]; K=[skin(-1.60,pi-1.32+2.64*k/30,.02,s) for k in range(31)]
        for z in(-1.94,-1.78): H+=[V((p.x*(.94 if z<-1.9 else 1),p.y*(.97 if z<-1.9 else 1),z)) for p in K]
        obj('heel',H,[(k,k+1,32+k,31+k) for k in range(30)]+[(30,0,31,61),tuple(range(31))[::-1],tuple(range(31,62))],M('sole'),bevel=.012)
        if kind=='plate':
            for i in range(5): # lames over the foot, each under the one before
                y0,y1=-1.30+.17*i,-1.30+.17*(i+1)+.07; v=[]; f=[]
                def high(y): # where the top of the foot is at this place
                    z=-1.40
                    while z<-.6 and along(z,1)<y: z+=.01
                    return z
                for q in(0,.5,1):
                    y=y0+(y1-y0)*q; wide=.44*(1-max(0,(-y-.72)/.64)**2.6)**.5 if y>-1.36 else .1; up=high(y)+.05-.03*q+.012*i; v+=[V(((wide+.014*i)*math.copysign(abs(math.cos(a))**.75,math.cos(a))-s*.10*max(0,min(1,(-y-.4)/.8)),y-.035,-1.60+(up+1.60)*abs(math.sin(a))**.8+.09*min(0,y+.1))) for a in [pi*k/32 for k in range(33)]]
                for q in range(2): f+=[(q*33+k,q*33+k+1,q*33+34+k,q*33+33+k) for k in range(32)]
                o=obj('lame',v,f,M(A)); q=o.modifiers.new('s','SOLIDIFY'); q.thickness=.035; q.offset=1; q=o.modifiers.new('b','BEVEL'); q.width=.012; q.segments=2; q.limit_method='ANGLE'
            sheath(-1.58,-1.30,M(A),.045,-1.18,1.18,12,60,.035,.012,s,top=lambda q:-.10*abs(2*q-1)**2)
            ridge=lambda z,a: .075*max(0,1-abs(a)/.5) # a keel down the shin
            sheath(-.72,.78,M(A),.05,-1.35,1.35,50,54,.045,.015,s,ridge,lambda q:.16*(1-abs(2*q-1))**1.0)
            [sheath(z,z+.075,M(tr),.092,-1.30,1.30,4,54,.02,.01,s,ridge) for z in(-.70,.62)]
            [sheath(z,z+.12,M(D),.02,1.2,2*pi-1.2,5,60,.03,.01,s) for z in(-.35,.35)]; [buckle(skin(z+.06,s*1.95,.07,s),skin(z+.06,s*1.95,.4,s)-skin(z+.06,s*1.95,0,s),.09,tr) for z in(-.35,.35)]
            sheath(.80,1.30,M(B),.07,-1.15,1.15,20,54,.045,.02,s,lambda z,a:.13*math.exp(-((z-1.06)/.17)**2-(a/.62)**2),lambda q:.16*(1-abs(2*q-1))**1.4) # knee
            [ball(skin(.70,a,.13,s),.035,M(tr),n=16) for a in(-1.12,1.12)]
        else:
            sheath(-1.58,-1.16,M(D),.012,-1.0,1.0,16,60,.02,.008,s,top=lambda q:-.16*abs(2*q-1)**2) # toe cap
            sheath(-1.58,-.82,M(D),.012,pi-.85,pi+.85,16,50,.02,.008,s,top=lambda q:-.30*abs(2*q-1)**2) # heel cap
            for i in range(6): # laces over the instep
                z=-.93+.135*i; w=.34; p,q=skin(z,-w,.03,s),skin(z+.10,w,.03,s); m=skin(z+.05,0,.065,s); tube([p.lerp(m,k/6) for k in range(7)]+[m.lerp(q,k/6) for k in range(1,7)],.022,M('whitehide' if L=='darkleather' else 'darkwood'),8)
                p,q=skin(z,w,.03,s),skin(z+.10,-w,.03,s); tube([p.lerp(m,k/6) for k in range(7)]+[m.lerp(q,k/6) for k in range(1,7)],.022,M('whitehide' if L=='darkleather' else 'darkwood'),8); [ball(skin(z,a,.02,s),.035,M(tr),n=12) for a in(-w,w)]
            for z in(.12,.52): sheath(z,z+.15,M(D),.018,nz=6,thick=.03,bevel=.01,side=s); a=s*.95; buckle(skin(z+.075,a,.07,s),skin(z+.075,a,.5,s)-skin(z+.075,a,0,s),.115,tr)
            cuff=M(t['clo'] if t['clo'] in('cwhite','cice') and t['grow'] in('ice','fur') else L); hem=lambda z,a:.05+.07*math.sin(max(0,min(1,(1.34-z)/.42))*pi*.62)+.012*math.sin(a*5+z*3)
            sheath(.86,1.30,cuff,.03,nz=24,thick=.035,bevel=.012,side=s,wave=hem,top=lambda q:.03*math.sin(q*4*pi)); tube([skin(.90,2*pi*k/72,.135,s) for k in range(72)],.018,M(D),8,close=True)
        kit.ROOT=old; r.location=(.52,-.10,0) if s==1 else (-.42,.55,.0); r.rotation_euler=(0,0,math.radians(-52 if s==1 else -64))
        if small: r.scale=(small,)*3; r.location=(s*.5,-.05,-.98); r.rotation_euler=(0,0,math.radians(14*s))
def lower(b,kind,rnd):
    t=th(b); tr=t['trim'] if t['trim'] not in('leaf',) else 'moss'
    if kind=='cloth':
        m=M(t['clo']); m2=M({'cwhite':'cblack','cice':'cblue'}.get(t['clo'],'cwhite' if b in('ordane','lisbeth') else 'cblack'))
        boots(t,b,'leather',.62)
        o,R=body([(1.0,.62,.42),(.8,.70,.48),(.3,.92,.62),(-.4,1.12,.76),(-1.05,1.3,.88)],m,.13,12,cut=0)
        tube(ring3(R,.99,.02),.05,M(tr),10,close=True); tube(ring3(R,.04,.05),.13,M(t['lea']),8,.45,close=True); tube(ring3(R,.0,.05),.04,M(tr),8,close=True); tube(ring3(R,.10,.06),.04,M(tr),8,close=True)
        plate([(-.26,.85),(.26,.85),(.30,-.9),(0,-1.3),(-.30,-.9)],M(t['lea']),.04,at=(0,-.76,0),bevel=.02).rotation_euler=(-.22,0,0); edge([(-.24,.8),(.24,.8),(.28,-.88),(0,-1.24),(-.28,-.88)],.035,tr,-.80,1).rotation_euler=(-.22,0,0); boss((0,-.66,.88),.17,t,sides=6)
        [tube(spline([(s*.35,-.62,.85),(s*.52,-.8,.3),(s*.46,-.95,-.4)],16),.035,M(tr),8) for s in(-1,1)]; [crystal((s*.46,-.95,-.38),(0,0,-1),.28,.07,G(t),5,1,.6) for s in(-1,1)]; [grow(t,(s*.72,-.2,.9),(s,-.4,.5),.36,rnd,k) for k,s in enumerate((-1,1,-1,1))]
        lit(t,(4,0,-18),5.1,(0,-1.6,.2),12,-.42); return
    boots(t,b,kind); lit(t,(7,0,0),4.75,(0,-1.8,.2),12,-.32,-.22)
# ------------------------------------------------------------------ rings
def ringy(b,i,kind,rnd,name=''):
    t=th(b); m={'brannoch':'iron','morvane':'gold','ysolde':'steel','gravemaw':'bone','voltharax':'steel','ashka':'iron','gorrum':'gold' ,'halvard':'blued','edric':'iron','ordane':'gold','osric':'iron','brothers':'bronze','nettle':'darkwood','lisbeth':'pearl','old':'iron'}[b]; g='gold' if m!='gold' else 'steel'
    if i and m!='bone': m={'brannoch':'steel','morvane':'iron','ysolde':'blued','voltharax':'gold','ashka':'leather','gorrum':'gold','halvard':'steel','edric':'blued','ordane':'steel','osric':'gold','brothers':'gold','nettle':'moss','lisbeth':'bronze'}[b]
    P=[V((math.cos(a)*1.05,0,math.sin(a)*1.05)) for a in [2*pi*k/96 for k in range(96)]]; r=.2
    if b=='nettle' : [tube([p*(1+.07*math.cos(k*.4+j*2.1))+V((0,.13*math.sin(k*.4+j*2.1),0)) for k,p in enumerate(P[:94])]+[P[0]*(1+.07*math.cos(j*2.1))+V((0,.13*math.sin(j*2.1),0))],.11,M('darkwood' if j else 'wood'),10,ridge=.1,ridges=3,twist=9) for j in range(3)]
    else: tube(P,r,M(m),24 if kind!='nut' else 6,1.55,close=True)
    if b not in('nettle',) and kind!='band':
        for y in(-.23,.23): tube([(p.x*1.10,y,p.z*1.10) for p in P],.05,M(g if m!='bone' else 'iron'),10,close=True)
    if kind=='band':
        tube([(p.x*1.17,0,p.z*1.17) for p in P],.06,M(g),12,ridge=.35,ridges=2,twist=14,close=True); [tube([(p.x*1.12,y,p.z*1.12) for p in P],.045,M(g),10,close=True) for y in(-.27,.27)]
        for k in(0,): a=pi/2+.25; c=V((math.cos(a),0,math.sin(a))); lathe([(.21,0),(.22,.07),(.18,.11)],M(g),32,'Y',at=(c.x*1.04,-.29,c.z*1.04)); gem((c.x*1.04,-.36,c.z*1.04),.165,G(t),.8,8)
        gem((0,0,1.36),.0001,G(t)); lit(t,(20,-14,-30),3.9,(0,-1.2,1),10,.05); return
    if kind in('crystal','claw','orb','signet','knocker','skull','halo','mushroom','double','stack'):
        if kind not in('knocker','halo'): lathe([(.3,-.35),(.52,-.05),(.62,.06),(.58,.14),(.46,.12)],M(g if m!='bone' else 'iron'),64 if kind!='signet' else 6,at=(0,0,1.36),wave=.05 if kind!='signet' else 0,waves=8)
        if kind=='crystal': crystal((0,0,1.4),(0,0,1),1.0,.3,M('ice:'+t['e']) if t['grow']=='ice' else M('ember') if b=='morvane' else G(t),6,2,.45); [crystal((math.cos(a)*.3,math.sin(a)*.3,1.4),(math.cos(a),math.sin(a),1.2),rnd.uniform(.35,.6),.12,G(t) if t['grow']!='ice' else M('ice:'+t['e']),6,k,.5) for k,a in enumerate([j*.9 for j in range(7)])]
        if kind in('orb','claw'):
            ball((0,0,1.62),.48,G(t) if b!='lisbeth' else M('pearl'),(1,1,.82)); 
            for k in range(6): a=pi/3*k+.3; c=V((math.cos(a),math.sin(a),0)); tube(spline([c*.56+V((0,0,1.38)),c*.64+V((0,0,1.62)),c*.46+V((0,0,1.92)),c*.28+V((0,0,2.0))],22),lambda q:.085*(1-q)+.012,M('bone' if kind=='claw' else m if m!='pearl' else 'gold'),12)
        if kind=='signet': lathe([(0,.02),(.52,.02),(.56,.12),(.5,.2),(0,.2)],M(m),6,at=(0,0,1.4)); crystal((0,0,1.52),(0,0,1),.42,.38,G(t),6,1,.55)
        if kind=='mushroom': lathe([(.12,-.1),(.16,.3),(.2,.45)],M('bone'),20,at=(0,0,1.45)); lathe([(.2,.42),(.62,.36),(.66,.44),(.52,.72),(.22,.90),(0,.94)],M('red'),36,at=(0,0,1.45)); [ball((math.cos(a)*q,math.sin(a)*q,1.45+z),.075,M('pearl'),(1,1,.6)) for a,q,z in((-1.6,.45,.76),(-2.4,.52,.68),(-.7,.5,.7),(-1.2,.2,.90),(-2.1,.24,.90),(-1.7,.6,.56),(.5,.4,.82),(-.2,.56,.6))]
        if kind=='skull': ball((0,-.05,1.72),.42,M('bone'),(1,.95,.95)); ball((0,-.2,1.42),.25,M('bone')); [ball((s*.17,-.40,1.70),.12,M('iron')) for s in(-1,1)]; [ball((s*.17,-.48,1.70),.05,G(t)) for s in(-1,1)]
        if kind=='double': [ball((s*.34,0,1.6),.3,G(t) if s>0 else M('pearl'),(1,1,.85)) for s in(-1,1)]; [tube(spline([(s*.1,-.3,1.4),(s*.62,-.34,1.5),(s*.4,-.2,1.95)],16),lambda q:.06*(1-q)+.01,M(g),10) for s in(-1,1)]
        if kind=='halo': tube([(math.cos(a)*.62,math.sin(a)*.62,1.78+.42*math.sin(a)) for a in [2*pi*k/60 for k in range(60)]],.05,mat('halo',rgb('ffe8a0'),.5,.2,None,None,0,4,rgb(t['e']),2.2),12,close=True); [tube([(math.cos(a)*.3,math.sin(a)*.3,1.2),(math.cos(a)*.6,math.sin(a)*.6,1.72)],.03,M(g),8) for a in(.3,2.4,4.5)]; ball((0,0,1.42),.2,G(t))
        if kind=='knocker': ball((0,-.1,1.35),.5,M('bronze'),(1,.7,1)); [ball((s*.17,-.42,1.48),.07,G(t)) for s in(-1,1)]; ball((0,-.46,1.24),.17,M('bronze')); [tube(spline([(s*.2,-.1,1.7),(s*.55,-.1,1.95),(s*.75,-.1,1.7)],14),lambda q:.1*(1-q)+.01,M('bronze'),10) for s in(-1,1)]; tube([(math.cos(a)*.34,-.55,math.sin(a)*.34+.93) for a in [2*pi*k/40 for k in range(40)]],.055,M('iron'),12,close=True)
        if kind=='stack': [crystal((math.cos(a)*.18,math.sin(a)*.18,1.42),(math.cos(a)*.5,math.sin(a)*.5,1),.4+.08*k,.13,M('gold' if k%2 else 'stone'),5,k,.4) for k,a in enumerate([j*1.05 for j in range(6)])]; gem((0,-.35,1.5),.14,G(t))
    for s in(-1,1):
        for k in range(3): a=pi/2+s*(.55+k*.24); gem((math.cos(a)*1.2,-.33,math.sin(a)*1.2),.1-.018*k,G(t),.7,6) if b!='nettle' else leaf((math.cos(a)*1.15,-.25,math.sin(a)*1.15),(math.cos(a),-.3,math.sin(a)+.4),.4,t)
        if b!='nettle': tube(spline([(s*.5,-.3,1.3),(s*.85,-.34,1.12),(s*1.12,-.33,.62),(s*1.2,-.3,.1),(s*1.05,-.3,-.05),(s*1.0,-.3,.12)],40),lambda q:.055*(1-q*.7),M(g if m!='bone' else 'iron'),10)
        [grow(t,(math.cos(a)*1.22,0,math.sin(a)*1.22),(math.cos(a),-.1,math.sin(a)),.28,rnd,k) for k,a in enumerate((pi/2+s*.62,pi/2+s*.95))]
    lit(t,(22,-16,-30),5.0 if kind in('mushroom','crystal','halo') else 4.7,(0,-1.0,1.5),14,.42 if kind in('mushroom','crystal','halo') else .32)
# ------------------------------------------------------------------ trinkets
def chainup(m='gold',z=1.25,x=.12):
    for s in(-1,1):
        p=spline([(s*x,.05,z),(s*.32,.1,z+.35),(s*.75,.2,z+.75),(s*1.3,.3,z+1.25)],80); L=[p[0]]
        for q in p:
            if (q-L[-1]).length>.17: L.append(q)
        for i in range(len(L)-1): c=(L[i]+L[i+1])/2; d=(L[i+1]-L[i]).normalized(); u=V((0,1,0)) if i%2 else d.cross(V((0,1,0))).normalized(); tube([c+d*math.cos(a)*.13+u*math.sin(a)*.07 for a in [2*pi*k/20 for k in range(20)]],.026,M(m),8,close=True,up=d.cross(u))
def frame(t,r=1.0,m=None,stone=None):
    m=m or t['trim']; m='gold' if m in('leaf','bone') else m
    lathe([(0,-.2),(r,-.18),(r*1.12,-.05),(r*1.12,.1),(r*1.02,.2),(r*.93,.16),(r*.92,.05),(0,.02)],M(m),96,'Y',at=(0,0,-.2)); tube([(math.cos(a)*r*1.13,-.03,math.sin(a)*r*1.13-.2) for a in [2*pi*i/120 for i in range(120)]],.07,M('iron'),14,ridge=.3,ridges=2,twist=20,close=True)
    if stone: ball((0,-.05,-.2),r*.93,stone,(1,.42,1),96)
def heart(m,z=1.3,at=(0,0,0),d=.5):
    P=[]
    for i in range(80): a=2*pi*i/80; P.append((.075*z*16*math.sin(a)**3/1.1,.075*z*(13*math.cos(a)-5*math.cos(2*a)-2*math.cos(3*a)-math.cos(4*a))/1.1))
    plate(P,m,.35,d,14,at=at,bevel=.0); return P
def bottle(t,out,liq,top=.18,metal='gold'):
    pr=[(p.x,p.z) for p in spline([(r,0,z) for r,z in out],70)]; lathe(pr,M('glass'),96); inn=[(max(0,r-.07),z+(.07 if z<out[0][1]+.1 else 0)) for r,z in pr if z<top]; inn+=[(0,inn[-1][1])]; lathe(inn,liq,96)
    z=out[-1][1]; r=out[-1][0]; lathe([(r,z-.1),(r+.1,z-.08),(r+.12,z),(r+.08,z+.07),(r,z+.07)],M(metal)); lathe([(0,z-.05),(r-.03,z-.05),(r,z+.32),(r-.05,z+.37),(0,z+.37)],M('cork'),32)
def trinket(b,name,rnd):
    t=th(b); w,turn,cz=4.7,(6,0,-18),0
    if name=='Last Nail of the Gate':
        tube(spline([(.05,0,-2.0),(0,0,-1.0),(.03,0,.4),(0,0,1.3)],30),lambda q:.02+.2*q,M('iron'),4,1); lathe([(0,1.62),(.3,1.6),(.52,1.4),(.5,1.25),(.2,1.22)],M('iron'),6); [band((0,0,z),(0,0,1),r,'bronze',.05,1) for z,r in((.95,.29),(.5,.25))]; tube(spline([(-.3,-.25,.7),(.3,-.3,.3),(-.25,-.3,-.1),(.2,-.25,-.5)],40),.05,M('leather'),10); crystal((-.25,-.3,-.1),(-.4,-.3,-1),.4,.1,G(t),5,1,.5); turn=(6,34,-16)
    elif name=="Brannoch's Lost Voice":
        p=spline([(1.5,0,1.0),(1.1,0,.1),(.3,0,-.6),(-.7,0,-.75),(-1.5,0,-.2),(-1.75,0,.45)],70); tube(p,lambda q:.62*(1-q)**1.1+.09,M('bone'),24,ridge=.03,ridges=6); [band(p[int(u*69)],p[int(u*69)+1]-p[int(u*69)],.62*(1-u)**1.1+.13,'gold',.07,1) for u in(.03,.3,.55,.8,.97)]; tube([p[0]+V((math.cos(a)*.66*.75,math.sin(a)*.66,-math.cos(a)*.3)) for a in [2*pi*k/40 for k in range(40)]],.06,M('gold'),12,close=True); ball(p[0]+V((.05,0,.1)),.42,G(t),(1,1,.5)); tube(spline([p[8]+V((0,-.4,0)),(0,-.4,.9),(-.9,-.3,1.1),p[62]+V((0,-.1,.1))],50),.05,M('leather'),10,ridge=.2,ridges=3,twist=14); cz=.1
    elif name=='Still-Warm Cinder': crystal((0,0,-1.2),(0,0,1),2.3,.95,M('ember'),7,3,.4); [crystal((math.cos(a)*.55,math.sin(a)*.5,-1.0),(math.cos(a),math.sin(a),.9),rnd.uniform(.8,1.4),.38,M('ember'),6,k,.4) for k,a in enumerate([j*1.05 for j in range(6)])]; lathe([(.7,-.3),(1.05,-.1),(1.1,.1),(.98,.12),(.7,-.1)],M('iron'),8,at=(0,0,-1.1)); [tube(spline([(math.cos(a)*1.02,math.sin(a)*1.02,-1.1),(math.cos(a)*1.25,math.sin(a)*1.25,-.5),(math.cos(a)*.95,math.sin(a)*.95,.0)],16),lambda q:.1*(1-q)+.012,M('iron'),10) for a in [j*pi/3+.2 for j in range(6)]]; cz=-.1
    elif name=='Ember of Second Chances': frame(t,1.0,'gold'); ball((0,-.1,-.2),.86,M('ember'),(1,.6,1),96); [tube(spline([(math.cos(a)*1.0,-.15,math.sin(a)*1.0-.2),(math.cos(a+.5)*.8,-.6,math.sin(a+.5)*.8-.2),(math.cos(a+.9)*.4,-.72,math.sin(a+.9)*.4-.2)],20),lambda q:.09*(1-q)+.015,M('gold'),10) for a in [2*pi*k/6 for k in range(6)]]; [grow(t,(math.cos(a)*1.1,0,math.sin(a)*1.1-.2),(math.cos(a),0,math.sin(a)),.42,rnd,k) for k,a in enumerate([2*pi*k/8+.3 for k in range(8)])]; chainup('gold',1.1); w=4.9; cz=.2
    elif name in('Tear That Never Thawed','Pearl She Cried'):
        pr=[(0,-1.25),(.5,-1.15),(.86,-.75),(.92,-.35),(.7,.25),(.36,.85),(.1,1.35),(0,1.5)]; lathe([(p.x,p.z) for p in spline([(r,0,z) for r,z in pr],50)],M('ice:'+t['e']),72); [crystal((math.cos(a)*.5,math.sin(a)*.5,-1.1),(math.cos(a),math.sin(a)-.2,rnd.uniform(-.3,.5)),rnd.uniform(.5,.9),.14,M('ice:'+t['e']),6,k) for k,a in enumerate([j*.63 for j in range(10)])]; [tube(spline([(s*.05,-.1,1.5),(s*.6,-.45,.75),(s*.95,-.5,-.2),(s*.55,-.75,-.9)],40),lambda q:.07*(1-q*.6),M('steel'),10) for s in(-1,1)]; ball((0,0,1.5),.16,M('steel')); boss((0,-.95,-.55),.14,t); cz=.1
    elif name=='Whisper of the Hymn': [plate([(x0,-1.3),(x0+.26,-1.3),(x0+.26,h),(x0+.13,h+.18),(x0,h)],M('steel' if k%2 else 'blued'),.28,at=(0,-.14,0),bevel=.05) for k,(x0,h) in enumerate(zip([-.98+.28*i for i in range(7)],(1.3,1.05,.8,.58,.38,.2,.05)))]; [tube([(-1.05,-.2,z),(.98,-.2,z)],.07,M('gold'),6) for z in(-.35,-.9)]; [crystal((-.85+.28*i,-.0,h+.1),(rnd.uniform(-.3,.3),0,1),.45,.09,M('ice:'+t['e']),6,i) for i,h in enumerate((1.3,1.05,.8,.58,.38,.2,.05))]; gem((0,-.3,-.62),.16,G(t)); turn=(6,14,-20)
    elif name=='Finger Bone, Still Pointing':
        Z=[(-1.9,-1.0,.27),(-.9,.05,.24),(.15,.9,.21),(1.0,1.75,.17)]
        for a,c,r in Z: tube(spline([(0,0,a),(0,0,(a+c)/2),(0,0,c)],24),lambda q,r=r:r*(.72+.5*(2*q-1)**4) if c<1.7 else r*(1.15-q),M('bone'),16)
        band((0,0,-.45),(0,0,1),.27,'iron',.09,1); boss((0,-.24,-.45),.12,t); tube(spline([(-.25,-.1,-1.5),(.3,-.25,-1.2),(-.3,-.25,-.95),(.28,-.2,-.75)],40),.04,M('leather'),8); [grow(t,(math.cos(a)*.2,math.sin(a)*.2,-1.7),(math.cos(a),math.sin(a),-.4),.35,rnd,k) for k,a in enumerate((.3,1.6,2.9,4.1,5.2))]; turn=(6,36,-14)
    elif name=='Borrowed Heartbeat':
        heart(M('red'),1.35,(0,-.1,-.1),.6); g=mat('v',rgb('ff3a30'),0,.3,None,None,0,4,rgb('ff2018'),1.4); [tube(spline([(0,-.72,.55),(s*.35,-.7,.2),(s*.3,-.6,-.4),(s*.65,-.4,-.25)],20),lambda q:.05*(1-q)+.012,g,8) for s in(-1,1)]; [tube(spline([(s*.25,0,.9),(s*.35,.05,1.35),(s*.75,0,1.65)],20),.17-.03*s,M('red'),14) for s in(-1,1)]; [tube(spline([(s*1.2,-.1,.9),(s*.75,-.75,.1),(0,-.55,-1.25)],20),.075,M('iron'),8,.6) for s in(-1,1)]; tube([(-1.35,-.25,.35),(-.6,-.72,.42),(0,-.80,.40),(.6,-.72,.42),(1.35,-.25,.35)],.08,M('iron'),8,.6); [ball((x,y,z),.07,M('bone')) for x,y,z in((0,-.86,.4),(-.62,-.8,.41),(.62,-.8,.41))]; cz=.1
    elif name=='Bottled Lightning':
        bottle(t,[(0,-1.3),(.55,-1.28),(.72,-1.0),(.72,.3),(.5,.65),(.32,.85),(.32,1.1)],mat('sky',rgb('2a3aa0'),0,.1,None,rgb('0a0e38'),.05,2,rgb('2030ff'),.15,.5),-.5,'gold'); g=mat('zap',rgb('d8e4ff'),0,.3,None,None,0,4,rgb('7090ff'),5); 
        for k in range(4): 
            x,z=0,.75; P=[(0,-.05,z)]; 
            while z>-1.05: z-=.24; x=max(-.5,min(.5,x+rnd.uniform(-.34,.34))); P.append((x,-.1+rnd.uniform(-.25,.2),z))
            tube(P,.022,g,6)
        [lathe([(r,z-.05),(r+.09,z-.04),(r+.09,z+.04),(r,z+.05)],M('gold')) for z,r in((-1.05,.72),(.2,.72))]; [tube([(math.cos(a)*.78,math.sin(a)*.78,-1.05),(math.cos(a)*.78,math.sin(a)*.78,.2)],.04,M('gold'),8) for a in(.4,1.97,3.54,5.11)]; turn=(8,12,0)
    elif name=='Eye of the Storm':
        ball((0,0,0),.72,mat('eye',rgb('3a54d8'),0,.05,None,rgb('0a1040'),.05,3,rgb('4060ff'),.45,.2)); ball((0,-.58,0),.30,mat('pup',rgb('080818'),0,.05),(1,.4,1)); tube([(math.cos(a)*.33,-.65,math.sin(a)*.33) for a in [2*pi*k/50 for k in range(50)]],.04,mat('iris',rgb('e0e8ff'),0,.2,None,None,0,4,rgb('90a8ff'),3),8,close=True)
        for k in range(3): r=1.0+.22*k; o=tube([(math.cos(a)*r,0,math.sin(a)*r) for a in [2*pi*j/90 for j in range(90)]],.06,M('gold' if k%2 else 'steel'),10,1.6,close=True); o.rotation_euler=(.5+.6*k,.4*k,.3-.7*k)
        [grow(t,(math.cos(a)*1.0,0,math.sin(a)*1.0),(math.cos(a),0,math.sin(a)),.5,rnd,k) for k,a in enumerate([2*pi*k/6 for k in range(6)])]; w=4.3
    elif name=='Tooth, Lent by Dorn': frame(t,1.0,'gold',mat('amber2',rgb('d0481a'),0,.12,None,rgb('6a1404'),.04,2.5)); tube(spline([(-.34,-.42,.28),(-.22,-.50,-.1),(.08,-.50,-.5),(.42,-.36,-.86)],40),lambda q:.24*(1-q)**.75+.012,M('bone'),24,.8); band((-.32,-.42,.24),(-.25,.05,1),.26,'gold',.07,.8); boss((0,-.12,1.02),.12,t,sides=8); chainup('gold',1.15); w=4.9; cz=.2
    elif name=='Paw Print in Amber': frame(t,1.0,'gold',mat('amber',rgb('ff8a14'),0,.05,None,rgb('7a2400'),.04,2.5,rgb('ff5a00'),.16,.8,1.5)); m=mat('paw',rgb('3a1804'),0,.5,rgb('8a4a18'),None,.4,8); ball((0,-.42,-.48),.34,m,(1.1,.3,.85)); [ball((x,-.42+.05*abs(x),z),r,m,(.8,.35,1.15)) for x,z,r in((-.46,-.08,.15),(-.17,.16,.17),(.17,.16,.17),(.46,-.08,.15))]; [crystal((x,-.45,z+.15),(x*.3,-.1,1),.2,.05,m,4,1,.9) for x,z in((-.46,.0),(-.17,.26),(.17,.26),(.46,.0))]; chainup('iron',1.1); w=4.9; cz=.2
    elif name=='First Howl':
        lathe([(0,-1.5),(.24,-1.42),(.4,-1.0),(.62,-.4),(.55,.2),(.3,.55),(.34,.9),(.24,1.1)],M('bone'),40,wave=.02,waves=6); [ball((0,-.62+.12*abs(z+.4),z),.09,M('iron'),(1,.5,1)) for z in(.1,-.3,-.7)]; [band((0,0,z),(0,0,1),r,'iron',.05,1) for z,r in((.55,.36),(-1.1,.42))]; 
        for s in(-1,1): tube(spline([(s*.1,0,1.0),(s*.5,-.05,1.3),(s*.55,0,1.8)],16),lambda q:.13*(1-q)+.01,M('hide'),8)
        g=mat('moon',rgb('dfe6ff'),0,.3,None,rgb('8090d8'),.3,3,rgb('6f8cff'),1.2); tube([(math.cos(a)*1.25,.3,math.sin(a)*1.25+.1) for a in [.2+4.3*k/60 for k in range(61)]],lambda q:.16*math.sin(q*pi)**.8+.006,g,14); [grow(t,(rnd.uniform(-.3,.3),-.1,-1.2),(rnd.uniform(-1,1),-.4,-1),.6,rnd,i) for i in range(6)]; turn=(6,16,-14)
    elif name=='Pebble That Said No': crystal((0,0,-1.15),(0,0,1),2.2,1.05,M('stone'),7,11,.35,.8); g=mat('rune',rgb('ffd080'),0,.4,None,None,0,4,rgb('ff9a20'),3); [tube(P,.045,g,8) for P in([(-.35,-.98,.35),(-.35,-1.02,-.45)],[(-.35,-.98,.35),(.3,-1.0,-.45)],[(.3,-.98,.35),(.3,-1.02,-.45)])]; tube([(math.cos(a)*1.12,math.sin(a)*.95,.05+.25*math.cos(a)) for a in [2*pi*k/70 for k in range(70)]],.07,M('iron'),8,close=True); [grow(t,(math.cos(a)*.8,math.sin(a)*.7,-1.0),(math.cos(a),math.sin(a),.2),.5,rnd,k) for k,a in enumerate([j*.9 for j in range(7)])]
    elif name=="Gorrum's Second Breakfast":
        lathe([(0,-1.0),(.55,-.98),(.95,-.55),(1.2,-.02),(1.28,0),(1.24,.08),(1.1,.05),(.8,-.45),(0,-.7)],M('stone'),40,wave=.02,waves=7); [tube(ring,.05,M('gold'),10,close=True) for ring in([(math.cos(a)*1.22,math.sin(a)*1.22,-.05) for a in [2*pi*k/60 for k in range(60)]],)]
        for i in range(16): a=rnd.uniform(0,2*pi); r=rnd.uniform(0,.75); crystal((math.cos(a)*r,math.sin(a)*r,-.25),(rnd.uniform(-.6,.6),rnd.uniform(-.6,.3),1),rnd.uniform(.4,.75),rnd.uniform(.18,.3),M(rnd.choice(('stone','gold','slate'))) if i%3 else G(t),6,i,.35)
        tube(spline([(.5,-.2,-.1),(.9,-.4,.7),(1.25,-.5,1.35)],20),.055,M('wood'),10); ball((1.28,-.5,1.4),.12,M('wood')); turn=(20,0,-14); cz=.15
    elif name=='Four Hundredth Coin': # a hole through it, on a cord
        lathe([(0,-.12),(1.18,-.12),(1.28,-.16),(1.38,-.1),(1.38,.1),(1.28,.16),(1.18,.12),(0,.12)],M('bronze'),96,'Y'); lathe([(0,-.135),(1.16,-.135),(1.16,-.10),(0,-.10)],M('gold'),96,'Y'); [ball((math.cos(a)*1.27,-.15,math.sin(a)*1.27),.045,M('bronze'),n=12) for a in [2*pi*k/36 for k in range(36)]]
        lathe([(0,.0),(.10,0),(.17,.04),(.2,.0)],M('iron'),24,'Y',at=(0,-.14,.93)); ball((0,-.15,.93),.11,M('darkleather'),(1,.4,1))
        for s in(-1,1): o=plate([(-.075,-.72),(.075,-.72),(.075,.42),(0,.62),(-.075,.42)],M('iron'),.09,at=(0,-.22,-.10),bevel=.03); o.rotation_euler=(0,s*math.radians(38),0); q=tube([(-.2,-.27,-.42),(.2,-.27,-.42)],.055,M('iron'),8); q.rotation_euler=(0,s*math.radians(38),0); q.location=(0,0,-.10)
        [tube(spline([(s*.06,-.2,1.0),(s*.18,-.1,1.45),(s*.55,.1,1.75),(s*1.15,.2,2.25)],24),.05,M('leather'),8,ridge=.2,ridges=3,twist=12) for s in(-1,1)]
        for i,a in enumerate((3.5,3.9,4.25,5.6,5.95)): crystal((math.cos(a)*1.25,-.05,math.sin(a)*1.25),(math.cos(a),-.35,math.sin(a)+.5),rnd.uniform(.4,.75),.15,M('ice:'+t['e']),6,i,.6)
        turn=(8,0,-24); cz=.15; w=4.6
    elif name=='Whistle for Drowned Men':
        lathe([(0,-.42),(.78,-.42),(.86,-.36),(.86,.36),(.78,.42),(0,.42)],M('steel'),72,'Y',at=(.45,0,-.35)); [tube([(.45+math.cos(a)*.80,y,-.35+math.sin(a)*.80) for a in [2*pi*k/72 for k in range(72)]],.05,M('bronze'),10,close=True) for y in(-.42,.42)]
        plate([(-1.75,.42),(.45,.52),(.45,.0),(-1.75,.02)],M('steel'),.74,at=(0,-.37,0),bevel=.06); plate([(-1.82,.47),(-1.42,.49),(-1.42,-.03),(-1.82,-.03)],M('bronze'),.86,at=(0,-.43,0),bevel=.05); plate([(-.62,.60),(-.18,.60),(-.36,.30),(-.62,.30)],M('sole'),.62,at=(0,-.31,0),bevel=.01) # where the air comes out
        lathe([(0,-.05),(.42,-.05),(.5,.0),(.42,.02)],M('blued'),48,'Y',at=(.45,-.43,-.35)); boss((.45,-.46,-.35),.2,t,sides=6); tube([(1.52+math.cos(a)*.24,0,-.2+math.sin(a)*.24) for a in [2*pi*k/30 for k in range(30)]],.055,M('bronze'),10,close=True)
        tube(spline([(1.62,-.03,-.4),(1.75,-.1,-.95),(1.1,-.3,-1.5),(.2,-.2,-1.45),(-.6,0,-1.1),(-1.3,.1,-1.45)],50),.055,M('leather'),8,ridge=.2,ridges=3,twist=16)
        for i in range(7): x=-1.3+.24*i; crystal((x,-.2,.04),(rnd.uniform(-.12,.12),-.1,-1),rnd.uniform(.25,.6),.08,M('ice:'+t['e']),6,i,.8)
        turn=(14,0,-28); w=4.6
    elif name=='The Fifth Bullet':
        lathe([(0,-1.5),(.5,-1.5),(.55,-1.42),(.55,-1.32),(.46,-1.25),(.5,-1.18),(.5,.35),(.46,.5)],M('gold'),48); lathe([(.45,.4),(.47,.7),(.40,1.15),(.22,1.6),(.0,1.85)],M('steel'),48); [band((0,0,z),(0,0,1),.53,'iron',.04,1) for z in(.3,-.2,-.9)]; g=mat('rune',rgb('c8f0ff'),0,.4,None,None,0,4,rgb('40b0ff'),3); [tube(P,.035,g,8) for P in([(-.16,-.5,.12),(-.16,-.5,-.72)],[(.16,-.5,.12),(.16,-.5,-.72)],[(-.16,-.5,-.3),(.16,-.5,-.3)])]; [crystal((math.cos(a)*.45,math.sin(a)*.45,-1.2+rnd.uniform(0,.8)),(math.cos(a),math.sin(a),.6),rnd.uniform(.3,.7),.1,M('ice:'+t['e']),6,k) for k,a in enumerate([j*.7 for j in range(9)]) if not 4.2<a%6.28<5.2]; turn=(6,34,-14)
    elif name=='Frozen Heartbeat': heart(M('ice:'+t['e']),1.2,(0,-.1,-.1),.55); ball((0,-.25,.05),.32,mat('core',rgb('ff5060'),0,.2,None,None,0,3,rgb('ff2038'),2.2),(1,.6,1)); [crystal((s*rnd.uniform(.3,1.1),rnd.uniform(-.3,.1),z),(s,-.3,rnd.uniform(-.2,1)),rnd.uniform(.4,.8),.13,M('ice:'+t['e']),6,i) for i,(s,z) in enumerate((s,z) for s in(-1,1) for z in(-.6,-.1,.35,.8,.95))]; tube([(-1.3,-.2,.3),(-.6,-.68,.36),(0,-.76,.34),(.6,-.68,.36),(1.3,-.2,.3)],.07,M('gold'),8,.6); tube([(0,-.76,.34),(0,-.62,-.5),(0,-.3,-1.25)],.07,M('gold'),8,.6); boss((0,-.74,.34),.14,t)
    elif name=='Feather That Never Fell':
        p=spline([(-.25,0,-2.1),(-.05,0,-1.0),(.1,0,.2),(0,0,1.3),(-.35,0,2.0)],60); tube(p,lambda q:.06*(1-q)+.012,M('gold'),10)
        for s in(-1,1):
            for i in range(34):
                q=.25+.72*i/34; c=p[int(q*59)]; d=(p[min(59,int(q*59)+1)]-c).normalized(); n=V((d.z,0,-d.x))*s; L=.75*math.sin((q-.2)/.8*pi)**.6+.06; a=c+V((0,-.02*(i%2),0)); tube(spline([a,a+n*L*.55+d*L*.35,a+n*L*.8+d*L*.95],8),lambda u:.055*(1-u)+.006,M('pearl'),6,.35)
        band(p[14],p[15]-p[14],.11,'gold',.08,1); boss(tuple(p[14]+V((0,-.1,0))),.1,t); turn=(4,30,-14); w=5.5
    elif name=='Prayer Nobody Answered':
        o=lathe([(0,-1.35),(.62,-1.3),(.68,-1.15),(.5,-1.05),(.42,-.8),(.36,-.7)],M('gold'),6); lathe([(.32,-.72),(.36,-.2),(.33,.2),(0,.25)],mat('wax',rgb('e8dcc0'),0,.5,rgb('fff8e0'),rgb('a08c60'),.3,6),32); [tube(spline([(math.cos(a)*.3,math.sin(a)*.3,.2),(math.cos(a)*.38,math.sin(a)*.38,-.1),(math.cos(a)*.37,math.sin(a)*.37,-L)],12),lambda q:.05+.03*q,mat('wx%d'%k,rgb('e8dcc0'),0,.5,rgb('fff8e0'),rgb('a08c60')),10) for k,(a,L) in enumerate(((-1.2,.5),(-2.3,.35),(-.3,.6),(1,.5)))]; lathe([(0,.25),(.13,.36),(.17,.55),(.1,.85),(0,1.2)],mat('flame',rgb('ffd890'),0,.3,None,None,0,4,rgb('ffb030'),4),24); [tube(spline([(s*.4,0,-1.0),(s*1.0,0,-.5),(s*1.1,0,.5),(s*.6,0,1.3),(0,0,1.65)],50),.06,M('gold'),10) for s in(-1,1)]; [crystal((0,0,1.6),(0,0,1),.4,.1,M('gold'),4,1,.8)]; [grow(t,(s*x,0,z),(s*x,0,z-.2),.36,rnd,i) for i,(s,x,z) in enumerate((s,x,z) for s in(-1,1) for x,z in((1.05,-.3),(1.1,.4),(.8,1.05)))]; w=4.5; cz=.1
    elif name=='Lantern, Still Occupied':
        lathe([(0,.95),(.2,.9),(.72,.55),(.78,.42),(.6,.4),(0,.5)],M('gold'),6); lathe([(0,-1.2),(.7,-1.2),(.78,-1.05),(.72,-.92),(0,-.9)],M('gold'),6); [tube([(math.cos(a)*.64,math.sin(a)*.64,-.95),(math.cos(a)*.64,math.sin(a)*.64,.45)],.06,M('iron'),8) for a in [k*pi/3 for k in range(6)]]; lathe([(.55,-.92),(.55,.42)],M('glass'),6); g=mat('ghost',rgb('a0ffe0'),0,.3,None,rgb('30c090'),.1,3,rgb('30f0b0'),1.6); ball((0,-.02,-.02),.27,g,(1,.8,1.1)); lathe([(.24,0),(.3,-.3),(.22,-.6),(.05,-.85)],g,20,wave=.1,waves=5); [ball((s*.1,-.25,.02),.06,M('iron'),(1,.6,1.4)) for s in(-1,1)]; tube([(math.cos(a)*.32,0,math.sin(a)*.32+1.2) for a in [2*pi*k/40 for k in range(40)]],.05,M('iron'),10,close=True); turn=(8,10,14); w=4.3
    elif name=='Receipt for One Soul':
        o=[(-.85,1.35),(.8,1.42),(.86,.4),(.78,-.5),(.88,-1.3),(.3,-1.42),(-.3,-1.28),(-.86,-1.4),(-.78,-.4)]; plate(o,M('paper'),.03,.1,8,bevel=.0); [tube([(-1.02,-.05,z),(1.0,-.05,z+.03)],.14,M('paper'),16) for z in(1.42,)]; ink=mat('ink',rgb('2a1c14'),0,.7); [tube([(-.6+rnd.uniform(0,.05),-.13,z),(-.0,-.15,z+rnd.uniform(-.02,.02)),(rnd.uniform(.25,.62),-.13,z)],.018,ink,6) for z in(.95,.75,.55,.35,.15,-.05)]; lathe([(0,.14),(.3,.12),(.38,.05),(.36,0)],M('red'),24,'Y',at=(.38,-.12,-.75),wave=.06,waves=9); g=G(t); gem((.38,-.28,-.75),.16,g,.5,6); [tube(spline([(.38,-.1,-.8),(.38+s*.14,-.14,-1.25),(.38+s*.26,-.12,-1.7)],14),.06,M('red'),6,.3) for s in(-1,1)]; [grow(t,(x,-.05,z),(x,-.2,z),.4,rnd,i) for i,(x,z) in enumerate(((-.9,.9),(.9,.6),(-.85,-.6),(-.5,-1.4)))]; turn=(6,10,-20); w=4.5
    elif name=='Letter About Brannoch': plate([(-1.4,.95),(1.4,.95),(1.4,-.95),(-1.4,-.95)],M('paper'),.08,bevel=.03); plate([(-1.4,.95),(1.4,.95),(.12,-.12),(-.12,-.12)],M('paper'),.05,at=(0,-.1,0),bevel=.03); [tube([(s*1.38,-.08,-.93),(s*.15,-.10,.02)],.018,M('leather'),6) for s in(-1,1)]; lathe([(0,.16),(.3,.14),(.42,.06),(.40,0)],M('red'),24,'Y',at=(0,-.12,-.05),wave=.07,waves=8); [crystal((0,-.26,-.02),(math.cos(a),-.3,math.sin(a)),.24,.05,M('gold'),4,k,.8) for k,a in enumerate((.9,2.24,pi/2))]; [tube([(-1.43,-.06,z),(1.43,-.06,z)],.05,M('leather'),8) for z in(.35,)]; tube(spline([(.9,-.2,1.3),(.7,-.35,.3),(1.0,-.3,-.9)],20),lambda q:.05*(1-q)+.01,M('bone'),8); turn=(10,14,-18); w=4.6
    elif name=='Last Sip of the Brew': bottle(t,[(0,-1.12),(.5,-1.1),(.95,-.8),(1.08,-.42),(.95,-.02),(.6,.34),(.34,.56),(.3,.8),(.3,1.12)],G(t),-.45,'bronze'); vine([(-.9,-.6,-1.1),(-.2,-1.1,-.6),(.8,-.75,-.1),(.3,-.65,.5),(-.35,-.3,.8)],t,.055,rnd,8); [ball((rnd.uniform(-.5,.5),rnd.uniform(-.6,0),rnd.uniform(-.9,-.45)),rnd.uniform(.04,.09),M('gem:c8ff80'),n=16) for _ in range(9)]; lathe([(1.0,-.62),(1.12,-.58),(1.12,-.44),(1.0,-.4)],M('bronze')); turn=(12,14,0); w=4.6; cz=.05
    elif name=='Seed That Never Burst':
        lathe([(p.x,p.z) for p in spline([(r,0,z) for r,z in((0,-1.4),(.5,-1.15),(.86,-.5),(.88,.1),(.6,.7),(.22,1.1),(0,1.35))],50)],cracked('seed','5a4024','c09860','90ff30',4,2.2,.05),60,wave=.05,waves=8); [tube(spline([(math.cos(a)*.1,math.sin(a)*.1,-1.45),(math.cos(a)*.9,math.sin(a)*.8,-.9),(math.cos(a)*1.1,math.sin(a)*.95,-.1),(math.cos(a+.3)*.75,math.sin(a+.3)*.7,.8)],30),lambda q:.13*(1-q)+.015,M('moss'),10,ridge=.15,ridges=4,twist=2) for a in [k*pi/3+.3 for k in range(6)]]; leaf((0,0,1.25),(.7,-.2,.9),.8,t); leaf((0,0,1.25),(-.8,-.2,.6),.65,t); tube(spline([(0,0,1.2),(.05,0,1.5),(-.05,0,1.75)],10),.04,M('leaf'),8); turn=(6,16,-10)
    elif name=='Note Nobody Heard': # a small harp of a note
        g=G(t); ball((-.62,0,-1.05),.44,g,(1.15,.6,.85)); ball((.75,0,-.8),.44,g,(1.15,.6,.85)); tube([(-.2,0,-1.0),(-.2,0,1.2)],.09,M('pearl'),12); tube([(1.17,0,-.75),(1.17,0,1.45)],.09,M('pearl'),12); plate([(-.28,1.2),(1.25,1.5),(1.25,1.05),(-.28,.75)],M('pearl'),.18,at=(0,-.09,0),bevel=.05); [tube(spline([(-1.3+.2*k,.2,-1.7+.1*k),(-.5,.3-.5*k,-.2+.2*k),(.5,-.3+.3*k,.3),(1.5,.1,1.3+.2*k)],50),lambda q:.05*math.sin(q*pi)+.004,g,8) for k in range(3)]; [grow(t,(rnd.uniform(-.3,1.2),-.1,rnd.uniform(-.4,1.3)),(rnd.uniform(-1,1),-1,.3),.3,rnd,i) for i in range(6)]; turn=(5,8,-14); w=4.6
    elif name=='Bottled Encore': bottle(t,[(0,-1.2),(.8,-1.15),(1.0,-.7),(1.0,.0),(.75,.45),(.36,.7),(.32,1.1)],mat('sea',rgb('20a0a0'),0,.1,None,rgb('063038'),.05,2,rgb('10c0c8'),.4,.5),-.1,'gold'); g=mat('n',rgb('fff0b0'),0,.3,None,None,0,4,rgb('ffd060'),3); [(ball((x,-.35,z),.13,g,(1.2,.6,.9)),tube([(x+.12,-.35,z),(x+.12,-.35,z+.5)],.025,g,6),tube(spline([(x+.12,-.35,z+.5),(x+.28,-.35,z+.38),(x+.25,-.35,z+.22)],8),.03,g,6)) for x,z in((-.4,-.25),(.25,-.55),(.1,.1))]; [lathe([(r,z-.05),(r+.09,z-.04),(r+.09,z+.04),(r,z+.05)],M('gold')) for z,r in((-.75,.99),(.0,1.0))]; [grow(t,(math.cos(a)*.95,math.sin(a)*.95,-.95),(math.cos(a),math.sin(a),.3),.4,rnd,k) for k,a in enumerate((3.6,4.1,5.4,5.9,.4))]; turn=(12,12,0); w=4.5
    elif name=='Hearty Stew':
        lathe([(p.x,p.z) for p in spline([(r,0,z) for r,z in((0,-1.15),(.7,-1.02),(1.15,-.55),(1.22,-.05),(1.02,.38),(.98,.5))],50)]+[(1.14,.56),(1.14,.68),(1.0,.7),(.92,.55),(.95,.3),(0,.25)],M('iron'),80); band((0,0,-.05),(0,0,1),1.2,'bronze',.05,1)
        soup=mat('soup',rgb('a8501c'),0,.12,None,rgb('6a2a0c'),.4,4,rgb('ff7a20'),.25,coat=.5); lathe([(0,.54),(.5,.52),(.96,.47),(.9,.3)],soup,60,wave=.02,waves=5)
        carrot=mat('carrot',rgb('e8701c'),0,.4,None,rgb('a84010'),.2,6); green=mat('green',rgb('6a9a30'),0,.5,rgb('b8e060'),None,.4,8)
        for k in range(15): a=k*2.4; r=.16+.052*k; at=(math.cos(a)*r,math.sin(a)*r,.55); [lambda:ball(at,.17,carrot,(1,1,.45),20),lambda:crystal((at[0],at[1],.46),(rnd.uniform(-.5,.5),-.3,1),.26,.17,M('leather'),6,k,.7),lambda:ball(at,.10,green,n=16)][k%3]()
        tube(spline([(-.3,-.2,.5),(-.75,.1,1.25),(-1.15,.3,1.85)],20),lambda q:.05+.03*q,M('wood'),12); [tube([(s*1.2,math.sin(a)*.24,.1+math.cos(a)*.24) for a in [2*pi*k/30 for k in range(30)]],.05,M('iron'),10,close=True) for s in(-1,1)]
        [tube(spline([(math.cos(a)*.75,math.sin(a)*.75,-.9),(math.cos(a)*.95,math.sin(a)*.95,-1.25),(math.cos(a)*.9,math.sin(a)*.9,-1.5)],10),.09,M('iron'),10) for a in(-2.4,-.7,1.57)]; turn=(26,0,-14); w=4.7; cz=.3
    elif name=='Healing Potions':
        drink=mat('drink',rgb('b01014'),0,.05,None,rgb('500206'),.05,2,rgb('ff1410'),.10,.6); bottle(t,[(0,-1.2),(.5,-1.18),(.95,-.85),(1.05,-.4),(.9,.05),(.5,.42),(.3,.62),(.3,1.05)],drink,.0,'gold')
        [ball((rnd.uniform(-.6,.6),rnd.uniform(-.7,-.1),rnd.uniform(-.8,-.1)),rnd.uniform(.03,.08),M('gem:ff9080'),n=16) for _ in range(12)]; [tube(spline([(math.cos(a)*.34,math.sin(a)*.34,.62),(math.cos(a)*.98,math.sin(a)*.98,.0),(math.cos(a)*1.12,math.sin(a)*1.12,-.45),(math.cos(a)*.6,math.sin(a)*.6,-1.18)],24),.045,M('gold'),8) for a in(-.6,-2.55,1.0,2.6)]
        lathe([(1.03,-.5),(1.15,-.47),(1.15,-.35),(1.03,-.32)],M('gold')); gem((0,-1.14,-.41),.24,M('gem:ffb040'),.5,8); tube(spline([(.32,-.05,.75),(.5,-.35,.55),(.62,-.5,.1)],12),.03,M('leather'),8); plate([(-.2,.25),(.2,.25),(.2,-.25),(0,-.38),(-.2,-.25)],M('paper'),.03,at=(.66,-.66,-.1),bevel=.01); turn=(12,10,0); w=4.4; cz=.05
    elif name=='Smelling Salts':
        bottle(t,[(0,-1.15),(.95,-1.15),(1.02,-1.05),(1.02,.25),(.85,.48),(.72,.55),(.72,.72)],mat('salt',rgb('d8b8f0'),0,.35,rgb('ffffff'),rgb('9a68c8'),1.4,14,rgb('b070ff'),.25),-.05,'bronze')
        [crystal((rnd.uniform(-.6,.6),rnd.uniform(-.75,-.3),rnd.uniform(-.25,-.05)),(rnd.uniform(-.8,.8),-.4,1),rnd.uniform(.25,.5),.12,M('gem:d0a0ff'),6,k,.4) for k in range(9)]
        band((0,0,-.95),(0,0,1),1.02,'bronze',.06,1); tube([(math.cos(a)*.80,math.sin(a)*.80,.5) for a in [2*pi*k/50 for k in range(50)]],.06,M('leather'),10,close=True,ridge=.2,ridges=3,twist=20); plate([(-.42,.3),(.42,.3),(.42,-.3),(-.42,-.3)],M('paper'),.04,at=(0,-1.08,-.55),bevel=.02); tube([(-.18,-1.12,-.55),(.18,-1.12,-.55)],.035,M('darkwood'),6); tube([(0,-1.12,-.37),(0,-1.12,-.73)],.035,M('darkwood'),6); turn=(12,-8,0); w=4.4
    elif name=='A Round of Ale':
        for k in range(14): a=2*pi*k/14; plate([(-.215,-1.15),(.215,-1.15),(.195,.75),(-.195,.75)],M('wood'),.12,bevel=.035).matrix_local=Matrix.Rotation(a,4,'Z')@Matrix.Translation((0,-.94,0))
        lathe([(0,-1.12),(.9,-1.12),(.9,-1.0),(0,-1.0)],M('darkwood'),40); [lathe([(.93,z-.1),(1.04,z-.09),(1.04,z+.09),(.93,z+.1)],M('iron')) for z in(-.85,.45)]
        foam=mat('foam',rgb('fff4dc'),0,.55,rgb('ffffff'),rgb('e0b878'),.8,16); lathe([(0,.9),(.5,.88),(.84,.72),(.84,.5)],foam,40); [ball((math.cos(a:=i*2.4)*(r:=.19*math.sqrt(i)),math.sin(a)*r,.86-.25*r),rnd.uniform(.17,.27),foam,(1,1,.8),20) for i in range(20)]; tube(spline([(-.45,-.93,.8),(-.47,-1.1,.55),(-.45,-1.12,.1)],14),lambda q:.13*(1-q*.4),foam,12); ball((-.45,-1.12,.06),.1,foam,n=16)
        tube(spline([(.95,-.0,.5),(1.55,0,.45),(1.68,0,-.2),(1.45,0,-.75),(.95,0,-.8)],40),.11,M('iron'),12,.7); turn=(16,0,-22); w=4.3; cz=.05
    lit(t,turn,w,(0,-1.6,.2),13,cz)
SETS=[("brannoch",["Shield of the Broken Gate|heater|wood|planks","Battering Beam|beam","Hinge-Iron Blades|saw","Gatewatch Bow|long","Branch from the Broken Gate|claw"],["Gatekeeper's Breastplate","Doorman's Leathers","Vest of Patched Banners"],["Greaves That Held the Door","Climber's Breeches","Leggings of the Long Walk"],["Door Knocker Ring|knocker","Band of the First Watch|band"],["Last Nail of the Gate","Brannoch's Lost Voice"]),
("morvane",["Ashen Bulwark|kite|ember|ribs","Gatebreaker|hammer","Torrick's Claws|claw","Cinderstring|sharp","Smouldering Branch|twisted"],["Gate Warden's Breastplate","Sootstalker Jerkin","Scorched Vestments"],["Slagwalker Greaves","Coalrunner Leathers","Emberthread Leggings"],["Cinderwatch Signet|signet","Ring of Falling Sparks|crystal"],["Still-Warm Cinder","Ember of Second Chances"]),
("ysolde",["Frozen Aegis|round|blued|plates","Shatterline|mace","Icicles of the Queen|icicle","Winter's Reach|recurve","Staff of the Frozen Hymn|crown"],["Glacier Cuirass","Snowfox Jerkin","Robes of Shared Winter"],["Rimeforged Greaves","Thin-Ice Leathers","Snowdrift Leggings"],["Hoarfrost Band|band","Ring of the Long Night|orb"],["Tear That Never Thawed","Whisper of the Hymn"]),
("gravemaw",["Coffin-Lid Shield|coffin|darkwood|skull","Bonecrusher|hammer","Last Rites|cleaver","Sinew Bow|recurve","Femur of Command|bone"],["Ossuary Plate","Graverobber's Coat","Burial Finery"],["Gravedigger's Greaves","Quiet-Step Leathers","Mourner's Skirts"],["Bone-Button Ring|skull","Widow's Band|claw"],["Finger Bone, Still Pointing","Borrowed Heartbeat"]),
("voltharax",["Stormwall|tower|stormy|ribs","Arc Sweeper|axe","What the Sky Threw|zig","Thunderhead Bow|sharp","Conductor's Staff|fork"],["Hollow Sky Hauberk","Stormchaser Jerkin","Robes of the Hollow Storm"],["Thunderhead Greaves","Updraft Leathers","Cloudbreak Leggings"],["Halo of Quiet Thunder|halo","Static Loop|band"],["Bottled Lightning","Eye of the Storm"]),
("ashka",["Shield of the Old Alpha|round|darkwood|planks","Alpha's Jawbone|jaw","Milk Teeth|tooth","Howling Bow|horn","Moonlit Antler|horn"],["Packleader's Hauberk","Shed Winter Fur","Howler's Mantle"],["Wolfhide Greaves","Long-Chase Leathers","Leggings of the Quiet Den"],["Ring of the Runt|claw","Band Cut from a Collar|band"],["Paw Print in Amber","First Howl"]),
("gorrum",["Slab That Held|slab|stone|crackslab","Unfinished Statue's Arm|arm","Chipped Obsidian|shardblade","Quarry Longbow|long","Dowsing Branch|claw"],["Slate Breastplate","Quarryman's Jerkin","Dust-White Robes"],["Rubble Greaves","Sure-Foot Leathers","Leggings of the Deep Vein"],["Ring He Could Not Chew|stack","Band of Fool's Gold|band"],["Pebble That Said No","Gorrum's Second Breakfast"]),
("halvard",["Door of the Frozen Hall|tower|blued|door","Crown Splitter|axe","Icicles That Never Fell|icicle","Bow of the Silent Hunt|recurve","Sceptre of the Long Night|crown"],["Breastplate of the Frozen Court","Coat of the King's Hunter","Robes of First Snow"],["Glacier Greaves","Leathers of the Silent Hunt","Leggings of Black Ice"],["Ring with Your Name on It|crystal","Signet of the Last Guest|signet"],["The Fifth Bullet","Frozen Heartbeat"]),
("edric",["Shield of the Four Hundred|heater|blued|plates","Sword They Let Him Keep|sword","Ice-Chipped Blades|saw","Bow of the Far Shore|long","Standard of the Drowned|standard"],["Cuirass Full of Lake","Scout's Frozen Coat","Robes of the Field Chaplain"],["Marching Greaves","Leathers of the Rear Guard","Leggings of Thin Ice"],["Ring of the Lost Regiment|signet","Band of the Last Order|band"],["Four Hundredth Coin","Whistle for Drowned Men"]),
("ordane",["Temple Door Shield|round|gold|rays","Verdict|gavel","Candle Snuffers|snuff","Bow of the Last Vigil|recurve","Staff of the Empty Hall|orbring"],["Temple Guard's Cuirass","Pilgrim's Coat","Choir Robes for One"],["Kneeler's Greaves","Processional Leathers","Vigil Leggings"],["Halo, Slightly Bent|halo","Ring of the Closed Door|signet"],["Feather That Never Fell","Prayer Nobody Answered"]),
("osric",["Shield of the Last Guard|kite|soulful|rings","Bell Clapper|bell","Lantern Hooks|hook","Bow of the Long Goodbye|horn","Staff of the Last Hour|hourglass"],["Soulkeeper's Plate","Coat with Someone in It","Robes of the Kindly End"],["Pallbearer's Greaves","Quiet Leathers","Procession Leggings"],["Ring of Everyone He Met|skull","Band of Borrowed Breath|band"],["Lantern, Still Occupied","Receipt for One Soul"]),
("brothers",["Warchief's Wall|heater|red|plates","Older Brother's Fist|fist","Younger Brother's Knives|knife","Horn-Tipped Bow|horn","Staff of the Bad News|skull"],["Warchief's Red Plate","Hide of the Third Brother","Smoke-Cured Robes"],["Hoof-Dented Greaves","Stampede Leathers","Leggings for Standing Behind Someone"],["Ring They Fought Over|double","Band of the Other One|band"],["Tooth, Lent by Dorn","Letter About Brannoch"]),
("nettle",["Barkwall Shield|heater|wood|planks","Root That Bit Back|club","Reed-Thin Blades|thin","Willow Recurve|recurve","Staff of Slow Rot|twisted"],["Barkmail Hauberk","Mudlark's Coat","Robes of Wet Moss"],["Stilts of the Mire","Leech-Proof Leathers","Fen-Walker Leggings"],["Ring of Clinging Ivy|orb","Toadstool Signet|mushroom"],["Last Sip of the Brew","Seed That Never Burst"]),
("lisbeth",["Shipwreck Shield|round|darkwood|wheel","Anchor Splinter|anchor","Glass Fishing Knives|glassblade","Harpoon Bow|long","Staff of the Last Boat|lantern"],["Barnacle Plate","Drowned Sailor's Coat","Gown of Still Water"],["Diver's Leaden Greaves","Saltstiff Leathers","Tideline Leggings"],["Ring of the Front Row|double","Pearl She Cried|orb"],["Note Nobody Heard","Bottled Encore"]),
# what new raiders bring along: "name" and the look it has in the rules
("old",["Trusty Old Weapon shield|round|wood|planks","Trusty Old Weapon twohander|club","Trusty Old Weapon blades|knife","Trusty Old Weapon bow|long","Trusty Old Weapon staff|claw"],["Hand-Me-Down Jerkin plate_upper","Hand-Me-Down Jerkin leather_upper","Hand-Me-Down Jerkin cloth_upper"],["Patched Trousers plate_lower","Patched Trousers leather_lower","Patched Trousers cloth_lower"],["Curtain Ring|band"],[])]
ALL={}
for b,w,u,l,r,tk in SETS:
    for i,x in enumerate(w): n,*a=x.split('|'); ALL[n]=(b,('shield','two','blades','bow','staff')[i],a)
    for i,k in enumerate(('plate','leather','cloth')): ALL[u[i]]=(b,'upper',[k]); ALL[l[i]]=(b,'lower',[k])
    for i,x in enumerate(r): n,k=x.split('|'); ALL[n]=(b,'ring',[i,k])
    for n in tk: ALL[n]=(b,'trinket',[n])
ALL.update({'Hearty Stew':('stew','trinket',['Hearty Stew']),'Healing Potions':('potions','trinket',['Healing Potions']),'Smelling Salts':('salts','trinket',['Smelling Salts']),'A Round of Ale':('ale','trinket',['A Round of Ale'])})
def filed(n): return n.lower().replace(' ','_')
def make(n,out):
    b,k,a=ALL[n]; rnd=random.Random(zlib.crc32(n.encode())); reset(); MADE.clear(); s=C.scene; s.cycles.samples=SAMPLES; s.render.resolution_x=WIDE; s.render.resolution_y=WIDE*5//6
    {'shield':lambda:shield(b,*a,rnd),'two':lambda:twohander(b,*a,rnd),'blades':lambda:blades(b,*a,rnd),'bow':lambda:bow(b,*a,rnd),'staff':lambda:staff(b,*a,rnd),'upper':lambda:upper(b,*a,rnd),'lower':lambda:lower(b,*a,rnd),'ring':lambda:ringy(b,*a,rnd,n),'trinket':lambda:trinket(b,*a,rnd)}[k]()
    s.render.filepath=f'{out}/{filed(n)}.png'; s.render.image_settings.color_mode='RGBA'; bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    import time,traceback
    out=sys.argv[1]; SAMPLES=int(sys.argv[2]); WIDE=int(sys.argv[3]); os.makedirs(out,exist_ok=True); want=[n for n in ALL if (len(sys.argv)<5 or any(x==n or x==ALL[n][1] or x==ALL[n][0] for x in sys.argv[4].split(';')))]
    for n in want:
        if len(sys.argv)<5 and os.path.exists(f'{out}/{filed(n)}.png'): continue
        t=time.time()
        try: make(n,out); print('OK',n,round(time.time()-t,1),file=sys.stderr,flush=True)
        except Exception: print('BAD',n,traceback.format_exc()[-400:],file=sys.stderr,flush=True)
