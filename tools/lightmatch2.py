"""Second pass: outline + size + direction of light against direction each surface faces, solved as one assignment."""
import functools; print=functools.partial(print,flush=True)
import json,numpy as np,cv2,collections,os,struct,re,time,sys
R='F:/ODMapKit/raw/'; G=48; T0=time.time(); S=json.load(open(R+'station.json',encoding='utf-8')); objs=json.load(open(R+'lighting/bd/LightingVista_Summer26_BuiltData.json',encoding='utf-8')); reg=next(x for x in objs if x['Type']=='MapBuildDataRegistry')['MeshBuildData']; size={x['Name']:(x['SizeX'],x['SizeY']) for x in objs if x['Type']=='LightMapTexture2D'}
src=open('F:/ODMapKit/tools/station.py',encoding='utf-8').read(); ns=dict(json=json,np=np,struct=struct,os=os,re=re,R=R); exec(src[src.index('def rel(g)'):src.index('# ---------- materials')],ns); exec(src[src.index('# ---------- meshes'):src.index('def spline(')],ns)
f565=lambda v:np.stack([(v>>11)/31,((v>>5)&63)/63,(v&31)/31],-1).astype('f4'); tex={}
def load(n):
    if n not in tex:
        w,h=size[n]; b=np.fromfile(R+'lightmaps/LightingVista_Summer26_BuiltData.'+n+'.dxt','u1',(w//4)*(h//4)*16).reshape(h//4,w//4,16)[h//8:]; c=b[...,8:12].copy().view('<u2'); tex[n]=((np.abs(b[...,0].astype('i2')-b[...,1])>3).astype('f4'),(f565(c[...,0])+f565(c[...,1]))/2)
    return tex[n]
direct={x['lightId'] for x in S['place'] if x.get('lightId') in reg}; E=[]
for k,v in reg.items():
    l=v.get('LightMap')
    if not l or k in direct: continue
    n=l['Textures'][0]['ObjectName'].split(':')[-1].rstrip("'"); w,h=size[n]; o,d=load(n); cs,cb=l['CoordinateScale'],l['CoordinateBias']; y0,y1=round(cb['Y']*h/8),round((cb['Y']+cs['Y'])*h/8); x0,x1=round(cb['X']*w/4),round((cb['X']+cs['X'])*w/4); sl=(slice(y0,max(y0+1,y1)),slice(x0,max(x0+1,x1))); q=lambda a:cv2.resize(a[sl].astype('f4'),(G,G),interpolation=cv2.INTER_AREA)
    s1,a1=[np.array([l[t][1][z] for z in 'XYZ']) for t in('ScaleVectors','AddVectors')]; v3=q(d)*s1+a1; v3=v3/(np.linalg.norm(v3,axis=2,keepdims=True)+1e-6); E.append((k,q(o),v3.astype('f4'),cs['X']*w))
W=np.array([e[3] for e in E]); print('free entries',len(E),'%.0fs'%(time.time()-T0)); need=[x for x in S['place'] if not x.get('far') and x.get('lightId') and 'spline' not in x and x['lightId'] not in reg and 'NoLightScenario' not in x['level'] and '/Characters/' not in x['mesh'] and not re.search('Prime_Vista|PKR_Vista|TKB_Vista|CLB_Vista|Prime_Event|Prime_Gravity',x['level'])]
seen={}; 
for x in need: seen.setdefault((x['mesh'],tuple(np.round(x['m'],1))),x)
need=list(seen.values()); rng=np.random.default_rng(1); geo={}
def outline(m):
    if m not in geo:
        f=ns['fp'](m,'.glb'); geo[m]=None
        if f:
            (P,N,U0,U1,U2),subs=ns['glb'](f)
            if np.ptp(U1)>0:
                t=np.concatenate([i.reshape(-1,3) for _,i in subs]); uv=np.clip(U1,0,.99999); im=np.zeros((288,288),'u1'); cv2.fillPoly(im,list((uv[t]*287*16).astype('i4')),1,shift=4); a=uv[t]; ar=np.abs((a[:,1,0]-a[:,0,0])*(a[:,2,1]-a[:,0,1])-(a[:,2,0]-a[:,0,0])*(a[:,1,1]-a[:,0,1]))/2; c=np.minimum(np.ceil(ar*G*G*4).astype(int)+1,20000); r=np.repeat(np.arange(len(t)),c); b=rng.random((len(r),2)); b=np.where(b.sum(1,keepdims=True)>1,1-b,b); w=np.stack([1-b.sum(1),b[:,0],b[:,1]],1)[...,None]; p=(a[r]*w).sum(1); n=(N[t][r]*w).sum(1); cell=(p[:,1]*G).astype(int)*G+(p[:,0]*G).astype(int); acc=np.stack([np.bincount(cell,n[:,k],G*G) for k in range(3)],1); geo[m]=(cv2.resize(im.astype('f4'),(G,G),interpolation=cv2.INTER_AREA).ravel(),acc[:,[0,2,1]].astype('f4'),np.bincount(cell,minlength=G*G)>0)   # normals back to Unreal axes
    return geo[m]
need=[x for x in need if outline(x['mesh'])]; print('pieces',len(need),'%.0fs'%(time.time()-T0)); z=lambda X:(X-X.mean(-1,keepdims=True))/(X.std(-1,keepdims=True)+1e-6)
A=z(np.stack([e[1].ravel() for e in E])).astype('f4'); D=np.stack([e[2].reshape(-1,3) for e in E]).reshape(len(E),-1).astype('f4'); C=np.full((len(need),len(E)),-1.,'f4'); O=C.copy(); cls=collections.defaultdict(list)
for i,x in enumerate(need): cls[x['lmres'] or 64].append(i)
for r,ii in cls.items():
    f=np.where(np.abs(W+2-r/4)<=max(1.5,r*.01))[0]
    if not len(f): continue
    Af,Df=A[f],D[f]
    for q in range(0,len(ii),200):
        jj=ii[q:q+200]; mm=[]; ww=[]; hh=[]
        for i in jj:
            m,n,has=outline(need[i]['mesh']); w=n@np.array(need[i]['m']).reshape(4,4)[:3,:3].astype('f4'); w=w/(np.linalg.norm(w,axis=1,keepdims=True)+1e-6)*has[:,None]; mm.append(z(m)); ww.append(w[:,[1,2,0]].ravel()); hh.append(max(1,has.sum()))
        O[np.ix_(jj,f)]=np.stack(mm).astype('f4')@Af.T/A.shape[1]; C[np.ix_(jj,f)]=np.stack(ww).astype('f4')@Df.T/np.array(hh,'f4')[:,None]
print('scored %.0fs'%(time.time()-T0)); sys.path.insert(0,'F:/ODMapKit/tools'); import pairs; ix={e[0]:i for i,e in enumerate(E)}; pi={(x['mesh'],tuple(np.round(x['m'],1))):i for i,x in enumerate(need)}
truth=[(pi[k],ix[p[1][0]]) for p in pairs.pairs if (k:=(p[0]['mesh'],tuple(np.round(p[0]['m'],1)))) in pi and p[1][0] in ix]; tC=np.array([C[a,b] for a,b in truth]); print('known pairs',len(truth),'direction score median %.2f low %.2f; random median %.2f'%(np.median(tC),np.percentile(tC,10),np.median(C[C>-1])))
for wt in(0,.5,1,2): T=np.where(C>-1,O+wt*C,-9); print('weight',wt,'known pairs ranked first %d%%'%(100*np.mean([T[a].argmax()==b for a,b in truth])),'direction only' if 0 else '')
print('direction alone %d%%'%(100*np.mean([C[a].argmax()==b for a,b in truth])))
np.savez(R+'lm2.npz',C=C,O=O,E=np.array([e[0] for e in E])); json.dump([[x['mesh'],x['level'],x['lightId'],x['m']] for x in need],open(R+'lm2.json','w'))
