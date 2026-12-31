"""drawdist.py : how far away the game still draws each thing (LDMaxDrawDistance, metres) -> Station/Data/draw.json. Own value in the level first, then the blueprint's."""
import json,glob,os,re,collections,sys
sys.path.insert(0,'F:/ODMapKit/tools'); import ids
R='F:/ODMapKit/raw/'; P=json.load(open('F:/ODMapKit/Station/Data/place.json',encoding='utf-8'))['place']; need={p['id'].split('|')[0] for p in P if p['id'].count('|')>=2}; L={}
for f in glob.glob(R+'levels/*.json')+glob.glob(R+'signs/*.json'):
    n=os.path.basename(f)[:-5]
    if n not in need: continue
    J=json.load(open(f,encoding='utf-8'))
    for x in J:
        p=x.get('Properties') or {}
        if 'LDMaxDrawDistance' not in p and 'CachedMaxDrawDistance' not in p: continue
        o=x.get('Outer'); o=(o.get('ObjectPath','') if isinstance(o,dict) else str(o or '')); k=o.rsplit('.',1)[-1].strip("'\""); a=J[int(k)]['Name'] if k.isdigit() and int(k)<len(J) else k
        L[n,a,x['Name']]=p.get('LDMaxDrawDistance',p.get('CachedMaxDrawDistance'))
print(len(L),'values in',len({k[0] for k in L}),'levels'); T={}; out={}; c=collections.Counter()
def bp(a):
    b=re.sub(r'_C(_\d+)?$|_C_.*$','',a)
    if b not in T:
        try: T[b]={k:(v[1] or {}).get('LDMaxDrawDistance') for k,v in ids.tree(b).items()}
        except Exception: T[b]={}
    return T[b]
for p in P:
    q=p['id'].split('|')
    if len(q)<3: c['no id']+=1; continue
    lv,a,co=q[0],q[1],q[2].split('#')[0]; v=L.get((lv,a,co)); s='level'
    if v is None: v=bp(a).get(co); s='blueprint'
    if v and v>0: out[p['id']]=round(v*.01,2); c[s]+=1
    else: c['none']+=1
print(c); h=collections.Counter(int(v//20*20) for v in out.values()); print(sorted(h.items())); json.dump(dict(ids=list(out),metres=list(out.values())),open('F:/ODMapKit/Station/Data/draw.json','w'),separators=(',',':'))
ex=[k for k in L if k[0] in need][:3]; print(ex,[p['id'] for p in P if p['id'].startswith(ex[0][0]+'|')][:4])

# ---- the boxes that show or hide whole areas (AxExclusionVolume). "in": the areas are only drawn while you are inside one of their boxes; "ex": not drawn while you are inside.
import numpy as np,math
C=np.array([[-1,0,0],[0,0,1],[0,1,0]],float); AT={'Prime_Volumes':None,'PKR_Volumes':(-24790,0,14312),'SCP_Volumes':(-14312,0,24790),'TKB_Volumes':(0,0,-28625)}; have=collections.Counter(p['level'] for p in P if not p['far']); B=[]; miss=collections.Counter()
def mat(q,ext=None):
    l,r,s=[(q or {}).get(k) or {} for k in('RelativeLocation','RelativeRotation','RelativeScale3D')]; M=np.eye(4); M[:3,:3]=np.diag([s.get(c,1) for c in 'XYZ'])@ids.rotm(*[r.get(c,0) for c in('Pitch','Yaw','Roll')]); M[3,:3]=[l.get(c,0) for c in 'XYZ']; return M
for f,at in AT.items():
    J=json.load(open(R+f'volumes/{f}.json',encoding='utf-8')); W=np.eye(4)
    if at: u=-np.array(at,float)/np.linalg.norm(at); W[:3,:3]=ids.rotm(math.degrees(math.atan2(-u[0],u[2])),0,0); W[3,:3]=at
    ref=lambda p,k:(J[int(p[k]['ObjectPath'].rsplit('.',1)[-1])].get('Properties') or {}) if p.get(k) else {}
    for x in J:
        if 'ExclusionVolume' not in x['Type']: continue
        p=x['Properties']; b=ref(p,'bounds'); M=mat(b if b.get('AttachParent') else {})@mat(ref(p,'RootComponent'))@W; e=b.get('BoxExtent') or dict(X=32,Y=32,Z=32); names=[a['AssetPathName'].split('.')[-1] for a in p.get('WorldAssets',[])]; far={'PKR_Vista':'Parkour','TKB_Vista':'TackleBall','CLB_Vista':'Club'}
        lv=sorted({n for n in names if have.get(n)}|{q for n in names for q in have if q.startswith(n+'_LevelInstance')}); vista=[far[n] for n in names if n in far]
        for n in names:
            if n and not have.get(n) and n not in far: miss[n]+=1
        if not lv and not vista: continue
        ax=[C@M[i,:3] for i in range(3)]; n=[np.linalg.norm(a) for a in ax]   # Unity x,y,z of the box = the game's x (mirrored), z, y
        fwd=ax[1]/n[1]; up=ax[2]/n[2]; B.append(dict(name=f+'/'+x['Name'],include=bool(p.get('bIsInclusionVolume')),centre=(C@M[3,:3]*.01).round(3).tolist(),fwd=fwd.round(6).tolist(),up=up.round(6).tolist(),half=[round(e['X']*n[0]*.01,3),round(e['Z']*n[2]*.01,3),round(e['Y']*n[1]*.01,3)],levels=lv,vista=vista))
pos=collections.defaultdict(list)
for p in P:
    if not p['far']: pos[p['level']].append(p['pos'])
def inside(b,q): d=np.array(q)-b['centre']; f,u=np.array(b['fwd']),np.array(b['up']); r=np.cross(u,f); return abs(d@r)<=b['half'][0] and abs(d@u)<=b['half'][1] and abs(d@f)<=b['half'][2]
for b in B:
    if b['include'] or b['vista'] or 1:
        t=[q for l in b['levels'] for q in pos[l]]; k=sum(inside(b,q) for q in t); b['_']=f"{k}/{len(t)}"
print(len(B),'boxes'); [print(' ',b['name'],'IN' if b['include'] else 'EX',b['half'],'own pieces inside',b.pop('_'),b['vista'],b['levels'][:5]) for b in B]; print('areas not in the station',dict(miss.most_common(12)))
d=json.load(open('F:/ODMapKit/Station/Data/draw.json')); d['boxes']=B; json.dump(d,open('F:/ODMapKit/Station/Data/draw.json','w'),separators=(',',':'))
