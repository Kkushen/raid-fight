import bpy, math, random, sys
from mathutils import Vector, Matrix, noise
C=bpy.context
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=C.scene; s.render.engine='CYCLES'; s.cycles.device='CPU'; s.cycles.samples=int(140); s.cycles.use_denoising=True
    try: s.cycles.denoiser='OPENIMAGEDENOISE'
    except Exception as e: print(e)
    s.render.film_transparent=True; s.render.resolution_x=768; s.render.resolution_y=640
    s.view_settings.view_transform='AgX'; 
    try: s.view_settings.look='AgX - Medium High Contrast'
    except Exception as e: print(e)
    s.cycles.max_bounces=8; s.cycles.transmission_bounces=8
    global ROOT
    ROOT=bpy.data.objects.new('root',None); s.collection.objects.link(ROOT)
def rgb(h): 
    f=lambda x:(x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4)
    return tuple(f(int(h[i:i+2],16)/255) for i in(0,2,4))+(1,)
def mat(name,base,metal=0.,rough=.4,worn=None,dirt=None,bump=.25,scale=6,emit=None,power=0,trans=0,ior=1.45,streak=(1,1,1),coat=0):
    power*=.4 # a hint of light, not a lamp
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; n=t.nodes; l=t.links
    b=n['Principled BSDF']; b.inputs['Metallic'].default_value=metal; b.inputs['Roughness'].default_value=rough
    b.inputs['Transmission Weight'].default_value=trans; b.inputs['IOR'].default_value=ior; b.inputs['Coat Weight'].default_value=coat
    co=n.new('ShaderNodeTexCoord'); mp=n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=streak; l.new(co.outputs['Object'],mp.inputs['Vector'])
    no=n.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=scale; no.inputs['Detail'].default_value=9; no.inputs['Roughness'].default_value=.62; l.new(mp.outputs[0],no.inputs['Vector'])
    ramp=n.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].position=.32; ramp.color_ramp.elements[1].position=.68
    ramp.color_ramp.elements[0].color=dirt or tuple(c*.45 for c in base[:3])+(1,); ramp.color_ramp.elements[1].color=base
    l.new(no.outputs['Fac'],ramp.inputs[0]); col=ramp.outputs[0]
    if worn: # bright edges, dark creases
        g=n.new('ShaderNodeNewGeometry'); r2=n.new('ShaderNodeValToRGB'); r2.color_ramp.elements[0].position=.505; r2.color_ramp.elements[1].position=.58; l.new(g.outputs['Pointiness'],r2.inputs[0])
        mx=n.new('ShaderNodeMix'); mx.data_type='RGBA'; l.new(r2.outputs[0],mx.inputs[0]); l.new(col,mx.inputs[6]); mx.inputs[7].default_value=worn; col=mx.outputs[2]
    ao=n.new('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value=.18; ao.samples=8
    mu=n.new('ShaderNodeMix'); mu.data_type='RGBA'; mu.blend_type='MULTIPLY'; mu.inputs[0].default_value=.75 if not trans else 0; l.new(col,mu.inputs[6]); l.new(ao.outputs['Color'],mu.inputs[7]); col=mu.outputs[2]
    l.new(col,b.inputs['Base Color'])
    bp=n.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=bump; bp.inputs['Distance'].default_value=.04; l.new(no.outputs['Fac'],bp.inputs['Height']); l.new(bp.outputs[0],b.inputs['Normal'])
    rr=n.new('ShaderNodeMapRange'); rr.inputs[3].default_value=max(.05,rough-.14); rr.inputs[4].default_value=min(1,rough+.18); l.new(no.outputs['Fac'],rr.inputs[0]); l.new(rr.outputs[0],b.inputs['Roughness'])
    if emit: b.inputs['Emission Color'].default_value=emit; b.inputs['Emission Strength'].default_value=power
    return m
def obj(name,v,f,m,smooth=True,sub=0,bevel=0,parent=None):
    me=bpy.data.meshes.new(name); me.from_pydata([tuple(x) for x in v],[],f); me.validate(); me.update()
    o=bpy.data.objects.new(name,me); C.scene.collection.objects.link(o); o.parent=parent or ROOT; me.materials.append(m)
    # outward normals
    import bmesh; bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free()
    if bevel: b=o.modifiers.new('b','BEVEL'); b.width=bevel; b.segments=3; b.limit_method='ANGLE'; b.angle_limit=.5
    if sub: s=o.modifiers.new('s','SUBSURF'); s.levels=s.render_levels=sub
    if smooth:
        for p in me.polygons: p.use_smooth=True
        if not sub:
            me.set_sharp_from_angle(angle=math.radians(38))
    return o
def tube(path,rad,m,n=16,flat=1.,twist=0.,ridge=0.,ridges=0,close=False,up=Vector((0,1,0)),name='tube',sub=0):
    """rad: a number or f(t). flat squashes along up. ridges: rope-like."""
    P=[Vector(p) for p in path]; N=len(P); v=[];f=[]
    for i,p in enumerate(P):
        a=P[(i-1)%N] if close or i else P[0]; b=P[(i+1)%N] if close or i<N-1 else P[-1]
        d=(b-a).normalized(); s=d.cross(up); s=s.normalized() if s.length>1e-4 else Vector((1,0,0)); u=s.cross(d).normalized()
        t=i/(N-1 if not close else N); r=rad(t) if callable(rad) else rad
        for k in range(n):
            w=2*math.pi*k/n; q=r*(1+ridge*math.cos(ridges*(w+twist*t*2*math.pi)) if ridges else r and 1)
            if not ridges: q=r
            v.append(p+s*(math.cos(w)*q)+u*(math.sin(w)*q*flat))
    for i in range(N if close else N-1):
        for k in range(n): f.append((i*n+k,i*n+(k+1)%n,((i+1)%N)*n+(k+1)%n,((i+1)%N)*n+k))
    if not close: f+=[tuple(range(n))[::-1],tuple(range((N-1)*n,N*n))]
    return obj(name,v,f,m,sub=sub)
def lathe(prof,m,n=64,axis='Z',name='lathe',wave=0,waves=0,at=(0,0,0),sub=0):
    v=[];f=[];L=len(prof)
    for r,z in prof:
        for k in range(n):
            w=2*math.pi*k/n; q=r*(1+wave*math.cos(waves*w))
            c=(q*math.cos(w),q*math.sin(w),z) if axis=='Z' else (q*math.cos(w),-z,q*math.sin(w))
            v.append(Vector(c)+Vector(at))
    for i in range(L-1):
        for k in range(n): f.append((i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k))
    return obj(name,v,f,m,sub=sub)
def spline(pts,n=60,close=False):
    P=[Vector(p) for p in pts]; out=[]; L=len(P); segs=L if close else L-1
    for i in range(segs):
        g=lambda j: P[j%L] if close else P[max(0,min(L-1,j))]
        a,b,c,d=g(i-1),g(i),g(i+1),g(i+2); k=max(2,n//segs)
        for s in range(k):
            t=s/k; out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    if not close: out.append(P[-1])
    return out
def plate(outline,m,depth=.1,dome=0.,rings=1,at=(0,0,0),bevel=.02,name='plate'):
    """a flat shape in XZ facing -Y, domed towards the viewer"""
    O=[Vector((p[0],0,p[1])) for p in outline]; c=sum(O,Vector())/len(O); v=[];f=[];n=len(O); A=Vector(at)
    v+=[p+Vector((0,depth,0))+A for p in O]
    for i in range(rings+1):
        s=1-i/(rings+1) if rings>1 else 1
        if rings==1 and i==1: break
        v+=[c+(p-c)*s+Vector((0,-dome*(1-s*s),0))+A for p in O]
    R=(len(v)//n)
    f.append(tuple(range(n)))
    for i in range(R-1):
        for k in range(n): f.append((i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k))
    if dome and rings>1:
        v.append(c+Vector((0,-dome,0))+A); f+=[((R-1)*n+k,(R-1)*n+(k+1)%n,len(v)-1) for k in range(n)]
    else: f.append(tuple(range((R-1)*n,R*n))[::-1])
    return obj(name,v,f,m,bevel=bevel)
def crystal(at,way,length,r,m,sides=6,seed=0,tip=.35,flat=1.):
    rnd=random.Random(seed); w=Vector(way).normalized(); s=w.orthogonal().normalized(); u=w.cross(s); A=Vector(at); v=[]
    J=[1+rnd.uniform(-.22,.22) for _ in range(sides)]
    for h,q in((0,.75),(length*(1-tip),1.)):
        for k in range(sides): a=2*math.pi*k/sides; v.append(A+w*(h*(1+(J[k]-1)*.5 if h else 1))+(s*math.cos(a)+u*math.sin(a)*flat)*r*q*J[k])
    v.append(A+w*length+s*r*rnd.uniform(-.3,.3)); f=[tuple(range(sides))]+[(k,(k+1)%sides,sides+(k+1)%sides,sides+k) for k in range(sides)]+[(sides+k,sides+(k+1)%sides,2*sides) for k in range(sides)]
    return obj('crystal',v,f,m,smooth=False,bevel=r*.05)
def ball(at,r,m,squash=(1,1,1),n=48):
    v=[];f=[];R=n//2
    for i in range(R+1):
        a=math.pi*i/R
        for k in range(n): b=2*math.pi*k/n; v.append(Vector(at)+Vector((math.sin(a)*math.cos(b)*r*squash[0],math.sin(a)*math.sin(b)*r*squash[1],math.cos(a)*r*squash[2])))
    for i in range(R):
        for k in range(n): f.append((i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k))
    o=obj('ball',v,f,m); 
    import bmesh; bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o
def gem(at,r,m,h=.5,sides=8,face='Y',oval=1.):
    """a cut stone that looks at the viewer"""
    v=[];f=[];A=Vector(at)
    lay=[(.55,h*.62),(.86,h*.42),(1.,.0),(.5,-h*.8)]
    for li,(q,y) in enumerate(lay):
        for k in range(sides): a=2*math.pi*(k+(.5 if li==1 else 0))/sides; v.append(A+Vector((math.cos(a)*r*q,-y*r,math.sin(a)*r*q*oval)))
    f.append(tuple(range(sides)))
    s=sides
    for k in range(s): 
        n=(k+1)%s
        f+=[(k,n,s+k),(n,s+n,s+k),(s+k,s+n,2*s+n),(s+k,2*s+n,2*s+k) ,(2*s+k,2*s+n,3*s+n,3*s+k)]
    f.append(tuple(range(3*s,4*s)))
    return obj('gem',v,f,m,smooth=False,bevel=r*.015)
def light(at,col,power,size=3,to=(0,0,0)):
    d=bpy.data.lights.new('l','AREA'); d.energy=power; d.size=size; d.color=col[:3]; o=bpy.data.objects.new('l',d); C.scene.collection.objects.link(o); o.location=at; o.rotation_euler=(Vector(to)-Vector(at)).to_track_quat('-Z','Y').to_euler(); return o
def glow(at,col,power,r=.1):
    d=bpy.data.lights.new('p','POINT'); d.energy=power; d.color=col[:3]; d.shadow_soft_size=r; o=bpy.data.objects.new('p',d); C.scene.collection.objects.link(o); o.location=at; o.parent=ROOT
def studio(rim,wide=4.6,turn=(0,0,0)):
    ROOT.rotation_euler=[math.radians(a) for a in turn]
    w=bpy.data.worlds.new('w'); C.scene.world=w; w.use_nodes=True; n=w.node_tree.nodes; l=w.node_tree.links
    g=n.new('ShaderNodeTexGradient'); co=n.new('ShaderNodeTexCoord'); mp=n.new('ShaderNodeMapping'); mp.inputs['Rotation'].default_value=(0,math.radians(90),0); l.new(co.outputs['Generated'],mp.inputs[0]); l.new(mp.outputs[0],g.inputs[0])
    r=n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color=(.05,.052,.06,1); r.color_ramp.elements[1].color=(.42,.45,.52,1); l.new(g.outputs[0],r.inputs[0]); l.new(r.outputs[0],n['Background'].inputs[0]); n['Background'].inputs[1].default_value=.55
    light((-3.4,-4.2,4.6),(1,.94,.86),430,3.4); light((3.8,1.6,2.2),rim,230,3); light((-3.6,2.2,-1.2),rim,90,3); light((1.5,-5,-3),(.8,.85,.95),120,5); light((-1.5,-7,1),(1,1,1),150,5)
    cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); C.scene.collection.objects.link(co); co.location=(0,-11,0); co.rotation_euler=(math.pi/2,0,0); cam.sensor_width=36; cam.lens=36*11/wide; C.scene.camera=co
def shoot(name): C.scene.render.filepath=f'/tmp/items/{name}.png'; C.scene.render.image_settings.color_mode='RGBA'; bpy.ops.render.render(write_still=True)
