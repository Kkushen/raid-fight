"""Puts the models of gear.py on their painted cards: card.py RENDERS OUT [WIDTH]. Existing files newer than their render stay."""
import os,pathlib,sys,zlib
from concurrent.futures import ProcessPoolExecutor
import math,random,numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageFont,ImageChops,ImageEnhance
W,H=768,640
def noise(seed,oct=5):
    r=np.random.default_rng(seed); a=np.zeros((H,W),np.float32)
    for o in range(oct):
        n=3*2**o; g=Image.fromarray((r.random((n,n+1))*255).astype('uint8')).resize((W,H),Image.BICUBIC); a+=np.asarray(g,np.float32)/255/2**o
    return (a-a.min())/(a.max()-a.min())
def engrave(kind,seed):
    S=2; im=Image.new('L',(W*S,H*S),0); d=ImageDraw.Draw(im); cx,cy=W*S//2,H*S//2; rnd=random.Random(seed)
    def ring(r,w=2): d.ellipse([cx-r,cy-r,cx+r,cy+r],outline=255,width=w*S)
    R=[270,250,196]; [ring(r*S,w) for r,w in zip(R,(2,1,1))]
    n={'ice':6,'wood':8,'moon':12,'fang':5,'blood':3,'rot':7}[kind]
    P=[(cx+math.cos(2*math.pi*i/n-math.pi/2)*250*S,cy+math.sin(2*math.pi*i/n-math.pi/2)*250*S) for i in range(n)]
    k=2 if n>4 else 1
    for i in range(n): d.line([P[i],P[(i+k)%n]],fill=200,width=S)
    for i in range(72):
        a=2*math.pi*i/72; q=270 if i%3 else 282; d.line([(cx+math.cos(a)*258*S,cy+math.sin(a)*258*S),(cx+math.cos(a)*q*S*.985,cy+math.sin(a)*q*S*.985)],fill=170,width=S)
    for i in range(n): # small runes between the rings
        a=2*math.pi*(i+.5)/n; x,y=cx+math.cos(a)*223*S,cy+math.sin(a)*223*S; pts=[(x+rnd.uniform(-13,13)*S,y+rnd.uniform(-17,17)*S) for _ in range(4)]; d.line(pts,fill=230,width=2*S); 
    return np.asarray(im.resize((W,H),Image.LANCZOS),np.float32)/255
def oil(im,r=2):
    # flat patches with firm borders, as if laid down with a brush: the calmest of four corners (Kuwahara)
    a=np.asarray(im.convert('RGB'),np.float32); l=a.mean(2); k=r+1
    def box(x): 
        p=np.pad(x,((k,0),(k,0))+((0,0),)*(x.ndim-2),'edge').cumsum(0).cumsum(1); return (p[k:,k:]-p[:-k,k:]-p[k:,:-k]+p[:-k,:-k])/k**2
    m=box(a); s=box(l*l)-box(l)**2; best=None
    for dy,dx in((0,0),(r,0),(0,r),(r,r)):
        mm=np.roll(m,(-dy,-dx),(0,1)); ss=np.roll(s,(-dy,-dx),(0,1))
        if best is None: best,low=mm.copy(),ss.copy()
        else: q=ss<low; best[q]=mm[q]; low[q]=ss[q]
    return best
def art(name,kind,col,seed,src='.'):
    c=np.array(col,np.float32)/255; it=Image.open(f'{src}/{name}.png').convert('RGBA'); it=it.resize((int(W*.93),int(H*.93)),Image.LANCZOS); full=Image.new('RGBA',(W,H)); full.paste(it,((W-it.width)//2,(H-it.height)//2))
    if name.startswith('tooth'): full=Image.new('RGBA',(W,H)); full.paste(it,((W-it.width)//2,0))
    if kind=='rot' and name=='staff_of_slow_rot': full=Image.new('RGBA',(W,H)); big=it.resize((W,H)); full.paste(big,(0,0))
    al=np.asarray(full.getchannel('A'),np.float32)/255; rgb=np.asarray(full.convert('RGB'),np.float32)/255
    yy,xx=np.mgrid[0:H,0:W].astype(np.float32); d=np.hypot((xx-W/2)/W,(yy-H/2)/H*.9)
    n=noise(seed); n2=noise(seed+9)
    base=np.clip(.20-.26*d,.035,1)*(.72+.56*n); bg=np.stack([base*1.0,base*1.02,base*1.07],-1)
    # coloured light behind it
    sm=lambda r,a=al: np.asarray(Image.fromarray((np.clip(a,0,1)*255).astype('uint8')).resize((W//4,H//4)).filter(ImageFilter.GaussianBlur(r/4)).resize((W,H),Image.BICUBIC),np.float32)/255
    halo=sm(60)*.42+sm(18)*.26; bg+=(halo*(.35+.95*n2))[...,None]*c
    e=engrave(kind,seed); bg+=(e*(.10+.42*np.clip(1.25-abs(d-.42)*4,0,1)*n2+.55*halo))[...,None]*(c*.7+.3)
    # wisps: thin veins where two noises cross
    v=np.exp(-(abs(noise(seed+3,4)-.5)/.011)**1)*np.clip(sm(34)*2.4-.25,0,1)*(.35+n); bg+=(v*.95)[...,None]*(c*.75+.25)
    g=np.asarray(Image.fromarray((np.clip(v,0,1)*255).astype('uint8')).filter(ImageFilter.GaussianBlur(7)),np.float32)/255; bg+=(g*.9)[...,None]*c
    sh=np.roll(sm(14),(16,10),(0,1)); bg*=(1-.55*sh)[...,None]
    # the thing: painted, more contrast, coloured edge
    o=oil(full,2)/255; o=o*.72+rgb*.28; l=o.mean(2,keepdims=True); o=l+(o-l)*1.02; o=np.clip(o,0,1); o=(o*o*(3-2*o)*.6+o*.4)*.94
    edge=np.clip(al-np.roll(np.roll(sm(5),4,0),-4,1),0,1)*al; o+=(edge*.5)[...,None]*(c*.7+.3)
    out=bg*(1-al[...,None])+o*al[...,None]
    rnd=random.Random(seed); sp=Image.new('L',(W,H),0); q=ImageDraw.Draw(sp)
    for _ in range(38):
        a=rnd.uniform(0,6.28); r=rnd.gauss(230,70); x,y=W/2+math.cos(a)*r*1.15,H/2+math.sin(a)*r; L=rnd.uniform(2,11); w=a+rnd.uniform(-.4,.4)+.5; q.line([(x,y),(x+math.cos(w)*L,y+math.sin(w)*L)],fill=rnd.randint(110,255),width=rnd.choice((1,2,2,3)))
    s=np.asarray(sp,np.float32)/255; b=np.asarray(sp.filter(ImageFilter.GaussianBlur(5)),np.float32)/255; out+=(s*.9)[...,None]*(c*.5+.5)+(b*1.6)[...,None]*c
    hot=np.clip(out.max(2)-.78,0,1)*al; bl=np.asarray(Image.fromarray((np.clip(hot*3,0,1)*255).astype('uint8')).filter(ImageFilter.GaussianBlur(16)),np.float32)/255; out+=(bl*.2)[...,None]*c
    out=np.where(out>.7,.7+.3*np.tanh((out-.7)/.3),out)
    im=Image.fromarray((np.clip(out,0,1)*255).astype('uint8')); return im.filter(ImageFilter.UnsharpMask(1.6,70,2))
KIND=dict(stew='wood',potions='blood',salts='moon',ale='wood',old='wood',brannoch='fang',morvane='blood',ysolde='ice',gravemaw='rot',voltharax='moon',ashka='moon',gorrum='wood',halvard='ice',ordane='wood',osric='rot',brothers='blood',nettle='wood',lisbeth='moon')
def known():
    """name of the file: engraving and light, by the boss it comes from"""
    src=(pathlib.Path(__file__).parent/'gear.py').read_text(); ns={}; i=src.index('SETS=['); exec(src[i:src.index('def filed')],ns)
    exec(src[src.index('T=dict('):src.index('def th(')],ns); T=ns['T']
    return {n.lower().replace(' ','_'):(KIND[b],tuple(int(T[b][6][k:k+2],16) for k in (0,2,4))) for n,(b,*_) in ns['ALL'].items()}
def one(a):
    name,kind,col,src,out,wide=a; thing=Image.open(f'{src}/{name}.png'); box=thing.getchannel('A').getbbox()
    size=lambda i: (box[i+2]-box[i])/thing.size[i]*.93 # how much of the card the thing fills
    k=min(1,max(.78,size(0)/.80,size(1)/.80)) # closer to small things. Wide places in the game cut off a little above and below.
    if name.startswith('tooth'): k=.9
    im=art(name,kind,col,zlib.crc32(name.encode())%9999,src); im.crop((round(W*(1-k)/2),round(H*(1-k)/2),round(W*(1+k)/2),round(H*(1+k)/2))).resize((wide,round(wide*5/6)),Image.LANCZOS).save(f'{out}/{name}.jpg',quality=90); return name
if __name__=='__main__':
    src,out=sys.argv[1:3]; wide=int(sys.argv[3]) if len(sys.argv)>3 else 448; os.makedirs(out,exist_ok=True)
    when=lambda p: os.path.getmtime(p) if os.path.exists(p) else 0
    todo=[(n,k,c,src,out,wide) for n,(k,c) in known().items() if when(f'{src}/{n}.png')>when(f'{out}/{n}.jpg')]
    with ProcessPoolExecutor(3) as pool: print(len(list(pool.map(one,todo))),'painted')
