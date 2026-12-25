R=clear(); r=random.Random(6); kit('a81000','ff6204',.85); X=1
onyx=metal('onyx','141012',.16,'3a3034',metallic=0,scratch=.3,dents=.05,dirt=.4)
# the signet of the first set in worn gold: a heavy band, shoulders with leafwork, an eight-sided seal
wd=lambda a:.24+.22*((1+math.sin(a))/2)**2.2; th=lambda a:.10+.10*((1+math.sin(a))/2)**2
N=144; bm=bmesh.new(); G=[]
sec=[(math.cos(t)*1.0,max(-.55,math.sin(t))) for t in [2*pi*i/28 for i in range(28)]]
for i in range(N): a=2*pi*i/N; G.append([bm.verts.new(((1.18+y*th(a))*math.cos(a),x*wd(a),(1.18+y*th(a))*math.sin(a))) for x,y in sec])
for i in range(N):
    for j in range(28): bm.faces.new((G[i][j],G[i][(j+1)%28],G[(i+1)%N][(j+1)%28],G[(i+1)%N][j]))
put('band',bm,gold,R,bevel=0,angle=50)
def band(x,z):   # x along the ring, z across it, in units of its width
    def pos(a,b): q=1.18+th(a)*math.sqrt(max(0,1-b*b)); return V((q*math.cos(a),wd(a)*b,q*math.sin(a)))
    p=pos(x,z); n=p-V((1.18*math.cos(x),0,1.18*math.sin(x))); return p,V((n.x,n.y*.45,n.z)).normalized()
for b,w_ in((.80,.026),(-.80,.026),(.62,.012),(-.62,.012)): roll([(2*pi*i/180,b) for i in range(180)],band,.004,w_,gold if abs(b)>.7 else bronze,R,'edge')
# rope along the inner lines: beads
for b in(.71,-.71):
    for k in range(110): p,nn=band(2*pi*k/110,b); ball_(p,.017,nn,bronze,R)
# dark inlay on the shoulders with gold leafwork
for s in(0,1):
    m_=lambda a:a if not s else pi-a
    P=[(m_(-.30*pi),0,X),(m_(-.10*pi),.42),(m_(.16*pi),.52),(m_(.37*pi),.54,X),(m_(.37*pi),-.54,X),(m_(.16*pi),-.52),(m_(-.10*pi),-.42)]; O=swept(P,9); roll(O,band,.006,.017,gold,R)
    o=stack(O,[(0,-.03),(0,.008)],onyx,R,bevel=0); bend(o,band,.07)
    scroll(m_(.10*pi),0,.62,0 if not s else pi,1,band,.012,gold,R,.017,3); scroll(m_(.10*pi),0,.55,pi if not s else 0,-1,band,.012,gold,R,.015,3)
# the seat grows out of the band in four claws
T=at(0,0,1.50)
turned([(.40,-.34),(.46,-.20),(.62,-.04),(.76,.04),(.79,.10),(.79,.20),(.74,.27),(.62,.27),(.58,.20)],gold,R,8,'seat',mw=T,bevel=.022,seg=4)
up=lambda h:(lambda x,z:((T@V((x,z,h))),V((0,0,1))))
oct_=lambda q:[(q*math.cos(2*pi*(j+.5)/8),q*math.sin(2*pi*(j+.5)/8)) for j in range(8)]
def fine(P,k=8): return [(P[i][0]+(P[(i+1)%len(P)][0]-P[i][0])*j/k,P[i][1]+(P[(i+1)%len(P)][1]-P[i][1])*j/k) for i in range(len(P)) for j in range(k)]
roll(fine(oct_(.755)),up(.27),0,.032,gold,R); roll(fine(oct_(.60)),up(.265),0,.022,gold,R)
for k in range(56): P=fine(oct_(.68),7); p,nn=up(.265)(*P[k]); ball_(p,.026,nn,bronze,R)
roll(fine(oct_(.80)),up(.06),0,.020,gold,R); roll(fine(oct_(.80)),up(.18),0,.014,bronze,R)
for k in range(8):
    a=2*pi*k/8; A=T@V((.74*math.cos(a),.74*math.sin(a),.16)); sweep(curve([T@V((.44*math.cos(a),.44*math.sin(a),-.30)),T@V((.66*math.cos(a),.66*math.sin(a),-.10)),A+V((0,0,-.02))],10),ring2(1,12),bronze,R,'claw',scale=lambda t:.035+.02*t,bevel=0,angle=80)
turned([(.585,.10),(.585,.215),(.54,.245)],onyx,R,8,'stone',mw=T,bevel=.012)
# the watchfire over the gate, inlaid: gold line, ember inside
def sign(P,sh=7,q=.013):
    O=swept(P,sh); roll(O,up(.246),0,q,gold,R); stack(O,[(.004,0),(.004,.012)],lit,R,'sign',mw=T@at(0,0,.236,rx=-90),bevel=0)
sign([(0,-.10),(-.16,-.05),(-.21,.10),(-.17,.24,X),(-.10,.15),(-.08,.30),(.03,.47,X),(.05,.30),(.11,.22),(.15,.32,X),(.21,.12),(.16,-.05)])
def bar_(x0,x1,z0,z1): stack([(x0,z0),(x1,z0),(x1,z1),(x0,z1)],[(0,0),(0,.02),(.010,.032)],gold,R,'gate',mw=T@at(0,0,.240,rx=-90),bevel=.004)
bar_(-.34,.34,-.20,-.155)
for i in range(6): x=-.275+.11*i; stack([(x-.019,-.20),(x-.019,-.36),(x,-.42),(x+.019,-.36),(x+.019,-.20)],[(0,0),(0,.02),(.008,.03)],gold,R,'gate',mw=T@at(0,0,.240,rx=-90),bevel=.003)
bar_(-.30,.30,-.30,-.275)
studio(R,'ff6a20',turn=(48,-10,26),wide=4.3,aim=(.08,0,.24))
