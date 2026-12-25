# Skerry's storm: storm-grey steel, copper coils, polished brass, violet-blue lightning. Follows the bow and the bottle.
theme(('4e6076','b8cce0','2c3642'),('22262c','7c8a98','2c3440'),('b06a34','f0b07c','4a5a50'),('b49248','f0d89a','5a4a2c'),'33302e','28324a','4a5a78','3a3432',('5a7cff','e4ecff',1.4),bone='9a9a96',fur='5a626c')
def bolt_(P,q=.03,m=None): 
    P=[V(p) for p in P]; sweep(P,[(.5*q*2,0),(0,.5*q*2),(-.5*q*2,0),(0,-.5*q*2)],m or lit,R,'bolt',scale=lambda t:1.15-.85*t,bevel=0,angle=20)
def zigzag(a,b,n=6,k=.18,seed=1,y=.05): q=random.Random(seed); a,b=V(a),V(b); d=(b-a); o=V((-d.z,0,d.x)).normalized(); return [a]+[a+d*(i+q.uniform(-.2,.2))/n+o*k*(1 if i%2 else -1)*q.uniform(.5,1.1)+V((0,q.uniform(-y,y),0)) for i in range(1,n)]+[b]
def coil(a,b,q,w,m,n=9): a,b=V(a),V(b); T=onto(a,b-a); L=(b-a).length; return sweep([T@V((q*cos(t),q*sin(t),L*i/(n*20))) for i,t in enumerate([2*pi*i/20 for i in range(n*20+1)])],ring2(w,8),m,R,'coil',bevel=0,angle=80)
def stormwall():
    B=dome_(.30,1.8); P=[(-.95,-1.80,X),(-.40,-2.05,X),(.40,-2.05,X),(.95,-1.80,X),(1.14,-.60),(1.08,.60),(1.16,1.62,X),(.50,1.50),(0,1.88,X),(-.50,1.50),(-1.16,1.62,X),(-1.08,.60),(-1.14,-.60)]; plated(P,main,R,B,-.02,.11,second,.070,puff=.02); plated([(x*.86,z*.90)+tuple(k) for x,z,*k in P],second,R,B,.10,.04,trim,.022,groove=False,puff=.01)
    # overlapping storm plates, a coil down the middle that has just gone off
    for s in(1,-1):
        for i in range(5): z=-1.42+.60*i; plated([(s*.24,z-.14,X),(s*.62,z-.02),(s*.96,z+.34,X),(s*.94,z+.64,X),(s*.58,z+.34),(s*.24,z+.24,X)][::s],main,R,B,.15+.012*i,.05,trim2,.016,groove=False,puff=.02); stud(B,s*.82,z+.38,.23,.045,trim)
        horn([B(s*1.02,1.50)[0],B(s*1.24,1.86)[0]+V((0,-.05,0)),B(s*1.10,2.36)[0]+V((0,-.05,0))],.12,trim2,8,.6); globe(tuple(B(s*1.10,2.38)[0]+V((0,-.05,0))),.085,trim)
    pts=[B(0,-1.5+3.0*i/12)[0]+V((0,-.22,0)) for i in range(13)]; [sweep(q_,ring2(.115,16),trim2,R,'core',bevel=0,angle=80) for q_ in([p for p in pts if p.z<-.25],[p for p in pts if p.z>.50])]; [sweep([p+V((.155*cos(a),.155*sin(a),0)) for a in [2*pi*j/24 for j in range(24)]],ring2(.030,8),trim,R,'coil',close=True,up=V((0,0,1)),bevel=0,angle=80) for p in [B(0,-1.40+.095*k)[0]+V((0,-.22,0)) for k in range(30)] if abs(p.z-.12)>.42]
    plaque(B,0,.12,.17,.44,main); roll(circ(0,.12,.44,48),B,.22,.045,trim,R); plaque(B,0,.12,.22,.33,black); mark('bolt',B,0,.12,.32,.27,lit,trim2)
    p0=B(0,.12)[0]+V((0,-.36,0)); [bolt_(zigzag(p0+V((x*.35,0,z*.35)),B(x*1.0,z*1.55+.1)[0]+V((0,-.34,0)),6,.10,k),.022) for k,(x,z) in enumerate(((.95,.62),(-.95,.80),(-.90,-.70),(.85,-.95)))]; studio(R,'7090ff',turn=(4,0,-24),wide=6.2,aim=(0,0,.14))
def arc_sweeper():
    def one():
        F=front(-.03)
        for y in(1,-1): mw=M.Scale(y,4,(0,1,0)); plated([(.16,1.18,X),(.62,1.02),(1.30,1.32,X),(1.66,.66),(1.62,-.18),(1.20,-.92,X),(.94,-.36),(.52,-.22),(.16,-.30,X)],main,R,F,.04,.08,trim2,.026,mw=mw,puff=.03); plated([(.98,1.02,X),(1.34,.56),(1.30,-.06),(1.04,-.56,X),(.98,.0),(1.06,.50)],black,R,F,.12,.02,trim,.018,mw=mw,groove=False,puff=0)
        roll([(p.x,p.z) for p in curve([(1.28,0,1.30),(1.66,0,.66),(1.62,0,-.18),(1.22,0,-.90)],10)],F,.05,.042,steel,R,close=False)
        # the other side is a coil and a lightning rod instead of a blade
        shaft(-.4,1.35,.20,second,12); [cap_(z,.21,trim2,.10,1.2,28) for z in(-.38,.30,1.20)]; T=onto((-.15,0,.45),(-1,0,.0)); grp(lambda:(turned([(.12,.0),(.20,.05),(.20,.14),(.11,.20),(.11,.72),(.18,.78),(.14,.90),(.04,1.0),(.03,1.42),(.002,1.50)],trim2,R,28,'rod',bevel=.006),[ringat(.24+.075*k,.15,.032,trim) for k in range(7)]),T)
        globe((-1.72,0,.45),.10,trim); turned([(.12,1.32),(.24,1.42),(.16,1.62),(.05,1.80),(.002,2.15)],trim2,R,24,'spike',bevel=.006); [bolt_(zigzag((-1.72,-.05,.45),e,7,.12,k),.024) for k,e in enumerate(((-.05,-.22,1.75),(-1.0,-.2,-.45)))]; bolt_(zigzag((.0,-.22,2.1),(1.28,-.14,1.32),7,.10,7),.024); bolt_(zigzag((1.12,-.18,.95),(1.12,-.18,-.50),8,.07,4),.020)
        haft(-4.6,-.4,.13,second,(-.62,-.86),((-4.0,-1.02),)); [scroll(.45,.40,.42,q*pi/2,q,F,.13,trim,R,.014,2) for q in(1,-1)]
    grp(one,at(-.10,0,.05)); lamp_(-1.2,-.6,.6,5,'90a8ff'); studio(R,'7090ff',turn=(-6,28,-18),wide=5.6,aim=(.06,0,.24))
def what_the_sky_threw():
    def one():
        # two bolts caught in steel: a blade in three breaks, still hot in the middle
        O=[(-.16,-.45,X),(.20,-.45,X),(.30,.42,X),(.62,.50,X),(.34,1.22,X),(.60,1.32,X),(.04,2.45,X),(.10,1.56,X),(-.16,1.46,X),(.10,.74,X),(-.20,.62,X)]; blade(O,.075,main,trim2,.085,sharp=1); bolt_([(.0,-.10,-.35),(.10,-.10,.52),(.30,-.10,.60),(.10,-.10,1.36),(.30,-.10,1.44),(.12,-.09,2.0)],.030); bolt_([(.0,.10,-.35),(.10,.10,.52),(.30,.10,.60),(.10,.10,1.36),(.30,.10,1.44),(.12,.09,2.0)],.030)
        turned([(.14,-.66),(.26,-.60),(.30,-.48),(.22,-.40)],trim,R,28,'guard',bevel=.008); [horn([(s*.18,0,-.54),(s*.50,0,-.52),(s*.56,0,-.20)],.075,trim2,8,.6) for s in(1,-1)]; hilt(-.64,.95,.11,hide,tr=trim); [ringat(-1.68-.07*k,.10,.030,trim) for k in range(4)]; shaft(-1.95,-1.55,.08,black); globe((0,0,-1.98),.12,trim2)
    two(one,33,.14,.24,-.05); studio(R,'7090ff',turn=(6,0,-10),wide=5.0,aim=(0,0,.12))
def conductor_s_staff():
    haft(-5,-.55,.12,second,(-.90,-1.10,-2.7),((-2.5,-1.35),)); turned([(.12,-.70),(.26,-.60),(.24,-.44),(.40,-.30),(.44,-.16),(.32,-.05),(.20,.0)],main,R,36,'neck',bevel=.010); ringat(-.22,.435,.030,trim2)
    # a tuning fork of brass, copper coils round its tines, and the storm between them
    for s in(1,-1):
        C=curve([(0,0,-.05),(s*.30,0,.10),(s*.52,0,.45),(s*.52,0,1.10),(s*.46,0,1.75)],12); sweep(C,cutbox(1,1,.25),trim2,R,'tine',scale=lambda t:.21-.05*t,bevel=.008); coil((s*.52,0,.52),(s*.505,0,1.22),.155,.030,trim,8); globe((s*.45,0,1.86),.135,trim); cap_(0,.12,main,.10,1.3,24).matrix_local=at(s*.515,0,1.34); cap_(0,.13,main,.10,1.3,24).matrix_local=at(s*.525,0,.44)
        horn([(s*.30,0,.02),(s*.72,-.02,.08),(s*.90,0,.42)],.085,main,8,.6)
    [bolt_(zigzag((-.42,-.02*k,z),(.42,.02*k,z+d),6,.09,k+3),.026-.004*k) for k,(z,d) in enumerate(((1.84,-.02),(1.45,.12),(1.02,-.10),(.66,.10)))]; globe((0,0,.98),.12,lit); lamp_(0,-.4,1.1,10,'90a8ff'); [bolt_(zigzag((s*.46,0,1.95),(s*.95,-.05,2.35),4,.08,s+5),.018) for s in(1,-1)]; studio(R,'7090ff',turn=(6,20,-10),wide=4.8,aim=(.26,0,.50))
def hollow_sky_hauberk():
    def f(S,K): p,nn=S(0,.36); disc(S,0,.36,.14,.26,trim); globe(tuple(p+nn*.20),.15,lit); [bolt_(zigzag(p+nn*.30+V((s*.18,0,.05)),S(s*.80,.62-.7*k)[0]+S(s*.8,.62-.7*k)[1]*.20,5,.07,k+s+3),.018) for s in(1,-1) for k in(0,1)]
    plate('bolt','7090ff','swept','scales','teeth','high','plates',extra=f)
def stormchaser_jerkin():
    jerkin('bolt','7090ff','buckles','scaled','high',-2.35,.05,2,pouches=2)
def robes_of_the_hollow_storm():
    robe('bolt','7090ff','plates','high','bell','panel','trim',amp=.07)
def thunderhead_greaves():
    def f(S,s): bolt_(zigzag(S(-.35*s,-.98)[0]+S(-.35*s,-.98)[1]*.20,S(.35*s,-1.85)[0]+S(.35*s,-1.85)[1]*.20,7,.09,s+4),.020)
    greaves('bolt','7090ff','swept','wings','lames',extra=f)
def updraft_leathers():
    trousers('bolt','7090ff','metal',True,3,'studs')
def cloudbreak_leggings():
    leggings('bolt','7090ff','long',True,1.3,'rings',amp=.08)
def halo_of_quiet_thunder():
    B=hoop((.18,.28),(.09,.14),main); edges(B,.80,.020); [stud(B,pi/2+s*(.45+.20*k),0,.02,.045,trim) for s in(1,-1) for k in range(5)]
    H=lambda a,q=.86,dz=0:V((q*cos(a),q*sin(a),1.96+dz)); sweep([H(2*pi*i/120) for i in range(120)],cutbox(1,1,.2),trim2,R,'halo',up=V((0,0,1)),scale=lambda t:(.13,.09),close=True,bevel=.004); [sweep([H(a)+V((cos(a)*.095*cos(t),sin(a)*.095*cos(t),.095*sin(t))) for t in [2*pi*j/16 for j in range(16)]],ring2(.022,6),trim,R,'coil',close=True,up=V((-sin(a),cos(a),0)),bevel=0,angle=80) for k in range(8) for a in [2*pi*k/8+(j-2)*.075 for j in range(5)]]
    globe((0,0,1.80),.22,lit); [bolt_(zigzag((.18*cos(a),.18*sin(a),1.82),tuple(H(a,.78)),5,.07,k),.024) for k,a in enumerate([2*pi*(k+.5)/8 for k in range(8)])]; turned([(.18,1.22),(.30,1.30),(.24,1.42),(.18,1.56),(.24,1.62)],trim2,R,28,'post',bevel=.006); [sweep(curve([(.20*cos(a),.20*sin(a),1.30),(.62*cos(a),.62*sin(a),1.52),(.84*cos(a),.84*sin(a),1.88)],8),ring2(.036,8),main,R,'arm',bevel=0) for a in [2*pi*k/4+pi/4 for k in range(4)]]; lamp_(0,-.5,1.9,6,'90a8ff'); ringshot('7090ff',(34,-8,24),4.9,(.04,0,.46))
def static_loop():
    # copper wire wound round a dark ring, and it never quite lets go
    B=hoop((.24,.36),(.12,.14),second,p=2.2); [sweep([V(((1.28+.30*cos(t))*cos(a+.06*sin(t)),.40*sin(t),(1.28+.30*cos(t))*sin(a+.06*sin(t)))) for t in [2*pi*j/28 for j in range(28)]],ring2(.030,8),trim,R,'wire',close=True,up=V((-sin(a),0,cos(a))),bevel=0,angle=80) for a in [2*pi*k/60 for k in range(60)] if not 1.25<a<1.90]
    for a in(1.22,1.93): sweep([V(((1.27+.30*cos(t))*cos(a),.42*sin(t),(1.27+.30*cos(t))*sin(a))) for t in [2*pi*j/32 for j in range(32)]],cutbox(.13,.10,.03),trim2,R,'cap',close=True,up=V((-sin(a),0,cos(a))),bevel=.004)
    p=lambda a,q=1.62,y=0:(q*cos(a),y,q*sin(a)); [globe(p(a,1.66),.095,trim2) for a in(1.22,1.93)]; [bolt_(zigzag(p(1.90,1.70,-.02*k),p(1.25,1.70,-.02*k),6,.10,k+2),.028-.006*k) for k in range(3)]; globe(p(pi/2,1.40),.13,lit); lamp_(0,-.4,1.7,5,'90a8ff'); ringshot('7090ff',(34,-8,28),4.3,(.02,0,.12))
def eye_of_the_storm():
    # an eye of glass the storm turns round, in a brass gimbal
    e=gem('eye','2a3a9a',.12,.04); globe((0,0,0),.62,e); F=lambda x,z:(lambda y:(V((x,-y,z)),V((x,-y,z)).normalized()))(math.sqrt(max(.02,.62**2-x*x-z*z))); plaque(F,0,0,-.005,.26,lit); plated([(0,-.24,X),(.06,0),(0,.24,X),(-.06,0)],black,R,F,.04,.02,None,groove=False,puff=0); roll(circ(0,0,.27,40),F,.02,.022,trim2,R)
    for k in range(3):
        T=M.Rotation(rad(14*k-10),4,'Y')@M.Rotation(rad(60+9*k),4,'X'); q=.98+.24*k
        for arm in range(3): A0=2*pi*arm/3+k*.8; sweep([T@V((q*(1-.10*t)*cos(A0+t*1.9),q*(1-.10*t)*sin(A0+t*1.9),.10*sin(t*3))) for t in [i/40 for i in range(41)]],[(.5*cos(a),.35*sin(a)) for a in [2*pi*i/12 for i in range(12)]],(main,trim,main)[k],R,'wind',scale=lambda t:.17*sin(pi*min(1,t*.96+.02))**.7+.004,bevel=0,angle=80,up=T.to_3x3()@V((0,0,1)))
    [bolt_(zigzag((.60*cos(a),-.25,.60*sin(a)),(1.38*cos(a+.3),-.30,1.38*sin(a+.3)),6,.11,k),.026) for k,a in enumerate((.6,2.2,3.7,5.3))]; lamp_(0,-1.4,0,5,'90a8ff')
    sweep([V((1.42*cos(a),.0,1.42*sin(a))) for a in [2*pi*i/120 for i in range(120)]],cutbox(.15,.13,.04),trim2,R,'gimbal',close=True,up=V((0,1,0)),bevel=.005); [grp(lambda:turned([(.05,-.10),(.13,-.06),(.13,.06),(.06,.12),(.03,.22),(.002,.26)],trim,R,20,'pin',bevel=.004),onto((1.44*cos(a),0,1.44*sin(a)),(cos(a),0,sin(a)))) for a in(0,pi,-pi/2)]; eyelet(0,1.64,.16,.045,trim); studio(R,'7090ff',turn=(10,8,-18),wide=4.6,aim=(0,0,.06))
