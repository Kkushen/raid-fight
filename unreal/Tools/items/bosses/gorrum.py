# Gorrum's quarry: slate, granite, rusty iron, dust, a vein of gold here and there.
theme(('7c776d','c9c3b5','5f5a50'),('4f4c48','a09a8f','6a5136'),('a37b42','e2bd7c','6b4c26'),('5b5049','a4968a','6e4a30'),'5a4836','8a8272','5d4b3a','5a4632',('e8a020','ffe08a',1.2))
main=metal('main','48443b',.8,'857d6d',grime='1f1b15',metallic=0,wear=.8,scratch=.5,dents=1.6,micro=1.3,tint='453f35',scale=3); slate=metal('slate','2f3236',.6,'74777c',grime='131210',metallic=0,wear=.8,scratch=.5,dents=1.3,micro=1.3,tint='26282d',scale=3)
def slab_that_held():
    B=front(0); q=random.Random(8)
    # one slab of granite, cracked three ways, held together by iron and stubbornness
    parts=[[(-1.15,-1.55,X),(-.30,-1.78,X),(-.12,-.80,X),(-.42,-.28,X),(-1.22,-.10,X)],[(-.22,-1.80,X),(.72,-1.72,X),(1.08,-1.20,X),(1.12,-.34,X),(.30,-.16,X),(-.04,-.80,X)],[(-1.24,-.02,X),(-.38,-.20,X),(-.10,.42,X),(-.36,1.10,X),(-.58,1.72,X),(-1.10,1.42,X)],[(-.30,-.26,X),(-.06,-.70,X),(.26,-.08,X),(1.14,-.24,X),(1.20,.66,X),(.42,.52,X),(.0,.40,X)],[(-.02,.50,X),(.40,.62,X),(1.18,.76,X),(1.02,1.50,X),(.30,1.86,X),(-.48,1.76,X),(-.28,1.12,X)]]
    for i,P in enumerate(parts): plated([(x+q.uniform(-.02,.02),z,X) for x,z,_ in P],main if i%2==0 else stone,R,B,.10+.03*(i%3),.22,None,groove=False,puff=.03,sharp=3); plated([(x*.98,z*.98,X) for x,z,_ in P],slate,R,B,-.08,.18,None,groove=False,puff=0,sharp=3)
    stack([(-1.0,-1.4),(1.0,-1.4),(1.0,1.4),(-1.0,1.4)],[(0,-.05),(0,.16)],lit,R,'vein',bevel=0)
    # clamps
    for x,z,a in((-.24,-1.18,8),(-.80,-.12,90),(.60,-.28,82),(-.18,.86,-22),(.62,.60,85),(-.18,-.38,30)):
        T=at(x,-.40,z,ry=a); grp(lambda:(plated([(-.30,-.10,X),(-.18,-.10,X),(-.12,-.055,X),(.12,-.055,X),(.18,-.10,X),(.30,-.10,X),(.30,.10,X),(.18,.10,X),(.12,.055,X),(-.12,.055,X),(-.18,.10,X),(-.30,.10,X)],second,R,front(0),-.02,.07,trim2,.012,groove=False,puff=0,sharp=3),[ball_(V((u*.24,-.05,0)),.055,V((0,-1,0)),trim,R) for u in(1,-1)]),T)
    for z in(1.12,-1.36): sweep([(-1.32,-.30,z),(1.32,-.30,z)],cutbox(.20,.10,.02),second,R,'strap',up=V((0,1,0)),bevel=.012) if False else None
    q=random.Random(2); [rock(V((q.uniform(-1.1,1.1),-.40,q.uniform(-1.5,1.5))),q.uniform(.04,.09),stone,i) for i in range(16)]
    studio(R,'ffb040',turn=(4,-3,-28),wide=5.0,aim=(0,0,.02))
def unfinished_statue_s_arm():
    def one():
        # an arm of marble broken off at the elbow, the fist is the hammer
        marb=metal('marb','6f695c',.62,'b9b2a2',grime='2a251e',metallic=0,wear=.7,scratch=.4,dents=.9,micro=.9,tint='565046',scale=2.4)
        sweep(curve([(0,0,-2.3),(.02,0,-1.5),(.0,0,-.7),(0,0,.0)],12),ring2(1,28),marb,R,'arm',scale=lambda t:((.30+.20*sin(pi*(t*.9+.05))**1.5-.10*t),(.28+.16*sin(pi*(t*.9+.05))**1.5-.06*t)),bevel=0,angle=80)
        blocks_=lambda p,s,c=.07:put_box(p,s,c,marb)
        put_box((0,.02,.36),(.86,.62,.78),.16,marb)
        for i in range(4): x=-.33+.22*i; h=(.30,.34,.33,.28)[i]; put_box((x,-.36,.56-.03*abs(i-1.5)),(.205,.30,h),.07,marb); put_box((x,-.40,.26),(.20,.28,.30),.07,marb); put_box((x,-.18,.76-.03*abs(i-1.5)),(.205,.44,.20),.07,marb)
        put_box((.20,-.50,.16),(.46,.22,.20),.08,marb,20); put_box((.46,-.28,.12),(.22,.42,.24),.08,marb,-10)
        # where the sculptor stopped: rough stone and a chisel left in it, a cuff of iron
        for i in range(11): a=2*pi*i/11; rock(V((.36*cos(a),.32*sin(a),-1.55-.10*(i%3))),.20,main if i%3 else slate,i,(1,1,1.4))
        turned([(.44,-1.12),(.50,-1.08),(.50,-.92),(.44,-.88)],second,R,36,'cuff',bevel=.012); [ball_(V((.50*cos(a),.50*sin(a),-1.0)),.05,V((cos(a),sin(a),0)),trim,R) for a in [2*pi*k/10 for k in range(10)]]
        for P in([(-.2,-.3),(-.1,-.5),(-.16,-.72)],[(.12,-.15),(.2,-.42),(.08,-.62),(.14,-.8)]): line(lambda x,z:(V((x,-.36+.10*x*x,z)),V((0,-1,0))),P,-.02,.022,slate)
        haft(-4.9,-1.6,.15,oak,(-1.98,-2.16),((-4.4,-2.3),)); grp(lambda:(blocks([(0,.02,.12,.004),(.10,.05,.14,.01),(.62,.07,.09,.02)],steel),grp(lambda:turned([(.055,0),(.075,.05),(.075,.40),(.05,.46)],oak,R,16,'handle',bevel=.01),at(.60,0,0,ry=90))),at(.36,-.20,-1.45,ry=-28))
    grp(one,at(-.25,0,1.0,ry=0,rz=-14)); studio(R,'ffb040',turn=(-4,34,-16),wide=5.0,aim=(-.10,0,.02))
def put_box(p,s,c,m,ry=0): 
    bm=bmesh.new(); G=[[bm.verts.new((x,a,b)) for a,b in cutbox(s[1]*k,s[2]*k,c)] for x,k in((-s[0]/2,.72),(-s[0]/2+c*.6,1),(s[0]/2-c*.6,1),(s[0]/2,.72))]
    for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[(j+1)%8],b[(j+1)%8],b[j])) for j in range(8)]
    bm.faces.new(G[0]); bm.faces.new(G[-1]); return put('box',bm,m,R,bevel=.03,mw=at(*p,ry=ry),angle=25)
def chipped_obsidian():
    ob=metal('ob','121015',.07,'5a5468',grime='050506',metallic=0,wear=.5,scratch=.1,dents=.25,tint='221a30',scale=2)
    def one():
        q=random.Random(6); L_=2.35; bm=bmesh.new(); rows=[]
        # knapped: a leaf whose faces are flat flakes
        N=9
        for i in range(N+1): t=i/N; w=(.36*(1-t)**.7*(1+.10*(i%2)) if i<N else .0); z=-.45+L_*t; j=q.uniform(-.04,.04); rows.append([bm.verts.new((-w+j,0,z)),bm.verts.new((j*2+q.uniform(-.09,.09)*(1-t),-.15*(1-t*.75),z+q.uniform(-.04,.04))),bm.verts.new((w+j,0,z+q.uniform(-.05,.05))),bm.verts.new((j*2+q.uniform(-.09,.09)*(1-t),.15*(1-t*.75),z))] if i<N else [bm.verts.new((j+.06,0,z))])
        for a,b in zip(rows,rows[1:]):
            for k in range(4):
                c,d=a[k],a[(k+1)%4]
                if len(b)==1: bm.faces.new((c,d,b[0]))
                elif k%2: bm.faces.new((c,d,b[k])); bm.faces.new((d,b[(k+1)%4],b[k]))
                else: bm.faces.new((c,d,b[(k+1)%4])); bm.faces.new((c,b[(k+1)%4],b[k]))
        bm.faces.new(rows[0]); put('flake',bm,ob,R,bevel=.008,seg=2,smooth=False,angle=5)
        for k in range(6): roll([(2*pi*i/30,0) for i in range(30)],lambda x,_:(V((.34*cos(x)*(1-.05*k),.18*sin(x),-.62+.085*k+.05*sin(x+k))),V((cos(x),sin(x)*1.6,0)).normalized()),0,.050,hide if k%2 else hide3,R)
        turned([(.12,-.86),(.20,-.80),(.24,-.66),(.20,-.56)],stone,R,9,'guard',bevel=.03); hilt(-.80,.95,.115,hide); rock(V((0,0,-1.84)),.19,stone,3); chain([(.0,0,-2.0),(.10,0,-2.2),(.04,0,-2.42)],.035,second)
    two(one,33,.10,.22,.0); studio(R,'b9a0ff',turn=(6,0,-10),wide=5.1,aim=(0,0,.05))
def quarry_longbow():
    F=front(0)
    for s in(1,-1):
        C=limb([(.06,.20),(-.16,.90),(-.05,1.65),(.38,2.35),(.60,2.72)],s,oak,(.34,.15),(.30,.13)); q=random.Random(5)
        for t,w in((.36,.38),(.62,.32),(.86,.24)): c,v=bound(C,t,w,w*.92,second,.08,None); [ball_(c+V((0,-.44*w,0))+V((v.x*0+k*.07*v.z,0,-k*.07*v.x)),.035,V((0,-1,0)),trim,R) for k in(1,-1)]
        # plates of slate laid along the back
        for i in range(6): t=.10+.14*i; k=int(t*(len(C)-1)); d=(C[k+1]-C[k-1]).normalized(); a=math.degrees(math.atan2(d.x,d.z)); o=rock(C[k]+V((-.12+.05*i/6,0,0)),.24-.022*i,slate if i%2 else main,i+(0 if s>0 else 9),(.55,.9,1.25)); o.matrix_basis=M.Translation(o.matrix_basis.translation)@M.Rotation(rad(a),4,'Y')
        e=C[-1]; rock(e,.15,stone,7,(1,.9,1.1))
        plated([(-.30,s*.22,X),(.26,s*.22,X),(.30,s*.50),(.06,s*.86,X),(-.30,s*.62)][::s],second,R,F,.17,.06,trim2,.018,puff=.03); mark('rock',F,-.0,s*.46,.14,.26,main,trim)
    grip_(.25,.16,hide,.04); string_(.40,2.52,bone,.018); bowshot('ffb040',5.6)
def dowsing_branch():
    sweep(curve([(0,0,-5),(.05,0,-3),(-.04,0,-1.4),(.02,0,-.5),(0,0,.1)],10),ring2(1,14),oak,R,'stick',scale=lambda t:(.135+.03*sin(t*30),.135+.03*sin(t*30)),bevel=0,angle=70)
    horn([(.0,0,-.10),(-.36,0,.45),(-.86,0,1.02),(-.92,0,1.78)],.17,oak,12,.42); horn([(0,0,-.10),(.34,0,.40),(.92,0,.90),(1.04,0,1.62)],.17,oak,12,.42); horn([(-.60,0,.74),(-1.0,0,.78),(-1.22,0,1.05)],.08,oak,8,.6)
    for s,p in((1,(.98,0,1.25)),(-1,(-.93,0,1.35))): turned([(.12,-.06),(.15,-.04),(.15,.04),(.12,.06)],second,R,20,'band',mw=at(*p),bevel=.006)
    # the stone knows where: it hangs between and leans towards the vein
    chain([(-.90,0,1.33),(-.35,-.05,1.22),(.05,-.08,1.10)],.05,second); chain([(.96,0,1.22),(.45,-.05,1.20),(.05,-.08,1.10)],.05,second)
    ge=crystal('ge','e09a20',.35,.05,1.6)
    grp(lambda:(turned([(.02,-.72),(.20,-.30),(.24,-.04),(.16,.14),(.02,.20)],ge,R,6,'stone',bevel=.01,smooth=False),turned([(.10,.10),(.20,.06),(.22,-.02),(.24,-.04),(.24,-.10)],trim,R,6,'cap',bevel=.008),[horn([(.22*cos(a),.22*sin(a),-.02),(.25*cos(a),.25*sin(a),-.22),(.17*cos(a),.17*sin(a),-.42)],.035,trim,6,.6) for a in [2*pi*(k+.5)/3 for k in range(3)]]),at(.06,-.10,.94,ry=12))
    lamp_(.06,-.45,.60,16,'ffb040')
    for i,(a,z,q) in enumerate(((0,-.62,.20),(2.1,-.70,.18),(4.2,-.60,.19),(1,-.86,.15),(3.3,-.90,.16))): rock(V((.16*cos(a),.16*sin(a),z)),q,(stone,main,slate)[i%3],i)
    for z in(-1.12,-1.30,-3.0): cap_(z,.15,second,.06)
    wrap(-2.9,-1.5,.15,hide,.065); studio(R,'ffb040',turn=(5,22,-8),wide=4.8,aim=(.14,0,.30))
def slate_breastplate():
    plate('rock','ffb040','slabs','straps','rocks','gorget','strips')
def quarryman_s_jerkin():
    def tools(S,K): grp(lambda:(turned([(.05,-.55),(.06,.30)],oak,R,14,'handle',bevel=.01),grp(lambda:blocks([(-.24,.05,.10,.01),(-.10,.16,.17,.03),(.12,.18,.18,.03),(.22,.16,.17,.03)],iron,bevel=.02),at(0,0,.30))),at(-.86,-.78,-1.62,ry=14))
    jerkin('rock','ffb040','lace','pads','cloth',-1.85,.03,2,quilt=True,pouches=2,extra=tools)
def dust_white_robes():
    robe('rock','ffb040','layers','cloth','bell','wrap','trim')
def rubble_greaves():
    greaves('rock','ffb040','slabs','rock','hide')
def sure_foot_leathers():
    trousers('rock','ffb040','layers',True,3,'panel')
def leggings_of_the_deep_vein():
    leggings('rock','ffb040','double',True,1.1,'cuff')
def ring_he_could_not_chew():
    # three heavy hoops riveted together, bite marks all along one side
    B=hoop((.42,.50),(.13,.20),iron,p=1.2,sq=.8)
    for b in(-.62,0,.62): roll([(2*pi*i/170,b) for i in range(170)],B,.02,.085 if b else .10,second if b else trim2,R,flatk=.8)
    for k in range(-4,3): a=pi/2+.24*k+.15; p,nn=B(a,-.70); rock(p+nn*.03+V((0,-.06,0)),.115,black,k+9,(1,1,.7)); 
    for k in range(5): a=pi/2-.75+.10*k+.9; line(B,[(a,-.9),(a+.03,-.4),(a+.015,.1)],.10,.020,black,k=.1)
    # one tooth stayed
    p,nn=B(pi/2+.42,-.55); horn([p-nn*.02,p+nn*.30,p+nn*.48+V((.10,0,.05))],.17,bone,8,.55)
    for k in range(3): stud(B,pi/2-.55-.5*k,0,.09,.10,trim)
    ringshot('ffb040',(40,-6,24),3.9,(.02,0,.08))
def band_of_fool_s_gold():
    B=hoop((.24,.40),(.10,.17),second); edges(B,.80,.028); q=random.Random(7); py=metal('py','c9a94e',.18,'fff0b0',grime='2a1c08',scratch=.2,dents=.1,tint='a58232',scale=4)
    # cubes of pyrite as they grow, bursting through the band
    for k in range(34):
        a=pi/2+q.gauss(0,.42); b=q.uniform(-.65,.65); p,nn=B(a,b); s=q.uniform(.10,.26)*(1-.5*min(1,abs(a-pi/2))); bm=bmesh.new(); bmesh.ops.create_cube(bm,size=s); put('cube',bm,py,R,bevel=.006,seg=2,mw=M.Translation(p+nn*s*.2)@Euler((q.uniform(0,2),q.uniform(0,2),q.uniform(0,2))).to_matrix().to_4x4())
    beads(B,.55,30,.024,trim,pi*1.1,pi*1.9); beads(B,-.55,30,.024,trim,pi*1.1,pi*1.9); ringshot('ffd060',(40,-10,24),3.9,(.04,0,.14))
def pebble_that_said_no():
    # a river stone with a face nobody carved, set like a jewel
    F=lambda x,z:(V((x,-.62*math.sqrt(max(.02,1-(x/1.05)**2-(z/.92)**2)),z)),V((x*.6,-1,z*.7)).normalized())
    bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=5,radius=1)
    for v in bm.verts: n_=NO.noise(v.co*1.4)*.06; v.co=V((v.co.x*1.05*(1+n_),v.co.y*.62*(1+n_),v.co.z*.92*(1+n_)))
    put('pebble',bm,main,R,bevel=0,angle=80)
    # an old sign cut into it and laid with gold, and the marks of all who tried
    mark('rock',F,0,.02,.52,-.03,trim2,trim)
    for P in([(.60,.42),(.72,.20),(.66,.02)],[(-.72,.30),(-.62,.12),(-.70,-.10)],[(-.50,-.50),(-.28,-.62),(-.10,-.60)],[(.42,-.44),(.60,-.34),(.70,-.20)],[(.25,.62),(.42,.56),(.50,.46)]): line(F,P,-.005,.020,slate,k=.1)
    O=[(1.10*cos(a),.97*sin(a)) for a in [2*pi*i/80 for i in range(80)]]; roll(O,front(.10),0,.12,second,R,flatk=1.4); roll(O,front(-.04),0,.035,trim,R)
    for k in range(5): a=-pi/2+2*pi*(k+.5)/5; d=V((cos(a),0,sin(a)*.88)); horn([d*1.12+V((0,.1,0)),d*1.10+V((0,-.40,0)),d*.80+V((0,-.62,0))],.13,trim2,8,.55)
    turned([(.10,.98),(.20,1.04),(.20,1.16),(.10,1.22)],second,R,24,'loop',bevel=.01); sweep([V((.17*cos(a),0,1.36+.17*sin(a))) for a in [2*pi*i/30 for i in range(30)]],ring2(.045,10),trim,R,'eye',close=True,bevel=0,angle=80)
    studio(R,'ffb040',turn=(4,6,-20),wide=3.9,aim=(0,0,.16))
def gorrum_s_second_breakfast():
    # a wooden bowl of gravel, one good crystal on top, a spoon that lost the argument
    turned([(.50,-.92),(.62,-.94),(.66,-.84),(.60,-.76),(.95,-.52),(1.24,-.12),(1.34,.26),(1.36,.32),(1.28,.34),(1.18,.24),(.80,-.20),(.002,-.36)],oak,R,64,'bowl',bevel=.012,angle=50)
    for z,q in((.16,1.33),(-.40,1.07)): roll([(2*pi*i/90,0) for i in range(90)],lambda x,_:(V((q*cos(x),q*sin(x),z)),V((cos(x),sin(x),0))),0,.055,second,R); [ball_(V(((q+.05)*cos(a),(q+.05)*sin(a),z)),.05,V((cos(a),sin(a),0)),trim,R) for a in [2*pi*k/14 for k in range(14)]]
    q=random.Random(4)
    for i in range(70): l=1.12*math.sqrt(q.random()); a=q.uniform(0,6.28); rock(V((l*cos(a),l*sin(a),.12+.36*(1-l*l*.7)+q.uniform(-.05,.1))),q.uniform(.12,.25),(main,stone,slate,stone)[i%4],i)
    cr=crystal('cr','e8a828',.25,.05,1.6)
    for a,b,l,w in((0,0,.80,.17),(28,40,.55,.12),(-30,10,.50,.13),(12,-40,.42,.10)): turned([(w*.7,-.2),(w,l*.62),(w*.8,l*.76),(.01,l)],cr,R,6,'crystal',mw=at(-.10+a*.006,-.10,.42,rx=b*.5,ry=a),bevel=.008,smooth=False)
    lamp_(-.1,-.3,.75,10,'ffb040')
    grp(lambda:(sweep(curve([(0,0,-.3),(.02,0,.6),(-.04,0,1.4)],10),[(.5*cos(a),.5*sin(a)) for a in [2*pi*i/16 for i in range(16)]],oak,R,'spoon',scale=lambda t:(.13+.05*t,.11),bevel=0,angle=80),ball_(V((-.04,0,1.42)),.11,V((0,0,1)),trim2,R)),at(.62,.15,.30,ry=34,rx=-8))
    studio(R,'ffb040',turn=(26,0,16),wide=4.3,aim=(.12,0,.22))
