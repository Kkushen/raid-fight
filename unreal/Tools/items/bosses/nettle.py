# Nettle's mire: bark, green bronze, moss, reeds and toadstools. Everything grew, nothing was forged clean.
theme(('5f6f5c','b9c4a4','6e5a3a'),('4a4436','988c70','3f4a38'),('8f7a3c','d9c27c','4f5a34'),('6e6a48','b9b184','3c4a34'),'463a26','3c4630','55512e','4c3f2c',('7fae18','e0f48c',1.0),bone='a89a72',fur='4c5a24')
bark=wood('bark','3f3324','8c7654',(7,7,.55),micro=.9,scale=2.2,dents=1.4,tint='3c4028'); moss=furm; lf=metal('lf','3f5a1e',.6,'8fa04c',metallic=0,scratch=0,scale=4,dents=.5,tint='5a5a22',wear=.4); red=metal('red','4a2413',.5,'8a5a34',metallic=0,scratch=0,dents=.8,tint='6a3a18',scale=5); pal=metal('pal','a89c7c',.6,'cfc4a2',metallic=0,scratch=0); 
def barkplate(P,B,h,t=.14,seed=0):
    plated(P,bark,R,B,h,t,None,groove=False,puff=.04,sharp=7)
def mossy(pts,l=.10,seed=3): tufts(pts,moss,length=l,w=.018,droop=.2,wild=.8,seed=seed)
def barkwall_shield():
    B=dome_(.40,1.6); q=random.Random(3)
    # one great piece of bark, split along its grain into six, held by living root
    cols=[(-1.20,-.82,-1.05,1.10),(-.80,-.42,-1.60,1.55),(-.40,.02,-1.95,1.80),(.04,.44,-2.0,1.62),(.46,.84,-1.62,1.75),(.86,1.22,-1.0,1.20)]
    for i,(a,b,l,h) in enumerate(cols):
        P=[(a+q.uniform(-.03,.03),l+(h-l)*k/6) for k in range(7)][1:-1]; Q=[(b+q.uniform(-.03,.03),l+(h-l)*k/6) for k in range(7)][1:-1]; barkplate([(a+.06,l,X),(b-.08,l+q.uniform(-.15,.15),X)]+Q+[(b-.05,h,X),(a+.10,h+q.uniform(-.18,.18),X)]+P[::-1],B,.02+.05*(i%2),.16)
    for s,z0,z1 in((1,-1.35,.95),(-1,-1.25,1.05)):
        C=[]; 
        for i in range(9): t=i/8; x=s*(-1.25+2.5*t); z=z0+(z1-z0)*t; p,nn=B(x,z); C.append(tuple(p+nn*(.26+.07*sin(i*2.1))))
        vine(C,.10,oak,None,10,0,wob=.04)
    C=[]; 
    for i in range(14): a=2*pi*i/13; p,nn=B(.52*cos(a),.52*sin(a)-.02); C.append(tuple(p+nn*.30))
    vine(C,.085,oak,None,8,0,wob=.03); disc(B,0,-.02,.20,.46,main,((1,-.2),(1,.10),(.86,.24),(.5,.36),(.2,.40),(.002,.41))); mark('leaf',B,0,-.02,.28,.40,trim,trim2)
    for x,z,s in((-.80,.72,.62),(-.98,.52,.42),(-.62,.60,.36),(.92,-.72,.55),(.72,-.92,.40)): p,nn=B(x,z); shroom(p+nn*.14,nn+V((0,0,.55)),s,red,pal,pal)
    P=[]; 
    for _ in range(900):
        x,z=q.choice(((-.7,1.3),(.75,-1.1),(.3,1.45),(-.9,-.7))); x+=q.gauss(0,.16); z+=q.gauss(0,.13); p,nn=B(x,z); P.append((p+nn*.20,nn))
    mossy(P); [leaf_(B(x,z)[0]+B(x,z)[1]*.30,V(d),l,lf,t) for x,z,d,l,t in((-.95,-1.0,(-.6,-.5,-.6),.42,10),(1.0,.80,(.7,-.5,.5),.46,-10),(.80,1.05,(.2,-.5,1),.36,0))]
    studio(R,'a0d040',turn=(4,2,-25),wide=5.2,aim=(0,0,-.06))
def root_that_bit_back():
    def one():
        # a root club: a knot of roots closing round a stone like a jaw
        haft(-4.8,-.5,.13,bark); vine(spiral(-4.6,-.5,.15,5),.055,oak); wrap(-3.6,-1.6,.17,hide,.07); vine(spiral(-1.4,.1,.17,1.5,2),.07,bark)
        q=random.Random(9); turned([(.13,-.8),(.22,-.3),(.42,.15),(.55,.55),(.50,.95),(.30,1.25),(.002,1.36)],bark,R,18,'knot',bevel=0,angle=60)
        for k in range(9):
            a=2*pi*k/9+q.uniform(-.2,.2); C=[(.16*cos(a),.16*sin(a),-.9),(.40*cos(a+.3),.40*sin(a+.3),-.1),(.66*cos(a+.5),.66*sin(a+.5),.50),(.60*cos(a+.7),.60*sin(a+.7),1.05),(.24*cos(a+1.0),.24*sin(a+1.0),1.45)]; vine(C,.13,oak if k%2 else bark,None,10,0,wob=.025)
            p=V((.70*cos(a+.5),.70*sin(a+.5),.45+.3*(k%3))); d=V((cos(a+.5),sin(a+.5),.35)); horn([p,p+d*.24,p+d*.44+V((0,0,.14))],.10,bone if k%2 else bark,8,.7)
        for k in range(5): a=2*pi*k/5; shroom((.20*cos(a),.20*sin(a),1.25),(cos(a)*.8,sin(a)*.8,1),(.40,.28,.36,.24,.32)[k],red,pal,pal)
        turned([(.17,-1.30),(.22,-1.26),(.22,-1.10),(.17,-1.06)],main,R,24,'band',bevel=.01); P=[]
        for _ in range(500): a=q.uniform(0,6.28); z=q.uniform(-.3,.4); P.append((V(((.42+.3*z)*cos(a),(.42+.3*z)*sin(a),z)),V((cos(a),sin(a),.3))))
        mossy(P,.12); [leaf_((.55*cos(a),.55*sin(a),.0),(cos(a),sin(a),-.2),.40,lf,20) for a in(3.4,4.6,5.7)]
    grp(one,at(-.30,0,.10,rx=0)); studio(R,'a0d040',turn=(-4,34,-10),wide=4.8,aim=(-.02,0,.10))
def reed_thin_blades():
    def one():
        blade([(-.09,-.55,X),(.09,-.55,X),(.12,.5),(.13,1.4),(.02,2.75,X),(-.10,1.5),(-.12,.5)],.045,main,steel,.035,sharp=16); roll([(0,-.5+2.7*i/40) for i in range(41)],front(0),.055,.016,trim,R,close=False,taper=lambda t:1-.8*t)
        # the hilt is a bundle of reeds with their heads on
        for k in range(6): a=2*pi*k/6; sweep([(.075*cos(a),.075*sin(a),z) for z in(-1.75,-1.2,-.62)],ring2(.048,10),bone if k%2 else lf,R,'reed',bevel=0)
        for z in(-.70,-1.15,-1.60): rope_(lambda x,zz:(V((.125*sin(x),-.125*cos(x),zz)),V((sin(x),-cos(x),0))),[(-3.14+6.28*i/8,z) for i in range(9)],0,.032,hide3)
        for s in(1,-1): horn([(s*.06,0,-.62),(s*.30,0,-.62),(s*.52,0,-.36)],.075,trim2,8,.55)
        leaf_((.05,-.10,-.60),(.55,-.3,.9),.52,lf,0,.26); leaf_((-.05,-.10,-.62),(-.8,-.3,.5),.40,lf,0,.26); turned([(.10,-1.80),(.13,-1.77),(.10,-1.68)],trim2,R,20,'cap',bevel=.006); turned([(.03,-1.8),(.075,-1.9),(.085,-2.15),(.06,-2.28),(.01,-2.33)],hide2,R,16,'head',bevel=0,angle=80)
    two(one,34,.12,.20,-.05); studio(R,'a0d040',turn=(6,0,-10),wide=5.2,aim=(0,0,.08))
def willow_recurve():
    F=front(0)
    for s in(1,-1):
        C=limb([(.05,.20),(-.24,.80),(-.22,1.50),(.22,2.12),(.62,2.42),(.40,2.78)],s,bark,(.36,.12),(.30,.11),grow=lambda t:.10*NO.noise(V((t*14,s,0))))
        n=len(C); T=[]
        for i in range(0,int(n*.8),2): t=i/n; a=i*.42*s; w=.20*(1-t)+.07; d=(C[i+1]-C[i-1 if i else 0]).normalized(); T.append(tuple(C[i]+V((d.z*cos(a),sin(a),-d.x*cos(a)))*w))
        vine(T,.045,oak,None,3,0,wob=.0); q=random.Random(4)
        # willow leaves hang from the back
        for k in range(8): i=int((.12+.095*k)*n); leaf_(C[i]+V((-.12,-.06,0)),(-1,-.35,q.uniform(-.5,.7)*s),.44-.02*k,lf,q.uniform(-30,30),.17)
        c,v=bound(C,.93,.18,.17,trim2,.05); c,v=bound(C,.10,.42,.38,main,.06,trim)
        plated([(-.10,s*.22,X),(.20,s*.24,X),(.16,s*.56),(-.10,s*.92,X),(-.26,s*.60)][::s],main,R,F,.17,.05,trim,.016,puff=.03); mark('leaf',F,-.02,s*.50,.17,.24,trim,trim2)
    grip_(.24,.16,hide,.05); string_(.60,2.42,bone); bowshot('a0d040',5.7)
def staff_of_slow_rot():
    haft(-5,-.6,.12,bark); q=random.Random(2)
    for k in range(3): a=2*pi*k/3; C=spiral(-3.2,-.5,.13,1.6,a)+[(.34*cos(a+4),.34*sin(a+4),.0),(.62*cos(a+4.6),.62*sin(a+4.6),.55),(.58*cos(a+5.2),.58*sin(a+5.2),1.15),(.22*cos(a+5.9),.22*sin(a+5.9),1.62),(.05*cos(a),.05*sin(a),1.50)]; sweep(curve(C,4),ring2(1,12),(bark,oak,bark)[k],R,'root',scale=lambda t:.10*(1-.55*t)+.015,bevel=0,angle=80)
    # what it keeps: a swollen seed pod, lit from inside, with spores
    pod=crystal('pod','5f7f1c',.10,.30,1.35); turned([(max(.002,.36*sin(pi*i/20)*(1+.06*sin(i))),.72-.46*cos(pi*i/20)) for i in range(21)],pod,R,24,'pod',bevel=0,angle=80); lamp_(0,-.5,.7,5,'a8e030')
    for k in range(6): a=2*pi*k/6; sweep(curve([(.06*cos(a),.06*sin(a),.24),(.34*cos(a),.34*sin(a),.48),(.375*cos(a),.375*sin(a),.80),(.18*cos(a),.18*sin(a),1.12)],8),ring2(1,8),lf,R,'rib',scale=lambda t:.035*(1-.6*t),bevel=0)
    for z,a,s in((-.35,4.2,.55),(-.55,5.0,.42),(-.95,4.6,.50),(-1.15,5.3,.36),(-1.7,4.4,.34)): shroom((.10*cos(a),.10*sin(a),z),(cos(a),sin(a),.5),s,red,pal,pal)
    P=[(V((.14*cos(a),.14*sin(a),z)),V((cos(a),sin(a),.2))) for a,z in [(q.uniform(0,6.28),q.choice((-1.35,-.75,-2.2))+q.gauss(0,.12)) for _ in range(500)]]; mossy(P,.13); [leaf_((.45*cos(a),.45*sin(a),z),(cos(a),sin(a),.3),l,lf,15) for a,z,l in((3.6,.30,.44),(5.9,.10,.50),(4.9,.95,.34),(.2,1.0,.4))]
    studio(R,'a0d040',turn=(4,24,-8),wide=4.6,aim=(.16,0,.28))
def barkmail_hauberk():
    def f(S,K): q=random.Random(5); mossy([(lambda a:(a[0]+a[1]*.12,a[1]))(S(x,z)) for x,z in [(q.choice((-.8,.6,.1))+q.gauss(0,.22),q.choice((.85,.80,-.25))+q.gauss(0,.08)) for _ in range(900)]],.10)
    globals().update(oak=bark); plate('leaf','a0d040','scales','scales','leaf','cloth','cloth',extra=f)
def mudlark_s_coat():
    def f(S,K): [leaf_(S(x,z)[0]+S(x,z)[1]*.12,S(x,z)[1]+V((d,0,.8)),.40,lf,0) for x,z,d in((-1.0,.92,-.6),(-.72,.98,-.1),(1.0,.92,.6))]
    jerkin('leaf','a0d040','flap','leaf','cloth',-2.25,.12,1,pouches=2,extra=f)
def robes_of_wet_moss():
    robe('leaf','a0d040','fur','none','torn','wrap',None,amp=.075)
def stilts_of_the_mire():
    def f(S,s): vine([tuple(S(x,z)[0]+S(x,z)[1]*.16) for x,z in((-1.2,-2.0),(-.2,-1.65),(1.0,-1.25),(.3,-.85),(-1.0,-.55))],.05,oak,lf,8,3,.26,s+3); vine([tuple(S(x,z)[0]+S(x,z)[1]*.10) for x,z in((1.4,.6),(.2,.85),(-1.2,1.15),(.0,1.5))],.05,oak,lf,8,3,.26,s+5)
    globals().update(main2=main); greaves('leaf','a0d040','scales','layers','hide',extra=f)
def leech_proof_leathers():
    trousers('leaf','a0d040','patch',True,4,'studs')
def fen_walker_leggings():
    def f(S,s): vine([tuple(S(x,z)[0]+S(x,z)[1]*.05) for x,z in((-1.6,-1.2),(-.4,-.8),(1.0,-.5),(1.6,.0))],.03,oak,lf,8,3,.24,s+2)
    leggings('leaf','a0d040','torn',True,1.2,'wraps',torn=.2,extra=f)
def ring_of_clinging_ivy():
    C=[]; 
    for k in range(3):
        P=[]; 
        for i in range(97): a=2*pi*i/96; w=a*5+2*pi*k/3; P.append(V(((1.20+.085*cos(w))*cos(a),.12*sin(w)*1.2,(1.20+.085*cos(w))*sin(a))))
        sweep(P[:-1],ring2(.068,10),(oak,main,bark)[k],R,'stem',close=True,bevel=0,angle=80)
    q=random.Random(5)
    for k in range(9): a=pi/2+(k-4)*.30; p=V((1.28*cos(a),q.uniform(-.16,.10),1.28*sin(a))); leaf_(p,V((cos(a)+q.uniform(-.6,.6),-.9,sin(a)*.7+q.uniform(-.3,.3))),.46*(1-.06*abs(k-4)),lf,q.uniform(-40,40),.40)
    dew=gem('dew','7f9a3a',.02,.03); turned([(.10,1.28),(.30,1.36),(.34,1.46),(.30,1.52)],trim,R,24,'cup',bevel=.008); turned([(.27,1.42),(.30,1.55),(.27,1.72),(.16,1.86),(.002,1.92)],dew,R,32,'dew',bevel=0,angle=80); claws(1.38,1.72,.30,.30,5,oak,.035)
    ringshot('a0d040',(40,-12,24),4.3,(.04,0,.20))
def toadstool_signet():
    B=hoop((.20,.38),(.10,.17),main); edges(B,.80,.024); [scroll(pi/2+s*.55,0,.50,0 if s<0 else pi,1,B,.01,trim,R,.016,3) for s in(1,-1)]
    turned([(.34,1.28),(.46,1.36),(.50,1.44),(.44,1.50)],trim,R,32,'bed',bevel=.008); q=random.Random(1); mossy([(V((l*cos(a),l*sin(a),1.48)),V((cos(a)*.5,sin(a)*.5,1))) for l,a in [(.42*math.sqrt(q.random()),q.uniform(0,6.28)) for _ in range(500)]],.13)
    shroom((0,0,1.42),(0,-.15,1),1.45,red,pal,pal); shroom((.34,-.18,1.44),(.5,-.4,1),.70,red,pal,pal); shroom((-.36,-.12,1.44),(-.6,-.3,1),.55,red,pal,pal)
    ringshot('a0d040',(30,-10,24),4.9,(.06,0,.50))
def last_sip_of_the_brew():
    # a round-bellied flask of green glass, almost empty, corked, tied with twine and a tag
    gl=crystal('gl','9fc07a',.0,.05,1.45); gl.node_tree.nodes['Principled BSDF'].inputs['Transmission Weight'].default_value=1
    turned([(p.x,p.z) for p in curve([(a,0,z) for a,z in[(.02,-1.02),(.60,-1.05),(.92,-.80),(1.05,-.35),(.95,.12),(.62,.48),(.32,.66),(.27,1.02),(.36,1.10),(.36,1.18),(.24,1.18),(.20,1.02),(.24,.60),(.56,.38),(.86,.08),(.95,-.35),(.82,-.74),(.55,-.94),(.02,-.94)]],5)],gl,R,64,'flask',bevel=0,angle=80)
    br=glow('br','2c4a08',.28,'7a9a2c'); turned([(.02,-.93),(.54,-.93),(.80,-.74),(.90,-.48),(.89,-.42),(.02,-.44)],br,R,48,'brew',bevel=0,angle=60); q=random.Random(3); [ball_(V((.7*q.uniform(-1,1),-.4*q.random(),-.43)),q.uniform(.05,.11),V((0,0,1)),br,R) for _ in range(12)]
    turned([(.21,.98),(.23,1.20),(.27,1.34),(.25,1.42),(.002,1.43)],hide3,R,20,'cork',bevel=.01); rope_(lambda x,z:(V((.33*sin(x),-.33*cos(x),z)),V((sin(x),-cos(x),0))),[(-3.14+k*.9,.68+.020*k) for k in range(16)],0,.040,bone)
    vine([(-.95,-.42,-.95),(-.35,-1.02,-.55),(.45,-1.0,-.15),(.92,-.35,.10),(.70,.3,.45),(.0,.42,.60),(-.3,.0,.80)],.055,oak,lf,10,6,.36,4,.0)
    turned([(1.0,-1.16),(1.08,-1.12),(1.08,-1.02),(.92,-.96),(.60,-1.06)],trim2,R,48,'foot',bevel=.01); [ball_(V((1.08*cos(a),1.08*sin(a),-1.07)),.045,V((cos(a),sin(a),0)),trim,R) for a in [2*pi*k/16 for k in range(16)]]
    studio(R,'a0d040',turn=(10,8,12),wide=3.9,aim=(.02,0,.12))
def seed_that_never_burst():
    # a pod the size of a fist, ribbed, one seam of light where it wants to open
    T=lambda a,t:(.98*sin(pi*t)**.8*(1+.10*abs(cos(3*a)))*(1-.12*t)); bm=bmesh.new(); G=[]
    for i in range(1,40): t=i/40; G.append([bm.verts.new((T(a,t)*cos(a),T(a,t)*sin(a),-1.15+2.35*t)) for a in [2*pi*j/72 for j in range(72)]])
    for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[(j+1)%72],b[(j+1)%72],b[j])) for j in range(72)]
    bm.faces.new(G[0]); bm.faces.new(G[-1]); put('pod',bm,bark,R,bevel=0,angle=80); F=surface(lambda x,t:V((T(x-pi/2,t)*cos(x-pi/2),T(x-pi/2,t)*sin(x-pi/2),-1.15+2.35*t)))
    plated([(.0,.16,X),(.10,.40),(.09,.70),(0,.92,X),(-.09,.70),(-.10,.40)],lit,R,F,-.02,.02,None,groove=False,puff=0,step=.03); roll(swept([(.0,.14,X),(.12,.40),(.11,.70),(0,.94,X),(-.11,.70),(-.12,.40)],10),F,.01,.05,oak,R)
    for k in range(5): z=.30+.115*k; roll([(-.20+.40*i/8,z+.02*sin(i)) for i in range(9)],F,.05,.026,trim,R,close=False); [stud(F,s*.21,z,.03,.045,trim2) for s in(1,-1)]
    for k in range(5): a=2*pi*k/5+.6; vine([(.10*cos(a),.10*sin(a),-1.25),(.70*cos(a+.2),.70*sin(a+.2),-1.0),(1.02*cos(a+.5),1.02*sin(a+.5),-.45),(.98*cos(a+.8),.98*sin(a+.8),.1)],.075,oak,lf,8,1,.42,k,.02)
    vine([(0,0,1.1),(.05,0,1.4),(.25,0,1.65),(.12,0,1.85)],.09,oak); leaf_((.05,-.05,1.32),(.8,-.5,.5),.62,lf,0); leaf_((-.02,-.05,1.30),(-.9,-.4,.35),.52,lf,0)
    studio(R,'a0d040',turn=(6,-8,-8),wide=4.4,aim=(.02,0,.22))
