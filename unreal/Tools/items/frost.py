# Rime, icicles and snow, for everybody who lives in the cold.
ice=icemat(); snow=metal('snow','b4c0c8',.75,'dfe8ee',grime='60707c',metallic=0,scratch=0,wear=.2,dents=1.2,micro=.8,tint='98a8b4')
def rime(S,x,z,sx,sz,n,s=.12,seed=1,h=.0):
    q=random.Random(seed)
    for _ in range(n): p,nn=S(x+q.gauss(0,sx),z+q.gauss(0,sz)); d=(nn+V((q.gauss(0,.45),0,q.gauss(0,.45)))).normalized(); shard(p+nn*h,d,s*q.uniform(.6,1.8),s*q.uniform(.22,.38),ice,q.choice((5,6)))
def drips(S,x0,x1,z,n,l=.3,seed=1,h=.0):
    q=random.Random(seed)
    for i in range(n): x=x0+(x1-x0)*(i+q.uniform(.2,.8))/n; p,nn=S(x,z(x) if callable(z) else z); k=l*q.uniform(.35,1.2); horn([p+nn*h+V((0,0,.05)),p+nn*h-V((0,0,k*.5)),p+nn*h-V((0,0,k))],k*.16+.02,ice,8,.9)
