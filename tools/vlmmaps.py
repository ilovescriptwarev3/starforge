"""vlmmaps.py : the shuttle's and the Ares' own volumetric lightmaps as plain grids -> Station/Data/lightgrid_<map>.bin/.json (same layout as vlmtex.py)"""
import sys,json,os,numpy as np; sys.path.insert(0,'F:/ODMapKit/tools'); import vlm
P=json.load(open('F:/ODMapKit/Station/Data/place.json'))['place']
for mp,n,extra,zmax in(('Shuttle','PlayerStart_P_BuiltData.0',None,1291),('Ares','Station_Ares_4v4_01_P_BuiltData.0',None,None),('Ares2','Station_Ares_4v4_02_P_BuiltData.0',None,None)):
    V=vlm.load(n); f=vlm.R+n+'.DirectionalLightShadowing.raw'; lo=V['lo'].copy(); hi=V['hi'].copy(); 
    if zmax: hi[2]=zmax
    N=[int(round(x/200)) for x in hi-lo]; hi=lo+np.array(N)*200.; g=np.stack(np.meshgrid(*[(np.arange(k)+.5)/k for k in N],indexing='ij'),-1).transpose(2,1,0,3).reshape(-1,3); p=lo+g*(hi-lo); o=np.concatenate([vlm.sample(V,p[k:k+40000])[0][:,:,:4] for k in range(0,len(p),40000)])
    size=V['ind'][...,3]; a=o[...,0]*.282095; k=.325735; x=np.stack([a,-o[...,3]*k,-o[...,1]*k,o[...,2]*k],-1); sun=np.zeros(len(p))
    if os.path.exists(f): sd=np.fromfile(f,np.uint8).reshape(V['B'][2],V['B'][1],V['B'][0])/255.; sun=np.concatenate([vlm.sample(dict(V,sh=sd[...,None,None]),p[k:k+40000])[0][:,0,0] for k in range(0,len(p),40000)])
    with open(f'F:/ODMapKit/Station/Data/lightgrid_{mp}.bin','wb') as h:
        for c in range(3): h.write(x[:,c].astype('<f2').tobytes())
        h.write((np.clip(sun,0,1)*255).astype(np.uint8).tobytes())
    json.dump(dict(size=N,lo=lo.tolist(),extent=(hi-lo).tolist()),open(f'F:/ODMapKit/Station/Data/lightgrid_{mp}.json','w'))
    q=np.array([[-r['pos'][0]*100,r['pos'][2]*100,r['pos'][1]*100+60] for r in P if r['group']==mp and not r['hidden']]); w,ins=vlm.sample(V,q); b=(w[:,:,0]*.282095); print(mp,N,'cells missing',round(float((size==0).mean()),2),'pieces inside',round(float(ins.mean()),2),'light at pieces: median',np.median(b[ins],0).round(3),'dark (<.005)',round(float((b[ins].max(1)<.005).mean()),2),'sun',sun.mean().round(2),'finite',np.isfinite(x).all())
    if mp=='Shuttle': print('at the board',vlm.sample(V,np.array([[2400,0,150.],[2400,-100,150],[2400,150,150]]))[0][:,:,0]*.282095)
