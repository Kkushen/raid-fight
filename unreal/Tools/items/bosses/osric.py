# Osric walks the bell road with everybody he met: black iron, tarnished silver, grave cloth, soul light in cages.
theme(('6d7672','c4d0ca','4c5450'),('2f3435','8a9692','2a3a34'),('9a9c8c','e4e6d4','5a6a5a'),('6f6a58','b8b498','3c4a40'),'34302e','2f3634','1f4a40','3c342e',('1fae78','c8ffe4',1.3),bone='a09a84',fur='3a3f3c')
soul=crystal('soul','2fae80',.55,.2,1.3)
def wisp(p,h,q=.10,seed=0): 
    z=random.Random(seed); C=curve([p,(p[0]+z.uniform(-.06,.06),p[1],p[2]+h*.35),(p[0]+z.uniform(-.12,.12),p[1],p[2]+h*.7),(p[0]+z.uniform(-.05,.05),p[1],p[2]+h)],8); sweep(C,ring2(1,14),lit,R,'wisp',scale=lambda t:q*(sin(pi*min(1,t*.86+.14))**.8*(1-t*.75)+.02),bevel=0,angle=80)
def lantern(q,h,mt=None,tr=None,n=6,seed=0,light=True):
    mt=mt or main; tr=tr or trim; turned([(q*.7,-h*.62),(q*1.12,-h*.58),(q*1.12,-h*.50),(q*.95,-h*.46)],mt,R,n,'foot',bevel=q*.03); turned([(q*.95,h*.40),(q*1.18,h*.44),(q*1.18,h*.50),(q*.72,h*.74),(q*.26,h*.86),(q*.20,h*1.0),(q*.08,h*1.04)],mt,R,n,'roof',bevel=q*.03); eyelet(0,h*1.04+q*.28,q*.26,q*.07,tr)
    for k in range(n): a=2*pi*(k+.5)/n; sweep([(q*1.0*cos(a),q*1.0*sin(a),-h*.48),(q*1.05*cos(a),q*1.05*sin(a),0),(q*1.0*cos(a),q*1.0*sin(a),h*.44)],ring2(q*.085,8),tr,R,'bar',bevel=0)
    ringat(0,q*1.03,q*.05,tr,n=n) if n>9 else None
    if light: wisp((0,0,-h*.44),h*.84,q*.46,seed); wisp((q*.3,-.1*q,-h*.44),h*.5,q*.2,seed+4)
def shield_of_the_last_guard():
    B=dome_(.34,1.5); P=[(0,-2.15,X),(.55,-1.35),(1.0,-.35),(1.14,.75),(.95,1.45,X),(.45,1.42),(0,1.85,X),(-.45,1.42),(-.95,1.45,X),(-1.14,.75),(-1.0,-.35),(-.55,-1.35)]
    plated(P,second,R,B,-.02,.10,trim,.055,puff=.02); plated([(x*.84,z*.84)+tuple(k) for x,z,*k in P],black,R,B,.05,.04,trim2,.020,puff=0,groove=False)
    # a cage in the middle, someone inside
    O=[(0,-.95,X),(.34,-.55),(.46,.05),(.36,.62),(0,.98,X),(-.36,.62),(-.46,.05),(-.34,-.55)]; bend(stack(swept(O),[(0,.10),(0,.17)],lit,R,bevel=0),B,.1)
    f2=lambda x,z:(lambda a:(a[0]+a[1]*(.06+.42*max(0,1-(x/.50)**2-(z/1.05)**2)**.5),a[1]))(B(x,z))
    for x in(-.32,-.16,0,.16,.32): h=.93*math.sqrt(max(.05,1-(x/.47)**2)); roll([(x,-h+2*h*i/24) for i in range(25)],f2,.0,.034,main,R,close=False)
    for z in(-.45,.05,.52): w=.45*math.sqrt(max(.05,1-(z/1.0)**2)); roll([(-w+2*w*i/16,z) for i in range(17)],f2,.02,.030,trim,R,close=False)
    roll(swept(O),B,.13,.075,main,R); roll([(x*1.16,z*1.10) for x,z in swept(O)],B,.12,.024,trim,R)
    # chains from the four corners hold it shut, a lock on each
    for s in(1,-1):
        for a_,b_ in(((.92,1.30),(.40,.62)),((.86,-.50),(.42,-.38))): P0,P1=B(s*a_[0],a_[1])[0]+V((0,-.16,0)),B(s*b_[0],b_[1])[0]+V((0,-.34,0)); chain([P0,(P0+P1)/2+V((0,-.02,-.06)),P1],.060,main); disc(B,s*a_[0],a_[1],.08,.10,trim)
        horn([B(s*.95,1.38)[0],B(s*1.18,1.70)[0]+V((0,-.05,0)),B(s*1.10,2.15)[0]+V((0,-.05,0))],.13,main,10,.55); horn([B(s*1.06,.35)[0],B(s*1.36,.50)[0],B(s*1.42,.82)[0]],.10,main,10,.55)
    skull3(B(0,1.40)[0]+V((0,-.20,.0)),(0,-.1,1),.30,trim2,lit); studio(R,'30f0b0',turn=(4,0,-24),wide=5.3,aim=(0,0,.0))
def bell_clapper():
    def one():
        # a cracked church bell on a pole, mouth up, swung like a mace
        bell_(.86,1.45,main,trim,at(0,0,.15,ry=0)); 
        BF=lambda x,z:(lambda q:(V((q*sin(x/q),-q*cos(x/q),z)),V((sin(x/q),-cos(x/q),.25)).normalized()))(lerp((z-.15)/1.45,((0,.86),(.10,.74),(.36,.57),(.68,.48),(.90,.34))))
        mark('skull',BF,0,.72,.20,.0,trim2,trim); line(BF,[(.42,.18),(.36,.40),(.46,.60),(.34,.86),(.40,1.05)],.0,.035,lit,k=.15); [scroll(s*.30,.42,.24,pi/2,-s,BF,.0,trim,R,.011,1) for s in(1,-1)]
        for k in range(12): a=2*pi*k/12; ball_(V((.84*cos(a),.84*sin(a),.24)),.05,V((cos(a),sin(a),0)),trim2,R)
        turned([(.12,1.55),(.34,1.62),(.38,1.74),(.20,1.84),(.10,2.0),(.002,2.16)],second,R,24,'crown',bevel=.008); haft(-4.4,1.5,.13,oak,(-.62,-.84),((-3.8,-1.0),)); turned([(.13,-.35),(.24,-.28),(.28,-.10),(.20,.10)],second,R,24,'socket',bevel=.008)
        [chain([(.70*cos(a),.70*sin(a),.10),(.45*cos(a),.45*sin(a),-.25),(.18*cos(a),.18*sin(a),-.55)],.045,second) for a in(3.6,4.7,5.8)]; wisp((.45,-.50,-.05),-.0+.01,.001) if False else None
    grp(one,at(-.1,0,.15)); studio(R,'30f0b0',turn=(-6,32,-14),wide=5.0,aim=(.10,0,.30))
def lantern_hooks():
    def one():
        C=curve([(0,0,-.4),(.04,0,.5),(-.02,0,1.25),(-.42,0,1.75),(-.92,0,1.60),(-1.02,0,1.12)],14); sweep(C,[(.5,0),(.12,.5),(-.5,.30),(-.5,-.30),(.12,-.5)],main,R,'hook',scale=lambda t:(.26*(1-t)**.55+.01,.17*(1-t)**.6+.01),bevel=0,angle=30); sweep([p+V((0,-.0,0)) for p in C[:-8]],ring2(1,8),trim,R,'spine',scale=lambda t:.030,bevel=0) if False else None
        turned([(.12,-.55),(.24,-.50),(.24,-.40),(.14,-.34)],second,R,8,'guard',bevel=.012); hilt(-.52,1.0,.105,hide); grp(lambda:lantern(.15,.40,second,trim,6,3),at(.30,-.05,.08)); chain([(.10,-.02,.62),(.24,-.04,.56),(.30,-.05,.50)],.030,second); horn([(.0,0,.55),(.22,0,.62),(.36,0,.80)],.07,second,8,.6)
        eyelet(0,-1.72,.13,.032,trim); wisp((0,0,-1.95),.0001,.0001) if False else None
    two(one,26,.42,.26,-.05); studio(R,'30f0b0',turn=(6,0,-10),wide=4.7,aim=(0,0,.10))
def bow_of_the_long_goodbye():
    F=front(0)
    for s in(1,-1):
        C=limb([(.10,.20),(-.24,.70),(-.34,1.30),(-.04,1.95),(.50,2.36),(.60,2.72)],s,second,(.32,.10),(.28,.09))
        for i in range(5): t=.12+.17*i; k=int(t*(len(C)-1)); d=(C[k+1]-C[k-1]).normalized(); o=V((-d.z*s,0,d.x*s)); o=o if o.x<0 else -o; w=.16*(1-t*.5); horn([C[k]+o*w*.6,C[k]+o*(w+.18-.02*i)+V((0,0,s*.04)),C[k]+o*(w+.26-.03*i)+V((0,0,s*.26))],.062-.006*i,main,8,.6)
        for t,w in((.30,.34),(.58,.27),(.84,.18)): bound(C,t,w,w*.95,trim,.04)
        plated([(-.20,s*.20,X),(.24,s*.20,X),(.18,s*.55),(.0,s*.96,X),(-.24,s*.58)][::s],main,R,F,.15,.05,trim,.018,puff=.03); p,nn=F(0,s*.46); cabochon(F,0,s*.46,.20,.12,soul,trim); e=C[-1]
        grp(lambda:lantern(.11,.30,second,trim,6,s+2),M.Translation(C[int(.90*len(C))]+V((-.32,0,-.05)))@M.Rotation(rad(-40),4,'Y')); chain([C[int(.90*len(C))],C[int(.90*len(C))]+V((-.18,0,.12)),C[int(.90*len(C))]+V((-.30+.24,0,.10))][:2],.025,second)
        horn([e-V((0,0,.05*s)),e+V((-.02,0,.12*s)),e+V((-.18,0,.24*s))],.055,trim,8,.6)
    grip_(.24,.145,hide); string_(.58,2.46,lit,.012); bowshot('30f0b0',5.8,aim=(-.08,0,0))
def staff_of_the_last_hour():
    # an hourglass whose sand is light, held by two thin hands of silver
    haft(-5,-.62,.115,second,(-.9,-1.1,-2.8),((-2.6,-1.3),)); gl=crystal('gl','c8dcd4',0,.03,1.42); gl.node_tree.nodes['Principled BSDF'].inputs['Transmission Weight'].default_value=1
    turned(smooth_([(.36,-.40),(.38,-.18),(.24,.12),(.075,.32),(.24,.52),(.38,.82),(.36,1.04)])+smooth_([(.33,1.04),(.345,.82),(.21,.54),(.045,.32),(.21,.10),(.345,-.18),(.33,-.40)]),gl,R,56,'glass',bevel=0,angle=80); turned([(.32,-.40),(.33,-.24),(.16,-.10),(.002,-.0)],lit,R,40,'sand',bevel=0,angle=70); turned([(.10,.42),(.20,.55),(.27,.64),(.18,.61),(.002,.55)],lit,R,40,'sand',bevel=0,angle=70); shaft(-.05,.45,.012,lit,8)
    for z,s in((-.46,-1),(1.10,1)): turned([(.30,-.08),(.46,-.06),(.52,0),(.46,.06),(.30,.08)],main,R,40,'plate',mw=at(0,0,z),bevel=.008); ringat(z,.525,.026,trim); [ball_(V((.52*cos(a),.52*sin(a),z)),.040,V((cos(a),sin(a),0)),trim2,R) for a in [2*pi*(k+.5)/8 for k in range(8)]]
    for k in range(4): a=2*pi*(k+.5)/4+.2; sweep(curve([(.46*cos(a),.46*sin(a),-.44),(.55*cos(a),.55*sin(a),-.1),(.40*cos(a),.40*sin(a),.32),(.55*cos(a),.55*sin(a),.74),(.46*cos(a),.46*sin(a),1.08)],8),ring2(.045,10),main,R,'post',bevel=0,angle=80); ball_(V((.42*cos(a),.42*sin(a),.32)),.06,V((cos(a),sin(a),0)),trim,R)
    skull3((0,0,1.42),(0,-.12,1),.32,trim2,lit); [horn([(.20*cos(a),.20*sin(a),1.18),(.50*cos(a),.50*sin(a),1.36),(.52*cos(a),.52*sin(a),1.74)],.06,second,8,.6) for a in [2*pi*k/6+.5 for k in range(6)]]; turned([(.115,-.75),(.24,-.68),(.30,-.54)],second,R,24,'neck',bevel=.008); lamp_(0,-.6,.3,8,'50ffc0')
    studio(R,'30f0b0',turn=(6,20,-10),wide=4.7,aim=(.18,0,.42))
def soulkeeper_s_plate():
    def f(S,K):
        p,nn=S(0,.40); grp(lambda:lantern(.17,.46,second,trim,6,2),M.Translation(p+nn*.36)); chain([S(-.7,.95)[0]+V((0,-.14,0)),S(-.35,.78)[0]+V((0,-.22,0)),p+nn*.34+V((0,0,.56))],.040,second); chain([S(.7,.95)[0]+V((0,-.14,0)),S(.35,.78)[0]+V((0,-.22,0)),p+nn*.34+V((0,0,.56))],.040,second)
    plate('bell','30f0b0','round','scales','teeth','high','tassets',extra=f)
def coat_with_someone_in_it():
    def f(S,K):
        for x,z,h,s in((-.05,-.3,.9,1),(.12,-.7,.7,2),(-.12,-1.0,.8,5),(.0,.35,.55,7)): p,nn=S(x,z); wisp(tuple(p+nn*.09),h,.055,s)
        [stud(S,s*.42,.45,.12,.05,lit) for s in(1,-1)] if False else None
    jerkin('bell','30f0b0','buckles','pads','cloth',-2.40,.14,2,pouches=0,extra=f,hood=True)
def robes_of_the_kindly_end():
    robe('bell','30f0b0','rags','high','bell','panel',None,amp=.07)
def pallbearer_s_greaves():
    greaves('bell','30f0b0','round','wings','chain')
def quiet_leathers():
    trousers('bell','30f0b0','patch',True,4,'panel')
def procession_leggings():
    leggings('bell','30f0b0','long',True,1.25,'wraps')
def ring_of_everyone_he_met():
    # small faces all the way round, the largest on top with light behind its eyes
    B=hoop((.20,.30),(.10,.14),second); edges(B,.84,.022)
    for k in range(-4,5):
        if k==0: continue
        a=pi/2+k*.335; p,nn=B(a,0); skull3(None,None,.25-.012*abs(k),trim2,lit if abs(k)<3 else black,mw=facing(p+nn*.10,nn+V((0,-.5,0)),(0,1,.2)))
    skull3((0,0,1.62),(0,-.15,1),.44,main,lit); [horn([(.26*cos(a),.26*sin(a),1.30),(.46*cos(a),.46*sin(a),1.44),(.46*cos(a),.46*sin(a),1.72)],.055,trim,8,.55) for a in [2*pi*k/6 for k in range(6)]]
    ringshot('30f0b0',(24,-10,22),4.6,(.04,0,.34))
def band_of_borrowed_breath():
    # a hollow band of silver lattice, something moves inside
    q=lambda a,k,s:V(((1.22+.13*cos(k))*cos(a),.33*sin(k)*1.15,(1.22+.13*cos(k))*sin(a))); sweep([V((1.21*cos(a),.06*sin(5*a),1.21*sin(a))) for a in [2*pi*i/120 for i in range(120)]],ring2(1,12),soul,R,'breath',scale=lambda t:.11+.05*sin(t*2*pi*7),close=True,bevel=0,angle=80)
    for s in(1,-1):
        for j in range(5): sweep([q(2*pi*i/200,s*2*pi*3*i/200+2*pi*j/5,s) for i in range(200)],ring2(.030,8),main if s>0 else trim,R,'lattice',close=True,bevel=0,angle=80)
    for y in(.36,-.36): roll([(2*pi*i/160,0) for i in range(160)],lambda x,_:(V((1.23*cos(x),y,1.23*sin(x))),V((cos(x),0,sin(x)))),0,.060,second,R)
    ringshot('30f0b0',(38,-8,28),3.9,(.02,0,.03))
def lantern_still_occupied():
    lantern(.72,1.75,second,main,8,2); [wisp((x,y,-.72),h,w,s) for x,y,h,w,s in((-.25,-.2,.9,.14,9),(.28,.1,1.1,.16,12),(.05,-.3,.7,.10,15))]
    ringat(-.05,.76,.045,trim); ringat(.42,.76,.03,trim); [ball_(V((.80*cos(a),.80*sin(a),-.05)),.06,V((cos(a),sin(a),0)),trim2,R) for a in [2*pi*(k+.5)/8 for k in range(8)]]
    # a hand of light against the bars, two eyes above
    f=front(-.60); [stud(f,x,.30,.0,.060,lit) for x in(-.13,.13)]; [skull3((.80*cos(a),.80*sin(a),.90),(cos(a)*.2,sin(a)*.2,1),.16,trim2,lit) for a in(4.12,5.30)]
    [horn([(.80*cos(a),.80*sin(a),-.98),(.98*cos(a),.98*sin(a),-1.12),(.92*cos(a),.92*sin(a),-1.30)],.085,main,8,.5) for a in [2*pi*(k+.5)/4 for k in range(4)]]; sweep(curve([(-.62,0,1.62),(-.5,0,2.02),(0,0,2.26),(.5,0,2.02),(.62,0,1.62)],10),ring2(.05,10),main,R,'bail',bevel=0,angle=80) if False else chain([(.0,0,2.18),(.25,0,2.42),(.75,0,2.5),(1.4,0,2.9)],.085,second)
    lamp_(0,-.2,.0,20,'50ffc0'); studio(R,'30f0b0',turn=(10,6,14),wide=4.9,aim=(.02,0,.36))
def receipt_for_one_soul():
    # a strip of black-edged paper in a silver clip, stamped, signed, still faintly lit
    pp=metal('pp','a09c88',.85,'c4c0aa',grime='1c1f1a',metallic=0,scratch=0,wear=.3,dents=.7,tint='7c8470',scale=2,micro=.5); F=lambda x,z:(V((x+.05*sin(z*1.5),-.10*sin(z*1.9+.3)-.30*max(0,-1.0-z)**1.5,z)),V((0,-1,.12*cos(z*1.9))).normalized()); q=random.Random(3)
    E_=[(-.72,-1.62,X)]+[(-.72+1.44*i/12,-1.62+(.09 if i%2 else 0),X) for i in range(1,12)]+[(.72,-1.62,X),(.72,1.25,X),(-.72,1.25,X)]; plated(E_,pp,R,F,0,.03,None,groove=False,puff=0,sharp=4,step=.07); [roll([(s*.62,-1.45+2.5*i/40) for i in range(41)],F,.035,.016,black,R,close=False) for s in(1,-1)]
    for k in range(6): z=.62-.19*k; w=(.44,.40,.46,.30,.44,.36)[k]; roll([(-.46+(w+.02)*2*i/24*1.0,z+.012*sin(i*1.9+k)) for i in range(int(24*(.75 if k%2 else .95)))],F,.036,.014,black,R,close=False)
    bend(stack(swept(circ(.18,-.88,.34,40),1) if False else circ(.18,-.88,.34,40),[(0,.03),(0,.045)],soul,R,bevel=0),F,.1); roll(circ(.18,-.88,.36,50),F,.05,.028,lit,R); mark('bell',F,.18,-.90,.21,.045,trim2,trim)
    blocks([(-.88,.26,.34,.06),(-.80,.32,.40,.08),(.80,.32,.40,.08),(.88,.26,.34,.06)],main).matrix_local=at(.05,-.02,1.28); skull3((.05,-.26,1.30),(0,-.1,1),.21,trim2,lit); [scroll(.05+s*.30,1.28,.30,0 if s>0 else pi,s,front(-.19),.0,trim,R,.014,1) for s in(1,-1)]; eyelet(.05,1.66,.16,.045,trim); chain([(.05,0,1.80),(.3,0,2.05),(.9,0,2.1),(1.4,0,2.5)],.055,second); wisp((-.45,-.3,-1.3),.7,.05,2)
    studio(R,'30f0b0',turn=(6,14,18),wide=4.5,aim=(.02,0,.05))
