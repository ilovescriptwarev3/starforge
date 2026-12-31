"""vlmtex.py : the station's volumetric lightmap (LightingVista_Summer26) resampled to one plain grid -> Station/Data/lightgrid.bin (half floats; per colour: average + slope in Unreal's x, y, z; then the sun's visibility)"""
import sys,json,numpy as np; sys.path.insert(0,'F:/ODMapKit/tools'); import vlm
n='LightingVista_Summer26_BuiltData.0'; V=vlm.load(n); N=(64,128,32); sd=np.fromfile(vlm.R+n+'.DirectionalLightShadowing.raw',np.uint8).reshape(V['B'][2],V['B'][1],V['B'][0])/255.
g=np.stack(np.meshgrid(*[(np.arange(k)+.5)/k for k in N],indexing='ij'),-1).reshape(-1,3); g=g.reshape(*N,3).transpose(2,1,0,3).reshape(-1,3); p=V['lo']+g*(V['hi']-V['lo']); out=[]; sun=[]
Vs=dict(V,sh=sd[...,None,None])
for k in range(0,len(p),40000): out.append(vlm.sample(V,p[k:k+40000])[0][:,:,:4]); sun.append(vlm.sample(Vs,p[k:k+40000])[0][:,0,0])
o=np.concatenate(out); s=np.concatenate(sun); a=o[...,0]*.282095; k=.325735; x=np.stack([a,-o[...,3]*k,-o[...,1]*k,o[...,2]*k],-1)   # Unreal's basis: -y, z, -x
with open('F:/ODMapKit/Station/Data/lightgrid.bin','wb') as f:
    for c in range(3): f.write(x[:,c].astype('<f2').tobytes())
    f.write((np.clip(s,0,1)*255).astype(np.uint8).tobytes())
json.dump(dict(size=list(N),lo=V['lo'].tolist(),extent=(V['hi']-V['lo']).tolist()),open('F:/ODMapKit/Station/Data/lightgrid.json','w')); print(x.shape,'average',a.mean(0).round(3),'sun',s.mean().round(2),'finite',np.isfinite(x).all())
