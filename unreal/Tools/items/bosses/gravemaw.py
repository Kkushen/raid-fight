# Barrow's graveyard: old bone, coffin oak, green bronze, mourning violet and black.
theme(('52504a','b4aea0','2e3428'),('302e30','8e8a88','30382c'),('8c7a4c','d6c68c','4a5638'),('a49c86','ece6d0','5c5a48'),'3a2e28','28222e','4a3a58','3e3026',('9a5cff','e8d4ff',1.1),bone='a89c80',fur='34302e')
dirt=metal('dirt','2c241c',.9,'5a4c3c',grime='0c0a08',metallic=0,scratch=0,dents=1.6,micro=1.4)
def bone_(P,q,m=None,ends=(1,1),n=14):
    """A long bone along P: a shaft with a head and two knuckles at each end"""
    m=m or bone; C=curve([tuple(V(p)) for p in P],10); sweep(C,ring2(1,n),m,R,'bone',scale=lambda t:q*(1+.75*abs(2*t-1)**5),bevel=0,angle=80)
    for e,f in((C[0],C[0]-C[3]),(C[-1],C[-1]-C[-4])):
        if (e is C[0] and not ends[0]) or (e is C[-1] and not ends[1]): continue
        f=f.normalized(); s=V((-f.z,0,f.x)); [globe(tuple(e+s*k*q*1.05+f*q*.35),q*1.28,m,(1,1,1)) for k in(1,-1)]
def coffin_lid_shield():
    B=dome_(.22,2.2); P=[(-.52,-2.05,X),(.52,-2.05,X),(1.08,.85,X),(.62,1.75,X),(-.62,1.75,X),(-1.08,.85,X)]; q=random.Random(3)
    edge=lambda z:.52+(z+2.05)*(.56/2.9) if z<.85 else 1.08-(z-.85)*(.46/.9)
    for i in range(6): 
        x0=-1.08+.36*i; x1=x0+.345; pts=[]
        for a,b in((x0,-1),(x1,-1),(x1,1),(x0,1)):
            z=-2.0
            if b<0:
                while edge(z)<abs(a)-.0 and z<.85: z+=.05
            else:
                z=1.72
                while edge(z)<abs(a) and z>.8: z-=.05
            pts.append((a,z+q.uniform(-.03,.03),X))
        plated(pts,(oak,oakx)[i%2],R,B,-.02+.02*(i%2),.10,None,groove=False,puff=.01,sharp=3)
    roll(fine_([(x,z) for x,z,_ in P],5),B,.08,.075,main,R); roll(fine_([(x*.90,z*.93) for x,z,_ in P],5),B,.12,.022,trim,R)
    for z in(-1.35,.35): w=edge(z)-.04; plated([(-w,z-.11,X),(w,z-.11,X),(w,z+.11,X),(-w,z+.11,X)],second,R,B,.10,.05,trim,.018,groove=False,puff=.01); [stud(B,x,z,.16,.055,trim2) for x in(-w+.12,-w*.45,w*.45,w-.12)]
    # whoever is inside looks out of a ring of bone
    plaque(B,0,.72,.10,.52,black); [bone_([B(.60*cos(a)*1.0,.72+.60*sin(a))[0]+V((0,-.20,0)),B(.60*cos(a+.38),.72+.60*sin(a+.38))[0]+V((0,-.23,0)),B(.60*cos(a+.76),.72+.60*sin(a+.76))[0]+V((0,-.20,0))],.055) for a in [2*pi*k/7 for k in range(7)]]
    p,nn=B(0,.80); skull3(p+V((0,-.26,.0)),(0,-.12,1),.46,bone,lit); [bone_([B(s*.40,-1.12)[0]+V((0,-.22,0)),B(-s*.40,-.30)[0]+V((0,-.26,0))],.070) for s in(1,-1)]
    [horn([B(x,-2.0)[0]+V((0,-.06,0)),B(x*1.15,-2.2)[0],B(x*1.1,-2.42)[0]],.07,main,6,.8) for x in(-.4,0,.4)]; studio(R,'a070ff',turn=(4,0,-24),wide=5.4,aim=(0,0,-.15))
def bonecrusher():
    def one():
        # a tombstone on a pole, roped with chain, its name worn off by use
        st=metal('st','4c4a46',.85,'8c887c',grime='141612',metallic=0,scratch=.2,dents=1.5,micro=1.2,tint='3c4236'); P=[(-.62,-.80,X),(.62,-.80,X),(.62,.45,X),(.46,.86),(0,1.05),(-.46,.86),(-.62,.45,X)]; F=front(-.36); PW=swept(P); bm=bmesh.new(); G=[[bm.verts.new((x*k,y,z*k)) for x,z in PW] for y,k in((-.40,.96),(-.34,1),(.34,1),(.40,.96))]; n=len(PW); [bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for a,b in zip(G,G[1:]) for i in range(n)]; bm.faces.new(G[0]); bm.faces.new(G[-1]); T=at(0,0,.30,rz=0); o=put('stone',bm,st,R,bevel=.02,angle=30); o.matrix_local=T
        Z=lambda x,z:(V((x,-.40,z+.30)),V((0,-1,0))); roll([(x*.80,z*.80) for x,z in PW],Z,.0,.028,trim,R); mark('skull',Z,0,.36,.30,.02,bone,trim); [line(Z,[(-.32+.03*k,-.18-.17*k),(0,-.17-.17*k),(.32-.05*k,-.19-.17*k)],.004,.022,black,k=.6) for k in range(3)]
        for s in(1,-1): plated([(s*.72,-.42,X),(s*.72,.02,X),(s*.60,.02,X),(s*.60,-.42,X)][::s],main,R,front(-.44),.0,.05,trim,.02,groove=False,puff=0) if False else None
        for z in(.16,-.34): sweep([V((.70*a,.47*b,z+.30)) for a,b in [(p[0]*1.0,p[1]*1.0) for p in cutbox(2,2,.18)]+[(p[0],p[1]) for p in cutbox(2,2,.18)][:1]],cutbox(.16,.07,.02),main,R,'strap',up=V((0,0,1)),bevel=.006) if False else chain([(-.70,-.10,z+.42),(-.45,-.48,z+.34),(0,-.50,z+.28),(.45,-.48,z+.34),(.70,-.10,z+.42)],.065,second)
        turned([(.16,-1.05),(.30,-.95),(.26,-.78),(.42,-.62),(.36,-.50)],second,R,8,'neck',bevel=.012); haft(-4.6,-.8,.14,oak,(-1.15,-1.38),((-4.0,-1.55),)); [horn([(s*.50,0,1.12),(s*.62,-.02,1.40),(s*.50,-.02,1.70)],.11,trim2,8,.55) for s in(1,-1)]; [ball_(V((s*.66,-.30,-.06)),.06,V((s,-.4,0)).normalized(),trim2,R) for s in(1,-1)]
    grp(one,at(-.12,0,-.02,rz=-22)); studio(R,'a070ff',turn=(-6,30,-10),wide=5.0,aim=(.12,0,.14))
def last_rites():
    def one():
        blade([(-.20,-.45,X),(.16,-.45,X),(.18,-.1,X),(.52,.05,X),(.56,1.70,X),(.40,1.92),(-.22,1.98,X),(-.22,.6)],.085,main,steel,.12,sharp=6); f=front(0); plaque(f,.0,1.62,.075,.11,black,trim,.02); mark('skull',f,.12,.72,.24,.10,trim,trim); [line(f,[(-.12,.02+.16*k),(.0,.05+.16*k),(.10,.03+.16*k)],.10,.012,trim,k=.7) for k in range(2)]
        bone_([(-.38,0,-.58),(0,-.02,-.56),(.38,0,-.58)],.095); wrap(-1.62,-.68,.11,cloth2,.07); shaft(-1.7,-.6,.10,black); skull3((0,-.02,-1.84),(0,-.1,1),.20,bone,lit); chain([(.0,0,-2.0),(.08,-.03,-2.2),(.02,0,-2.42)],.040,trim)
    two(one,34,.14,.26,.05); studio(R,'a070ff',turn=(6,0,-10),wide=4.9,aim=(0,0,.02))
def sinew_bow():
    F=front(0)
    for s in(1,-1):
        # two ribs and a thigh bone per arm, bound with sinew
        bone_([(.02,0,s*.30),(-.20,0,s*.90),(-.18,0,s*1.45)],.115,ends=(0,1)); C=curve([(-.20,0,s*1.40),(-.10,0,s*1.85),(.30,0,s*2.24),(.62,0,s*2.36)],12); sweep(C,ring2(1,14),bone,R,'rib',scale=lambda t:(.13-.06*t,.10-.05*t),bevel=0,angle=80); horn([C[-3],C[-1]+V((.10,0,s*.12)),C[-1]+V((.10,0,s*.42))],.075,trim2,8,.6)
        for z,w in((.62,.155),(1.12,.150),(1.52,.175)): D_=curve([(.02,0,s*.30),(-.20,0,s*.90),(-.18,0,s*1.45),(-.17,0,s*1.62)],10); i=min(range(len(D_)),key=lambda i:abs(abs(D_[i].z)-z)); [sweep([D_[i]+V((w*cos(a),w*sin(a),s*.045*(k-2)+.02*cos(a*1+k))) for a in [2*pi*j/24 for j in range(24)]],ring2(.024,6),hide3,R,'sinew',close=True,up=V((0,0,1)),bevel=0,angle=80) for k in range(5)]
        for k in range(4): t=.10+.24*k; p=C[int(t*(len(C)-1))]; horn([p,p+V((-.20,0,s*.16)),p+V((-.20,0,s*.40))],.050-.006*k,bone,8,.6)
        plated([(-.22,s*.20,X),(.22,s*.20,X),(.20,s*.50),(.0,s*.82,X),(-.24,s*.52)][::s],second,R,F,.16,.05,trim,.018,puff=.03); mark('skull',F,-.01,s*.45,.16,.23,bone,trim)
    grip_(.24,.145,cloth2); string_(.58,2.32,hide3,.020); bowshot('a070ff',5.4,aim=(-.02,0,0))
def femur_of_command():
    # one very large thigh bone, a crown on it, nobody has asked whose
    bone_([(0,0,-5),(.05,0,-2.4),(-.03,0,-.9),(.0,0,.45)],.17,ends=(0,0),n=18); globe((-.24,0,.66),.33,bone,(1,.95,1)); globe((.26,.02,.58),.27,bone,(1,1,1.05)); globe((0,0,.42),.25,bone,(1.3,.85,1))
    for z,m in((-.62,main),(-.86,main),(-2.75,main)): cap_(z,.235,m,.13,1.12,28); ringat(z,.285,.024,trim)
    wrap(-2.55,-1.05,.20,cloth2,.085); turned([(.30,-.42),(.44,-.36),(.48,-.24),(.42,-.16),(.34,-.12)],second,R,36,'collar',bevel=.010); [horn([(.44*cos(a),.44*sin(a),-.26),(.70*cos(a),.70*sin(a),-.08),(.66*cos(a),.66*sin(a),.26)],.075,trim2,8,.55) for a in [2*pi*k/7+.2 for k in range(7)]]
    C=lambda a,r,z:(r*cos(a),r*sin(a),z); T=at(0,0,.90,ry=0)
    def cr():
        turned([(.44,-.02),(.50,.02),(.50,.22),(.46,.26),(.43,.22),(.43,.02)],trim,R,48,'crown',bevel=.006); ringat(.03,.50,.030,trim2); ringat(.22,.50,.026,trim2); [horn([C(a,.475,.20),C(a,.52,.42),C(a,.56,.64)],.090,trim,6,.9) for a in [2*pi*k/9 for k in range(9)]]; [ball_(V(C(a,.50,.12)),.055,V((cos(a),sin(a),0)),lit,R) for a in [2*pi*(k+.5)/9 for k in range(9)]]
    grp(cr,at(-.04,0,.82,ry=-9)); [kelp_((x,-.24,-.35),l,k) for k,(x,l) in enumerate(((-.16,1.1),(.12,.9)))]; studio(R,'a070ff',turn=(6,22,-10),wide=4.6,aim=(.12,0,.14))
def kelp_(p,l,seed): q=random.Random(seed); C=curve([p,(p[0]+q.uniform(-.12,.12),p[1]-.05,p[2]-l*.5),(p[0]+q.uniform(-.25,.25),p[1],p[2]-l)],8); sweep(C,[(.5*cos(a),.12*sin(a)) for a in [2*pi*i/10 for i in range(10)]],cloth2,R,'rag',scale=lambda t:.15*(1-.3*t),bevel=0,angle=80)
def ossuary_plate():
    def f(S,K): p,nn=S(0,.42); skull3(p+nn*.16+V((0,-.02,-.02)),(0,-.1,1),.30,bone,lit)
    plate('skull','a070ff','ribs','straps','horned','bones','strips',extra=f)
def graverobber_s_coat():
    def f(S,K): [ball_(S(.0,z)[0]+S(0,z)[1]*.12,.055,S(0,z)[1],bone,R) for z in(-.1,-.5)]; rope_(S,[(1.2,.95),(.7,.2),(.0,-.55),(-.9,-1.02)],.10,.055,hide3)
    jerkin('skull','a070ff','flap','pads','high',-2.45,.10,2,pouches=3,extra=f)
def burial_finery():
    robe('skull','a070ff','cape','high','bell','panel','trim',amp=.05)
def gravedigger_s_greaves():
    greaves('skull','a070ff','bone','cap','hide')
def quiet_step_leathers():
    trousers('skull','a070ff','bone',True,4,'lace')
def mourner_s_skirts():
    leggings('skull','a070ff','torn',True,1.4,'wraps',torn=.10)
def bone_button_ring():
    # carved from one bone, a button for a seal, sewn on with four holes
    B=hoop((.22,.36),(.11,.16),bone); [roll([(2*pi*i/170,q) for i in range(170)],B,-.0,.018,black,R) for q in(.74,-.74)]; [line(B,[(pi/2+s*(.62+.16*k),-.18),(pi/2+s*(.68+.16*k),0),(pi/2+s*(.62+.16*k),.18)],.0,.016,black,k=.6) for s in(1,-1) for k in range(6)]
    turned([(.36,1.24),(.62,1.34),(.66,1.44),(.62,1.54),(.50,1.56),(.44,1.50),(.002,1.50)],bone,R,56,'button',bevel=.012); T=up_(1.50); [plaque(T,.15*x,.15*z,-.03,.075,black) for x in(1,-1) for z in(1,-1)]; [sweep(curve([(-.15,-.15*k,1.49),(0,-.15*k,1.62),(.15,-.15*k,1.49)],8),ring2(.040,8),cloth2,R,'thread',bevel=0) for k in(1,-1)]; [sweep(curve([(-.15*k,-.15,1.50),(-.15*k,0,1.64),(-.15*k,.15,1.50)],8),ring2(.034,8),cloth2,R,'thread',up=V((1,0,0)),bevel=0) for k in(1,-1)]; roll(circ(0,0,.56,50),T,.06,.020,trim,R); [skull3(B(pi/2+s*.62,0)[0]+B(pi/2+s*.62,0)[1]*.02,(0,0,1),.001,bone) for s in()]; ringshot('a070ff',(46,-8,26),4.2,(.06,0,.24))
def widow_s_band():
    # a band like a spider that keeps what it holds
    B=hoop((.18,.28),(.09,.14),second); edges(B,.80,.020); vio=gem('vio','6a2ac0',.18,.05); globe((0,0,1.70),.36,vio,(1,.86,.86)); globe((0,-.40,1.56),.20,second,(1,1,.9)); [ball_(V((x,-.58,1.58+z)),.030,V((0,-1,.2)),lit,R) for x,z in((-.06,.02),(.06,.02),(-.11,.08),(.11,.08))]
    turned([(.22,1.24),(.36,1.34),(.40,1.46),(.34,1.52)],trim,R,28,'seat',bevel=.008)
    for s in(1,-1):
        for k in range(4): a=rad(-52+36*k); c=cos(a)*s; y=sin(a); sweep(curve([(.18*c,.18*y-.10,1.52),(.62*c,.62*y-.12,2.02-.05*k),(1.02*c,1.02*y-.12,1.62),(1.16*c,1.16*y-.10,1.08)],10),ring2(1,8),main if k%2 else second,R,'leg',scale=lambda t:.065*(1-t)**.6+.012,bevel=0,angle=80); ball_(V((.62*c,.62*y-.12,2.00-.05*k)),.055,V((0,0,1)),trim,R)
    ringshot('a070ff',(30,-10,24),4.8,(.04,0,.44))
def finger_bone_still_pointing():
    # one finger on a chain: three joints, a ring still on it, a nail
    J=[((-.95,0,-1.05),(-.30,0,-.38)),((-.18,0,-.26),(.38,0,.42)),((.48,0,.54),(.86,0,1.10))]
    for (a,b),q in zip(J,(.20,.165,.13)): a,b=V(a),V(b); C=curve([a,(a+b)/2+V((.02,0,-.03)),b],10); sweep(C,ring2(1,18),bone,R,'joint',scale=lambda t,q=q:q*(1+.55*abs(2*t-1)**3),bevel=0,angle=80); d=(b-a).normalized(); [globe(tuple(e),q*1.5,bone,(1,1.05,.92)) for e in(a,b)]
    horn([(.90,-.02,1.16),(1.06,-.04,1.44),(1.13,-.02,1.72)],.17,bone,12,.9); T=onto((.10,0,.08),(.56,0,.68)); grp(lambda:(turned([(.17,-.10),(.225,-.08),(.225,.08),(.17,.10)],trim,R,40,'ring',bevel=.008),ringat(.08,.225,.020,trim2),ringat(-.08,.225,.020,trim2),turned([(.002,-.02),(.11,.02),(.10,.08),(.05,.13),(.002,.14)],gem('g','6a2ac0',.2),R,8,'gem',mw=onto((0,-.22,0),(0,-1,0)),bevel=.004,smooth=False)),T)
    turned([(.20,-.18),(.33,-.10),(.34,.06),(.28,.14)],main,R,28,'cap',mw=onto((-.98,0,-1.08),(.65,0,.67)),bevel=.010); globe((-1.12,0,-1.24),.16,main); eyelet(-1.24,-1.40,.15,.040,trim); chain([(-1.34,0,-1.50),(-1.55,-.05,-1.15),(-1.42,-.08,-.55),(-1.10,-.05,-.05),(-1.35,0,.55),(-1.95,0,1.15)],.070,second)
    [line(front(-.19),[(-.62+.30*k,-.70+.32*k),(-.58+.30*k,-.62+.32*k),(-.60+.30*k,-.52+.32*k)],.0,.014,black,k=.6) for k in(0,)]; studio(R,'a070ff',turn=(8,4,-16),wide=4.5,aim=(-.10,0,.12))
def borrowed_heartbeat():
    # a heart of dark flesh in a cage of ribs, stitched, and lit from inside
    fl=metal('fl','4a1420',.38,'8a3040',grime='14060a',metallic=0,scratch=0,dents=1.0,micro=.12,tint='3a1030'); bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=5,radius=1)
    for v in bm.verts: x,y,z=v.co; v.co=V((x*(.82-.06*max(0,-z))+.10*(-z)*(z<0),y*.62,z*.94+.10*sin(x*3)))*(1+.05*NO.noise(v.co*2.5))
    put('heart',bm,fl,R,bevel=0,angle=80); H=lambda x,z:(lambda y:(V((x,-y,z)),V((x*.7,-1,z*.5)).normalized()))(.62*math.sqrt(max(.02,1-(x/.86)**2-(z/.98)**2)))
    for p,d,l,w in(((-.30,0,.72),(-.25,0,1),.62,.17),((.08,.05,.80),(.12,.1,1),.82,.20),((.44,0,.66),(.7,-.1,1),.55,.13)): C=curve([p,V(p)+V(d)*l*.5,V(p)+V(d)*l+V((d[0]*.35,0,-.02))],10); sweep(C,ring2(1,16),fl,R,'vessel',scale=lambda t,w=w:w*(1.15-.25*t),bevel=0,angle=80); e=C[-1]; turned([(w*.7,-.06),(w*1.12,-.05),(w*1.16,.05),(w*.72,.08),(w*.6,.0)],trim,R,24,'cap',mw=onto(e,C[-1]-C[-3]),bevel=.006)
    crackx=[(.05,.55),(-.08,.28),(.10,.04),(-.04,-.24),(.08,-.50)]; Q=[]; [Q.extend([(a[0]+(b[0]-a[0])*i/6,a[1]+(b[1]-a[1])*i/6) for i in range(6)]) for a,b in zip(crackx,crackx[1:])]; roll(Q,H,.0,.045,lit,R,close=False,taper=lambda t:.3+sin(pi*t)); [line(H,[(-.16+.02*k,.44-.21*k),(0,.47-.21*k),(.16,.42-.21*k)],.045,.024,hide3,k=.7) for k in range(5)]
    for s in(1,-1):
        for k in range(3): z=.62-.46*k; sweep(curve([(s*.05,.66,z+.15),(s*(.95-.04*k),.30,z+.08),(s*(1.06-.10*k),-.30,z-.06),(s*(.62-.10*k),-.74+.06*k,z-.22),(s*.34,-.80+.10*k,z-.26)],10),[(.5*cos(t),.3*sin(t)) for t in [2*pi*i/12 for i in range(12)]],bone,R,'rib',scale=lambda t:.17-.09*t,bevel=0,angle=80)
    sweep(curve([(0,.72,1.0),(0,.80,.3),(0,.74,-.5),(0,.40,-1.10)],10),ring2(1,12),bone,R,'spine',scale=lambda t:.13+.03*sin(t*50),bevel=0); turned([(.12,-1.45),(.36,-1.38),(.38,-1.24),(.20,-1.10),(.14,-.95)],main,R,28,'foot',bevel=.010); ringat(-1.31,.385,.024,trim); lamp_(0,-1.0,.1,5,'b080ff'); studio(R,'a070ff',turn=(6,4,-20),wide=4.8,aim=(.02,0,.06))
