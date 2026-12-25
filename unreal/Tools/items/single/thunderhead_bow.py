R=clear(); r=random.Random(4); kit('4a44d8','b4bcff',1.7); X=1
storm=metal('storm','5c6a94',.24,'d3dcf4',tint='7a84a4'); cry=crystal('cry','7a84e8',.12,.05)
# the bow of the first set, drawn by an armourer: a recurve of dark steel in the shape of two wings
for s in(1,-1):
    L=curve([(-.06,0,s*.40),(-.30,0,s*.82),(-.30,0,s*1.38),(.10,0,s*1.98),(.56,0,s*2.36),(.70,0,s*2.74)],16); n=len(L)
    def side(k,off,yy=0):   # a point beside the middle line, off>0 is the outside of the bend
        i=max(0,min(n-1,k)); d=(L[min(i+1,n-1)]-L[max(i-1,0)]).normalized(); q=V((-d.z,0,d.x)); q=q if (q.x<0 or (q.x==0)) else -q; return L[i]+q*off
    w=lambda t:.235*(1-t)**.8+.06
    def shape(a,b,k0,k1,p=.7):  # outline of a feather on the limb between a and b
        A,B_=[],[]; i0,i1=int(a*(n-1)),int(b*(n-1))
        for i in range(i0,i1+1): t=(i-i0)/(i1-i0); e=min(1,(t*7)**p)*min(1,((1-t)*4)**p); A.append(side(i,w(i/n)*(k0*e+ (k0+k1)/2*(1-e)))); B_.append(side(i,w(i/n)*(k1*e+(k0+k1)/2*(1-e))))
        P=[(p.x,p.z) for p in A]+[(p.x,p.z) for p in B_[::-1][1:-1]]; return P
    sweep(L,[(.5*math.cos(a),.5*math.sin(a)) for a in [2*pi*i/20 for i in range(20)]],storm,R,'limb',scale=lambda t:(1.7*w(t)*min(1,.45+t*5),.24-.12*t),bevel=0,angle=80)
    front=lambda x,z:(V((x,0,z)),V((0,-1,0)))
    def feather(a,b,k0,k1,m,h,tr=gold,q=.021,pf=.02):
        P=shape(a,b,k0,k1); O=stack(P,[(0,h-.07),(0,h+.025),(.012,h+.04)],m,R,'feather',bevel=.005); roll(P,front,h+.035,q,tr,R)
        O2=stack([(x,z) for x,z in P],[(0,h-.07),(0,h+.025),(.012,h+.04)],m,R,'feather',mw=M.Scale(-1,4,(0,1,0)),bevel=.005)
    feather(.02,.40,1.15,-.95,steel,.115); feather(.30,.66,1.10,-.90,storm,.100); feather(.56,.90,1.05,-.85,steel,.075,gold,.022)
    # quills: raised ribs along each feather
    for a,b,h,m in((.05,.37,.158,steel),(.33,.63,.142,storm),(.59,.87,.117,steel)):
        for o in(-.45,.05,.55): i0,i1=int(a*(n-1)),int(b*(n-1)); P=[side(i,w(i/n)*o) for i in range(i0,i1)]; roll([(p.x,p.z) for p in P],front,h,.014,m,R,'quill',close=False,flatk=.7,taper=lambda t:.3+.7*math.sin(pi*t)**.7)
    # horns that sweep back from the outside, in the way of Greystone's shoulders
    for t,l,q in((.15,.80,.150),(.38,.58,.115)):
        i=int(t*(n-1)); p=side(i,w(t)*.7); out=(side(i,1)-side(i,0)).normalized(); up=V((0,0,s)); C_=curve([p-out*.06,p+out*l*.35+up*l*.10,p+out*l*.62+up*l*.42,p+out*l*.66+up*l*.95],10)
        sweep(C_,ring2(1,12),gold if t==.15 else steel,R,'horn',scale=lambda t:q*(1-t)**.75+.002,bevel=0,angle=80)
    i=int(.93*(n-1)); turned([(.11,-.17),(.14,-.14),(.14,.14),(.11,.17)],gold,R,24,'nock',mw=M.Translation(L[i])@at(rx=90),bevel=.006)
# riser: bronze guards with a bird's head line, leather grip
sweep(curve([(-.10,0,-.46),(.02,0,-.22),(-.03,0,0),(.02,0,.22),(-.10,0,.46)],10),ring2(.5,20),black,R,'riser',scale=lambda t:(.32,.32),bevel=0,angle=80)
Gp=[V((.0+.02*math.cos(z*9)+math.cos(z*75)*.185,math.sin(z*75)*.19,z)) for z in [-.34+.68*i/520 for i in range(521)]]; sweep(Gp,[(x*.42,y) for x,y in ring2(.047,10)],hide,R,'grip',up=V((0,0,1)),bevel=0,angle=80)
for s in(1,-1):
    for y in(1,-1): plated([(.25,.22*s,X),(.21,.42*s),(.13,.66*s),(-.10,1.12*s,X),(-.26,.78*s),(-.56,.66*s,X),(-.33,.44*s),(-.24,.24*s,X),(0,.33*s)][::s],bronze,R,front,.15,.045,gold,.018,groove=False,puff=.03,mw=M.Scale(y,4,(0,1,0)))
    p=V((-.09,-.235,.50*s)); turned([(.105,-.03),(.105,.04),(.085,.06),(.07,.045)],gold,R,28,'set',mw=M.Translation(p)@at(rx=90),bevel=.004); turned([(.072,.02),(.066,.06),(.03,.085),(.002,.09)],cry,R,24,'stone',mw=M.Translation(p)@at(rx=90),bevel=0,angle=80)
# string: a thread of lightning, thin
T=side; i=int(.93*(n-1)); A=V((L[i].x+.02,0,abs(L[i].z))); B_=V((A.x,0,-A.z)); P=[A.lerp(B_,k/40)+V((r.uniform(-.022,.022),r.uniform(-.02,.02),0))*(0<k<40) for k in range(41)]
sweep(P,ring2(.014,8),lit,R,'string',bevel=0)
for k in range(7): i=r.randrange(4,36); e=V((r.choice((-1,1))*r.uniform(.10,.24),r.uniform(-.1,.1),r.choice((-1,1))*r.uniform(.15,.32))); spark(zig(P[i],P[i]+e,r,.22,4),.0055,lit,R,.8)
studio(R,'6a5cff',turn=(4,44,-16),wide=5.85,aim=(-.02,0,-.12))
