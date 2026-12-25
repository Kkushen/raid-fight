# Hedda's frozen castle: pale steel, bronze leafwork, white fur, blue wool, clear ice. Follows the shield and the cuirass.
theme(('66788c','d2e2f0','34404e'),('2a3038','94a2ae','3a4654'),('a8793e','ecc68c','5a4426'),('b8b0a0','f8f2e4','5e5a50'),'40342c','2c4668','a2a8ac','4c4644',('58b4ff','e4f6ff',1.1),bone='b8b4a8',fur='bcc0c2')
exec((HERE/'frost.py').read_text(encoding='utf8'),globals())
def shatterline():
    def one():
        # a mace of ice held by six flanges of steel, cracked by its last blow and held together by its ribs
        shard((0,0,.05),(0,0,1),1.62,.52,ice,8,.62); globe((0,0,.55),.20,lit); lamp_(0,0,.55,4,'90d0ff')
        for k in range(6):
            a=360*k/6+12; plated([(.42,-.10,X),(.62,-.16),(1.00,.34,X),(.86,.62),(1.06,1.00,X),(.58,1.36),(.40,1.48,X),(.50,.95),(.50,.40)],main,R,front(-.035),.0,.035,trim,.018,mw=M.Rotation(rad(a),4,'Z'),groove=False,puff=.012); plated([(.42,-.10,X),(.50,.40),(.50,.95),(.40,1.48,X),(.58,1.36),(1.06,1.00,X),(.86,.62),(1.00,.34,X),(.62,-.16)],main,R,lambda x,z:(V((x,.035,z)),V((0,1,0))),.0,.035,trim,.018,mw=M.Rotation(rad(a),4,'Z'),groove=False,puff=.012)
        turned([(.16,-.62),(.28,-.52),(.24,-.34),(.42,-.16),(.60,-.10),(.58,.02),(.44,.08)],second,R,36,'neck',bevel=.010); ringat(-.05,.60,.030,trim); turned([(.46,1.42),(.50,1.48),(.44,1.58),(.20,1.66)],second,R,36,'cap',bevel=.010); ringat(1.50,.49,.026,trim); q=random.Random(4)
        for k in range(12): a=q.uniform(3.2,6.2); shard((.42*cos(a),.42*sin(a),q.uniform(.1,1.2)),(cos(a),sin(a),q.uniform(-.2,.7)),q.uniform(.25,.5),q.uniform(.06,.11),ice,5,turn=k*9)
        growth((0,0,1.58),(0,-.05,1),.55,.13,ice,5,3); haft(-4.4,-.5,.13,oak,(-.80,-1.02),((-3.8,-1.2),))
    grp(one,at(-.22,0,-.05)); studio(R,'60b0ff',turn=(-4,30,-16),wide=5.0,aim=(.14,0,.24))
def icicles_of_the_queen():
    def one():
        # two long icicles, each grown out of a bronze lily
        C=curve([(0,0,-.4),(.05,0,.5),(.02,0,1.4),(-.16,0,2.3)],14); sweep(C,ring2(1,7),ice,R,'icicle',scale=lambda t:.20*(1-t)**.75+.012*sin(t*26)*(1-t)+.004,bevel=0,angle=25); sweep([p for p in C[:-14]],ring2(1,8),lit,R,'vein',scale=lambda t:.022*(1-t)+.004,bevel=0)
        for k in range(6): a=2*pi*k/6; c,s_=cos(a),sin(a); sweep(curve([(.10*c,.10*s_,-.62),(.30*c,.30*s_,-.40),(.30*c,.30*s_,-.05),(.46*c,.46*s_,.22)],10),[(.5*cos(t),.12*sin(t)) for t in [2*pi*i/14 for i in range(14)]],trim if k%2 else main,R,'petal',up=V((c,s_,0)),scale=lambda t:.34*sin(pi*min(1,t*.86+.12))**.8+.004,bevel=0,angle=80)
        hilt(-.62,1.0,.105,cloth,tr=trim); turned([(.10,-1.66),(.20,-1.74),(.17,-1.88),(.05,-1.95)],trim,R,24,'pommel',bevel=.008); shard((0,0,-1.86),(0,0,-1),.42,.09,ice,6)
    two(one,34,.12,.28,-.02); studio(R,'60b0ff',turn=(6,0,-10),wide=4.9,aim=(0,0,.10))
def winter_s_reach():
    F=front(0)
    for s in(1,-1):
        C=limb([(.10,.20),(-.26,.62),(-.40,1.24),(-.06,1.90),(.54,2.18),(.82,2.58)],s,main,(.34,.08),(.28,.08)); n=len(C)
        sweep([p+V((-.02,-.115+.07*i/n,0)) for i,p in enumerate(C)][4:-8],ring2(1,8),lit,R,'vein',scale=lambda t:.020,bevel=0)
        # feathers of ice along the back
        for k in range(8): i=int((.14+.095*k)*n); d=(C[i+1]-C[i-1]).normalized(); o=V((-d.z*s,0,d.x*s)); o=o if o.x<.0 else -o; shard(C[i],(o*1.0+V((0,-.1,s*.75))),.74-.055*k,.105-.008*k,ice,6,.55,k*13)
        for t in(.11,.46,.76): bound(C,t,.40-.22*t,.36-.2*t,trim,.045)
        plated([(-.24,s*.20,X),(.24,s*.20,X),(.24,s*.56),(.0,s*1.02,X),(-.26,s*.60)][::s],second,R,F,.16,.05,trim,.020,puff=.03); mark('flake',F,.0,s*.50,.17,.23,trim2,trim); growth(C[-1],(.4,-.1,s*.8),.44,.08,ice,4,s+3)
    grip_(.24,.15,hide); string_(.76,2.36,lit,.012); bowshot('60b0ff',5.9,aim=(-.06,0,0))
def staff_of_the_frozen_hymn():
    # organ pipes of ice in a bronze crown; the note is still in them
    haft(-5,-.60,.115,main,(-.92,-1.12,-2.7),((-2.5,-1.35),),wm=cloth); turned([(.11,-.78),(.24,-.68),(.22,-.56),(.44,-.40),(.62,-.30),(.60,-.18)],second,R,40,'cup',bevel=.008); ringat(-.27,.62,.034,trim)
    L=[(0,0,1.55,.15)]+[(.30*cos(a),.30*sin(a),(1.30,1.05,1.22,.98,1.16,1.08)[k],.125) for k,a in enumerate([2*pi*k/6+.3 for k in range(6)])]
    for x,y,h,w in L: turned([(w*.55,-.38),(w,-.22),(w,h),(w*.72,h),(w*.66,h-.12),(.002,h-.14)],ice,R,20,'pipe',mw=at(x,y,0),bevel=.006); ringat(h-.02,w*1.05,.020,trim2,x,y); ringat(.10,w*1.08,.018,trim2,x,y); globe((x,y,h*.45),w*.30,lit,(1,1,h*1.4))
    for k in range(6):
        a=2*pi*(k+.5)/6+.3; c,s_=cos(a),sin(a); sweep(curve([(.58*c,.58*s_,-.24),(.76*c,.76*s_,.10),(.60*c,.60*s_,.55),(.72*c,.72*s_,.95),(.98*c,.98*s_,1.10)],10),[(.5*cos(t),.22*sin(t)) for t in [2*pi*i/14 for i in range(14)]],trim,R,'leaf',up=V((c,s_,0)),scale=lambda t:.17*(1-t)**.6+.01,bevel=0,angle=80); shard((.60*c,.60*s_,-.24),(c*.6,s_*.6,-.7),.46,.075,ice,6)
    lamp_(0,-.7,.6,8,'90d0ff'); studio(R,'60b0ff',turn=(6,20,-10),wide=4.7,aim=(.20,0,.36))
def snowfox_jerkin():
    jerkin('flake','60b0ff','fur','fur','fur',-2.35,.05,1,quilt=True,pouches=1)
def robes_of_shared_winter():
    def f(S,M_): [growth(M_(x,.45)[0],(x*.7,-.6,.7),.36,.085,ice,5,int(20+x*9)) for x in(-1.25,1.25)]
    robe('flake','60b0ff','layers','fur','bell','panel','trim',amp=.06,extra=f)
def rimeforged_greaves():
    def f(S,s): drips(S,-1.2,1.2,-.30,7,.34,3+s,.14); rime(S,.2*s,-1.7,.3,.1,12,.075,5+s,.12)
    greaves('flake','60b0ff','swept','wings','lames',extra=f)
def thin_ice_leathers():
    trousers('flake','60b0ff','metal',True,2,'lace',fur=True)
def snowdrift_leggings():
    leggings('flake','60b0ff','double',True,1.35,'wraps',amp=.09)
def hoarfrost_band():
    B=hoop((.30,.40),(.10,.14),main); edges(B,.84,.026); 
    for k in range(9): a=.35+k*.305; mark('flake',B,a,0,.20,.02,trim2 if k%2 else trim,trim)
    q=random.Random(6)
    for k in range(34): a=q.uniform(.4,2.7); y=q.choice((1,-1))*q.uniform(.30,.42); p,nn=B(a,y); shard(p,nn+V((0,y*1.5,0))+V((q.gauss(0,.3),0,q.gauss(0,.3))),q.uniform(.14,.40),q.uniform(.035,.07),ice,5,turn=k*11)
    ringshot('60b0ff',(38,-8,28),4.1,(.02,0,.08))
def ring_of_the_long_night():
    B=hoop((.18,.28),(.09,.15),second); edges(B,.80,.022); ngt=crystal('ngt','142a52',.03,.05,1.45); globe((0,0,1.78),.46,ngt); q=random.Random(3); [ball_(V((0,0,1.78))+d*.455,.012+.012*q.random(),d,lit,R) for d in [V((q.gauss(0,1),q.gauss(-.6,1),q.gauss(0,1))).normalized() for _ in range(70)]]
    # a thin moon of ice lies round the night
    sweep([V((.60*cos(a),.60*sin(a)*.55-.30,1.78+.60*sin(a)*.95)) for a in [rad(120+i*4) for i in range(60)]],[(.5*cos(t),.35*sin(t)) for t in [2*pi*i/12 for i in range(12)]],ice,R,'moon',scale=lambda t:.20*sin(pi*t)**.8+.004,bevel=0,angle=80); turned([(.18,1.22),(.36,1.32),(.44,1.46),(.42,1.52)],trim,R,36,'cup',bevel=.008); claws(1.44,2.06,.40,.40,5,trim,.055,ph=.3); [scroll(pi/2+s*.50,0,.46,0 if s<0 else pi,1,B,.01,trim,R,.015,3) for s in(1,-1)]; ringshot('60b0ff',(30,-10,24),4.9,(.05,0,.46))
def tear_that_never_thawed():
    P=smooth_([(.004,1.62),(.10,1.22),(.30,.72),(.60,.10),(.74,-.42),(.62,-.92),(.32,-1.20),(.004,-1.28)],6)[::-1]; turned(P,ice,R,64,'tear',bevel=0,angle=80); turned([(max(.002,a*.42),z*.42-.35) for a,z in P],lit,R,32,'light',bevel=0,angle=80); lamp_(0,-.9,-.3,8,'90d0ff')
    for k in range(5):
        a=2*pi*k/5+.35; c,s_=cos(a),sin(a); sweep(curve([(.16*c,.16*s_,-1.50),(.58*c,.58*s_,-1.12),(.80*c,.80*s_,-.50),(.68*c,.68*s_,.08),(.42*c,.42*s_,.62)],10),[(.5*cos(t),.2*sin(t)) for t in [2*pi*i/14 for i in range(14)]],trim if k%2 else main,R,'leaf',up=V((c,s_,0)),scale=lambda t:.30*sin(pi*min(1,t*.92+.07))**.8+.005,bevel=0,angle=80)
    turned([(.10,-1.72),(.24,-1.62),(.26,-1.48),(.16,-1.38)],trim2,R,28,'foot',bevel=.008); shard((0,0,-1.62),(0,0,-1),.5,.10,ice,6); eyelet(0,1.72,.13,.036,trim); chain([(0,0,1.86),(.25,0,2.2),(.8,0,2.35),(1.4,0,2.8)],.060,trim2); studio(R,'60b0ff',turn=(6,8,-12),wide=4.8,aim=(.04,0,.04))
def whisper_of_the_hymn():
    # a small bell of ice, the word frozen as it left it
    bell_(.78,1.35,ice,trim,at(0,0,-.55),True); q=random.Random(3); globe((0,0,.0),.16,lit,(1,1,1.3)); lamp_(0,0,.2,4,'90d0ff')
    turned([(.10,.76),(.26,.72),(.34,.80),(.20,.92),(.10,.98)],main,R,28,'crown',bevel=.008); sweep(curve([(-.24,0,.86),(-.40,0,1.16),(0,0,1.52),(.40,0,1.16),(.24,0,.86)],10),ring2(1,12),main,R,'bail',scale=lambda t:.060+.02*sin(pi*t),bevel=0,angle=80); eyelet(0,1.62,.13,.036,trim)
    for k in range(4): w=.95+.24*k; C=[(w*cos(a)*.98,-.15+.05*sin(6*a+k),-.78-.12*k+w*sin(a)*.62) for a in [rad(200+140*i/60) for i in range(61)]]; sweep(C,[(.5*cos(t),.35*sin(t)) for t in [2*pi*i/10 for i in range(10)]],ice if k%2 else trim2,R,'sound',scale=lambda t,k=k:(.13-.018*k)*sin(pi*t)**.6+.003,bevel=0,angle=80)
    for k in(): a=rad(205+130*k/8); shard((.95*cos(a),-.15,-.78+.62*sin(a)*.95),(cos(a),-.2,sin(a)),.30+.12*(k%2),.055,ice,5,turn=k*17)
    BF=lambda x,z:(lambda w:(V((w*sin(x/w),-w*cos(x/w),z)),V((sin(x/w),-cos(x/w),.2)).normalized()))(lerp((z+.55)/1.35,((0,.78),(.10,.67),(.36,.51),(.68,.44),(.90,.31)))); mark('flake',BF,0,.02,.22,.01,trim,trim); studio(R,'60b0ff',turn=(8,-10,-14),wide=4.9,aim=(.0,0,.0))
