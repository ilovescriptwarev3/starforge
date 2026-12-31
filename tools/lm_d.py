"""Piece 4: score pieces against light entries, one size at a time, then pick a one-to-one assignment."""
import sys; sys.path.insert(0,'F:/ODMapKit/tools'); import guard,json,numpy as np,glob,re,collections
from scipy.optimize import linear_sum_assignment as solve
R='F:/ODMapKit/raw/'; S=json.load(open(R+'station.json',encoding='utf-8')); allk=set(json.load(open(R+'lm_entries.json'))['keys']); b=np.load(R+'lm_b.npz'); keys=b['keys']; used={x['lightId'] for x in S['place'] if x.get('lightId') in allk}; free=np.array([k not in used for k in keys]); keys=keys[free]; EO=b['O'][free].reshape(free.sum(),-1); EV=b['V'][free].reshape(free.sum(),-1); W=b['W'][free]
geo={}
for f in glob.glob(R+'lm_c[0-9]*.npz'):
    d=np.load(f); m_,n_,h_=d['M'],d['N'],d['H']
    for i,n in enumerate(d['names']): geo[str(n)]=(m_[i],n_[i],h_[i])
seen={}
for x in S['place']:
    if not x.get('far') and x.get('lightId') and 'spline' not in x and x['lightId'] not in allk and 'NoLightScenario' not in x['level'] and x['mesh'] in geo and not re.search('Vista|Prime_Event|Prime_Gravity',x['level']): seen.setdefault((x['mesh'],tuple(np.round(x['m'],1))),x)
need=list(seen.values()); cls=collections.defaultdict(list); z=lambda X:(X-X.mean(-1,keepdims=True))/(X.std(-1,keepdims=True)+1e-6)
for i,x in enumerate(need): cls[x['lmres'] or 64].append(i)
print('free entries',len(keys),'pieces',len(need),{r:len(v) for r,v in sorted(cls.items())}); out={}; stat=collections.Counter(); ex=[]; tri=lambda i:S['meshes'][need[i]['mesh']]['tris']; won=tot=0
for r,ii in sorted(cls.items(),reverse=True):
    f=np.where(np.abs(W+2-r/4)<=max(1.5,r*.01))[0]; tot+=sum(map(tri,ii))
    if not len(f): stat[f'{r}: no entries']+=len(ii); continue
    A=z(EO[f].astype('f4')); D=EV[f].astype('f4'); O=np.empty((len(ii),len(f)),'f4'); C=O.copy()
    for q in range(0,len(ii),100):
        jj=ii[q:q+100]; mm=[]; ww=[]; hh=[]
        for i in jj:
            m,n,h=geo[need[i]['mesh']]; w=n@np.array(need[i]['m'],'f4').reshape(4,4)[:3,:3]; w=w/(np.linalg.norm(w,axis=1,keepdims=True)+1e-6)*h[:,None]; mm.append(z(m.astype('f4'))); ww.append(w[:,[1,2,0]].ravel()); hh.append(max(1,h.sum()))
        O[q:q+100]=np.stack(mm).astype('f4')@A.T/A.shape[1]; C[q:q+100]=np.stack(ww).astype('f4')@D.T/np.array(hh,'f4')[:,None]
    T=O+C; a,c=solve(-T); srt=np.sort(T,1)[:,::-1]; n=0
    for i,j in zip(a,c):
        same=sum(need[k]['mesh']==need[ii[i]]['mesh'] for k in ii); nxt=srt[i,min(same,T.shape[1]-1)]; gap=T[i,j]-nxt
        ok=(O[i,j]>.35 and C[i,j]>.35 and gap>.12) or (O[i,j]>.12 and C[i,j]>.45 and gap>.22); n+=ok; stat['matched' if ok else 'unsure']+=1
        if ok: x=need[ii[i]]; out['|'.join([x['mesh'],*(str(round(v,1)) for v in x['m'][12:15])])]=str(keys[f[j]]); won+=tri(ii[i])
        if r>=1024 and len(ex)<26: ex.append('%s res %d outline %.2f direction %.2f lead %.2f %s'%('OK ' if ok else '-- ',r,O[i,j],C[i,j],gap,need[ii[i]]['mesh'].split('/')[-1][:58]))
    print('size',r,'pieces',len(ii),'entries',len(f),'matched',n)
print(dict(stat),'covering %.0f%% of unlit triangles'%(100*won/max(1,tot))); print('\n'.join(ex)); json.dump(out,open(R+'lm_match.json','w')); guard.report('piece 4')
