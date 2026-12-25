# Edric and the four hundred who went through the ice: navy issue steel, white enamel star, wet wool, lake ice.
theme(('4a5c74','a8bed2','2c3440'),('23262c','8a949e','2a3440'),('a7a08e','ece6d4','5a5446'),('8c7c58','d0be92','4a4636'),'3c332c','2a3850','7a7a78','4a4038',('6fb8e8','e4f6ff',.9),bone='a8a698',fur='6a6c70')
exec((HERE/'frost.py').read_text(encoding='utf8'),globals())
def shield_of_the_four_hundred():
    B=dome_(.34,1.5); P=[(0,-1.95,X),(.60,-1.35),(1.08,-.45),(1.18,.70),(1.10,1.50,X),(.55,1.42),(0,1.55,X),(-.55,1.42),(-1.10,1.50,X),(-1.18,.70),(-1.08,-.45),(-.60,-1.35)]
    plated(P,main,R,B,-.02,.10,trim,.060,puff=.02)
    # four hundred short bars, one for each of them, in ranks beside the star
    bm_=0
    for i in range(17):
        z=1.18-.165*i
        for s in(1,-1):
            for k in range(6):
                x=s*(.36+.115*k)
                w=1.08 if z>.2 else 1.08-(.2-z)*.52
                if abs(x)<w-.12: plated([(x-.030,z-.055,X),(x+.030,z-.055,X),(x+.030,z+.055,X),(x-.030,z+.055,X)],trim2,R,B,.085,.022,None,groove=False,puff=0,sharp=1)
    plated([(-.27,-1.62,X),(0,-1.78,X),(.27,-1.62,X),(.27,1.36,X),(0,1.42,X),(-.27,1.36,X)],second,R,B,.08,.06,trim,.022,puff=.02); plaque(B,0,.25,.15,.52,main); roll(circ(0,.25,.52,60),B,.20,.040,trim,R); mark('star',B,0,.25,.40,.24,trim,trim)
    # the lake keeps one corner
    q=random.Random(4)
    for x,z,l,w in((.95,-.55,.75,.17),(.72,-.95,.62,.15),(1.10,-.10,.55,.13),(.45,-1.30,.5,.12),(.98,-.95,.5,.11),(.62,-.55,.42,.10),(-.98,1.38,.5,.12),(-.70,1.48,.36,.10)): p,nn=B(x,z); shard(p+nn*.02,(nn*.8+V((x*.55,0,z*.35))),l,w,ice,q.choice((5,6)),turn=q.uniform(0,60))
    rime(B,.75,-.75,.22,.25,22,.10,3,.08); drips(B,-1.0,.6,1.36,9,.42,5,.12); studio(R,'60b0ff',turn=(4,0,-24),wide=4.9,aim=(0,0,-.05))
def sword_they_let_him_keep():
    def one():
        blade([(-.26,-.5,X),(.26,-.5,X),(.25,.9),(.21,2.2),(0,2.95,X),(-.21,2.2),(-.25,.9)],.08,main,trim,.09,sharp=14); f=front(0); [roll([(x,-.35+2.3*i/40) for i in range(41)],f,.085,.018,trim2,R,close=False) for x in(-.05,.05)]; mark('star',f,0,2.02,.15,.088,trim,trim)
        # broken off his badge of rank: the guard is two folded eagles' wings
        for s in(1,-1):
            for k in range(4): plated([(s*.10,-.66-.02*k,X),(s*(.80-.15*k),-.30-.11*k),(s*(1.18-.17*k),-.02-.13*k,X),(s*(.96-.17*k),-.62-.08*k),(s*.12,-.92+.02*k,X)][::s],(main,second)[k%2],R,front(-.06),.02+.035*k,.05,trim,.016,groove=False,puff=.01)
        plaque(front(0),0,-.66,.15,.25,second); roll(circ(0,-.66,.25,40),front(0),.19,.026,trim,R); mark('star',front(0),0,-.66,.17,.20,trim2,trim); hilt(-.85,1.45,.115,hide,tr=trim2); turned([(.12,-.06),(.20,.02),(.20,.14),(.12,.22),(.002,.26)],trim2,R,8,'pommel',mw=at(0,0,-2.55),bevel=.012)
        rime(front(-.08),.02,.1,.14,.45,20,.085,3); drips(front(-.1),-.9,.9,lambda x:-.62+abs(x)*.25,8,.35,5)
    grp(one,at(.02,0,-.18)); studio(R,'60b0ff',turn=(-6,40,-16),wide=5.1,aim=(.02,0,.0))
def ice_chipped_blades():
    def one():
        P=[(-.18,-.50,X),(.18,-.50,X)]; z=-.2
        for k in range(6): P+=[(.20+.012*k,z,X),(.30-.01*k,z+.09,X)]; z+=.30
        P+=[(.18,1.72),(-.02,2.25,X),(-.16,1.65),(-.20,.6)]; blade(P,.07,main,trim,.055,sharp=5); f=front(0); [stud(f,-.02,-.1+.4*k,.075,.05,black) for k in range(4)]
        blocks([(-.40,.20,.16,.05),(-.32,.26,.20,.06),(.34,.26,.20,.06),(.44,.20,.16,.05)],second).matrix_local=at(0,0,-.60); mark('star',f,0,-.60,.09,.14,trim,trim); hilt(-.70,.95,.11,hide); eyelet(0,-1.80,.12,.030,trim); growth((.10,-.02,1.30),(.6,-.5,.4),.42,.10,ice,5,2); growth((-.10,-.05,.05),(-.7,-.5,.2),.34,.08,ice,5,4)
    two(one,34,.12,.22,-.0); studio(R,'60b0ff',turn=(6,0,-10),wide=4.9,aim=(0,0,.12))
def bow_of_the_far_shore():
    F=front(0)
    for s in(1,-1):
        C=limb([(.10,.20),(-.12,.80),(-.10,1.55),(.24,2.25),(.44,2.68)],s,second,(.32,.10),(.28,.09))
        for a,b in((.16,.40),(.46,.70),(.76,.94)): n=len(C); L_=C[int(a*n):int(b*n)]; sweep(L_,cutbox(1,1,.25),main,R,'plate',scale=lambda t,a=a:((.36-.18*a)*(.8+.2*sin(pi*t)),(.33-.18*a)*(.8+.2*sin(pi*t))),bevel=.006)
        for t in(.14,.43,.73,.95): bound(C,t,.40-.22*t,.36-.20*t,trim,.035)
        plated([(-.22,s*.20,X),(.24,s*.20,X),(.24,s*.56),(.0,s*.92,X),(-.24,s*.56)][::s],second,R,F,.16,.05,trim,.018,puff=.03); mark('star',F,.0,s*.48,.16,.23,trim2,trim); e=C[-1]; growth(e,(.2,-.1,s),.55,.09,ice,5,s+3); drips(lambda x,z:(C[int(max(0,min(1,x))*(len(C)-1))]+V((-.05,-.10,0)),V((0,-1,0))),.12,.9,0,8,.36,s+7)
    grip_(.24,.15,hide); string_(.40,2.50,bone); rime(front(-.12),-.05,1.2,.05,.3,9,.07,2); bowshot('60b0ff',5.9,aim=(-.0,0,.02))
def standard_of_the_drowned():
    # the colours still stiff from the lake, an eagle's star on top
    haft(-5,1.55,.10,oak,(-1.6,-1.8,1.42),((-3.4,-2.0),)); sweep([(-.30,0,1.10),(1.62,0,1.10)],ring2(.060,12),main,R,'yard',up=V((0,0,1)),bevel=0); [turned([(.06,-.02),(.10,.02),(.08,.10),(.002,.16)],trim,R,16,'end',mw=at(x,0,1.10,ry=90*s)) for x,s in((1.62,1),(-.30,-1))]
    S=lambda x,z:(V((.80+x,-.12-.10*sin(x*4.2+z*.8)-.05*sin(z*5+x*2)-.10*(1-z)*.5,z)),V((.35*cos(x*4.2),-1,0)).normalized()); q=random.Random(5)
    L=[(-.70,1.04,X)]+[(-.70+.02*sin(i),1.04-.26*i,X if i==9 else 0) for i in range(1,10)][:9]; bot=[(-.70+1.40*i/12,-1.30+(.22 if i%2 else 0)+.35*abs(i/12-.45)*q.uniform(.4,1.2),X) for i in range(1,12)]; plated([(-.70,1.04,X),(-.72,-.1),(-.70,-1.25,X)]+bot+[(.70,-1.05,X),(.71,.0),(.70,1.04,X)],cloth,R,S,0,.03,trim2,.016,groove=False,puff=0,sharp=3,step=.06)
    plated([(-.70,.78,X),(.70,.78,X),(.70,.92,X),(-.70,.92,X)],cloth2,R,S,.03,.012,None,groove=False,puff=0); plaque(S,0,.08,.015,.44,cloth2); roll(circ(0,.08,.45,50),S,.06,.024,trim,R); mark('star',S,0,.08,.36,.07,trim,trim)
    [ringat(1.10,.0001,.0001,trim) if False else sweep([V((.80+x,.085*cos(a),1.10+.085*sin(a))) for a in [2*pi*i/20 for i in range(20)]],ring2(.022,8),trim2,R,'ring',close=True,up=V((1,0,0)),bevel=0) for x in(-.60,-.30,0,.30,.60)]
    turned([(.10,1.50),(.18,1.56),(.18,1.66),(.10,1.74)],trim2,R,24,'cap',bevel=.006); mark('star',front(-.03),0,2.02,.34,.0,trim,trim); drips(lambda x,z:(V((x,-.04,1.06)),V((0,-1,0))),-.25,1.6,0,10,.40,3,.0); rime(S,.45,-.85,.16,.2,16,.085,6,.02); growth((0,-.08,.35),(-.6,-.5,.3),.45,.10,ice,6,3)
    studio(R,'60b0ff',turn=(4,12,-14),wide=5.2,aim=(.62,0,.36))
def cuirass_full_of_lake():
    def f(S,K): rime(S,-.55,-.15,.22,.18,16,.09,3,.10); rime(S,.75,.80,.14,.12,10,.08,5,.12); drips(S,-.95,.95,-.52,11,.42,4,.14)
    plate('star','60b0ff','planks','chevron','dome','gorget','tassets',extra=f)
def scout_s_frozen_coat():
    def f(S,K): drips(K,-1.5,1.5,-2.15,14,.32,4,.03); rime(S,-.9,.7,.18,.12,9,.06,2,.05)
    jerkin('star','60b0ff','flap','fur','fur',-2.35,.05,1,quilt=True,pouches=2,extra=f)
def robes_of_the_field_chaplain():
    robe('star','60b0ff','cape','cloth','bell','buttons','trim',amp=.06)
def marching_greaves():
    def f(S,s): rime(S,.3*s,-1.6,.25,.12,12,.075,3+s,.12)
    greaves('star','60b0ff','planks','layers','plate',extra=f)
def leathers_of_the_rear_guard():
    trousers('star','60b0ff','layers',True,3,'studs',fur=True)
def leggings_of_thin_ice():
    def f(S,s): drips(S,-1.4,1.4,-.75,7,.4,3+s,.03) if s else None
    leggings('star','60b0ff','double',True,1.2,'cuff',extra=None)
def ring_of_the_lost_regiment():
    B=hoop((.22,.42),(.10,.17),main); edges(B,.80,.024); [scroll(pi/2+s*.70,0,.5,0 if s<0 else pi,1,B,.012,trim,R,.018,3) for s in(1,-1)]
    turned([(.42,1.20),(.60,1.30),(.66,1.40),(.66,1.52),(.58,1.56)],second,R,8,'seat',bevel=.014); turned([(.56,1.50),(.56,1.58),(.002,1.60)],main,R,8,'face',bevel=.008); mark('star',up_(1.58),0,0,.44,.03,trim,trim); [ball_(V((.63*cos(a),.63*sin(a),1.46)),.05,V((cos(a),sin(a),.2)),trim2,R) for a in [2*pi*k/16 for k in range(16)]]; growth((.55,-.25,1.35),(.8,-.5,.4),.40,.09,ice,6,3); growth((1.28,-.2,-.35),(.9,-.5,-.1),.26,.06,ice,5,5); ringshot('60b0ff',(48,-8,26),4.2,(.06,0,.24))
def band_of_the_last_order():
    # a strip of field message tape in steel: dots and dashes all the way round
    B=hoop((.40,.42),(.10,.13),main,p=1.,sq=.7); [roll([(2*pi*i/170,q) for i in range(170)],B,.0,.060,trim,R) for q in(.88,-.88)]; q=random.Random(4); a=0
    while a<2*pi-.12:
        l=q.choice((.05,.05,.16)); plated([(a,-.18,X),(a+l,-.18,X),(a+l,.18,X),(a,.18,X)],lit if l>.1 else trim2,R,B,.02,.035,None,groove=False,puff=0,sharp=1); a+=l+.075
    [roll([(2*pi*i/170,q) for i in range(170)],B,.01,.022,trim2,R) for q in(.42,-.42)]; growth((-.70,-.35,.98),(-.4,-.7,.6),.30,.07,ice,6,3); ringshot('60b0ff',(38,-6,28),3.75,(.02,0,.05))
def four_hundredth_coin():
    F=front(0); plated(circ(0,0,1.25,64),trim2,R,F,-.02,.12,trim,.075,groove=False,puff=.01,sharp=3); roll(circ(0,0,.98,80),F,.11,.026,trim,R)
    for k in range(60): a=2*pi*k/60; stud(F,1.10*cos(a),1.10*sin(a),.11,.028,trim)
    # one star, and the number filed off by hand
    mark('star',F,0,.18,.58,.13,main,trim); plated([(-.52,-.66,X),(.52,-.66,X),(.46,-.44,X),(-.46,-.44,X)],second,R,F,.10,.03,trim,.014,groove=False,puff=0); [line(F,[(-.42+.085*k,-.62),(-.38+.085*k,-.55),(-.36+.085*k,-.47)],.14,.013,trim) for k in range(10)]
    # frozen into a corner of the lake
    q=random.Random(7)
    for a,l,w in((3.9,.85,.24),(4.25,1.0,.26),(4.6,.80,.22),(3.6,.62,.18),(4.95,.66,.18),(3.3,.42,.13),(5.25,.45,.13),(4.4,.6,.2)): shard((.88*cos(a),-.05+q.uniform(-.22,.15),.88*sin(a)),(cos(a),q.uniform(-.6,.1),sin(a)),l,w,ice,q.choice((5,6)),turn=q.uniform(0,60))
    rime(F,-.35,-.75,.25,.12,16,.10,3,.10); studio(R,'60b0ff',turn=(8,8,-26),wide=4.2,aim=(-.04,0,-.10))
def whistle_for_drowned_men():
    # an officer's whistle, its throat iced shut
    W=[(.62*cos(a),.62*sin(a)) for a in [rad(t) for t in range(92,361,12)]]+[(.62,.0,X),(.62,.18),(1.65,.30,X),(1.65,.62,X),(.05,.62,X)]
    for s,y in((1,-.36),(-1,.36)): plated(W,main,R,front(0),.36,.05,trim,.030,mw=M.Scale(s,4,(0,1,0)),groove=False,puff=.02) if s>0 else None
    bm=bmesh.new(); PW=swept(W); G=[[bm.verts.new((x,y,z)) for x,z in PW] for y in(-.37,.37)]; n=len(PW); [bm.faces.new((G[0][i],G[0][(i+1)%n],G[1][(i+1)%n],G[1][i])) for i in range(n)]; bm.faces.new(G[0]); bm.faces.new(G[1]); put('body',bm,main,R,bevel=.02,angle=30)
    blocks([(1.60,.80,.40,.06),(1.66,.86,.46,.08),(1.86,.86,.46,.08),(1.96,.72,.34,.06)],trim2).matrix_local=at(0,0,.46); blocks([(.40,.60,.10,.02),(.70,.60,.10,.02)],black).matrix_local=at(0,0,.61); plaque(front(-.36),0,0,.04,.34,second); roll(circ(0,0,.35,40),front(-.36),.08,.026,trim,R); mark('star',front(-.36),0,0,.24,.10,trim,trim); [line(front(-.36),[(.80+.16*k,.32),(.80+.16*k,.40),(.80+.16*k,.56)],.08,.018,trim) for k in range(4)]
    eyelet(-.62,.46,.20,.050,trim2); chain([(-.72,0,.62),(-1.05,-.05,1.0),(-.70,-.10,1.35),(-.1,-.05,1.45),(.7,0,1.95)],.075,second); growth((.55,-.2,.66),(.1,-.3,1),.55,.13,ice,8,3); growth((1.0,-.35,.62),(.2,-.5,.8),.34,.09,ice,6,5); drips(front(-.38),.70,1.6,.28,6,.42,3); drips(front(-.38),-.55,.4,lambda x:-.52,6,.36,6)
    studio(R,'60b0ff',turn=(12,-8,-28),wide=4.3,aim=(.30,0,.30))
