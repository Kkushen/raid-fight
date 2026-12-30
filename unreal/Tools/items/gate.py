"""Blender -b -P gate.py to render the opening set. Optional slot numbers after --."""
import math
from pathlib import Path
import runpy
import sys
import bpy
from mathutils import Vector, Matrix

here = Path(__file__).resolve().parent
items = runpy.run_path(str(here / 'names.py'))['SETS']['brannoch']
out = here.parents[1] / 'Interface' / 'Gear'
out.mkdir(parents=True, exist_ok=True)
data = bpy.data


def material(name, color, metal, rough, glow=0):
    m = data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes.get('Principled BSDF').inputs
    p['Base Color'].default_value = (*color, 1)
    p['Metallic'].default_value = metal
    p['Roughness'].default_value = rough
    p['Emission Color'].default_value = (*color, 1)
    p['Emission Strength'].default_value = glow
    return m


alloy = material('Titanium', (.29, .36, .44), .82, .27)
shell = material('Ceramic', (.72, .67, .55), .46, .32)
carbon = material('Graphite', (.035, .053, .079), .64, .33)
trim = material('Copper', (.62, .26, .075), .79, .29)
power = material('Glass', (.03, .76, 1), .2, .22, 3)
hide = material('Leather', (.15, .068, .038), .08, .53)
weave = material('Weave', (.034, .13, .16), .17, .58)


def link(name, block):
    obj = data.objects.new(name, block)
    scene.collection.objects.link(obj)
    return obj


def loft(rows, mat, bevel=.04, closed=False):
    n = len(rows[0])
    count = len(rows)
    faces = []
    for i in range(count if closed else count - 1):
        a, b = n*i, n*((i+1) % count)
        for j in range(n):
            k = (j+1) % n
            faces.append((a+j, a+k, b+k, b+j))
    if not closed:
        faces.extend([tuple(reversed(range(n))), tuple(range((count-1)*n, count*n))])
    mesh = data.meshes.new(mat.name)
    mesh.from_pydata([v for row in rows for v in row], [], faces)
    mesh.materials.append(mat)
    mesh.update()
    obj = link(mat.name, mesh)
    mod = obj.modifiers.new('Milled edge', 'BEVEL')
    mod.width, mod.segments, mod.harden_normals = bevel, 3, True
    obj.modifiers.new('Plane normals', 'WEIGHTED_NORMAL')
    return obj


def plate(points, y, d, mat, bevel=.04):
    area = sum(x*w-z*v for (x,z),(v,w) in zip(points, points[1:]+points[:1]))
    if area < 0:
        points = points[::-1]
    return loft([[(x,t,z) for x,z in points] for t in (y+d/2, y-d/2)], mat, bevel)


def box(x, y, z, w, d, h, mat, bevel=.035):
    return plate([(x+s*w/2, z+t*h/2) for s,t in ((-1,-1),(1,-1),(1,1),(-1,1))], y,d,mat,bevel)


def casing(x, profile, mat, n=12, bevel=.035):
    angles = [(j+.5)*math.tau/n for j in range(n)]
    return loft([[(x+w*math.cos(a), y+h*math.sin(a), z) for a in angles]
                 for z,w,h,y in profile], mat, bevel)


def hoop(radius, width, depth, y, mat, n=48, z=0):
    rows = []
    for i in range(n):
        a = i*math.tau/n
        rows.append([(r*math.cos(a), y+t*depth/2, z+r*math.sin(a))
                     for r,t in ((radius-width,-1),(radius,-1),(radius,1),(radius-width,1))])
    return loft(rows, mat, .026, True)


def weapon(i):
    if i == 0:
        plate([(-1.35,1.42),(-1,1.8),(1,1.8),(1.35,1.42),(1.15,-.94),(0,-1.85),(-1.15,-.94)],0,.4,carbon,.11)
        for s in (-1,1):
            plate([(s*x,z) for x,z in [(.09,1.66),(.94,1.66),(1.28,1.35),(1.14,.28),(.09,-.5)]],-.26,.22,shell,.07)
            plate([(s*x,z) for x,z in [(.08,-.63),(1.13,.14),(1,-.9),(.08,-1.62)]],-.24,.16,alloy)
            plate([(s*x,z) for x,z in [(.12,-.38),(1.18,.4),(1.19,.58),(.12,-.17)]],-.39,.06,trim)
        box(0,-.34,.9,.085,.06,1.24,power)
    elif i == 1:
        box(0,0,-.65,.3,.3,3.55,carbon)
        box(0,0,1.1,2.1,.83,1.04,alloy,.12)
        for s in (-1,1):
            box(s*1.04,0,1.1,.34,1,1.32,shell,.09)
            box(s*.73,0,1.1,.15,.94,1.18,trim)
        box(0,-.43,1.1,1.22,.13,.29,carbon)
        box(0,-.505,1.1,.83,.03,.075,power)
        box(0,0,-2.36,.41,.41,.22,trim)
    elif i == 2:
        for s in (-1,1):
            y = s*.23
            plate([(s*x,z) for x,z in [(-.48,-.64),(-.07,-.73),(1.64,1.37),(1.88,2.04),(.96,1.56)]],y,.22,alloy)
            plate([(s*x,z) for x,z in [(-.05,-.73),(1.65,1.37),(1.88,2.04),(-.23,-.52)]],y-.12,.04,shell,.01)
            plate([(s*x,z) for x,z in [(-1.58,-1.88),(-1.36,-2.05),(-.22,-.62),(-.46,-.42)]],y,.29,carbon)
            plate([(s*x,z) for x,z in [(-.96,-.29),(-.86,-.11),(.26,-.98),(.16,-1.14)]],y,.38,trim)
    elif i == 3:
        box(0,0,0,.26,.23,1.35,carbon)
        for s in (-1,1):
            plate([(x,s*z) for x,z in [(-.25,.41),(.2,.41),(.31,1.4),(1.19,2.6),(.6,2.32),(-.36,1.29)]],0,.31,alloy)
            plate([(x,s*z) for x,z in [(-.32,1.12),(-.22,.58),(.16,.67),(.67,1.93)]],-.17,.13,shell)
            box(0,0,s*.48,.56,.47,.19,trim)
            hoop(.24,.11,.38,0,trim,16,s*2.39).location.x=.94
        box(1.13,0,0,.035,.035,4.84,power)
    else:
        box(0,0,-1.01,.22,.21,3.6,carbon)
        for s in (-1,1):
            plate([(s*x,z) for x,z in [(.03,.07),(.81,1.15),(.72,2.05),(.39,1.32),(.03,.89)]],0,.32,shell)
        hoop(.47,.115,.39,0,trim,8,1.55)
        plate([(0,2.08),(.19,1.55),(0,1.09),(-.19,1.55)],0,.27,power)
        box(0,0,.14,.46,.39,.29,trim)


def rim(z, w, h, depth, mat, x=0, thickness=.09):
    rows = []
    for j in range(32):
        a = j*math.tau/32
        rows.append([(x+(w-r)*math.cos(a), (h-r)*math.sin(a), z+t*depth)
                     for r,t in ((0,-1),(0,0),(thickness,0),(thickness,-1))])
    return loft(rows, mat, .016, True)


def armour(i):
    m = (shell, hide, weave)[(i-5)%3]
    if i < 8:
        casing(0,[(-1.44,.95,.56,0),(-.83,.8,.55,0),(.29,1.21,.78,0),(1.05,1.24,.58,0),(1.25,.56,.45,0)],m)
        rim(1.48,.61,.485,.32,carbon)
        rim(1.49,.62,.49,.055,trim)
        casing(0,[(1.24,.52,.41,0),(1.26,.52,.41,0)],carbon)
        casing(0,[(-1.17,.97,.65,0),(-.84,.93,.63,0)],carbon)
        box(0,-.66,-1,.58,.13,.29,trim)
        for s in (-1,1):
            shoulder = casing(0,[(-.47,.53,.61,0),(-.28,.56,.64,0),(.31,.48,.56,0),(.52,.27,.39,0)],carbon if i==6 else alloy,8)
            shoulder.location = (1.30*s,0,.68)
            shoulder.rotation_euler.y = -.32*s
            band = rim(-.28,.55,.63,.08,trim if i==5 else carbon)
            band.location = shoulder.location
            band.rotation_euler.y = shoulder.rotation_euler.y
            plate([(s*x,z) for x,z in [(.04,.66),(.94,.97),(1.09,.32),(.04,-.3)]],-.69,.23,alloy if i==5 else m,.075)
            plate([(s*x,z) for x,z in [(.11,-.36),(1,.16),(.94,-.08),(.11,-.59)]],-.71,.1,trim if i!=7 else shell)
        box(0,-.83,.26,.081,.05,.51,power)
        if i==7:
            casing(0,[(-2.44,1.26,.78,0),(-1.09,.89,.54,0)],weave)
    else:
        for s in (-1,1):
            x=s*.48
            casing(x,[(-1.69,.29,.29,0),(-.16,.41,.42,0),(1.62,.52,.52,0)],carbon)
            casing(x,[(.22,.42,.45,0),(1.38,.55,.57,0)],m)
            casing(x,[(-1.99,.41,.72,-.26),(-1.72,.42,.74,-.27),(-1.42,.34,.38,-.02)],carbon)
            casing(x,[(-1.61,.35,.36,0),(-.47,.45,.46,0)],m if i!=10 else alloy)
            casing(x,[(-.63,.47,.48,0),(-.49,.47,.48,0)],trim)
            plate([(x+a,z) for a,z in [(-.36,.24),(0,.44),(.36,.24),(.25,-.29),(0,-.45),(-.25,-.29)]],-.4,.26,alloy if i!=8 else shell,.07)
        casing(0,[(1.25,.94,.52,0),(1.76,.94,.57,0)],m)
        rim(1.87,1,.64,.27,carbon)
        box(0,-.64,1.68,.56,.12,.19,trim)


def relic(i):
    if i in (11,12):
        hoop(1,.21,.58,0,alloy if i==11 else trim)
        hoop(1.018,.12,.12,-.22,trim if i==11 else carbon)
        if i==11:
            box(0,0,.98,1.02,.85,.39,carbon,.11)
            hoop(.34,.13,.19,-.46,trim,12,.94)
        else:
            box(0,0,.96,.93,.76,.27,shell,.07)
            box(0,-.39,.96,.57,.06,.085,power)
    elif i==13:
        casing(0,[(-2,.02,.02,0),(-1.1,.23,.23,0),(1.11,.26,.26,0),(1.34,.69,.69,0),(1.62,.69,.69,0)],alloy,8)
        casing(0,[(.65,.33,.33,0),(.98,.33,.33,0)],trim,8)
        hoop(.39,.11,.21,0,trim,16,.22).rotation_euler.x=math.pi/2
    else:
        # A compact resonator with a flared metal bell.
        casing(0,[(-1.58,.27,.27,0),(-1.16,.38,.38,0),(.19,.52,.52,0),(.98,1.04,1.04,0),(1.13,1.04,1.04,0)],alloy,12)
        rim(1.32,1.08,1.08,.23,trim)
        rim(1.29,1,1,.21,carbon,thickness=.85)
        rim(1.31,.45,.45,.09,power)
        rim(1.36,.34,.34,.12,alloy)
        casing(0,[(1.28,.26,.26,0),(1.31,.26,.26,0)],carbon)
        for z,r,mat in [(-1.32,.41,trim),(-.33,.58,trim),(-.09,.56,power),(1.04,1.09,trim)]:
            band = hoop(r,.12,.13,0,mat,12)
            band.rotation_euler.x=math.pi/2
            band.location.z=z
        for x in (-.22,0,.22):
            box(x,-.48,-.77,.093,.083,.46,carbon)


def render(i):
    global scene
    scene = data.scenes.new(items[i])
    scene.world = data.worlds.new('Studio')
    scene.world.color = (.26,.31,.4)
    if i<5:
        weapon(i)
    elif i<11:
        armour(i)
    else:
        relic(i)
    cam = link('Lens', data.cameras.new('Studio'))
    scene.camera = cam
    cam.data.type = 'ORTHO'
    cam.location = (4,-10,6 if i>=11 else 2.8)
    cam.rotation_euler = (-cam.location).to_track_quat('-Z','Y').to_euler()
    rot = Matrix.Rotation(math.radians([ -9,35,0,36,32,0,0,0,0,0,0,-28,28,-34,32][i]),4,'Y')
    view = cam.rotation_euler.to_matrix().transposed()
    points = []
    for obj in scene.objects:
        if obj.type != 'MESH':
            continue
        model = rot @ Matrix.Translation(obj.location) @ obj.rotation_euler.to_matrix().to_4x4()
        obj.matrix_world = model
        points.extend(view @ (model @ v.co) for v in obj.data.vertices)
    lo, hi = [Vector([fn(p[j] for p in points) for j in range(3)]) for fn in (min,max)]
    cam.data.ortho_scale = max((hi-lo).xy)*1.07
    cam.location += view.transposed() @ ((hi+lo)/2)
    for pos, energy, color, size in [
        ((-4,-4,6),920,(1,.89,.77),4), ((4,1,4),1250,(.58,.83,1),3),
        ((-2,3,-2),710,(1,.48,.21),2), ((3,-5,0),370,(.7,.83,1),4)]:
        light = link('Softbox', data.lights.new('Softbox','AREA'))
        light.location = pos
        light.rotation_euler = (-light.location).to_track_quat('-Z','Y').to_euler()
        light.data.energy, light.data.color, light.data.size = energy,color,size
    r = scene.render
    r.engine = 'CYCLES'
    scene.cycles.samples = 8
    scene.cycles.use_denoising = True
    r.resolution_x = r.resolution_y = 400
    r.resolution_percentage = 100
    r.film_transparent = True
    r.image_settings.file_format = 'PNG'
    r.image_settings.color_mode = 'RGBA'
    r.filepath = str(out / (items[i].lower().replace(' ','_')+'.png'))
    bpy.ops.render.render(write_still=True,scene=scene.name)
    return scene


if __name__ == '__main__':
    slots = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for slot in map(int, slots or range(len(items))):
        render(slot)
