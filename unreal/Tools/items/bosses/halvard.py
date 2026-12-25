# The court of the man who shot the king's deer: black ice, silver crown work, white fur, midnight blue.
theme(('2e3a55','8ea6cc','1a2030'),('8494a6','dfe9f2','3a4656'),('c2c8cc','ffffff','5a6470'),('a88a50','ead2a0','5a4c34'),'2e2a30','1e2844','8a949e','383438',('4a90ff','dcecff',1.1),bone='b0aca0',fur='b4b8bc')
blk=crystal('blk','20365c',.03,.05,1.35)
exec((HERE/'frost.py').read_text(encoding='utf8'),globals())
def door_of_the_frozen_hall():
    B=dome_(.26,1.8); A=[(-1.08,-1.85,X),(1.08,-1.85,X),(1.08,.75,X),(.95,1.25),(.55,1.72),(0,1.95,X),(-.55,1.72),(-.95,1.25),(-1.08,.75,X)]
    plated(A,second,R,B,-.03,.14,trim,.060,puff=.01); plated([(x*.86,z*.90-.0)+tuple(k) for x,z,*k in A],black,R,B,.09,.03,None,groove=False,puff=0)
    for s in(1,-1):
        plated([(s*.03,-1.60,X),(s*.86,-1.60,X),(s*.86,.68,X),(s*.74,1.08),(s*.42,1.46),(s*.03,1.68,X)][::s],main,R,B,.11,.06,trim,.022,puff=.01)
        for z0,z1 in((-1.42,-.62),(-.46,.34)): plated([(s*.16,z0,X),(s*.72,z0,X),(s*.72,z1,X),(s*.16,z1,X)][::s],blk,R,B,.165,.045,trim2,.018,groove=False,puff=.02)
        plated([(s*.16,.50,X),(s*.72,.50,X),(s*.60,.96),(s*.36,1.24),(s*.16,1.36,X)][::s],blk,R,B,.165,.045,trim2,.018,groove=False,puff=.02)
        mark('flake',B,s*.44,-.06,.24,.22,trim,trim); [scroll(s*.44,-1.02,.40,pi/2+q*pi/2,s*(1 if q>0 else -1),B,.215,trim,R,.014,1) for q in(1,-1)]
        p,nn=B(s*.12,.0); eyelet(0,0,.0001,.0001,trim) if False else sweep([p+nn*.24+V((.095*sin(a),-.01,-.10+.095*cos(a))) for a in [2*pi*i/30 for i in range(30)]],ring2(.028,8),trim2,R,'handle',close=True,bevel=0,angle=80); stud(B,s*.12,.02,.19,.055,trim2)
    q=random.Random(5)
    for x,l,w in((-.90,.55,.13),(-.62,.72,.15),(-.30,.5,.12),(.05,.62,.14),(.40,.46,.11),(.72,.66,.14),(.95,.45,.11)): p,nn=B(x,-1.80); shard(p+nn*.05,(nn*.45+V((x*.25,0,-1))),l,w,ice,q.choice((5,6)),turn=q.uniform(0,60))
    for s in(1,-1): p,nn=B(s*.98,1.12); growth(p,(s*.7,-.4,.7),.62,.13,ice,7,s+3)
    crown=[(-.42,1.86,X),(.42,1.86,X),(.56,2.42,X),(.28,2.12,X),(0,2.62,X),(-.28,2.12,X),(-.56,2.42,X)]; plated(crown,trim2,R,B,.10,.07,trim,.022,puff=.01); [stud(B,x,z,.18,.055,lit) for x,z in((0,2.10),(-.32,2.02),(.32,2.02))]
    studio(R,'60a0ff',turn=(4,0,-24),wide=6.3,aim=(0,0,.10))
def crown_splitter():
    def one():
        F=front(-.02)
        for y in(1,-1):
            mw=M.Scale(y,4,(0,1,0)); plated([(.18,.92,X),(.70,1.06),(1.18,1.62,X),(1.52,1.0),(1.60,.20),(1.36,-.60),(.90,-1.18,X),(.72,-.45),(.18,-.18,X)],second,R,F,.03,.09,trim,.026,mw=mw,puff=.03); plated([(.26,.74,X),(.66,.80),(.98,1.02,X),(1.08,.30),(.88,-.45,X),(.62,-.18),(.26,.0,X)],main,R,F,.12,.03,trim2,.016,mw=mw,groove=False,puff=.01)
            plated([(-.18,.70,X),(-.18,.02,X),(-.62,-.05),(-1.18,.36,X),(-.62,.62)],main,R,F,.03,.10,trim,.024,mw=mw,puff=.02)
        roll([(p.x,p.z) for p in curve([(1.16,0,1.60),(1.52,0,1.0),(1.60,0,.20),(1.36,0,-.60),(.92,0,-1.16)],10)],F,.05,.05,ice,R,close=False); mark('flake',F,.70,.32,.26,.17,trim,trim)
        # a crown round the neck of the axe, bent by the last blow
        blocks([(-.95,.40,.40,.08),(-.80,.46,.46,.09),(.80,.46,.46,.09),(.95,.40,.40,.08)],second).matrix_local=at(0,0,.36,ry=90); turned([(.30,1.30),(.36,1.34),(.36,1.50),(.30,1.52)],trim2,R,40,'crown',bevel=.006); [horn([(.33*cos(a),.33*sin(a),1.44),(.40*cos(a),.40*sin(a),1.70),(.44*cos(a),.44*sin(a),1.94)],.075,trim2,6,.9) for a in [2*pi*k/8 for k in range(8)]]; [ball_(V((.36*cos(a),.36*sin(a),1.42)),.045,V((cos(a),sin(a),0)),lit,R) for a in [2*pi*(k+.5)/8 for k in range(8)]]; growth((0,0,1.3),(0,-.1,1),.75,.16,ice,5,2)
        haft(-4.6,-.5,.13,oak,(-.72,-.95),((-4.0,-1.1),)); growth((1.42,-.1,-.75),(.8,-.5,-.5),.42,.09,ice,5,6); growth((-.9,-.15,.40),(-.8,-.5,.3),.36,.09,ice,5,8)
    grp(one,at(-.28,0,0)); studio(R,'60a0ff',turn=(-6,28,-20),wide=5.4,aim=(.12,0,.22))
def icicles_that_never_fell():
    def one():
        shard((0,0,-.35),(0,0,1),2.7,.21,ice,6,.30,10); shard((.13,-.05,-.35),(.10,-.02,1),1.55,.13,ice,5,.35,30); shard((-.14,.02,-.35),(-.08,.02,1),1.15,.12,ice,6,.35,5); shaft(-.3,1.3,.035,lit,6)
        turned([(.12,-.62),(.24,-.56),(.30,-.42),(.27,-.28),(.18,-.24)],second,R,6,'collar',bevel=.012); [horn([(.24*cos(a),.24*sin(a),-.42),(.42*cos(a),.42*sin(a),-.28),(.36*cos(a),.36*sin(a),-.0)],.062,trim,8,.55) for a in [2*pi*k/6 for k in range(6)]]; hilt(-.62,1.0,.105,cloth,tr=trim2); turned([(.10,-1.66),(.17,-1.74),(.15,-1.88),(.002,-1.98)],trim2,R,6,'pommel',bevel=.01); mark('flake',front(-.27),0,-.42,.09,.02,trim,trim)
    two(one,34,.12,.24,-.05); studio(R,'60a0ff',turn=(6,0,-10),wide=5.0,aim=(0,0,.12))
def bow_of_the_silent_hunt():
    # antlers of the last deer, bound in silver
    F=front(0)
    for s in(1,-1):
        C=limb([(.10,.20),(-.24,.72),(-.26,1.36),(.08,1.98),(.52,2.30),(.52,2.70)],s,bone,(.32,.12),(.28,.11))
        for t,l,k in((.30,.62,1),(.50,.56,1),(.70,.42,1)): i=int(t*len(C)); d=(C[i+1]-C[i-1]).normalized(); o=V((-1,0,.0)); ringed([C[i],C[i]+o*l*.5+V((0,0,s*.12)),C[i]+o*l*.72+V((0,-.03,s*(.20+l*.55)))],.105-.05*t,bone,8,.6,3)
        for t in(.12,.40,.60,.84): bound(C,t,.42-.22*t,.38-.2*t,second,.05,trim)
        plated([(-.24,s*.20,X),(.24,s*.20,X),(.22,s*.55),(.0,s*.98,X),(-.24,s*.60)][::s],main,R,F,.17,.05,trim,.018,puff=.03); mark('flake',F,.0,s*.50,.17,.24,trim,trim); e=C[-1]; growth(e,(.0,-.1,s),.38,.07,ice,4,s+3); drips(lambda x,z:(C[int(max(0,min(1,x))*(len(C)-1))]+V((.03,-.13,0)),V((0,-1,0))),.2,.9,0,6,.34,s+7)
    grip_(.24,.15,cloth); string_(.50,2.46,lit,.012); bowshot('60a0ff',5.9,aim=(-.08,0,0))
def sceptre_of_the_long_night():
    haft(-5,-.62,.115,main,(-.95,-1.15,-2.7),((-2.5,-1.4),),wm=cloth); turned([(.11,-.80),(.22,-.72),(.26,-.58),(.46,-.42),(.62,-.36),(.64,-.24),(.58,-.18)],second,R,40,'cup',bevel=.008)
    # the crown of the hall, closed over a piece of the night
    globe((0,0,.28),.44,blk); lamp_(0,0,.28,3,'90b8ff'); [ball_(V((.40*cos(a*2.4)*sin(b),.40*sin(a*2.4)*sin(b),.28+.40*cos(b)))*1.0+V((0,0,0)),.018,V((0,-1,0)),lit,R) for a,b in [(k,.4+(k*.37)%2.3) for k in range(40)]]; ringat(-.27,.645,.034,trim); [ball_(V((.65*cos(a),.65*sin(a),-.30)),.048,V((cos(a),sin(a),0)),(trim2,lit)[k%2],R) for k,a in enumerate([2*pi*k/16 for k in range(16)])]
    for k in range(8):
        a=2*pi*k/8+.2; c,s_=cos(a),sin(a); 
        if k%2==0: sweep(curve([(.60*c,.60*s_,-.22),(.66*c,.66*s_,.25),(.50*c,.50*s_,.68),(.14*c,.14*s_,.88),(.0,0,.92)],8),cutbox(1,1,.25),trim2,R,'arch',scale=lambda t:(.12-.05*t,.07),bevel=.004); [ball_(V((q*c,q*s_,z)),.036,V((c,s_,.3)),trim,R) for q,z in((.70,.10),(.68,.32),(.60,.55))]
        else: shard((.60*c,.60*s_,-.22),(c*.42,s_*.42,1),.95,.095,ice,6); horn([(.62*c,.62*s_,-.22),(.70*c,.70*s_,-.02),(.74*c,.74*s_,.20)],.075,second,6,.8)
    turned([(.10,.88),(.17,.94),(.12,1.04),(.06,1.08)],trim2,R,24,'cap',bevel=.005); growth((0,0,1.04),(0,-.05,1),.95,.13,ice,6,4,.45); studio(R,'60a0ff',turn=(6,20,-10),wide=4.9,aim=(.20,0,.38))
def breastplate_of_the_frozen_court():
    def f(S,K): [growth(S(s*.95,.95)[0]+V((s*.35,0,.35)),(s*.45,-.2,1),.62,.12,ice,6,s+3) for s in(1,-1)]; drips(S,-.9,.9,-.50,10,.40,4,.14)
    plate('crown','60a0ff','round','straps','fan','fur','plates',extra=f)
def coat_of_the_king_s_hunter():
    jerkin('flake','60a0ff','fur','fur','fur',-2.45,.0,1,quilt=False,pouches=1)
def robes_of_first_snow():
    robe('flake','60a0ff','fur','high','bell','panel','trim',amp=.05)
def glacier_greaves():
    def f(S,s): [growth(S(.0+x,-.95)[0]+S(x,-.95)[1]*.12,(x*1.2,-.8,.8),.34,.085,ice,5,int(9+x*10+s)) for x in(-.45,.45)]; drips(S,-1.2,1.2,-.30,6,.34,3+s,.14)
    greaves('flake','60a0ff','slabs','spike','plate',extra=f)
def leathers_of_the_silent_hunt():
    trousers('flake','60a0ff','patch',True,3,'lace',fur=True)
def leggings_of_black_ice():
    leggings('crown','60a0ff','long',True,1.2,'cuff')
def ring_with_your_name_on_it():
    B=hoop((.18,.30),(.09,.15),second); edges(B,.80,.020); [plated([(a,-.32,X),(a+.05,-.32,X),(a+.05+q*.05,.32,X),(a+q*.05,.32,X)],black,R,B,.0,.02,trim2,.010,groove=False,puff=0,sharp=1) for a,q in((.75,1),(.90,-1),(1.02,0),(2.0,1),(2.14,0),(2.30,-1))]
    turned([(.22,1.22),(.38,1.32),(.44,1.44),(.38,1.50)],trim2,R,8,'seat',bevel=.01); growth((0,0,1.40),(0,-.05,1),1.15,.21,ice,9,6,.65); [horn([(.38*cos(a),.38*sin(a),1.40),(.50*cos(a),.50*sin(a),1.56),(.40*cos(a),.40*sin(a),1.80)],.060,trim,8,.55) for a in [2*pi*k/6+.3 for k in range(6)]]; lamp_(0,-.2,1.7,3,'90b8ff'); ringshot('60a0ff',(28,-10,24),5.0,(.05,0,.52))
def signet_of_the_last_guest():
    B=hoop((.24,.44),(.10,.18),main); edges(B,.80,.026); [scroll(pi/2+s*.70,0,.55,0 if s<0 else pi,1,B,.012,trim,R,.018,3) for s in(1,-1)]; O=[(.74*cos(a),.60*sin(a)) for a in [2*pi*i/36 for i in range(36)]]
    T=up_(1.42); plated(O,second,R,T,-.06,.16,trim,.032,groove=False,puff=.01,sharp=3); plated([(x*.76,z*.76) for x,z in O],blk,R,T,.10,.05,trim2,.022,groove=False,puff=.03,sharp=3); mark('crown',T,0,-.02,.34,.16,trim,trim); [stud(T,.65*cos(a),.525*sin(a),.10,.036,trim) for a in [2*pi*k/18 for k in range(18)]]; drips(lambda x,z:(V((x,-.58*math.sqrt(max(.05,1-(x/.74)**2)),1.42)),V((0,-1,0))),-.6,.6,0,6,.30,3); ringshot('60a0ff',(50,-8,26),4.1,(.06,0,.24))
def the_fifth_bullet():
    # one round of silver he never fired, frozen in the block it was found in
    def b(): turned([(.002,-1.25),(.40,-1.25),(.43,-1.21),(.43,-1.12),(.36,-1.07),(.36,-1.01),(.43,-.96),(.43,.30),(.40,.36),(.37,.40)],trim2,R,48,'case',bevel=.006); turned(smooth_([(.37,.38),(.37,.55),(.30,.95),(.14,1.28),(.004,1.38)]),second,R,48,'tip',bevel=0,angle=70); CY=lambda x,z:(V((.43*sin(x),-.43*cos(x),z)),V((sin(x),-cos(x),0))); [scroll(s*.18/.43,-.35,.42,pi/2,-s,CY,.0,trim,R,.014,2) for s in(1,-1)]; mark('crown',CY,0,.02,.18,.0,trim,trim); [ringat(z,.435,.018,trim) for z in(-.90,.26)]; ringat(.62,.355,.016,trim); disc(front(0),0,0,-9,.01,black)
    grp(b,at(0,0,.18)); q=random.Random(2)
    for k in range(11): a=2*pi*k/11+q.uniform(-.2,.2); shard((.46*cos(a),.46*sin(a),-1.08),(cos(a)*q.uniform(.2,.75),sin(a)*q.uniform(.2,.75),1),q.uniform(.55,1.25)*(1 if sin(a)>-.3 else .62),q.uniform(.15,.22),ice,q.choice((5,6)),turn=q.uniform(0,60))
    turned([(.70,-1.32),(.90,-1.28),(.92,-1.16),(.80,-1.06)],main,R,8,'foot',bevel=.012); ringat(-1.20,.92,.024,trim); studio(R,'60a0ff',turn=(10,10,-10),wide=4.2,aim=(.02,0,.05))
def frozen_heartbeat():
    # a heart of dark ice in a silver cage; the line of its last beat runs round it
    bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=5,radius=1)
    for v in bm.verts: x,y,z=v.co; v.co=V((x*(1.0-.10*max(0,-z)),y*.66,z*.92+.34*math.sqrt(abs(x)+.02)-.22+(.05*NO.noise(v.co*3))))
    put('heart',bm,blk,R,bevel=0,angle=80); o=D.objects[-1]; H=lambda x,z:(lambda y:(V((x,-y,z)),V((x*.6,-1,z*.4)).normalized()))(.68*math.sqrt(max(.02,1-x*x*.9-(z-.1)**2*.75)))
    for p,d,l,w in(((-.30,0,1.0),(-.3,0,1),.62,.17),((.10,.1,.98),(.15,.1,1),.80,.19),((.42,0,.95),(.6,-.1,1),.5,.14)): turned([(w,-.2),(w*.9,l*.6),(w*1.15,l*.9),(w*1.1,l),(w*.75,l),(w*.7,l*.7)],second,R,24,'vessel',mw=onto(p,d),bevel=.006)
    L=[(-.95,.05),(-.55,.05),(-.42,.18),(-.30,-.05),(-.16,.55),(.02,-.55),(.18,.28),(.28,.05),(.95,.05)]; P=[]; [P.extend([(a[0]+(b[0]-a[0])*i/8,a[1]+(b[1]-a[1])*i/8) for i in range(8)]) for a,b in zip(L,L[1:])]; roll(P,H,.04,.040,lit,R,close=False)
    for s in(1,-1): [sweep(curve([(s*.12,-.05,-1.12),(s*(.70+.18*k),-.52+.42*k,-.45),(s*(.84+.24*k),-.46+.46*k,.25),(s*(.55+.12*k),-.30+.25*k,.98)],8),cutbox(1,1,.25),trim,R,'rib',scale=lambda t:(.085,.060),bevel=.003) for k in(0,1)]
    turned([(.10,-1.42),(.24,-1.32),(.26,-1.12),(.16,-1.02)],trim2,R,24,'foot',bevel=.008); horn([(0,0,-1.36),(0,-.02,-1.6),(0,0,-1.85)],.09,trim2,8,.9); q=random.Random(3); [growth(H(x,z)[0],(H(x,z)[1]*.8+V((x*.6,0,z*.4))),l,.10,ice,5,k) for k,(x,z,l) in enumerate(((.62,.55,.42),(-.70,-.10,.36),(.35,-.62,.34)))]
    studio(R,'60a0ff',turn=(6,6,-18),wide=4.7,aim=(.02,0,.02))
