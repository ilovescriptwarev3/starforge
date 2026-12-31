"""hidden.py : the arenas' invisible solid pieces (walls, windows, bridges) -> raw/extra.json, read by station.py."""
import sys,os; os.environ.setdefault('GUARD_MB','1500'); sys.path.insert(0,'F:/ODMapKit/tools'); import json,re,glob,math,collections,numpy as np
import guard
R='F:/ODMapKit/raw/'; M='maps' in sys.argv; S=dict(place=[]) if M else json.load(open(R+'station.json',encoding='utf-8'))
if M: __import__('maps').add(S)
def rotm(p,y,r):
    d=math.pi/180; sp,cp,sy,cy,sr,cr=math.sin(p*d),math.cos(p*d),math.sin(y*d),math.cos(y*d),math.sin(r*d),math.cos(r*d)
    return np.array([[cp*cy,cp*sy,sp],[sr*sp*cy-cr*sy,sr*sp*sy+cr*cy,-sr*cp],[-(cr*sp*cy+sr*sy),cy*sr-cr*sp*sy,cr*cp]])
def rel(p): g=lambda k,d,n:[(p.get(k) or {}).get(c,d) for c in n]; m=np.eye(4); m[:3,:3]=np.diag(g('RelativeScale3D',1,'XYZ'))@rotm(*g('RelativeRotation',0,('Pitch','Yaw','Roll'))); m[3,:3]=g('RelativeLocation',0,'XYZ'); return m
AR={'BP_Ethan_DriftballBigMapModuleSlot_C':('BP_Ethan_DriftballBigMapModuleSlot','SM_TKB_Arena4v4_BridgesA'),'BP_JakeBallModuleSlotA_C':('BP_JakeBallModuleSlotA','SM_TKB_Dugout'),'BP_DriftballBigMapModuleSlot_Ares_C':('BP_DriftballBigMapModuleSlot','SM_TKB_Arena4v4_BridgesA'),'BP_ZDriftModuleSlot_C':('BP_ZDriftModuleSlot','AwayDoor'),'BP_ZDriftModuleSlot_Ares_Simple_C':('BP_ZDriftModuleSlot','AwayDoor'),'BP_TackleballTrainingModuleSlot_C':('BP_TackleballTrainingModuleSlot','SM_TKB_TrainingShell'),'BP_HalfCourt_1v1_C':('BP_HalfCourt_1v1','SM_TKB_HalfCourtA'),'BP_HalfCourtPlaceholder_C':('BP_HalfCourtPlaceholder','SM_TKB_HalfCourtA'),'BP_ModuleSlot_BigSoccer_C':('BP_ModuleSlot_BigSoccer','SM_Soccer_Arena01')}
import ids; ids.number(S['place']); have=collections.defaultdict(dict)
for x in S['place']:
    if x.get('actor') in AR and not x.get('far'): have[(x['actor'],x['level'],x['label'],x['n'])][x['comp']]=x
out=[]; no=set()
for (a,lv,lab,_),xs in have.items():
    b,ref=AR[a]; P={x['Name'].replace('_GEN_VARIABLE',''):x['Properties'] for x in json.load(open(R+'bp/'+b+'.json',encoding='utf-8')) if x['Type']=='StaticMeshComponent' and x['Name'].endswith('_GEN_VARIABLE')}
    T=ids.tree(b); root=np.linalg.inv(T[ref][0])@np.array(xs[ref]['m']).reshape(4,4)
    for n,p in ({} if 'Simple' in a else P).items():
        if n in xs or not p.get('StaticMesh') or not ((p.get('BodyInstance') or {}).get('CollisionProfileName')=='BlockAll' or (p.get('BodyInstance') or {}).get('CollisionProfileName')=='Custom' and 'WallBounce' in p['StaticMesh']['ObjectPath']) or not p.get('StaticMesh') or n.startswith(('Cube','StaticMesh')): continue
        q=p['StaticMesh']['ObjectPath'].rsplit('.',1)[0]; name=q.split('/')[-1]
        if not glob.glob(R+'**/'+name+'.glb',recursive=True) if name not in no else True: no.add(name); continue
        y=dict(xs[ref]); y.update(comp=n,mesh=q+'.'+name,m=(T[n][0]@root).ravel().tolist(),mats=[],col='BlockAll',lightId='',hidden=True); y.pop('own',None); out.append(y)
import arenaparts
for (a,lv,lab,_),xs in have.items():
    b,ref=AR[a]; root=np.linalg.inv(ids.tree(b)[ref][0])@np.array(xs[ref]['m']).reshape(4,4)
    for n,q,m in arenaparts.parts(a): y=dict(xs[ref]); y.update(comp=n,mesh=q+'.'+q.split('/')[-1],m=(m@root).ravel().tolist(),mats=['/Game/Developers/MitchelClayton/LookDev_Materials/MI_ForcefieldEdge_NoDoubleSided.0'] if n=='T_GATE' else [],col='NoCollision',lightId=''); y.pop('own',None); out.append(y)
json.dump(out,open(R+('extra_maps.json' if M else 'extra.json'),'w')); print(len(out),collections.Counter(x['comp'] for x in out),'no mesh file:',no)
