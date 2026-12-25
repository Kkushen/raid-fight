R=clear(); r=random.Random(8); kit('2f86e0','b8e4ff',1.4); red=metal('red','243a5c',.85,'5f7ea8',metallic=0,wear=.4,scratch=0,scale=5,cloth=70,dents=.6)
def lerp(z,T):
    for (a,x),(b,y) in zip(T,T[1:]):
        if z<=b: t=max(0,min(1,(z-a)/(b-a))); t=t*t*(3-2*t); return x+(y-x)*t
    return T[-1][1]
W=[(-1.6,.86),(-1.0,.78),(-.2,1.0),(.45,1.12),(.90,.94),(1.2,.46),(1.5,.38)]; Q=[(-1.6,.58),(-1.0,.52),(0,.68),(.45,.74),(.95,.54),(1.2,.40),(1.5,.36)]
def torso(x,z): a=x/.95; w,d=lerp(z,W),lerp(z,Q); return V((w*math.sin(a),-d*math.cos(a)-.05*math.exp(-(x/.16)**2)*max(0,min(1,(z+1)/1.2)),z))
S=surface(torso); X=1
def skin(pos,a0,a1,z0,z1,m,nu=64,nv=40):
    bm=bmesh.new(); G=[[bm.verts.new(pos(a0+(a1-a0)*j/nu,z0+(z1-z0)*i/nv)) for j in range(nu+1)] for i in range(nv+1)]
    for i in range(nv):
        for j in range(nu): bm.faces.new((G[i][j],G[i][j+1],G[i+1][j+1],G[i+1][j]))
    return put('skin',bm,m,R,bevel=0,angle=80)
skin(torso,-.95*pi,.95*pi,-1.7,1.3,cloth)
# belly: six rows of overlapping chevrons, each with its own ridge
for i in range(6):
    z=-1.12+.165*i; plated([(0,z-.17,X),(.42,z-.03),(1.0,z+.06),(1.75,z+.08,X),(1.75,z+.27,X),(1.0,z+.26),(.42,z+.17),(0,z+.05,X),(-.42,z+.17),(-1.0,z+.26),(-1.75,z+.27,X),(-1.75,z+.08,X),(-1.0,z+.06),(-.42,z-.03)],steel if i%2 else graph,R,S,.035-.004*i,.05,gold if i in(1,3,5) else None,.013,groove=False,puff=.012)
# breast: two swept plates with a thick trim, side plates under the arms
plated([(1.0,-.18,X),(1.30,-.05),(1.9,.0,X),(1.9,.55,X),(1.35,.58),(1.12,.40)],graph,R,S,.03,.055,gold,.018,rivets=8,rm=steel,both=True)
BR=[(.05,-.12,X),(.09,.40),(.17,.94,X),(.46,1.08),(.80,.99,X),(1.02,.70),(1.27,.30,X),(1.18,-.05),(.86,-.28),(.42,-.32)]
plated(BR,steel,R,S,.085,.065,gold,.030,both=True,puff=.05)
def line(P,h,w,m,both=True):
    for s in((1,-1) if both else (1,)): roll([(p.x*s,p.z) for p in curve([(x,0,z) for x,z in P],10)],S,h,w,m,R,'line',close=False,flatk=.8,taper=lambda t:.3+.7*math.sin(pi*t)**.6)
line([(.20,.26),(.50,.12),(.84,.20),(1.10,.44)],.205,.018,steel); line([(.20,.12),(.52,-.04),(.88,.02),(1.14,.26)],.205,.018,steel)
for s in(1,-1): scroll(s*.34,.40,.44,.9 if s>0 else pi-.9,-s,S,.197,steel,R,.012,3); scroll(s*.36,.36,.30,.1 if s>0 else pi-.1,s,S,.197,steel,R,.010,1)
# keel with a bird's breastbone: bronze, opens into a setting for a sliver of ice
plated([(0,-.66,X),(.10,-.30),(.09,.10),(.20,.34),(.13,.70),(.17,.98),(0,.90),(-.17,.98),(-.13,.70),(-.20,.34),(-.09,.10),(-.10,-.30)],bronze,R,S,.13,.06,gold,.020,puff=.02)
E_=swept([(0,.12,X),(.085,.34),(.065,.56),(0,.72,X),(-.065,.56),(-.085,.34)]); bend(stack(E_,[(0,.17),(0,.215),(.025,.255)],glow('ice','1c66b0',1.1,'8fd0ff'),R,bevel=.004),S,.06); roll(E_,S,.225,.020,gold,R)
# collar: high, of feathers, as armourers in Greystone's house like it
def neck(x,z): a=x/.5; k=1+(z-1.0)*.42; return V((.53*k*math.sin(a),.05-.47*k*math.cos(a),z-.10-.17*math.cos(a)))
NK=surface(neck)
for i in range(9): x=.30+i*.145; top=1.42+.30*math.sin(min(1,i/6)*pi/2); plated([(x-.10,.98,X),(x+.10,.98,X),(x+.135,1.2),(x+.12,top,X),(x-.02,top-.10),(x-.10,1.2)],steel,R,NK,.03+.012*(i%2),.03,None,both=True,groove=False,puff=.02)
for s in(1,-1): roll([(s*x,z) for x,z in [(.24+.012*i,1.0+.0*i) for i in range(100)]],NK,.09,.032,gold,R,close=False); roll([(s*(.20+.0011*i),1.0+.0042*i) for i in range(90)],NK,.05,.024,gold,R,close=False)
# belt of leather with a buckle, cloth in front, hip plates at the sides
plated([(-1.9,-1.42,X),(1.9,-1.42,X),(1.9,-1.20,X),(-1.9,-1.20,X)],hide,R,S,.05,.05,None,groove=False,puff=.01)
for z in(-1.395,-1.225): 
    for i in range(44): x=-1.5+3*i/43; p=[(x-.022,z),(x+.022,z)]; roll(p,S,.103,.008,steel,R,'stitch',close=False)
p,nn=S(0,-1.31); turned([(.23,-.05),(.23,.10),(.20,.14),(.15,.14),(.13,.10),(.10,.10),(.08,.15),(.002,.17)],bronze,R,36,'buckle',mw=M.Translation(p+nn*.06)@nn.to_track_quat('Z','Y').to_matrix().to_4x4(),bevel=.006)
ring_=[(.215*math.cos(a),-1.31+.215*math.sin(a)) for a in [2*pi*i/48 for i in range(48)]]; roll(ring_,S,.17,.022,gold,R)
def skirt(x,z): k=1+(-1.3-z)*.26; return V((.92*k*math.sin(x),-.66*k*math.cos(x)-.012*math.sin(x*42)*max(0,min(1,(-1.4-z)*3)),z))
K=surface(skirt); bm=None
plated([(-.26,-1.38,X),(.26,-1.38,X),(.27,-2.05,X),(0,-2.32,X),(-.27,-2.05,X)],red,R,K,.0,.03,gold,.016,groove=False,puff=0)
for x0,x1,z,m,h in((.34,.80,-2.0,steel,.04),(.74,1.30,-1.84,graph,.01)): plated([(x0,-1.36,X),(x1,-1.36,X),(x1+.05,z+.25),(x1-.12,z+.02),((x0+x1)/2-.02,z-.14,X),(x0+.02,z+.10)],m,R,K,h,.05,gold,.020,rivets=0,both=True)
for s in(1,-1): scroll(s*.50,-1.52,.30,-pi/2+.5*s,-s,K,.127,steel,R,.010,2)
# shoulders: plates that fan from one pivot, over a sleeve of scales
for s_ in(1,-1):
    C=V((s_*1.03,.02,.62)); down=V((s_*.30,-.02,-1)).normalized(); q_=down.to_track_quat('Z','Y').to_matrix().to_4x4()
    sweep([C+down*t for t in(-.10,.15,.40,.66,.80)],ring2(1,32),hide,R,'sleeve',scale=lambda t:.40-.07*t,bevel=0)
    for i in range(4):
        rad=.415-.02*i; n_=15
        for k in range(n_): a=2*pi*(k+.5*(i%2))/n_; stack([(-.095,.10),(-.095,-.04),(-.06,-.10),(0,-.125),(.06,-.10),(.095,-.04),(.095,.10)],[(0,-.01),(0,.018),(.012,.028)],bronze if (k+i)%3 else graph,R,'scale',mw=M.Translation(C)@q_@M.Rotation(a,4,'Z')@at(y=-rad+.02,z=.40+.115*i,rx=-8)@M.Rotation(pi,4,'Y'),bevel=.004)
    def shell(q):
        def pos(x,z): return C+V((s_*q*1.02*math.cos(x)*math.cos(z),q*.98*math.sin(z),q*1.0*math.sin(x)*math.cos(z)))
        def f(x,z):
            p=pos(x,z); e=.01; n=(pos(x+e,z)-pos(x-e,z)).cross(pos(x,z+e)-pos(x,z-e)).normalized(); return p,(n if n.dot(p-C)>0 else -n)
        return f
    rad_=math.radians
    def lame(a0,a1,q,m,h=.03,tr=.020,rv=0,pf=.008):
        a0,a1=rad_(a0),rad_(a1); y=1.33; plated([(a0+.10,-y,X),(a0-.03,-.7),(a0-.07,0),(a0-.03,.7),(a0+.10,y,X),(a1,y,X),(a1,0),(a1,-y,X)],m,R,shell(q),h,.045,gold,tr,rivets=rv,rm=gold,groove=False,puff=pf)
    lame(-46,-12,.450,steel); lame(-24,12,.480,graph); lame(0,40,.510,steel); lame(30,132,.545,steel,.03,.030,0,.012)
    # leafwork on the cap, a ridge along its middle
    scroll(1.05,-.72,.62,1.35,1,shell(.545),.092,steel,R,.013,3); scroll(1.55,-.62,.46,.9,1,shell(.545),.092,steel,R,.011,2)
    roll([(rad_(84),-1.15+2.3*i/40) for i in range(41)],shell(.545),.095,.030,gold,R,close=False,taper=lambda t:.4+.6*math.sin(pi*t))
    turned([(.15,-.04),(.15,.05),(.125,.085),(.09,.085),(.075,.05),(.055,.05),(.045,.09),(.002,.10)],bronze,R,32,'pivot',mw=M.Translation(C+V((0,-.545,0)))@at(rx=90),bevel=.006)
    turned([(.33,.80),(.365,.82),(.365,.88),(.33,.91),(.29,.89)],bronze,R,40,'cuff',mw=M.Translation(C)@q_,bevel=.006)
studio(R,'5ab0ff',turn=(6,0,18),wide=5.5,aim=(0,0,-.32))
