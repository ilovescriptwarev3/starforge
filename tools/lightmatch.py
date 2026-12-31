"""Match outdoor pieces to their baked light by the outline of their lightmap layout."""
import json,numpy as np,cv2,collections,os,struct,sys,time
R='F:/ODMapKit/raw/'; S=json.load(open(R+'station.json',encoding='utf-8')); G=96
objs=json.load(open(R+'lighting/bd/LightingVista_Summer26_BuiltData.json',encoding='utf-8')); reg=next(x for x in objs if x['Type']=='MapBuildDataRegistry')['MeshBuildData']; size={x['Name']:(x['SizeX'],x['SizeY']) for x in objs if x['Type']=='LightMapTexture2D'}
E=[]; occ={}
def tex(n):
    if n not in occ:
        w,h=size[n]; b=np.fromfile(R+'lightmaps/LightingVista_Summer26_BuiltData.'+n+'.dxt','u1',(w//4)*(h//4)*16).reshape(h//4,w//4,16)[h//8:]
        occ[n]=np.abs(b[...,0].astype('i2')-b[...,1])>3      # fine light detail exists only inside a piece; the filler between pieces is flat
    return occ[n]
for k,v in reg.items():
    l=v.get('LightMap')
    if not l: continue
    n=l['Textures'][0]['ObjectName'].split(':')[-1].rstrip("'"); f=R+'lightmaps/LightingVista_Summer26_BuiltData.'+n+'.dxt'
    if not os.path.exists(f): E.append((k,None,0,0,l)); continue
    w,h=size[n]; o=tex(n); cs,cb=l['CoordinateScale'],l['CoordinateBias']; x0,x1=cb['X']*w/4,(cb['X']+cs['X'])*w/4; y0,y1=cb['Y']*h/8,(cb['Y']+cs['Y'])*h/8
    p=o[int(round(y0)):max(int(round(y0))+1,int(round(y1))),int(round(x0)):max(int(round(x0))+1,int(round(x1)))].astype('f4'); E.append((k,cv2.resize(p,(G,G),interpolation=cv2.INTER_AREA) if p.size else None,cs['X']*w,cs['Y']*h/2,l))
print('entries',len(E),'with picture',sum(e[1] is not None for e in E),'missing textures',sorted({e[4]['Textures'][0]['ObjectName'].split(':')[-1] for e in E if e[1] is None})[:4])
if __name__=='__main__':
    sys.argv=['x']; src=open('F:/ODMapKit/tools/station.py',encoding='utf-8').read(); a=src.index('# ---------- meshes'); b=src.index('def spline('); ns=dict(json=json,np=np,struct=struct,os=os,re=__import__('re'),R=R); import re
    exec(src[src.index('def rel(g)'):src.index('# ---------- materials')],ns); exec(src[a:b],ns)
    have=set(reg); need=[x for x in S['place'] if not x.get('far') and x.get('lightId') and 'spline' not in x and x['lightId'] not in S['lightmaps'] and '/Characters/' not in x['mesh']]; M=collections.Counter(x['mesh'] for x in need); print('pieces without light',len(need),'distinct meshes',len(M)); t=time.time(); shp={}; res={}
    for x in need: res[x['mesh']]=x['lmres']
    for m in M:
        f=ns['fp'](m,'.glb')
        if not f: continue
        (P,N,U0,U1,U2),subs=ns['glb'](f)
        if np.ptp(U1)==0: continue
        im=np.zeros((256,256),'u1'); uv=np.clip(U1,0,1)
        for _,i in subs: cv2.fillPoly(im,list((uv[i.reshape(-1,3)]*255*16).astype('i4')),1,shift=4)
        shp[m]=cv2.resize(im.astype('f4'),(G,G),interpolation=cv2.INTER_AREA)
    print('outlines',len(shp),'%.0fs'%(time.time()-t)); ok=[e for e in E if e[1] is not None]; A=np.stack([e[1].ravel() for e in ok]); K=list(shp); B=np.stack([shp[m].ravel() for m in K])
    z=lambda X:(X-X.mean(1,keepdims=True))/(X.std(1,keepdims=True)+1e-6); I=z(B)@z(A).T/A.shape[1]; W=np.array([e[2] for e in ok]); tri={m:S['meshes'][m]['tris'] for m in K}
    fit=np.zeros_like(I,bool)
    for i,m in enumerate(K): r=res[m] or 64; fit[i]=np.abs(W+2-r/4)<=max(1.5,r*.01)
    J=np.where(fit,I,-1); q=np.sort(J,1)[:,::-1]; best=J.argmax(1); free=I.max(1); np.savez(R+'lightmatch.npz',I=I,fit=fit,K=np.array(K),E=np.array([e[0] for e in ok]))
    c=[M[m] for m in K]; first=np.array([q[i,min(c[i],q.shape[1]-1)-1] for i in range(len(K))]); nxt=np.array([q[i,min(c[i],q.shape[1]-1)] for i in range(len(K))]); good=(first>.45)&(first-nxt>.12); T=sum(tri[m]*M[m] for m in K)
    print('sizes that fit',int(fit.any(1).sum()),'clear matches',int(good.sum()),'of',len(K),'covering %.0f%% of the unlit triangles'%(100*sum(tri[K[i]]*c[i] for i in range(len(K)) if good[i])/T)); o=sorted(range(len(K)),key=lambda i:-tri[K[i]]*c[i])
    for i in o[:34]: print('%s %7d tris x%-3d res %-5s fits %-4d copy#n %.2f next %.2f top %s any-size %.2f %s'%('OK ' if good[i] else '-- ',tri[K[i]],c[i],res[K[i]],fit[i].sum(),first[i],nxt[i],q[i,:2].round(2),free[i],K[i].split('/')[-1][:60]))
