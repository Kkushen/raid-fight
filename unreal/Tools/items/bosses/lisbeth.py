# Lisbeth's drowned stage: wreck timber, green copper, rope, barnacles, pearls and sea glass.
theme(('5d7a74','bcd6cc','4a5a4c'),('3c4a4c','8fa6a4','3f4038'),('a08550','ecd79c','5c6a4a'),('6f7f6a','bcd0b4','4a5444'),'3f3a34','2b4650','6a6e66','4c4138',('4ab8b0','d8fff4',1.0),bone='a8a08a',fur='3f5a48')
barn=metal('barn','6f6a5c',.8,'b3ab96',grime='17130d',metallic=0,scratch=0,dents=1.3,micro=1.2,scale=5); pearl=metal('pearl','b8b0ac',.16,'f0e8e4',metallic=0,scratch=0,wear=0,dents=.05,micro=.01,dirt=.15,tint='a8b0b8'); weed=metal('weed','2c4420',.45,'5a7a3a',metallic=0,scratch=0,dents=.6); sea=gem('sea','3a7a70',.02,.12)
_n=pearl.node_tree.nodes['Principled BSDF']; _n.inputs['Coat Weight'].default_value=.8
def shells(P,s=.09,seed=1):
    q=random.Random(seed)
    for p,nn in P:
        k=s*q.uniform(.5,1.4); T=onto(p-nn*k*.15,nn+V((q.uniform(-.3,.3),q.uniform(-.3,.3),q.uniform(-.3,.3)))); turned([(k,0),(k*.85,k*.4),(k*.52,k*.95),(k*.42,k*.92),(k*.34,k*.55),(.002,k*.45)],barn,R,8,'barnacle',mw=T,bevel=k*.06,angle=30)
def patch_(S,x,z,sx,sz,n,s=.09,seed=1,h=.0): q=random.Random(seed); shells([(lambda a:(a[0]+a[1]*h,a[1]))(S(x+q.gauss(0,sx),z+q.gauss(0,sz))) for _ in range(n)],s,seed)
def kelp(p,l,seed=0,w=.05,d=(0,0,-1)):
    q=random.Random(seed); C=[V(p)]; v=V(d).normalized()
    for i in range(6): C.append(C[-1]+(v+V((q.uniform(-.35,.35),q.uniform(-.25,.15),0)))*l/6)
    sweep(curve(C,6),[(.5*cos(a),.12*sin(a)) for a in [2*pi*i/10 for i in range(10)]],weed,R,'kelp',scale=lambda t:w*2.4*(sin(pi*min(1,t*.9+.12))**.6)*(1+.25*sin(t*30)),bevel=0,angle=80,up=V((.2,1,.1)))
def scallop(p,d,s,m,turn=0):
    f=lambda a,t:V((s*t*sin(a),-.30*s*sin(pi*t*.55)*cos(a*.8)-.025*s*cos(a*18)*t,s*t*cos(a))); bm=bmesh.new(); G=[[bm.verts.new(f(-1.15+2.3*j/90,.03+.97*i/14)) for j in range(91)] for i in range(15)]
    for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[j+1],b[j+1],b[j])) for j in range(90)]
    o=put('shell',bm,m,R,bevel=0,angle=80); o.matrix_local=onto(p,d,turn); k=o.modifiers.new('s','SOLIDIFY'); k.thickness=.04*s
def shipwreck_shield():
    B=dome_(.30,1.7); q=random.Random(6)
    # the helm of the ship, planked over with what drifted ashore
    for i in range(7): x=-1.18+.34*i; h=math.sqrt(1.30**2-min(1.69,(x+.16)**2)*.98); plated([(x,-h+q.uniform(-.1,.1),X),(x+.32,-h+q.uniform(-.1,.12),X),(x+.32,h+q.uniform(-.12,.1),X),(x,h+q.uniform(-.1,.1),X)],oak,R,B,-.04+.03*(i%2),.10,None,groove=False,puff=.01,sharp=3)
    roll(circ(0,0,1.28,90),B,.10,.115,oakx,R,flatk=1); roll(circ(0,0,1.28,90),B,.22,.030,trim,R); roll(circ(0,0,1.15,90),B,.16,.022,trim2,R)
    for k in range(8):
        a=2*pi*k/8+.2; 
        if k==6: L_=1.42
        else: L_=1.98
        P=[B(r_*cos(a),r_*sin(a))[0]+V((0,-.16,0)) for r_ in(.30,.7,1.1,1.45,1.70,L_)]; sweep(P,ring2(1,14),oak,R,'spoke',scale=lambda t:.075+.035*sin(t*pi*3)**2,bevel=0,angle=80); p,nn=B(1.28*cos(a),1.28*sin(a)); disc(B,1.28*cos(a),1.28*sin(a),.17,.10,main)
    disc(B,0,0,.12,.40,main); roll(circ(0,0,.39,40),B,.20,.028,trim,R); mark('anchor',B,0,0,.24,.24,trim,trim2)
    patch_(B,-.75,-.70,.20,.18,26,.10,2,.10); patch_(B,.95,.55,.12,.2,16,.09,3,.14); patch_(B,.35,-1.12,.16,.07,12,.08,5,.12)
    rope_(B,[(-1.05,.95),(-.6,.55),(-.75,.10),(-1.15,-.10)],.20,.055,bone); [kelp(B(x,z)[0]+V((0,-.22,0)),l,i,.05) for i,(x,z,l) in enumerate(((-.9,-.5,1.3),(-.6,-.8,1.1),(1.0,.4,1.2),(.7,-.9,.9)))]
    studio(R,'40c0c0',turn=(4,0,-24),wide=5.0,aim=(0,0,-.03))
def anchor_splinter():
    def one():
        # half an anchor on a spar: one fluke an axe, the other broken away
        C=curve([(.0,0,-.15),(.55,0,.0),(1.10,0,.42),(1.32,0,1.05)],12); sweep(C,cutbox(1,1,.2),main,R,'arm',scale=lambda t:(.42-.16*t,.34-.12*t),bevel=.012); sweep(curve([(.0,0,-.15),(-.45,0,-.04),(-.78,0,.20)],10),cutbox(1,1,.2),main,R,'stump',scale=lambda t:(.42-.06*t,.34-.02*t),bevel=.012); [rock(V((-.82,.0,.24)),.17,main,3),rock(V((-.90,.05,.36)),.10,main,5)]
        for y in(1,-1): plated([(.88,.30),(1.22,.02,X),(1.86,.62),(1.98,1.28),(1.72,1.95,X),(1.34,1.62),(1.06,1.22),(1.00,.74)],second,R,front(-.05),.02,.09,trim,.024,mw=M.Scale(y,4,(0,1,0)),puff=.03); line(front(-.05),[(1.74,.72),(1.84,1.22),(1.70,1.72)],.16,.018,steel) if y==1 else None
        sweep([(0,0,-.7),(0,0,1.50)],cutbox(.40,.34,.08),main,R,'shank',bevel=.02); sweep([(-.50,0,1.12),(.50,0,1.12)],cutbox(.20,.20,.05),second,R,'stock',up=V((0,0,1)),bevel=.02); [turned([(.13,-.06),(.16,0),(.13,.06),(.002,.09)],trim,R,20,'ball',mw=at(s*.52,0,1.12,ry=90*s)) for s in(1,-1)]
        sweep([V((.21*cos(a),0,1.72+.21*sin(a))) for a in [2*pi*i/40 for i in range(40)]],ring2(.065,12),trim2,R,'eye',close=True,bevel=0,angle=80); chain([(.0,-.1,1.93),(-.30,-.15,1.75),(-.42,-.15,1.30),(-.62,-.15,.95),(-.50,-.12,.55)],.075,second)
        haft(-4.6,-.6,.155,oak,(-.80,-1.0),()); [rope_(lambda x,z:(V((.17*sin(x),-.17*cos(x),z)),V((sin(x),-cos(x),0))),[(-3.1+k*.9,-3.0+.0105*k*1.0) for k in range(150)],0,.045,bone)]
        q=random.Random(2); shells([(V((x,-.18,z)),V((0,-1,.2))) for x,z in [(q.choice((.0,.35,-.4))+q.gauss(0,.10),q.choice((-.1,.55))+q.gauss(0,.12)) for _ in range(26)]],.075,4); kelp((.62,-.24,.0),1.2,2,.05); kelp((-.55,-.22,.0),.9,5,.045)
    grp(one,at(-.35,0,-.15)); studio(R,'40c0c0',turn=(-6,26,-20),wide=5.3,aim=(.05,0,.02))
def glass_fishing_knives():
    def one():
        blade([(-.16,-.45,X),(.16,-.45,X),(.22,.2),(.30,1.0),(.18,1.75),(-.18,2.25,X),(-.06,1.6),(-.10,1.42),(-.30,1.34,X),(-.10,1.15),(-.12,.4)],.075,sea,sea,.09,sharp=14); sweep(curve([(.04,0,-.45),(.07,0,.3),(.10,0,1.0),(.02,0,1.6)],8),ring2(1,8),lit,R,'vein',scale=lambda t:.012*(1-t)+.004,bevel=0)
        turned([(.15,-.62),(.24,-.58),(.27,-.48),(.24,-.38),(.17,-.36)],main,R,8,'guard',bevel=.012); horn([(-.10,0,-.48),(-.40,0,-.46),(-.52,0,-.20),(-.38,0,-.06)],.075,trim,8,.55); hilt(-.60,.95,.11,hide); rope_(lambda x,z:(V((.125*sin(x),-.125*cos(x),z)),V((sin(x),-cos(x),0))),[(-3.1+k*.9,-1.40+.0105*k) for k in range(56)],0,.035,bone); ball_(V((0,0,-1.66)),.13,V((0,0,-1)),pearl,R); claws(-1.55,-1.78,.12,.10,4,trim,.03)
        q=random.Random(3); shells([(V((.24*cos(a),.24*sin(a),-.50+q.uniform(-.05,.05))),V((cos(a),sin(a),0))) for a in [q.uniform(3.4,6) for _ in range(7)]],.055,2)
    two(one,34,.12,.22,-.0); studio(R,'40c0c0',turn=(6,0,-10),wide=4.9,aim=(0,0,.12))
def harpoon_bow():
    F=front(0)
    for s in(1,-1):
        C=limb([(.08,.20),(-.10,.85),(.02,1.60),(.42,2.25),(.60,2.64)],s,oak,(.34,.13),(.30,.12))
        for t,w in((.30,.40),(.64,.30),(.90,.20)): bound(C,t,w,w*.92,main,.07,trim)
        i=int(.47*len(C)); d=(C[i+1]-C[i-1]).normalized(); T=M.Translation(C[i])@d.to_track_quat('Z','Y').to_matrix().to_4x4(); [sweep([T@V((.165*cos(a),.15*sin(a),z+.0)) for a in [2*pi*k/30 for k in range(30)]],ring2(.030,8),bone,R,'rope',close=True,bevel=0,angle=80,up=d) for z in(-.18,-.12,-.06,0,.06,.12,.18)]
        e=C[-1]; horn([e,e+V((-.12,0,.14*s)),e+V((-.36,0,.12*s))],.085,trim2,8,.55); plated([(-.30,s*.20,X),(.28,s*.20,X),(.24,s*.55),(.0,s*.90,X),(-.24,s*.55)][::s],main,R,F,.17,.05,trim,.018,puff=.03); disc(F,0,s*.44,.22,.12,trim2); p,nn=F(0,s*.44); ball_(p+nn*.27,.075,nn,pearl,R)
    # the harpoon lies ready on it
    sweep([(-1.75,-.34,0),(1.35,-.34,0)],ring2(.055,14),second,R,'shaft',up=V((0,0,1)),bevel=0); blade_(swept([(-1.62,.05),(-1.62,-.05),(-1.80,-.10),(-1.66,-.34,X),(-1.95,-.22),(-2.30,0,X),(-1.95,.22),(-1.66,.34,X),(-1.80,.10)],8),.05,main,steel,.04,1,-.34); chain([(1.30,-.34,0),(1.15,-.36,-.35),(.65,-.36,-.55),(.20,-.34,-.75)],.045,second); q=random.Random(5); patch_(front(-.16),.0,-.95,.06,.2,10,.055,3)
    grip_(.22,.165,hide); string_(.56,2.46,bone); bowshot('40c0c0',5.8,aim=(-.10,0,0))
def staff_of_the_last_boat():
    # a ship's lantern on a boathook, still lit under water
    haft(-5,.1,.12,oak,(-1.0,-1.2),((-3.2,-1.5),),wm=bone); C=curve([(0,0,.0),(.0,0,.75),(.10,0,1.45),(.62,0,1.80),(1.10,0,1.55),(1.05,0,1.18)],14); sweep(C,ring2(1,14),main,R,'crook',scale=lambda t:.13-.05*t,bevel=0,angle=80); horn([(-.0,0,.75),(-.35,0,.98),(-.42,0,1.52)],.10,main,10,.6)
    for t in(.05,.35,.62): i=int(t*len(C)); bound(C,t,.31-.10*t,.31-.10*t,trim,.04)
    def lamp():
        turned([(.26,-.52),(.36,-.50),(.38,-.42),(.30,-.36),(.27,-.34)],main,R,36,'base',bevel=.008); turned([(p.x,p.z) for p in curve([(.26,0,-.36),(.34,0,-.10),(.32,0,.14),(.22,0,.30)],6)]+[(.19,.29),(.29,.12),(.31,-.10),(.23,-.35)],sea,R,40,'glass',bevel=0,angle=80); turned([(.20,.28),(.28,.30),(.30,.38),(.20,.46),(.12,.52),(.10,.62),(.04,.66)],main,R,36,'top',bevel=.008); turned([(.002,-.30),(.09,-.22),(.13,-.06),(.08,.10),(.002,.22)],lit,R,16,'light',bevel=0,angle=80)
        for k in range(6): a=2*pi*k/6; sweep(curve([(.28*cos(a),.28*sin(a),-.40),(.375*cos(a),.375*sin(a),-.10),(.35*cos(a),.35*sin(a),.15),(.24*cos(a),.24*sin(a),.34)],6),ring2(.022,8),trim,R,'cage',bevel=0,angle=80)
        sweep([V((.39*cos(a),.39*sin(a),-.08)) for a in [2*pi*i/40 for i in range(40)]],ring2(.022,8),trim,R,'hoop',close=True,bevel=0,angle=80); sweep([V((.11*cos(a),0,.74+.11*sin(a))) for a in [2*pi*i/30 for i in range(30)]],ring2(.028,8),trim2,R,'eye',close=True,bevel=0,angle=80)
    grp(lamp,at(1.03,0,.32,ry=14)); lamp_(1.0,-.7,.3,12,'60ffe8'); q=random.Random(4); shells([(V((.125*cos(a),.125*sin(a),q.uniform(-.7,.5))),V((cos(a),sin(a),0))) for a in [q.uniform(3.3,6.1) for _ in range(22)]],.065,3); kelp((-.05,-.12,.6),1.4,3,.05); kelp((.10,-.13,.4),1.1,6,.045); kelp((.70,-.05,1.70),.55,8,.035)
    studio(R,'40c0c0',turn=(6,18,-10),wide=4.7,aim=(.52,0,.50))
def barnacle_plate():
    def f(S,K): patch_(S,-.75,.72,.18,.14,30,.085,3,.12); patch_(S,.85,-.10,.16,.14,26,.075,5,.12); patch_(S,.15,-.75,.2,.1,14,.06,7,.06); [kelp(S(x,z)[0]+S(x,z)[1]*.22,l,i,.04) for i,(x,z,l) in enumerate(((-.95,.62,1.1),(-.6,.6,.8),(.7,-.15,.9)))]; rope_(S,[(-1.4,-.55),(-.4,-.72),(.6,-.62),(1.5,-.75)],.10,.05,bone)
    plate('anchor','40c0c0','round','bands','teeth','gorget','plates',extra=f)
def drowned_sailor_s_coat():
    def f(S,K): [ball_(S(.30*s,z)[0]+S(.30*s,z)[1]*.10,.055,S(.30*s,z)[1],trim,R) for s in(1,-1) for z in(-1.0,-.6,-.2,.2)]; patch_(K,-1.0,-1.9,.15,.1,12,.06,3,.03); kelp(S(-1.0,.95)[0]+V((0,-.12,0)),1.0,4,.04); rope_(S,[(-1.6,-1.12),(-.6,-1.06),(.5,-1.12),(1.6,-1.06)],.06,.05,bone)
    jerkin('anchor','40c0c0','buckles','scaled','high',-2.35,.10,1,pouches=0,extra=f)
def gown_of_still_water():
    def f(S,M_): [ball_(M_(x,.42-.05*cos(x*2))[0]+M_(x,.42-.05*cos(x*2))[1]*.06,.055,M_(x,.4)[1],pearl,R) for x in [-1.9+3.8*i/20 for i in range(21)]]; [scallop(M_(s*1.25,.78)[0]+M_(s*1.25,.78)[1]*.10,(s*.5,-.3,.8),.40,trim2) for s in(1,-1)]
    robe('wave','40c0c0','cape','none','bell','panel','trim',amp=.085,extra=f)
def diver_s_leaden_greaves():
    def f(S,s): patch_(S,.4*s,-1.5,.16,.16,14,.065,3+s,.13); rope_(S,[(-2.4,1.0),(-1,.95),(.2,1.0),(1.4,.95),(2.6,1.0)],.10,.05,bone)
    greaves('anchor','40c0c0','bands','cap','lames',extra=f)
def saltstiff_leathers():
    def f(S,s): patch_(S,-.4*s,.75,.12,.14,9,.05,6+s,.02); rope_(S,[(-2.4,.72),(-1,.66),(.2,.72),(1.4,.66),(2.6,.72)],.03,.045,bone); rope_(S,[(-2.4,.82),(-1,.76),(.2,.82),(1.4,.76),(2.6,.82)],.03,.045,bone)
    trousers('anchor','40c0c0','layers',True,2,'lace',extra=f)
def tideline_leggings():
    leggings('wave','40c0c0','double',True,1.3,'rings',amp=.10)
def ring_of_the_front_row():
    # two rings grown together, a row of pearls between them like heads in the dark
    for y in(-.26,.26):
        g=lambda:edges(hoop((.12,.16),(.09,.14),main),.75,.018); grp(g,at(0,y,0))
    for k in range(9): a=pi/2+(k-4)*.255; q=.155-.012*abs(k-4); p=V((1.30*cos(a),0,1.30*sin(a))); n_=V((cos(a),0,sin(a))); turned([(q*.8,-q*.6),(q*1.18,-q*.2),(q*1.18,q*.1),(q*.95,q*.25)],trim,R,24,'cup',mw=onto(p,n_),bevel=.005); turned([(max(.002,q*sin(pi*i/16)),q*.45-q*cos(pi*i/16)) for i in range(17)],pearl,R,28,'pearl',mw=onto(p,n_),bevel=0,angle=80)
    for k in range(10): a=pi*1.12+k*.085*pi; sweep([(1.2*cos(a),-.26,1.2*sin(a)),(1.2*cos(a),.26,1.2*sin(a))],ring2(.045,10),trim2,R,'bar',up=V((cos(a),0,sin(a))),bevel=0)
    ringshot('40c0c0',(40,-8,28),4.1,(.02,0,.14))
def pearl_she_cried():
    B=hoop((.16,.28),(.09,.14),main); edges(B,.78,.020); [scroll(pi/2+s*.52,0,.48,0 if s<0 else pi,1,B,.01,trim,R,.015,3) for s in(1,-1)]
    turned([(.18,1.26),(.34,1.34),(.40,1.44),(.36,1.50)],trim2,R,32,'cup',bevel=.008); 
    for k in range(7): a=2*pi*k/7+.2; scallop((.20*cos(a),.20*sin(a),1.36),(cos(a)*.62,sin(a)*.62,1),.62,main,0) if k%2==0 and False else horn([(.34*cos(a),.34*sin(a),1.42),(.50*cos(a),.50*sin(a),1.62),(.47*cos(a),.47*sin(a),1.90),(.30*cos(a),.30*sin(a),2.08)],.062,trim,8,.55)
    P=[(max(.002,.46*sin(pi*t)*(1-.42*max(0,t-.45))),1.42+1.18*t**1.0*(1+.12*t)) for t in [i/30 for i in range(31)]]; turned(P,pearl,R,48,'tear',bevel=0,angle=80); ringshot('40c0c0',(32,-10,24),4.9,(.05,0,.48))
def note_nobody_heard():
    # a note of sheet music in glass and copper: a treble clef with a mute shell
    F=front(0); C=curve([(.10,0,-1.35),(-.28,0,-1.42),(-.34,0,-1.12),(-.02,0,-1.05),(.16,0,-1.35),(.08,0,-.55),(-.08,0,.55),(-.10,0,1.25),(.22,0,1.62),(.40,0,1.25),(.18,0,.72),(-.48,0,.22),(-.72,0,-.35),(-.30,0,-.80),(.34,0,-.72),(.60,0,-.25),(.32,0,.16),(-.12,0,.10),(-.30,0,-.22),(-.10,0,-.46)],12)
    C=[p+V((0,-.10*sin(i/len(C)*9),0)) for i,p in enumerate(C)]; sweep(C,ring2(1,14),main,R,'clef',scale=lambda t:.055+.075*sin(pi*min(1,t*1.02))**1.0*(.6+.4*sin(t*22)**2),bevel=0,angle=80); ball_(C[0]+V((0,-.02,0)),.15,V((0,-1,0)),trim,R); ball_(C[-1]+V((0,-.02,0)),.13,V((0,-1,0)),trim,R)
    for k in range(5): z=-.70+.32*k; roll([(-1.25+2.5*i/50,z+.10*sin(i*.13+.4)) for i in range(51)],front(.12),0,.020,trim,R,close=False)
    for x,z in((-.95,-.30),(.98,.42),(1.02,-.50)): T=at(x,.0,z,ry=-20); turned([(max(.002,.15*sin(pi*i/14)),-.11*cos(pi*i/14)) for i in range(15)],pearl,R,24,'head',mw=T@M.Rotation(0,4,'X'),bevel=0,angle=80); sweep([(x+.13,0,z+.02),(x+.13,0,z+.75)],ring2(.024,8),trim2,R,'stem',bevel=0)
    q=random.Random(3); shells([(C[i]+V((0,-.09,0)),V((0,-1,.2))) for i in [q.randrange(60,100) for _ in range(8)]+[q.randrange(150,175) for _ in range(6)]],.065,3); kelp(C[95]+V((0,-.12,0)),.8,3,.035)
    studio(R,'40c0c0',turn=(4,6,-16),wide=4.4,aim=(.02,0,.06))
def bottled_encore():
    # a bottle with a small wave in it that starts again every time you look
    gl=crystal('gl','c4dcd8',0,.03,1.42); gl.node_tree.nodes['Principled BSDF'].inputs['Transmission Weight'].default_value=1
    prof=curve([(.002,0,-1.12),(.62,0,-1.14),(.80,0,-1.0),(.82,0,-.2),(.80,0,.35),(.60,0,.62),(.30,0,.80),(.25,0,1.18),(.34,0,1.24),(.34,0,1.32),(.22,0,1.32),(.17,0,1.12),(.22,0,.76),(.54,0,.54),(.72,0,.30),(.74,0,-.2),(.72,0,-.94),(.58,0,-1.05),(.002,0,-1.04)],5); turned([(max(.002,p.x),p.z) for p in prof],gl,R,64,'bottle',bevel=0,angle=80)
    wat=crystal('wat','6fb4b0',.05,.05,1.33); h=lambda x,y:-.38+.20*sin(x*3.4+.6)+.05*sin(y*6+x*3); bm=bmesh.new(); N=40; top=[]; G=[]
    for i in range(1,15): q=.70*i/14; G.append([bm.verts.new((q*cos(a),q*sin(a),h(q*cos(a),q*sin(a)))) for a in [2*pi*j/N for j in range(N)]])
    c=bm.verts.new((0,0,h(0,0))); [bm.faces.new((c,G[0][j],G[0][(j+1)%N])) for j in range(N)]
    for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[(j+1)%N],b[(j+1)%N],b[j])) for j in range(N)]
    lo=[bm.verts.new((.70*cos(a),.70*sin(a),-.95)) for a in [2*pi*j/N for j in range(N)]]; [bm.faces.new((G[-1][j],G[-1][(j+1)%N],lo[(j+1)%N],lo[j])) for j in range(N)]; bm.faces.new(lo); put('water',bm,wat,R,bevel=0,angle=80)
    # the wave that curls, foam on its back, a paper boat riding it
    C=curve([(-.55,0,-.35),(-.20,0,-.05),(.14,0,.28),(.42,0,.26),(.46,0,.04),(.30,0,-.02)],10); sweep(C,[(.5*cos(a),.5*sin(a)) for a in [2*pi*i/16 for i in range(16)]],wat,R,'wave',scale=lambda t:(.42*(1-t)+.03,.80*(1-t)+.10),bevel=0,angle=80); q=random.Random(2); [ball_(C[i]+V((q.uniform(-.05,.05),q.uniform(-.3,.0)*(1-i/len(C)),q.uniform(.0,.08))),q.uniform(.02,.05),V((0,-.5,1)),pearl,R) for i in [q.randrange(22,len(C)) for _ in range(50)]]
    turned([(.60,-1.34),(.92,-1.32),(.96,-1.24),(.90,-1.16),(.88,-1.02),(.82,-.96),(.80,-1.10)],main,R,56,'foot',bevel=.008); roll([(2*pi*i/90,0) for i in range(90)],lambda x,_:(V((.95*cos(x),.95*sin(x),-1.24)),V((cos(x),sin(x),0))),0,.026,trim,R); turned([(.20,1.08),(.20,1.34),(.28,1.42),(.24,1.52),(.002,1.54)],hide3,R,20,'cork',bevel=.01); rope_(lambda x,z:(V((.31*sin(x),-.31*cos(x),z)),V((sin(x),-cos(x),0))),[(-3.14+k*.9,.88+.013*k) for k in range(24)],0,.038,bone)
    q=random.Random(4); shells([(V((.93*cos(a),.93*sin(a),-1.10+q.uniform(-.1,.12))),V((cos(a),sin(a),.2))) for a in [q.uniform(3.4,4.6) for _ in range(16)]],.075,3); lamp_(0,-.1,.4,16,'8ffff0'); studio(R,'40c0c0',turn=(9,9,8),wide=4.1,aim=(.03,0,.10))
