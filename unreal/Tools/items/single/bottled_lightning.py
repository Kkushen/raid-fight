R=clear(); r=random.Random(11); kit('4a44d8','c0c8ff',1.3); X=1; bolt=glow('bolt','5a54f0',3.6,'d4dcff'); core=glow('core','3a3498',.45,'6f78e0')
glass=D.materials.new('glass'); glass.use_nodes=True; n=glass.node_tree.nodes; L=glass.node_tree.links.new; b=n['Principled BSDF']; b.inputs['Transmission Weight'].default_value=1; b.inputs['IOR'].default_value=1.42; b.inputs['Base Color'].default_value=(.90,.94,.95,1)
co=n.new('ShaderNodeTexCoord'); no=n.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=3; no.inputs['Detail'].default_value=8; L(co.outputs['Object'],no.inputs['Vector']); mr=n.new('ShaderNodeMapRange'); [setattr(mr.inputs[i+1],'default_value',v) for i,v in enumerate((.48,.75,.02,.30))]; L(no.outputs[0],mr.inputs[0]); L(mr.outputs[0],b.inputs['Roughness']); bp=n.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=.08; L(no.outputs[0],bp.inputs['Height']); L(bp.outputs[0],b.inputs['Normal'])
# hand-blown glass, thick at the foot, held by an armourer's cage
out=curve([(.60,0,-1.12),(.88,0,-1.02),(.93,0,-.70),(.92,0,.10),(.84,0,.52),(.58,0,.84),(.38,0,1.02),(.35,0,1.30)],7); inn=curve([(.27,0,1.30),(.29,0,1.02),(.50,0,.76),(.75,0,.46),(.83,0,.08),(.83,0,-.66),(.74,0,-.90),(.02,0,-.94)],7)
turned([(p.x,p.z) for p in out+inn],glass,R,72,'flask',bevel=0,angle=80)
# foot
turned([(.70,-1.44),(.98,-1.42),(1.05,-1.36),(1.05,-1.28),(.99,-1.22),(.99,-1.12),(1.03,-1.08),(1.03,-1.00),(.97,-.95),(.92,-.96),(.92,-1.10)],bronze,R,72,'foot',bevel=.010,angle=50)
def rim_(q,z,w,m): roll([(2*pi*i/120,0) for i in range(120)],lambda x,_:(V((q*math.cos(x),q*math.sin(x),z)),V((math.cos(x),math.sin(x),0))),0,w,m,R)
for q,z,w,m in((1.055,-1.32,.030,gold),(1.03,-1.04,.028,gold),(.48,1.10,.030,gold),(.48,1.27,.026,gold)): rim_(q,z,w,m)
for k in range(44): a=2*pi*k/44; ball_(V((.99*math.cos(a),.99*math.sin(a),-1.17)),.030,V((math.cos(a),math.sin(a),0)),steel,R)
# neck and stopper
turned([(.36,1.02),(.44,1.05),(.475,1.10),(.45,1.18),(.475,1.27),(.42,1.33),(.33,1.33)],bronze,R,64,'collar',bevel=.006,angle=50)
turned([(.30,1.30),(.34,1.36),(.46,1.42),(.50,1.50),(.47,1.60),(.36,1.68),(.24,1.71),(.18,1.78),(.20,1.86),(.14,1.95),(.002,1.98)],graph,R,64,'stopper',bevel=.006,angle=50); 
def cyl(q): return lambda x,z:(V((q*math.sin(x),-q*math.cos(x),z)),V((math.sin(x),-math.cos(x),0)))
rim_(.50,1.50,.026,gold)
# the cage: four ribs that swing with the glass and end in claws, a band with leafwork
prof=curve([(.99,0,-1.0),(.985,0,-.5),(.975,0,.12),(.90,0,.56),(.64,0,.90),(.46,0,1.10)],10)
for k in range(5):
    a=2*pi*k/5+.42; Z=M.Rotation(a,4,'Z'); o=sweep(prof,[(.5*math.cos(t),.5*math.sin(t)) for t in [2*pi*i/16 for i in range(16)]],steel,R,'rib',scale=lambda t:(.09,.17-.06*t),bevel=0,angle=80); o.matrix_local=Z
    for s in(1,-1): o=sweep([p+V((.035,s*(.075-.028*i/len(prof)),0)) for i,p in enumerate(prof)],ring2(.016,8),gold,R,'line',bevel=0,angle=80); o.matrix_local=Z
    for z in(-.86,-.18,.40): q=.995+.035 if z<.2 else .945+.035; ball=turned([(.05,0),(.05,.03),(.03,.055),(.002,.06)],gold,R,20,'stud',mw=Z@at(q,0,z,ry=90 if z<.2 else 72),bevel=0,angle=70)
    # leaves that lick up from the foot between the ribs
    b0=a+pi/5-pi/2; f=cyl(.955); plated([(b0-.36,-.98,X),(b0+.36,-.98,X),(b0+.20,-.80),(b0+.10,-.66),(b0,-.44,X),(b0-.10,-.66),(b0-.20,-.80)],bronze,R,f,.0,.035,gold,.014,groove=False,puff=.015)
    scroll(b0,-.92,.16,pi/2+.5,-1,f,.055,gold,R,.009,0)
# storm: thin forked lightning from the stopper down
def strike(a_,b_,w,d,wild=.20):
    P=zig(a_,b_,r,wild,5,.70); sweep(P,ring2(w,6),bolt,R,'bolt',scale=lambda t:1-.7*t,bevel=0)
    if d:
        for _ in range(4): i=r.randrange(5,26); p=P[i]; t=r.uniform(0,2*pi); strike(p,V((.66*math.cos(t),.66*math.sin(t),max(-.86,p.z-r.uniform(.25,.7)))),w*.5,d-1,.24)
strike(V((0,0,1.22)),V((.16,-.12,-.86)),.024,2); strike(V((0,0,1.1)),V((-.36,-.15,-.86)),.017,2)
# a little water at the bottom, lit from within
turned([(.80,-.90),(.80,-.66),(.60,-.67),(.002,-.67)],core,R,64,'water',bevel=0,angle=60)
l=D.lights.new('spark','POINT'); l.energy=18; l.color=lin('7a6cff')[:3]; l.shadow_soft_size=.1; o=D.objects.new('spark',l); bpy.context.scene.collection.objects.link(o); o.parent=R; o.location=(0,0,-.1); o.visible_camera=o.visible_transmission=o.visible_glossy=False
studio(R,'6a5cff',turn=(13,13,10),wide=4.85,aim=(.04,0,.22))
