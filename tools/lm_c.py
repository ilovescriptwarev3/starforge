"""Piece 3: outline and facing direction of 150 meshes per run. usage: lm_c.py <batch>"""
import sys; sys.path.insert(0,'F:/ODMapKit/tools'); import guard,json,numpy as np,cv2,os,re,struct; cv2.setNumThreads(1)
R='F:/ODMapKit/raw/'; G=48; B=150; k0=int(sys.argv[1]); S=json.load(open(R+'station.json',encoding='utf-8')); keys=set(json.load(open(R+'lm_entries.json'))['keys'])
need=[x for x in S['place'] if not x.get('far') and x.get('lightId') and 'spline' not in x and x['lightId'] not in keys and 'NoLightScenario' not in x['level'] and '/Characters/' not in x['mesh'] and not re.search('Vista|Prime_Event|Prime_Gravity',x['level'])]; ms=sorted({x['mesh'] for x in need}); part=ms[k0*B:(k0+1)*B]
src=open('F:/ODMapKit/tools/station.py',encoding='utf-8').read(); ns=dict(json=json,np=np,struct=struct,os=os,re=re,R=R); exec(src[src.index('def rel(g)'):src.index('# ---------- materials')],ns); exec(src[src.index('# ---------- meshes'):src.index('def spline(')],ns); rng=np.random.default_rng(1); names=[]; M=[]; N=[]; H=[]; bad=0
for m in part:
    f=ns['fp'](m,'.glb')
    if not f: continue
    (P,Nn,U0,U1,U2),subs=ns['glb'](f)
    if np.ptp(U1)==0: continue
    t=np.concatenate([i.reshape(-1,3) for _,i in subs]); uv=np.clip(U1,0,.99999).astype('f4'); a=uv[t]; ar=np.abs((a[:,1,0]-a[:,0,0])*(a[:,2,1]-a[:,0,1])-(a[:,2,0]-a[:,0,0])*(a[:,1,1]-a[:,0,1]))/2
    if ar.sum()>1.6: bad+=1; continue                                   # overlapping layout: not a real light layout, and what blew up before
    im=np.zeros((192,192),'u1')
    for q in range(0,len(t),4000): cv2.fillPoly(im,list((a[q:q+4000]*191*16).astype('i4')),1,shift=4)
    c=np.minimum(np.ceil(ar*G*G*4).astype(int)+1,4000); acc=np.zeros((G*G,3)); cnt=np.zeros(G*G)
    for q in range(0,len(t),1500):                                       # small chunks, so memory stays flat
        r=np.repeat(np.arange(q,min(q+1500,len(t))),c[q:q+1500]); b=rng.random((len(r),2),'f4'); b=np.where(b.sum(1,keepdims=True)>1,1-b,b); w=np.stack([1-b.sum(1),b[:,0],b[:,1]],1)[...,None]; p=(a[r]*w).sum(1); n=(Nn[t[r]]*w).sum(1); cell=(p[:,1]*G).astype(int)*G+(p[:,0]*G).astype(int)
        for k in range(3): acc[:,k]+=np.bincount(cell,n[:,k],G*G)
        cnt+=np.bincount(cell,minlength=G*G)
    names.append(m); M.append(cv2.resize(im.astype('f4'),(G,G),interpolation=cv2.INTER_AREA).ravel().astype('f2')); N.append(acc[:,[0,2,1]].astype('f4')); H.append(cnt>0)
if names: np.savez(R+f'lm_c{k0}.npz',names=np.array(names),M=np.stack(M),N=np.stack(N),H=np.stack(H))
print(f'batch {k0}: {len(names)} of {len(part)} meshes, {bad} with overlapping layouts, total {len(ms)}'); guard.report('piece 3')
