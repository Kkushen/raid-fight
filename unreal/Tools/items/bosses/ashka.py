# Grenna's pack: dark steel, bone, wolf fur, moonlight. Fur and teeth, nothing shiny.
theme(('9ba1a9','dfe3e8','7f7b76'),('5d6169','a6a9ae','4a413a'),('b9ab8c','f1e6c9','7b6a50'),('7a6a55','c0ad8e','4f4335'),'4a3628','3a3c46','39435c','55473c',('5a86d8','dcecff',1.3),fur='6f6a66')
def shield_of_the_old_alpha():
    B=dome_(.34,1.7); q=random.Random(5)
    for i in range(8):
        x=-1.56+.39*i; h=lambda a:math.sqrt(max(.02,1.62**2-a*a)); P=[(x+.375*k/4,-h(x+.375*k/4)) for k in range(5)]+[(x+.375*(1-k/4),h(x+.375*(1-k/4))) for k in range(5)]; plated([(a,b,X) for a,b in P],oak,R,B,0,.10,None,groove=False,puff=.01,sharp=3)
    roll(circ(0,0,1.60,90),B,.06,.10,second,R,flatk=1.2); roll(circ(0,0,1.50,90),B,.15,.030,trim2,R)
    for k in range(20): a=2*pi*(k+.5)/20; stud(B,1.60*cos(a),1.60*sin(a),.165,.05,trim)
    # claws of the pack all round, fur under the head
    for k in range(10): a=2*pi*k/10+pi/10; p,nn=B(1.60*cos(a),1.60*sin(a)); d=V((cos(a),0,sin(a))); horn([p-d*.10+nn*.10,p+d*.18+nn*.22,p+d*.42+nn*.10],.10,bone,8,.7)
    z=random.Random(3); P=[]
    for _ in range(2600): a=z.uniform(0,2*pi); l=1.02*math.sqrt(z.uniform(.1,1)); p,nn=B(l*cos(a),l*sin(a)+.05); P.append((p+nn*.10,(nn+V((cos(a),0,sin(a)))*1.1).normalized()))
    tufts(P,furm,length=.34,w=.032,droop=.25,seed=2); wolf(B,0,-.06,.92,.22,main,trim,lit)
    studio(R,'6f8cff',turn=(4,0,-24),wide=5.0,aim=(0,0,0))
def alpha_s_jawbone():
    def one():
        # half a jaw as an axe: the bone sweeps forward, the teeth are the edge
        for y in(.13,-.13):
            C=curve([(-.55,y,.62),(-.42,y,.12),(.10,y,-.10),(.80,y*.9,.05),(1.45,y*.6,.42),(1.80,y*.3,.95)],14); sweep(C,ring2(1,16),bone,R,'jaw',scale=lambda t:((.15+.05*sin(t*9))*(1.05-.45*t),(.30-.12*t)*(1+.25*(1-t)**3)),bevel=0,angle=80)
            for k in range(8): i=int((.24+.70*k/7)*(len(C)-1)); d=(C[i+1]-C[i-1]).normalized(); u=V((-d.z,0,d.x)); L_=(.34,.30,.36,.40,.34,.46,.95,.42)[k]; horn([C[i]+u*.12,C[i]+u*(.12+L_*.6)+d*.03,C[i]+u*(.14+L_)-d*.10],(.13,.12,.13,.14,.12,.12,.17,.10)[k],bone if k!=6 else main,8,.6)
        plated([(-.62,.30,X),(-.20,.34),(.24,.12,X),(.20,-.34,X),(-.30,-.40,X),(-.66,-.10)],second,R,front(-.20),.05,.06,trim,.024); plated([(-.62,.30,X),(-.20,.34),(.24,.12,X),(.20,-.34,X),(-.30,-.40,X),(-.66,-.10)],second,R,front(-.20),.05,.06,trim,.024,mw=M.Scale(-1,4,(0,1,0)))
        for y in(1,-1): [ball_(V((a,-.31*y,b)),.05,V((0,-y,0)),trim,R) for a,b in((-.46,.06),(-.10,.14),(.06,-.18),(-.26,-.24))]
        mark('paw',front(-.20),-.20,-.02,.13,.12,trim,trim2)
        haft(-4.4,.85,.15,oak,(-1.05,-1.25),((-3.9,-1.4),)); horn([(0,0,.80),(0,0,1.2),(.10,0,1.6)],.15,main,8,.8)
        for z in(-.62,-.50,-.74): roll([(2*pi*i/40,0) for i in range(40)],lambda x,_:(V((.17*cos(x),.17*sin(x),z+.03*sin(x))),V((cos(x),sin(x),0))),0,.05,hide,R)
        z=random.Random(1); tufts([(V((.18*cos(a),.18*sin(a),-.86+z.uniform(-.05,.05))),V((cos(a),sin(a),0))) for a in [z.uniform(0,6.28) for _ in range(500)]],furm,length=.42,w=.026,droop=.72)
    grp(one,at(-.45,0,.10)); studio(R,'6f8cff',turn=(-6,26,-22),wide=4.9,aim=(-.02,0,-.12))
def milk_teeth():
    def one():
        C=[(0,0,-.35),(.06,0,.35),(.02,0,1.15),(-.42,0,2.05)]; sweep(curve(C,14),ring2(1,18),bone,R,'tooth',scale=lambda t:(.27*(1-t)**.62+.004,.17*(1-t)**.62+.003),bevel=0,angle=80)
        # an edge of steel let into the tooth
        E_=curve([(.24,0,-.20),(.31,0,.40),(.24,0,1.12),(-.10,0,1.75),(-.40,0,2.05)],10); sweep(E_,[(.5*cos(a),.5*sin(a)) for a in [2*pi*i/12 for i in range(12)]],main,R,'edge',scale=lambda t:(.12*sin(pi*min(1,t*1.1+.05))+.01,.07*(1-t)+.01),bevel=0,angle=60)
        turned([(.24,-.50),(.33,-.46),(.36,-.30),(.33,-.14),(.29,-.10)],second,R,32,'collar',bevel=.01); [ball_(V((.35*cos(a),.35*sin(a),-.30)),.045,V((cos(a),sin(a),0)),trim,R) for a in [2*pi*k/9 for k in range(9)]]
        for s in(1,-1): horn([(s*.28,0,-.30),(s*.56,0,-.26),(s*.72,0,.02)],.10,main,8,.7)
        hilt(-.50,1.05,.115); z=random.Random(1); tufts([(V((.14*cos(a),.14*sin(a),-1.60)),V((cos(a),sin(a),0))) for a in [z.uniform(0,6.28) for _ in range(260)]],furm,length=.40,w=.024,droop=.7)
    two(one,34,.12,.26,-.05); studio(R,'6f8cff',turn=(6,0,-12),wide=5.0,aim=(0,0,.10))
def howling_bow():
    F=front(0)
    for s in(1,-1):
        C=limb([(.10,.24),(-.20,.80),(-.16,1.45),(.28,2.05),(.62,2.40),(.52,2.72)],s,bone,(.40,.12),(.30,.11),grow=lambda t:.07*max(0,sin(t*46))*(1-t))
        for t,w in((.30,.40),(.55,.34),(.80,.26)): c,v=bound(C,t,w,w*.85,second,.06,trim)
        n=len(C); q=random.Random(4); P=[]
        for _ in range(900): i=int(q.uniform(.04,.24)*n); a=q.uniform(0,6.28); d=(C[i+1]-C[i-1]).normalized(); P.append((C[i]+V((d.z*cos(a),sin(a),-d.x*cos(a)))*.15,V((d.z*cos(a),sin(a),-d.x*cos(a)))))
        tufts(P,furm,length=.32,w=.026,droop=.5,down=(C[0]-C[int(n*.3)]).normalized()*-1)
        e=C[-1]; horn([e,e+V((-.16,0,.16*s)),e+V((-.46,0,.14*s))],.07,main,8,.6)
    grip_(.26,.17,hide,.08); 
    # two wolves back to back, throats open to the arrow
    for s in(1,-1): plated([(.22,s*.20,X),(.20,s*.50),(-.06,s*.72,X),(-.22,s*.58),(-.40,s*.74,X),(-.38,s*.52),(-.78,s*.42,X),(-.50,s*.34),(-.66,s*.22,X),(-.20,s*.20)][::s],main,R,F,.18,.07,trim,.020,puff=.04,groove=False); stud(F,-.28,s*.48,.27,.040,lit)
    string_(C[-6].x+.02,2.56); bowshot('6f8cff')
def moonlit_antler():
    haft(-5,-.35,.125,oak,(-.50,-.72,-2.7),((-2.5,-.9),)); 
    for s in(1,-1):
        C=[(0,0,-.75),(s*.34,.05,-.10),(s*.90,0,.55),(s*.92,-.05,1.25),(s*.52,0,1.85)]; horn(C,.17,bone,12,.55); K=curve(C,12)
        for i,(dx,dz,l,q) in((14,(.45,.12,.55,.10)),(24,(.55,.30,.60,.09)),(35,(.50,.45,.45,.075)),(28,(-.40,.35,.34,.07))): p=K[i]; horn([p,p+V((s*dx*l*.8,-.05,dz*l)),p+V((s*dx*l*1.1,-.08,dz*l+l*.62))],q,bone,8,.6)
    # a crescent of old silver holds the moon
    Q=[]; 
    for k in range(25): a=rad(-215+250*k/24); Q.append((.56*cos(a),.56*sin(a)+.62,X if k in(0,24) else 0))
    for k in range(23,0,-1): a=rad(-215+250*k/24); w=.13*sin(pi*k/24)**.8; Q.append(((.56-w-.02)*cos(a),(.56-w-.02)*sin(a)+.62))
    plated(Q,main,R,front(0),-.03,.06,trim,.016,groove=False,puff=.01,sharp=3); plated(Q,main,R,front(0),-.03,.06,trim,.016,groove=False,puff=.01,sharp=3,mw=M.Scale(-1,4,(0,1,0)))
    moon=metal('moon','8492ba',.6,'c9d4f0',metallic=0,tint='54648f',dents=1.2,scratch=0); bm=moon.node_tree.nodes['Principled BSDF']; bm.inputs['Emission Color'].default_value=lin('6f94e6'); bm.inputs['Emission Strength'].default_value=.16
    turned([(max(.002,.34*sin(pi*i/24)),.62-.34*cos(pi*i/24)) for i in range(25)],moon,R,48,'moon',bevel=0,angle=80); lamp_(0,-.6,.62,2,'8fb0ff')
    turned([(.13,-.60),(.24,-.52),(.26,-.36),(.16,-.18),(.12,-.02),(.05,.12)],second,R,24,'cup',bevel=.008); z=random.Random(1); tufts([(V((.15*cos(a),.15*sin(a),-.80)),V((cos(a),sin(a),0))) for a in [z.uniform(0,6.28) for _ in range(420)]],furm,length=.46,w=.026,droop=.74)
    studio(R,'6f8cff',turn=(6,20,-12),wide=4.9,aim=(.12,0,.36))
def packleader_s_hauberk():
    plate('paw','6f8cff','swept','scales','fur','fur','strips')
def shed_winter_fur():
    jerkin('paw','6f8cff','flap','fur','fur',-2.15,.09,1,pouches=1)
def howler_s_mantle():
    robe('paw','6f8cff','fur','none','bell','panel')
def wolfhide_greaves():
    def f(S,s): furry(S,-2.9,2.9,1.45,1.85,900,furm,length=.42,w=.028,droop=.62,seed=3+s)
    greaves('paw','6f8cff','swept','spike','chain',extra=f)
def long_chase_leathers():
    trousers('paw','6f8cff','bone',True,2,'lace',fringe=True,fur=True)
def leggings_of_the_quiet_den():
    leggings('paw','6f8cff','long',True,1.2,'rings')
def ring_of_the_runt():
    # one small milk claw, held as if it were a jewel
    B=hoop((.17,.30),(.09,.15),second); edges(B,.78,.022); [scroll(pi/2+s*.62,0,.42,0 if s<0 else pi,1,B,.01,trim,R,.015,2) for s in(1,-1)]
    turned([(.20,1.28),(.40,1.36),(.44,1.48),(.40,1.58),(.32,1.60)],main,R,32,'cup',bevel=.01); roll(circ(0,0,.40,40),up_(1.57),0,.035,trim,R)
    horn([(-.10,0,1.45),(-.16,0,1.85),(.0,0,2.25),(.46,0,2.42)],.30,bone,12,.62); [horn([(.34*cos(a),.34*sin(a),1.5),(.36*cos(a),.36*sin(a),1.75),(.20*cos(a),.20*sin(a),1.92)],.055,trim,8,.6) for a in [2*pi*k/5+.3 for k in range(5)]]
    ringshot('6f8cff',(34,-12,24),4.9,(.10,0,.42))
def band_cut_from_a_collar():
    B=hoop((.38,.42),(.09,.11),hide,p=1.,sq=.75)
    for q in(.72,-.72): [roll([(a-.025,q),(a+.025,q)],B,.012,.014,hide3,R,'stitch',close=False) for a in [2*pi*k/70 for k in range(70)]]
    for k in range(-5,4): a=pi/2+.36*k-.34; stud(B,a,0,-.01,.11,second); p,nn=B(a,0); turned([(.09,0),(.075,.06),(.04,.17),(.004,.26)],main,R,20,'spike',mw=M.Translation(p+nn*.03)@nn.to_track_quat('Z','Y').to_matrix().to_4x4(),bevel=0,angle=50)
    a=pi/2+1.05-.05; O=[(a-.20,-1.25),(a+.20,-1.25),(a+.20,1.25),(a-.20,1.25)]; roll(fine_(O,8),B,.07,.05,trim,R); roll([(a-.24+.48*i/8,0) for i in range(9)],B,.10,.035,trim2,R,close=False)
    # the tag, scratched
    T=at(.0,-.50,1.12,rx=12); ringshot('6f8cff',(38,-4,30),3.7,(.02,0,.05))
def paw_print_in_amber():
    am=crystal('am','c06a10',.015,.06,1.5); am.node_tree.nodes['Principled BSDF'].inputs['Transmission Weight'].default_value=.95; F=lambda x,z:(V((x,-.42*math.sqrt(max(.01,1-(x/1.05)**2-(z/1.2)**2)),z)),V((x*.5,-1,z*.45)).normalized())
    bm=bmesh.new(); G=[]
    for i in range(1,24): t=pi*i/24; G.append([bm.verts.new((1.05*sin(t)*cos(a)*(1+.03*sin(3*a)),.42*sin(t)*sin(a),-1.2*cos(t)*(1+.02*cos(2*a)))) for a in [2*pi*j/48 for j in range(48)]])
    for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[(j+1)%48],b[(j+1)%48],b[j])) for j in range(48)]
    bm.faces.new(G[0]); bm.faces.new(G[-1]); put('amber',bm,am,R,bevel=0,angle=80)
    dk=metal('dk','2a1206',.6,metallic=0,scratch=0); 
    F0=front(-.30)
    plated([(0,-.02),(.36,-.22),(.44,-.55),(.18,-.68),(0,-.60),(-.18,-.68),(-.44,-.55),(-.36,-.22)],dk,R,F,.0,.02,None,groove=False,puff=.02)
    for a,b,q in((-.54,.12,.16),(-.20,.46,.18),(.20,.46,.18),(.54,.12,.16)): plated([(a,b-q*1.2),(a+q*.8,b),(a,b+q*1.4),(a-q*.8,b)],dk,R,F,.0,.02,None,groove=False,puff=.02)
    # a frame of bone and silver with claws
    O=[(1.10*cos(a),1.25*sin(a)) for a in [2*pi*i/80 for i in range(80)]]; roll(O,front(0),0,.12,second,R,flatk=1.3); roll(O,front(-.15),0,.035,trim,R); roll(O,front(.15),0,.035,trim,R)
    for k in range(6): a=2*pi*(k+.5)/6; d=V((cos(a),0,sin(a))); p=V((1.14*cos(a),0,1.29*sin(a))); horn([p,p+V((0,-.34,0))-d*.02,p+V((0,-.52,0))-d*.36],.11,bone,8,.6)
    turned([(.10,1.30),(.18,1.36),(.18,1.46),(.10,1.52)],second,R,24,'loop',bevel=.01); sweep([V((.17*cos(a),0,1.66+.17*sin(a))) for a in [2*pi*i/30 for i in range(30)]],ring2(.045,10),trim,R,'eye',close=True,bevel=0,angle=80); chain([(.0,0,1.85),(.35,.0,2.15),(1.0,0,2.05),(1.6,0,2.5)],.07,second)
    lamp_(0,.8,.2,60,'ffb050'); studio(R,'ffb050',turn=(4,10,-22),wide=4.3,aim=(.05,0,.20))
def first_howl():
    F=front(0); moon=metal('moon','7f8db4',.6,'c9d4f0',metallic=0,tint='54648f',dents=1.3,scratch=0); b=moon.node_tree.nodes['Principled BSDF']; b.inputs['Emission Color'].default_value=lin('6f94e6'); b.inputs['Emission Strength'].default_value=.08
    disc(F,0,.10,-.10,1.18,moon,((1,-.06),(1,.02),(.96,.06),(.002,.08)),72); roll(circ(0,.10,1.22,90),F,0,.13,second,R,flatk=1.2); roll(circ(0,.10,1.13,90),F,.10,.03,trim,R); roll(circ(0,.10,1.30,90),F,.06,.03,trim,R)
    for k in range(24): a=2*pi*k/24; stud(F,1.22*cos(a),.10+1.22*sin(a),.145,.035,trim2)
    # the smallest of the pack, on a stone, head thrown back
    W=[(-.40,-1.02,X),(-.30,-.62),(-.40,-.15),(-.30,.28),(-.26,.52),(-.62,.92,X),(-.36,.84,X),(-.46,1.20,X),(-.16,1.0),(.04,.86),(.34,.74,X),(.20,.60),(.26,.36),(.44,.0),(.56,-.45),(.54,-.76),(.74,-.72),(1.0,-.48,X),(.92,-.86),(.64,-1.02,X)]
    W=[(x*1.0,z*.86-.10)+tuple(k) for x,z,*k in W]; plated(W,main,R,F,.12,.13,trim,.022,puff=.10,groove=False); 
    for P in([(-.22,.30),(-.04,.10),(.02,-.20)],[(-.06,.44),(.10,.20),(.18,-.10)],[(.05,-.35),(.22,-.45),(.30,-.70)],[(-.30,-.20),(-.24,-.50),(-.32,-.80)]): line(F,P,.33,.022,main)
    stud(F,-.07,.70,.30,.035,lit)
    for i,(x,z,q) in enumerate(((-.55,-1.02,.26),(0,-1.08,.32),(.55,-1.04,.27))): rock(V((x,-.12,z)),q,stone,i+4,(1.2,.8,.7))
    turned([(.10,1.42),(.20,1.48),(.20,1.58),(.10,1.64)],second,R,24,'loop',bevel=.01); sweep([V((.17*cos(a),0,1.78+.17*sin(a))) for a in [2*pi*i/30 for i in range(30)]],ring2(.045,10),trim,R,'eye',close=True,bevel=0,angle=80)
    for s in(1,-1): horn([(s*1.30,0,.55),(s*1.62,0,.80),(s*1.55,0,1.35)],.13,bone,10,.6)
    studio(R,'6f8cff',turn=(5,-6,-20),wide=4.5,aim=(0,0,.22))
