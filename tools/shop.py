"""shop.py : the item stands in Spark's Supplies (60 BP_SharedIAPKiosk, 2 bundle kiosks). The level reader misses them because their mesh sits in a blueprint of its own. Bases only: what they sell comes from the game's store."""
import json,numpy as np,ids; R='F:/ODMapKit/raw/'
def add(S):
    J=json.load(open(R+'levels/SHP_Fracture2026.json',encoding='utf-8')); g=lambda d,k,v=0.:[(d or {}).get(q,v) for q in k]; n=0; bases={}
    def trs(p): m=np.eye(4); m[:3,:3]=np.diag(g(p.get('RelativeScale3D'),'XYZ',1.))@ids.rotm(*g(p.get('RelativeRotation'),('Pitch','Yaw','Roll'))); m[3,:3]=g(p.get('RelativeLocation'),'XYZ'); return m
    for x in S['place']:
        if x['level'].endswith('SHP_Fracture2026') and 'own' in x and x['level'] not in bases: bases[x['level']]=np.linalg.inv(np.array(x['own'],float).reshape(4,4))@np.array(x['m'],float).reshape(4,4)
    for lv,B in bases.items():
        for x in J:
            if x['Type'] not in('BP_SharedIAPKiosk_C','BP_SharedIAPBundleKiosk_C'): continue
            p=J[int(x['Properties']['RootComponent']['ObjectPath'].rsplit('.',1)[1])]['Properties']; m,q=ids.tree(x['Type'][:-2])['A2AutoInstanceMesh']; o=m@trs(p); mesh=q['StaticMesh']['ObjectPath'].rsplit('.',1)[0]
            S['place'].append(dict(level=lv,actor=x['Type'],label=x['Name'],comp='A2AutoInstanceMesh',mesh=mesh+'.'+mesh.split('/')[-1],m=(o@B).ravel().tolist(),own=o.ravel().tolist(),lmres=0,mats=[],col='BlockAll',lightId='')); n+=1
    print('shop stands',n,'in',len(bases),'shops')

def kiosks(S):
    """the cosmetics kiosks: the reader finds their glow but not the kiosk itself (same kind of part as the shop stands)"""
    m,q=ids.tree('BP_SharedCustomizationKiosk')['A2AutoInstanceMesh']; g=ids.tree('BP_SharedCustomizationKiosk')['KioskAttractEffect'][0]; mesh=q['StaticMesh']['ObjectPath'].rsplit('.',1)[0]; n=0; seen=set()
    for x in list(S['place']):
        if x.get('comp')!='KioskAttractEffect' or not (x.get('actor') or '').startswith('BP_SharedCustomizationKiosk') or 'Utility_Null' in str(x['mesh']): continue
        M=m@np.linalg.inv(g)@np.array(x['m'],float).reshape(4,4); k=(x['level'],tuple(M[3,:3].round(0)))
        if k in seen: continue
        seen.add(k); y=dict(x); y.update(comp='A2AutoInstanceMesh',mesh=mesh+'.'+mesh.split('/')[-1],m=M.ravel().tolist(),lmres=0,mats=[],col='BlockAll',lightId=''); S['place'].append(y); n+=1
    print('cosmetics kiosks',n)
