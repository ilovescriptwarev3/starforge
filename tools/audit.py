"""How much visible surface in the station has no real texture, by material."""
import json,struct,collections,numpy as np
S='F:/ODMapKit/Station/'; d=json.load(open(S+'Data/place.json')); K={m['name']:m for m in json.load(open(S+'Assets/Starforge/kit.json'))['materials']}
f=open(S+'Data/meshes.bin','rb'); A=[]
def rs(): n,=struct.unpack('<H',f.read(2)); return f.read(n).decode()
for _ in d['meshes']:
    rs(); n,pc,u1,u2=struct.unpack('<iBBB',f.read(7)); P=np.frombuffer(f.read(n*12),'<f4').reshape(-1,3); f.seek(n*12+n*8+(n*8 if u1 else 0)+(n*8 if u2 else 0)+(n*4 if pc else 0),1); k,=struct.unpack('<i',f.read(4)); a=[]
    for _ in range(k): c,=struct.unpack('<i',f.read(4)); i=np.frombuffer(f.read(c*4),'<i4').reshape(-1,3); a.append(float(np.linalg.norm(np.cross(P[i[:,1]]-P[i[:,0]],P[i[:,2]]-P[i[:,0]]),axis=1).sum()/2))
    A.append(a)
area=collections.Counter(); where=collections.defaultdict(collections.Counter)
for p in d['place']:
    if p['far']: continue
    s=abs(np.prod(p['scale']))**(2/3)
    for m,a in zip(p['mats'],A[p['mesh']]): area[m or '(none)']+=a*s; where[m or '(none)'][p['group']+'/'+p['level']]+=a*s
bad={m:a for m,a in area.items() if m not in K or (not K[m]['baseMap'] and not K[m]['swatch'])}; T=sum(area.values())
if __name__=='__main__':
    print('surface without a texture: %.1f%% (%d of %d materials)'%(100*sum(bad.values())/T,len(bad),len(area)))
    for m,a in sorted(bad.items(),key=lambda z:-z[1])[:45]: print('%6.2f%% %-44s %s'%(100*a/T,m,[w for w,_ in where[m].most_common(2)]))
