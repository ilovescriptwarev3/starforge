"""scraprun.py : Scraprun's course, traps, gates and boards from the game's own level files -> raw/extra_scrap.json (pieces, for station.py) and Station/Data/scraprun.json (what they do).
Rules and round furniture: Scraprun3. Traps: their own levels, each in the slot of the station's trap manager that its pieces match. The live game gets its list of traps from a server;
the two slots none of the shipped traps belongs to (2: axes, 17+18: cannon) come from Scraprun2, the full course that ships inside the game."""
import sys; sys.path.insert(0,'F:/ODMapKit/tools'); import json,math,glob,os,re,base64,struct,collections,numpy as np, ids
R='F:/ODMapKit/raw/'; B=R+'text/A2/Content/LevelDefinitions/Scraprun/'; LV='>Station_Prime_02_P>LIs_SCP_NoLightScenario>SCRAPRUN'
nm=lambda o:(o or {}).get('ObjectName','').split("'")[1].split(':')[-1].split('.')[-1] if o else ''
def V(x,d=0.): return [float(q) for q in x] if isinstance(x,list) else [float(x or d)]*3 if x or d else [0.]*3
def trs(l,r=(0,0,0),s=(1,1,1)): m=np.eye(4); m[:3,:3]=np.diag(V(list(s) if isinstance(s,tuple) else s,1.))@ids.rotm(*V(list(r) if isinstance(r,tuple) else r)); m[3,:3]=V(list(l) if isinstance(l,tuple) else l); return m
C=np.array([[-1,0,0],[0,0,1],[0,1,0]],float)
def quat(m):
    t=m.trace()
    if t>0: s=math.sqrt(t+1)*2; q=[(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,s/4]
    else:
        i=int(np.argmax(np.diag(m))); j,k=(i+1)%3,(i+2)%3; s=math.sqrt(max(1e-12,1+m[i,i]-m[j,j]-m[k,k]))*2; q=[0]*4; q[i]=s/4; q[3]=(m[k,j]-m[j,k])/s; q[j]=(m[j,i]+m[i,j])/s; q[k]=(m[k,i]+m[i,k])/s
    return q
def unity(m):
    s=np.linalg.norm(m[:3,:3],axis=1); q=(m[:3,:3]/s[:,None]).T
    if np.linalg.det(q)<0: q=q*np.array([-1,1,1]); s=s*[-1,1,1]
    return dict(pos=(C@m[3,:3]*.01).round(4).tolist(),rot=np.round(quat(C@q@C.T),6).tolist(),scale=[round(float(s[i]),5) for i in(0,2,1)])
def raw(o,*path):
    q=o.get('serverData',{}).get('Properties',{})
    for p in path: q=q.get(p,{})
    return base64.b64decode(q['value']) if q.get('type')=='NetworkedRawData' else None
flt=lambda b: struct.unpack('<f',b[3:7])[0]
MESH={}; VAR={0:'CG1',2:'CG2',3:'CG3',4:'CG4',5:'CG5',6:'CG6',7:'CG7',16:'CP1',18:'CP2',20:'CP3',32:'CS1',34:'CS2',36:'CS3',49:'CTH',50:'CT1',51:'CT2',52:'CT3',54:'CW',62:'CB'}
for f in glob.glob(R+'semesh/*.json'):
    p=json.load(open(f,encoding='utf-8'))[0].get('Properties') or {}
    if 'MeshId' in p: MESH[p['MeshId']]=p
def gpath(o): p=o['ObjectPath'].rsplit('.',1)[0]; return p+'.'+(nm(o) or p.split('/')[-1])
def numbered(b):
    """02 01 4D 00 04 <number> <variant>: a model by number and colour variant"""
    i=struct.unpack('<H',b[5:7])[0]; v=VAR[b[7]]; p=MESH[i]; e=next((q['Value'] for q in p.get('TrimVariants',[]) if q['Key'].endswith('::'+v)),None) or p['BaseMesh']; return gpath(e)
# ---- the slots
D=json.load(open(R+'levels/ScrapRun_INT.json',encoding='utf-8')); root={}
for x in D:
    if x['Type']=='BP_ModuleSlotWithImportanceVolume_C': p=D[int(x['Properties']['RootComponent']['ObjectPath'].split('.')[-1])]['Properties']; root[x['Name']]=trs([p['RelativeLocation'][k] for k in 'XYZ'],[0,round(p.get('RelativeRotation',{}).get('Yaw',0)),0])
ref=next(x for x in json.load(open(R+'station.json',encoding='utf-8'))['place'] if x['level'].endswith('>Scraprun_ScrapperArea') and 'own' in x); BASE=np.linalg.inv(np.array(ref['own']).reshape(4,4))@np.array(ref['m']).reshape(4,4)   # the district is tilted with the ring
MAIN=root['BP_ModuleSlotWithImportanceVolume_C_42']@BASE; tm=next(x for x in D if x['Type']=='BP_ScraprunTrapManager_C')['Properties']; SLOT=[root[nm(o)]@BASE for o in tm['TrapModules']]
COURSE=[(0,'ScraprunStartArea'),(1,'Traps/EasySteppingStones'),(2,'v2:Axes'),(3,'Traps/Corners/EasyColumns'),(4,'Traps/TrapDoor'),(5,'Traps/Corners/MonkeyBars'),(6,'Traps/Fan'),(7,'Traps/Rotisserie'),(8,'Traps/Corners/Platforms'),(9,'Traps/StickySlime'),(10,'Traps/Corners/CurvedPathInverted'),(11,'Traps/RCBallMaze'),(13,'Traps/Corners/TwoPaths'),(14,'Traps/BunnyHop'),(15,'Traps/Corners/Fork'),(16,'Traps/Spinners'),(17,'v2:Cannon'),(19,'Traps/Plinko'),(20,'Traps/Corners/Asteroids'),(21,'Traps/BigBall'),(23,'ScraprunEndTrap')]
def objs(n): O=json.load(open(B+n+'_a2level/level.json',encoding='utf-8-sig'))['value']['objects']; O=O.values() if isinstance(O,dict) else O; return [o['value'] for o in O]
place=[]; seen=collections.Counter(); traps=[]; cur=None; grip={}; prop=[]; out=dict(movers=[],buttons=[],balls=[],zones=[],texts=[],switches=[],sticks=[],guns=[],buckets=[],signs=[],gates=[],boards=[],warnings=[],plates=[])
CUBE='/Engine/BasicShapes/Cube.Cube'
def piece(trap,actor,comp,mesh,m,mats=(),col='BlockAll',hidden=False,only=None):
    k='%s_%s'%(trap,actor); c='%s'%comp; seen[(k,c)]+=1; c+='' if seen[(k,c)]==1 else '~%d'%seen[(k,c)]; i='SCRAPRUN|%s|%s'%(k,c)
    place.append(dict(level=LV,actor='SCR',label=k,comp=c,mesh=mesh,m=m.ravel().tolist(),own=m.ravel().tolist(),lmres=0,mats=[('' if not q else q) for q in mats],col=col,lightId='',hidden=hidden))
    if any(re.search('Tile_Zero|SIM_Zero',q or '') for q in mats): grip[i]=0.
    if only: prop.append(i)
    if cur is not None: cur['pieces'].append(i)
    return i
def bp(b):
    """a blueprint and its parents, nearest last"""
    r=[]
    while b and os.path.exists(R+'bp/'+b+'.json') and b not in('BP_ScraprunActor','BP_DiscEntity'):
        r.append(b); d=json.load(open(R+'bp/'+b+'.json',encoding='utf-8')); g=next((x for x in d if x['Type']=='BlueprintGeneratedClass'),None); q=(g or {}).get('SuperStruct') or (g or {}).get('Super'); b=re.sub('_C$','',nm(q)) if q else None
    return r
def build(trap,o,b,M,skip=None,only=None):
    """every model and wall of a blueprint, placed with M"""
    got=[]
    for q in bp(b):
        d=json.load(open(R+'bp/'+q+'.json',encoding='utf-8')); ty={x['Name'].replace('_GEN_VARIABLE',''):x['Type'] for x in d}
        for c,(m,p) in ids.tree(q).items():
            t=ty.get(c,''); prof=(p.get('BodyInstance') or {}).get('CollisionProfileName') or 'BlockAll'; hid=p.get('bVisible') is False or bool(p.get('bHiddenInGame'))
            if skip and re.search(skip,c) or only and not re.search(only,c): continue
            if t=='StaticMeshComponent' and p.get('StaticMesh'):
                if hid and prof in('NoCollision',): continue
                got.append(piece(trap,o['name'],c,gpath(p['StaticMesh']),m@M,[(x or {}).get('ObjectPath') for x in p.get('OverrideMaterials',[])],'NoCollision' if prof=='BlockOnlyProp' or 'IgnoreAll' in prof else prof,hid,prof=='BlockOnlyProp'))
            elif t=='BoxComponent' and prof in('BlockAll','BlockOnlyPlayer','BlockOnlyProp'):
                e=p.get('BoxExtent') or dict(X=32,Y=32,Z=32); got.append(piece(trap,o['name'],c,CUBE,trs([0,0,0],[0,0,0],[e[k]/50 for k in 'XYZ'])@m@M,[],'NoCollision' if prof=='BlockOnlyProp' else 'BlockAll',True,prof=='BlockOnlyProp'))
    return got
def mat(o): return trs(o.get('position') or 0,o.get('rotation') or 0,o.get('scale') or 1)
def at(M): u=unity(M); return dict(pos=u['pos'],rot=u['rot'],scale=u['scale'])
def box(m,e): u=unity(m); return dict(pos=u['pos'],rot=u['rot'],half=[round(abs(e[i]*u['scale'][j])*.01,4) for j,i in enumerate((0,2,1))])
P1={'TrapFallingBlock':'BP_Trap_FallingBlock','TrapTrapDoor':'BP_Trap_TrapDoor','TrapSpinner':'BP_Trap_Spinner','TrapRotatingPlatform':'BP_Trap_RotatingPlatform','TrapBunnyHop':'BP_Trap_BunnyHop','TrapStickySlime':'BP_Trap_StickySlime','TrapFan':'BP_Trap_Fan'}
KIND={'TrapFallingBlock':'Block','TrapTrapDoor':'Door','TrapSpinner':'Spin','TrapRotatingPlatform':'Roll','TrapBunnyHop':'Hop','TrapStickySlime':'Slime','TrapFan':'Fan'}
def button(trap,o,M,action,push=False):
    d=o.get('serverData',{}); u=unity(M)
    if push:
        c=raw(o,'Root','cooldown'); mesh=piece(trap,o['name'],'Button','/Game/A2/Enviro/Props/Interactables/SM_Scrap_MagneSeat_Button.SM_Scrap_MagneSeat_Button',M,['/Game/A2/MaterialLibrary/Enviro/Trims/TKB/MI_TKB_Trim_Mech_03_CS.0'],'NoCollision')
        out['buttons'].append(dict(trap=trap,action=action,piece=mesh,push=True,cooldown=flt(c) if c else 0,text='',zone=box(trs([0,0,1.77],[0,0,0],[1.1]*3)@M,[10,10,10]),**at(M))); return
    mesh=piece(trap,o['name'],'Button','/Game/Developers/ARCHIVE/Meshes/SM_Cube.SM_Cube',trs([0,0,-10],[0,0,0],[.25]*3)@M,['/Game/A2/MaterialLibrary/PrototypeMats/MI_BasicColor_GrayMedium.0'],'NoCollision')
    T=trs([103,49,49],[0,0,0],[1]*3)@trs([0,0,-10],[0,0,0],[.25]*3)@M; q=T[:3,:3]/np.linalg.norm(T[:3,:3],axis=1)[:,None]
    out['buttons'].append(dict(trap=trap,action=action,piece=mesh,push=False,cooldown=d.get('default__cooldownLength',0),text=d.get('default__buttonText',''),zone=box(trs([9.39,0,0],[0,0,0],[.7355,.6105,.6105])@M,[32*.5,32*.5,32*.5]),textPos=(C@T[3,:3]*.01).round(4).tolist(),textFwd=(C@q[0]).round(5).tolist(),textUp=(C@q[2]).round(5).tolist(),em=round(20*float(np.linalg.norm(T[2,:3]))/1.2*.01,5),**at(M)))
ACTION={'ActivateTrapDoor':'CloseDoors','ActivateFan':'Fan','Reverse':'Reverse','ActivateRotisserie':'Faster','Activate Slime':'Slime','Activate\nSpinners':'Faster','Reverse\nSpinners':'Reverse','ActivatePlinko':'Plinko','ActivateBall':'BigBall'}
HB='/Game/A2/Characters/HeartBall/SM_HeartBallA_1m.SM_HeartBallA_1m'; lastball=[]
def ball(trap,n,mesh,M,r,mat=None):
    global cur
    k=cur; cur=None; q=M.copy(); q[:3,:3]=q[:3,:3]/np.linalg.norm(q[:3,:3],axis=1)[:,None]*(2*r); lastball[:]=[piece(trap,n,'BALL',mesh,q,[mat] if mat else [],'NoCollision')]; cur=k
def one(trap,o,S,axes=False):
    t=o['prefabType']; M=mat(o)@S; n=o['name']; mv=lambda pcs,kind,**k: out['movers'].append(dict(trap=trap,name=n,kind=kind,pieces=pcs,**at(M),**k))
    if t in P1:
        pcs=build(trap,o,P1[t],M); k={}
        if t=='TrapStickySlime': k=dict(up=unity(trs([0,0,1170])@M)['pos'])
        if t=='TrapFan': m,p=ids.tree('BP_Trap_Fan')['Collision']; k=dict(zone=box(m@M,[32,32,32]))
        if t=='TrapFallingBlock' and n in('CatchWall','CannonLaunchBlock'): k=dict(fall=o['serverData']['Blueprint']['FallingDistance']*.01)
        mv(pcs,'Axe' if axes else KIND[t],**k)
    elif t=='BasicButton2': button(trap,o,M,ACTION[o['serverData']['default__buttonText']])
    elif t=='aa_se_BP_PushButton': button(trap,o,M,'Bomb' if 'Bomb' in n else 'Axes',True)
    elif t in('SmallDeathBallSpawner','DeathBallSpawner'):
        big=t=='DeathBallSpawner'; ball(trap,n,HB,M,3. if big else .9,'/Game/A2/Characters/HeartBall/Materials/MI_SIM_%sBall.0'%('Rage' if big else 'Meh')); f=C@(M[0,:3]/np.linalg.norm(M[0,:3])); out['balls'].append(dict(piece=lastball[0],trap=trap,kind='Big' if big else 'Plinko',radius=3. if big else .9,bounce=.2 if big else .65,mass=10. if big else 1.,push=1.,shove=(f*-26).round(4).tolist() if big else [0,0,0],**at(M)))
    elif t=='aa_se_BP_RemoteControlBall': e=raw(o,'SphereComponent','sphereRadius'); w=raw(o,'MovementComponent','effectiveRadius'); r=flt(w)*.01 if w else .75; ball(trap,n,'/Game/netcore/Balls/Ball_TackleBall_A01/SM_Ball_TackleBallA01_1m.SM_Ball_TackleBallA01_1m',M,r); out['balls'].append(dict(piece=lastball[0],trap=trap,kind='Remote',name=n,radius=r,bounce=.5,mass=1.,push=1.,shove=[0,0,0],**at(M)))
    elif t=='aa_se_BP_RemoteTransmitter_Joystick':
        b=piece(trap,n,'Base',CUBE,trs([0,0,-8],[0,0,0],[.35,.09,.28])@M,['/Game/A2/MaterialLibrary/PrototypeMats/MI_BasicColor_Orange.0'],'NoCollision'); s=piece(trap,n,'Stick','/Game/A2/Enviro/Props/Interactables/SM_Scrap_Joystick.SM_Scrap_Joystick',M,[],'NoCollision'); c=raw(o,'Grabbable','rotateConeParams'); out['sticks'].append(dict(trap=trap,drives='Bomb' if 'Bomb' in n else n.replace('Joystick',''),piece=s,cone=struct.unpack('<f',c[-4:])[0],**at(M)))
    elif t=='aa_se_BP_Scraprun_Catcher': g=build(trap,o,'BP_Scraprun_Catcher',M,skip='Boundaries'); by={p['comp']:'SCRAPRUN|%s|%s'%(p['label'],p['comp']) for p in place if p['label']=='%s_%s'%(trap,n)}; out['zones'].append(dict(trap=trap,kind='Catcher',catcher=by['Catcher'],target=by['SM_VFX_SCR_Target01a'],beam=by['Spotlight'],**box(M,[878.94684,2000,500])))
    elif t=='aa_se_LE_BP_LightSwitch':
        g=build(trap,o,'BP_LightSwitch',M); out['switches'].append(dict(trap=trap,action='Cannon' if n=='CannonSwitch' else 'Checkpoint1' if trap.startswith('05') else 'Checkpoint2',lever=next(i for i in g if i.endswith('SM_LightSwitch')),**at(M)))
    elif t=='aa_se_Mesh': piece(trap,n,'Mesh',numbered(raw(o,'Mesh','Mesh')),M)
    elif t=='BP_AnchoredGatlingGun': g=piece(trap,n,'Gun','/Game/A2/Enviro/Props/Interactables/SM_Turret_01a.SM_Turret_01a',M,[],'NoCollision'); out['guns'].append(dict(trap=trap,piece=g,ammo=3,speed=25.,grab=unity(trs([0,-41.54,7.71])@M)['pos'],**at(M)))
    elif t=='aa_se_BP_ImpulseGrenadeBucket': g=build(trap,o,'BP_ImpulseGrenadeBucket',M,skip='Cooldown'); out['buckets'].append(dict(trap=trap,live=4,**at(M)))
    elif t=='aa_se_BP_MovableCube': b=raw(o,'MovableMesh','Mesh'); g=piece(trap,n,'Plate',numbered(b),M); out['plates'].append(dict(trap=trap,team=0 if 'Runner' in n else 1,piece=g,**at(M)))
    elif t=='aa_se_BP_PressurePlateSocketMesh': piece(trap,n,'Socket',numbered(raw(o,'StaticMesh','Mesh')),M)
    elif t=='PrimitiveCubePurpleTrigger': out['zones'].append(dict(trap=trap,kind='RunnerPlate' if 'Runner' in n else 'ScrapperPlate',**box(M,[50,50,50])))
    elif t=='aa_se_BP_Scraprun_MatchTypeBoard': build(trap,o,'BP_Scraprun_MatchTypeBoard',M); out['boards'].append(dict(trap=trap,menu='WBP_MatchStartScreen',w=300,h=450,px=round(.01*float(np.linalg.norm(M[2,:3])),5),see=round(math.hypot(10*2,10*1.25),2),**at(trs([0,44.38466,-38.460682],[0,90,0])@M)))
    elif t=='GravityVolume': out['zones'].append(dict(trap=trap,kind='Launch',up=(C@(M[2,:3]/np.linalg.norm(M[2,:3]))).round(5).tolist(),**box(M,[50,50,50])))
    elif t.startswith('aa_se_'):
        b=t[6:]; b='LE_'+b if os.path.exists(R+'bp/LE_'+b+'.json') and b.startswith(('SM_','Scraprun')) else b
        if b in('BP_Empty_Scene','BP_Explosion'): 
            if b=='BP_Explosion': ball(trap,n,'/Game/A2/Enviro/Props/Interactables/SM_Bomb_01a.SM_Bomb_01a',M,.5); out['balls'].append(dict(piece=lastball[0],trap=trap,kind='Bomb',radius=1.,bounce=0.,mass=1.,push=0.,shove=[0,0,0],**at(M)))
            return
        g=build(trap,o,b,M,skip='Congrats' if b=='BP_ScraprunEndTrap' else None)
        if b=='BP_ScraprunEndTrap':
            m,p=ids.tree(b)['ChildActor']; out['zones'].append(dict(trap=trap,kind='End',**box(m@M,[32,32,32]))); m,p=ids.tree(b)['Congrats!']; T=m@M; q=T[:3,:3]/np.linalg.norm(T[:3,:3],axis=1)[:,None]; out['texts'].append(dict(trap=trap,name='Congrats',pos=(C@T[3,:3]*.01).round(4).tolist(),fwd=(C@q[0]).round(5).tolist(),up=(C@q[2]).round(5).tolist(),em=round((p.get('WorldSize') or 26)/1.2*.01,5),color='2B8100'))
        if not g: print('  nothing built for',trap,t)
    elif t in('TrapFlipper','BP_ScraprunTrapDescriptor','BasicButton','aa_se_BP_ButtonPodium'): pass
    else: print('  ? ',trap,t,n)
v2=objs('Scraprun2')
for i,t in COURSE:
    n='%02d %s'%(i,t.split('/')[-1].replace('v2:','').replace('Scraprun','')); cur=dict(name=n,slot=i,pieces=[]); traps.append(cur)
    if t=='v2:Axes':
        for o in v2:
            p=V(o.get('position') or 0)
            if o['name'].startswith('RotateBar_'): one(n,o,MAIN,True)
            elif o['prefabType']=='aa_se_BP_Cube_ScraprunActor' and p[2]<-2800: one(n,o,MAIN)
            elif o['name']=='SpinningAxesPushButton' or o['prefabType']=='aa_se_BP_ButtonPodium' and abs(p[2]+2642.079)<1: one(n,o,MAIN) if 'Push' in o['name'] else build(n,o,'BP_ButtonPodium',mat(o)@MAIN)
    elif t=='v2:Cannon':
        for o in v2:
            p=V(o.get('position') or 0)
            if o['name'] in('CatchWall','SwitchStand_1','SwitchStand_2','CannonSwitch','LaunchVolume','CannonLaunchBlock') or o['prefabType']=='aa_se_BP_CannonMesh_ScraprunActor' or o['prefabType']=='aa_se_BP_Cube_ScraprunActor' and p[2]>-2800:
                if o['name'].startswith('SwitchStand'): build(n,o,'BP_Trap_StickySlime',mat(o)@MAIN,only='^Platform$')
                else: one(n,o,MAIN)
    else:
        for o in objs(t): one(n,o,SLOT[i])
# ---- the round's own furniture
cur=None; HIDE=trs([0,0,-9000])@MAIN; ball('Kit','Shot',HB,HIDE,.25,'/Game/A2/Characters/HeartBall/Materials/MI_SIM_MehBall.0'); out['shot']=lastball[0]; ball('Kit','Grenade','/Game/A2/Progression/ImpulseGrenade/SM_ImpulseGrenade.SM_ImpulseGrenade',HIDE,.0625,'/Game/A2/Progression/ImpulseGrenade/MI_ImpluseGrenade.0'); out['grenade']=lastball[0]
for c,q in(('Fade','MI_SIM_Trim_Holo_01_CSM_FadeOut'),): piece('Kit',c,'Look',CUBE,HIDE,['/Game/A2/MaterialLibrary/Enviro/Trims/SIM/%s.0'%q] if q else [],'NoCollision')
for o in objs('Scraprun3'):
    t=o['prefabType']; M=mat(o)@MAIN; n=o['name']
    if t=='aa_se_BP_AirlockDoor_Checkpoint':
        g=build('Round',o,'BP_AirlockDoor_Checkpoint',M,skip='PingVFX'); f=lambda s:[i for i in g if s in i]; out['gates'].append(dict(index=2 if '2' in n else 1,door=f('GateStatesDoor')[0],wall=f('AdditionalBlocker')[0],ping=unity(trs([-94.3,0,447.7])@M)['pos'],**at(M)))
    elif t=='teamChange': m,p=ids.tree('BP_TeamChangeActor')['InteriorOverlapCollider']; q,_=ids.tree('BP_TeamChangeActor')['TeamClearerCollider']; out['zones'].append(dict(trap='',kind='Team',name=n,team=o['serverData']['teamIndex'],clear=o['serverData']['teamIndexToClearTo'],back=box(q@M,[32,32,32]),**box(m@M,[32,32,32])))
    elif t=='PrimitiveCubeForceField': g=piece('Round',n,'Field',CUBE,M,['/Game/A2/MaterialLibrary/Enviro/Trims/SCP/MI_SCP_ForceField_01.0']); out['zones'].append(dict(trap='',kind='Field2' if n.endswith('_2') else 'Field1',piece=g,**box(M,[50,50,50])))
    elif t=='StandardCubePurple': out['zones'].append(dict(trap='',kind='NearEnd' if 'NearEnd' in n else 'Entrance',**box(M,[50,50,50])))
    elif t=='aa_se_BP_Signs_3DTracking': g=build('Round',o,'BP_Signs',M); T=trs([45,0,70])@M; q=T[:3,:3]/np.linalg.norm(T[:3,:3],axis=1)[:,None]; out['signs'].append(dict(gate=0,piece=g[0],text='Checkpoint',textPos=(C@T[3,:3]*.01).round(4).tolist(),fwd=(C@q[0]).round(5).tolist(),up=(C@q[2]).round(5).tolist(),key=o['idx'],**at(M)))
    elif t=='aa_se_BP_ScraprunKillerArea': K=dict(name='Scrappers',slot=-1,pieces=[]); cur=K; build('Killer',o,'BP_ScraprunKillerArea',M); cur=None
    elif t=='aa_se_BP_ScraprunWarningFX':
        g=[piece('Round',n,c,mesh,m@M,[],'NoCollision') for c,mesh,m in(('Final','/Game/A2/Effects/Scraprun/Signs/LastTrap/SM_VFX_SCRSignFInalTrap01a.SM_VFX_SCRSignFInalTrap01a',np.eye(4)),('Warning','/Game/A2/Effects/Scraprun/Signs/WarningCollapse/SM_VFX_SCR_Sign_Collapse02a.SM_VFX_SCR_Sign_Collapse02a',trs([0,-18.2,0])))]; out['warnings'].append(dict(last=g[0],over=g[1]))
    elif t=='aa_se_BP_Scraprun_Scoreboard_Global': build('Round',o,'BP_Scraprun_Scoreboard_Global',M); out['boards'].append(dict(trap='',menu='WBP_Scoreboard_Scraprun_Global',w=500,h=250,px=.01,see=60,**at(trs([0,49.88093,-16.193027],[0,90,0])@M)))
    elif t=='Scoreboard': out['boards'].append(dict(trap='',menu='Scoreboard',w=0,h=0,px=.75,see=60,**at(M)))
    elif t=='GameSoundActor': out['texts'].append(dict(trap='',name='Speaker',pos=unity(M)['pos'],fwd=[0,0,1],up=[0,1,0],em=0,color=''))
# which signs belong to which gate: the ids stored on the gates, compared with the signs' own
for o in objs('Scraprun3'):
    if o['prefabType']=='aa_se_BP_AirlockDoor_Checkpoint':
        b=raw(o,'root','checkpointSignage')
        for s in out['signs']:
            w=[x for x in s['key'].replace('-','')]; k=bytes.fromhex(s['key'].replace('-','')); parts=[k[i:i+4][::-1] for i in range(0,16,4)]
            if any(q in b for q in parts[1:]) : s['gate']=2 if '2' in o['name'] else 1
# ---- where a fallen runner lands
P=json.load(open(R+'levels/ScrapRun_Pipes.json',encoding='utf-8')); rt=lambda x:P[int(x['Properties']['RootComponent']['ObjectPath'].split('.')[-1])]['Properties']; ts=next(x for x in P if x['Type']=='BP_ScraprunTeleporterSystem_C'); q=rt(ts)['RelativeLocation']; TM=trs([q[k] for k in 'XYZ'])@BASE; T=ids.tree('BP_ScraprunTeleporterSystem')
goal=[nm(a) for a in ts['Properties'].get('OrderedTeleportActors',[])]; actors={x['Name']:rt(x)['RelativeLocation'] for x in P if x['Type']=='Actor'}
fall=dict(floor=box(T['MainTeleporterTrigger'][0]@TM,[32]*3),bounds=box(T['MainBounds'][0]@TM,[32]*3),areas=[box(T['TeleportSelectionTrigger%d'%i][0]@TM,[32]*3) for i in range(1,9)],spots=[unity(trs([actors[a][k] for k in 'XYZ'])@BASE)['pos'] for a in goal],props={k:v for k,v in ts['Properties'].items() if not isinstance(v,(dict,list))})
def gravity():
    r=[]
    for x in P:
        if x['Type']!='BP_GravityVolume_C': continue
        p=rt(x); g=lambda k,d,n:[(p.get(k) or {}).get(c,d) for c in n]; m=trs(g('RelativeLocation',0,'XYZ'),g('RelativeRotation',0,('Pitch','Yaw','Roll')),g('RelativeScale3D',1,'XYZ'))@BASE; r.append(dict(up=(C@(m[2,:3]/np.linalg.norm(m[2,:3]))).round(5).tolist(),strength=float(x['Properties'].get('Gravity',-550.)),**box(m,[32]*3)))
    return r
for t in traps: t['seconds']=285/22   # Scraprun2: MatchLengthSeconds 285 over its 22 sections
json.dump(dict(traps=traps,killer=K,fall=fall,pipes=gravity(),grip=[dict(id=k,grip=v) for k,v in grip.items()],props=prop,**out),open('F:/ODMapKit/Station/Data/scraprun.json','w'),indent=1); json.dump(place,open(R+'extra_scrap.json','w'))
print('pieces',len(place),'traps',len(traps),{k:len(v) for k,v in out.items() if isinstance(v,list)},'fall spots',len(fall['spots']),fall['props'],'pipes',len(gravity()),'signs',[(s['pos'],s['gate']) for s in out['signs']])
def fp(g): r=re.sub('^/Engine/','Engine/Content/',re.sub('^/Game/','A2/Content/',g.rsplit('.',1)[0])).lstrip('/'); return any(os.path.exists(R+d+c) for d in('st/','mp/','','sc/') for c in(r+'/'+g.rsplit('.',1)[1]+'.glb',r+'.glb'))
need=sorted({p['mesh'] for p in place if not fp(p['mesh'])}); print('models still to export',len(need)); print('\n'.join(need))
