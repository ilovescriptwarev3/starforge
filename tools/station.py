"""raw/station.json + exported meshes -> Station/ Unity project data: meshes.bin, place.json, kit.json, textures."""
# LoadingBar: the game shows a scanner's ring only while a hand is held on it (ADriftballControlPanel)
import sys; sys.path.insert(0,"F:/ODMapKit/tools"); import guard
import json,os,re,struct,shutil,collections,sys,math,numpy as np
R='F:/ODMapKit/raw/'; OUT='F:/ODMapKit/Station/'; A=OUT+'Assets/Starforge/'; os.makedirs(A+'Textures',exist_ok=True); os.makedirs(OUT+'Data',exist_ok=True)
S=json.load(open(R+'station.json',encoding='utf-8')); D=[json.load(open(R+p+'materials.json',encoding='utf-8')) for p in('st/','mp/','','sc/','vb/')]
MAT={}; 
for d in reversed(D): MAT.update({k:v for k,v in d['materials'].items() if v})
low={k.lower():k for k in MAT}
def rel(g): g=g.rsplit('.',1)[0]; return re.sub(r'^/Engine/','Engine/Content/',re.sub(r'^/Game/','A2/Content/',g)).lstrip('/')
def fp(g,ext):
    for r in('st/','mp/','','sc/','vb/','dp/'):
        for c in(rel(g)+'/'+g.rsplit('.',1)[1]+ext,rel(g)+ext):
            if os.path.exists(R+r+c): return R+r+c
    return None
# ---------- materials
sys.path.insert(0,'F:/ODMapKit/tools'); from kitmat import Materials
MT=Materials(['st/','mp/','','sc/','vb/','dp/'],A); material=MT.get; kit=MT.kit
# ---------- meshes
def glb(f):
    b=open(f,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); bin_=memoryview(b)[28+n:]
    CT={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}; NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
    def acc(i):
        a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; t=np.dtype(CT[a['componentType']]); c=NC[a['type']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride') or t.itemsize*c
        if st==t.itemsize*c: return np.frombuffer(bin_,t,a['count']*c,o).reshape(-1,c)
        return np.ndarray((a['count'],c),t,bin_,o,(st,t.itemsize)).copy()
    P,N,U0,U1,U2,U3,subs=[],[],[],[],[],[],[]; off=0
    for pr in j['meshes'][0]['primitives']:
        at=pr['attributes']; p=acc(at['POSITION']); z=np.zeros((len(p),2),'f4'); P.append(p); N.append(acc(at['NORMAL']) if 'NORMAL' in at else np.zeros_like(p)); 
        for L,q in((U0,'TEXCOORD_0'),(U1,'TEXCOORD_1'),(U2,'TEXCOORD_2'),(U3,'TEXCOORD_3')): L.append(acc(at[q]) if q in at else z)
        subs.append((j['materials'][pr['material']]['name'] if 'material' in pr and 'materials' in j else '',acc(pr['indices']).ravel().astype('i8')+off)); off+=len(p)
    return [np.concatenate(x) for x in(P,N,U0,U1,U2,U3)],subs
def spline(P,N,sp,axis):
    """Unreal's SplineMesh bend. P,N in glTF axes; returns the same."""
    ue=lambda a:a[:,[0,2,1]].astype('f8'); p,n=ue(P)*100,ue(N); g=lambda k,d:np.array([sp.get(k,d)[c] for c in 'XYZ'[:len(d)]],float); O=dict(X=0,Y=0,Z=0); O2=dict(X=1,Y=1)
    s,st,e,et=g('StartPos',O),g('StartTangent',O),g('EndPos',O),g('EndTangent',O); s2=lambda k,d:np.array([sp.get(k,d)['X'],sp.get(k,d)['Y']],float)
    ax='XYZ'.index(axis[-1]) if axis[-1] in 'XYZ' else 0; lo,hi=p[:,ax].min(),p[:,ax].max(); a=((p[:,ax]-lo)/max(hi-lo,1e-6))[:,None]
    c=(2*a**3-3*a**2+1)*s+(a**3-2*a**2+a)*st+(a**3-a**2)*et+(-2*a**3+3*a**2)*e; d=(6*a**2-6*a)*s+(3*a**2-4*a+1)*st+(3*a**2-2*a)*et+(-6*a**2+6*a)*e; d/=np.linalg.norm(d,axis=1)[:,None]+1e-12
    up=np.array([0,0,1.]); x=np.cross(up,d); L=np.linalg.norm(x,axis=1)[:,None]; x=np.where(L>1e-4,x/np.maximum(L,1e-9),[0,1.,0]); y=np.cross(d,x)
    h=a; r=sp.get('StartRoll',0)*(1-h)+sp.get('EndRoll',0)*h; xr=np.cos(r)*x-np.sin(r)*y; yr=np.cos(r)*y+np.sin(r)*x
    o=s2('StartOffset',dict(X=0,Y=0))*(1-h)+s2('EndOffset',dict(X=0,Y=0))*h; c=c+o[:,:1]*xr+o[:,1:]*yr; k=s2('StartScale',O2)*(1-h)+s2('EndScale',O2)*h
    B={0:(d,xr,yr),1:(yr,d,xr),2:(xr,yr,d)}[ax]; sc={0:(None,0,1),1:(1,None,0),2:(0,1,None)}[ax]; q=c.copy(); m=np.zeros_like(n)
    for i in range(3):
        if i!=ax: q+=p[:,i:i+1]*k[:,sc[i]:sc[i]+1]*B[i]
        m+=n[:,i:i+1]*B[i]
    back=lambda a:a[:,[0,2,1]].astype('f4'); return back(q/100),back(m)
out=open(OUT+'Data/meshes.bin','wb'); mesh_id={}; info=[]
def wstr(s): b=s.encode(); out.write(struct.pack('<H',len(b))+b)
FOUR={m['name'] for m in json.load(open(OUT+'Data/gamemats.json'))['materials'] if re.search(r'UB\.[zw]',open(A+'Shaders/Game/'+m['shader'].split('/')[-1]+'.shader',encoding='utf-8').read())} if os.path.exists(OUT+'Data/gamemats.json') else set()   # materials that need the fourth coordinates
UV0LIGHT={os.path.basename(f)[:-5] for f in __import__('glob').glob('F:/ODMapKit/raw/meshinfo/*.json') if 'LightMapCoordinateIndex' not in open(f,encoding='utf-8').read()}   # the game's default: baked light uses the first coordinates
def put(name,data,subs,slots,mats=()):
    P,N,U0,U1,U2,U3=data; u3=bool(np.ptp(U3)>0 and any(m in FOUR for m in mats)); U1=U0 if name in UV0LIGHT and np.ptp(U1)==0 else U1; paint=[MT.paint.get(m) for m in mats]; pc=any(paint)
    f=lambda a:a.astype('<f4').tobytes(); wstr(name); out.write(struct.pack('<iBBBB',len(P),int(pc),int(np.ptp(U1)>0),int(np.ptp(U2)>0),int(u3)))
    out.write(f(P*np.array([-1,1,1],'f4'))); out.write(f(N*np.array([-1,1,1],'f4')))
    for U,w in((U0,1),(U1,np.ptp(U1)>0),(U2,np.ptp(U2)>0),(U3,u3)):
        if w: out.write(f(np.stack([U[:,0],1-U[:,1]],1)))
    if pc:
        c=np.ones((len(P),4),'f4')
        for (_,i),q in zip(subs,paint):
            if q: v=np.unique(i); k=np.clip((.86-N[v,1])/.22,0,1)[:,None]; c[v,:3]=np.array(q[0])*(1-k)+np.array(q[1])*k*.6
        out.write((np.clip(c**[1/2.2,1/2.2,1/2.2,1],0,1)*255+.5).astype('u1').tobytes())
    if u3: open(R+'u3.txt','a').write('%d %s\n'%(len(info),name))
    out.write(struct.pack('<i',len(subs)))
    for s,i in subs: out.write(struct.pack('<i',len(i))); out.write(i.reshape(-1,3)[:,::-1].astype('<i4').tobytes())
    info.append(dict(name=name,slots=slots,tris=sum(len(i) for _,i in subs)//3)); return len(info)-1
slotsrc={}
for d in reversed(D):
    for k,v in d['meshes'].items(): slotsrc[(k if k.startswith('/') else '/Game/'+k[11:-7]).lower()]=v
cache={}
def load(g):
    if g not in cache:
        f=fp(g,'.glb'); cache[g]=glb(f) if f else None
        if len(cache)>400: cache.pop(next(iter(cache)))
    return cache[g]
def slotlist(g): return slotsrc.get(g.lower()) or slotsrc.get(g.rsplit('.',1)[0].lower()) or []
def mats_for(g,subs,over):
    sl=slotlist(g); base=[s['material'] for s in sl]; r=[]
    for n,_ in subs:
        i=next((q for q,m in enumerate(base) if m and m.split('/')[-1].split('.')[0]==re.sub(r'_\d+$','',n) or m and m.split('/')[-1].split('.')[0]==n),None)
        if i is None and sl and '_HLOD' in g: i=next((q for q,m in enumerate(sl) if m.get('slot') in(n,re.sub(r'_\d+$','',n))),0 if len(sl)==1 else None)   # far copies: match by slot name
        o=over[i] if i is not None and i<len(over) else (over[0] if len(subs)==1 and over else None); r.append(material(o) or (material(base[i]) if i is not None else '') or '')
    return r
C=np.array([[-1,0,0],[0,0,1],[0,1,0]],float)
def quat(m):
    t=m.trace()
    if t>0: s=math.sqrt(t+1)*2; q=[(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,s/4]
    else:
        i=int(np.argmax(np.diag(m))); j,k=(i+1)%3,(i+2)%3; s=math.sqrt(max(1e-12,1+m[i,i]-m[j,j]-m[k,k]))*2; q=[0]*4; q[i]=s/4; q[3]=(m[k,j]-m[j,k])/s; q[j]=(m[j,i]+m[i,j])/s; q[k]=(m[k,i]+m[i,k])/s
    return q
GROUP=[(r'^>MAP_Entry','Entry'),(r'^>MAP_Shuttle','Shuttle'),(r'^>MAP_Ares>','Ares'),(r'^>MAP_Ares2','Ares2'),(r'>LIs_TKB|>TKB_|LI_TKB','TackleBall'),(r'>LIs_CLB|>CLB_','Club'),(r'>LIs_PKR|>PKR_|LI_PKR','Parkour'),(r'>LIs_CZG|>CZG_(?!Frame|Bouys|Under)','Central'),(r'>LIs_SCP','Scraprun'),(r'>LIs_ZDT','ZDrift'),(r'>LIs_Transit','Transit'),(r'>LIs_LE','LevelEditor')]
PROPS=r'SM_Towbot_lowpoly$|SM_A2RobotD_Kiosk$|SM_A2RobotD_Mannequin_EyeDisplay$|SM_COS_BottleA$|SM_COS_HotDog$|SM_COS_Ramen_\w+$|SM_TransmissionEchoReceiverA$'   # shop and bar dressing that is not something you buy
SKIP=r'Prime_Tram|Prime_Vista|LightingVista|Prime_Event|CardExperiments|Prime_Gravity|PKR_Vista|TKB_Vista|CLB_Vista'
LM=S.get('lightmaps',{}); FOUND=json.load(open(R+'lm_match.json')); LE=json.load(open(R+'lm_entries.json')); PRE='LightingVista_Summer26_BuiltData.'
def found(x):
    k=FOUND.get('|'.join([x['mesh'],*(str(round(v,1)) for v in x['m'][12:15])])); e=LE['entries'].get(k) if k else None
    return dict(tex=PRE+e['tex'],scale=e['scale'],add=e['add'],cs=e['cs'],cb=e['cb'],key=k) if e else None
LT=dict(S.get('lmtex',{})); LT.update({PRE+n:dict(w=w,h=h) for n,(w,h) in LE['size'].items() if n.startswith('HQ_')}); lit=[]; litid={}
def maplight(x):
    # the other maps carry their own baked light; the Ares also has pieces lit by its season's sky
    lv=x['level'].split('>')[-1]; c=[q for q in LM.get(x.get('lightId') or '',[]) if q['tex'] in LT and 'LQ_' not in q['tex']]; own=next((q for q in c if q['tex'].split('.')[0]==lv+'_BuiltData'),None); e=own or next((q for q in c if 'LightingVista_Spring26' in q['tex']),None)
    if not e or 'spline' in x or 'instances' in x: return -1
    k=x['lightId']+e['tex']
    if k not in litid: litid[k]=len(lit); lit.append(dict(e=e,m=x['own'] if own else x['m'],mesh=None)); LMUSE.add(e['tex'])
    return litid[k]
LMUSE=set()
def light(x):
    if x['level'].startswith('>MAP_'): return maplight(x)
    if 'spline' in x or 'instances' in x or x.get('far'): return -1
    c=LM.get(x.get('lightId') or ''); hit=None if c and any(q['tex'].startswith(PRE) for q in c) or 'NoLightScenario' in x['level'] else found(x)
    if hit:
        k=hit['key']
        if k not in litid: litid[k]=len(lit); lit.append(dict(e=hit,m=x['m'],mesh=None))
        return litid[k]
    if not c: return -1
    # Indoor levels carry their own light. Everything under the open sky is lit by the season's file; its own copy has no sun in it.
    lv=x['level'].split('>')[-1]; scen=True; e=next((q for q in c if q['tex'].startswith('LightingVista_Summer26_BuiltData')),None)
    if e is None and re.search('NoLightScenario|>LIs_CZG|>CZG_|>LIs_SCP|>LIs_LE',x['level']+'>'): scen=False; e=next((q for q in c if q['tex'].split('.')[0]==lv+'_BuiltData'),None)
    if e is None or e['tex'] not in LT: return -1
    k=x['lightId']+e['tex']
    if k not in litid: litid[k]=len(lit); lit.append(dict(e=e,m=x['m'] if scen else x['own'],mesh=None))
    return litid[k]
S['place']+=json.load(open(R+'extra.json')) if os.path.exists(R+'extra.json') else []   # invisible walls (hidden.py)
S['place']=[x for x in S['place'] if x.get('actor')!='BP_RedCoin_C']+json.load(open(R+'quest_parts.json'))   # chips only show during their quest; beacons from timedquests.py
S['place']+=json.load(open(R+'extra_scrap.json')) if os.path.exists(R+'extra_scrap.json') else []   # Scraprun's course (scraprun.py)
S['place']+=json.load(open(R+'extra_volley.json')) if os.path.exists(R+'extra_volley.json') else []   # the club's volleyball courts (volley.py)
import shop; shop.add(S)   # item stands in the shops
import maps; maps.add(S,LM,LT)
shop.kiosks(S)   # the cosmetics kiosks, the shuttle's and the Ares' too
import ids; ids.number(S['place'])
used=collections.Counter()
def one(i): used[i]+=1; return i if used[i]==1 else i+'~%d'%used[i]   # pieces placed in batches share a name
place=[]; shear=0; skipped=collections.Counter(); dup=set()
for x in S['place']:
    lv=x['level']+'>'
    if not lv.startswith('>MAP_') and re.search(SKIP,lv): skipped['distant scenery']+=1; continue
    if '/Characters/' in x['mesh'] and x.get('comp')!='BALL' and not re.search(PROPS,x['mesh'].rsplit('.',1)[0]) and not fp(x['mesh'],'.glb'): skipped['character/cosmetic models']+=1; continue   # the ones the shops display are in raw/dp: for show only, nobody can wear them
    if x.get('actor')!='SCR' and re.search(r'/Engine/BasicShapes/|SM_Utility_Null|VisWindow|OneillCylinder',x['mesh']): skipped['helper shapes']+=1; continue
    r=load(x['mesh'])
    if not r: skipped['no mesh file']+=1; continue
    data,subs=r; mats=mats_for(x['mesh'],subs,x['mats'])
    if 'spline' in x: P,N=spline(data[0],data[1],x['spline'],x['axis']); mid=put(x['mesh'].split('.')[-1]+'_bent%d'%len(info),[P,N]+data[2:],subs,None,mats)
    else:
        if x['mesh'] not in mesh_id: mesh_id[x['mesh']]=put(('%s_%s'%(x['mesh'].split('/')[-1].split('.')[0],x['mesh'].split('.')[-1]) if '/Standins/' in x['mesh'] or '_HLOD' in x['mesh'] else x['mesh'].split('.')[-1]),data,subs,None,mats)
        mid=mesh_id[x['mesh']]
    M0=np.array(x['m']).reshape(4,4); ms=[M0]
    if 'instances' in x:
        ms=[]
        for t in x['instances']:
            t=t['TransformData']; q=t['Rotation']; a,b,c,w=q['X'],q['Y'],q['Z'],q['W']; n=math.sqrt(a*a+b*b+c*c+w*w); a,b,c,w=a/n,b/n,c/n,w/n
            K=np.array([[1-2*(b*b+c*c),2*(a*b-c*w),2*(a*c+b*w)],[2*(a*b+c*w),1-2*(a*a+c*c),2*(b*c-a*w)],[2*(a*c-b*w),2*(b*c+a*w),1-2*(a*a+b*b)]]).T; L=np.eye(4); L[:3,:3]=K*np.array([[t['Scale3D'][z]] for z in 'XYZ']); L[3,:3]=[t['Translation'][z] for z in 'XYZ']; ms.append(L@M0)
    col=x['col'] or ''; solid=not re.search('NoCollision|QueryOnly|Overlap|IgnoreAll',col) and not re.search(r'/Effects/|VFX|Graffiti|Hologram|LightCard|Glow|Decal',x['mesh'])
    grp=next((g for p,g in GROUP if re.search(p,lv)),'Structure')
    li=light(x)
    if li>=0: lit[li]['mesh']=mid
    for M in ms:
        L=C@M[:3,:3].T@C; t=C@M[3,:3]*.01; sc=np.linalg.norm(L,axis=0)
        if sc.min()<1e-6: skipped['zero size']+=1; continue
        Q=L/sc
        if np.linalg.det(Q)<0: Q[:,0]*=-1; sc[0]*=-1
        if abs(Q.T@Q-np.eye(3)).max()>.02: shear+=1
        k=(mid,grp,tuple(t.round(2)),tuple(Q.round(2).ravel()),bool(x.get('far')))
        if k in dup: skipped['exact duplicates']+=1; continue
        dup.add(k); place.append(dict(hidden=bool(x.get('hidden')) or x['comp']=='LoadingBar',id=one(x['id']),mesh=mid,group=grp,far=bool(x.get('far')),level=x['level'].split('>')[-1],name=info[mid]['name'],pos=t.round(4).tolist(),rot=np.round(quat(Q),6).tolist(),scale=sc.round(5).tolist(),mats=mats,solid=solid and not x.get('far'),light=li))
out.close(); 
keys=sorted({q['e']['tex'] for q in lit}); v4=lambda d:[d[z] for z in 'XYZW']; LO=[]
for q in lit:
    e=q['e']; N=C@np.array(q['m']).reshape(4,4)[:3,:3].T; LO.append(dict(mesh=q['mesh'],tex=keys.index(e['tex']),st=[e['cs']['X'],e['cs']['Y'],e['cb']['X'],1-e['cs']['Y']-e['cb']['Y']],s0=v4(e['scale'][0]),a0=v4(e['add'][0]),s1=v4(e['scale'][1]),a1=v4(e['add'][1]),n=(np.array(q['m']).reshape(4,4)[:3,:3].T@C.T).ravel().tolist()))
ST=[]
for x in S.get('starts',[]):
    m=np.array(x['m']).reshape(4,4); lv=x['level'].split('>')[-1]; t=C@m[3,:3]*.01; f=C@m[0,:3]; ST.append(dict(name=('MAP_'+x['map']) if x.get('map') else lv,pos=t.round(3).tolist(),fwd=(f/np.linalg.norm(f)).round(4).tolist()))
json.dump(dict(meshes=[i['name'] for i in info],place=place,lights=LO,lightTex=[dict(name=k,w=LT[k]['w'],h=LT[k]['h']) for k in keys],starts=ST),open(OUT+'Data/place.json','w'))
print('baked light entries',len(LO),'from',len(keys),'textures; placed lit',sum(p['light']>=0 for p in place),'starts',len(ST)); json.dump(dict(materials=kit),open(A+'kit.json','w'),indent=1)
used=set(MT.tex.values())
for f in os.listdir(A+'Textures'):
    if f.replace('.meta','')=='Game': continue   # gamemat.py's own pictures
    if f.replace('.meta','') not in used: os.remove(A+'Textures/'+f)
print('material rules',dict(MT.why)); tex=MT.tex
print('meshes',len(info),'placed',len(place),'materials',len(kit),'textures',len(tex),'sheared',shear,'skipped',dict(skipped)); 
g=collections.defaultdict(lambda:[0,0,0,0])
for p in place: q=g[p['group']]; i=2 if p['far'] else 0; q[i]+=1; q[i+1]+=info[p['mesh']]['tris']
for k,v in g.items(): print('  %-12s near %5d pieces %8d tris   far %3d %7d'%(k,*v))
nm=collections.Counter(); T={m['name']:m for m in kit}
for p in place:
    for m in p['mats']:
        if not m: nm['(none)']+=1
        elif not T[m]['baseMap'] and not T[m]['swatch'] and not T[m].get('fx') and not T[m]['emission']: nm[m]+=1
print('placed slots without a texture',sum(nm.values()),'of',sum(len(p['mats']) for p in place),nm.most_common(25)); print('bin MB',os.path.getsize(OUT+'Data/meshes.bin')>>20)

for t in LMUSE:
    if not os.path.exists(R+'lightmaps/'+t+'.dxt'): shutil.copy(R+'maps/lightmaps/'+t+'.dxt',R+'lightmaps/'+t+'.dxt')
print('map light pictures',len(LMUSE),sum(os.path.getsize(R+'lightmaps/'+t+'.dxt') for t in LMUSE)>>20,'MB'); mc=collections.Counter((p['group'],p['light']>=0) for p in place if p['group'] in('Shuttle','Ares','Ares2')); print(mc)
