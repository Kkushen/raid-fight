# Torrick, warden of the burnt gate: blackened iron, bronze edges, everything still glowing inside.
theme(('3c3836','a89a8c','4a2c1c'),('6a4028','c88a58','3a2014'),('b07a3c','f0c080','5a3418'),('8a8680','dcd4c8','4a3a30'),'3a2a22','2c2422','5a2416','2a201c',('d84400','ffa018',.9),bone='8a7a68',fur='2e2826')
coal=metal('coal','1c1816',.8,'4a4038',grime='060404',metallic=0,scratch=0,dents=1.6,micro=1.3,tint='2a2220')
def embers(S,x,z,sx,sz,n,s=.03,seed=1,h=.02):
    q=random.Random(seed); [ball_(p+nn*h,s*q.uniform(.5,1.4),nn,lit,R) for p,nn in [S(x+q.gauss(0,sx),z+q.gauss(0,sz)) for _ in range(n)]]
def crack(S,P,h=.0,q=.022): Q=[]; [Q.extend([(a[0]+(b[0]-a[0])*i/6,a[1]+(b[1]-a[1])*i/6) for i in range(6)]) for a,b in zip(P,P[1:])]; roll(Q+[P[-1]],S,h,q,lit,R,close=False,taper=lambda t:.4+.9*sin(pi*min(1,t+.1)))
def ashen_bulwark():
    B=dome_(.36,1.5); P=[(0,-2.10,X),(.50,-1.45),(.98,-.45),(1.12,.60),(1.20,1.40,X),(.62,1.22),(0,1.62,X),(-.62,1.22),(-1.20,1.40,X),(-1.12,.60),(-.98,-.45),(-.50,-1.45)]
    plated([(x*.94,z*.95)+tuple(k) for x,z,*k in P],lit,R,B,-.03,.06,None,groove=False,puff=0)
    # slats of burnt iron over a furnace
    Z=[-1.95,-1.35,-.80,-.28,.22,.72,1.22]; W=lambda z:1.10 if z>.4 else max(.05,1.10-(.4-z)*.40) if z>-1.3 else max(.04,.42-(-1.3-z)*.58)
    for i,(a,b) in enumerate(zip(Z,Z[1:])): 
        for s in(1,-1): plated([(s*.10,a+.02,X),(s*(W(a)),a+.16,X),(s*(W(b)+.02),b+.10,X),(s*.10,b-.05,X)][::s],main if i%2 else coal,R,B,.02+.015*(i%2),.07,trim if i%2 else None,.018,groove=False,puff=.02)
    roll([p for p in swept([q for q in P])],B,.04,.075,second,R); plated([(0,-2.0,X),(.16,-1.4),(.20,.0),(.16,1.2),(0,1.75,X),(-.16,1.2),(-.20,.0),(-.16,-1.4)],second,R,B,.12,.09,trim,.026,puff=.03)
    plaque(B,0,.30,.19,.42,main); roll(circ(0,.30,.42,48),B,.24,.040,trim,R); mark('flame',B,0,.28,.32,.27,lit,trim)
    for s in(1,-1): [stud(B,s*(W(z)-.02),z+.24,.10,.055,trim2) for z in(-.80,-.28,.22,.72)]; ringed([B(s*1.08,1.25)[0],B(s*1.34,1.55)[0],B(s*1.30,2.05)[0]],.14,main,10,.55,6)
    embers(B,0,-.2,.5,.8,40,.022,3,.12); studio(R,'ff8030',turn=(4,0,-24),wide=5.0,aim=(0,0,-.05))
def torrick_s_claws():
    def one():
        # a gauntlet back plate with three hot talons
        for k,x in enumerate((-.30,0,.30)): C=curve([(x,-.06,-.05),(x*1.25,-.14,.70),(x*1.35+.03,-.10,1.40),(x*1.15+.10,.10,2.05-.12*abs(k-1))],10); sweep(C,[(.5,0),(.10,.5),(-.5,.18),(-.5,-.18),(.10,-.5)],main,R,'talon',scale=lambda t:(.24*(1-t)**.6+.006,.17*(1-t)**.6+.006),bevel=0,angle=30); sweep([p+V((0,-.085*(1-i/len(C))-.004,0)) for i,p in enumerate(C)][4:-6],ring2(1,8),lit,R,'heat',scale=lambda t:.020*(1-t*.6),bevel=0); turned([(.12,-.10),(.17,-.06),(.17,.06),(.12,.10)],trim,R,20,'cup',mw=onto((x*1.03,-.07,.06),(x*.2,-.1,1)),bevel=.005)
        S=lambda x,z:(V((x,-.34+.55*x*x+.08*(z+.6)**2,z)),V((x*1.0,-1,0)).normalized())
        for i in range(4): z=-.08-.30*i; w=.52-.045*i; plated([(-w,z-.32,X),(0,z-.40),(w,z-.32,X),(w+.03,z+.02,X),(0,z-.06),(-w-.03,z+.02,X)],(second,main)[i%2],R,S,.13-.035*i,.05,trim,.018,groove=False,puff=.01)
        disc(S,0,-.36,.18,.17,lit); roll(circ(0,-.36,.18,30),S,.20,.030,trim,R); [band_(lambda x,z:(V((.42*sin(x),-.10-.36*cos(x),z)),V((sin(x),-cos(x),0))),z-.07,z+.07,hide2,.0,.03,None,.01,3.1) for z in(-.62,-1.08)]
    two(one,30,.30,.24,.05); studio(R,'ff8030',turn=(6,0,-10),wide=4.7,aim=(0,0,.22))
def cinderstring():
    F=front(0)
    for s in(1,-1):
        C=limb([(.12,.20),(-.24,.66),(-.40,1.30),(-.02,1.92),(.56,2.20),(.78,2.66)],s,coal,(.36,.05),(.32,.05)); n=len(C)
        for a,b in((.10,.34),(.38,.60),(.64,.84)): L_=C[int(a*n):int(b*n)]; sweep([p+V((-.05,0,0)) for p in L_],cutbox(1,1,.3),main,R,'plate',scale=lambda t,a=a:((.42-.26*a)*(.75+.25*sin(pi*t)),(.36-.22*a)*(.75+.25*sin(pi*t))),bevel=.006); i=int(b*n)-1; p=C[i]; horn([p+V((-.08,0,0)),p+V((-.30,0,s*.10)),p+V((-.40,0,s*.42))],.075,trim,8,.6)
        sweep([p+V((.0,-.17+.10*i/n,0)) for i,p in enumerate(C)][6:-6],ring2(1,8),lit,R,'heat',scale=lambda t:.026*(1-t*.5),bevel=0)
        plated([(-.26,s*.20,X),(.26,s*.20,X),(.22,s*.56),(.0,s*1.0,X),(-.28,s*.60)][::s],second,R,F,.17,.05,trim,.020,puff=.03); mark('flame',F,-.01,s*.48,.17,.24,lit,trim)
    grip_(.24,.15,hide); string_(.72,2.42,lit,.020); bowshot('ff8030',5.7,aim=(-.06,0,.0))
def smouldering_branch():
    # a branch from the burnt orchard: charcoal outside, fire in the cracks
    q=random.Random(5); sweep(curve([(0,0,-5),(.05,0,-2.4),(-.04,.0,-1.0),(.04,0,-.1)],14),ring2(1,16),coal,R,'stem',scale=lambda t:.115+.05*t+.02*sin(t*50),bevel=0,angle=80)
    A=[[(0,0,-.35),(-.30,-.05,.30),(-.62,0,.90),(-.48,.05,1.50),(-.78,0,2.0)],[(0,0,-.35),(.32,.05,.20),(.70,0,.65),(.66,-.05,1.20),(1.02,0,1.62)],[(0,0,-.3),(.05,.18,.5),(-.02,.12,1.15),(.22,.05,1.75)],[(-.52,0,.72),(-.88,-.1,.92),(-1.14,0,1.36)],[(.62,0,.60),(1.0,-.1,.62),(1.30,0,.96)],[(-.12,0,-.60),(-.42,-.1,-.42),(-.55,-.05,-.10)]]
    for k,P in enumerate(A):
        C=curve(P,12); w=(.17,.17,.14,.09,.09,.08)[k]; sweep([p+V((.02*sin(i*.9),.02*cos(i*.7),0)) for i,p in enumerate(C)],ring2(1,12),coal,R,'branch',scale=lambda t:w*(1-t)**.7+.012+.008*sin(t*30),bevel=0,angle=80); [ball_(C[-1-i],.05-.010*i,V((0,-1,0)),lit,R) for i in range(3)]
        for _ in range(4 if k<3 else 2): i=q.randrange(2,int(len(C)*.7)); L_=C[i:i+int(len(C)*.3)]; ph=q.uniform(3.7,5.7); sweep([p+V((cos(ph+j*.12),sin(ph+j*.12),0))*(w*(1-(i+j)/len(C))**.7+.010) for j,p in enumerate(L_)],ring2(1,8),lit,R,'crack',scale=lambda t:.024*sin(pi*min(1,t+.06))+.003,bevel=0) if len(L_)>3 else None
    globe((0,-.04,.72),.27,lit); [sweep(curve([(.18*cos(a),.18*sin(a),.36),(.33*cos(a),.33*sin(a)-.04,.70),(.17*cos(a),.17*sin(a),1.06)],8),ring2(1,10),coal,R,'finger',scale=lambda t:.055-.02*t,bevel=0) for a in [2*pi*k/6+.3 for k in range(6)]]; lamp_(0,-.6,.7,20,'ff9040')
    for z,m in((-.80,main),(-1.10,main),(-2.5,main)): cap_(z,.17,m,.10,1.25,24); ringat(z,.215,.022,trim)
    wrap(-2.3,-1.25,.155,hide,.08); q=random.Random(9); embers(lambda x,z:(V((x,-.25,z)),V((0,-1,0))),0,1.2,.6,.6,26,.018,4); studio(R,'ff8030',turn=(6,16,-10),wide=4.9,aim=(.20,0,.48))
def gate_warden_s_breastplate():
    def f(S,K): crack(S,[(-.62,.55),(-.50,.30),(-.58,.10),(-.42,-.16)],.125); crack(S,[(.70,.30),(.58,.08),(.66,-.14),(.50,-.34)],.125); embers(S,0,-.45,.6,.1,18,.02,3,.12)
    plate('flame','ff8030','slabs','bands','horned','gorget','tassets',extra=f)
def sootstalker_jerkin():
    def f(S,K): embers(K,0,-2.1,1.4,.08,36,.022,3,.03)
    jerkin('flame','ff8030','flap','pads','cloth',-2.35,.16,2,pouches=1,extra=f,hood=True)
def scorched_vestments():
    def f(S,M_): embers(S,0,-1.9,1.2,.18,30,.022,5,.05)
    robe('flame','ff8030','plates','high','torn','panel',None,amp=.07,extra=f)
def slagwalker_greaves():
    def f(S,s): crack(S,[(.25*s,-1.0),(.10*s,-1.22),(.24*s,-1.42),(.08*s,-1.72)],.125); embers(S,0,-1.8,.5,.1,14,.02,3+s,.12)
    greaves('flame','ff8030','slabs','spike','plate',extra=f)
def coalrunner_leathers():
    trousers('flame','ff8030','metal',True,3,'studs')
def emberthread_leggings():
    def f(S,s): pass
    leggings('flame','ff8030','torn',True,1.15,'wraps',torn=.12)
def ring_of_falling_sparks():
    B=hoop((.17,.28),(.09,.14),main); edges(B,.80,.020); crack(B,[(2.15,-.1),(2.4,.15),(2.65,-.12),(2.9,.1)],.0,.02); crack(B,[(1.0,.1),(.75,-.15),(.5,.12),(.25,-.1)],.0,.02)
    # a burst of hot splinters caught in three hooks of bronze
    q=random.Random(4); em=crystal('em','d85a08',.25,.10,1.4); globe((0,0,1.72),.20,lit)
    for k in range(26): d=V((q.gauss(0,1),q.gauss(0,1),q.gauss(.45,1))).normalized(); l=q.uniform(.30,.78); shard(V((0,0,1.72))+d*.10,d,l,q.uniform(.045,.085),em if k%3 else lit,5,turn=q.uniform(0,60))
    turned([(.20,1.22),(.34,1.30),(.38,1.40),(.32,1.46)],trim,R,24,'cup',bevel=.008); [horn([(.32*cos(a),.32*sin(a),1.38),(.52*cos(a),.52*sin(a),1.62),(.46*cos(a),.46*sin(a),1.96)],.062,trim,8,.55) for a in [2*pi*k/5+.4 for k in range(5)]]; lamp_(0,-.5,1.8,5,'ff9040'); ringshot('ff8030',(28,-10,24),4.8,(.05,0,.46))
def still_warm_cinder():
    # a lump of the gate's own beam, held in tongs of bronze
    q=random.Random(6); bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=6,radius=1)
    for v in bm.verts: n=v.co.copy(); a=NO.noise(n*1.6+V((3,1,2))); b=NO.noise(n*4+V((1,7,2))); c=1-abs(NO.noise(n*2.3+V((5,2,9))))*2; v.co=n*(1+.22*a+.07*b-.16*max(0,c-.80)/.20)*1.0; v.co.x*=.95; v.co.z*=1.05
    put('cinder',bm,coal,R,bevel=0,angle=80); globe((0,0,0),.905,lit,(.96,1,1.04)); lamp_(0,-1.6,-.2,10,'ff8030')
    for k in range(4):
        a=2*pi*k/4+.75; c,s_=cos(a),sin(a); sweep(curve([(.30*c,.30*s_,-1.55),(.95*c,.95*s_,-1.15),(1.22*c,1.22*s_,-.35),(1.12*c,1.12*s_,.35),(.92*c,.92*s_,.62)],10),cutbox(1,1,.25),trim,R,'claw',scale=lambda t:(.17-.09*t,.13-.06*t),bevel=.006); ball_(V((1.20*c,1.20*s_,-.40)),.085,V((c,s_,0)),trim2,R)
    turned([(.60,-1.85),(.72,-1.80),(.70,-1.68),(.40,-1.60),(.32,-1.48),(.40,-1.36),(.002,-1.34)],main,R,8,'foot',bevel=.014); ringat(-1.74,.72,.030,trim); embers(front(-1.0),0,1.2,.35,.25,16,.022,3); studio(R,'ff8030',turn=(10,8,-14),wide=4.6,aim=(0,0,-.25))
def ember_of_second_chances():
    # a flame of glass standing in a small brazier with wings: somebody gets up again
    fl=crystal('fl','d85a08',.25,.08,1.4)
    def fire(w,h,m,x=0,ph=0,y=0): bm=bmesh.new(); G=[[bm.verts.new((x+.22*w*sin(t*4.4+ph)*t+w*(sin(pi*min(1,t**.72)))**.9*(1-.30*t)*cos(a)*1.0,y+w*.55*(sin(pi*min(1,t**.72)))**.9*(1-.30*t)*sin(a),h*t-.35)) for a in [2*pi*j/24 for j in range(24)]] for t in [.01+.985*i/30 for i in range(31)]]; [bm.faces.new((a[j],a[(j+1)%24],b[(j+1)%24],b[j])) for a,b in zip(G,G[1:]) for j in range(24)]; bm.faces.new(G[0]); bm.faces.new(G[-1]); put('fire',bm,m,R,bevel=0,angle=80)
    fire(.58,2.1,fl); fire(.30,1.45,lit,.02,.3); fire(.30,1.25,fl,-.48,1.2,-.05); fire(.28,1.05,fl,.50,-.9,-.05); lamp_(0,-.7,.4,14,'ff9040')
    turned(smooth_([(.10,-1.02),(.34,-.94),(.66,-.70),(.82,-.38),(.86,-.22)])+[(.78,-.22),(.70,-.40),(.002,-.52)],main,R,48,'bowl',bevel=0,angle=60); ringat(-.22,.83,.050,trim); BF=lambda x,z:(lambda q:(V((q*sin(x),-q*cos(x),z)),V((sin(x),-cos(x),-.5)).normalized()))(lerp(z,((-1,.12),(-.9,.42),(-.7,.67),(-.38,.83),(-.2,.87)))); [scroll(s*.15,-.55,.42,0 if s>0 else pi,s,BF,.0,trim,R,.018,2) for s in(1,-1)]; mark('flame',BF,0,-.56,.13,.02,trim,trim)
    for s in(1,-1):
        for k in range(5): a=rad(12+17*k); L_=.95-.07*k; o=V((s*.82,0,-.42)); d=V((s*cos(a),0,sin(a))); n=V((-d.z,0,d.x))*s; g=lambda u,v:((o+d*u+n*v).x,(o+d*u+n*v).z); plated([g(0,-.06)+(X,),g(L_*.55,-.10),g(L_,.03)+(X,),g(L_*.55,.09),g(0,.06)+(X,)][::s],(second,main)[k%2],R,front(.0),.03*k,.035,trim,.012,groove=False,puff=.01)
        disc(front(0),s*.86,-.40,.10,.13,trim2)
    turned([(.10,-1.02),(.16,-1.10),(.10,-1.20),(.36,-1.34),(.50,-1.38),(.52,-1.48),(.40,-1.50)],trim2,R,32,'foot',bevel=.008); studio(R,'ff8030',turn=(8,0,-12),wide=4.6,aim=(0,0,.12))
