"""Piece 2: shrink each light entry to a 48x48 outline + light direction. Holds one texture in memory at a time."""
import sys; sys.path.insert(0,'F:/ODMapKit/tools'); import guard,json,numpy as np,cv2,collections; cv2.setNumThreads(1)
R='F:/ODMapKit/raw/'; G=48; d=json.load(open(R+'lm_entries.json')); by=collections.defaultdict(list)
for k,e in d['entries'].items(): by[e['tex']].append(k)
keys=[]; O=[]; V=[]; W=[]; f565=lambda v:np.stack([(v>>11).astype('f4')/31,((v>>5)&63).astype('f4')/63,(v&31).astype('f4')/31],-1)
for n,ks in by.items():
    w,h=d['size'][n]; b=np.fromfile(R+'lightmaps/LightingVista_Summer26_BuiltData.'+n+'.dxt','u1',(w//4)*(h//4)*16).reshape(h//4,w//4,16)[h//8:]
    for k in ks:
        e=d['entries'][k]; cs,cb=e['cs'],e['cb']; y0,y1=round(cb['Y']*h/8),round((cb['Y']+cs['Y'])*h/8); x0,x1=round(cb['X']*w/4),round((cb['X']+cs['X'])*w/4); q=b[y0:max(y0+1,y1),x0:max(x0+1,x1)]
        o=(np.abs(q[...,0].astype('i2')-q[...,1])>3).astype('f4'); c=q[...,8:12].copy().view('<u2'); v=(f565(c[...,0])+f565(c[...,1]))/2; z=lambda a:cv2.resize(a,(G,G),interpolation=cv2.INTER_AREA); s1,a1=[np.array([e[t][1][m] for m in 'XYZ'],'f4') for t in('scale','add')]; v=z(v)*s1+a1; v/=np.linalg.norm(v,axis=2,keepdims=True)+1e-6
        keys.append(k); O.append(z(o).astype('f2')); V.append(v.astype('f2')); W.append(cs['X']*w)
    del b
np.savez(R+'lm_b.npz',keys=np.array(keys),O=np.stack(O),V=np.stack(V),W=np.array(W,'f4')); print('entries shrunk',len(keys)); guard.report('piece 2')
