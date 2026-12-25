# One function for each quest, with the kit of the items (../items/forge.py). make.py says how to run it.
# What a quest asks for, as a thing on the desk of command: worn army gear in the materials of the items.
theme(('7c8088','c8ccd2','5a5650'),('3c3e44','9a9ea6','3a352f'),('a8854a','ecd09a','6a5432'),('8a7a58','cdbb8e','4e4634'),'4a3020','2a2e36','6a2a24','5e3e26',lit=('ffb040','fff0c0',1.0))
blue=leather('blue','1c2c3a','5c7688'); blue2=leather('blue2','121c26','43586a')
paper=metal('paper','a8946a',.82,'d8c8a0',grime='3a2410',tint='8a7048',metallic=0,wear=.25,scratch=.15,scale=2.2,dents=.7,micro=.25)
ink=metal('ink','241a14',.8,'4a382a',metallic=0,wear=.2,scratch=0)
wax=metal('wax','7a1414',.34,'b84a3c',grime='2a0606',tint='5c0e10',metallic=0,wear=.3,scratch=.1,dents=.9,micro=.1)
ribbon=metal('ribbon','6a1a1a',.7,'9a4a40',grime='1c0606',metallic=0,wear=.3,scratch=0,cloth=70,dents=.4)
def command_wants_results():
    # orders on parchment, nailed down with a dagger
    q=random.Random(3); L_=1.42; Z=1.02
    def flat_(u,z): return V((u,-.02-.035*sin(u*2.1+z*1.3)-.02*sin(z*5+u),z+.012*sin(u*3)))
    def pos(u,z):
        a=abs(u); s=1 if u>0 else -1
        if a<=L_: return flat_(u,z)
        b=flat_(s*L_,z); w=(a-L_)/.17; k=.20-.0135*w; return V((s*(L_+k*sin(w)*1.0),b.y-.20+k*cos(w)*1.0,b.z))
    ragged=lambda x:.05*NO.noise(V((x*3.1,1.7,0)))+.03*NO.noise(V((x*9,4,0)))
    skin(lambda u,z:pos(u,z*(1+.03*NO.noise(V((u*4,z,3))))),-L_-1.25,L_+1.25,-Z,Z,paper,260,60,.018,ragged)
    S=lambda x,z:(flat_(x,z),V((0,-1,0)))
    for s in(1,-1):
        grp(lambda:(shaft(-Z-.20,Z+.20,.085,oak,24),[turned([(.09,z-.02),(.15,z),(.17,z+.05),(.12,z+.10),(.13,z+.15),(.07,z+.21),(.002,z+.22)],trim,R,28,'knob',bevel=.006) for z in(Z+.10,)],grp(lambda:turned([(.09,-.02),(.15,0),(.17,.05),(.12,.10),(.13,.15),(.07,.21),(.002,.22)],trim,R,28,'knob',bevel=.006),at(0,0,-Z-.10,rx=180))),at(s*L_,-.22,0))
    # the heading, the lines and three that are struck off
    mark('crown',S,-.86,.60,.17,-.030,wax,ink)
    def words(z,x0,x1,h,r):
        # joined writing: loops of uneven height, now and then a tall stroke
        x=x0
        while x<x1-.06:
            l=min(x1-x,q.uniform(.10,.30)); n=max(2,int(l/(h*.62))); P=[]
            for i in range(n*8+1): t=i/8; k=1.9 if q.seed(int(x*999)+int(t)) or q.random()<.22 else 1; w=2*pi*t; P.append((x+l*t/n-.30*h*sin(w),z+h*.5*k*(1-cos(w))/1-.02*h))
            q.seed(int(x*7919)+int(z*131)); roll(P,S,.010,r,ink,R,'word',close=False,flatk=.22,taper=lambda t:.7+.5*abs(sin(t*9))); x+=l+.075
    words(.52,-.56,.72,.10,.0095)
    for k in range(5): words(.24-.165*k,-1.05,1.05 if k<3 else .30 if k==3 else .02,.052,.0052)
    # the dagger goes through at the right
    def dagger():
        blade([(0,-1.15,X),(.085,-.80),(.10,.0,X),(-.10,.0,X),(-.085,-.80)],.035,main,steel,.045); plated([(-.36,.02,X),(-.30,.10),(0,.13),(.30,.10),(.36,.02,X),(.30,-.03),(0,-.05),(-.30,-.03)],trim,R,flat,.02,.06,None,both=False,puff=.02); plated([(-.36,.02,X),(-.30,.10),(0,.13),(.30,.10),(.36,.02,X),(.30,-.03),(0,-.05),(-.30,-.03)],trim,R,lambda x,z:(V((x,0,z)),V((0,1,0))),.02,.06,None,puff=.02)
        for s in(1,-1): globe((s*.37,0,.03),.062,trim)
        shaft(.08,.66,.070,black,24); wrap(.12,.62,.078,hide,.040); cap_(.10,.078,trim,.04); cap_(.64,.078,trim,.04); turned(smooth_([(.05,.66),(.12,.72),(.13,.80),(.08,.88),(.002,.90)]),trim,R,32,'pommel',bevel=0,angle=70); cabochon(lambda x,z:(V((x,-.10,z)),V((0,-1,0))),0,.78,.0,.05,wax,trim)
    grp(dagger,M.Translation((.62,-.03,-.36))@Euler((rad(42),rad(24),rad(10))).to_matrix().to_4x4()@M.Translation((0,0,.92))@M.Scale(1.12,4))
    for k in range(7): a=q.uniform(0,6.28); l=q.uniform(.10,.24); roll([(.62+cos(a)*l*i/6,-.36+sin(a)*l*i/6+.01*sin(i*2)) for i in range(7)],S,.012,.010,ink,R,'tear',close=False,flatk=.4,taper=lambda t:1-.8*t)
    # seal and ribbons
    for s,l in((-.10,.62),(.12,.50)):
        P=[(-.42+s*(.4+t),-.62-l*t) for t in [i/10 for i in range(11)]]; bm=bmesh.new(); G=[[bm.verts.new((x+w+.0,-.045-.03*sin(i*.9)*min(1,i/5),z-(.05 if i==10 and w==0 else 0)+(.07 if i==10 and w==0 else 0))) for w in(-.075,0,.075)] for i,(x,z) in enumerate(P)]; [bm.faces.new((a[j],a[j+1],b[j+1],b[j])) for a,b in zip(G,G[1:]) for j in(0,1)]; o=put('band',bm,ribbon,R,bevel=0,angle=80); m_=o.modifiers.new('s','SOLIDIFY'); m_.thickness=.014
    P=[(-.42+(.255+.03*NO.noise(V((cos(a)*1.4,sin(a)*1.4,2)))*2)*cos(a),-.60+(.255+.03*NO.noise(V((cos(a)*1.4,sin(a)*1.4,2)))*2)*sin(a)) for a in [2*pi*i/60 for i in range(60)]]
    stack(P,[(0,.03),(-.01,.07),(.02,.115),(.05,.12),(.07,.09),(.09,.085)],wax,R,'seal',bevel=.012,angle=60); mark('star',S,-.42,-.60,.17,.062,wax,wax)
    studio(R,'d0a060',turn=(14,-7,-13),wide=5.05,aim=(0,0,.05))
def silence_please():
    # a book of spells that nobody opens any more
    W,H=1.02,1.32; T_=.30
    def cover(y,s): 
        f=front(y) if s>0 else (lambda x,z:(V((x,y,z)),V((0,1,0))))
        plated([(-W,-H,X),(W,-H,X),(W,H,X),(-W,H,X)],blue,R,f,0,.09,blue2,.030,puff=.02); return f
    F=cover(-T_,1); cover(T_,-1)
    put_box_((.02,0,0),(1.92,T_*2+.02,2*H-.05),.02,paper)
    for z in(1,-1): [sweep([(-W+.10,y,z*(H-.024)),(W-.07,y,z*(H-.024))],ring2(.0055,6),ink,R,'leaf',bevel=0) for y in [T_*(-.85+.17*i) for i in range(11)]]
    [sweep([(W-.06,y,-H+.05),(W-.06,y,H-.05)],ring2(.0055,6),ink,R,'leaf',bevel=0) for y in [T_*(-.85+.17*i) for i in range(11)]]
    # the spine with its bands
    skin(lambda a,z:V((-W-.02-.16*cos(a),.40*sin(a),z)),-pi/2,pi/2,-H,H,blue2,30,30,.05)
    for z in(-.92,-.34,.34,.92): sweep([(-W-.03-.185*cos(a),.41*sin(a),z) for a in [-pi/2+pi*i/20 for i in range(21)]],ring2(.045,10),trim2,R,'band',up=V((0,0,1)),bevel=0,angle=80)
    for x in(1,-1):
        for z in(1,-1):
            P=[(x*(W+.02),z*(H+.02),X),(x*(W-.46),z*(H+.02),X),(x*(W-.36),z*(H-.20)),(x*(W-.20),z*(H-.36)),(x*(W+.02),z*(H-.46),X)]
            plated(P if x*z<0 else P[::-1],trim,R,F,.09,.03,trim2,.016,groove=False,puff=.015); stud(F,x*(W-.12),z*(H-.12),.13,.045,main)
    # an eye that is closed, with light still under the lid
    plated(circ(0,.0,.60,48),black,R,F,.085,.02,trim,.024,groove=False,puff=0,sharp=3)
    roll(circ(0,0,.52,60),F,.105,.016,lit,R); [roll([(.40*cos(a),.40*sin(a)),(.50*cos(a),.50*sin(a))],F,.105,.014,lit,R,close=False) for a in [2*pi*k/16 for k in range(16)]]; [roll(circ(.80*sx,.86*sz,.02,8),F,.10,.012,trim,R) for sx in(1,-1) for sz in(0,)]
    scroll(-.30,.86,.52,0,1.,F,.095,trim2,R,.014,2); scroll(.30,.86,.52,pi,-1.,F,.095,trim2,R,.014,2)
    # a chain from each corner, and all four hang on the shackle of the lock
    b=-T_-.20; Y=b-.22; K=1.05; low=-.55
    for s in(1,-1):
        for z0,P in((.62,[(.58,b-.12,.46),(1.14,b+.10,.96),(1.34,0,1.08),(1.12,.52,1.06)]),(.42,[(.66,b-.12,-.36),(1.14,b+.10,-.96),(1.34,0,-1.08),(1.12,.52,-1.06)])):
            leg=V((s*.22*K,Y,low+z0*K)); P=[V((s*x,y,z)) for x,y,z in P]; d=(P[0]-leg).normalized(); u=(V((0,1,0))-d*d.y).normalized()
            c=leg+d*.13; sweep([c+d*((.10 if cos(a)>0 else -.10)+.11*cos(a))+u*.115*sin(a) for a in [2*pi*(i+.5)/40 for i in range(40)]],ring2(.036,12),steel,R,'link',close=True,up=d.cross(u),bevel=0,angle=80)
            chain([c+d*.17]+P,.092,main,14)
    LF=front(b-.16)
    def lock():
        sweep(curve([(-.22,0,.08),(-.22,0,.40),(-.22,0,.70),(-.14,0,.90),(0,0,.97),(.14,0,.90),(.22,0,.70),(.22,0,.40),(.22,0,.08)],10),ring2(.060,14),steel,R,'shackle',bevel=0,angle=80)
        put_box_((0,0,-.14),(.74,.24,.66),.10,second); f=front(-.12); plated([(-.30,-.40,X),(.30,-.40,X),(.33,.12,X),(0,.20),(-.33,.12,X)],main,R,f,.0,.035,trim,.022,puff=.015,groove=False); [stud(f,x,z,.04,.030,trim) for x in(-.24,.24) for z in(-.33,.07)]
        disc(f,0,-.10,.05,.115,trim); plated(circ(0,-.07,.040,20),black,R,f,.088,.012,None,puff=0,groove=False,sharp=2); plated([(-.018,-.08,X),(.018,-.08,X),(.032,-.17,X),(-.032,-.17,X)],black,R,f,.088,.012,None,puff=0,groove=False,sharp=2)
    grp(lock,at(0,Y,low,s=K)); studio(R,'ffb050',turn=(14,-9,24),wide=5.2,aim=(-.04,0,.0))
def a_song():
    # a lute that has been on every road
    light_=wood('spruce','a87c48','dcb880',(9,9,.6)); O=[(.10,.62),(.34,.48),(.66,.02),(.80,-.52),(.66,-1.02),(.30,-1.27),(0,-1.32),(-.30,-1.27),(-.66,-1.02),(-.80,-.52),(-.66,.02),(-.34,.48),(-.10,.62)]
    C=swept(O,8); stack(C,[(.0,-.02),(0,.03),(.006,.045)],light_,R,'board',bevel=.008)
    # the bowl behind, of ribs in two woods
    n=len(C)
    for k in range(9):
        a0,a1=pi*k/9,pi*(k+1)/9
        def rib(u,t,a0=a0,a1=a1): 
            a=a0+(a1-a0)*u; z=-1.32+1.96*t; w=max(.004,.80*(sin(pi*min(1,max(0,t))**.80)**.62)) if t<.999 else .10; return V((w*cos(a),.02+w*.78*sin(a)+.02*sin(pi*u),z))
        skin(rib,0,1,0,.985,(oak,hide3)[k%2],8,50)
    roll(C,front(0),.045,.030,oak,R); roll(inset([V(p) for p in C],.07),front(0),.046,.010,ink,R)
    # the rose
    F=front(-.045); plated(circ(0,-.20,.27,40),black,R,F,-.01,.014,None,puff=0,groove=False,sharp=2); roll(circ(0,-.20,.28,60),F,.008,.024,trim2,R)
    for k in range(6): a=pi*k/6; roll([(.27*cos(a)*(i/10-1),-.20+.27*sin(a)*(i/10-1)) for i in range(21)],F,.010,.012,light_,R,close=False); 
    [roll(circ(.13*cos(2*pi*k/6),-.20+.13*sin(2*pi*k/6),.13,30),F,.012,.010,light_,R) for k in range(6)]; stud(F,0,-.20,.012,.035,trim)
    [scroll(s*.36,-.64,.30,-pi/2+s*.5,-s*1.,F,.002,ink,R,.010,2) for s in(1,-1)]
    # neck, frets, strings, pegs
    grp(lambda:put_box_((0,0,0),(.235,.13,1.42),.03,oak),at(0,.01,1.20)); plated([(-.098,-.02,X),(.098,-.02,X),(.092,1.88,X),(-.092,1.88,X)],black,R,front(-.05),.0,.03,None,puff=.004,groove=False)
    [sweep([(-.105,-.085,z),(0,-.092,z),(.105,-.085,z)],ring2(.011,8),trim,R,'fret',bevel=0) for z in(.62,.80,.97,1.13,1.28,1.42,1.55,1.67,1.78)]
    plated([(-.36,-.94,X),(-.28,-.87),(0,-.85),(.28,-.87),(.36,-.94,X),(.28,-.985),(0,-.99),(-.28,-.985)],oak,R,F,.0,.06,None,puff=.02,groove=False)
    [sweep([(-.075+.03*i-.0,-.115,-.92),(-.063+.0252*i,-.115,1.87)],ring2(.0065,6),bone,R,'string',bevel=0) for i in range(6)]
    def head():
        put_box_((0,0,.36),(.20,.13,.80),.03,oak); put_box_((0,0,.78),(.26,.16,.12),.03,trim)
        for i in range(6):
            s=1 if i%2 else -1; z=.12+.10*i; grp(lambda:(shaft(-.02,.20,.020,black,12),turned([(.022,.18),(.060,.22),(.070,.29),(.045,.36),(.002,.38)],bone,R,18,'peg',bevel=.004)),at(s*.09,0,z,ry=s*90))
    grp(head,at(0,-.0,1.90,rx=-52))
    # a ribbon from somebody at the neck, and a dent with a patch
    wrap(1.93-.62,1.93-.50,.135,ribbon,.030)
    for s,l in((-1,.66),(1,.50)):
        Q=curve([(0,-.14,1.36),(s*.18,-.20,1.22),(s*.22,-.16,1.22-l*.5),(s*.34,-.22,1.22-l)],8); sweep(Q,[(-.055,-.006),(.055,-.006),(.055,.006),(-.055,.006)],ribbon,R,'tail',bevel=0,angle=80,up=V((0,1,0)))
    globe((0,-.15,1.36),.055,ribbon)
    plated([(.30,-1.02,X),(.56,-.96,X),(.60,-.76,X),(.36,-.80,X)],trim2,R,F,.0,.014,None,puff=0,groove=False); [stud(F,x,z,.014,.018,trim) for x,z in((.35,-.98),(.53,-.93),(.56,-.79),(.40,-.83))]
    studio(R,'e0a050',turn=(8,58,-14),wide=5.15,aim=(.42,0,.28))
def everybody_comes_home():
    # the lantern at the gate, left burning until the last one is back
    flame=glow('flame','ff9a30',5,'fff0c0'); pane=crystal('pane','ffe2b4',.03,.02,1.05)
    def lantern():
        turned(smooth_([(.78,-1.02),(.80,-.94),(.70,-.86),(.60,-.82),(.56,-.72)]),trim2,R,48,'foot',bevel=.008,angle=50); [ringat(z,q,w,trim) for z,q,w in((-.98,.79,.035),(-.74,.60,.030),(.62,.60,.035))]
        turned([(.50,-.72),(.50,.62)],pane,R,48,'pane',bevel=0,angle=80)
        turned([(.20,-.74),(.21,-.30),(.17,-.22),(.03,-.24)],bone,R,28,'candle',bevel=.02); [globe((.205*cos(a),.205*sin(a),-.34-l),.035,bone,(1,1,2.6)) for a,l in((-1.2,.04),(-2.1,.10),(-.4,.0),(1.4,.05))]; shaft(-.24,-.12,.012,black,8)
        turned(smooth_([(.01,-.17),(.075,-.08),(.085,.02),(.045,.18),(.004,.36)]),flame,R,24,'flame',bevel=0,angle=80); lamp_(0,-.02,.08,26,'ffa040')
        for k in range(6):
            a=2*pi*k/6+.26; c,s=cos(a),sin(a); sweep(curve([(.58*c,.58*s,-.76),(.66*c,.66*s,-.40),(.66*c,.66*s,.30),(.58*c,.58*s,.62)],8),ring2(.030,10),main,R,'bar',up=V((-s,c,0)),bevel=0,angle=80); globe((.64*c,.64*s,.62),.05,trim)
        ringat(-.05,.665,.022,main)
        turned(smooth_([(.80,.62),(.76,.70),(.52,.86),(.34,1.02),(.28,1.16)])+smooth_([(.36,1.18),(.35,1.26),(.16,1.38),(.02,1.42)]),second,R,48,'roof',bevel=.008,angle=40); [ringat(z,q,w,trim) for z,q,w in((.64,.80,.032),(1.18,.35,.028))]
        for k in range(8): a=2*pi*k/8; globe((.315*cos(a),.315*sin(a),1.08),.045,black,(1,1,1.5))
        sweep([V((.17*cos(a),0,1.55+.17*sin(a))) for a in [2*pi*i/36 for i in range(36)]],ring2(.035,12),main,R,'eye',close=True,bevel=0,angle=80)
    grp(lantern,at(.38,0,-.32,ry=5))
    # the iron arm it hangs on
    put_box_((-1.72,.0,.35),(.26,.20,2.55),.05,oak); plated([(-1.88,-.45,X),(-1.56,-.45,X),(-1.56,1.45,X),(-1.72,1.58),(-1.88,1.45,X)],second,R,front(-.10),.0,.05,trim2,.018,groove=False); [stud(front(-.10),-1.72,z,.05,.055,trim) for z in(-.28,.52,1.28)]
    sweep(curve([(-1.70,-.10,1.36),(-.60,-.06,1.40),(.30,0,1.42),(.62,0,1.36),(.68,0,1.22),(.56,0,1.13),(.46,0,1.15)],12),ring2(.062,14),main,R,'arm',bevel=0,angle=80); sweep(curve([(-1.68,-.12,.05),(-1.10,-.08,.22),(-.72,-.06,.74),(-.50,-.05,1.34)],12),ring2(.045,12),main,R,'brace',bevel=0,angle=80)
    sweep([(-1.24+(.36-.055*a)*sin(a),-.08,1.0+(.36-.055*a)*cos(a)) for a in [i*.15 for i in range(38)]],ring2(.030,10),trim2,R,'curl',bevel=0,angle=80); globe((-1.24,-.08,1.0),.065,trim)
    studio(R,'ffb050',turn=(9,0,12),wide=5.55,aim=(-.42,0,.06))
def before_the_bell_rings():
    # the bell of the garrison, already on its way
    def bell():
        P=smooth_([(1.02,-1.02),(.99,-.94),(.84,-.74),(.72,-.42),(.64,0),(.58,.30),(.42,.50),(.18,.58),(.02,.59)],8); I=smooth_([(.02,.50),(.38,.42),(.52,.22),(.60,-.10),(.68,-.46),(.80,-.76),(.93,-1.0)],8)
        turned(I+P,trim,R,72,'bell',bevel=0,angle=50); [ringat(z,q,w,trim2,n=90) for z,q,w in((-1.01,.985,.045),(-.76,.862,.024),(-.70,.835,.018),(.16,.618,.022),(.22,.606,.016))]
        S=lambda x,z:(lambda a,q:(V((q*sin(a),-q*cos(a),z)),V((sin(a),-cos(a),.12)).normalized()))(x/.70,lerp(z,[(b,a) for a,b in P[::-1]][::-1] if P[0][1]<P[-1][1] else P))
        mark('crown',S,0,-.24,.24,.02,trim2,trim2); [stud(S,.70*2*pi*k/18,.02,.004,.030,trim2) for k in range(18)]
        roll([(.62,-1.02),(.70,-.88),(.60,-.74),(.68,-.62),(.62,-.54)],S,.004,.010,black,R,'crack',close=False,flatk=.4,taper=lambda t:1-.7*t)
        grp(lambda:(shaft(-1.2,0,.05,black,14),globe((0,0,-1.36),.21,main,(1,1,1.15)),shaft(-1.74,-1.5,.06,main,14)),at(-.04,0,.40,ry=-20))
        for s in(1,-1): sweep(curve([(s*.10,0,.55),(s*.26,0,.70),(s*.22,0,.90),(s*.08,0,.98)],8),ring2(.060,12),trim2,R,'crown',bevel=0,angle=80)
        # the beam it turns with
        put_box_((0,0,1.02),(2.30,.42,.40),.07,oak)
        for s in(1,-1): put_box_((s*.44,0,1.02),(.17,.48,.46),.04,second); [stud(front(-.24),s*.44,z,.0,.05,trim) for z in(.93,1.11)]; put_box_((s*1.10,0,1.02),(.14,.47,.45),.04,trim2); grp(lambda:turned([(.10,0),(.10,.22),(.15,.24),(.15,.32),(.04,.35)],main,R,28,'pin',bevel=.006),at(s*1.16,0,1.02,ry=s*90))
    grp(bell,at(0,0,0,ry=17))
    # the rope somebody is about to pull
    C=curve([(1.02,-.26,.72),(1.18,-.30,.30),(1.24,-.26,-.20),(1.36,-.30,-.78)],16)
    for ph in(0,pi): sweep([p+V((.034*sin(i*.9+ph),.034*cos(i*.9+ph),0)) for i,p in enumerate(curve(C,2))],ring2(.042,10),hide3,R,'rope',bevel=0,angle=80)
    globe((1.36,-.30,-.84),.10,hide3); [sweep([(1.36,-.30,-.86),(1.36+.05*cos(a),-.30+.05*sin(a),-1.0),(1.36+.10*cos(a),-.30+.10*sin(a),-1.16)],ring2(.014,6),hide3,R,'tuft',bevel=0) for a in [2*pi*k/14 for k in range(14)]]
    studio(R,'e0a050',turn=(-7,0,14),wide=5.35,aim=(.12,0,.0))
def clean_boots():
    # polished for the parade, and the brush that did it
    shine=leather('shine','2e1a10','7a4a2c',.24); shine2=leather('shine2','1c100a','5c3822',.26)
    def boot(s):
        f=body([(-2.3,.32),(-1.9,.31),(-1.2,.40),(-.62,.50),(-.30,.54)],[(-2.3,.36),(-1.9,.33),(-1.2,.41),(-.62,.50),(-.30,.54)],crease(.022,1.8,3.2,9+s),lambda z:(0,.10*max(0,-.2-z))); S=surface(f); skin(f,-LAP-.16,LAP+.16,-2.38,-.30,shine,120,80,thick=.05)
        W=((0,.26),(.35,.31),(.75,.34),(1.02,.27),(1.18,.14),(1.24,.01)); H_=((0,.62),(.30,.50),(.60,.36),(.95,.27),(1.15,.17),(1.24,.01))
        foot=lambda x,t:V((lerp(t,W)*sin(x),.42-t*1.12,-2.42+lerp(t,H_)*max(0,cos(x))**.62)); skin(foot,-pi/2,pi/2,0,1.24,shine,60,70)
        # toe, sole and heel
        skin(lambda x,t:foot(x,t)+V((sin(x)*.018,-.018*(t>1),.018*max(0,cos(x)))),-pi/2,pi/2,.80,1.24,shine2,50,30); roll([(-pi/2+pi*i/30,0) for i in range(31)],lambda x,z:(foot(x,.80)+V((0,0,.012)),V((sin(x),0,max(.05,cos(x)))).normalized()),.01,.016,hide3,R,close=False)
        O=[V((x,y,0)) for x,y in((-.27,.50),(-.33,.10),(-.37,-.42),(-.29,-.80),(0,-1.02),(.29,-.80),(.37,-.42),(.33,.10),(.27,.50))]; O=[p for p in curve(O,6,True)]
        def slab(P,z0,z1,m):
            bm=bmesh.new(); a=[bm.verts.new((p.x,p.y,z0)) for p in P]; b=[bm.verts.new((p.x,p.y,z1)) for p in P]; bm.faces.new(a); bm.faces.new(b); n=len(P); [bm.faces.new((a[j],a[(j+1)%n],b[(j+1)%n],b[j])) for j in range(n)]; put('sole',bm,m,R,bevel=.015)
        slab(O,-2.50,-2.41,hide2); slab([p*1.0 for p in O if p.y>.02],-2.66,-2.50,black)
        # turned-down top, laces, a strap
        cuff=body([(-.72,.60),(-.30,.62),(-.24,.57)],[(-.72,.60),(-.30,.62),(-.24,.57)],crease(.02,2,3,4+s)); CS=surface(cuff); skin(cuff,-LAP-.16,LAP+.16,-.70,-.24,hide3,110,20,.05,lambda x:-.10*max(0,1-abs(x)/.9)); roll([(-2.9+5.8*i/80,-.66-.10*max(0,1-abs(-2.9+5.8*i/80)/.9)) for i in range(81)],CS,.02,.013,trim,R,close=False)
        for i in range(6):
            z=-1.98+.18*i; [stud(S,q*.24,z,.03,.030,trim) for q in(1,-1)]
            if i<5: roll([(-.24,z),(0,z+.10),(.24,z+.18)],S,.045,.020,cloth2,R,close=False); roll([(.24,z),(0,z+.08),(-.24,z+.18)],S,.055,.020,cloth2,R,close=False)
        strap(S,[(-2.8,-2.12),(-1.3,-2.10),(0,-2.14),(1.3,-2.10),(2.8,-2.12)],hide2,.06,.05,None)
    grp(boot,at(-.62,.10,1.50,rz=-52),1); grp(boot,at(.42,-.32,1.50,rz=-36),-1)
    def brush():
        O=[V((x,0,z)) for x,z in((-.62,-.12),(-.50,-.22),(0,-.25),(.50,-.22),(.62,-.12),(.62,.12),(.50,.22),(0,.25),(-.50,.22),(-.62,.12))]; O=[(p.x,p.z) for p in curve(O,5,True)]
        stack(O,[(.0,-.02),(0,.10),(.03,.20),(.10,.25)],oak,R,'back',bevel=.012); q=random.Random(4)
        for x in range(15):
            for z in range(6):
                a,b=-.52+1.04*x/14,-.17+.34*z/5
                if (a/.60)**4+(b/.23)**4<1: [sweep([(a+q.uniform(-.02,.02),.02,b+q.uniform(-.02,.02)),(a*1.05+q.uniform(-.04,.04),.30+q.uniform(-.02,.02),b*1.08+q.uniform(-.04,.04))],ring2(.009,5),furm,R,'hair',bevel=0,caps=False) for k in range(5)]
    grp(brush,at(1.52,-.55,-.80,rx=-62,rz=0,ry=16))
    studio(R,'d0a060',turn=(13,0,0),wide=5.2,aim=(.26,0,.10))
def command_wants_a_report():
    # a spyglass, and what was seen through it
    glass=crystal('glass','7fb0d8',.10,.02,1.5)
    def tube():
        turned([(.33,-1.50),(.33,-.10)],hide2,R,48,'big',bevel=.004); wrap(-1.38,-.18,.335,hide,.075)
        [turned([(q*.96,z-h),(q,z-h*.7),(q*1.05,z),(q,z+h*.7),(q*.96,z+h)],trim,R,48,'hoop',bevel=.006) for q,z,h in((.39,-1.46,.06),(.385,-.12,.10))]
        turned([(.002,-1.60),(.335,-1.60),(.335,-1.80),(.42,-1.80),(.42,-1.52),(.36,-1.48),(.335,-1.48)],trim,R,56,'mouth',bevel=.01); turned(smooth_([(.33,-1.70),(.24,-1.755),(.12,-1.78),(.002,-1.785)]),glass,R,48,'lens',bevel=0,angle=80); turned([(.32,-1.62),(.001,-1.62)],black,R,40,'dark',bevel=0)
        turned([(.27,-.10),(.27,.78)],trim2,R,48,'mid',bevel=.004); turned([(.27,.70),(.325,.72),(.33,.80),(.30,.86),(.22,.87)],trim,R,48,'ring',bevel=.008)
        turned([(.215,.80),(.215,1.52)],trim,R,48,'thin',bevel=.004); turned(smooth_([(.215,1.48),(.27,1.54),(.27,1.64),(.20,1.74),(.25,1.84),(.24,1.90),(.10,1.90)]),black,R,48,'eye',bevel=.004,angle=60); [ringat(z,q,.014,trim) for z,q in((.10,.272),(.18,.272),(1.0,.217),(1.06,.217))]
        S=lambda x,z:(V((.27*sin(x/.27),-.27*cos(x/.27),z)),V((sin(x/.27),-cos(x/.27),0))); mark('star',S,-.02,.44,.11,.014,trim,trim)
    grp(tube,at(-.05,.10,.26,ry=62)@M.Rotation(rad(0),4,'Z'))
    def note():
        bm=None; P=[(( .16-.0085*t)*cos(t),(.16-.0085*t)*sin(t)) for t in [i*.18 for i in range(76)]]
        skin(lambda u,z:(lambda i:V((P[i][0],P[i][1],z+.012*NO.noise(V((i*.12,z*2,1))))))(max(0,min(75,int(round(u))))),0,75,-.82,.82,paper,75,24,.010)
        turned([(.170,-.09),(.178,-.07),(.178,.07),(.170,.09)],ribbon,R,40,'band',bevel=.004)
        C=[((.15+.02*NO.noise(V((cos(a)*1.4,sin(a)*1.4,2)))*2)*cos(a),(.15+.02*NO.noise(V((cos(a)*1.4,sin(a)*1.4,2)))*2)*sin(a)) for a in [2*pi*i/48 for i in range(48)]]; grp(lambda:(stack(C,[(0,0),(-.008,.03),(.012,.065),(.035,.068),(.05,.05)],wax,R,'seal',bevel=.008,angle=60),mark('star',front(-.04),0,0,.10,.035,wax,wax)),at(0,-.17,0))
        for s,l in((-1,.42),(1,.34)): sweep(curve([(s*.05,-.18,-.04),(s*.10,-.20,-.20),(s*.12,-.16,-.04-l)],8),[(-.05,-.005),(.05,-.005),(.05,.005),(-.05,.005)],ribbon,R,'tail',bevel=0,angle=80)
    grp(note,at(.52,-.42,-.66,ry=74))
    studio(R,'d0a060',turn=(12,0,30),wide=4.8,aim=(.02,0,.0))
