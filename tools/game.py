"""game.py : everything in the station that does something (doors, pads, arenas) -> Station/Data/game.json. Needs raw/station.json, raw/bp, the level files."""
import os,sys; os.environ.setdefault('GUARD_MB','1500'); os.environ.setdefault('GUARD_SECONDS','90'); sys.path.insert(0,'F:/ODMapKit/tools'); import guard
import json,re,math,collections,numpy as np
R='F:/ODMapKit/raw/'; L=R+'text/A2/Content/LevelDefinitions/'; S=json.load(open(R+'station.json',encoding='utf-8')); PL=json.load(open('F:/ODMapKit/Station/Data/place.json'))['place']; IDS={p['id']:p for p in PL if p.get('id')}
C=np.array([[-1,0,0],[0,0,1],[0,1,0]],float)
def rotm(p,y,r):
    d=math.pi/180; sp,cp,sy,cy,sr,cr=math.sin(p*d),math.cos(p*d),math.sin(y*d),math.cos(y*d),math.sin(r*d),math.cos(r*d)
    return np.array([[cp*cy,cp*sy,sp],[sr*sp*cy-cr*sy,sr*sp*sy+cr*cy,-sr*cp],[-(cr*sp*cy+sr*sy),cy*sr-cr*sp*sy,cr*cp]])
def trs(l,r,s): m=np.eye(4); m[:3,:3]=np.diag(s)@rotm(*r); m[3,:3]=l; return m
def quat(m):
    t=m.trace()
    if t>0: s=math.sqrt(t+1)*2; q=[(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,s/4]
    else:
        i=int(np.argmax(np.diag(m))); j,k=(i+1)%3,(i+2)%3; s=math.sqrt(max(1e-12,1+m[i,i]-m[j,j]-m[k,k]))*2; q=[0]*4; q[i]=s/4; q[3]=(m[k,j]-m[j,k])/s; q[j]=(m[j,i]+m[i,j])/s; q[k]=(m[k,i]+m[i,k])/s
    return q
def unity(m):
    """Unreal row matrix -> Unity position, rotation, scale"""
    s=np.linalg.norm(m[:3,:3],axis=1); q=(m[:3,:3]/s[:,None]).T; u=C@q@C.T
    return dict(pos=(C@m[3,:3]*.01).round(4).tolist(),rot=np.round(quat(u),6).tolist(),scale=[round(float(s[i]),5) for i in(0,2,1)])
v3=lambda p:(C@np.array(p,float)*.01).round(4).tolist()
sz=lambda e:[round(abs(float(e[i]))*.01,4) for i in(0,2,1)]
def rel(bp,comp): return ids.tree(bp).get(comp)
import ids,maps; maps.add(S); ids.number(S['place']); A=collections.OrderedDict()
for x in S['place']:
    if not x.get('far') and x.get('actor') and not x['actor'].startswith('StaticMeshActor'): A.setdefault((x['actor'],x['level'],x['label'],x['n']),[]).append(x)
def pid(x): return x['id']
def root(bp,xs,comp):
    x=next((x for x in xs if x['comp']==comp),None); r=rel(bp,comp)
    return None if x is None else np.linalg.inv(r[0] if r else np.eye(4))@np.array(x['m']).reshape(4,4)
def grp(xs): return next((IDS[pid(x)]['group'] for x in xs if pid(x) in IDS),'')
import arenaparts,glob
NAME={}
for f in {x['level'].split('>')[-1] for x in S['place'] if 'ModuleSlot' in (x.get('actor') or '')}:
    if os.path.exists(R+'bp/'+f+'.json'):
        for x in json.load(open(R+'bp/'+f+'.json',encoding='utf-8')):
            p=x.get('Properties') or {}
            if 'SlotID' in p: NAME[(f,x['Name'])]=p['SlotID']
off=collections.Counter(); obj=[]; arenas=[]; miss=collections.Counter()
def box(bp,comp,rt):
    m,p=rel(bp,comp); e=[p.get('BoxExtent',{}).get(k,32) for k in 'XYZ']; u=unity(m@rt); return dict(boxPos=u['pos'],boxRot=u['rot'],boxSize=[round(2*a*b,4) for a,b in zip(sz(e),u['scale'])])
def part(xs,comp,move=(0,0,0),roll=0,start=0,time=1):
    x=next((x for x in xs if x['comp']==comp),None)
    if x is None or pid(x) not in IDS: miss[comp]+=1; return None
    return dict(id=pid(x),move=v3(move),axis=v3(np.array([100,0,0])),angle=roll,start=start,time=time)
def add(t,xs,rt,bx,parts=(),**k):
    parts=[p for p in parts if p]; u=unity(rt); obj.append(dict(type=t,group=grp(xs),name=xs[0]['label'],pos=u['pos'],rot=u['rot'],scale=u['scale'],**bx,parts=parts,**k))
def level(f): return json.load(open(L+f+'/level.json',encoding='utf-8-sig'))['value']
POWER=set()
for f in glob.glob(R+'levels/PlayerStart_*.json'):
    for x in json.load(open(f,encoding='utf-8')):
        if x['Type']=='BP_Openable_Door_Bulkhead_01_C' and (x.get('Properties') or {}).get('Use Power'): POWER.add((os.path.basename(f)[:-5],x['Name']))
ARENA={'BP_Ethan_DriftballBigMapModuleSlot_C':('BP_Ethan_DriftballBigMapModuleSlot','SM_TKB_Arena4v4_BridgesA','driftballtestmode_a2level','Driftball 4v4'),'BP_JakeBallModuleSlotA_C':('BP_JakeBallModuleSlotA','SM_TKB_Dugout','arena_jakeball_a2level','Driftball'),'BP_DriftballBigMapModuleSlot_Ares_C':('BP_DriftballBigMapModuleSlot','SM_TKB_Arena4v4_BridgesA','driftballcomp_a2level','Driftball 4v4'),
 'BP_ZDriftModuleSlot_Ares_Simple_C':('BP_ZDriftModuleSlot','AwayDoor','Z-DriftGameJam2025/zdrift_a2level','ZDrift'),'BP_ZDriftModuleSlot_C':('BP_ZDriftModuleSlot','AwayDoor','Z-DriftGameJam2025/zdrift_a2level','ZDrift'),'BP_ModuleSlot_BigSoccer_C':('BP_ModuleSlot_BigSoccer','SM_Soccer_Arena01','soccer/soccer_big_a2level','Soccer')}
for (a,lv,lab,_),xs in A.items():
    b=a[:-2]
    if a in('BP_BoostPad_Omnidirectional_C','BP_BoostPad_Omnidirectional_0G_C'):
        rt=root(b,xs,'StaticMesh')
        if rt is not None: add('BoostPad',xs,rt,box(b,'Box',rt),[part(xs,'StaticMesh')],strength=5)
    elif a=='BP_BoostTank_World_C': rt=root(b,xs,'CollectableMesh'); add('BoostTank',xs,rt,box(b,'PickupBoxCollider',rt),[part(xs,'CollectableMesh')],strength=1,cooldown=5)
    elif a=='BP_FreezeLaunchPad_C':
        rt=root(b,xs,'SM_0G_LaunchPad'); s,r=(50,(81.82089,68.06993,62.24086)) if 'Moontower' in lv else (60,(66.68168,95.07897,95.00959)); q=rt[:3,:3]/np.linalg.norm(rt[:3,:3],axis=1)[:,None]; d=(rotm(*r)@q)[0]
        add('LaunchPad',xs,rt,box(b,'Box',rt),[part(xs,'SM_0G_LaunchPad')],strength=s,dir=(v3(d*100)))
    elif a=='BP_AirlockDoor_C': rt=root(b,xs,'MovableDoor'); add('Door',xs,rt,box(b,'Trigger',rt),[part(xs,'MovableDoor',roll=180,time=3)])
    elif a=='BP_Openable_Door_Bulkhead_01_C':   # the shuttle's two-piece doors: 1 m up and down in 0.75 s, 0.2 s after you come near; the ones on power stay shut without it
        rt=root(b,xs,'SM_Door_Top')
        if rt is None or 'PlayerStart' not in lv: miss['bulkhead']+=1; continue
        add('Door',xs,rt,box(b,'AnimationTrigger',rt),[part(xs,'SM_Door_Top',(0,0,100),time=.75),part(xs,'SM_Door_Bottom',(0,0,-100),time=.75)],sound='Play_PlayerStart_Door',delay=.2,power=(lv.split('>')[-1],lab) in POWER)
    elif a=='BP_PoweredDoor_C':
        rt=root(b,xs,'SM_AirlockDoorL01A')
        if rt is not None: add('Door',xs,rt,dict(boxPos=unity(trs((0,0,200),(0,0,0),(1,1,1))@rt)['pos'],boxRot=unity(rt)['rot'],boxSize=[8,5,5]),[part(xs,'SM_AirlockDoorL01A',(0,128,0),time=1.5),part(xs,'SM_AirlockDoorR01A',(0,-128,0),time=1.5),part(xs,'SM_AirlockDoorTop01A',(0,0,128),start=.75,time=.75),part(xs,'SM_AirlockDoorBottom01A',(0,0,-128),start=.75,time=.75)],powered=True)
    elif a in ARENA:
        bp,comp,lf,kind=ARENA[a]; rt=root(bp,xs,comp); v=level(lf); cfg=v['moduleState']['config']; u=unity(rt); ar=dict(name=kind,group=grp(xs),label=lab,pos=u['pos'],rot=u['rot'],seconds=cfg.get('MatchLengthSeconds',300),mercy=cfg.get('MercyScoreDifference',6),goals=[],boards=[],small=[],large=[],gates=[],hide=[],ball=[0,3,0],mid=[],
            radius=.1775,maxSpeed=19,gravity=.7,restitution=.55,drag=.01,maxDrag=.63,roll=.2,friction=.5)
        if kind=='ZDrift': ar.update(radius=.08,maxSpeed=20,gravity=0,restitution=.6,drag=0,maxDrag=0,roll=.05)
        if kind=='Soccer': b_=cfg['ballSettings']; ar.update(radius=b_['Radius']*.01,maxSpeed=0,gravity=b_['GravityScale'],restitution=b_['Restitution'],drag=b_['EffectiveDrag'],maxDrag=b_['MaxDragAcceleration']*.01,roll=b_['RollingFriction'])
        for o in v['objects'].values():
            q=o['value']; t=q.get('prefabType') or ''; p=q['position'] if isinstance(q['position'],list) else [0,0,0]; r=q['rotation'] if isinstance(q['rotation'],list) else [0,0,0]; s=q['scale'] if isinstance(q['scale'],list) else [q['scale']]*3; d=q.get('serverData') or {}
            loc=unity(trs(p,r,(1,1,1))); five=d.get('default__goalShape')==5
            if t in('GoalJakeBall','GoalD'): e,z=((50,50,50),0) if d.get('default__goalShape')==5 else ((211.83,8,106.59),-18.41); ar['goals'].append(dict(pos=v3((np.array([50*s[0],50*s[1],50*s[2]])@rotm(*r)+p) if five else [p[0],p[1],p[2]+z*s[2]]),rot=loc['rot'],size=[2*c*k for c,k in zip(sz(e),(s[0],s[2],s[1]))],team=d['default__team']))
            elif t in('Scoreboard','aa_se_BP_ScoreboardA_Sideboard'): ar['boards'].append(dict(pos=loc['pos'],rot=loc['rot'],scale=s[0],side=t!='Scoreboard'))
            elif 'Spawner' in t: ar['ball']=loc['pos']
            elif 'BoostPickup' in t and not d.get('default__isEnabled',True): off[t]+=1
            elif t=='SmallBoostPickup': ar['small'].append(dict(p=loc['pos']))
            elif t=='LargeBoostPickup': ar['large'].append(dict(p=loc['pos']))
            elif t=='teamChange': ar['gates'].append(dict(pos=loc['pos'],rot=loc['rot'],team=0 if 'Red' in q['name'] else 1))
            elif t=='DiscTriggerC': ar['mid'].append(abs(p[1])*.01)
        ar['title']=NAME.get((lv.split('>')[-1],lab)) or NAME.get((lv.split('>')[-1],'ModuleSlot_0'),''); cy=next((o['value']['position'] for o in v['objects'].values() if o['value'].get('prefabType')=='PrimitiveCylinderPurpleTrigger'),[0,0,0]); ar['startPos']=v3([cy[0],cy[1],cy[2]+50]); ar['startHalf']=[1.024,1.628,1.024]
        ar['parts']=[x['id'].rsplit('|',1)[0]+'|'+n+(('#'+x['id'].split('#')[1]) if '#' in x['id'] else '') for x in xs[:1] for n,_,_ in arenaparts.parts(a)]
        for x in xs:
            if re.search('LockerDoor|LockerRoomDoors|GoalLine',x['mesh'].split('.')[-1]) and pid(x) in IDS: ar['hide'].append(pid(x))
        arenas.append(ar)
rooms=[]; TT=ids.tree('BP_TackleballTraining'); n3=lambda v:(C@(np.array(v,float)/np.linalg.norm(v))).round(5).tolist()
WANT=('AxTextRender1','AxTextRender','DifficultyText','GoaliePracticeLeaderboard','GoaliePracticeText','ScoreText1','ScoreText','ShootingDifficultyText','ShootingPracticeLeaderboard','ShootingPracticeText','TimerText2','TimerText3')
texts=[dict(name=n,pos=v3(TT[n][0][3,:3]),fwd=n3(TT[n][0][0,:3]),up=n3(TT[n][0][2,:3]),em=round(TT[n][1]['WorldSize']*float(np.linalg.norm(TT[n][0][2,:3]))/1.2*.01,5),centre='Center' in TT[n][1].get('HorizontalAlignment',''),text=TT[n][1]['Text']['SourceString']) for n in WANT]
for (a,lv,lab,_),xs in A.items():
    if a!='BP_TackleballTrainingModuleSlot_C': continue
    u=unity(root(a[:-2],xs,'SM_TKB_TrainingShell')); x=xs[0]; rooms.append(dict(group=grp(xs),pos=u['pos'],rot=u['rot'],parts=[x['id'].rsplit('|',1)[0]+'|'+n+(('#'+x['id'].split('#')[1]) if '#' in x['id'] else '') for n,_,_ in arenaparts.training()]))
zb=ids.tree('BP_ZDriftModuleSlot')['SM_ZG_BoostCollider'][0]
for ar in arenas:
    ar['boosts']=[dict(pos=v3((np.array([x*1537.27,y*1362.9,-222.7,1])@zb)[:3]),size=[12.703*1.25,4.454,.5]) for x in(-1,1) for y in(-1,1)] if ar['name']=='ZDrift' else []
MAP=[]
for mp,f in(('Entry',None),('Shuttle','PlayerStart_Volumes'),('Ares','Ares_Gravity_4v4'),('Ares2','Ares_Gravity_4v4')):
    boxes=[]; rings=[]
    for g in([f,'Ares_Plaza'] if mp.startswith('Ares') else [f] if f else []):
        J=json.load(open(R+'levels/'+g+'.json',encoding='utf-8')); own=lambda x:json.dumps(x.get('Outer') or '').split("PersistentLevel.")[-1].split("'")[0]
        for x in J:
            p=x.get('Properties') or {}; q=[(p.get(k) or {}) for k in('RelativeLocation','RelativeRotation','RelativeScale3D')]; m=trs([q[0].get(c,0) for c in 'XYZ'],[q[1].get(c,0) for c in('Pitch','Yaw','Roll')],[q[2].get(c,1) for c in 'XYZ'])
            if x['Name']=='Box Trigger' and 'GravityVolume' in own(x):
                o=next(y for y in J if y['Name']==own(x)); u=unity(trs([q[0].get(c,0) for c in 'XYZ'],[q[1].get(c,0) for c in('Pitch','Yaw','Roll')],(1,1,1))); e=[32*abs(q[2].get(c,1))*.01 for c in 'XYZ']; boxes.append(dict(pos=u['pos'],rot=u['rot'],half=[round(e[0],4),round(e[2],4),round(e[1],4)],strength=-(o['Properties'].get('Gravity',-550.))))
            elif x['Name']=='GravityVolume' and 'Oneill' in own(x):
                o=next(y for y in J if y['Name']==own(x))['Properties']; z=(C@m[3,:3]*.01)[2]; h=q[2].get('Z',1)*.5; rings.append(dict(z=round(float(z),3),half=h,sides=o.get('DegreesPerSide',30.),radius=o['MaxGravityDistance']*.01,inner=o['ThrusterZone']*o['MaxGravityDistance']*.01))
    nodes=[]; tow=[]
    if mp.startswith('Ares'):
        for b in boxes: b['pos'][2]=round(b['pos'][2]+maps.PLAZA*.01,4)
    if mp.startswith('Ares'):   # where the tow robots fly, and the buttons that call one
        lv='Ares_NodeNet_4v4'+('_02' if mp=='Ares2' else ''); J=json.load(open(R+'levels/'+lv+'.json',encoding='utf-8')); own=lambda x:json.dumps(x.get('Outer') or '').split("PersistentLevel.")[-1].split("'")[0]; nm=lambda o:(o or {}).get('ObjectName','').split('PersistentLevel.')[-1].rstrip("'")
        N=[x for x in J if x['Type']=='A2NavigationNodeActor']; ix={x['Name']:i for i,x in enumerate(N)}; at={own(x):x['Properties']['RelativeLocation'] for x in J if own(x) in ix and (x.get('Properties') or {}).get('RelativeLocation')}
        nodes=[dict(p=v3([at.get(x['Name'],{}).get(c,0) for c in 'XYZ']),to=[ix[nm(c)] for c in (x.get('Properties') or {}).get('ConnectedNodes',[]) if nm(c) in ix]) for x in N]
        for x in J:
            if x['Type'].startswith('BP_TowbotTransportButton'):
                i=next((p['id'] for p in PL if p['group']==mp and p['id'].startswith(lv+'|'+x['Name']+'|ButtonMesh')),None); to=ix.get(nm(x['Properties'].get('DestinationNode')))
                if i is None or to is None: miss['tow button']+=1; continue
                tow.append(dict(id=i,to=to))
    MAP.append(dict(name=mp,boxes=boxes,rings=rings,nodes=nodes,tow=tow))
json.dump(dict(maps=MAP,rooms=rooms,texts=texts,objects=obj,arenas=arenas),open('F:/ODMapKit/Station/Data/game.json','w'),indent=1)
print(collections.Counter(o['type'] for o in obj),collections.Counter(a['name'] for a in arenas),'missing',dict(miss),'switched off',dict(off),'no group',sum(not o['group'] for o in obj+arenas)); 
for k in dict.fromkeys(a['name'] for a in arenas): a=next(q for q in arenas if q['name']==k); print(k,'at',a['pos'],'goals',[(g['pos'],[round(q,2) for q in g['size']],g['team']) for g in a['goals']],'pickups',len(a['small']),len(a['large']),'gates',len(a['gates']),'doors',len(a['hide']))
guard.report('')
