# The valley gate: tarred oak, black iron straps, bronze nails, faded banners. Kin to a door, never pretty.
theme(('7d7f82','d9dcde','6c665d'),('4b4d51','b2b2b0','5a4b3e'),('9a7246','e6c08a','6e4f30'),('80603a','cfa570','54402a'),'503823','4a3f33','7a2a1e','523b28',('e07a18','ffc870',1.1))
def shield_of_the_broken_gate():
    B=lambda x,z:(V((x,-.30*(1-(x/1.5)**2),z)),V((x*.27,-1,0)).normalized()); q=random.Random(4)
    # five boards of the gate, the right ones snapped off
    top=(1.62,1.80,1.70,1.28,.72); lo=(-1.25,-1.75,-2.12,-1.78,-1.18)
    for i in range(5):
        x=-1.32+.53*i; j=[(x+.51*k/5,top[i]+(q.uniform(-.22,.22) if i>2 else q.uniform(-.03,.03)),X) for k in range(6)]; plated([(x,lo[i]+(.18 if i<2 else 0),X),(x+.51,lo[i]+(.18 if i>2 else 0),X)]+j[::-1],oak,R,B,.0,.13,None,groove=False,puff=.02,sharp=3)
    # straps of iron with bronze nails, two of them forged as hinges that open into a leaf
    for z,x1 in((.95,.98),(-.62,1.36)):
        plated([(-1.42,z-.15,X),(x1-.35,z-.13),(x1-.12,z-.30),(x1+.14,z,X),(x1-.12,z+.30),(x1-.35,z+.13),(-1.42,z+.15,X)],second,R,B,.15,.06,trim,.022,groove=False,puff=.01)
        for k in range(6): stud(B,-1.22+.40*k,z,.215,.062,trim2)
    plated([(-1.46,-1.22,X),(-1.22,-1.22,X),(-1.22,1.66,X),(-1.46,1.62,X)],second,R,B,.13,.08,trim,.018,groove=False,puff=0)
    # the lock is the boss: a round plate, a ring to knock with
    disc(B,-.12,.15,.17,.52,main,((1,-.2),(1,.10),(.92,.22),(.74,.24),(.66,.18),(.30,.20),(.25,.42),(.10,.50),(.002,.51)),48); roll(circ(-.12,.15,.51,60),B,.20,.045,trim,R)
    for k in range(10): stud(B,-.12+.43*cos(2*pi*k/10),.15+.43*sin(2*pi*k/10),.28,.045,trim2)
    p,nn=B(-.12,.12); sweep([p+nn*.44+V((.34*sin(a),-.05*cos(a),-.30+.34*cos(a))) for a in [2*pi*i/48 for i in range(48)]],ring2(.055,12),trim,R,'ring',close=True,bevel=0,angle=80)
    # three claw marks of the one who broke it
    for i in range(3): line(B,[(.52+.2*i,.62-.05*i),(.36+.2*i,.18),(.30+.2*i,-.34+.04*i)],.135,.040,black,k=.05)
    studio(R,'ff9a3c',turn=(4,-10,-26),wide=5.3,aim=(0,0,-.12))
def battering_beam():
    # a gate beam shod with an iron ram's head
    def one():
        o=sweep([(x,0,0) for x in(-1.9,-1.2,-.4,.5,.9)],[(p[0],p[1]) for p in cutbox(.98,.98,.16)],oakx,R,'beam',up=V((0,0,1)),bevel=.03)
        for x in(-1.55,-.62,.28):
            sweep([(x-.13,0,0),(x+.13,0,0)],cutbox(1.08,1.08,.18),second,R,'band',up=V((0,0,1)),bevel=.02)
            for s in(1,-1):
                for z in(-.30,0,.30): ball_(V((x,-.54*s,z)),.065,V((0,-s,0)),trim2,R)
        rings=[(.42,1.12,.2),(.56,1.24,.22),(.74,1.24,.22),(.80,1.14,.2)]; bm=bmesh.new(); G=[[bm.verts.new((x,p[0],p[1])) for p in cutbox(w,w,c)] for x,w,c in rings]
        for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[(j+1)%8],b[(j+1)%8],b[j])) for j in range(8)]
        bm.faces.new(G[0]); bm.faces.new(G[-1]); put('collar',bm,trim,R,bevel=.02)
        rings=[(.78,1.16,.2),(1.0,1.22,.22),(1.25,1.08,.22),(1.62,.72,.16),(1.86,.50,.12),(1.93,.40,.10)]; bm=bmesh.new(); G=[[bm.verts.new((x,p[0],p[1])) for p in cutbox(w,w*1.05,c)] for x,w,c in rings]
        for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[(j+1)%8],b[(j+1)%8],b[j])) for j in range(8)]
        bm.faces.new(G[0]); bm.faces.new(G[-1]); put('snout',bm,main,R,bevel=.03)
        for s in(1,-1):   # the ram's horns curl at its sides
            P=[]
            for i in range(9): a=2.2-i*.75; k=.52-.045*i; P.append((1.02+k*cos(a)*.95,-s*(.60+.05*i),.12+k*sin(a)))
            ringed(P,.20,trim2,10,.55,16); plated([(1.30,.18,X),(1.52,.24),(1.56,.10),(1.34,.04,X)][::1],black,R,lambda x,z:(V((x,-s*(.56-(x-1.25)*.5),z)),V((.4,-s,0)).normalized()),.0,.03,trim,.014,groove=False,puff=0)
        cutb=None; turned([(.17,-4.2),(.17,-.40)],oak,R,18,'haft'); turned([(.24,-.78),(.27,-.72),(.27,-.52),(.24,-.46)],second,R,20,'socket',bevel=.01); wrap(-3.9,-1.35,.175,hide,.07); [cap_(z,.18,trim2) for z in(-1.24,-1.02)]
    grp(one,at(-.35,0,.25)); studio(R,'ff9a3c',turn=(-12,26,-32),wide=5.0,aim=(-.12,0,-.10))
def hinge_iron_blades():
    def one():
        # the leaf of a hinge, ground sharp: one long edge, the knuckles as a guard
        blade([(-.20,-.55,X),(.24,-.55,X),(.25,.3),(.36,1.2),(.33,1.85),(-.14,2.62,X),(-.10,2.0),(-.06,1.4),(-.16,.5)],.075,second,main,.07,sharp=16)
        for s in(1,-1):   # the strap of the hinge runs up the blade and ends in a leaf
            mw=M.Scale(s,4,(0,1,0)); f=lambda x,z:(V((x+.05+.10*max(0,z)**1.3*.55,0,z)),V((0,-1,0))); plated([(-.11,-.50,X),(.11,-.50,X),(.085,.45),(.15,.70),(.05,.86),(.0,1.22,X),(-.05,.86),(-.15,.70),(-.085,.45)],second,R,f,.085,.035,trim,.014,groove=False,puff=.008,mw=mw,step=.05)
            for z in(-.30,.05,.40): ball_(V((.05+.055*max(0,z)**1.3,-.125*s,z)),.048,V((0,-s,0)),trim2,R)
            roll([(.17+.0*i+.05*sin(i/14),1.15+.05*i) for i in range(16)],lambda x,z:(V((x-.02*max(0,z-1.5)*4,0,z)),V((0,-1,0))),.083,.013,trim,R,close=False,taper=lambda t:.2+sin(pi*t),mw=mw)
        for i in range(4): sweep([(-.42+.24*i,0,-.64),(-.42+.24*i+.21,0,-.64)],ring2(.155,24),(second,trim)[i%2],R,'knuckle',up=V((0,0,1)),bevel=.014)
        turned([(.05,-.52),(.05,.52)],black,R,16,'pin',mw=at(-.02,0,-.64,ry=90)); [turned([(.09,-.05),(.11,0),(.07,.06),(.002,.075)],trim2,R,16,'nut',mw=at(-.02+s*.53,0,-.64,ry=90*s)) for s in(1,-1)]
        o=shaft(-1.75,-.75,.10,black); wrap(-1.68,-.84,.105,hide,.055); cap_(-1.76,.13,trim2,.09,1.35); sweep([V((.17*cos(a),0,-1.98+.17*sin(a))) for a in [2*pi*i/30 for i in range(30)]],ring2(.040,10),trim,R,'eye',close=True,bevel=0,angle=80)
    grp(one,at(.12,.25,-.10,ry=-36)); grp(one,at(-.10,-.22,-.10,ry=36)@M.Scale(-1,4,(1,0,0))); studio(R,'ff9a3c',turn=(6,0,-14),wide=5.2,aim=(0,0,.12))
def gatewatch_bow():
    F=front(0)
    for s in(1,-1):
        L_=curve([(.10,0,s*.20),(-.14,0,s*.75),(-.10,0,s*1.40),(.26,0,s*2.02),(.62,0,s*2.34),(.60,0,s*2.62)],14); n=len(L_)
        sweep(L_,[(.5*cos(a),.5*sin(a)) for a in [2*pi*i/20 for i in range(20)]],oak,R,'limb',scale=lambda t:(.40-.20*t,.30-.13*t),bevel=0,angle=80)
        # the back is laid with horn, iron bands hold the two together
        sweep([p+V((-.13*(1-.4*i/n),0,0)) for i,p in enumerate(L_)],[(.5*cos(a),.5*sin(a)) for a in [2*pi*i/16 for i in range(16)]],bone,R,'back',scale=lambda t:(.17-.08*t,.24-.10*t),bevel=0,angle=80)
        for t,w in((.10,.52),(.34,.46),(.36,0),(.60,.40),(.82,.32)):
            if not w: continue
            i=int(t*(n-1)); d=(L_[i+1]-L_[i-1]).normalized(); c=L_[i]+V((-.05,0,0)); sweep([c-d*.075,c-d*.06,c+d*.06,c+d*.075],[(.5*cos(a),.5*sin(a)) for a in [2*pi*j/24 for j in range(24)]],second,R,'band',scale=lambda q:(w*(1 if .2<q<.8 else .9),w*.88*(1 if .2<q<.8 else .9)),bevel=.006); [ball_(c+V((0,-.43*w,0))+V((d.z*k,0,-d.x*k))*w*.28,.035,V((0,-1,0)),trim2,R) for k in(1,-1)]
        e=L_[-1]; horn([e,e+V((-.10,0,s*.18)),e+V((-.32,0,s*.30))],.10,trim,8,.6); tip=e+V((.03,0,-s*.10)); disc(front(-.05),tip.x,tip.z,.0,.09,trim)
        plated([(-.34,s*.26,X),(.34,s*.26,X),(.26,s*.52),(.02,s*.98,X),(-.32,s*.60)][::s],second,R,F,.17,.05,trim,.022,puff=.03); disc(F,.0,s*.50,.24,.10,trim2)
    sweep([(.10,0,z) for z in(-.30,0,.30)],ring2(.17,20),black,R,'grip',bevel=0); grp(lambda:wrap(-.27,.27,.175,hide,.06),at(.10))
    # a little of the gate itself as a sight
    plated([(-.62,-.24,X),(-.20,-.24,X),(-.20,.24,X),(-.62,.24,X)],second,R,F,-.02,.06,trim,.018,groove=False,puff=0); [roll([(-.60+.40*i/6,z) for i in range(7)],F,.06,.022,trim2,R,close=False) for z in(-.10,.08)]
    sweep([(e.x+.03,-.02,-2.52),(e.x+.03,-.02,2.52)],ring2(.016,8),bone,R,'string',bevel=0); studio(R,'ff9a3c',turn=(5,40,-20),wide=5.7,aim=(.0,0,-.02))
def branch_from_the_broken_gate():
    # a splintered gate post, held by iron, with the watch lantern hung in its fork
    q=random.Random(2)
    sweep(curve([(0,0,-5),(.02,0,-2),(-.03,0,-.6),(.05,0,.4)],10),ring2(1,14),oak,R,'post',scale=lambda t:(.17+.10*t**3,.17+.10*t**3),bevel=0,angle=60)
    horn([(-.02,0,.2),(-.42,.02,.72),(-.62,0,1.30),(-.30,0,2.05)],.26,oak,12,.55); horn([(.06,0,.2),(.44,.0,.62),(.80,.0,1.02),(.72,0,1.70)],.23,oak,12,.55); horn([(-.50,0,.95),(-.86,-.05,1.15),(-1.02,-.05,1.56)],.13,oak,10,.6); horn([(.62,0,.85),(1.0,.05,.82),(1.24,.0,1.10)],.11,oak,10,.6)
    for i in range(7): a=q.uniform(0,6.28); z=q.uniform(.0,.35); horn([(.16*cos(a),.16*sin(a),z-.2),(.24*cos(a),.24*sin(a),z+.2),(.27*cos(a),.27*sin(a),z+.45)],.055,oak,6,.8)
    for z,k in((-.05,.30),(-.55,.235),(-1.4,.21)): turned([(k,z-.10),(k*1.12,z-.08),(k*1.12,z+.08),(k,z+.10)],second,R,24,'band',bevel=.008); roll([(2*pi*i/60,0) for i in range(60)],lambda x,_:(V((k*1.13*cos(x),k*1.13*sin(x),z+.0)),V((cos(x),sin(x),0))),0,.022,trim,R); [ball_(V((k*1.12*cos(a),k*1.12*sin(a),z+.055)),.03,V((cos(a),sin(a),0)),trim2,R) for a in [2*pi*i/8 for i in range(8)]]
    wrap(-2.6,-1.6,.185,hide,.07)
    # chain and lantern
    chain([(-.30,-.02,1.92),(-.14,-.1,1.62),(.06,-.1,1.50)],.045,second)
    T=at(.08,-.10,.98)
    def lamp():
        turned([(.02,.52),(.05,.50),(.08,.44),(.27,.30),(.31,.24),(.27,.22)],second,R,6,'roof',bevel=.01); turned([(.26,-.30),(.31,-.27),(.31,-.20),(.26,-.18)],second,R,6,'floor',bevel=.01); turned([(.10,-.18),(.15,0),(.10,.18),(.002,.22)],lit,R,16,'flame',bevel=0)
        for i in range(6): a=2*pi*(i+.5)/6; sweep([(.265*cos(a),.265*sin(a),-.2),(.265*cos(a),.265*sin(a),.24)],ring2(.028,8),trim,R,'bar',bevel=0)
        turned([(.12,-.40),(.10,-.33),(.2,-.29)],trim2,R,6,'drop',bevel=.01)
    grp(lamp,T); l=D.lights.new('lamp','POINT'); l.energy=30; l.color=(1,.55,.2); o=D.objects.new('lamp',l); bpy.context.scene.collection.objects.link(o); o.parent=R; o.location=(.08,-.35,1.0); o.visible_camera=False
    studio(R,'ff9a3c',turn=(6,22,-10),wide=4.7,aim=(.12,0,.50))
def gatekeeper_s_breastplate():
    plate('gate','ff9a3c','planks','bands','planks','gorget','plates')
def doorman_s_leathers():
    jerkin('gate','ff9a3c','buckles','pads','cloth',-1.95,.05,1,pouches=2)
def vest_of_patched_banners():
    robe('gate','ff9a3c','rags','cloth','torn','wrap',None)
def greaves_that_held_the_door():
    greaves('gate','ff9a3c','planks','cap','hide')
def climber_s_breeches():
    def ropes(S,s):
        if s>0: rope_(S,[(-2.2,.62),(-1.0,.72),(0,.66),(1.2,.86),(2.4,.80)],.06,.05,bone); rope_(S,[(-2.2,.78),(-1.0,.90),(0,.84),(1.2,1.04),(2.4,.96)],.06,.05,bone)
    trousers('gate','ff9a3c','metal',True,3,'studs',extra=ropes)
def leggings_of_the_long_walk():
    leggings('gate','ff9a3c','torn',True,1.05,'wraps',torn=.12)
def door_knocker_ring():
    # a strap of the gate bent round the finger, with the plate and the ring to knock with
    B=hoop((.30,.40),(.09,.13),second); edges(B); [stud(B,a,0,0,.07,trim2) for a in [pi*1.5+k*.42 for k in(-5,-4,-3,-2,-1,0,1,2,3,4,5)]]
    crown_(1.42,.70,trim,n=8); T=up_(1.60); turned([(.60,1.52),(.60,1.62),(.54,1.66),(.30,1.66),(.27,1.70),(.24,1.86),(.14,1.93),(.002,1.95)],main,R,40,'boss',bevel=.008)
    [stud(T,.46*cos(a),.46*sin(a),.06,.05,trim2) for a in [2*pi*(k+.5)/8 for k in range(8)]]; roll(circ(0,0,.64,60),T,.03,.035,trim,R)
    sweep([V((.36*sin(a),-.24-.36*cos(a)*.93,1.86-.30*(1+-cos(a))*-.0-.12*(1-cos(a)*-1)*.5)) for a in [2*pi*i/60 for i in range(60)]],ring2(.062,14),trim2,R,'knocker',close=True,bevel=0,angle=80,up=V((0,0,1)))
    ringshot('ff9a3c',(44,-10,24))
def band_of_the_first_watch():
    # a broad band like a town wall seen from outside: merlons, a gate, six guards' stars
    B=hoop((.40,.46),(.10,.13),main,p=1.2); edges(B,.78,.030); edges(B,-.0,.0001) if False else None
    for k in range(20):
        a=2*pi*k/20; plated([(a-.105,.98),(a-.105,.66),(a+.105,.66),(a+.105,.98)],second,R,lambda x,z:(lambda p:(V((p.x*1.02,(.43)*(z-.02)*1.0,p.z*1.02)),V((cos(x),0,sin(x)))))(B(x,0)[0]),-.06,.10,None,groove=False,puff=0,sharp=3)
    for k in range(-3,4): a=pi/2+k*.52; mark('gate' if k==0 else 'star',B,a,0,.42 if k==0 else .19,.004,trim2,trim)
    beads(B,.58,70,.022,trim2); beads(B,-.58,70,.022,trim2); ringshot('ff9a3c',(38,-8,28),3.55,(0,0,0))
def last_nail_of_the_gate():
    # hand-forged, bent once, a splinter of the gate still on it
    P=curve([(0,0,-2.2),(.02,0,-1.2),(-.05,0,-.3),(.12,0,.5),(.10,0,1.25)],12); sweep(P,cutbox(1,1,.12),main,R,'nail',scale=lambda t:.03+.42*t**.55*(1 if t>.0 else 1),bevel=.02)
    turned([(.24,1.12),(.36,1.20),(.72,1.30),(.76,1.42),(.62,1.60),(.34,1.78),(.002,1.84)],second,R,8,'head',mw=at(.10),bevel=.035)
    for s in range(8): a=2*pi*(s+.5)/8; line(front(0),[(0,0),(.001,.001)],0,.0001,trim) if False else ball_(V((.10+.52*cos(a),.52*sin(a),1.665)),.05,V((cos(a)*.5,sin(a)*.5,1)),trim2,R)
    q=random.Random(6)
    for i in range(9): a=2*pi*i/9; z=q.uniform(-.75,-.45); l=q.uniform(.5,1.15); d=V((cos(a),sin(a),0)); horn([V((0,0,z))+d*.22,V((0,0,z+l*.5))+d*.30,V((0,0,z+l))+d*.38],.17,oak,6,.5); horn([V((0,0,z))+d*.22,V((0,0,z-l*.4))+d*.27,V((0,0,z-l*.6))+d*.30],.17,oak,6,.5)
    rope_(lambda x,z:(V((.42*sin(x),-.42*cos(x),z)),V((sin(x),-cos(x),0))),[(-3.1+k*.9,-.60+.045*k) for k in range(14)],0,.06,bone)
    studio(R,'ff9a3c',turn=(-10,-34,20),wide=5.2,aim=(0,0,-.10))
def brannoch_s_lost_voice():
    # a war horn, bound in iron, the mouth glows with the last roar
    C=curve([(-1.55,0,-.62),(-1.05,0,-1.02),(-.35,0,-1.05),(.35,0,-.62),(.80,0,.10),(.95,0,.85)],16); w=lambda t:.12+.50*t**1.7
    sweep(C,ring2(1,32),bone,R,'horn',scale=lambda t:w(t)*(1+.02*sin(t*60)*(1-t)),bevel=0,angle=80)
    e=C[-1]; d=(C[-1]-C[-3]).normalized(); T=M.Translation(e)@d.to_track_quat('Z','Y').to_matrix().to_4x4()
    turned([(.60,-.22),(.66,-.20),(.70,.02),(.80,.12),(.84,.20),(.80,.26),(.70,.24),(.56,.05),(.40,-.25),(.10,-.42),(.002,-.44)],trim,R,48,'mouth',mw=T,bevel=.006); turned([(.50,-.12),(.30,-.20),(.002,-.24)],lit,R,40,'voice',mw=T,bevel=0)
    for k in range(12): a=2*pi*k/12; o=ball_(V((.685*cos(a),.685*sin(a),-.08)),.05,V((cos(a),sin(a),0)),trim2,R); o.matrix_local=T@o.matrix_basis
    for t in(.14,.42,.66): i=int(t*(len(C)-1)); d_=(C[i+1]-C[i-1]).normalized(); q=w(t)*1.06; o=turned([(q*.98,-.12),(q*1.08,-.09),(q*1.08,.09),(q*.98,.12)],second,R,40,'band',mw=M.Translation(C[i])@d_.to_track_quat('Z','Y').to_matrix().to_4x4(),bevel=.008); [setattr(b_,'matrix_local',o.matrix_basis@b_.matrix_basis) for b_ in [ball_(V((q*1.08*cos(a),q*1.08*sin(a),0)),.045,V((cos(a),sin(a),0)),trim2,R) for a in [2*pi*k/10 for k in range(10)]]]
    t=C[0]; turned([(.10,-.25),(.17,-.22),(.17,-.16),(.12,-.10),(.13,.10)],trim,R,24,'piece',mw=M.Translation(t)@(C[2]-C[0]).normalized().to_track_quat('Z','Y').to_matrix().to_4x4(),bevel=.006)
    i=int(.14*(len(C)-1)); j=int(.66*(len(C)-1)); chain([C[i]+V((0,0,.22)),C[i]+V((.25,-.1,.95)),(-.15,-.15,1.15),C[j]+V((-.35,-.1,.35))],.07,second)
    studio(R,'ff9a3c',turn=(0,0,-34),wide=4.6,aim=(-.10,0,-.02))
