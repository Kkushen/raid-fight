# Aldith's temple: gilded bronze, white enamel, pale marble, candle light. The hall is empty.
theme(('b89455','f6e2ae','8a6a3a'),('b9b4a6','f2eee2','8f887a'),('c79a4a','ffe6a8','8f6a30'),('8f6e3e','dcb878','5f4826'),'5c4330','a89e88','8a5a1c','5a4028',('e8a63a','ffe9a8',1.2),bone='b5aa92',fur='8a8272')
enam=metal('enam','a39c8c',.28,'c79a4a',grime='2a1f10',metallic=0,wear=.8,scratch=.25,dents=.15,tint='8f8776'); marb=metal('marb','8a8478',.38,'c4beb0',grime='2a2620',metallic=0,wear=.6,scratch=.2,dents=.3,tint='5f5b55',scale=2.4,micro=.2); wax=metal('wax','a89a78',.45,'cfc4a4',grime='3a2c18',metallic=0,scratch=0,wear=.3,dents=.5,micro=.05)
def candle(p,h,q=.06,burn=True):
    def f():
        turned([(q,0),(q,h*.94),(q*.9,h),(q*.6,h*.985),(.002,h*.97)],wax,R,18,'candle',bevel=0,angle=70); z=random.Random(int(h*99)); [horn([(q*cos(a),q*sin(a),h*.97),(q*1.12*cos(a),q*1.12*sin(a),h*.8),(q*1.1*cos(a),q*1.1*sin(a),h*(.8-z.uniform(.1,.4)))],q*.26,wax,5,.2) for a in [2*pi*k/6 for k in range(6)]]
        shaft(h*.95,h+q*.5,q*.10,black,6)
        if burn: turned([(.002,h+q*.3),(q*.42,h+q*1.0),(q*.36,h+q*1.7),(q*.12,h+q*2.6),(.002,h+q*3.1)],lit,R,14,'flame',bevel=0,angle=80)
    grp(f,at(*p))
def temple_door_shield():
    B=dome_(.36,1.7)
    # a round shield of rays; in its middle two closed doors
    plated(circ(0,0,1.62,60),trim2,R,B,-.06,.05,None,groove=False,puff=0,sharp=2); roll(circ(0,0,1.62,100),B,.02,.085,main,R,flatk=1.2); roll(circ(0,0,1.50,100),B,.06,.028,trim,R)
    for k in range(24):
        a=2*pi*(k+.5)/24; l=1.95 if k%2 else 1.44; d=.105 if k%2 else .085; plated([(.80*cos(a-d*1.1),.80*sin(a-d*1.1),X),(1.25*cos(a-d*.8),1.25*sin(a-d*.8)),(l*cos(a),l*sin(a),X),(1.25*cos(a+d*.8),1.25*sin(a+d*.8)),(.80*cos(a+d*1.1),.80*sin(a+d*1.1),X)],main if k%2 else enam,R,B,.07 if k%2 else .03,.05,trim if k%2 else None,.012,groove=False,puff=.02)
    roll(circ(0,0,.80,72),B,.13,.055,trim,R)
    for s in(1,-1):
        P=[(s*.03,-.66,X),(s*.40,-.60,X),(s*.62,-.28),(s*.66,.10),(s*.48,.52),(s*.03,.72,X)]; plated(P[::s],enam,R,B,.10,.07,trim,.026,puff=.01); plated([(s*.12,-.44,X),(s*.44,-.40,X),(s*.44,.0,X),(s*.12,.0,X)][::s],main,R,B,.17,.03,trim,.012,groove=False,puff=.01); plated([(s*.12,.12,X),(s*.44,.12,X),(s*.36,.38),(s*.12,.50,X)][::s],main,R,B,.17,.03,trim,.012,groove=False,puff=.01)
        p,nn=B(s*.13,.06); sweep([p+nn*.24+V((.075*sin(a),-.01,-.075+.075*cos(a))) for a in [2*pi*i/24 for i in range(24)]],ring2(.022,8),trim2,R,'handle',close=True,bevel=0,angle=80)
    for k in range(24): a=2*pi*k/24; stud(B,1.62*cos(a),1.62*sin(a),.12,.040,trim)
    studio(R,'ffd060',turn=(4,0,-24),wide=5.1,aim=(0,0,0))
def verdict():
    def one():
        # a judge's hammer for a giant: marble faces, a drum of gilt, the sun on its side
        P=[(-1.12,.96,.96,.20),(-1.06,1.10,1.10,.23),(-.74,1.10,1.10,.23),(-.70,.98,.98,.2)]; blocks(P,marb,bevel=.025); blocks([(-x,a,b,c) for x,a,b,c in P[::-1]],marb,bevel=.025)
        turned([(.44,-.74),(.56,-.70),(.56,-.58),(.47,-.52),(.44,-.40),(.44,.40),(.47,.52),(.56,.58),(.56,.70),(.44,.74)],main,R,40,'drum',mw=at(0,0,0,ry=90),bevel=.010)
        cy=lambda x,z:(V((x,-.44*cos(z/.44),.44*sin(z/.44))),V((0,-cos(z/.44),sin(z/.44))))
        for t in(0,1):
            g=lambda:( [roll([(x,-1.38+2.76*i/60) for i in range(61)],cy,.12,.03,trim,R,close=False) for x in(-.64,.64)], disc(cy,0,0,.0,.36,trim2), roll(circ(0,0,.35,48),cy,.10,.026,trim,R), mark('sun',cy,0,0,.27,.12,trim,trim), [scroll(s*.48,-.30,.30,pi/2,s,cy,.01,trim,R,.012,1) for s in(1,-1)] )
            grp(g,M.Rotation(pi*t,4,'Z'))
        for s in(1,-1): roll(fine_([(p[0],p[1]) for p in cutbox(1.13,1.13,.24)],5),lambda a,b:(V((s*.90,a,b)),V((0,a,b)).normalized()),0,.030,trim,R)
        turned([(.13,.40),(.20,.46),(.20,.54),(.10,.62),(.16,.72),(.10,.84),(.002,.92)],trim,R,28,'top',bevel=.006); turned([(.16,-.95),(.24,-.88),(.20,-.74),(.30,-.56),(.26,-.42)],main,R,28,'neck',bevel=.008); haft(-4.8,-.5,.135,oak,(-1.05,-1.25),((-4.2,-1.4),))
    grp(one,at(-.10,0,.40)); studio(R,'ffd060',turn=(-10,26,-30),wide=4.5,aim=(-.06,0,-.02))
def candle_snuffers():
    def one():
        # a slim blade like a flame, and the bell that puts it out as a guard
        blade([(-.13,-.45,X),(.13,-.45,X),(.10,.1),(.24,.7),(.12,1.25),(.20,1.7),(-.06,2.45,X),(-.10,1.7),(-.24,1.15),(-.10,.6)],.055,enam,trim,.05,sharp=14); roll([(.03*sin(i/9),-.35+2.2*i/60) for i in range(61)],lambda x,z:(V((x+.0,0,z)),V((0,-1,0))),.062,.016,trim2,R,close=False,taper=lambda t:1-.8*t)
        turned([(p.x,p.z) for p in curve([(.34,0,-.98),(.30,0,-.86),(.20,0,-.62),(.12,0,-.46),(.05,0,-.36)],6)]+[(.03,-.36),(.10,-.5),(.18,-.66),(.28,-.90),(.31,-.98)],main,R,36,'bell',bevel=0,angle=60); [roll([(2*pi*i/40,0) for i in range(40)],lambda x,_:(V((q*cos(x),q*sin(x),z)),V((cos(x),sin(x),0))),0,.020,trim,R) for q,z in((.335,-.96),(.215,-.62))]
        hilt(-.86,1.0,.10,hide2,tr=trim2); C=curve([(.30,0,-.86),(.52,0,-.98),(.50,0,-1.45),(.12,0,-1.84)],12); sweep(C,[(.5*cos(a),.5*sin(a)) for a in [2*pi*i/12 for i in range(12)]],trim,R,'bow',scale=lambda t:(.07,.05),bevel=0,angle=80); scroll(.30,-.90,.26,.2,1,front(0),.0,trim,R,.022,0); sweep([V((.12*cos(a),0,-2.03+.12*sin(a))) for a in [2*pi*i/30 for i in range(30)]],ring2(.030,10),trim,R,'eye',close=True,bevel=0,angle=80)
    two(one,34,.10,.36,.0); studio(R,'ffd060',turn=(6,0,-10),wide=5.0,aim=(0,0,.08))
def bow_of_the_last_vigil():
    F=front(0)
    for s in(1,-1):
        C=limb([(.12,.20),(-.16,.72),(-.14,1.42),(.30,2.08),(.66,2.36),(.52,2.72)],s,main,(.30,.10),(.26,.10)); n=len(C)
        sweep([p+V((-.10*(1-i/n)-.03,0,0)) for i,p in enumerate(C)],[(.5*cos(a),.5*sin(a)) for a in [2*pi*i/16 for i in range(16)]],enam,R,'inlay',scale=lambda t:(.20-.10*t,.30-.17*t),bevel=0,angle=80)
        for t,w in((.36,.32),(.60,.26),(.86,.18)): bound(C,t,w,w*1.05,trim,.05)
        # candle cups on the back, three on each arm, the last ones burning
        for t,h in((.24,.34),(.46,.28),(.66,.22)):
            i=int(t*n); p=C[i]+V((-.14*(1-t*.4),0,0)); e=p+V((-.24,0,.05)); sweep(curve([p,p+V((-.16,0,-.10)),e+V((0,0,-.02))],8),ring2(.030,8),trim,R,'arm',bevel=0,angle=80); grp(lambda:(turned([(.02,-.06),(.09,-.02),(.11,.05),(.075,.03)],trim,R,20,'cup',bevel=.004),candle((0,0,.0),h,.055)),M.Translation(e)@M.Rotation(rad(-40),4,'Y'))
        plated([(.22,s*.20,X),(.20,s*.46),(.02,s*.90,X),(-.22,s*.56),(-.24,s*.20,X)][::s],main,R,F,.15,.05,trim,.018,puff=.03); mark('sun',F,-.0,s*.46,.15,.23,trim,trim)
        e=C[-1]; disc(F,e.x,e.z,.0,.11,trim)
    grip_(.24,.145,hide); string_(.64,2.34,lit,.012); bowshot('ffd060',5.8,aim=(-.06,0,.02))
def staff_of_the_empty_hall():
    # an arch of columns with nobody under it
    haft(-5,-.95,.12,enam,(-1.35,-1.55,-2.9)); turned([(.12,-1.05),(.20,-.95),(.16,-.80),(.42,-.62),(.60,-.56),(.60,-.48),(.40,-.44)],main,R,8,'floor',bevel=.012); turned([(.50,-.50),(.50,-.42),(.42,-.38),(.42,-.30),(.002,-.30)],marb,R,8,'steps',bevel=.010)
    for k in range(6): a=2*pi*(k+.5)/6; grp(lambda:(turned([(.075,-.32),(.075,-.26),(.05,-.22),(.046,.50),(.07,.55),(.08,.60)],marb,R,14,'column',bevel=.004,angle=50),[cap_(z,.05,trim,.02,1.3,14) for z in(-.20,.48)]),at(.36*cos(a),.36*sin(a),0))
    turned([(.46,.58),(.50,.62),(.50,.70),(.44,.74),(.40,.84),(.28,.98),(.12,1.07),(.05,1.10),(.05,1.16)],main,R,24,'dome',bevel=.008); turned([(.505,.64),(.525,.66),(.505,.68)],trim,R,48,'rim',bevel=0); [sweep(curve([(.50*cos(a),.50*sin(a),.70),(.42*cos(a),.42*sin(a),.86),(.22*cos(a),.22*sin(a),1.04),(.0,0,1.12)],6),ring2(.022,8),trim,R,'rib',bevel=0,angle=80) for a in [2*pi*k/12 for k in range(12)]]
    # the sun behind it, a ring of rays
    G=front(.02); roll(circ(0,.34,1.02,90),G,0,.055,trim,R); roll(circ(0,.34,.90,90),G,0,.024,trim2,R)
    for k in range(20):
        a=pi/2+2*pi*k/20; 
        if abs(k-10)<2: continue
        l=1.62 if k%2==0 else 1.32; plated([(1.0*cos(a-.07),.34+1.0*sin(a-.07),X),(l*cos(a),.34+l*sin(a),X),(1.0*cos(a+.07),.34+1.0*sin(a+.07),X)],main,R,G,.0,.03,None,groove=False,puff=.01)
    for s in(1,-1): sweep(curve([(s*.50,0,-.52),(s*.66,.0,-.40),(s*.76,.02,-.28)],8),ring2(.05,10),trim2,R,'arm',bevel=0,angle=80)
    candle((0,0,-.30),.26,.06); lamp_(0,-.1,.15,5,'ffc060'); studio(R,'ffd060',turn=(6,20,-10),wide=4.8,aim=(.12,0,.12))
def temple_guard_s_cuirass():
    plate('sun','ffd060','split','bands','dome','high','tassets')
def pilgrim_s_coat():
    def f(S,K): [ (disc(K,x,-1.95,.05,.12,trim2),mark('sun',K,x,-1.95,.09,.11,trim,trim)) for x in(-.75,) ]
    jerkin('sun','ffd060','lace','pads','cloth',-2.35,.03,1,quilt=False,pouches=1,extra=f,hood=True)
def choir_robes_for_one():
    robe('sun','ffd060','cape','high','bell','panel','trim',amp=.05)
def kneeler_s_greaves():
    greaves('sun','ffd060','round','cap','plate')
def processional_leathers():
    trousers('sun','ffd060','metal',True,2,'panel')
def vigil_leggings():
    leggings('sun','ffd060','long',True,1.15,'cuff')
def halo_slightly_bent():
    B=hoop((.18,.26),(.09,.13),main); edges(B,.78,.018); beads(B,0,44,.028,trim,pi*1.05,pi*1.95)
    # the halo hangs over the ring on three thin rays, and somebody sat on it
    b=lambda a:.06*sin(2*a+.5)+.05*sin(a); H=lambda a,q,dz=0:V((q*cos(a),q*sin(a)*.98,2.02+dz+b(a)-.10*cos(a)))
    sweep([H(2*pi*i/120,.74) for i in range(120)],[(.5*cos(t),.5*sin(t)) for t in [2*pi*i/14 for i in range(14)]],trim,R,'halo',up=V((0,0,1)),scale=lambda t:(.15,.075),close=True,bevel=0,angle=80); sweep([H(2*pi*i/120,.88) for i in range(120)],ring2(.022,8),main,R,'halo',up=V((0,0,1)),close=True,bevel=0,angle=80)
    for k in range(28): a=2*pi*k/28; d=V((cos(a),sin(a),0)); p=H(a,.82); q=H(a,1.16 if k%2 else 1.02); s_=V((-sin(a),cos(a),0)); horn([p,(p+q)/2,q],.050,main if k%2 else trim,4,.8)
    for a in(pi*.5,pi*1.17,pi*1.83): sweep(curve([(.16*cos(a),.16*sin(a),1.28),(.34*cos(a),.34*sin(a),1.52),tuple(H(a,.72))],8),ring2(.034,8),trim,R,'ray',bevel=0,angle=80)
    turned([(.18,1.24),(.24,1.32),(.20,1.42),(.10,1.46)],trim2,R,24,'foot',bevel=.006); turned([(.12,1.44),(.16,1.54),(.10,1.68),(.002,1.72)],gem('g','f0d080',.12),R,24,'pearl',bevel=0,angle=80)
    ringshot('ffd060',(30,-10,24),5.0,(.04,0,.50))
def ring_of_the_closed_door():
    B=hoop((.24,.44),(.10,.18),main); edges(B,.80,.026); [scroll(pi/2+s*.70,0,.55,0 if s<0 else pi,1,B,.012,trim,R,.018,3) for s in(1,-1)]
    # a door set across the ring, with columns and a step
    T=up_(1.44); O=[(-.50,-.62,X),(.50,-.62,X),(.50,.24,X),(.34,.52),(0,.70,X),(-.34,.52),(-.50,.24,X)]; plated([(x*1.22,z*1.15)+tuple(k) for x,z,*k in O],main,R,T,-.06,.16,trim,.030,groove=False,puff=0)
    for s in(1,-1):
        plated([(s*.03,-.56,X),(s*.44,-.56,X),(s*.44,.22),(s*.30,.44),(s*.03,.58,X)][::s],enam,R,T,.10,.07,trim,.016,groove=False,puff=.01); plated([(s*.11,-.42,X),(s*.35,-.42,X),(s*.35,-.08,X),(s*.11,-.08,X)][::s],trim2,R,T,.17,.025,trim,.010,groove=False,puff=.01); plated([(s*.11,.03,X),(s*.35,.03,X),(s*.26,.27),(s*.11,.36,X)][::s],trim2,R,T,.17,.025,trim,.010,groove=False,puff=.01)
        roll([(s*.545,-.60+.86*i/10) for i in range(11)],T,.14,.055,enam,R,'column',close=False); [stud(T,s*.545,z,.13,.075,trim) for z in(-.62,.28)]; stud(T,s*.08,-.02,.18,.030,trim)
    mark('sun',T,0,.88,.20,.02,trim,trim) if False else None; ringshot('ffd060',(52,-8,26),4.1,(.06,0,.26))
def feather_that_never_fell():
    quill((-.62,0,-1.45),(.42,0,1),3.3,enam,90,.21,main,.10); 
    # it still hangs in the light, in a ring of gold that holds nothing
    F=front(.12); 
    for k in range(3): z=(-.55,.25,.95)[k]; q=(.50,.62,.46)[k]; c=(-.28,.08,.42)[k]; sweep([V((c+q*cos(a),q*.55*sin(a),z+.16*q*cos(a)+.10*sin(a))) for a in [2*pi*i/80 for i in range(80)]],ring2(.028 if k!=1 else .040,10),trim,R,'ring',close=True,bevel=0,angle=80); [ball_(V((c+q*cos(a),q*.55*sin(a),z+.16*q*cos(a)+.10*sin(a))),.055,V((cos(a),sin(a)-.6,.3)).normalized(),trim2,R) for a in(3.7,4.7,5.6)]
    turned([(.075,-.30),(.11,-.26),(.11,-.12),(.075,-.08)],trim,R,20,'cap',mw=onto((-.72,-.02,-1.62),(.42,0,1)),bevel=.005); horn([(-.80,-.02,-1.86),(-.92,-.02,-2.08),(-.96,-.02,-2.26)],.07,main,6,.8)
    lamp_(.2,-.8,.6,8,'ffd890'); studio(R,'ffd060',turn=(4,10,12),wide=4.7,aim=(.0,0,.0))
def prayer_nobody_answered():
    # a scroll in a gilded case, sealed, the wax never broken
    cy=lambda q:(lambda x,z:(V((q*sin(x),-q*cos(x),z)),V((sin(x),-cos(x),0)))); parch=metal('parch','a8946a',.8,'c8b88e',grime='3a2814',metallic=0,scratch=0,wear=.4,dents=.6,tint='8a7448')
    turned([(.36,-1.15),(.36,1.15)],parch,R,48,'roll',bevel=.01); skin(lambda x,z:V((.36*sin(x)+(0 if x<1.0 else (x-1.0)*.62),-.36*cos(min(x,1.0+(x-1)*.4))-.10*max(0,x-1.0),z)),.2,2.2,-1.13,1.13,parch,50,20,.02)
    for s in(1,-1): turned([(.30,1.08),(.44,1.10),(.47,1.18),(.47,1.30),(.40,1.36),(.24,1.42),(.16,1.54),(.22,1.64),(.16,1.76),(.002,1.80)],main,R,36,'end',mw=M.Scale(s,4,(0,0,1)),bevel=.008); [roll([(2*pi*i/60,0) for i in range(60)],lambda x,_:(V((q*cos(x),q*sin(x),s*z)),V((cos(x),sin(x),0))),0,.022,trim,R) for q,z in((.475,1.20),(.475,1.29))]; [ball_(V((.47*cos(a),.47*sin(a),s*1.245)),.035,V((cos(a),sin(a),0)),trim2,R) for a in [2*pi*k/16 for k in range(16)]]
    for z in(-.10,.10): band_(cy(.37),z-.045,z+.045,cloth2,.0,.02,trim,.010,3.1)
    F=cy(.40); seal=metal('seal','5c1410',.35,'a04030',metallic=0,scratch=.1,dents=.6,micro=.05); p,nn=F(0,0); bm=[ (.27+.03*sin(3*a+1)+.015*sin(7*a)) for a in [2*pi*i/48 for i in range(48)]]; plated([(q*cos(2*pi*i/48)/.40,q*sin(2*pi*i/48)) for i,q in enumerate(bm)],seal,R,F,.03,.05,None,groove=False,puff=.02,sharp=2); roll([(a/.40,b) for a,b in circ(0,0,.18,40)],F,.10,.018,seal,R); mark('sun',front(-.40),0,0,.13,.055,seal,seal)
    for s in(1,-1): plated([(s*.05,-.10,X),(s*.30,-.18),(s*.62,-.72,X),(s*.40,-.66,X),(s*.30,-.80,X),(s*.10,-.30)][::s],cloth2,R,F,.02+.01*s,.012,trim,.008,groove=False,puff=0)
    studio(R,'ffd060',turn=(8,46,-14),wide=4.4,aim=(.05,0,0))
