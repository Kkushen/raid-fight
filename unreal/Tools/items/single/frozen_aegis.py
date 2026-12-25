R=clear(); r=random.Random(5); kit('2f86e0','a8dcff',1.4)
ice=crystal('ice','bfe2f5',.0,.07,1.31); n=ice.node_tree.nodes; L=ice.node_tree.links.new; co=n.new('ShaderNodeTexCoord'); v=n.new('ShaderNodeTexNoise'); v.inputs['Scale'].default_value=5; v.inputs['Detail'].default_value=6; L(co.outputs['Object'],v.inputs['Vector']); bp=n.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=.6; bp.inputs['Distance'].default_value=.05; L(v.outputs[0],bp.inputs['Height']); L(bp.outputs[0],n['Principled BSDF'].inputs['Normal'])
def B(x,z): p=V((x,-.46*(1-(x/1.5)**2)+.06*(z/2)**2,z)); return p,V((x*.41,-1,-z*.03)).normalized()
S=1
plated([(0,-2.2,S),(.62,-1.35),(1.12,-.2),(1.22,.6),(1.10,1.25,S),(.5,1.18),(0,1.32,S),(-.5,1.18),(-1.10,1.25,S),(-1.22,.6),(-1.12,-.2),(-.62,-1.35)],black,R,B,-.06,.05,groove=False,puff=0)
# wings: long swept feathers of steel, each with its trim, a rib and rivets
W=[([(.50,-.95,S),(.74,-.62),(1.02,.02,S),(.92,-.62),(.55,-1.42),(.05,-2.28,S),(.14,-1.72)],.02,graph),
   ([(.60,-.32,S),(.84,.02),(1.30,.58,S),(1.27,.02),(1.05,-.52),(.64,-1.02,S),(.63,-.66)],.06,blued),
   ([(.62,.32,S),(.90,.62),(1.50,1.12,S),(1.44,.50),(1.20,.04),(.70,-.38,S),(.68,-.02)],.10,steel),
   ([(.46,.98,S),(.62,1.28),(1.02,1.56),(1.62,2.26,S),(1.62,1.52),(1.38,.90),(.74,.30,S),(.60,.66)],.14,steel)]
for P,h,m in W: plated(P,m,R,B,h,.055,gold,.024,both=True)
def rib(P,h,w,m):
    for s in(1,-1): Q=[(p.x*s,p.z) for p in curve([(x,0,z) for x,z in P],10)]; roll(Q,B,h,w,m,R,'rib',close=False,flatk=.9,taper=lambda t:.35+.65*math.sin(pi*t)**.6)
rib([(.70,.58),(.96,.98),(1.28,1.38),(1.54,2.02)],.222,.030,steel); rib([(.78,.52),(1.08,.90),(1.38,1.26),(1.56,1.70)],.222,.022,steel); rib([(.74,-.12),(1.02,.22),(1.42,.92)],.182,.026,steel); rib([(.70,-.74),(.94,-.36),(1.24,.36)],.14,.024,blued); rib([(.24,-1.80),(.62,-1.12),(.94,-.26)],.08,.020,graph)
for s in(): scroll(s*.78,.80,.50,.75 if s>0 else pi-.75,-s,B,.225,steel,R,.011,2)
# frame of bronze round the ice, a dark inner lip
F=[(0,-1.66,S),(.30,-.90),(.47,-.05),(.44,.62),(0,1.30,S),(-.44,.62),(-.47,-.05),(-.30,-.90)]
O=swept(F); hole=[tuple(p) for p in inset([V(p) for p in O],.02)]
fr=stack([tuple(p) for p in inset([V(p) for p in O],-.13)],[(0,.02),(0,.15),(.03,.20),(.10,.20)],bronze,R,bevel=.006); 
bend(fr,B,.08); cutter=stack(hole,[(0,-.3),(0,.9)],black,R,'hole',bevel=0); cut(fr,cutter)
roll(inset([V(p) for p in O],-.02),B,.20,.038,gold,R); roll(inset([V(p) for p in O],-.12),B,.18,.026,gold,R)
for k in range(26): i=int(k/26*len(O)); P_=inset([V(p) for p in O],-.07); p,nn=B(*P_[i]); ball_(p+nn*.20,.020,nn,steel,R)
deep=glow('deep','0c3c70',1.1,'58b4f4'); o=stack(O,[(0,.0),(0,.02)],deep,R,bevel=0); bend(o,B,.1)
def lw(z): return max(.05,.42*(1-max(0,abs(z-.1)-.2)/1.6))
for k in range(34):
    f=k/33; z0=-1.45+1.55*f+r.uniform(-.1,.1); x=(r.random()-.5)*2; L0=r.uniform(.55,1.0)*(1-.30*f); w=r.uniform(.07,.14); p=B(x*lw(z0)*.72,z0)[0]+V((0,-.02-.10*r.random(),0)); d=V((x*.20,-.16-.16*r.random(),1)).normalized()
    turned([(w*.6,-.15),(w,L0*.58),(w*.84,L0*.70),(.006,L0)],ice,R,r.choice((5,6)),'ice',mw=M.Translation(p)@d.to_track_quat('Z','Y').to_matrix().to_4x4()@M.Rotation(r.random()*6,4,'Z'),bevel=.006,smooth=False)
# head piece: a crest between the wings, and round bosses where the wings meet the frame
plated([(0,1.28,S),(.30,1.16),(.44,1.42),(.22,1.70),(.10,2.10,S),(0,1.78,S)],bronze,R,B,.14,.06,gold,.020,both=True)
for x,z,q in((.62,.36,.115),(.60,-.36,.10),(.47,-.98,.085)):
    for s in(1,-1): p,nn=B(s*x,z); turned([(q,-.05),(q,.16),(q*.86,.20),(q*.70,.20),(q*.62,.16),(q*.46,.16),(q*.40,.21),(.002,.23)],gold,R,28,'boss',mw=M.Translation(p+nn*.05)@nn.to_track_quat('Z','Y').to_matrix().to_4x4(),bevel=.006)
studio(R,'3aa0ff',turn=(5,0,-28),wide=5.95,aim=(0,0,.05))
