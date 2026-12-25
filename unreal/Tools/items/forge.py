from mathutils import noise as NO
R=clear(); r=random.Random(7); X=1; sin,cos,rad=math.sin,math.cos,math.radians
def wood(name,base,edge,grain=(9,9,.7),**k): return metal(name,base,k.pop('rough',.70),edge,gk=.72,tint=k.pop('tint',None) or ''.join('%02x'%int(int(base[i:i+2],16)*.45+a*.55) for i,a in((0,78),(2,72),(4,66))),grime=k.pop('grime','120b06'),metallic=0,wear=.55,scratch=.3,grain=grain,**k)
def theme(main,second,trim,trim2,hide='4a3222',cloth='2b2f38',cloth2='5a4a38',wd='6a4a2e',lit=('e07010','ffc060',1.2),bone='b3a484',fur='6b6660'):
    """The materials of a boss: two plates, two trims (colour, edge), leather, two cloths, wood, light"""
    g=globals(); mk=lambda n,c,rg,**k: metal(n,c[0],rg,c[1],tint=c[2] if len(c)>2 else None,**k)
    g['main']=mk('main',main,.27); g['second']=mk('second',second,.31); g['trim']=mk('trim',trim,.24,grime='1d1006',scale=4); g['trim2']=mk('trim2',trim2,.30,grime='140b05',scale=4)
    li=lambda c,k: ''.join('%02x'%min(255,int(int(c[i:i+2],16)*k)) for i in(0,2,4))
    cloth,cloth2=li(cloth,.62),li(cloth2,.62); g['hide']=leather('hide',hide,li(hide,1.8)); g['hide2']=leather('hide2',li(hide,.62),li(hide,1.2)); g['hide3']=leather('hide3',li(hide,1.16),li(hide,1.9))
    g['cloth']=metal('cloth',cloth,.88,li(cloth,1.8),metallic=0,wear=.35,scratch=0,scale=4,cloth=60,dents=.5); g['cloth2']=metal('cloth2',cloth2,.88,li(cloth2,1.7),metallic=0,wear=.35,scratch=0,scale=4,cloth=60,dents=.5)
    g['oak']=wood('oak',wd,li(wd,1.7)); g['oakx']=wood('oakx',wd,li(wd,1.7),(.7,9,9)); g['bone']=metal('bone',bone,.5,'efe6cf',grime='2a1c10',metallic=0,wear=.4,scratch=.4,grain=(8,8,.8),gk=.35,tint=li(bone,.8))
    g['iron']=metal('iron','4a4a4c',.42,'a6a29c',tint='54463a',scale=4,dents=.6); g['steel']=metal('steel','a4a8ad',.23,'e8ebee',tint='a3a39c'); g['black']=metal('black','2c2b2d',.40,'86807a',tint='332c27'); g['gold']=metal('gold','bb9152',.23,'f0d59c',grime='1d1006',tint='8f6a3c',scale=4)
    g['furm']=metal('furm',fur,.8,li(fur,1.5),metallic=0,wear=.2,scratch=0,scale=2.2,dents=0,tint=li(fur,.55),dirt=.7); g['lit']=glow('lit',lit[0],lit[2],lit[1]); g['stone']=metal('stone','413e38',.85,'7a756a',grime='14120f',metallic=0,micro=1.3,wear=.7,scratch=0,dents=1.2,scale=4)
def grp(fn,mw,*a):
    """Whatever fn builds, turned and placed as one"""
    global R
    e=D.objects.new('grp',None); bpy.context.scene.collection.objects.link(e); e.parent=R; e.matrix_local=mw; old=R; R=e
    try: fn(*a)
    finally: R=old
    return e
def lerp(z,T):
    if z<=T[0][0]: return T[0][1]
    for (a,x),(b,y) in zip(T,T[1:]):
        if z<=b: t=max(0,min(1,(z-a)/(b-a))); t=t*t*(3-2*t); return x+(y-x)*t
    return T[-1][1]
def crease(amp,fa=1.6,fz=2.4,seed=0,tilt=0): return lambda a,z: amp*(1-2.2*abs(NO.noise(V((sin(a)*fa+tilt*z,cos(a)*fa,z*fz+seed*7.3)))))
def pleat(amp,n,z0,z1,seed=0): return lambda a,z: amp*max(0,min(1,(z-z0)/(z1-z0)))*(sin(n*a+seed+.5*sin(z*1.7+a))+.35*sin(n*2.3*a+2*seed))
def body(W,Q,fold=None,lean=None):
    def pos(x,z):
        a=x/.95; w,d=lerp(z,W),lerp(z,Q); k=fold(a,z) if fold else 0; c=lean(z) if lean else (0,0); return V((c[0]+(w+k)*sin(a),c[1]-(d+k)*cos(a),z))
    return pos
def skin(pos,x0,x1,z0,z1,m,nu=110,nv=70,thick=0,edge=None):
    """A cloth or hide on a body. edge(x) moves the lower border"""
    bm=bmesh.new(); G=[]
    for i in range(nv+1):
        row=[]
        for j in range(nu+1): x=x0+(x1-x0)*j/nu; e=(edge(x) if edge else 0)*(1-i/nv); row.append(bm.verts.new(pos(x,z0+(z1-z0)*i/nv+e)))
        G.append(row)
    for i in range(nv):
        for j in range(nu): bm.faces.new((G[i][j],G[i][j+1],G[i+1][j+1],G[i+1][j]))
    o=put('skin',bm,m,R,bevel=0,angle=80)
    if thick: s=o.modifiers.new('solid','SOLIDIFY'); s.thickness=thick; s.offset=0
    return o
LAP=.95*pi
def band_(S,z0,z1,m,h=.05,t=.05,tr=None,w=.014,x=2.6): plated([(-x,z0,X),(x,z0,X),(x,z1,X),(-x,z1,X)],m,R,S,h,t,tr,w,groove=False,puff=.01)
def line(S,P,h,w,m,both=False,n=10,k=.3):
    for s in((1,-1) if both else (1,)): roll([(p.x*s,p.z) for p in curve([(x,0,z) for x,z in P],n)],S,h,w,m,R,'line',close=False,flatk=.8,taper=lambda t:k+(1-k)*sin(pi*t)**.6)
def rope_(S,P,h,w,m,close=False):
    """A cord on a body: two strands round each other"""
    C=curve([(x,0,z) for x,z in P],14,close); L_=0; T_=[0]
    for a,b in zip(C,C[1:]): L_+=(b-a).length; T_.append(L_)
    for ph in(0,pi):
        Q=[]
        for i,p in enumerate(C):
            q,nn=S(p.x,p.z); a,b=S(*C[max(0,i-1)][::2])[0],S(*C[min(len(C)-1,i+1)][::2])[0]; d=(b-a).normalized(); s=d.cross(nn).normalized(); u=T_[i]/w*1.1+ph; Q.append(q+nn*(h+w*.6*sin(u))+s*w*.6*cos(u))
        sweep(Q,ring2(w*.72,8),m,R,'cord',bevel=0,angle=80,up=V((.31,.42,.85)))
def stud(S,x,z,h,q,m): p,nn=S(x,z); return ball_(p+nn*h,q,nn,m,R)
def disc(S,x,z,h,q,m,prof=((1,-.3),(1,.35),(.88,.52),(.70,.52),(.60,.36),(.002,.36)),n=36,**k): p,nn=S(x,z); return turned([(a*q,b*q) for a,b in prof],m,R,n,'disc',mw=M.Translation(p+nn*h)@nn.to_track_quat('Z','Y').to_matrix().to_4x4(),bevel=.005,**k)
def horn(P,q,m,n=10,k=.75,sq=1): return sweep(curve(P,n),ring2(1,14,sq),m,R,'horn',scale=lambda t:q*(1-t)**k+.003,bevel=0,angle=80)
def ringed(P,q,m,n=10,k=.75,rings=9):
    """A real horn: thick rings that get finer towards the tip"""
    C=curve(P,n); return sweep(C,ring2(1,16),m,R,'horn',scale=lambda t:(q*(1-t)**k)*(1+.07*max(0,sin(t**.8*rings*2*pi))*(1-t))+.003,bevel=0,angle=80)
def rock(p,size,m,seed=0,sq=(1,1,1),n=16,bevel=.02):
    q=random.Random(seed); bm=bmesh.new()
    for _ in range(n): v=V((q.gauss(0,1),q.gauss(0,1),q.gauss(0,1))).normalized()*q.uniform(.82,1.05)*size; bm.verts.new((v.x*sq[0],v.y*sq[1],v.z*sq[2]))
    h=bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); return put('rock',bm,m,R,bevel=bevel,seg=2,smooth=True,angle=18,mw=M.Translation(p))
def tufts(pts,m,length=.3,w=.035,droop=.5,down=V((0,0,-1)),wild=.35,seed=1):
    """Fur: many thin curved locks. pts: (place, way out)"""
    q=random.Random(seed); bm=bmesh.new(); w*=.72
    for p,nn in [(p+V((q.gauss(0,1),q.gauss(0,1),q.gauss(0,1)))*.03*k,nn) for p,nn in pts for k in(0,1)]:
        L_=length*q.uniform(.6,1.25); d=(nn*(1-droop)+down*droop+V((q.gauss(0,1),q.gauss(0,1),q.gauss(0,1)))*wild*.4).normalized(); s=d.cross(V((.3,.5,.8))).normalized(); u=s.cross(d); prev=None; k=w*q.uniform(.7,1.3); c=p-nn*.02
        for i in range(6):
            t=i/5; rr=k*(1-t)**.7*(.6+.8*min(1,t*3)) if i<5 else .0015; g=[bm.verts.new(c+s*rr*cos(a)+u*rr*.55*sin(a)) for a in [2*pi*j/5 for j in range(5)]]
            if prev: [bm.faces.new((prev[j],prev[(j+1)%5],g[(j+1)%5],g[j])) for j in range(5)]
            prev=g; d=(d+down*.16*(1-droop)).normalized(); c=c+d*L_/5
    return put('fur',bm,m,R,bevel=0,angle=80)
def furry(S,x0,x1,z0,z1,n,m,h=0,seed=1,**k):
    q=random.Random(seed); P=[]
    for _ in range(n): p,nn=S(q.uniform(x0,x1),q.uniform(z0,z1)); P.append((p+nn*h,nn))
    return tufts(P,m,seed=seed,**k)
def chain(P,q,m,n=10,squash=.75):
    C=curve(P,n); L_=[0]
    for a,b in zip(C,C[1:]): L_.append(L_[-1]+(b-a).length)
    k=max(2,int(L_[-1]/(q*2.3)))
    for i in range(k):
        w=L_[-1]*(i+.5)/k; j=max(a for a in range(len(L_)-1) if L_[a]<=w); d=(C[j+1]-C[j]).normalized(); p=C[j]+d*(w-L_[j]); rot=d.to_track_quat('X','Z').to_matrix().to_4x4()@M.Rotation(pi/2*(i%2)+.35,4,'X'); T_=[V((q*1.5*cos(a),q*squash*sin(a),0)) for a in [2*pi*u/20 for u in range(20)]]; sweep(T_,ring2(q*.30,8),m,R,'link',up=V((0,0,1)),close=True,bevel=0,angle=80).matrix_local=M.Translation(p)@rot
def blade(P,t,m,edge=None,e=.07,sharp=9,y=0):
    """A ground blade: the flat in one metal, the edge in another, both sides"""
    O=swept(P,sharp)
    for s in(1,-1): blade_(O,t,m,edge or steel,e,s,y)
def ground(O,d):
    """The outline moved inwards by d, but never past the middle, so that points stay points"""
    n=len(O); P=[V(p) for p in O]; ar=sum(P[i].x*P[(i+1)%n].y-P[(i+1)%n].x*P[i].y for i in range(n)); s=1 if ar>0 else -1; out=[]
    for i in range(n):
        a,b,c=P[i-1],P[i],P[(i+1)%n]; e=(b-a).normalized(); f=(c-b).normalized(); k=V((-e.y-f.y,e.x+f.x))*s
        if k.length<1e-5: k=V((-e.y,e.x))*s
        k.normalize(); far=9
        for j in range(n):
            if j in(i,(i-1)%n): continue
            u,w=P[j],P[(j+1)%n]; g=w-u; den=k.x*g.y-k.y*g.x
            if abs(den)<1e-9: continue
            t=((u.x-b.x)*g.y-(u.y-b.y)*g.x)/den; r_=((u.x-b.x)*k.y-(u.y-b.y)*k.x)/den
            if t>1e-4 and -1e-6<=r_<=1.000001: far=min(far,t)
        mit=1/max(.5,abs(k.dot(V((-e.y,e.x))*s))); out.append((b+k*min(d*mit,far*.46),min(1,far*.46/max(1e-6,d*mit))))
    return out
def blade_(O,t,m,edge,e,s,y):
    bm=bmesh.new(); n=len(O); G=[]
    for d,h in((0,.002),(e*.5,t*.62),(e,t),(e+.014,t+.008)): G.append([bm.verts.new((p.x,-(h*(.25+.75*k) if d else h)*s+y,p.y)) for p,k in ground(O,d)] if d else [bm.verts.new((p[0],-h*s+y,p[1])) for p in O])
    for i in range(len(G)-1):
        for j in range(n): f=bm.faces.new((G[i][j],G[i][(j+1)%n],G[i+1][(j+1)%n],G[i+1][j])); f.material_index=0 if i<2 else 1
    f=bm.faces.new(G[-1]); f.material_index=1; bmesh.ops.triangulate(bm,faces=[f]); return put('blade',bm,[edge,m],R,bevel=0,angle=28)
def shaft(z0,z1,q,m,n=16,name='shaft'): return turned([(q,z0),(q,z1)],m,R,n,name,bevel=.004)
def wrap(z0,z1,q,m,w=.055,turns=None):
    k=turns or abs(z1-z0)/(w*1.55); N=int(k*30); P=[V((cos(t*2*pi*k)*q,sin(t*2*pi*k)*q,z0+(z1-z0)*t)) for t in [i/N for i in range(N+1)]]; return sweep(P,[(x*.40,y) for x,y in ring2(w,10)],m,R,'wrap',up=V((0,0,1)),bevel=0,angle=80)
def cap_(z,q,m,h=.07,out=1.3,n=28): return turned([(q*.98,z-h),(q*(out*.93),z-h*.8),(q*out,z-h*.35),(q*out,z+h*.35),(q*(out*.93),z+h*.8),(q*.98,z+h)],m,R,n,'cap',bevel=.005)
front=lambda y:(lambda x,z:(V((x,y,z)),V((0,-1,0))))
gem=lambda n,c,p=.12,ro=.05: crystal(n,c,p,ro)
def cabochon(S,x,z,h,q,m,set_=None):
    disc(S,x,z,h,q,set_ or trim); p,nn=S(x,z); return turned([(q*.74,0),(q*.70,q*.22),(q*.52,q*.44),(q*.26,q*.56),(.002,q*.6)],m,R,28,'stone',mw=M.Translation(p+nn*(h+q*.34))@nn.to_track_quat('Z','Y').to_matrix().to_4x4(),bevel=0,angle=80)
# ------------------------------------------------ the sign of each boss, raised on any body
def circ(x,z,q,n=20): return [(x+q*cos(2*pi*i/n),z+q*sin(2*pi*i/n)) for i in range(n)]
def mark(name,S,x,z,s,h,m,tr,dark=None):
    dark=dark or black; pt=lambda P:[(x+p[0]*s,z+p[1]*s)+tuple(p[2:]) for p in P]; w=.030*max(.7,s*1.6)*1.0
    def pl(P,mm=m,hh=0,t=.035,trim_=tr,sh=7): plated(pt(P),mm,R,S,h+hh,t,trim_,w*.55,groove=False,puff=.02*min(1,s),sharp=sh)
    def ln(P,k=1,mm=tr,n=6): roll(pt([(p.x,p.z) for p in curve([(a,0,b) for a,b in P],n)]) if len(P)>2 else pt([(P[0][0]+(P[1][0]-P[0][0])*i/6,P[0][1]+(P[1][1]-P[0][1])*i/6) for i in range(7)]),S,h+.052+.012*min(1,s),w*k,mm,R,'sign',close=False)
    if name=='gate':
        pl([(-.75,-.9,X),(.75,-.9,X),(.75,.25,X),(.45,.80),(0,1.0),(-.45,.80),(-.75,.25,X)],dark)
        for a in(-.42,0,.42): ln([(a,-.85),(a,.80 if a else .92)],.8)
        for b in(-.45,.12): ln([(-.70,b),(.70,b)],.8)
    if name=='paw':
        pl([(0,.05),(.42,-.22),(.52,-.62),(.22,-.80),(0,-.70),(-.22,-.80),(-.52,-.62),(-.42,-.22)])
        for a,b,q in((-.62,.12,.20),(-.24,.52,.23),(.24,.52,.23),(.62,.12,.20)): pl([(a,b-q*1.2),(a+q*.8,b),(a,b+q*1.4),(a-q*.8,b)])
    if name=='rock':
        for P in([(-.1,1,X),(.35,.35,X),(.05,-.95,X),(-.40,-.1,X)],[(.42,.42,X),(.85,.05,X),(.5,-.7,X),(.18,-.55,X)],[(-.28,.55,X),(-.5,-.15,X),(-.2,-.8,X),(-.62,-.62,X),(-.85,.1,X)]): pl(P,sh=3)
    if name=='leaf':
        pl([(0,-1,X),(.42,-.45),(.62,.10),(.35,.62),(0,1.05,X),(-.35,.62),(-.62,.10),(-.42,-.45)]); ln([(0,-1.25),(0,0),(0,.85)],.9)
        for b in(-.45,-.05,.32): ln([(0,b),(.25,b+.18),(.42,b+.42)],.6); ln([(0,b),(-.25,b+.18),(-.42,b+.42)],.6)
    if name=='sun':
        for k in range(12): a=2*pi*k/12; l=1.0 if k%2==0 else .72; d=.13; pl([(.40*cos(a-d*1.9),.40*sin(a-d*1.9),X),(l*cos(a),l*sin(a),X),(.40*cos(a+d*1.9),.40*sin(a+d*1.9),X)],trim_=None,sh=3)
        pl(circ(0,0,.42),m,.02)
    if name=='wave':
        for b in(-.55,-.05,.45): ln([(-.9,b-.1),(-.55,b+.22),(-.2,b),(.15,b-.12),(.5,b+.22),(.9,b)],1.2,m)
    if name=='anchor':
        ln([(0,.55),(0,-.85)],1.6); ln([(-.36,.32),(.36,.32)],1.2); ln([(-.72,-.30),(-.50,-.72),(0,-.92),(.50,-.72),(.72,-.30)],1.6); ln([(p[0],p[1]) for p in circ(0,.75,.18,12)]+[(.18,.75)],1,n=2)
        for q in(1,-1): pl([(q*.72,-.08,X),(q*.90,-.42,X),(q*.52,-.40,X)][::q],trim_=None,sh=3)
    if name=='bull':
        pl([(0,-.95),(.26,-.80),(.24,-.30),(.42,.15,X),(.85,.25),(1.0,.75,X),(.72,.50),(.30,.52),(0,.45),(-.30,.52),(-.72,.50),(-1.0,.75,X),(-.85,.25),(-.42,.15,X),(-.24,-.30),(-.26,-.80)])
        for q in(1,-1): stud(S,x+q*.17*s,z+.08*s,h+.05,.06*s,dark)
    if name=='bell':
        pl([(-.72,-.62,X),(.72,-.62,X),(.52,-.32),(.44,.25),(.22,.62),(0,.70),(-.22,.62),(-.44,.25),(-.52,-.32)]); ln([(-.50,-.28),(0,-.34),(.50,-.28)],.8); stud(S,x,z-.72*s,h+.02,.14*s,tr); ln([(p[0],p[1]) for p in circ(0,.86,.13,10)]+[(.13,.86)],.8,n=2)
    if name=='star':
        P=[]; 
        for k in range(8): a=pi/2+2*pi*k/8; l=(1,.24)[k%2] if k%4!=2 else .72; P.append((l*cos(a),l*sin(a),X))
        pl(P,sh=3); stud(S,x,z,h+.06,.12*s,tr)
    if name=='crown':
        pl([(-.72,-.55,X),(.72,-.55,X),(.92,.42,X),(.42,.02,X),(0,.80,X),(-.42,.02,X),(-.92,.42,X)],sh=3); ln([(-.66,-.30),(.66,-.30)],.8)
        for a,b in((-.92,.50),(0,.90),(.92,.50)): stud(S,x+a*s,z+b*s,h+.03,.10*s,tr)
    if name=='flame': pl([(0,-.9),(-.45,-.72),(-.62,-.15),(-.50,.30,X),(-.28,.05),(-.22,.50),(.10,1.0,X),(.15,.50),(.33,.25),(.45,.55,X),(.62,-.10),(.46,-.70)])
    if name=='flake':
        for k in range(6):
            a=pi/2+pi*k/3; c_=lambda l,o=0:(l*cos(a)-o*sin(a),l*sin(a)+o*cos(a)); ln([(0,0),c_(1)],1); 
            for l in(.45,.70): ln([c_(l),c_(l+.22,.22)],.75); ln([c_(l),c_(l+.22,-.22)],.75)
        stud(S,x,z,h+.02,.14*s,m)
    if name=='skull':
        pl([(-.32,-.85,X),(.32,-.85,X),(.36,-.42),(.62,-.20),(.70,.30),(.45,.78),(0,.95),(-.45,.78),(-.70,.30),(-.62,-.20),(-.36,-.42)],trim_=None,t=.07)
        for q in(1,-1): pl(circ(q*.29,.08,.19,12),dark,.075,.012,None)
        pl([(-.09,-.32,X),(.09,-.32,X),(0,-.10,X)],dark,.075,.012,None,3)
        for a in(-.16,0,.16): ln([(a,-.80),(a,-.55)],.45,dark)
    if name=='bolt': pl([(.25,1.0,X),(-.50,-.05,X),(-.05,-.02,X),(-.28,-1.0,X),(.52,.18,X),(.06,.16,X)],sh=3)
# ------------------------------------------------ bodies
def shell(C,q,s_):
    """A dome over a shoulder. x: angle over the arm, z: from back to front"""
    def pos(x,z): return C+V((s_*q*1.02*cos(x)*cos(z),q*.98*sin(z),q*sin(x)*cos(z)))
    def f(x,z): p=pos(x,z); e=.01; n=(pos(x+e,z)-pos(x-e,z)).cross(pos(x,z+e)-pos(x,z-e)).normalized(); return p,(n if n.dot(p-C)>0 else -n)
    return f
def sleeve(C,down,m,l=.80,q0=.40,q1=.33,fold=.012,seed=0):
    qn=down.to_track_quat('Z','Y').to_matrix().to_4x4(); fo=crease(fold,2.2,5,seed)
    bm=bmesh.new(); G=[]
    for i in range(41):
        t=i/40; k=q0+(q1-q0)*t; G.append([bm.verts.new(M.Translation(C)@qn@V(((k+fo(a,t*l))*cos(a),(k+fo(a,t*l))*sin(a),-.1+t*(l+.1)))) for a in [2*pi*j/48 for j in range(48)]])
    for a,b in zip(G,G[1:]):
        for j in range(48): bm.faces.new((a[j],a[(j+1)%48],b[(j+1)%48],b[j]))
    bm.faces.new(G[-1]); put('sleeve',bm,m,R,bevel=0,angle=80); return M.Translation(C)@qn
def scales(C_,S,x0,x1,rows,z0,dz,n,m,m2,size=.095,h=.02,both=False):
    """Rows of scales on a body, lower rows first"""
    for i in range(rows):
        for k in range(n):
            x=x0+(x1-x0)*(k+.5+.5*(i%2))/n; z=z0+dz*i; p,nn=S(x,z); up=V((0,0,1)); s=up.cross(nn).normalized()*-1; u=nn.cross(s)*-1; u=(up-nn*up.dot(nn)).normalized(); s=u.cross(nn).normalized(); mw=M((( s.x,-nn.x,u.x,p.x),(s.y,-nn.y,u.y,p.y),(s.z,-nn.z,u.z,p.z),(0,0,0,1)))
            stack([(-size,.10*size/.095),(-size,-.04*size/.095),(-.6*size,-1.05*size),(0,-1.35*size),(.6*size,-1.05*size),(size,-.04*size/.095),(size,.10*size/.095)][::1],[(0,-.01),(0,.018),(.012,.028)],m if (k+i)%3 else m2,R,'scale',mw=mw@at(0,-h,0,rx=-7),bevel=.004)
WT=[(-1.6,.86),(-1.0,.78),(-.2,1.0),(.45,1.12),(.90,.94),(1.2,.46),(1.5,.38)]; QT=[(-1.6,.58),(-1.0,.52),(0,.68),(.45,.74),(.95,.54),(1.2,.40),(1.5,.36)]
def neck(x,z): a=x/.5; k=1+(z-1.0)*.42; return V((.53*k*sin(a),.05-.47*k*cos(a),z-.10-.17*cos(a)))
def upperbody(fold=None): t=body(WT,QT,fold); return t,surface(t)
def belt(S,z,m=None,buckle=None,sz=.22,tr=None,h=.05):
    band_(S,z-.11,z+.11,m or hide,h,.05); 
    for zz in(z-.085,z+.085):
        for i in range(44): x=-1.5+3*i/43; roll([(x-.022,zz),(x+.022,zz)],S,h+.053,.008,hide3,R,'stitch',close=False)
    if buckle:
        disc(S,0,z,h+.07,sz,trim2); roll(circ(0,z,sz*.94,40),S,h+.12,.02,trim,R); mark(buckle,S,0,z,sz*.55,h+.13,main,trim)
def skirtf(k0=.26,amp=.012,n=42):
    def f(x,z): k=1+(-1.3-z)*k0; return V((.92*k*sin(x),-.66*k*cos(x)-amp*sin(x*n)*max(0,min(1,(-1.4-z)*3)),z))
    return f
def shoulder(kind,s_,mk=None,sl=None,cuff=True):
    C=V((s_*1.03,.02,.62)); down=V((s_*.30,-.02,-1)).normalized(); mw=sleeve(C,down,sl or hide)
    def f_arm(x,z): return mw@V(((.385-.075*z)*sin(x),-(.385-.075*z)*cos(x),z)), (mw.to_3x3()@V((sin(x),-cos(x),0))).normalized()
    def lame(a0,a1,q,m,h=.03,tr=.020,rv=0,pf=.008,trm=None,wavy=0):
        a0,a1=rad(a0),rad(a1); y=1.33; low=[(a0+.10,-y,X),(a0-.03,-.7),(a0-.07,0),(a0-.03,.7),(a0+.10,y,X)] if not wavy else [(a0+.10,-y,X),(a0,-.9),(a0-.12*wavy,-.45,X),(a0+.02,-.22),(a0-.20*wavy,0,X),(a0+.02,.22),(a0-.12*wavy,.45,X),(a0,.9),(a0+.10,y,X)]
        plated(low+[(a1,y,X),(a1,0),(a1,-y,X)],m,R,shell(C,q,s_),h,.045,trm or trim,tr,rivets=rv,rm=trim,groove=False,puff=pf)
    T=shell(C,.545,s_); piv=V((0,-.545,0))
    if kind=='fan':
        lame(-46,-12,.450,main); lame(-24,12,.480,second); lame(0,40,.510,main); lame(30,132,.545,main,.03,.030,0,.012)
        scroll(1.05,-.72,.62,1.35,1,T,.092,main,R,.013,3); roll([(rad(84),-1.15+2.3*i/40) for i in range(41)],T,.095,.030,trim,R,close=False,taper=lambda t:.4+.6*sin(pi*t))
    if kind=='dome':   # one heavy cap, studded rim, the sign on it
        lame(-44,-8,.455,second); lame(-14,134,.545,main,.03,.036,16,.02)
        if mk: mark(mk,shell(C,.545,s_),.72,-.40,.30,.10,trim2,trim)
        roll([(rad(100),-1.1+2.2*i/40) for i in range(41)],T,.10,.022,trim2,R,close=False)
    if kind=='teeth':  # layered plates with torn lower edges
        lame(-50,-16,.45,second,wavy=1); lame(-28,10,.485,main,wavy=1); lame(-4,44,.52,second,wavy=1); lame(26,132,.555,main,.03,.026,0,.012,wavy=1)
    if kind=='horned':
        lame(-46,-10,.450,second); lame(-18,30,.49,main); lame(20,132,.54,main,.03,.03,0,.015)
        for a,y,l,q in((62,-.55,.62,.10),(48,0,.78,.12),(62,.5,.55,.09)): p,nn=shell(C,.56,s_)(rad(a),y); disc(shell(C,.56,s_),rad(a),y,.05,q*1.35,trim2); ringed([p,p+nn*l*.45,p+nn*l*.70+V((0,0,l*.35)),p+nn*l*.72+V((0,0,l*.85))],q,bone,8,.8)
    if kind=='planks':  # boards of wood held by iron straps
        for i in range(5): a=-1.05+.42*i; plated([(-.55,a,X),(2.2,a,X),(2.2,a+.37,X),(-.62,a+.37,X)],oak,R,shell(C,.50,s_),.03,.07,None,groove=False,puff=.01)
        for q in(-.15,.85): plated([(q,-1.2,X),(q+.24,-1.2,X),(q+.24,1.2,X),(q,1.2,X)],second,R,shell(C,.50,s_),.10,.045,trim,.016,groove=False,puff=0); [stud(shell(C,.50,s_),q+.12,-.84+.42*k,.155,.045,trim2) for k in range(5)]
    if kind=='rocks':
        lame(-46,-8,.450,second); q=random.Random(5)
        for i in range(17): a,y=rad(q.uniform(-10,125)),q.uniform(-1.0,.8); p,nn=shell(C,.50,s_)(a,y); rock(p+nn*.02,q.uniform(.17,.27),stone if i%4 else main,i+20,(1,1,.8))
    if kind=='fur':
        lame(-44,-6,.45,hide); q=random.Random(3); P=[shell(C,.47,s_)(rad(q.uniform(-22,140)),q.uniform(-1.3,1.3)) for _ in range(1500)]; tufts(P,furm,length=.34,w=.028,droop=.45,seed=4)
    if kind=='leaf':
        for a0,q,m in((-40,.45,second),(-8,.49,main),(28,.53,second)):
            for y in(-.95,-.45,.05,.55): plated([(rad(a0)-.05,y,X),(rad(a0+20),y-.27),(rad(a0+52),y-.22),(rad(a0+78),y,X),(rad(a0+52),y+.22),(rad(a0+20),y+.27)],m,R,shell(C,q,s_),.03,.035,trim,.012,groove=False,puff=.02); roll([(rad(a0+8+4*i),y) for i in range(16)],shell(C,q,s_),.085,.010,trim,R,close=False)
    if kind=='pads':   # stitched leather, three layers
        for a0,a1,q,m in((-46,-6,.44,hide2),(-22,34,.465,hide),(14,132,.485,hide2)):
            lame(a0,a1,q,m,.03,.0 or .012,0,.008,hide3)
            for k in range(22): y=-1.1+2.2*k/21; roll([(rad(a0)+.07,y-.022),(rad(a0)+.07,y+.022)],shell(C,q,s_),.085,.008,hide3,R,'stitch',close=False)
            for y in(-.75,0,.75): stud(shell(C,q,s_),rad(a0)+.20,y,.095,.040,trim2)
    if kind=='scaled':
        lame(-46,-14,.45,second)
        for i in range(6):
            for k in range(7): y=-1.15+2.3*(k+.5*(i%2))/6.5; p,nn=shell(C,.50,s_)(rad(-14+22*i),y); e=shell(C,.50,s_)(rad(-14+22*i)+.05,y)[0]; u=(e-p).normalized(); s=u.cross(nn).normalized(); mm=M(((s.x,-nn.x,u.x,p.x),(s.y,-nn.y,u.y,p.y),(s.z,-nn.z,u.z,p.z),(0,0,0,1))); stack([(-.12,.12),(-.12,-.05),(-.07,-.13),(0,-.17),(.07,-.13),(.12,-.05),(.12,.12)],[(0,-.02),(0,.03),(.014,.045)],main if (i+k)%3 else second,R,'scale',mw=mm@at(0,-.02,0,rx=-8),bevel=.005)
    if kind in('fan','horned','teeth','scaled','dome'): turned([(.15,-.04),(.15,.05),(.125,.085),(.09,.085),(.075,.05),(.055,.05),(.045,.09),(.002,.10)],trim2,R,32,'pivot',mw=M.Translation(C+piv)@at(rx=90),bevel=.006)
    if cuff: turned([(.33,.80),(.365,.82),(.365,.88),(.33,.91),(.29,.89)],trim2,R,40,'cuff',mw=mw,bevel=.006)
    return C,mw,f_arm
def collar(kind):
    N_=surface(neck)
    if kind=='feathers':
        for i in range(9): x=.30+i*.145; top=1.42+.30*sin(min(1,i/6)*pi/2); plated([(x-.10,.98,X),(x+.10,.98,X),(x+.135,1.2),(x+.12,top,X),(x-.02,top-.10),(x-.10,1.2)],main,R,N_,.03+.012*(i%2),.03,None,both=True,groove=False,puff=.02)
    if kind=='gorget':
        for z0,z1,h,m in((1.0,1.20,.05,second),(1.16,1.36,.03,main),(1.32,1.50,.01,second)): plated([(-1.56,z0,X),(-.6,z0-.03),(0,z0-.10,X),(.6,z0-.03),(1.56,z0,X),(1.56,z1,X),(.6,z1),(0,z1-.05),(-.6,z1),(-1.56,z1,X)],m,R,N_,h,.04,trim,.016,groove=False,puff=.01)
    if kind=='high':
        for s in(1,-1): plated([(s*.16,.98,X),(s*1.35,1.0,X),(s*1.42,1.66),(s*.95,1.80),(s*.42,1.62,X),(s*.30,1.25)][::s],main,R,N_,.04,.05,trim,.026,puff=.02)
    if kind=='fur': furry(N_,-1.45,1.45,1.0,1.38,1700,furm,length=.36,w=.028,droop=.35,seed=9)
    if kind=='cloth':
        for i in range(4): z=1.02+.10*i; roll([(-1.575+3.15*j/60,z+.03*sin(j*pi*.2+i)) for j in range(61)],N_,.02,.085-.008*i,cloth2,R,'scarf',close=False,flatk=.8)
    if kind=='ring':
        roll([(-1.5+3*j/60,1.05) for j in range(61)],N_,.05,.075,trim2,R,close=False)
        for j in range(15): stud(N_,-1.4+2.8*j/14,1.05,.115,.035,trim)
    if kind=='bones':
        for j in range(9): x=-1.3+2.6*j/8; p,nn=N_(x,1.0); L_=.42+.18*abs(j-4)/4; horn([p,p+nn*.20+V((0,0,.18)),p+nn*.18+V((0,0,L_)),p+nn*.04+V((0,0,L_+.18))],.075,bone,8,.6)
# ------------------------------------------------ armour for the chest
BR=[(.03,-.12,X),(.09,.40),(.17,.94,X),(.46,1.08),(.80,.99,X),(1.02,.70),(1.27,.30,X),(1.18,-.05),(.86,-.28),(.42,-.32)]
def plate(emb,tint,breast='swept',belly='chevron',sh='fan',col='feathers',sk='tassets',mk=None,extra=None,turn=(6,0,18),wide=5.5,buckle=True):
    P_,S=upperbody(); skin(P_,-LAP,LAP,-1.7,1.3,cloth)
    if belly=='chevron':
        for i in range(6): z=-1.12+.165*i; plated([(0,z-.17,X),(.42,z-.03),(1.0,z+.06),(1.75,z+.08,X),(1.75,z+.27,X),(1.0,z+.26),(.42,z+.17),(0,z+.05,X),(-.42,z+.17),(-1.0,z+.26),(-1.75,z+.27,X),(-1.75,z+.08,X),(-1.0,z+.06),(-.42,z-.03)],main if i%2 else second,R,S,.035-.004*i,.05,trim if i%2 else None,.013,groove=False,puff=.012)
    if belly=='bands':
        for i in range(4): z=-1.16+.25*i; band_(S,z,z+.28,(main,second)[i%2],.03+.006*i,.05,trim,.016,1.9); [stud(S,x,z+.13,.085+.006*i,.030,trim2) for x in(-1.3,-.75,.75,1.3)]
    if belly=='scales': scales(None,S,-1.7,1.7,7,-1.10,.155,15,main,second,.125,.03)
    if belly=='straps':
        skin(lambda x,z:S(x,z)[0]+S(x,z)[1]*.02,-LAP,LAP,-1.25,-.1,hide)
        for i in range(3): z=-1.0+.30*i; band_(S,z-.07,z+.07,hide2,.04,.04,None,x=1.9); disc(S,.0,z,.08,.10,trim2); plated([(-.16,z-.10,X),(.16,z-.10,X),(.16,z+.10,X),(-.16,z+.10,X)],trim2,R,S,.07,.03,trim,.012,groove=False,puff=0)
    plated([(1.0,-.18,X),(1.30,-.05),(1.9,.0,X),(1.9,.55,X),(1.35,.58),(1.12,.40)],second,R,S,.03,.055,trim,.018,rivets=8,rm=main,both=True)
    if breast=='swept':
        plated(BR,main,R,S,.085,.065,trim,.030,both=True,puff=.05); line(S,[(.20,.26),(.50,.12),(.84,.20),(1.10,.44)],.205,.018,main,True); line(S,[(.20,.12),(.52,-.04),(.88,.02),(1.14,.26)],.205,.018,main,True)
        for s in(1,-1): scroll(s*.34,.40,.44,.9 if s>0 else pi-.9,-s,S,.197,main,R,.012,3)
        plated([(0,-.66,X),(.10,-.30),(.09,.10),(.22,.36),(.15,.70),(.17,.98),(0,.90),(-.17,.98),(-.15,.70),(-.22,.36),(-.09,.10),(-.10,-.30)],trim2,R,S,.13,.06,trim,.020,puff=.02); mark(emb,S,0,.44,.15,.21,main,trim)
    if breast=='planks':   # door boards with iron straps
        for i in range(7): x=-1.19+.34*i; top=.74+.085*abs(i-3); lo=-.34+.05*abs(i-3); plated([(x,lo-.03*(i%2),X),(x+.325,lo+.02*(i%3),X),(x+.325,top,X),(x,top+.02*(i%2),X)],oak,R,S,.07,.085,None,groove=False,puff=.015)
        for z in(.50,-.10): plated([(-1.24,z-.09,X),(1.24,z-.09,X),(1.36,z,X),(1.24,z+.09,X),(-1.24,z+.09,X),(-1.36,z,X)],second,R,S,.165,.045,trim,.018,groove=False,puff=0); [stud(S,-1.02+.34*k,z,.215,.05,trim2) for k in range(7)]
    if breast=='round':
        plated([(-.95,-.24,X),(0,-.52,X),(.95,-.24,X),(1.26,.30),(1.02,.72),(.80,.99,X),(.42,.90),(0,.78),(-.42,.90),(-.80,.99,X),(-1.02,.72),(-1.26,.30)],main,R,S,.085,.065,trim,.034,rivets=22,rm=trim2,puff=.06)
    if breast=='ribs':     # bars of bone or metal round the chest
        plated([(-1.2,-.30,X),(0,-.55,X),(1.2,-.30,X),(1.25,.4),(.80,1.0,X),(0,.84),(-.80,1.0,X),(-1.25,.4)],second,R,S,.05,.05,trim,.022,puff=0)
        for s in(1,-1):
            for i in range(5): z=.74-.25*i; Q=[(p.x,p.z) for p in curve([(.10*s,0,z-.16),(.45*s,0,z+.02),(.85*s,0,z+.03),((1.22-.02*i)*s,0,z-.14)],12)]; roll(Q,S,.13,.075,bone,R,'rib',close=False,flatk=1,taper=lambda t:.75+.35*sin(pi*t)-.35*t)
        roll([(0,-.62+1.45*i/30) for i in range(31)],S,.13,.11,bone,R,'breastbone',close=False,taper=lambda t:.45+.65*t)
    if breast=='scales':
        plated([(-1.15,.42,X),(0,.22,X),(1.15,.42,X),(1.02,.72),(.80,1.0,X),(0,.82),(-.80,1.0,X),(-1.02,.72)],main,R,S,.12,.055,trim,.030,puff=.03,rivets=14,rm=trim2); scales(None,S,-1.5,1.5,5,-.34,.16,13,main,second,.128,.07)
    if breast=='split':    # an upper and a lower plate, crossing
        plated([(0,-.62,X),(.70,-.42),(1.20,-.10,X),(1.05,.22),(0,.18,X),(-1.05,.22),(-1.20,-.10,X),(-.70,-.42)],second,R,S,.075,.055,trim,.024,puff=.03)
        plated([(0,.02,X),(.55,.10),(1.26,.02,X),(1.16,.60),(.80,1.0,X),(.40,.94),(0,.80,X),(-.40,.94),(-.80,1.0,X),(-1.16,.60),(-1.26,.02,X),(-.55,.10)],main,R,S,.14,.060,trim,.030,puff=.04)
        line(S,[(0,.30),(.45,.38),(.95,.34)],.245,.018,main,True)
    if breast=='slabs':    # broken plates of stone or shell
        q=random.Random(12)
        for i,(x,z,a,b) in enumerate(((-.62,.62,.52,.34),(.55,.66,.58,.34),(-.98,.10,.30,.36),(-.30,.02,.40,.36),(.40,.0,.36,.38),(.98,.12,.30,.34),(-.45,-.52,.44,.22),(.42,-.54,.46,.22))): plated([(x+a*q.uniform(.85,1.05)*cos(t),z+b*q.uniform(.85,1.1)*sin(t)*1.05,X) for t in [2*pi*(k+q.uniform(-.2,.2))/7+.3 for k in range(7)]],globals().get('slate',main) if i%3==2 else main,R,S,.07+.02*(i%2),.10,None,groove=False,puff=.03,sharp=3)
    {'feathers':lambda:collar('feathers')}.get(col,lambda:collar(col))()
    N_=surface(neck)
    if col in('feathers','high'):
        for s in(1,-1): roll([(s*x,z) for x,z in [(.24+.012*i,1.0) for i in range(100)]],N_,.09,.032,trim,R,close=False)
    belt(S,-1.31,hide,emb if buckle else None,.23); K=surface(skirtf(.26,.012 if sk!='plates' else 0))
    if sk=='tassets':
        plated([(-.26,-1.38,X),(.26,-1.38,X),(.27,-2.05,X),(0,-2.32,X),(-.27,-2.05,X)],cloth2,R,K,.0,.03,trim,.016,groove=False,puff=0)
        for x0,x1,z,m,h in((.34,.80,-2.0,main,.04),(.74,1.30,-1.84,second,.01)): plated([(x0,-1.36,X),(x1,-1.36,X),(x1+.05,z+.25),(x1-.12,z+.02),((x0+x1)/2-.02,z-.14,X),(x0+.02,z+.10)],m,R,K,h,.05,trim,.020,both=True)
    if sk=='strips':
        for k in range(9): x=-1.36+.34*k; L_=-2.12+.05*abs(k-4)+(.05 if k%2 else 0); plated([(x-.15,-1.38,X),(x+.15,-1.38,X),(x+.16,L_,X),(x,L_-.10,X),(x-.16,L_,X)],hide if k%2 else hide2,R,K,.02+.02*(k%2),.045,None,groove=False,puff=.01); [stud(K,x,z,.09,.035,trim2) for z in(-1.62,-1.86)]; plated([(x-.13,L_-.0,X),(x,L_-.11,X),(x+.13,L_,X),(x+.13,L_+.10,X),(x-.13,L_+.10,X)],trim2,R,K,.07,.03,None,groove=False,puff=0)
    if sk=='plates':
        for i in range(3): z=-1.42-.22*i; plated([(-1.7,z-.24,X),(-.9,z-.30),(0,z-.20,X),(.9,z-.30),(1.7,z-.24,X),(1.7,z,X),(0,z+.03),(-1.7,z,X)],main if i%2 else second,R,K,.05-.012*i,.05,trim,.018,groove=False,puff=.01)
    if sk=='cloth':
        skin(skirtf(.42,.05,9),-1.9,1.9,-2.25,-1.36,cloth2,thick=.03,edge=lambda x:.10*sin(x*7)+.06*sin(x*17)); plated([(-.24,-1.38,X),(.24,-1.38,X),(.26,-2.0,X),(0,-2.22,X),(-.26,-2.0,X)],main,R,surface(skirtf(.42,0)),.07,.045,trim,.018)
    for s_ in(1,-1): shoulder(sh,s_,mk or emb)
    if extra: extra(S,K)
    studio(R,tint,turn=turn,wide=wide,aim=(0,0,-.32))
def strap(S,P,m,w=.085,h=.05,bk=None,st=True):
    """A leather strap over the body, with stitches and a buckle at bk (0 to 1)"""
    C=curve([(x,0,z) for x,z in P],8); n=len(C); A,B=[],[]
    for i,p in enumerate(C): d=(C[min(n-1,i+1)]-C[max(0,i-1)]).normalized(); A.append((p.x-d.z*w,p.z+d.x*w)); B.append((p.x+d.z*w,p.z-d.x*w))
    bm=bmesh.new(); f=lambda q,k:(lambda a:a[0]+a[1]*k)(S(*q)); G=[[bm.verts.new(v) for v in(f(a,h-.02),f(a,h+.035),f(((a[0]+b[0])/2,(a[1]+b[1])/2),h+.045),f(b,h+.035),f(b,h-.02))] for a,b in zip(A,B)]
    for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[(j+1)%5],b[(j+1)%5],b[j])) for j in range(5)]
    bm.faces.new(G[0]); bm.faces.new(G[-1]); put('strap',bm,m,R,bevel=.006)
    if st:
        for i in range(1,n-1,1):
            for e in(.72,-.72): x,z=C[i].x+(A[i][0]-C[i].x)*e,C[i].z+(A[i][1]-C[i].z)*e; x2,z2=C[i].x*.4+C[i+1].x*.6+(A[i][0]-C[i].x)*e,C[i].z*.4+C[i+1].z*.6+(A[i][1]-C[i].z)*e; roll([(x,z),(x2,z2)],S,h+.045,.008,hide3,R,'stitch',close=False)
    if bk is not None:
        i=int(bk*(n-1)); d=(C[min(n-1,i+1)]-C[max(0,i-1)]).normalized(); O=[(C[i].x+d.x*a-d.z*b,C[i].z+d.z*a+d.x*b) for a,b in((-.11,-w*1.35),(.11,-w*1.35),(.11,w*1.35),(-.11,w*1.35))]; roll(fine_(O),S,h+.06,.026,trim,R); roll([(C[i].x+d.x*a,C[i].z+d.z*a) for a in(-.12,0,.12)],S,h+.075,.018,trim2,R,close=False)
def fine_(P,k=6): return [(P[i][0]+(P[(i+1)%len(P)][0]-P[i][0])*j/k,P[i][1]+(P[(i+1)%len(P)][1]-P[i][1])*j/k) for i in range(len(P)) for j in range(k)]
def pouch(S,x,z,s=.17,m=None):
    plated([(x-s,z-s*.95),(x,z-s*1.15),(x+s,z-s*.95),(x+s*.95,z+s*.8,X),(x-s*.95,z+s*.8,X)],m or hide2,R,S,.06,.13,None,groove=False,puff=.05); plated([(x-s*1.05,z+s*.9,X),(x+s*1.05,z+s*.9,X),(x+s*1.0,z-s*.05),(x,z-s*.40),(x-s*1.0,z-s*.05)],hide,R,S,.16,.05,hide3,.010,groove=False,puff=.03); stud(S,x,z-s*.15,.23,.035,trim)
def jerkin(emb,tint,front_='lace',sh='pads',col='cloth',tail=-2.05,torn=.06,straps=1,quilt=False,pouches=1,extra=None,turn=(6,0,18),wide=5.5,sm=None,hood=False):
    """A coat of leather"""
    P_,S=upperbody(crease(.028,1.4,2.6,3)); skin(P_,-LAP,LAP,-1.45,1.25,hide)
    if tail: skin(skirtf(.36 if tail<-1.9 else .30,.045,6),-2.95,-.16,tail,-1.34,hide,thick=.045,edge=lambda x:torn*(sin(x*7)+.6*sin(x*19))); skin(skirtf(.36 if tail<-1.9 else .30,.045,6),.10,2.95,tail,-1.34,hide,thick=.045,edge=lambda x:torn*(sin(x*8+1)+.6*sin(x*21)))
    K=surface(skirtf(.36 if tail and tail<-1.9 else .30,.045,6))
    # yoke over the breast, seams, the flap in front
    plated([(.10,.30,X),(.60,.16),(1.35,.20,X),(1.12,.66),(.82,1.0,X),(.45,1.06),(.14,.92,X)],hide2,R,S,.02,.045,hide3,.012,both=True,groove=False,puff=.02)
    if quilt:
        for s in(1,-1):
            for i in range(5): line(S,[(s*.14,-.05-.27*i),(s*.9,-.20-.20*i),(s*1.7,-.05-.24*i)],.02,.020,hide2,k=.8)
            for i in range(4): line(S,[(s*(.35+.35*i),.12),(s*(.40+.33*i),-1.2)],.02,.016,hide2,k=.8)
    if front_=='lace':
        for s in(1,-1): plated([(s*.06,-1.24,X),(s*.24,-1.24,X),(s*.24,.86,X),(s*.10,.92,X)][::s],hide2,R,S,.04,.05,hide3,.012,groove=False,puff=0)
        for i in range(9): z=-1.08+.22*i; [stud(S,s*.17,z,.09,.035,trim) for s in(1,-1)]; roll([(-.17,z),(0,z+.10),(.17,z+.20)],S,.12,.018,cloth2,R,'lace',close=False); roll([(.17,z),(0,z+.10),(-.17,z+.20)],S,.13,.018,cloth2,R,'lace',close=False)
    if front_=='flap':   # wrapped over to one side, with toggles
        plated([(-.62,-1.24,X),(.42,-1.24,X),(.50,-.2),(.62,.55),(.30,1.0,X),(-.45,1.05),(-.70,.3)],hide,R,S,.05,.05,hide3,.018,puff=.02)
        for i in range(5): z=-.98+.40*i; x=.36+.05*i; roll([(x-.22,z+.02),(x-.06,z),(x+.12,z-.02)],S,.13,.026,hide2,R,'loop',close=False); p,nn=S(x+.10,z); horn([p+nn*.12+V((-.13,0,.02)),p+nn*.17,p+nn*.12+V((.13,0,-.02))],.045,bone,6,.25)
    if front_=='buckles':
        plated([(-.20,-1.24,X),(.20,-1.24,X),(.22,.86,X),(-.22,.86,X)],hide2,R,S,.03,.045,hide3,.012,groove=False,puff=0)
        for i in range(5): z=-1.0+.40*i; strap(S,[(-.52,z+.02),(0,z),(.52,z+.02)],hide,.062,.09,.62)
    if front_=='fur': furry(S,-.30,.30,-1.2,1.0,1500,furm,h=.0,length=.34,w=.026,droop=.62,seed=12)
    belt(S,-1.31,hide2,emb,.20)
    if straps: strap(S,[(-.92,.98),(-.35,.35),(.30,-.38),(1.15,-1.12)],hide2,.085,.10,.30)
    if straps>1: strap(S,[(.92,.98),(.35,.35),(-.30,-.38),(-1.15,-1.12)],hide2,.085,.14,.30)
    if pouches: pouch(K,.72,-1.62); 
    if pouches>1: pouch(K,1.12,-1.58,.14); pouch(K,-.70,-1.60,.15)
    collar(col)
    if hood:
        Hd=lambda x,z:V(((.62+.10*sin(z*3))*sin(x)*(1-.12*(z-1)),.18-(.56)*cos(x)*(1-.25*(z-1)),z-.10-.14*cos(x)+.02*NO.noise(V((x*2,z*4,3))))); skin(Hd,-1.75,1.75,.92,1.42,cloth2,thick=.05)
    for s_ in(1,-1):
        C,mw,f=shoulder(sh,s_,emb,sm or hide,cuff=False)
        strap(f,[(-2.8,.62),(-1.4,.60),(0,.62),(1.4,.60),(2.8,.62)],hide2,.06,.03,.5 if s_>0 else .5)
        turned([(.30,.78),(.352,.80),(.352,.86),(.30,.88)],hide2,R,40,'cuff',mw=mw,bevel=.01)
    if extra: extra(S,K)
    studio(R,tint,turn=turn,wide=wide,aim=(0,0,-.32))
def robe(emb,tint,mantle='cape',col='high',sl='bell',front_='panel',hem='trim',amp=.06,extra=None,turn=(5,0,18),wide=6.1,sash=True,pat='scroll'):
    """A robe that falls in folds"""
    W=[(-2.6,1.34),(-1.9,1.12),(-1.05,.72),(-.95,.70),(-.2,.90),(.45,1.04),(.90,.90),(1.2,.46),(1.5,.38)]; Q=[(-2.6,1.02),(-1.9,.80),(-1.05,.50),(-.95,.48),(0,.60),(.45,.66),(.95,.50),(1.2,.40),(1.5,.36)]
    f1=pleat(amp,11,-1.0,-2.3,2); f2=crease(.03,1.6,2.0,5); P_=body(W,Q,lambda a,z:f1(a,z)*(.35+.65*min(1,abs(a)*1.3))+f2(a,z)); S=surface(P_); skin(P_,-LAP,LAP,-2.6,1.25,cloth,150,110)
    hm=[-2.6,-2.32]
    if hem=='trim':
        bm_=lambda h:(lambda x,z:(lambda a:a[0]+a[1]*h)(S(x,z))); skin(bm_(.022),-LAP,LAP,-2.58,-2.30,cloth2,150,8,.02)
        for z in(-2.57,-2.31): roll([(-2.7+5.4*i/220,z) for i in range(221)],S,.04,.022,trim,R,close=False)
        for i in range(13): scroll(-2.0+.333*i,-2.52,.15,1.2,1,S,.045,trim,R,.012,0)
    if hem=='torn': pass
    if front_=='panel':
        F=[(-.30,-2.72,X),(0,-2.80),(.30,-2.72,X),(.24,-1.1),(.20,-.3),(.34,.80,X),(0,.62),(-.34,.80,X),(-.20,-.3),(-.24,-1.1)]; S2=surface(body(W,Q)); plated(F,cloth2,R,S2,.06,.035,trim,.024,puff=0,step=.1)
        mark(emb,S2,0,-1.75,.19,.11,trim2,trim); mark(emb,S2,0,.16,.15,.11,trim2,trim)
        for i in range(3): scroll(0,-2.62+.20*0,.34,pi/2+.6*(1 if i else -1),1 if i%2 else -1,S2,.10,trim,R,.011,1) if i<2 else None
    if front_=='wrap':
        plated([(-.50,.95,X),(-.66,.50),(-.30,-.45),(.20,-.95,X),(.42,-.95,X),(.02,-.35),(-.28,.30),(-.18,.90,X)],cloth2,R,S,.05,.04,trim,.018,groove=False,puff=.01); plated([(.50,.95,X),(.66,.50),(.30,-.45),(-.20,-.95,X),(-.42,-.95,X),(-.02,-.35),(.28,.30),(.18,.90,X)],cloth2,R,S,.09,.04,trim,.018,groove=False,puff=.01)
        S2=surface(body(W,Q)); 
        for s in(1,-1): plated([(s*.10,-1.0,X),(s*.42,-1.0,X),(s*.52,-2.35,X),(s*.32,-2.50),(s*.10,-2.38,X)][::s],cloth2,R,S2,.06+.02*(s>0),.035,trim,.020,groove=False,puff=0); mark(emb,S2,s*.30,-2.06,.13,.12,trim2,trim)
    if front_=='buttons':
        roll([(.02*sin(i*.2),-2.5+3.4*i/90) for i in range(91)],S,.02,.030,cloth2,R,close=False)
        for i in range(8): cabochon(S,0,-.85+.22*i,.03,.055,trim2,trim)
    if sash:
        for i in range(4): z=-1.10+.075*i; roll([(-2.6+5.2*j/80,z+.025*sin(j*.13+i)) for j in range(81)],S,.03,.062,cloth2,R,'sash',close=False,flatk=.75)
        disc(S,0,-.98,.10,.19,trim2); roll(circ(0,-.98,.18,40),S,.15,.018,trim,R); mark(emb,S,0,-.98,.10,.16,main,trim)
    for s_ in(1,-1):
        C=V((s_*.98,.02,.62)); down=V((s_*.50,-.12,-1)).normalized(); mw=M.Translation(C)@down.to_track_quat('Z','Y').to_matrix().to_4x4(); wid={'bell':((0,.34),(.5,.33),(1.0,.40),(1.62,.66)),'tight':((0,.34),(.6,.30),(1.2,.25),(1.62,.24)),'torn':((0,.34),(.5,.34),(1.0,.42),(1.5,.56))}[sl]; L_=1.62 if sl!='torn' else 1.45; fo=pleat(.045 if sl!='tight' else .0,7,.5,1.5,s_); fc=crease(.028,1.6,3.2,8+s_)
        ps=lambda x,t,k_=0:mw@V(((lerp(t,wid)+fo(x,t)+fc(x,t)+k_)*cos(x),(lerp(t,wid)+fo(x,t)+fc(x,t)+k_)*sin(x),t)); skin(lambda x,t:ps(x,t),0,2*pi,L_,-.1,cloth,90,50,.04,edge=(lambda x:-.12*abs(sin(x*4))-.07*abs(sin(x*9))) if sl=='torn' else None)
        if sl!='torn':
            Sa=surface(ps); skin(lambda x,t:ps(x,t,.02),0,2*pi,L_-.02,L_-.24,cloth2,90,6,.02)
            for t in(L_-.02,L_-.24): roll([(2*pi*i/90,t) for i in range(90)],lambda x,z:(ps(x,z,.035),(mw.to_3x3()@V((cos(x),sin(x),0)))),0,.020,trim,R)
        else: strap(lambda x,z:(ps(x,z,.0),mw.to_3x3()@V((cos(x),sin(x),0))),[(2*pi*i/12,.62) for i in range(13)],hide2,.05,.02,None,False)
    # what lies on the shoulders
    MT=surface(body([(-.6,1.34),(.0,1.34),(.55,1.26),(.80,1.05),(1.05,.62),(1.25,.44)],[(-.6,.82),(.0,.80),(.55,.76),(.95,.56),(1.05,.50),(1.25,.40)],crease(.022,2.2,2,4))); mp=lambda x,z:MT(x,z)[0]
    if mantle=='cape':
        low=lambda x:.10*cos(x*1.0)-.10; skin(mp,-LAP,LAP,.12,1.10,cloth2,130,40,.04,edge=lambda x:.16*(1-abs(sin(x*2.1)))-.05)
        roll([(x,.13+.16*(1-abs(sin(x*2.1)))-.05) for x in [-2.7+5.4*i/260 for i in range(261)]],MT,.02,.028,trim,R,close=False)
        for s in(1,-1): scroll(s*.42,.50,.42,.5 if s>0 else pi-.5,s,MT,.03,trim,R,.015,3); scroll(s*1.05,.44,.36,.9 if s>0 else pi-.9,s,MT,.03,trim,R,.013,2)
    if mantle=='layers':
        for i in range(3):
            z0=-.02+.27*i
            for k in range(11): x=-2.4+.48*k+.24*(i%2); plated([(x-.25,z0+.42,X),(x-.25,z0+.05),(x,z0-.10,X),(x+.25,z0+.05),(x+.25,z0+.42,X)],(cloth2,cloth,cloth2)[i],R,MT,.03+.055*i+.016*(k%2),.035,trim,.013,groove=False,puff=.015)
    if mantle=='fur': furry(MT,-2.6,2.6,.28,1.05,3600,furm,length=.40,w=.030,droop=.55,seed=6)
    if mantle=='plates':
        skin(mp,-LAP,LAP,.35,1.08,cloth2,110,30,.04)
        for s in(1,-1):
            for i,(q0,q1,z) in enumerate(((.95,2.05,.02),(1.0,1.95,.30),(1.05,1.85,.56))): plated([(s*q0,z+.10,X),(s*(q0+q1)/2,z-.12,X),(s*q1,z+.10,X),(s*(q1-.05),z+.42,X),(s*(q0+.05),z+.42,X)][::s],(second,main,main)[i],R,MT,.05+.03*i,.045,trim,.020,puff=.02)
    if mantle=='rags':
        q=random.Random(3)
        for i in range(26): x=q.uniform(-2.5,2.5); w=q.uniform(.10,.20); z=q.uniform(-.55,-.05); plated([(x-w,.95+.0*i,X),(x+w,.95,X),(x+w*1.1,z+.2),(x+w*.4,z+.04,X),(x+w*.1,z+.16,X),(x-w*.5,z,X),(x-w*1.1,z+.3)],(cloth2,cloth,hide2)[i%3],R,MT,.02+.012*(i%5),.02,None,groove=False,puff=.01)
    if col!='none': collar(col)
    if extra: extra(S,MT)
    studio(R,tint,turn=turn,wide=wide,aim=(0,0,-.70))
# ------------------------------------------------ armour for the legs
def leg(s,ang=16,q=1.):
    """One leg: a body round its own axis, and one for the foot. Built at x=0, placed by the caller"""
    W=[(-2.0,.27),(-1.55,.27),(-.75,.41),(.0,.36),(.25,.37),(1.1,.50),(1.9,.57)]; Q=[(-2.0,.30),(-1.55,.29),(-.75,.42),(.0,.37),(.25,.39),(1.1,.52),(1.9,.58)]; W=[(a,b*q) for a,b in W]; Q=[(a,b*q) for a,b in Q]
    lean=lambda z:(0,.10*max(0,-.2-z)); f=lambda fo=None:body(W,Q,fo,lean)
    def foot(x,t): w=lerp(t,((0,.24),(.35,.31),(.75,.33),(1.05,.24),(1.24,.01))); h=lerp(t,((0,.52),(.35,.44),(.75,.27),(1.05,.19),(1.24,.02))); return V((w*sin(x),.42-t*1.12,-2.42+h*max(0,cos(x))**.8))
    return f,foot
def footplates(foot,m,m2,tr,sole=None,n=5,point=0,trk=.014):
    F=lambda x,z:(lambda a:(a[0],a[1] if a[1].z>0 or a[1].dot(a[0]-V((0,a[0].y,-2.42)))>0 else -a[1]))(surface(foot)(x,z))
    skin(foot,-pi/2,pi/2,0,1.24,sole or hide2,30,40)
    for i in range(n): t=.18+.21*(n-1-i); plated([(-1.45,t-.05,X),(0,t-.13),(1.45,t-.05,X),(1.45,t+.22,X),(0,t+.20+.0*point),(-1.45,t+.22,X)],m if i%2 else m2,R,F,.012+.008*i,.035,tr,trk,groove=False,puff=.01)
    bm=bmesh.new(); O=[(-.24,.44),(-.31,.05),(-.34,-.42),(-.26,-.76),(0,-.98),(.26,-.76),(.34,-.42),(.31,.05),(.24,.44)]; a=[bm.verts.new((p[0]*1.05,p[1],-2.52)) for p in O]; b=[bm.verts.new((p[0]*1.05,p[1],-2.40)) for p in O]; bm.faces.new(a); bm.faces.new(b); [bm.faces.new((a[j],a[(j+1)%9],b[(j+1)%9],b[j])) for j in range(9)]; put('sole',bm,hide2,R,bevel=.03); return F
def pair(fn,tint,turn=(8,0,24),wide=6.15,aim=(0,0,-.30),gap=.62,zz=0,fan=9):
    for s in(1,-1): grp(fn,at(s*gap,(-.12 if s<0 else .12),zz,rz=s*fan+0,ry=-s*3),s)
    studio(R,tint,turn=turn,wide=wide,aim=aim)
def greaves(emb,tint,shin='swept',knee='wings',thigh='lames',foot='plates',extra=None,**k):
    def one(s):
        f,ft=leg(s); P_=f(crease(.012,2,4,s)); S=surface(P_); skin(P_,-LAP,LAP,-2.2,1.9,cloth); F=footplates(ft,main,second,trim) if foot=='plates' else footplates(ft,hide,hide2,hide3)
        # calf: a shell behind, a plate in front
        plated([(-2.7,-2.02,X),(2.7,-2.02,X),(2.7,-.40),(1.6,-.12),(0,-.30),(-1.6,-.12),(-2.7,-.40)],second,R,S,.0,.045,trim,.016,groove=False,puff=.01)
        if shin=='swept':
            plated([(0,-2.12,X),(.62,-1.92),(.98,-1.2),(1.12,-.55),(.70,-.18,X),(0,-.42,X),(-.70,-.18,X),(-1.12,-.55),(-.98,-1.2),(-.62,-1.92)],main,R,S,.06,.055,trim,.026,puff=.04); roll([(0,-2.02+1.5*i/40) for i in range(41)],S,.155,.032,trim2,R,close=False,taper=lambda t:.3+.8*sin(pi*t)); 
            for q in(1,-1): scroll(q*.28,-1.62,.44,pi/2-.2*q,-q,S,.155,main,R,.013,3)
        if shin=='planks':
            for i in range(4): x=-.86+.44*i; plated([(x,-2.0+.05*(i%2),X),(x+.42,-1.98,X),(x+.42,-.40+.06*(i%3),X),(x,-.36-.05*(i%2),X)],oak,R,S,.06,.08,None,groove=False,puff=.015)
            for z in(-1.72,-.72): plated([(-1.15,z-.10,X),(1.15,z-.10,X),(1.15,z+.10,X),(-1.15,z+.10,X)],second,R,S,.145,.045,trim,.016,groove=False,puff=0); [stud(S,-.88+.44*i,z,.20,.05,trim2) for i in range(5)]
        if shin=='bands':
            for i in range(5): z=-2.0+.33*i; plated([(-1.25,z+.02,X),(0,z-.10,X),(1.25,z+.02,X),(1.25,z+.36,X),(0,z+.28,X),(-1.25,z+.36,X)],main if i%2 else second,R,S,.05+.012*(4-i),.05,trim,.018,groove=False,puff=.02)
        if shin=='round': plated([(-.72,-2.0,X),(.72,-2.0,X),(1.08,-1.1),(1.0,-.35,X),(-1.0,-.35,X),(-1.08,-1.1)],main,R,S,.06,.06,trim,.030,rivets=18,rm=trim2,puff=.05); mark(emb,S,0,-1.05,.36,.18,trim2,trim)
        if shin=='bone':
            plated([(-.85,-2.0,X),(.85,-2.0,X),(1.0,-.35,X),(-1.0,-.35,X)],second,R,S,.04,.05,trim,.020,puff=0); 
            for i in range(5): z=-1.80+.30*i; roll([(-.80+1.6*j/20,z+.10*cos((j/10-1)*pi/2)) for j in range(21)],S,.11,.085,bone,R,'bone',close=False,flatk=.9,taper=lambda t:1.15-.35*sin(pi*t))
        if shin=='slabs':
            q=random.Random(9+s)
            for i,(x,z,a,b) in enumerate(((0,-.62,.70,.32),(-.42,-1.10,.42,.30),(.42,-1.16,.44,.32),(0,-1.66,.62,.34))): plated([(x+a*q.uniform(.85,1.05)*cos(t),z+b*q.uniform(.85,1.05)*sin(t),X) for t in [2*pi*(k+q.uniform(-.2,.2))/7 for k in range(7)]],main if i%2 else globals().get('slate',second),R,S,.06+.02*(i%2),.10,None,groove=False,puff=.03,sharp=3)
        if shin=='scales': scales(None,S,-1.35,1.35,9,-1.96,.18,9,main,second,.15,.04)
        # knee
        if knee=='wings':
            plated([(0,-.48,X),(.55,-.22),(.72,.16),(.35,.44),(0,.66,X),(-.35,.44),(-.72,.16),(-.55,-.22)],main,R,S,.12,.07,trim,.028,puff=.09); mark(emb,S,0,.08,.20,.27,trim2,trim)
            for q in(1,-1): plated([(q*.70,-.20,X),(q*1.25,-.05),(q*1.75,.42,X),(q*1.15,.36),(q*.72,.30,X)][::q],second,R,S,.10,.05,trim,.018,groove=False,puff=.02)
        if knee=='cap': disc(S,0,.10,.10,.40,main,((1,-.1),(1,.12),(.9,.26),(.6,.40),(.25,.46),(.002,.47))); roll(circ(0,.10,.52,48),S,.10,.035,trim,R); [stud(S,.52*cos(a),.10+.52*sin(a),.13,.04,trim2) for a in [2*pi*i/10 for i in range(10)]]; mark(emb,(lambda a:(lambda x,z:(a[0]+V((x,0,z-.10))*.98+a[1]*(.10+.40*lerp(math.hypot(x,z-.1)/.40,((0,.47),(.25,.46),(.6,.40),(.9,.26),(1,.12)))),(a[1]*1.6+V((x,0,z-.1))*1.2).normalized())))(S(0,.10)),0,.10,.24,.0,trim2,trim)
        if knee=='spike': plated([(0,-.42,X),(.60,-.10),(.62,.34),(0,.58,X),(-.62,.34),(-.60,-.10)],main,R,S,.11,.07,trim,.026,puff=.06); p,nn=S(0,.10); ringed([p+nn*.14,p+nn*.40+V((0,0,.05)),p+nn*.56+V((0,0,.28))],.16,bone,8,.8); [horn([S(q*.42,.12)[0]+S(q*.42,.12)[1]*.14,S(q*.42,.12)[0]+S(q*.42,.12)[1]*.40+V((0,0,.18))],.08,bone) for q in(1,-1)]
        if knee=='rock': [rock(S(x,z)[0]+S(x,z)[1]*.13,q,stone,i+3) for i,(x,z,q) in enumerate(((0,.10,.36),(.42,.20,.22),(-.40,.0,.24),(.10,-.28,.20)))]
        if knee=='layers':
            for i in range(3): z=-.22+.22*i; plated([(-1.0,z,X),(0,z-.20,X),(1.0,z,X),(.95,z+.28,X),(0,z+.24),(-.95,z+.28,X)],(second,main,main)[i],R,S,.10+.03*(i%2)+.02*i,.055,trim,.022,groove=False,puff=.04)
        if thigh=='lames':
            for i in range(4): z=.56+.30*i; plated([(-1.35,z,X),(0,z-.14,X),(1.35,z,X),(1.40,z+.36,X),(0,z+.26),(-1.40,z+.36,X)],main if i%2 else second,R,S,.03+.012*i,.05,trim,.018,groove=False,puff=.015)
        if thigh=='plate': plated([(0,.58,X),(.80,.78),(1.30,1.10,X),(1.35,1.80,X),(0,1.72),(-1.35,1.80,X),(-1.30,1.10,X),(-.80,.78)],main,R,S,.05,.06,trim,.026,puff=.04); [scroll(q*.30,1.05,.46,.9 if q>0 else pi-.9,q,S,.14,main,R,.013,2) for q in(1,-1)]
        if thigh=='hide': strap(S,[(-2.6,.80),(0,.76),(2.6,.80)],hide2,.09,.03,.5); strap(S,[(-2.6,1.35),(0,1.31),(2.6,1.35)],hide2,.09,.03,.5); plated([(-.80,.92,X),(.80,.92,X),(.86,1.24,X),(-.86,1.24,X)],main,R,S,.04,.05,trim,.018,puff=.02)
        if thigh=='chain': scales(None,S,-2.0,2.0,7,.68,.17,14,second,main,.12,.02)
        roll([(-2.8+5.6*i/60,1.86) for i in range(61)],S,.03,.05,hide2,R,close=False)
        if extra: extra(S,s)
    pair(one,tint,**k)
def trousers(emb,tint,knee='patch',boot=True,wraps=2,side='lace',fringe=False,fur=False,extra=None,torn=False,wide=6.3,turn=(6,0,20)):
    """Leather for the legs, with a belt and boots"""
    H=body([(1.0,1.02),(1.5,1.0),(2.05,.86),(2.3,.88)],[(1.0,.66),(1.5,.64),(2.05,.56),(2.3,.58)],crease(.03,2,3,2)); SH=surface(H); skin(H,-LAP,LAP,1.02,2.12,hide)
    strapS=SH; band_(SH,2.0,2.22,hide2,.02,.05,hide3,.010); disc(SH,0,2.11,.06,.18,trim2); roll(circ(0,2.11,.17,40),SH,.11,.018,trim,R); mark(emb,SH,0,2.11,.095,.12,main,trim)
    for i in range(6): x=-1.25+.5*i; plated([(x-.035,1.94,X),(x+.035,1.94,X),(x+.035,2.28,X),(x-.035,2.28,X)],hide,R,SH,.09,.03,None,groove=False,puff=0)
    line(SH,[(0,1.96),(.03,1.5),(0,1.10)],.02,.02,hide2,k=.8)
    def one(s):
        f,ft=leg(s,q=1.0); P_=f(crease(.040,1.8,3.0,3+s)); S0=surface(f()); S=lambda x,z:(lambda a:(a[0]+a[1]*.022,a[1]))(S0(x,z)); skin(P_,-LAP,LAP,-1.3 if boot else -2.05,1.9,hide)
        if side=='lace':
            for i in range(9): z=.35+.16*i; x=s*1.42; roll([(x-.14,z),(x,z+.07),(x+.14,z+.14)],S,.03,.018,cloth2,R,close=False); roll([(x+.14,z),(x,z+.07),(x-.14,z+.14)],S,.035,.018,cloth2,R,close=False); [stud(S,x+q*.15,z,.02,.03,trim) for q in(1,-1)]
        if side=='studs': [stud(S,s*1.35,.30+.17*i,.02,.05,trim2) for i in range(9)]
        if side=='panel': plated([(s*.85,.30,X),(s*1.75,.30,X),(s*1.70,1.75,X),(s*.95,1.75,X)][::s],hide2,R,S,.02,.045,hide3,.014,groove=False,puff=.02); mark(emb,S,s*1.3,1.05,.24,.07,trim2,trim)
        if knee=='patch': plated([(-.62,-.30),(0,-.42),(.62,-.30),(.66,.42),(0,.56),(-.66,.42)],hide2,R,S,.03,.05,hide3,.016,puff=.04)
        if knee=='metal': plated([(0,-.42,X),(.55,-.18),(.62,.24),(0,.60,X),(-.62,.24),(-.55,-.18)],main,R,S,.07,.06,trim,.024,puff=.07); strap(S,[(-2.6,.10),(-1.3,.10),(-.6,.10)],hide2,.06,.03,None); strap(S,[(.6,.10),(1.3,.10),(2.6,.10)],hide2,.06,.03,None)
        if knee=='layers': [plated([(-.80,z,X),(0,z-.14),(.80,z,X),(.78,z+.26),(0,z+.30),(-.78,z+.26)],(hide2,hide3,hide2)[i],R,S,.03+.025*i,.05,hide3,.010,groove=False,puff=.03) for i,z in enumerate((-.42,-.16,.10))]
        if knee=='bone': [roll([(-.62+1.24*j/16,z+.08*cos((j/8-1)*pi/2)) for j in range(17)],S,.07,.075,bone,R,close=False) for z in(-.22,0,.22,.44)]
        if boot:
            Bf=body([(-2.2,.31),(-1.9,.31),(-1.2,.40),(-.62,.52),(-.45,.56)],[(-2.2,.34),(-1.9,.33),(-1.2,.41),(-.62,.52),(-.45,.56)],crease(.022,1.8,3.4,9+s),lambda z:(0,.10*max(0,-.2-z))); BS=surface(Bf); skin(Bf,-LAP,LAP,-2.3,-.45,hide2,thick=.05); footplates(ft,hide2,hide2,hide3,trk=.010,n=3)
            roll([(-2.8+5.6*i/60,-.46) for i in range(61)],BS,.0,.045,hide3,R,close=False)
            for i in range(wraps): z=-1.85+.50*i; strap(BS,[(-2.7,z),(-1.3,z+.03),(0,z),(1.3,z+.03),(2.7,z)],hide,.07,.03,.5+.12*s*(1 if i%2 else -1))
            if fur: furry(BS,-2.8,2.8,-.75,-.42,900,furm,length=.34,w=.026,droop=.5,seed=5+s)
        if fringe: [plated([(s*(1.2+.05*(i%2)),-.2+.13*i,X),(s*(1.2+.05*(i%2)),-.12+.13*i,X),(s*1.75,-.24+.13*i,X)][::s],hide3,R,S,.05,.02,None,groove=False,puff=0) for i in range(14)]
        if extra: extra(S,s)
    for s in(1,-1): grp(one,at(s*.50,(-.10 if s<0 else .10),0,rz=s*6,ry=-s*4),s)
    studio(R,tint,turn=turn,wide=wide,aim=(0,0,-.10))
def leggings(emb,tint,panel='long',skirt=True,wide_=1.25,bind='wraps',extra=None,torn=0,wide=6.3,turn=(6,0,20),amp=.07):
    """Cloth for the legs: wide trousers gathered at the ankle, a hip cloth, a panel"""
    H=body([(1.0,1.06),(1.5,1.0),(2.05,.82),(2.3,.84)],[(1.0,.70),(1.5,.66),(2.05,.54),(2.3,.56)],crease(.03,2,3,2)); SH=surface(H); skin(H,-LAP,LAP,1.02,2.12,cloth)
    for i in range(4): z=1.96+.07*i; roll([(-2.7+5.4*j/80,z+.02*sin(j*.17+2*i)) for j in range(81)],SH,.03,.06,cloth2,R,'sash',close=False,flatk=.75)
    def one(s):
        f,ft=leg(s); q=wide_; W=[(-2.05,.26),(-1.75,.29),(-1.45,.46*q),(-.6,.50*q),(.4,.48*q),(1.1,.52*q**.5),(1.9,.58)]; fo=pleat(amp,8,1.6,-.6,s*2); fc=crease(.035,1.7,2.4,7+s); P_=body(W,W,lambda a,z:fo(a,z)*max(0,min(1,(z+1.9)/.5))+fc(a,z)); S=surface(P_); skin(P_,-LAP,LAP,-2.05,1.9,cloth,130,90)
        skin(ft,-pi/2,pi/2,0,1.24,hide2,30,40); footplates(ft,hide2,hide2,hide3,trk=.010,n=2)
        A=surface(body([(-2.3,.30),(-1.5,.31)],[(-2.3,.33),(-1.5,.32)],None,lambda z:(0,.10*max(0,-.2-z))))
        if bind=='wraps':
            for i in range(7): z=-2.12+.095*i; roll([(-2.9+5.8*j/50,z+.05*sin(j*.12+i*1.7)) for j in range(51)],A,.05,.060,cloth2 if i%3 else hide3,R,'wrap',close=False,flatk=.6)
        if bind=='cuff':
            band_(A,-2.12,-1.55,main,.05,.05,trim,.024,2.8); mark(emb,A,0,-1.84,.20,.13,trim2,trim)
        if bind=='rings':
            for z in(-2.05,-1.88,-1.71): roll([(-2.9+5.8*j/50,z) for j in range(51)],A,.05,.065,trim,R,close=False)
        if extra: extra(S,s)
    for s in(1,-1): grp(one,at(s*.52,(-.10 if s<0 else .10),0,rz=s*6,ry=-s*4),s)
    def hang(x,z): k=(2.0-z); return V(((.86+.17*k)*sin(x/.95),-(.62+.18*k)*cos(x/.95)-.02*sin(x*9+z*2)*min(1,k)-.10*min(1,k),z))
    K=surface(hang)
    if skirt: 
        for s in(1,-1): skin(hang,s*.55 if s>0 else -2.9,2.9 if s>0 else -.55,.62,2.02,cloth2,70,40,.04,edge=lambda x:.22*sin(x*1.6+.4)+torn*(abs(sin(x*7))-.5)); roll([((.55+2.3*i/90)*s,.64+.22*sin((.55+2.3*i/90)*s*1.6+.4)) for i in range(91)],K,.02,.022,trim,R,close=False) if not torn else None
    if panel=='long':
        plated([(-.30,-.95,X),(0,-1.12,X),(.30,-.95,X),(.27,1.98,X),(-.27,1.98,X)],cloth2,R,K,.05,.035,trim,.024,puff=0); mark(emb,K,0,-.50,.20,.10,trim2,trim); mark(emb,K,0,1.10,.17,.10,trim2,trim)
        for q in(1,-1): scroll(q*.02,-.10,.40,pi/2-.5*q,q,K,.09,trim,R,.013,2)
    if panel=='double':
        for s in(1,-1): plated([(s*.03,-.30-.25*(s>0),X),(s*.34,-.45-.25*(s>0)),(s*.62,-.20-.25*(s>0),X),(s*.50,1.98,X),(s*.04,1.98,X)][::s],cloth2,R,K,.05+.03*(s>0),.035,trim,.022,puff=0,groove=False); mark(emb,K,s*.32,.10-.2*(s>0),.17,.11,trim2,trim)
    if panel=='torn':
        for i,(x,z) in enumerate(((-.42,-.2),(-.10,-.9),(.24,-.5),(.55,.1))): plated([(x-.17,1.98,X),(x+.17,1.98,X),(x+.19,z+.2),(x+.08,z,X),(x,z+.18,X),(x-.10,z-.1,X),(x-.19,z+.25)],(cloth2,cloth)[i%2],R,K,.04+.02*i,.025,None,groove=False,puff=.01)
    disc(SH,0,2.06,.12,.19,trim2); roll(circ(0,2.06,.18,40),SH,.17,.018,trim,R); mark(emb,SH,0,2.06,.10,.18,main,trim)
    studio(R,tint,turn=turn,wide=wide,aim=(0,0,-.10))
# ------------------------------------------------ rings
def hoop(wd=(.24,.46),th=(.10,.20),m=None,sq=.55,mid=None,p=2.2,n=168):
    """The band of a ring: thin below, wide and thick on top. Gives its surface: x along the ring, z across, -1 to 1. mid(a) bends it"""
    W=lambda a:wd[0]+(wd[1]-wd[0])*((1+sin(a))/2)**p; H=lambda a:th[0]+(th[1]-th[0])*((1+sin(a))/2)**2; c=mid or (lambda a:0)
    bm=bmesh.new(); G=[]; sec=[(cos(t),max(-sq,sin(t))) for t in [2*pi*i/28 for i in range(28)]]
    for i in range(n): a=2*pi*i/n; G.append([bm.verts.new(((1.18+y*H(a))*cos(a),x*W(a)+c(a),(1.18+y*H(a))*sin(a))) for x,y in sec])
    for i in range(n): [bm.faces.new((G[i][j],G[i][(j+1)%28],G[(i+1)%n][(j+1)%28],G[(i+1)%n][j])) for j in range(28)]
    put('band',bm,m or trim,R,bevel=0,angle=50)
    def f(x,z): q=1.18+H(x)*math.sqrt(max(0,1-min(1,z*z))); p_=V((q*cos(x),W(x)*z+c(x),q*sin(x))); k=p_-V((1.18*cos(x),c(x),1.18*sin(x))); return p_,V((k.x,k.y*.45,k.z)).normalized()
    return f
def edges(B,z=.80,w=.026,m=None,x0=0,x1=2*pi): [roll([(x0+(x1-x0)*i/180,q*z) for i in range(181 if x1-x0<6.2 else 180)],B,.004,w,m or trim,R,'edge',close=x1-x0>6.2) for q in(1,-1)]
def beads(B,z,n,q,m,x0=0,x1=2*pi): [stud(B,x0+(x1-x0)*(i+.5)/n,z,-.004,q,m) for i in range(n)]
def crown_(z,q,m,prof=((.52,-.34),(.62,-.18),(.84,-.02),(1,.06),(1,.18),(.93,.26),(.80,.26),(.76,.18)),n=40,b=.008): return turned([(q*a,z+.8*q*h) for a,h in prof],m,R,n,'seat',bevel=b)
up_=lambda h:(lambda x,z:(V((x,z,h)),V((0,0,1))))
def claws(z0,z1,q0,q1,n,m,w=.05,over=.10,ph=0): [horn_((q0*cos(a),q0*sin(a),z0),(q1*1.08*cos(a),q1*1.08*sin(a),(z0+z1)/2),(q1*cos(a),q1*sin(a),z1),(q1*(1-over*2.2)*cos(a),q1*(1-over*2.2)*sin(a),z1+over*.55),w,m) for a in [ph+2*pi*k/n for k in range(n)]]
def horn_(a,b,c,d,w,m): return sweep(curve([a,b,c,d],8),ring2(1,12),m,R,'claw',scale=lambda t:w*(1.15-.55*t),bevel=0,angle=80)
def cutgem(z,q,m,n=8,h=.55,top=.55,girdle=.12): return turned([(.02,z-q*.55),(q,z),(q,z+q*girdle),(q*.86,z+q*(girdle+h*.45)),(q*top,z+q*h)],m,R,n,'gem',bevel=.006,smooth=False)
def ringshot(tint,turn=(48,-10,26),wide=4.3,aim=(.08,0,.24)): studio(R,tint,turn=turn,wide=wide,aim=aim)
# ------------------------------------------------ weapons
def dome_(q=.30,w=1.5): return lambda x,z:(lambda k:(V((x,-q*(1-k),z)),V((x*q*1.6/w/w,-1,z*q*1.2/w/w)).normalized()))((x*x+z*z*.7)/(w*w))
def limb(P,s,m,w=(.36,.14),d=(.28,.12),n=16,sec=None,e=1.,grow=None):
    """One limb of a bow through points (x, z)"""
    C=curve([(x,0,z*s) for x,z in P],n); sweep(C,[(.5*cos(a),.5*sin(a)) for a in [2*pi*i/20 for i in range(20)]] if not sec else sec,m,R,'limb',scale=lambda t:((w[0]+(w[1]-w[0])*t**e)*(1+(grow(t) if grow else 0)),d[0]+(d[1]-d[0])*t**e),bevel=0,angle=70); return C
def bound(C,t,w,d,m,k=.07,tr=None):
    i=max(1,min(len(C)-2,int(t*(len(C)-1)))); v=(C[i+1]-C[i-1]).normalized(); c=C[i]; o=sweep([c-v*k,c-v*k*.8,c+v*k*.8,c+v*k],[(.5*cos(a),.5*sin(a)) for a in [2*pi*j/24 for j in range(24)]],m,R,'bound',scale=lambda q:(w*(1 if .2<q<.8 else .9),d*(1 if .2<q<.8 else .9)),bevel=.005)
    if tr: [sweep([c+v*k*u-v*.012,c+v*k*u+v*.012],[(.5*cos(a),.5*sin(a)) for a in [2*pi*j/24 for j in range(24)]],tr,R,'edge',scale=lambda q:(w*1.10,d*1.10),bevel=.004) for u in(1,-1)]
    return c,v
def string_(x,z,m=None,q=.016): sweep([(x,0,-z),(x,0,z)],ring2(q,8),m or bone,R,'string',bevel=0)
def grip_(z,q,m,x=0,w=.06): sweep([(x,0,a) for a in(-z*1.1,0,z*1.1)],ring2(q*.96,20),black,R,'core',bevel=0); grp(lambda:wrap(-z,z,q,m,w),at(x))
def bowshot(tint,wide=5.75,aim=(0,0,-.02),turn=(5,40,-20)): studio(R,tint,turn=turn,wide=wide,aim=aim)
def haft(z0,z1,q,m,bands=(),wraps=(),tr=None,wm=None,n=18): 
    shaft(z0,z1,q,m,n); [cap_(z,q,tr or trim2) for z in bands]; [wrap(a,b,q*1.03,wm or hide,q*.40) for a,b in wraps]
def hilt(z,l,q,m=None,pom=None,tr=None): shaft(z-l,z,q,black); wrap(z-l+.05,z-.05,q*1.05,m or hide,q*.55); cap_(z-l,q*1.2,tr or trim2,.09,1.35)
def two(fn,a=36,x=.10,y=.24,z=-.10): grp(fn,at(x,y,z,ry=-a)); grp(fn,at(-x,-y,z,ry=a)@M.Scale(-1,4,(1,0,0)))
def blocks(L_,m,name='block',bevel=.02):
    """Sections (x, depth, height, corner) along X"""
    bm=bmesh.new(); G=[[bm.verts.new((x,p[0],p[1])) for p in cutbox(w,h,c)] for x,w,h,c in L_]
    for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[(j+1)%8],b[(j+1)%8],b[j])) for j in range(8)]
    bm.faces.new(G[0]); bm.faces.new(G[-1]); return put(name,bm,m,R,bevel=bevel)
def lamp_(x,y,z,e,c): l=D.lights.new('lamp_','POINT'); l.energy=e; l.color=lin(c)[:3]; l.shadow_soft_size=.1; o=D.objects.new('lamp_',l); bpy.context.scene.collection.objects.link(o); o.parent=R; o.location=(x,y,z); o.visible_camera=o.visible_transmission=o.visible_glossy=False
def wolf(S,x,z,s,h,m,tr,eye):
    """A wolf's head from the front, of laid plates"""
    pt=lambda P,q=1:[(x+q*p[0]*s,z+p[1]*s)+tuple(p[2:]) for p in P][::q]
    for q in(1,-1):
        plated(pt([(.12,.50,X),(.42,.55),(.72,1.20,X),(.80,.55),(.70,.15),(.95,-.12,X),(.62,-.20),(.66,-.48,X),(.36,-.50),(.12,-.75,X)],q),m,R,S,h,.06,tr,.022*s+.006,puff=.05,groove=False)
        plated(pt([(.46,.62,X),(.70,1.02,X),(.72,.60),(.62,.42)],q),black,R,S,h+.07,.02,None,groove=False,puff=0)
        plated(pt([(.10,.52,X),(.26,.30),(.22,-.10),(.30,-.55),(.16,-.80,X),(.0,-.86),(.0,.62)],q),second,R,S,h+.10,.08,tr,.018*s+.004,puff=.07,groove=False)
        plated(pt([(.28,.14,X),(.42,.26),(.60,.30,X),(.46,.12)],q),eye,R,S,h+.12,.03,black,.014,puff=.01,groove=False)
        line(S,[(x+q*a*s,z+b*s) for a,b in((.24,.34),(.44,.40),(.68,.44))],h+.15,.05*s,m)
    plated(pt([(-.15,-.62),(-.20,-.80),(0,-.96),(.20,-.80),(.15,-.62),(0,-.56)]),black,R,S,h+.22,.06,None,groove=False,puff=.05)
def onto(p,d,turn=0): return M.Translation(V(p))@V(d).normalized().to_track_quat('Z','Y').to_matrix().to_4x4()@M.Rotation(rad(turn),4,'Z')
def leaf_(p,d,l,m,turn=0,w=.36,tr=None,curl=.25,vein=None):
    """A thin leaf from p along d, curled and folded along its middle, with its veins"""
    q=random.Random(int(abs(p[0]*991+p[2]*777+l*555))); c2=q.uniform(-.5,.5); W=lambda t:w*l*sin(pi*min(1,t)**.80)**.9*(1+.05*sin(t*40))
    f=lambda u,t:V((u*W(t)+c2*.3*l*t*t,-.35*abs(u)*W(t)+curl*l*t*t+.05*l*sin(t*7+u*3),t*l)); T=onto(p,d,turn); bm=bmesh.new(); G=[[bm.verts.new(f(-1+2*j/10,max(.004,min(.996,i/22)))) for j in range(11)] for i in range(23)]
    for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[j+1],b[j+1],b[j])) for j in range(10)]
    o=put('leaf',bm,m,R,bevel=0,angle=80); o.matrix_local=T; k=o.modifiers.new('s','SOLIDIFY'); k.thickness=.022*l; k.offset=0; F=lambda u,t:(f(u,t),V((0,-1,0)))
    A=[roll([(0,i/14) for i in range(-3,14)],lambda u,t:(f(u,t) if t>0 else V((0,0,t*l)),V((0,-1,0))),.012*l,.020*l,vein or m,R,'vein',close=False,taper=lambda t:1.2-t)]
    for s_ in(1,-1):
        for z in(.14,.30,.46,.62): A.append(roll([(s_*.85*i/6,z+.16*(i/6)) for i in range(7)],F,.010*l,.010*l,vein or m,R,'vein',close=False,taper=lambda t:1-.7*t))
    for a in A: a.matrix_local=T
def quill(p,d,l,m,turn=0,w=.15,sh=None,curl=.10):
    """A feather: a shaft and a vane of barbs with a few splits"""
    T=onto(p,d,turn); f=lambda x,z:(V((x+curl*l*(z/l)**2,-.25*abs(x)-.0,z)),V((-.2*(1 if x>0 else -1),-1,0)).normalized()); q=random.Random(int(l*100))
    for s in(1,-1):
        N=46; bm=bmesh.new()
        for i in range(N):
            t=.12+.86*i/N; ww=w*l*min(1,(t-.08)*6)**.6*min(1,(1.02-t)*3.2)**.7*(1 if s>0 else .72); g=q.uniform(-.004,.006)+(.02 if i%13==0 else 0); a=[]
            for u,h in((0,0),(.5,.045),(1,.13)): a.append((s*ww*u,(t+h)*l-g*l*u))
            dz=l*.86/N*(1.12 if i%13 else .8); V1=[bm.verts.new(f(x,z)[0]) for x,z in a]; V2=[bm.verts.new(f(x,z+dz)[0]) for x,z in a]
            for k in(0,1): bm.faces.new((V1[k],V1[k+1],V2[k+1],V2[k]))
        o=put('vane',bm,m,R,bevel=0,angle=80); o.matrix_local=T; b=o.modifiers.new('s','SOLIDIFY'); b.thickness=.012*l
    sweep([f(0,l*(i/20-.14))[0]+V((0,-.01*l,0)) for i in range(23)],ring2(1,10),sh or m,R,'shaft',scale=lambda t:.022*l*(1-.75*t),bevel=0,angle=80).matrix_local=T
def shroom(p,d,s,capm,stem,dots=None):
    T=onto(p,d); o=[turned([(.10*s,0),(.07*s,.25*s),(.075*s,.55*s)],stem,R,16,'stem',bevel=0),turned([(.08*s,.50*s),(.34*s,.44*s),(.40*s,.48*s),(.37*s,.60*s),(.26*s,.74*s),(.10*s,.82*s),(.002,.83*s)],capm,R,28,'cap',bevel=0,angle=60)]
    if dots:
        for k in range(7): a=k*2.4; q=.09+.25*((k*.37)%1); z=lerp(q,((.0,.83),(.10,.82),(.26,.74),(.37,.60))); o.append(ball_(V((q*s*cos(a),q*s*sin(a),z*s)),.030*s,V((cos(a)*q*2,sin(a)*q*2,.7)).normalized(),dots,R))
    for a in o: a.matrix_local=T@a.matrix_basis
def vine(P,q,m,leafm=None,n=12,k=5,l=.22,seed=1,wob=.03):
    C=[p+V((sin(i*.9)*wob,cos(i*1.1)*wob,sin(i*.6)*wob)) for i,p in enumerate(curve(P,n))]; sweep(C,ring2(1,10),m,R,'vine',scale=lambda t:q*(1-.6*t),bevel=0,angle=80); z=random.Random(seed)
    if leafm: [leaf_(C[int((j+.6)/k*(len(C)-1))],V((z.gauss(0,1),-.7,z.gauss(.2,.8))),l*z.uniform(.7,1.2),leafm,z.uniform(-40,40)) for j in range(k)]
    return C
def spiral(z0,z1,q,turns,ph=0,n=60): return [(q*cos(ph+2*pi*turns*i/n),q*sin(ph+2*pi*turns*i/n),z0+(z1-z0)*i/n) for i in range(n+1)]
def icemat(n='ice',c='bfe0f2',e=.0): 
    m=crystal(n,c,e,.07,1.31); N=m.node_tree.nodes; L=m.node_tree.links.new; co=N.new('ShaderNodeTexCoord'); v=N.new('ShaderNodeTexNoise'); v.inputs['Scale'].default_value=5; v.inputs['Detail'].default_value=6; L(co.outputs['Object'],v.inputs['Vector']); bp=N.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=.6; bp.inputs['Distance'].default_value=.05; L(v.outputs[0],bp.inputs['Height']); L(bp.outputs[0],N['Principled BSDF'].inputs['Normal']); return m
def shard(p,d,l,w,m,n=6,tip=.70,turn=0): return turned([(w*.6,-.12*l),(w,l*tip*.8),(w*.84,l*tip),(.004,l)],m,R,n,'shard',mw=onto(p,d,turn),bevel=min(.008,w*.08),smooth=False)
def growth(p,d,l,w,m,n=6,seed=1,spread=.6):
    """A clump of crystals"""
    q=random.Random(seed); d=V(d).normalized(); shard(p,d,l,w,m)
    for _ in range(n): e=(d+V((q.gauss(0,1),q.gauss(0,1),q.gauss(0,1)))*spread*.6).normalized(); k=q.uniform(.35,.75); shard(V(p)+e*w*.4,e,l*k,w*q.uniform(.5,.85),m,q.choice((5,6)),turn=q.uniform(0,60))
def skull3(p,d,s,m,eye=None,turn=0,horns=None,jaw=True,mw=None):
    """A skull. It looks along -Y of its own frame, d is up"""
    def f():
        bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=5,radius=1)
        for v in bm.verts:
            x,y,z=v.co; k=1.0
            X_,Y_,Z_=x*.74,y*.95+.12,z*.80+.28
            if z<-.05: t=min(1,(-.05-z)/.9); X_*=1-.38*t; Z_-=.30*t; Y_=Y_*(1-.25*t)-.12*t if y<0 else Y_*(1-.35*t)
            for sx in(1,-1):
                e=math.hypot((X_-sx*.29)/.215,(Z_-.10)/.20)
                if y<0 and e<1.5: Y_+=.34*max(0,1-e*e*.62)**1.2-(.05*math.exp(-((e-1.15)/.22)**2))
                c=math.hypot((X_-sx*.52)/.20,(Z_+.12)/.12)
                if y<0.2 and c<1.6: Y_-=.10*max(0,1-c*c*.4); X_+=sx*.08*max(0,1-c*c*.4)
            nn=math.hypot(X_/.12,(Z_+.24)/.17)
            if y<0 and nn<1.3: Y_+=.20*max(0,1-nn*nn*.6)
            if y<0: Y_-=.05*math.exp(-((Z_-.36)/.09)**2)*(abs(X_)<.5)
            v.co=V((X_*s,Y_*s,Z_*s))
        put('skull',bm,m,R,bevel=0,angle=80)
        for sx in(1,-1): ball=turned([(max(.002,.12*s*sin(pi*i/12)),.12*s*-cos(pi*i/12)) for i in range(13)],eye or black,R,16,'eye',mw=at(sx*.29*s,-.52*s,.10*s),bevel=0,angle=80)
        for i in range(8): x=-.24+.48*i/7; put_box_((x*s,(-.70+.9*x*x)*s,-.60*s),(.062*s,.09*s,.17*s),.02*s,m)
        if jaw:
            C=curve([(-.52*s,.05*s,-.30*s),(-.46*s,-.22*s,-.78*s),(-.20*s,-.60*s,-.95*s),(.20*s,-.60*s,-.95*s),(.46*s,-.22*s,-.78*s),(.52*s,.05*s,-.30*s)],8); sweep(C,ring2(.095*s,10,1.5),m,R,'jaw',bevel=0,angle=80); [put_box_((x*s,(-.63+.9*x*x)*s,-.80*s),(.058*s,.08*s,.15*s),.02*s,m) for x in[-.21+.42*i/6 for i in range(7)]]
    grp(f,mw or onto(p,d,turn))
def facing(p,n_,up):
    n_=V(n_).normalized(); u=(V(up)-n_*V(up).dot(n_)).normalized(); x=u.cross(n_)*1.0; m=M((( x.x,-n_.x,u.x,p[0]),(x.y,-n_.y,u.y,p[1]),(x.z,-n_.z,u.z,p[2]),(0,0,0,1))); return m
def put_box_(p,s,c,m,ry=0):
    bm=bmesh.new(); G=[[bm.verts.new((x,a,b)) for a,b in cutbox(s[1]*k,s[2]*k,c*k)] for x,k in((-s[0]/2,.72),(-s[0]/2+c*.6,1),(s[0]/2-c*.6,1),(s[0]/2,.72))]
    for a,b in zip(G,G[1:]): [bm.faces.new((a[j],a[(j+1)%8],b[(j+1)%8],b[j])) for j in range(8)]
    bm.faces.new(G[0]); bm.faces.new(G[-1]); return put('box',bm,m,R,bevel=min(s)*.12,mw=at(*p,ry=ry),angle=25)
def ringat(z,q,w,m,x=0,y=0,n=60): return sweep([V((x+q*cos(a),y+q*sin(a),z)) for a in [2*pi*i/n for i in range(n)]],ring2(w,10),m,R,'hoop',close=True,up=V((0,0,1)),bevel=0,angle=80)
def eyelet(x,z,q,w,m,y=0): return sweep([V((x+q*cos(a),y,z+q*sin(a))) for a in [2*pi*i/36 for i in range(36)]],ring2(w,10),m,R,'eye',close=True,bevel=0,angle=80)
def globe(p,q,m,sq=(1,1,1),n=40): return turned([(max(.002,q*sin(pi*i/24)),-q*cos(pi*i/24)) for i in range(25)],m,R,n,'globe',mw=M.Translation(V(p))@M.Diagonal((*sq,1)),bevel=0,angle=80)
def smooth_(P,n=6): return [(max(.002,p.x),p.z) for p in curve([(a,0,z) for a,z in P],n)]
def bell_(q,h,m,tr,at_,clap=True):
    def f():
        turned(smooth_([(q,0),(q*.86,h*.10),(q*.66,h*.36),(q*.56,h*.68),(q*.40,h*.90),(.02,h)])+smooth_([(.02,h*.94),(q*.34,h*.84),(q*.50,h*.62),(q*.60,h*.32),(q*.90,0)]),m,R,48,'bell',bevel=0,angle=60); [ringat(z*h,k*q,q*.045,tr) for z,k in((.03,.99),(.22,.77),(.74,.555))]; sweep([V((q*.20*cos(a),0,h*1.10+q*.20*sin(a))) for a in [2*pi*i/24 for i in range(24)]],ring2(q*.06,8),tr,R,'eye',close=True,bevel=0,angle=80)
        if clap: shaft(-.02*h,h*.8,q*.06,black,8); globe((0,0,-.06*h),q*.20,tr)
    return grp(f,at_)
def plaque(S,x,z,h,q,m,tr=None,w=.02): return plated(circ(x,z,q,48),m,R,S,h,.045,tr,w,groove=False,puff=.01,sharp=3)
def eyes_(S,x,z,h,q,m=None): [stud(S,x+s*q*1.9,z,h,q,m or lit) for s in(1,-1)]
