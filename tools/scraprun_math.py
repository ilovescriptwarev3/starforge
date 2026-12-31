"""Unreal transforms to Unity (shared by volley.py; same as in scraprun.py)"""
import math,numpy as np,ids
def V(x,d=0.): return [float(q) for q in x] if isinstance(x,list) else [float(x or d)]*3 if x or d else [0.]*3
def trs(l,r=(0,0,0),s=(1,1,1)): m=np.eye(4); m[:3,:3]=np.diag(V(list(s) if isinstance(s,tuple) else s,1.))@ids.rotm(*V(list(r) if isinstance(r,tuple) else r)); m[3,:3]=V(list(l) if isinstance(l,tuple) else l); return m
C=np.array([[-1,0,0],[0,0,1],[0,1,0]],float)
def quat(m):
    t=m.trace()
    if t>0: s=math.sqrt(t+1)*2; q=[(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,s/4]
    else:
        i=int(np.argmax(np.diag(m))); j,k=(i+1)%3,(i+2)%3; s=math.sqrt(max(1e-12,1+m[i,i]-m[j,j]-m[k,k]))*2; q=[0]*4; q[i]=s/4; q[3]=(m[k,j]-m[j,k])/s; q[j]=(m[j,i]+m[i,j])/s; q[k]=(m[k,i]+m[i,k])/s
    return q
def unity(m):
    s=np.linalg.norm(m[:3,:3],axis=1); q=(m[:3,:3]/s[:,None]).T
    if np.linalg.det(q)<0: q=q*np.array([-1,1,1]); s=s*[-1,1,1]
    return dict(pos=(C@m[3,:3]*.01).round(4).tolist(),rot=np.round(quat(C@q@C.T),6).tolist(),scale=[round(float(s[i]),5) for i in(0,2,1)])
