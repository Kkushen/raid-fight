# What everybody can buy: plain tavern things, made with the same care.
theme(('5a5c60','c0c4c8','3a3630'),('34363a','9a9ea2','38342e'),('a8743c','ecbc80','4a4a34'),('b09a5c','eeda9e','5a4a2c'),'5a3c26','3a3a34','6a4a34','6a4628',('ff9040','ffe0a0',1.0),bone='b4a88c',fur='6a5c4c')
def food(n,c,h,ro=.45,**k): return metal(n,c,ro,h,grime='1a0c04',metallic=0,scratch=0,**{**dict(wear=.4,dents=.9,micro=.2),**k})
def hearty_stew():
    s=food('st','5a2c10','8a5020',.22,dents=1.4,scale=5); meat=food('me','4a2414','7a4428',.5); car=food('ca','a84c14','d88040',.35); gr=food('gr','3e5a1c','7c9a44',.5); pot=food('po','a89054','d8c890',.5)
    turned(smooth_([(.40,-1.02),(.72,-.96),(1.10,-.62),(1.28,-.10),(1.22,.22)])+[(1.26,.28),(1.34,.32),(1.34,.40),(1.24,.42),(1.14,.34)]+smooth_([(1.12,.24),(1.14,-.1),(.96,-.5),(.002,-.8)]),second,R,72,'pot',bevel=.006,angle=50); turned([(1.11,.14),(1.0,.17),(.5,.18),(.002,.18)],s,R,60,'stew',bevel=0,angle=80)
    q=random.Random(5)
    for k in range(34):
        a=q.uniform(0,6.28); d=1.0*math.sqrt(q.random()); p=(d*cos(a),d*sin(a),.18+q.uniform(-.02,.05)); T=onto(p,(q.gauss(0,.5),q.gauss(0,.5),1),q.uniform(0,90)); m=(meat,car,pot,meat,gr)[k%5]
        if m is car: turned([(.10,-.04),(.125,-.02),(.125,.03),(.10,.05),(.002,.05)],car,R,16,'carrot',mw=T,bevel=.008)
        elif m is gr: leaf_(p,(q.gauss(0,1),q.gauss(0,1),.7),.26,gr,q.uniform(0,90))
        else: rock(p,q.uniform(.12,.19),m,k,(1.2,1,.8))
    [ball_(V((.95*math.sqrt(q.random())*cos(a),.95*math.sqrt(q.random())*sin(a),.185)),q.uniform(.02,.05),V((0,0,1)),food('oil','a8641c','e0a850',.1),R) for a in [q.uniform(0,6.28) for _ in range(14)]]
    for z in(-.52,.10): ringat(z,lerp(z,((-.62,1.12),(-.1,1.29),(.22,1.24))),.034,trim); 
    [stud(lambda x,z:(V((1.29*sin(x),-1.29*cos(x),z)),V((sin(x),-cos(x),0))),2*pi*k/20,-.18,.0,.05,trim) for k in range(20)]
    for s in(1,-1): disc(lambda x,z:(V((s*1.27,-.0+x,z)),V((s,0,0))),0,.08,.02,.14,main); 
    sweep(curve([(-1.34,0,.10),(-1.46,.25,.75),(-.9,.62,1.28),(0,.74,1.42),(.9,.62,1.28),(1.46,.25,.75),(1.34,0,.10)],12),ring2(.055,10),main,R,'handle',bevel=0,angle=80); [horn([(.72*cos(a),.72*sin(a),-.92),(.92*cos(a),.92*sin(a),-1.12),(.96*cos(a),.96*sin(a),-1.34)],.13,second,8,.5) for a in [2*pi*k/3+.5 for k in range(3)]]
    # a wooden spoon left standing in it
    sweep(curve([(.30,-.30,.05),(.70,-.42,.62),(1.12,-.50,1.42)],12),ring2(1,12),oakx,R,'spoon',scale=lambda t:.075+.025*t,bevel=0,angle=80); globe((.28,-.30,.12),.20,oakx,(1,1,.5)); lamp_(0,-.6,1.4,14,'ffb070'); studio(R,'ff9040',turn=(32,0,-14),wide=4.4,aim=(.0,0,.08))
def healing_potions():
    def flask(c,q,h,k,T,seal=trim):
        gl=crystal('gl'+str(k),'d8dcd8',0,.03,1.42); gl.node_tree.nodes['Principled BSDF'].inputs['Transmission Weight'].default_value=1; li=crystal('li'+str(k),c,.35,.05,1.33)
        def f():
            O=[(.004,-h),(q*.70,-h),(q*.96,-h*.78),(q,-h*.30),(q*.74,h*.18),(q*.34,h*.42),(q*.30,h*.78)]; turned(smooth_(O)+[(q*.44,h*.82),(q*.44,h*.92),(q*.24,h*.92),(q*.22,h*.78)]+smooth_([(q*.24,h*.42),(q*.66,h*.12),(q*.90,-h*.30),(q*.86,-h*.74),(q*.62,-h*.92),(.004,-h*.92)]),gl,R,56,'glass',bevel=0,angle=80)
            turned(smooth_([(.004,-h*.90),(q*.60,-h*.90),(q*.84,-h*.73),(q*.88,-h*.30),(q*.76,-h*.06)])+[(.004,-h*.05)],li,R,56,'drink',bevel=0,angle=70); turned([(q*.20,h*.70),(q*.24,h*.92),(q*.30,h*1.02),(q*.26,h*1.12),(.002,h*1.14)],hide3,R,20,'cork',bevel=.010)
            ringat(h*.46,q*.35,q*.055,seal); ringat(h*.60,q*.33,q*.040,seal); turned([(q*.74,-h*1.06),(q*.98,-h*1.04),(q*1.02,-h*.92),(q*.98,-h*.80)],seal,R,48,'foot',bevel=.008)
            for j in range(4): a=2*pi*j/4+.8; sweep(curve([(q*1.0*cos(a),q*1.0*sin(a),-h*.86),(q*1.05*cos(a),q*1.05*sin(a),-h*.35),(q*.80*cos(a),q*.80*sin(a),h*.17),(q*.36*cos(a),q*.36*sin(a),h*.46)],8),ring2(q*.040,8),seal,R,'rib',bevel=0,angle=80)
            z=random.Random(k); [globe((q*.6*z.uniform(-1,1),-q*.35*z.random(),-h*z.uniform(.15,.8)),q*z.uniform(.03,.07),gl,n=12) for _ in range(9)]
        grp(f,T)
    flask('d0182c',.62,1.12,1,at(.0,-.35,.0)); flask('c81a50',.44,.80,2,at(-.92,.20,-.30,rz=30)); flask('e05a20',.42,.92,3,at(.90,.25,-.18,rz=10),trim2)
    [leaf_((x,-.95,-1.18),(d,-.5,.35),.42,food('lf'+str(i),'3e5a1c','8aa84c',.5),20*i) for i,(x,d) in enumerate(((-.55,-.8),(-.35,-.2),(.62,.7)))]; lamp_(0,.6,-.2,16,'ff5060'); studio(R,'ff5060',turn=(12,0,-12),wide=4.2,aim=(0,0,-.02))
def smelling_salts():
    # a round travelling tin, open, crystals inside, and the smell itself
    sa=metal('sa','9ab0a8',.35,'dcece4',grime='3a4a44',metallic=0,scratch=0,dents=.6,micro=.1); q=random.Random(4)
    turned([(.70,-.55),(1.02,-.52),(1.08,-.42),(1.08,.02),(1.04,.06),(1.0,.02),(.98,-.30),(.002,-.32)],main,R,64,'tin',bevel=.010,angle=40); [ringat(z,1.085,.026,trim) for z in(-.40,-.02)]; [stud(lambda x,z:(V((1.08*sin(x),-1.08*cos(x),z)),V((sin(x),-cos(x),0))),2*pi*k/24,-.21,.0,.040,trim2) for k in range(24)]
    for k in range(70): a=q.uniform(0,6.28); d=.88*math.sqrt(q.random()); shard((d*cos(a),d*sin(a),-.18+.22*(1-d)),(q.gauss(0,.8),q.gauss(0,.8),1),q.uniform(.18,.40),q.uniform(.07,.14),sa,q.choice((4,5,6)),turn=q.uniform(0,90))
    def lid(): turned([(.002,.10),(.80,.10),(1.02,.06),(1.10,-.02),(1.10,-.18),(1.04,-.18),(1.02,-.04),(.002,.0)],main,R,64,'lid',bevel=.010,angle=40); L_=lambda x,z:(V((x,z,.10)),V((0,0,1))); L2=lambda x,z:(V((x,-z,0)),V((0,0,-1))); roll(circ(0,0,.74,60),L_,.0,.030,trim,R); roll(circ(0,0,.86,60),L2,.0,.028,trim,R); mark('leaf',L2,0,0,.52,.0,trim2,trim); mark('leaf',L_,0,0,.42,.02,trim2,trim)
    grp(lid,at(0,1.10,.10)@M.Rotation(rad(72),4,'X')@at(0,1.10,.0)); [shaft(-.18,.18,.06,trim,16).__setattr__('matrix_local',at(x,1.10,.06,ry=90)) for x in(-.3,.3)]
    sm=crystal('sm','8fc8b4',.10,.35,1.05); [sweep(curve([(x,-.1,.1),(x+.14*s,-.15,.55),(x-.12*s,-.1,1.05),(x+.10*s,-.12,1.50)],12),[(.5*cos(a),.25*sin(a)) for a in [2*pi*i/12 for i in range(12)]],sm,R,'smell',scale=lambda t,w=w:w*sin(pi*min(1,t*.95+.03))**.9+.003,bevel=0,angle=80) for x,s,w in((-.40,1,.13),(.05,-1,.17),(.46,1,.12))]
    studio(R,'90e0c0',turn=(24,0,-16),wide=5.3,aim=(.0,0,.62))
def a_round_of_ale():
    ale=crystal('ale','c87414',.12,.05,1.33); foam=metal('foam','c8bca0',.7,'f0e8d4',grime='8a7450',metallic=0,scratch=0,wear=.1,dents=.8,micro=.5,tint='b0a080')
    def mug(k):
        q=random.Random(k)
        for i in range(12):
            a=2*pi*i/12; T=M.Rotation(a,4,'Z'); bm=bmesh.new(); G=[[bm.verts.new((r_*sin(t),-r_*cos(t),z)) for t in(-.245,-.12,0,.12,.245)] for r_,z in((.50,-.85),(.58,-.82),(.555,.0),(.53,.72),(.47,.74),(.47,-.5))]; [bm.faces.new((a_[j],a_[j+1],b_[j+1],b_[j])) for a_,b_ in zip(G,G[1:]) for j in range(4)]; o=put('stave',bm,(oakx,oak)[i%2],R,bevel=.008,angle=40); o.matrix_local=T
        shaft(-.86,-.80,.50,oak,24); [turned([(q_-.02,z-.07),(q_+.030,z-.065),(q_+.028,z+.065),(q_-.02,z+.07)],main,R,48,'hoop',bevel=.006) for z,q_ in((-.60,.578),(.42,.545))]; [stud(lambda x,z:(V((.60*sin(x),-.60*cos(x),z)),V((sin(x),-cos(x),0))),x,z,.0,.030,trim) for z in(-.60,.42) for x in(-.5,.5,2.2,4.0)]
        turned([(.50,.66),(.54,.76),(.50,.90),(.30,.97),(.002,.96)],foam,R,40,'foam',bevel=0,angle=80); [globe((.44*cos(a)*w,.44*sin(a)*w,.84+q.uniform(-.03,.10)),q.uniform(.06,.15),foam,(1,1,.7),14) for a,w in [(q.uniform(0,6.28),math.sqrt(q.random())*1.12) for _ in range(34)]]; a=4.4; [horn([(.54*cos(b),.54*sin(b),.74),(.585*cos(b),.585*sin(b),.60),(.59*cos(b),.59*sin(b),.60-l)],w,foam,12,.22) for b,l,w in((a,.26,.13),(a+.42,.14,.12),(a-.5,.10,.10))]
        sweep(curve([(.54,0,.42),(.92,0,.46),(1.04,0,.02),(.90,0,-.46),(.55,0,-.56)],10),cutbox(.17,.13,.04),trim if k%2 else main,R,'handle',up=V((0,1,0)),bevel=.008); mark('star',lambda x,z:(V((.565*sin(x/.565),-.565*cos(x/.565),z)),V((sin(x/.565),-cos(x/.565),0))),0,-.10,.20,.01,trim2,trim) if k==1 else None
    grp(lambda:mug(1),at(-.55,-.35,.05,ry=-12)); grp(lambda:mug(2),at(.66,-.05,.05,ry=14,rz=-30)); grp(lambda:mug(3),at(.05,.95,.28,rz=60)); q=random.Random(2); [globe((q.uniform(-.5,.6),-.4,1.0+q.uniform(.1,.8)),q.uniform(.03,.08),ale,n=12) for _ in range(12)]; [horn([(x,-.35,1.0),(x+d*.2,-.38,1.30),(x+d*.5,-.36,1.42)],.075,ale,10,.6) for x,d in((-.05,-1),(.15,1),(.05,.3))]
    lamp_(0,-1.0,1.2,10,'ffc070'); studio(R,'ffa040',turn=(14,0,-8),wide=4.3,aim=(.06,0,.14))
