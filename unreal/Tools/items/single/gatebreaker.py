R=clear(); r=random.Random(3); kit('e02000','ff7a08',1.1)
def secs(L,m,name,bevel=.014):
    """Blocks along X from sections (x, depth, height, corner)"""
    bm=bmesh.new(); G=[[bm.verts.new((x,p[0],p[1])) for p in cutbox(w,h,c)] for x,w,h,c in L]
    for a,b in zip(G,G[1:]):
        for j in range(8): bm.faces.new((a[j],a[(j+1)%8],b[(j+1)%8],b[j]))
    bm.faces.new(G[0]); bm.faces.new(G[-1]); return put(name,bm,m,R,bevel=bevel)
# the ram: waisted behind, heavy in front, ending in a worn beak
secs([(-.74,.62,.96,.14),(-.55,.74,1.08,.17),(.1,.70,1.02,.16),(.48,.80,1.16,.18)],black,'core')
secs([(.46,.84,1.20,.18),(.52,.96,1.34,.21),(.62,.98,1.38,.21),(.70,.90,1.28,.2)],bronze,'collar'); 
secs([(.66,.88,1.24,.19),(.80,1.00,1.44,.22),(.98,1.14,1.62,.25),(1.30,1.16,1.64,.26),(1.36,1.12,1.60,.25)],graph,'ram',.022)
secs([(1.34,1.06,1.54,.24),(1.38,1.18,1.68,.27),(1.54,1.14,1.66,.26),(1.76,.74,1.44,.17),(1.86,.52,1.28,.12)],steel,'beak',.03)
def bead(x,w,h,c,q,m): 
    P=[(p[0],p[1]) for p in cutbox(w,h,c)]; f=lambda a,b:(V((x,a,b)),V((0,a/(w/2),b/(h/2))).normalized()); Q=[]
    for i in range(8): a,b=V(P[i]),V(P[(i+1)%8]); Q+=[tuple(a.lerp(b,t/6)) for t in range(6)]
    roll(Q,f,0,q,m,R,'bead',flatk=1)
for x,w,h,c,q in((.50,.95,1.33,.2,.034),(.68,.94,1.33,.2,.034),(.98,1.15,1.63,.25,.030),(1.20,1.16,1.64,.26,.030),(1.36,1.16,1.65,.26,.036)): bead(x,w,h,c,q,gold)
for f in(1,-1):
    mw=M.Scale(f,4,(0,1,0)); fl=lambda y:(lambda x,z:(V((x,y,z)),V((0,-1,0))))
    # panel on the ram with leafwork, rivets round it
    plated([(1.03,-.52,1),(1.17,-.52,1),(1.17,.52,1),(1.03,.52,1)],bronze,R,fl(-.575),-.02,.035,gold,.014,mw=mw,groove=False)
    for z in(-.36,-.12,.12,.36): o=ball_(V((1.10,-.60,z)),.036,V((0,-1,0)),steel,R); o.matrix_local=mw@o.matrix_basis
    # crescents round the furnace, laid over each other, that run out into the collar
    for u in(1,-1):
        for q0,q1,a0,a1,m,h in((.40,.60,-.02,1.05,graph,.0),(.375,.49,.10,.86,steel,.05)):
            n_=16; O1=[(-.04+q1*(1.12 if a0<0 else 1.05)*math.cos(pi*(a0+(a1-a0)*i/n_)),min(.545,q1*math.sin(pi*(a0+(a1-a0)*i/n_)))*u,1 if i in(0,n_) else 0) for i in range(n_+1)]; O2=[(-.04+(q0+(q1-q0)*.55*abs(2*i/n_-1)**3)*math.cos(pi*(a0+(a1-a0)*i/n_)),(q0+(q1-q0)*.55*abs(2*i/n_-1)**3)*math.sin(pi*(a0+(a1-a0)*i/n_))*u) for i in range(n_-1,0,-1)]
            plated((O1+O2)[::-u],m,R,fl(-.36),h,.05,bronze if m is graph else gold,.018,mw=mw,groove=False,puff=.02)
    ring_=[(-.04+.30*math.cos(a),.30*math.sin(a)) for a in [2*pi*i/48 for i in range(48)]]
    turned([(.36,.0),(.36,.10),(.33,.14),(.27,.14),(.25,.08),(.25,.0)],bronze,R,40,'port',mw=mw@at(-.04,-.36,0,rx=90),bevel=.006); roll(ring_,fl(-.36),.145,.020,gold,R,mw=mw)
    turned([(.26,.02),(.26,.045)],lit,R,40,'embers',mw=mw@at(-.04,-.36,0,rx=90),bevel=0)
    for i in range(5): stack([(-.04+(i-2)*.105-.022,-.27),(-.04+(i-2)*.105+.022,-.27),(-.04+(i-2)*.105+.022,.27),(-.04+(i-2)*.105-.022,.27)],[(0,.05),(0,.10),(.010,.115)],black,R,'rib',mw=mw@at(0,-.36,0),bevel=.006)
    for k in range(8): a=2*pi*(k+.5)/8; o=ball_(V((-.04+.30*math.cos(a),-.50,.30*math.sin(a))),.018,V((0,-1,0)),steel,R); o.matrix_local=mw@o.matrix_basis
# back: three heavy cooling rings and a spike
for i in range(3): x=-.80-.13*i; secs([(x-.045,.66-.08*i,1.0-.10*i,.15),(x-.03,.72-.08*i,1.06-.10*i,.16),(x+.03,.72-.08*i,1.06-.10*i,.16),(x+.045,.66-.08*i,1.0-.10*i,.15)],graph if i%2==0 else steel,'fin',.008)
secs([(-1.12,.36,.60,.09),(-.6,.44,.70,.1)],lit,'heat',0)
secs([(-1.62,.05,.07,.012),(-1.34,.20,.30,.05),(-1.18,.44,.68,.11),(-1.11,.48,.72,.12)],steel,'spike')
# ridge on top, swept forward
for w,m,k in((.30,graph,1),(.16,bronze,1.18)):
    P=[(-.66,.50,1),(-.50,.50+.12*k),(-.10,.50+.20*k),(.30,.50+.26*k),(.78,.50+.44*k,1),(.52,.62,1),(.46,.50,1)]; O=swept(P); o=stack(O,[(0,-w/2),(0,w/2-.02),(.02,w/2)],m,R,'ridge',bevel=.010)
# handle: langets, a shaft with bands, leather bound crosswise
H=at(-.04)
turned([(.20,-.92),(.17,-.80),(.21,-.68),(.30,-.60),(.32,-.52),(.28,-.48)],bronze,R,8,'socket',bevel=.012,mw=H)
for k in range(2): plated([(-.13,-.60,1),(.13,-.60,1),(.10,-.95),(0,-1.45,1),(-.10,-.95)],graph,R,fl(-.15),.02,.045,gold,.016,mw=H@M.Rotation(k*pi+pi/8*0,4,'Z'))
turned([(.125,-4.8),(.125,-.7)],black,R,10,'shaft',mw=H,bevel=.006)
for z in(-1.52,-1.60): turned([(.14,z-.04),(.175,z-.02),(.175,z+.02),(.14,z+.04)],bronze,R,24,'band',mw=H,bevel=.006)
P=[V((math.cos(t*2*pi*26)*.128,math.sin(t*2*pi*26)*.128,-1.66-2.6*t)) for t in [i/900 for i in range(901)]]; sweep(P,[(x*.40,y) for x,y in ring2(.066,10)],hide,R,'wrap',up=V((0,0,1)),bevel=0,angle=80).matrix_local=H
P=[V((math.cos(-t*2*pi*3)*.172,math.sin(-t*2*pi*3)*.172,-1.66-2.6*t)) for t in [i/300 for i in range(301)]]; sweep(P,cutbox(.035,.05,.01),bronze,R,'thong',up=V((0,0,1)),bevel=0).matrix_local=H
studio(R,'ff6a20',turn=(-14,28,-30),wide=4.5,aim=(.05,0,-.20))
