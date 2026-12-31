import json,numpy as np,collections
R='F:/ODMapKit/raw/'; S=json.load(open(R+'station.json',encoding='utf-8')); z=np.load(R+'lightmatch.npz',allow_pickle=False); I,fit,K,E=z['I'],z['fit'],list(z['K']),list(z['E']); J=np.where(fit,I,-1); M=collections.defaultdict(list)
for x in S['place']:
    if not x.get('far') and x.get('lightId') and 'spline' not in x: M[x['mesh']].append(x)
objs=json.load(open(R+'lighting/bd/LightingVista_Summer26_BuiltData.json',encoding='utf-8')); reg=next(x for x in objs if x['Type']=='MapBuildDataRegistry')['MeshBuildData']
spot=lambda k:(reg[k]['LightMap']['Textures'][0]['ObjectName'],reg[k]['LightMap']['CoordinateBias']['X'],reg[k]['LightMap']['CoordinateBias']['Y'])
pairs=[]
for i,m in enumerate(K):
    if len(M[m])!=1: continue
    o=np.argsort(-J[i])[:12]; g=[o[0]]+[q for q in o[1:] if J[i,q]>J[i,o[0]]-.12]
    if J[i,o[0]]>.55 and len({spot(E[q]) for q in g})==1: pairs.append((M[m][0],[E[q] for q in g],float(J[i,o[0]])))
if __name__=='__main__':
    print('certain pairs',len(pairs),'entries per piece',collections.Counter(len(p[1]) for p in pairs)); P=lambda g:[int(g.replace('-','')[i:i+8],16) for i in(0,8,16,24)]
    by=collections.defaultdict(list)
    for x,ks,s in pairs: by[x['level']].append((P(x['lightId']),P(ks[0]),x))
    for l,v in sorted(by.items(),key=lambda q:-len(q[1]))[:4]:
        print('\n',l)
        for a,b,x in v[:5]: print('  id',' '.join('%08X'%q for q in a),' key',' '.join('%08X'%q for q in b),' xor',' '.join('%08X'%(p^q) for p,q in zip(a,b)),' diff',' '.join('%08X'%((q-p)&0xffffffff) for p,q in zip(a,b)),x['label'][:26])
    # same position data shared by several keys?
    c=collections.Counter(spot(k) for k,v in reg.items() if v.get('LightMap')); print('\nentries sharing one picture spot',collections.Counter(c.values()))
