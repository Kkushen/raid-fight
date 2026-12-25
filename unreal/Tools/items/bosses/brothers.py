# The two older brothers of Brannoch: ox horn, blood-red plate, hide, smoke. Big, dented, tied together with rope.
theme(('5a1a14','b0654c','32120e'),('55504a','b8ae9e','4a3a2e'),('8c8478','dcd4c4','5a4a3a'),('a07040','e4b478','5c3c22'),'5a3a26','3a2f2a','7a2018','54402c',('e8481a','ffc080',1.1),bone='b0a07e',fur='4a3424')
def warchief_s_wall():
    B=dome_(.34,1.6)
    P=[(0,-2.0,X),(.62,-1.35),(1.14,-.35),(1.28,.85),(1.24,1.42,X),(.60,1.30),(0,1.46,X),(-.60,1.30),(-1.24,1.42,X),(-1.28,.85),(-1.14,-.35),(-.62,-1.35)]
    plated(P,main,R,B,-.02,.10,second,.075,puff=.02); plated([(x*.80,z*.80+.02)+tuple(k) for x,z,*k in P],main,R,B,.13,.05,trim2,.026,rivets=30,rm=trim,puff=.03)
    # the ox: a skull of iron with real horns over the whole width
    plated([(0,-1.0,X),(.20,-.92),(.24,-.45),(.44,.05,X),(.50,.38),(.30,.62,X),(0,.54),(-.30,.62,X),(-.50,.38),(-.44,.05,X),(-.24,-.45),(-.20,-.92)],second,R,B,.16,.13,trim,.030,puff=.07); 
    for s in(1,-1):
        plated([(s*.18,.02,X),(s*.36,.10),(s*.42,.28,X),(s*.24,.22)][::s],lit,R,B,.30,.02,black,.022,groove=False,puff=0); line(B,[(s*.14,.30),(s*.32,.38),(s*.48,.44)],.32,.050,second); line(B,[(s*.07,.40),(s*.09,-.30),(s*.12,-.80)],.33,.022,trim2); stud(B,s*.12,-.84,.32,.05,black)
        p,nn=B(s*.42,.46); ringed([p+nn*.12,p+V((s*.45,-.34,.02)),p+V((s*1.02,-.36,.30)),p+V((s*1.20,-.20,1.02))],.21,bone,12,.55,8); disc(B,s*.46,.47,.16,.24,trim2)
    p,nn=B(0,-.90); eyelet(0,-1.10,.17,.040,trim2,p.y-.34)
    for k,(x,z,l) in enumerate(((-.75,-.45,.5),(-.62,-.62,.42),(.78,.98,.4))): line(B,[(x,z),(x+l*.4,z-l*.5),(x+l*.55,z-l)],.165,.024,black,k=.1)
    studio(R,'ff5a3c',turn=(4,0,-24),wide=5.6,aim=(0,0,-.02))
def older_brother_s_fist():
    def one():
        # an iron gauntlet, closed, on a post: he had no patience for swords
        put_box_((0,.05,.40),(1.02,.86,.82),.16,main)
        for i in range(4):
            x=-.39+.26*i; put_box_((x,-.50,.62),(.245,.32,.36),.07,second); put_box_((x,-.56,.30),(.235,.32,.34),.07,main); put_box_((x,-.46,.03),(.225,.30,.24),.06,second); turned([(.09,0),(.085,.08),(.05,.20),(.004,.32)],trim,R,18,'spike',mw=onto((x,-.52,.80),(0,-.55,1)),bevel=0,angle=50)
        put_box_((.34,-.62,.08),(.62,.26,.27),.08,main,18); put_box_((.62,-.40,.12),(.26,.50,.30),.08,second,-8)
        CY=lambda x,z:(V(((.50+.22*max(0,-.1-z))*sin(x),-(.44+.20*max(0,-.1-z))*cos(x),z)),V((sin(x),-cos(x),.2)).normalized())
        for i in range(4): z=-.95+.23*i; plated([(-3.0,z,X),(0,z-.08),(3.0,z,X),(3.0,z+.30,X),(0,z+.28),(-3.0,z+.30,X)],(main,second)[i%2],R,CY,.10-.022*i,.05,trim,.020,groove=False,puff=.01); [stud(CY,x,z+.10,.16-.022*i,.042,trim2) for x in(-1.8,-1.1,-.4,.4,1.1,1.8)]
        turned([(.20,-1.35),(.42,-1.25),(.62,-1.02),(.60,-.92)],hide,R,36,'lining',bevel=.01); haft(-4.9,-1.1,.16,oak,(-1.42,-1.62),((-4.4,-1.75),)); z=random.Random(1); tufts([(V((.60*cos(a),.55*sin(a),-1.02)),V((cos(a),sin(a),-.4))) for a in [z.uniform(0,6.28) for _ in range(500)]],furm,length=.36,w=.028,droop=.7)
    grp(one,at(-.22,0,.45,rz=-14)); studio(R,'ff5a3c',turn=(-4,34,-14),wide=5.0,aim=(-.10,0,.0))
def younger_brother_s_knives():
    def one():
        blade([(-.20,-.50,X),(.20,-.50,X),(.26,.30),(.46,1.10),(.40,1.62),(-.10,2.25,X),(-.04,1.72,X),(-.24,1.50),(-.10,1.20,X),(-.26,.5)],.08,second,trim,.09,sharp=12)
        f=front(0); [plated([(-.10,.0+.42*k,X),(.12,.02+.42*k,X),(.20,.30+.42*k,X),(-.02,.24+.42*k,X)],black,R,f,.075,.02,trim2,.010,groove=False,puff=0,sharp=3) for k in(0,1,2)]
        put_box_((0,0,-.60),(.60,.30,.20),.05,main); [ringed([(s*.26,0,-.60),(s*.52,0,-.60),(s*.66,0,-.40),(s*.62,0,-.16)],.105,bone,8,.5,5) for s in(1,-1)]; [ball_(V((x,-.15,-.60)),.045,V((0,-1,0)),trim2,R) for x in(-.18,0,.18)]
        hilt(-.70,1.0,.12,hide); eyelet(0,-1.90,.13,.035,trim2); z=random.Random(1); [kelpless((.0+.05*(k-1),-.0,-1.98),.5,k) for k in range(3)]
    two(one,35,.12,.24,-.02); studio(R,'ff5a3c',turn=(6,0,-10),wide=5.0,aim=(0,0,.05))
def kelpless(p,l,seed):
    q=random.Random(seed); C=curve([p,(p[0]+q.uniform(-.1,.1),p[1],p[2]-l*.5),(p[0]+q.uniform(-.25,.25),p[1],p[2]-l)],8); sweep(C,[(.5*cos(a),.15*sin(a)) for a in [2*pi*i/10 for i in range(10)]],cloth2,R,'rag',scale=lambda t:.10*(1-.4*t),bevel=0,angle=80)
def horn_tipped_bow():
    F=front(0)
    for s in(1,-1):
        C=limb([(.10,.20),(-.22,.72),(-.26,1.30),(.10,1.90),(.44,2.16)],s,oak,(.44,.22),(.36,.20)); e=C[-1]
        ringed([C[-6],e+V((.08,0,.10*s)),e+V((.18,0,.36*s)),e+V((-.08,0,.72*s))],.13,bone,10,.5,7); bound(C,.95,.30,.28,trim2,.09); 
        for t,w in((.32,.46),(.62,.36)): bound(C,t,w,w*.86,main,.09,trim)
        plated([(-.34,s*.20,X),(.34,s*.20,X),(.32,s*.56),(.02,s*1.02,X),(-.34,s*.62)][::s],main,R,F,.19,.06,trim,.022,puff=.04); [stud(F,x,s*z,.29,.045,trim2) for x,z in((-.18,.34),(.18,.34),(.02,.76))]
    grip_(.24,.18,hide,.04,.075); string_(.40,2.10,hide3,.022); 
    # both brothers' tallies cut in the grip guard, a tail of hair
    z=random.Random(2); c=V((-.32,0,-.0)); tufts([(V((-.30+z.uniform(-.03,.03),z.uniform(-.1,.1),.98*q+z.uniform(-.05,.05))),V((-1,0,-.3))) for q in(1,-1) for _ in range(160)],furm,length=.48,w=.026,droop=.45,down=V((-.5,0,-1)).normalized()); bowshot('ff5a3c',5.7,aim=(-.02,0,.04))
def staff_of_the_bad_news():
    # an ox skull on a pole, smoke-black, with letters tied to the horns
    haft(-5,-.45,.13,oak,(-.62,-.84,-2.6),((-2.4,-1.0),)); 
    f=lambda x,z:(V((x,-.40+.55*x*x+.10*abs(z-.2),z)),V((x*1.0,-1,0)).normalized())
    plated([(0,-.42,X),(.17,-.34),(.18,.10),(.36,.52,X),(.44,.86),(.26,1.12,X),(0,1.06),(-.26,1.12,X),(-.44,.86),(-.36,.52,X),(-.18,.10),(-.17,-.34)],bone,R,f,.02,.14,None,groove=False,puff=.08); sweep(curve([(0,-.10,-.30),(0,.02,.3),(0,.05,.9)],8),ring2(1,16),bone,R,'back',scale=lambda t:.15+.20*t,bevel=0)
    for s in(1,-1):
        plated([(s*.17,.58),(s*.30,.62),(s*.33,.80),(s*.20,.84)][::s],black,R,f,.17,.03,None,groove=False,puff=0); stud(f,s*.25,.71,.195,.055,lit); line(f,[(s*.13,.50),(s*.24,.90),(s*.40,.94)],.22,.045,bone); plated([(s*.035,-.28),(s*.11,-.22),(s*.10,.0),(s*.035,.02)][::s],black,R,f,.17,.03,None,groove=False,puff=0)
        ringed([(s*.30,-.14,.96),(s*.72,-.10,.98),(s*1.10,-.05,1.22),(s*1.12,-.05,1.80)],.17,bone,12,.5,9); disc(f,s*.33,.97,.10,.17,main)
        for k,(x,z,l) in enumerate(((.66,.90,.62),(.92,1.02,.50))): q=.10; roll([(s*x+.09*cos(a),z+.17*sin(a)) for a in [2*pi*i/24 for i in range(24)]],front(-.08),0,.018,hide3,R); plated([(s*x-q,z-.12-l,X),(s*x-q*.2,z-.16-l,X),(s*x+q,z-.08-l,X),(s*x+q*.95,z-.16,X),(s*x-q*.95,z-.16,X)],bone,R,front(-.08),.0,.012,None,groove=False,puff=.02); stud(front(-.08),s*x,z-.30,.02,.05,main)
    disc(f,0,.90,.20,.12,trim2); mark('bull',f,0,.90,.07,.25,trim,trim); z=random.Random(1); tufts([(V((.15*cos(a),.15*sin(a),-.50)),V((cos(a),sin(a),0))) for a in [z.uniform(0,6.28) for _ in range(450)]],furm,length=.50,w=.026,droop=.76)
    studio(R,'ff5a3c',turn=(4,18,-14),wide=4.9,aim=(.10,0,.42))
def warchief_s_red_plate():
    plate('bull','ff5a3c','split','straps','horned','fur','plates')
def hide_of_the_third_brother():
    def f(S,K): [horn([S(x,.86)[0]+S(x,.86)[1]*.10,S(x,.86)[0]+S(x,.86)[1]*.22+V((0,0,-.10)),S(x,.80)[0]+S(x,.80)[1]*.18+V((0,0,-.30))],.05,bone,6,.7) for x in[-.72+.18*i for i in range(9)]]; line(S,[(-.80,.86),(-.4,.78),(0,.74),(.4,.78),(.80,.86)],.12,.025,hide2,k=.8)
    jerkin('bull','ff5a3c','lace','fur','fur',-2.0,.16,1,pouches=1,extra=f)
def smoke_cured_robes():
    robe('bull','ff5a3c','fur','bones','torn','panel',None)
def hoof_dented_greaves():
    def f(S,s):
        for x,z in((.35*s,-1.1),(-.40*s,-1.55)): 
            for q in(1,-1): plated([(x+q*.03,z-.12,X),(x+q*.14,z-.10),(x+q*.17,z+.08),(x+q*.05,z+.16,X)][::q],black,R,S,.135,.012,None,groove=False,puff=0)
    greaves('bull','ff5a3c','swept','spike','lames',extra=f)
def stampede_leathers():
    trousers('bull','ff5a3c','metal',True,3,'studs',fringe=True,fur=True)
def leggings_for_standing_behind_someone():
    leggings('bull','ff5a3c','torn',True,1.15,'rings',torn=.16)
def ring_they_fought_over():
    # one ring pulled into two by force, the crack never closed
    for y,m in((-.22,main),(.22,second)): g=lambda:edges(hoop((.17,.24),(.12,.18),m,p=1.4),.76,.022,trim); grp(g,at(0,y,0,rx=(5 if y<0 else -5)))
    for s in(1,-1):
        put_box_((s*.0,-.0,0),(.001,.001,.001),.0002,black) if False else None; ringed([(0,s*.10,1.36),(s*.02,s*.42,1.62),(s*.0,s*.62,2.0),(-.10,s*.52,2.34)],.17,bone,10,.5,7); turned([(.17,-.06),(.215,-.03),(.215,.05),(.17,.08)],trim2,R,28,'cup',mw=onto((0,s*.14,1.42),(0,s*.6,.75)),bevel=.006)
    a=[pi/2+.35,pi/2+.8,pi/2-.4,pi/2-.85]; [sweep([V((1.32*cos(x),-.40,1.32*sin(x))),V((1.44*cos(x),0,1.44*sin(x))),V((1.32*cos(x),.40,1.32*sin(x)))],ring2(.050,10),trim,R,'staple',up=V((cos(x+1.57),0,sin(x+1.57))),bevel=0) for x in a]
    ringshot('ff5a3c',(34,-6,38),4.6,(.04,0,.30))
def band_of_the_other_one():
    # leather and iron, a bite taken out of the rim
    B=hoop((.40,.44),(.10,.13),hide,p=1.,sq=.8); 
    for q in(.86,-.86): roll([(2*pi*i/170,q) for i in range(170)],B,.0,.065,second,R)
    for k in range(-3,4): a=pi/2+k*.42; plated([(a-.13,-.62,X),(a+.13,-.62,X),(a+.13,.62,X),(a-.13,.62,X)],main if k%2==0 else second,R,B,.03,.05,trim,.020,groove=False,puff=.01); (mark('bull',B,a,0,.13,.09,trim2,trim) if k==0 else [stud(B,a,z,.10,.045,trim2) for z in(-.36,.36)])
    ringshot('ff5a3c',(38,-6,28),3.7,(.02,0,.04))
def tooth_lent_by_dorn():
    # one enormous molar, capped in bronze, on a cord
    en=metal('en','a89a7c',.35,'d8ccb0',grime='2a1a0c',metallic=0,wear=.4,scratch=.2,dents=.5,micro=.08,tint='8a7650')
    bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=5,radius=1)
    for v in bm.verts:
        x,y,z=v.co; k=1+.10*cos(4*math.atan2(y,x))*(1-z*z); v.co=V((x*.86*k,y*.74*k,z*.62-(.10*(math.cos(x*5)*math.cos(y*5)) if z>.45 else 0)+(-.18 if z<-.4 and math.hypot(x,y)<.35 else 0)))
    put('crown',bm,en,R,bevel=0,angle=80)
    for x,y in((.42,.32),(-.42,.32),(.40,-.34),(-.40,-.34)): horn([(x*.9,y*.9,-.12),(x*1.15,y*1.1,-.70),(x*1.0,y*.9,-1.25),(x*.70,y*.6,-1.62)],.36,en,10,.55)
    turned([(.80,.18),(.93,.24),(.93,.50),(.80,.60)],trim2,R,48,'band',bevel=.012,mw=M.Diagonal((1.0,.90,1,1))); [ball_(V((.93*cos(a),.84*sin(a),.37)),.06,V((cos(a),sin(a),0)),trim,R) for a in [2*pi*k/14 for k in range(14)]]
    sweep(curve([(-.62,0,.55),(-.42,0,.92),(0,0,1.06),(.42,0,.92),(.62,0,.55)],10),ring2(.075,12),trim2,R,'bail',bevel=0,angle=80); eyelet(0,1.24,.18,.050,trim); rope_(front(0),[(.0,1.36),(-.5,1.75),(-1.0,1.70),(-1.7,2.3)],0,.075,hide3); rope_(front(.05),[(.02,1.36),(.5,1.85),(1.2,1.75),(1.8,2.3)],0,.075,hide3)
    line(lambda x,z:(V((x,-.70+.25*x*x,z)),V((0,-1,0))),[(.18,.20),(.08,-.05),(.20,-.30),(.10,-.52)],.0,.022,black,k=.1); studio(R,'ff5a3c',turn=(10,6,-20),wide=4.6,aim=(.0,0,.02))
def letter_about_brannoch():
    # folded many times, sealed with a bull, a corner burnt, pinned with a knife
    pp=metal('pp','9c8a64',.85,'c0ae84',grime='24170a',metallic=0,scratch=0,wear=.3,dents=.9,tint='6f5a38',scale=2,micro=.6)
    F=lambda x,z:(V((x,-.05*sin(x*2.2)-.06*abs(z)*.6-.03*NO.noise(V((x*2,z*2,1))),z)),V((0,-1,0))); q=random.Random(5)
    edge=[(-1.35,-.92,X)]+[(-1.35+2.7*i/9,-.92+q.uniform(-.03,.03),X) for i in range(1,9)]+[(1.35,-.92,X)]+[(1.35+q.uniform(-.03,.02),-.92+1.35*i/5,X) for i in range(1,5)]+[(1.28,.50,X),(1.05,.56,X),(1.0,.74,X),(.80,.78,X),(.72,.95,X)]+[(.72-2.07*i/7,.95+q.uniform(-.03,.03),X) for i in range(1,7)]+[(-1.35,.95,X)]
    plated(edge,pp,R,F,.0,.05,None,groove=False,puff=0,sharp=2); roll([(1.33,.44),(1.26,.50),(1.05,.56),(1.0,.74),(.80,.78),(.72,.95)],F,.04,.04,black,R,close=False)
    plated([(-1.33,.93,X),(-.1,-.12,X),(.72,.93,X)],pp,R,F,.05,.03,None,groove=False,puff=.01,sharp=6); plated([(-1.33,-.90,X),(1.33,-.90,X),(.0,.20,X)],pp,R,F,.03,.03,None,groove=False,puff=.01,sharp=6)
    bl=metal('bl','5c120c',.32,'a84030',metallic=0,scratch=.1,dents=.6,micro=.05); W=[(.40+.05*sin(3*a+1)+.025*sin(7*a)) for a in [2*pi*i/48 for i in range(48)]]; plated([(q_*cos(2*pi*i/48)-.05,q_*sin(2*pi*i/48)-.12) for i,q_ in enumerate(W)],bl,R,F,.07,.07,None,groove=False,puff=.03,sharp=2); roll(circ(-.05,-.12,.29,40),F,.165,.025,bl,R); mark('bull',F,-.05,-.12,.20,.16,bl,bl)
    def kn(): blade([(-.10,-.1,X),(.10,-.1,X),(.13,.7),(0,1.5,X),(-.10,.8)],.045,second,steel,.06); put_box_((0,0,-.18),(.42,.20,.15),.04,main); hilt(-.24,.80,.09,hide); ball_(V((0,0,-1.10)),.10,V((0,0,-1)),trim2,R)
    grp(kn,at(.62,-.38,.10,rx=16,ry=158)); [line(F,[(-1.15+.0*k,-.42-.12*k),(-.95,-.40-.12*k),(-.78+.05*(k%2),-.43-.12*k)],.09,.014,black,k=.5) for k in range(3)]
    studio(R,'ff5a3c',turn=(16,-8,-16),wide=4.0,aim=(.06,0,.22))
