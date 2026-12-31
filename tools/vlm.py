"""vlm.py : the game's volumetric lightmaps (3D light for things that move), read back into light per direction. sample(volume, points in the volume's own space) -> 9 light coefficients per colour"""
import json,numpy as np,re
R='F:/ODMapKit/raw/vlm/'
def load(n):
    j=json.load(open(R+n+'.json')); v=lambda s:[int(x) for x in re.findall(r': (\d+)',s)]; f=[float(x) for x in re.findall(r'=(-?[\d.]+)',j['Bounds'])]; I=v(j['IndirectionTextureDimensions']); B=v(j['BrickDataDimensions'])
    raw=lambda k:np.fromfile(R+n+'.'+k+'.raw',np.uint8); ind=raw('IndirectionTexture').reshape(I[2],I[1],I[0],4); a=raw('AmbientVector').view('<u4').reshape(B[2],B[1],B[0])
    def flt(b,m): e=b>>m; q=b&((1<<m)-1); return np.where(e==0,q/(1<<m)*2.**-14,(1+q/(1<<m))*2.**(e.astype(float)-15))
    amb=np.stack([flt(a&2047,6),flt(a>>11&2047,6),flt(a>>22,5)],-1); sh=[raw('SHCoefficients%d'%i).reshape(B[2],B[1],B[0],4)/255.*2-1 for i in range(6)]
    k=np.array([.488603]*3+[1.092548,1.092548,4*.315392,1.092548,2*.546274])/.282095; out=np.zeros(amb.shape+(9,)); 
    for c in range(3): s=np.concatenate([sh[2*c],sh[2*c+1]],-1); out[...,c,0]=amb[...,c]; out[...,c,1:]=s*k*amb[...,c,None]
    return dict(lo=np.array(f[-6:-3]),hi=np.array(f[-3:]),I=I,B=B,ind=ind,sh=out)
def sample(V,p):
    u=(np.asarray(p,float)-V['lo'])/(V['hi']-V['lo']); inside=((u>=0)&(u<1)).all(1); u=np.clip(u,0,.999999)*V['I']; i=u.astype(int); q=V['ind'][i[:,2],i[:,1],i[:,0]].astype(int); size=np.maximum(q[:,3],1); 
    fr=(u/size[:,None])%1.; at=q[:,:3]*5+fr*4; lo=at.astype(int); f=at-lo; out=0
    for z in(0,1):
        for y in(0,1):
            for x in(0,1): w=(f[:,0] if x else 1-f[:,0])*(f[:,1] if y else 1-f[:,1])*(f[:,2] if z else 1-f[:,2]); out=out+w[:,None,None]*V['sh'][np.minimum(lo[:,2]+z,V['B'][2]-1),np.minimum(lo[:,1]+y,V['B'][1]-1),np.minimum(lo[:,0]+x,V['B'][0]-1)]
    return out,inside
