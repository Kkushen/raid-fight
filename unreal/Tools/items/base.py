import bpy,bmesh,math,random
from mathutils import Vector as V, Matrix as M, Euler
pi=math.pi; D=bpy.data
def lin(h): 
    f=lambda x:(x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4)
    return tuple(f(int(h[i:i+2],16)/255) for i in(0,2,4))+(1,)
def clear():
    for o in list(D.objects): D.objects.remove(o,do_unlink=True)
    for c in (D.meshes,D.materials,D.curves,D.lights,D.cameras,D.worlds,D.node_groups):
        for x in list(c): c.remove(x)
    root=D.objects.new('root',None); bpy.context.scene.collection.objects.link(root); return root
# ---------------------------------------------------------------- materials
def glow(name,col,power=8,core=None):
    """Light behind the seams: hot in the middle, coloured at the rim"""
    m=D.materials.new(name); m.use_nodes=True; t=m.node_tree; n=t.nodes; L=t.links.new; b=n['Principled BSDF']; b.inputs['Base Color'].default_value=(0,0,0,1); b.inputs['Roughness'].default_value=.3
    co=n.new('ShaderNodeTexCoord'); x=n.new('ShaderNodeTexNoise'); x.inputs['Scale'].default_value=5; x.inputs['Detail'].default_value=5; L(co.outputs['Object'],x.inputs['Vector'])
    r=n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position=.3; r.color_ramp.elements[0].color=lin(col); r.color_ramp.elements[1].position=.72; r.color_ramp.elements[1].color=lin(core or col); L(x.outputs[0],r.inputs[0]); L(r.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=power; return m
def crystal(name,col,power=1.2,rough=.04,ior=1.6):
    m=D.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=lin(col); b.inputs['Transmission Weight'].default_value=.85; b.inputs['Roughness'].default_value=rough; b.inputs['IOR'].default_value=ior; b.inputs['Emission Color'].default_value=lin(col); b.inputs['Emission Strength'].default_value=power; return m
# ---------------------------------------------------------------- shapes
def put(name,bm,mat,root,bevel=.012,seg=3,smooth=True,angle=30,mw=None):
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); me=D.meshes.new(name); bm.to_mesh(me); bm.free()
    o=D.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o.parent=root
    for m in (mat if isinstance(mat,(list,tuple)) else [mat]): me.materials.append(m)
    if mw: o.matrix_local=mw
    for p in me.polygons: p.use_smooth=smooth
    if bevel:
        b=o.modifiers.new('bevel','BEVEL'); b.width=bevel; b.segments=seg; b.limit_method='ANGLE'; b.angle_limit=math.radians(angle); b.harden_normals=True; b.use_clamp_overlap=True
    elif smooth: me.set_sharp_from_angle(angle=math.radians(angle))
    return o
def inset(P,d):
    """The outline moved inwards by d, corners stay corners"""
    n=len(P); out=[]; area=sum(P[i][0]*P[(i+1)%n][1]-P[(i+1)%n][0]*P[i][1] for i in range(n)); s=1 if area>0 else -1
    for i in range(n):
        a,b,c=V(P[i-1]),V(P[i]),V(P[(i+1)%n]); e=(b-a).normalized(); f=(c-b).normalized(); p=V((-e.y,e.x))*s; q=V((-f.y,f.x))*s; k=(p+q); k=k/max(.35,k.length_squared/2) if k.length>1e-6 else p
        out.append(b+k*d)
    return out
def stack(outline,levels,mat,root,name='stack',mw=None,slots=None,**k):
    """A plate from an outline in XZ, built towards the viewer (-Y). levels: (inset, height[, material]) one after another"""
    bm=bmesh.new(); rings=[]
    for l in levels: rings.append([bm.verts.new((p[0],-l[1],p[1])) for p in inset([V(q) for q in outline],l[0])])
    n=len(outline); bm.faces.new(rings[0])
    for i in range(len(rings)-1):
        for j in range(n):
            f=bm.faces.new((rings[i][j],rings[i][(j+1)%n],rings[i+1][(j+1)%n],rings[i+1][j])); f.material_index=levels[i+1][2] if len(levels[i+1])>2 else 0
    f=bm.faces.new(rings[-1]); f.material_index=levels[-1][3] if len(levels[-1])>3 else (levels[-1][2] if len(levels[-1])>2 else 0)
    return put(name,bm,mat,root,mw=mw,**k)
def cutbox(w,h,c,c2=None):
    """A rectangle with cut corners, as in the interface. c2: other cut for the lower right and upper left"""
    c2=c if c2 is None else c2; x,y=w/2,h/2
    P=[(-x+c,-y),(x-c2,-y),(x,-y+c2),(x,y-c),(x-c,y),(-x+c2,y),(-x,y-c2),(-x,-y+c)]
    out=[]
    for p in P:
        if not out or (V(p)-V(out[-1])).length>1e-5: out.append(p)
    if (V(out[0])-V(out[-1])).length<1e-5: out.pop()
    return out
def turned(prof,mat,root,n=48,name='turned',mw=None,flat=False,**k):
    """Turned around Z. n=8 makes it eight-sided"""
    bm=bmesh.new(); R=[]
    for r,z in prof: R.append([bm.verts.new((r*math.cos(2*pi*(j+.5)/n),r*math.sin(2*pi*(j+.5)/n),z)) for j in range(n)])
    for i in range(len(R)-1):
        for j in range(n): bm.faces.new((R[i][j],R[i][(j+1)%n],R[i+1][(j+1)%n],R[i+1][j]))
    bm.faces.new(R[0]); bm.faces.new(R[-1]); return put(name,bm,mat,root,mw=mw,**k)
def sweep(path,section,mat,root,name='sweep',up=V((0,1,0)),scale=None,close=False,caps=True,**k):
    """A section (list of 2D points) along a path. scale(t) sizes it"""
    P=[V(p) for p in path]; N=len(P); bm=bmesh.new(); R=[]
    for i,p in enumerate(P):
        a=P[i-1] if (i or close) else p; b=P[(i+1)%N] if (i<N-1 or close) else p; d=(b-a).normalized(); s=d.cross(up).normalized(); u=s.cross(d).normalized(); q=scale(i/(N-1)) if scale else 1; q=q if isinstance(q,tuple) else (q,q)
        R.append([bm.verts.new(p+s*x*q[0]+u*y*q[1]) for x,y in section])
    m=len(section)
    for i in range(N if close else N-1):
        for j in range(m): bm.faces.new((R[i][j],R[i][(j+1)%m],R[(i+1)%N][(j+1)%m],R[(i+1)%N][j]))
    if caps and not close: bm.faces.new(R[0]); bm.faces.new(R[-1])
    return put(name,bm,mat,root,**k)
def ring2(r,n=16,sq=1): return [(r*math.cos(2*pi*i/n),r*sq*math.sin(2*pi*i/n)) for i in range(n)]
def curve(pts,n=24,close=False):
    P=[V(p) for p in pts]; L=len(P); out=[]
    for i in range(L if close else L-1):
        g=lambda j: P[j%L] if close else P[max(0,min(L-1,j))]; a,b,c,d=g(i-1),g(i),g(i+1),g(i+2)
        for s in range(n): t=s/n; out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    if not close: out.append(P[-1])
    return out
def cut(o,tool):
    """Takes a shape out of another"""
    m=o.modifiers.new('cut','BOOLEAN'); m.operation='DIFFERENCE'; m.solver='EXACT'; m.object=tool; tool.hide_render=True; tool.hide_set(True); tool.display_type='WIRE'
    # cut first, then round the edges
    o.modifiers.move(len(o.modifiers)-1,0); return o
def at(x=0,y=0,z=0,rx=0,ry=0,rz=0,s=1): return M.Translation((x,y,z))@Euler([math.radians(a) for a in (rx,ry,rz)]).to_matrix().to_4x4()@M.Scale(s,4)
def bend(o,f,step=.09):
    """Lays a flat plate on a curved body. f(x,z) gives the point and the way out"""
    bm=bmesh.new(); bm.from_mesh(o.data)
    for ax in(0,2):
        lo=min(v.co[ax] for v in bm.verts); hi=max(v.co[ax] for v in bm.verts); k=int((hi-lo)/step)+1
        for i in range(1,k): c=V((0,0,0)); c[ax]=lo+(hi-lo)*i/k; n=V((0,0,0)); n[ax]=1; bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=c,plane_no=n,dist=1e-4)
    for v in bm.verts: p,n=f(v.co.x,v.co.z); v.co=p+n*(-v.co.y)
    bm.to_mesh(o.data); bm.free(); return o
def surface(pos,out=V((0,0,0)),e=.01):
    """The normal of a body from its shape alone"""
    def f(x,z):
        p=pos(x,z); a=pos(x+e,z)-pos(x-e,z); b=pos(x,z+e)-pos(x,z-e); n=a.cross(b).normalized(); return p,n
    return f
# ---------------------------------------------------------------- the photo studio
def soft(h,k=.22): c=lin(h); return tuple(x*(1-k)+k*max(c[:3])*.8 for x in c[:3])+(1,)
# one set of materials for every item: graphite, brushed steel, pale ceramic, old gold. The colour comes only from the light inside
def palette(col,hot,power=1.7):
    g=globals()
    g['graph']=metal('graph','34363c',.36,'a4a8b2',wear=.8,scale=2.5); g['black']=metal('black','1b1c20',.42,'777b85',wear=.6,scale=3)
    g['steel']=metal('steel','9a9ca2',.25,'f8f9fb',scale=2,grain=.5); g['pale']=metal('pale','c9c6be',.34,'fffdf6',grime='2a2620',metallic=.0,coat=.5,scale=2,wear=.4,scratch=.08)
    g['gold']=metal('gold','c0914c',.23,'ffe6b0',grime='1c0f04',scale=3); g['lit']=glow('lit',col,power,hot); g['gemm']=crystal('gemm',col,.35); g['wrap']=leather('wrap','3a2c24','8a6c54')
def spark(P,w,m,R,taper=.6): sweep(P,ring2(w,6),m,R,'spark',scale=lambda t:1-taper*t,bevel=0)
def zig(a,b,r,wild=.2,n=5,box=9):
    P=[V(a),V(b)]
    for _ in range(n):
        Q=[P[0]]
        for p,q in zip(P,P[1:]): d=(q-p).length*wild; m=(p+q)/2+V((r.uniform(-d,d),r.uniform(-d,d),r.uniform(-d,d))); c=math.hypot(m.x,m.y); k=min(1,box/max(c,1e-3)); Q+=[V((m.x*k,m.y*k,m.z)),q]
        P=Q
    return P
def bar(outline,prof,mat,R,name='bar',mw=None,**k):
    """An outline in YZ pulled along X. prof: (x, inset)"""
    bm=bmesh.new(); G=[[bm.verts.new((x,p[0],p[1])) for p in inset([V(q) for q in outline],i)] for x,i in prof]; n=len(outline)
    for a,b in zip(G,G[1:]):
        for j in range(n): bm.faces.new((a[j],a[(j+1)%n],b[(j+1)%n],b[j]))
    bm.faces.new(G[0]); bm.faces.new(G[-1]); return put(name,bm,mat,R,mw=mw,**k)
# what the Paragon gear does: swept shapes, thick worn trims, engraving, dirt in every corner, chipped edges, muted colours, daylight. Hardly any glow.
def metal(name,base,rough=.38,edge=None,grime='1a120b',wear=.9,scratch=.6,scale=3,radius=.018,metallic=1.,dents=.35,tint=None,dirt=.9,cloth=0,grain=None,gk=.55,micro=0,**_):
    m=D.materials.new(name); m.use_nodes=True; t=m.node_tree; n=t.nodes; L=t.links.new; b=n['Principled BSDF']; b.inputs['Metallic'].default_value=metallic
    co=n.new('ShaderNodeTexCoord')
    def val(s,i,v): L(v,s.inputs[i]) if not isinstance(v,(int,float,tuple)) else setattr(s.inputs[i],'default_value',v)
    def noise(s,d=6,r=.6,st=(1,1,1),rot=(0,0,0),dist=0):
        mp=n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=st; mp.inputs['Rotation'].default_value=rot; L(co.outputs['Object'],mp.inputs[0]); x=n.new('ShaderNodeTexNoise'); x.inputs['Scale'].default_value=s; x.inputs['Detail'].default_value=d; x.inputs['Roughness'].default_value=r; x.inputs['Distortion'].default_value=dist; L(mp.outputs[0],x.inputs['Vector']); return x.outputs[0]
    def rng(x,a,b_,c,d):
        r=n.new('ShaderNodeMapRange')
        for i,v in enumerate((x,a,b_,c,d)): val(r,i,v)
        return r.outputs[0]
    def mix(f,a,b_):
        x=n.new('ShaderNodeMix'); x.data_type='RGBA'; val(x,0,f); val(x,6,a); val(x,7,b_); return x.outputs[2]
    def op(o,a,b_):
        x=n.new('ShaderNodeMath'); x.operation=o; x.use_clamp=True; val(x,0,a); val(x,1,b_); return x.outputs[0]
    big=noise(scale*.6,8,.65,dist=.4); mid=noise(scale*3,6,.62); fine=noise(scale*14,5,.7)
    bv=n.new('ShaderNodeBevel'); bv.samples=8; bv.inputs['Radius'].default_value=radius; ge=n.new('ShaderNodeNewGeometry'); dt=n.new('ShaderNodeVectorMath'); dt.operation='DOT_PRODUCT'; L(bv.outputs[0],dt.inputs[0]); L(ge.outputs['Normal'],dt.inputs[1])
    curve_=rng(dt.outputs['Value'],.997,.93,0,1); ao=n.new('ShaderNodeAmbientOcclusion'); ao.samples=12; ao.inputs['Distance'].default_value=.10; hide=rng(ao.outputs['AO'],.92,.42,0,1); open_=op('SUBTRACT',1.,hide)
    chips=op('MULTIPLY',op('MULTIPLY',curve_,open_),rng(mid,.40,.56,.15,1)); chips=op('MULTIPLY',chips,wear)
    lines=0
    if scratch:
        for rot in((.5,.2,.3),(1.3,.9,2.1),(2.2,1.7,.8)): x=rng(noise(scale*3.2,3,.6,(1,1,22),rot),.69,.74,0,1); lines=x if lines==0 else op('MAXIMUM',lines,x)
        lines=op('MULTIPLY',lines,rng(big,.45,.65,0,scratch*.6))
    grim=op('MULTIPLY',op('MAXIMUM',op('MULTIPLY',hide,1.),op('MULTIPLY',rng(big,.52,.75,0,.30),rng(mid,.4,.6,0,1))),dirt)
    c=lin(base); dark=tuple(x*.74 for x in c[:3])+(1,); tn=lin(tint) if tint else tuple(x*1.15 for x in c[:3])+(1,)
    col=mix(rng(mid,.3,.7,0,1),dark,c); col=mix(rng(big,.4,.65,0,.7),col,tn); col=mix(lines,col,lin(edge or base))
    if grain: gr=noise(scale*2.4,8,.7,grain,dist=.6); col=mix(rng(gr,.44,.60,gk,0),col,lin(grime))
    col=mix(chips,col,lin(edge or base)); col=mix(grim,col,lin(grime)); L(col,b.inputs['Base Color'])
    r=rng(mid,.3,.7,max(.08,rough-.09),rough+.12); r=op('ADD',r,op('MULTIPLY',rng(fine,.5,.8,0,1),.12)); r=op('SUBTRACT',r,op('MULTIPLY',chips,.14)); r=op('ADD',r,op('MULTIPLY',grim,.40)); L(r,b.inputs['Roughness'])
    if metallic>.5: L(op('SUBTRACT',metallic,op('MULTIPLY',grim,.45)),b.inputs['Metallic'])
    h=op('ADD',op('MULTIPLY',mid,dents),op('MULTIPLY',fine,micro or (.6 if cloth else .08 if metallic>.5 else .4))); h=op('SUBTRACT',h,op('MULTIPLY',lines,.25)); h=op('SUBTRACT',h,op('MULTIPLY',chips,.25))
    if grain: h=op('ADD',op('MULTIPLY',h,.4),op('MULTIPLY',rng(gr,.40,.62,0,1),.75))
    if cloth:
        w=n.new('ShaderNodeTexWave'); w.inputs['Scale'].default_value=cloth; w.inputs['Distortion'].default_value=1.; L(co.outputs['Object'],w.inputs['Vector']); h=op('ADD',h,op('MULTIPLY',w.outputs[0],.2))
    bp=n.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=.30; bp.inputs['Distance'].default_value=.022; L(h,bp.inputs['Height']); L(bp.outputs[0],b.inputs['Normal']); return m
def leather(name,base,edge,rough=.62,**k): return metal(name,base,rough,edge,grime='0c0805',metallic=0.,wear=.7,scratch=.5,scale=5,radius=.03,dents=.8)
def kit(col,hot,power=2.2):
    g=globals()
    g['steel']=metal('steel','a4a8ad',.23,'e8ebee',tint='a3a39c'); g['blued']=metal('blued','6a83a6',.25,'cfd8e2',tint='7d8796'); g['graph']=metal('graph','5a5b60',.30,'b4b4b4',tint='5c5650'); g['black']=metal('black','353436',.38,'8f8a84',tint='3a332d')
    g['gold']=metal('gold','bb9152',.23,'f0d59c',grime='1d1006',tint='8f6a3c',scale=4); g['bronze']=metal('bronze','8a6642',.29,'d3a877',grime='140b05',tint='6b4a30',scale=4)
    g['hide']=leather('hide','4a3222','8d6a4c'); g['cloth']=metal('cloth','2b2f38',.85,'565c68',metallic=0,wear=.4,scratch=0,scale=5,cloth=60,dents=.6); g['lit']=glow('lit',col,power,hot); g['pale']=steel
def swept(P,n=9):
    """An outline through points. A third value of 1 marks a sharp corner, everything between is one swing"""
    P=[(p[0],p[1],p[2] if len(p)>2 else 0) for p in P]; N=len(P); s=next((i for i in range(N) if P[i][2]),0); P=P[s:]+P[:s]+[P[s]]; out=[]; seg=[P[0]]
    for p in P[1:]:
        seg.append(p)
        if p[2] or p is P[-1]:
            out+=[(v.x,v.z) for v in curve([(q[0],0,q[1]) for q in seg],n)[:-1]] if len(seg)>2 else [(seg[0][0]+(seg[1][0]-seg[0][0])*i/4,seg[0][1]+(seg[1][1]-seg[0][1])*i/4) for i in range(4)]
            seg=[p]
    return out
flat=lambda x,z:(V((x,0,z)),V((0,-1,0)))
def lay(pts,f,h): return [p+n*h for p,n in (f(x,z) for x,z in pts)]
def roll(P,f,h,r,m,R,name='trim',close=True,flatk=.8,taper=None,mw=None):
    """A rolled edge or a raised line that follows the body"""
    Q=lay(P,f,h); bm=bmesh.new(); G=[]; N=len(Q)
    for i,q in enumerate(Q):
        a=Q[i-1] if (i or close) else q; b=Q[(i+1)%N] if (i<N-1 or close) else q; d=(b-a).normalized(); nn=f(*P[i])[1]; s=d.cross(nn).normalized(); k=r*(taper(i/(N-1)) if taper else 1)
        G.append([bm.verts.new(q+s*math.cos(w)*k+nn*math.sin(w)*k*flatk) for w in [2*pi*j/10 for j in range(10)]])
    for i in range(N if close else N-1):
        for j in range(10): bm.faces.new((G[i][j],G[i][(j+1)%10],G[(i+1)%N][(j+1)%10],G[(i+1)%N][j]))
    if not close: bm.faces.new(G[0]); bm.faces.new(G[-1])
    return put(name,bm,m,R,bevel=0,angle=70,mw=mw)
def plated(P,m,R,f=flat,h=.03,t=.06,trim=None,r=.026,second=None,rivets=0,rm=None,step=.08,mw=None,both=False,sharp=9,groove=True,puff=.035):
    """One piece of armour: a plate with a rolled trim on its edge, a groove beside it and rivets"""
    for s in((1,-1) if both else (1,)):
        O=swept(P,sharp); O=[(x*s,z) for x,z in O][::s]
        lv=[(0,h-.09),(0,h+t*.6),(.012,h+t)]+([(r*2.2,h+t),(r*2.2+.010,h+t-.014),(r*2.2+.024,h+t-.014),(r*2.2+.034,h+t)] if groove else [])
        o=stack(O,lv,m,R,bevel=.006); 
        if puff:
            bm=bmesh.new(); bm.from_mesh(o.data)
            for ax in(0,2):
                lo=min(v.co[ax] for v in bm.verts); hi=max(v.co[ax] for v in bm.verts); k=int((hi-lo)/.045)+1
                for i in range(1,k): c=V((0,0,0)); c[ax]=lo+(hi-lo)*i/k; nn=V((0,0,0)); nn[ax]=1; bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=c,plane_no=nn,dist=1e-4)
            e0=r*2.2+.04; Os=[V(p) for p in O]
            for v in bm.verts:
                if v.co.y<-(h+t*.9):
                    q=V((v.co.x,v.co.z)); d=min((q-(a+(b-a)*max(0,min(1,(q-a).dot(b-a)/max(1e-9,(b-a).length_squared))))).length for a,b in zip(Os,Os[1:]+Os[:1]))-e0
                    if d>0: v.co.y-=puff*min(1,d/.22)**.65
            bm.to_mesh(o.data); bm.free()
            for p_ in o.data.polygons: p_.use_smooth=True
            bend(o,f,9)
        elif f is not flat: bend(o,f,step)
        if mw: o.matrix_local=mw
        if trim: roll(inset([V(p) for p in O],r*.75),f,h+t,r,trim,R,mw=mw)
        if rivets:
            I=inset([V(p) for p in O],r*2+.055); L_=[0]
            for a,b in zip(I,I[1:]): L_.append(L_[-1]+(b-a).length)
            for k in range(rivets):
                w=L_[-1]*(k+.5)/rivets; i=max(j for j in range(len(L_)) if L_[j]<=w); p,nn=f(*I[i]); o=ball_(p+nn*(h+t),.021,nn,rm or gold,R)
                if mw: o.matrix_local=mw@o.matrix_basis
def ball_(p,q,nn,m,R): return turned([(q,-.01),(q*.95,q*.3),(q*.6,q*.7),(.001,q*.85)],m,R,14,'rivet',mw=M.Translation(p)@nn.to_track_quat('Z','Y').to_matrix().to_4x4(),bevel=0,angle=80)
def scroll(x,z,size,ang,turn,f,h,m,R,w=.012,arms=3,mw=None,side=1):
    """Engraver's leafwork: a stem that curls in, with smaller curls growing from it"""
    P=[]; a=ang; p=V((x,z)); n=46
    for i in range(n): P.append((p.x,p.y)); t=i/n; p=p+V((math.cos(a),math.sin(a)))*size*.062*(1-.72*t); a+=turn*(.035+.30*t**1.7)
    roll(P,f,h,w,m,R,'scroll',close=False,flatk=.7,taper=lambda t:(.45+1.1*math.sin(pi*min(1,t*1.05+.06))**.8)*(1-.35*t),mw=mw)
    if P: q,nn=f(*P[-1]); o=ball_(q+nn*h,w*1.7,nn,m,R); o.matrix_local=(mw or M.Identity(4))@o.matrix_basis
    if arms>0:
        for k in range(arms): i=5+k*8; dx,dz=P[i+1][0]-P[i][0],P[i+1][1]-P[i][1]; scroll(P[i][0],P[i][1],size*(.52-.09*k),math.atan2(dz,dx)-turn*.5,-turn,f,h,m,R,w*.75,0,mw)
def studio(root,tint,turn=(0,0,0),wide=4.2,aim=(0,0,0),lens=85,power=1.,wall='101114'):
    """Daylight as in the arena: a warm sun, blue sky above, brown ground below"""
    s=bpy.context.scene; root.rotation_euler=[math.radians(a) for a in turn]
    def lamp(p,sx,sy,e,c,to=(0,0,0)):
        l=D.lights.new('lamp','AREA'); l.shape='RECTANGLE'; l.size=sx; l.size_y=sy; l.energy=e*power; l.color=c[:3]; o=D.objects.new('lamp',l); s.collection.objects.link(o); o.location=p; o.rotation_euler=(V(to)-V(p)).to_track_quat('-Z','Y').to_euler()
    lamp((-3.8,-4.6,4.6),1.5,1.5,820,(1,.91,.78)); lamp((4.6,-.6,2.8),1.0,4.5,330,(.72,.84,1)); lamp((-4.2,2.0,1.2),.8,4,150,(.75,.86,1)); lamp((0,-9,.5),7,5,70,(.92,.95,1))
    w=D.worlds.new('w'); s.world=w; w.use_nodes=True; n=w.node_tree.nodes; L=w.node_tree.links.new; g=n.new('ShaderNodeTexCoord'); sp=n.new('ShaderNodeSeparateXYZ'); rr=n.new('ShaderNodeValToRGB'); L(g.outputs['Generated'],sp.inputs[0]); mr=n.new('ShaderNodeMapRange'); [setattr(mr.inputs[i+1],'default_value',v) for i,v in enumerate((-1,1,0,1))]; L(sp.outputs[2],mr.inputs[0]); L(mr.outputs[0],rr.inputs[0]); e=rr.color_ramp.elements
    e[0].color=(.050,.040,.032,1); e[1].color=(.16,.22,.32,1)
    for p,c in((.46,(.10,.085,.07,1)),(.50,(.46,.47,.48,1)),(.62,(.26,.32,.40,1))): q=e.new(p); q.color=c
    # a few clouds, so that polished parts have something to mirror
    no=n.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=2.4; no.inputs['Detail'].default_value=4; L(g.outputs['Generated'],no.inputs['Vector']); m2=n.new('ShaderNodeMapRange'); [setattr(m2.inputs[i+1],'default_value',v) for i,v in enumerate((.42,.60,.22,1.9))]; L(no.outputs[0],m2.inputs[0]); L(rr.outputs[0],n['Background'].inputs[0]); L(m2.outputs[0],n['Background'].inputs[1])
    bm=bmesh.new(); [bm.verts.new(p) for p in((-14,3.2,-12),(14,3.2,-12),(14,3.2,12),(-14,3.2,12))]; bm.faces.new(bm.verts); mt=D.materials.new('wall'); mt.use_nodes=True; n=mt.node_tree.nodes; L=mt.node_tree.links.new; n.remove(n['Principled BSDF']); e=n.new('ShaderNodeEmission'); g=n.new('ShaderNodeTexGradient'); g.gradient_type='SPHERICAL'; tc=n.new('ShaderNodeTexCoord'); mp=n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(.21,0,.23); L(tc.outputs['Object'],mp.inputs[0]); L(mp.outputs[0],g.inputs[0]); rr=n.new('ShaderNodeValToRGB'); t=lin(tint)
    rr.color_ramp.elements[0].color=lin('17181a'); rr.color_ramp.elements[1].color=tuple(x*.96+y*.006 for x,y in zip(lin('3b3c3f')[:3],t[:3]))+(1,); L(g.outputs[0],rr.inputs[0]); L(rr.outputs[0],e.inputs[0]); L(e.outputs[0],n['Material Output'].inputs[0]); o=put('wall',bm,mt,None,bevel=0)
    for a in('visible_diffuse','visible_glossy','visible_transmission'): setattr(o,a,a=='visible_transmission')
    c=D.cameras.new('cam'); co=D.objects.new('cam',c); s.collection.objects.link(co); c.lens=lens; c.sensor_width=36; co.location=(aim[0],-wide*lens/36,aim[2]); co.rotation_euler=(pi/2,0,0); s.camera=co
def shoot(path,samples=96,width=1344,bloom=.5):
    s=bpy.context.scene; r=s.render; r.engine='CYCLES'; s.cycles.device='GPU'; s.cycles.samples=samples; s.cycles.use_adaptive_sampling=True; s.cycles.adaptive_threshold=.015; s.cycles.use_denoising=True; s.cycles.denoiser='OPENIMAGEDENOISE'; s.cycles.max_bounces=10; s.cycles.transmission_bounces=10; s.cycles.sample_clamp_indirect=8
    r.resolution_x=width; r.resolution_y=width*5//6; r.resolution_percentage=100; r.film_transparent=False
    s.view_settings.look='None'; s.view_settings.view_transform='AgX'; s.view_settings.look='AgX - High Contrast'; s.view_settings.exposure=.58
    r.image_settings.file_format='PNG'; r.image_settings.color_mode='RGB'; r.filepath=path
    if s.compositing_node_group is None or 'bloom' not in s.compositing_node_group.name:
        g=D.node_groups.new('bloom','CompositorNodeTree'); g.interface.new_socket('Image',in_out='OUTPUT',socket_type='NodeSocketColor'); rl=g.nodes.new('CompositorNodeRLayers'); gl=g.nodes.new('CompositorNodeGlare'); ou=g.nodes.new('NodeGroupOutput')
        g.links.new(rl.outputs['Image'],gl.inputs['Image']); g.links.new(gl.outputs['Image'],ou.inputs[0]); s.compositing_node_group=g
        for k,v in (('Type','Bloom'),('Threshold',2.0),('Strength',.10),('Size',.45)):
            try: gl.inputs[k].default_value=v
            except Exception as e: print('glare',k,e)
    bpy.ops.render.render(write_still=True)
