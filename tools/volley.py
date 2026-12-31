"""volley.py : the club's volleyball courts -> raw/extra_volley.json (pieces) and Station/Data/volley.json (what they do).
Today's build of the game has no volleyball any more; the courts come from an older build (BP_SquareVolleyballCourt, BP_VolleyballBuilder, CLB_Volleyball). They stand in the club's three Club Central arena slots; what the live game shows there comes from its server."""
import sys; sys.path.insert(0,'F:/ODMapKit/tools'); import json,numpy as np,ids; from scraprun_math import *
R='F:/ODMapKit/raw/'; D=json.load(open(R+'volley/lv/CLB_Volleyball.json',encoding='utf-8')); USE=('_C_30','_C_31','_C_32'); LV='>Station_Prime_02_P>LIs_CLB_NoLightScenario>VOLLEY'
W=trs((24814.977,25,14312.5),(60,180,180)); g=lambda d,k:[(d or {}).get(q,0.) for q in k]; T=ids.tree('BP_SquareVolleyballCourt'); B=ids.tree('BP_VolleyballBuilder'); place=[]; courts=[]
path=lambda o:o['ObjectPath'].rsplit('.',1)[0]; name=lambda o:o['ObjectName'].split("'")[1].split(':')[-1].split('.')[-1]
def piece(label,comp,mesh,m,mats,col,hidden=False):
    place.append(dict(level=LV,actor='SCR',label=label,comp=comp,mesh=mesh,m=m.ravel().tolist(),own=m.ravel().tolist(),lmres=0,mats=mats,col=col,lightId='',**(dict(hidden=True) if hidden else {}))); return 'VOLLEY|%s|%s'%(label,comp)
mat=lambda q:[(path(o)+'.0') if o else None for o in q.get('OverrideMaterials') or []]
def box(m,half): u=unity(m); return dict(pos=u['pos'],rot=u['rot'],half=[abs(round(half[i]*u['scale'][j]*.01,4)) for i,j in((0,0),(2,1),(1,2))])
SLOTS=dict(json.load(open(R+'volley/slots.json')))   # the railed openings: the game's own arena slots in the club (CLB_Design), 32 x 20 m with their long side along x
for n,slot in enumerate(('Club Central 01','Club Central 02','Club Central 03')):
    M=trs((0,0,0),(0,90,0))@np.array(SLOTS[slot]); L='Court%d'%(n+1); c=dict(name=L,**unity(M)); ID={}
    for comp,(m,p) in T.items():
        if 'StaticMesh' not in p: continue
        col=(p.get('BodyInstance') or {}).get('CollisionProfileName') or 'BlockAll'; hid=bool(p.get('bHiddenInGame')) or p.get('bVisible')==False and not comp.endswith('Tee') or comp.endswith('Collision'); s=path(p['StaticMesh']); ID[comp]=piece(L,comp,s+'.'+name(p['StaticMesh']),m@M,mat(p),'BlockAll' if col in('BlockAll','BlockOnlyPlayer') else 'NoCollision',hid)
    c['ballOnly']=[ID[k] for k in('NetBallBlocker','BlueTee','RedTee') if k in ID]; c['tees']=[ID['BlueTee'],ID['RedTee']]; c['blue'],c['red']=[unity(T[k][0]@M)['pos'] for k in('BlueBallRespawn','RedBallRespawn')]
    c['resets']=[box(T[k][0]@M,[T[k][1]['BoxExtent'][a] for a in 'XYZ']) for k in('BlueReset','RedReset')]; c['ceiling']=box(T['CeilingBox'][0]@M,[32]*3); c['lid']=box(T['Box1'][0]@M,[32]*3); c['ground']=[ID[k] for k in('MainPlayerFloor','PlayerNetBlock')]; c['tiles']=[]
    F=trs((-445,1070,0),(0,-90,0))@M; p=B['VolleyballTilesInstancedStaticMesh'][1]
    for side in(1,2):
        for a in range(7):
            for b in range(6): i=a+(7 if side==2 else 0); c['tiles'].append(piece(L,'Tile%d_%d_%d'%(side,a,b),path(p['StaticMesh'])+'.'+name(p['StaticMesh']),trs((i*150+40*(side-1),b*150,0))@F,mat(p),'NoCollision'))
    c['flash']=[piece(L,'Flash',path(B['VFX1'][1]['StaticMesh'])+'.'+name(B['VFX1'][1]['StaticMesh']),trs((0,0,.1))@F,mat(B['VFX1'][1]),'NoCollision',True)]
    c['ball']=piece(L,'BALL','/Game/netcore/Balls/Ball_TackleBall_A01/SM_Ball_TackleBallA01_1m.SM_Ball_TackleBallA01_1m',trs((-440.26,-1065.03,155.17),(0,0,0),(.34,)*3)@M,['/Game/netcore/Balls/Ball_TackleBall_A01/MI_BallTackleBallA01_NonInstanced.0'],'NoCollision'); courts.append(c)
json.dump(place,open(R+'extra_volley.json','w')); json.dump(dict(courts=courts),open('F:/ODMapKit/Station/Data/volley.json','w'),indent=1); print(len(place),'pieces',[c['pos'] for c in courts]); print(sorted({m for p in place for m in p['mats'] if m})); print(sorted({p['mesh'] for p in place}))
