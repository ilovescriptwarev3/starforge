"""timedquests.py : quest lines, collection quests (beacon, chips, time limit, medal times) -> Station/Data/quests.json, in Unity metres"""
import sys; sys.path.insert(0,'F:/ODMapKit/tools')
import json,struct,base64,re,math,numpy as np,collections
L='F:/ODMapKit/raw/text/A2/Content/LevelDefinitions/Quests/'; C=np.array([[-1,0,0],[0,0,1],[0,1,0]],float)
r=json.load(open('F:/ODMapKit/raw/quests.json')); E={e['ID']:e for e in r['Entries']}; XP={x['QuestID']:sum(q['XPReward'] for w in x['QuestRewards'] for q in w['XPRewards']) for x in r['Rewards']['PermanentRewards']}; UP={c['ID']:e['ID'] for e in r['Entries'] for c in e['ChildQuests']}
up=lambda i:E.get(UP.get(i))
def frame(yaw,x,y,z): c,s=math.cos(yaw),math.sin(yaw); return x,y,z
TK=np.array([[1,0,0,0],[0,1,0,0],[0,0,1,0],[0,0,-28625,1]],float); h=math.sqrt(3)/2
PK=np.array([[-.5,0,-h,0],[0,1,0,0],[h,0,-.5,0],[-24789.977,0,14312.5,1]],float); CL=np.array([[-.5,0,h,0],[0,1,0,0],[-h,0,-.5,0],[24789.977,0,14312.5,1]],float)
def yawm(d): a=math.radians(d); c,s=math.cos(a),math.sin(a); return np.array([[c,s,0,0],[-s,c,0,0],[0,0,1,0],[0,0,0,1]])
def world(M):
    p=C@M[3,:3]*.01; fwd=C@M[0,:3]; up_=C@M[2,:3]; fwd=fwd/np.linalg.norm(fwd); up_=up_/np.linalg.norm(up_); return p.round(3).tolist(),fwd.round(5).tolist(),up_.round(5).tolist()
def chips(b):
    o=[]
    for m in re.finditer(rb'\x05\0\0\0None\0',b):
        for q in (m.start()-88,m.start()-80,m.start()-85,m.start()-84,m.start()-81):   # a flag may sit between the transform and the name
            if q<0: continue
            f=struct.unpack_from('<10d',b,q)
            if abs(sum(x*x for x in f[:4])-1)<1e-3 and all(.01<abs(x)<50 for x in f[7:]) : o.append(list(f[4:7])); break
        else: o.append(None)
    return o
def raw(v): return base64.b64decode(v['value'] if isinstance(v,dict) else v)
def T(p,rot): M=yawm(rot[1] if isinstance(rot,list) else 0); M[3,:3]=p; return M
B=[]; PARTS=[]; from ids import rotm
def loc(l,r=(0,0,0),k=1.): m=np.eye(4); m[:3,:3]=rotm(*r)*k; m[3,:3]=l; return m
KD='/Game/A2/Enviro/Props/Kiosk/'
def stand(M,lv):
    """the beacon's own parts (BP_ProgressionButton) and its screen; M = actor to world"""
    n=len(B); lab=f'QuestBeacon_{n}'; BR=loc((7.952993,0,42.623276),(0,-270,-74.02589))
    for c,mesh,m,col in(('Base',KD+'SM_Quest_Beacon_02a.SM_Quest_Beacon_02a',loc((0,0,0),(0,-90,0)),'BlockAll'),('Button',KD+'SM_Quest_Beacon_Button_02a_Taller.SM_Quest_Beacon_Button_02a_Taller',loc((0,0,4.44))@BR,'NoCollision'),('Cone','/Game/A2/Progression/Button/SM_GlyphCone.SM_GlyphCone',loc((1.389,0,61.4),(0,30,0)),'NoCollision')):
        W=(m@M).ravel().tolist(); PARTS.append(dict(level=lv,actor='BP_ProgressionButton_C',label=lab,comp=c,mesh=mesh,m=W,own=W,lmres=0,mats=[],col=col,lightId=None))
    p,f,u=world(loc((6,-60,50))@M); return dict(level=lv.split('>')[-1],label=lab,group={'PKR':'Parkour','CLB':'Club','TKB':'TackleBall'}[lv.split('>')[-1][:3]],spos=p,sfwd=f,sup=u)
def add(M,F,ch,**k):
    W=M@F; p,f,u=world(W); c=[(C@((np.array([*x,1])@W)[:3])*.01).round(3).tolist() for x in ch]; B.append(dict(pos=p,fwd=f,up=u,chips=[v for x in c for v in x],**k))
if __name__=='__main__':
    for n,F,loc_ in(('PKR_Quest_a2level',PK,'Parkour'),('CLB_Quests_a2level',CL,'Club')):
        O=[x['value'] for x in json.load(open(L+n+'/level.json',encoding='utf-8'))['value']['objects'].values()]; btn={x['serverData']['TargetQuest']:x for x in O if 'Button' in x['name']}
        for i,x in enumerate(v for v in O if 'RedCoin' in v['name']):
            s=x['serverData']; c=chips(raw(s['CoinTransforms_v2'])); assert None not in c,(n,i); q=btn[s['TargetQuest']]; M=T(x['position'],x['rotation'])@F; A=[(C@((np.array([*k,1])@M)[:3])*.01).round(3).tolist() for k in c]
            p,f,u=world(T(q['position'],q['rotation'])@F); B.append(dict(**stand(T(q['position'],q['rotation'])@F,'>Station_Prime_02_P>LIs_PKR>PKR_QuestBeacons' if loc_=='Parkour' else '>Station_Prime_02_P>LIs_CLB_02>CLB_QuestBeacons'),id=s['TargetQuest'],title='',quest='',line='',location=loc_,number=i+1,pos=p,fwd=f,up=u,chips=[v for k in A for v in k],duration=s['Duration'],fast=s['DoubleTickSoundDuration'],gold=0,silver=0,bronze=0))
    O=[x['value'] for x in json.load(open(L+'TKB_FTUE_Quests_a2level/level.json',encoding='utf-8'))['value']['objects'].values()]; K=collections.defaultdict(dict)
    for x in O: a=re.match(r'aa_se_BP_(\w+?)_(\w+)$',x['name']); K[a[2]][a[1]]=x
    for k,x in K.items():
        P=x['ProgressionCourse']['serverData']['Properties']; tid=raw(P.get('TargetQuest') or P['Root'].get('TargetQuest') or x['ProgressionButton']['serverData']['Properties'].get('TargetQuest') or x['ProgressionButton']['serverData']['Properties']['Root']['TargetQuest'])[4:20].hex(); e=E.get(tid); ti=raw(P['Root']['tiers']); t=[]
        for m in re.finditer(rb'TieredCourseReward\0',ti): j=m.end(); t.append((ti[j+3:j+19].hex(),round(struct.unpack_from('<f',ti,j+20)[0],2)))
        kinds={(E[a]['Title'].rsplit('_',1)[1] if a in E else a):v for a,v in t}; c=chips(raw(x['Course']['serverData']['Properties']['Root']['entryData'])); q=x['ProgressionButton']; M=T(x['Course']['position'],x['Course']['rotation'])@TK
        print(k,e and e['Title'],e and up(tid)['Name'],kinds,'chips',len(c),c.count(None),list(x['ProgressionCourse']['serverData']['Properties']['Root']))
        lim=lambda w:round(struct.unpack('<f',raw(x['Course']['serverData']['Properties']['Root'][w])[-4:])[0],2)
        A=[(C@((np.array([*z,1])@M)[:3])*.01).round(3).tolist() for z in c if z]; p,f,u=world(T(q['position'],q['rotation'])@TK); Q=up(tid) or {}; LN=up(Q.get('ID')) or {}
        B.append(dict(**stand(T(q['position'],q['rotation'])@TK,'>Station_Prime_02_P>LIs_TKB_02>TKB_QuestBeacons'),id=tid,title=e['Name'] if e else '',quest=Q.get('Name',''),line=LN.get('Name',''),location='Driftball',number=1,pos=p,fwd=f,up=u,chips=[v for z in A for v in z],duration=lim('timeLimit'),fast=lim('warningTimeLimit'),gold=kinds.get('Gold',0),silver=kinds.get('Silver',0),bronze=kinds.get('Bronze',0)))
    CH=np.eye(4); CH[3,:3]=[0,0,-28625]; PARTS.append(dict(level='>Station_Prime_02_P>LIs_TKB_02>TKB_QuestBeacons',actor='BP_RedCoin_C',label='Chip',comp='Chip',mesh='/Game/A2/Progression/TimedQuest/SM_Quest_ChipCube_01a.SM_Quest_ChipCube_01a',m=CH.ravel().tolist(),own=CH.ravel().tolist(),lmres=0,mats=[],col='NoCollision',lightId=None,hidden=True)); json.dump(PARTS,open('F:/ODMapKit/raw/quest_parts.json','w'))
    LINES=[]
    for e in sorted((e for e in r['Entries'] if 'QuestLine' in e['Type'] and not e['bTestQuest']),key=lambda e:e['OrderPriority']):
        qs=[]
        for c in e['ChildQuests']:
            q=E[c['ID']]; qs.append(dict(id=q['ID'],key=q['Title'],name=q['Name'],text=q['Description'],need=3 if q['Title'].endswith('Win3') else 20 if q['Title']=='Quest_Predator' else 50 if q['Title']=='Quest_Excelsior' else 1,tasks=[dict(id=x['ID'],name=E[x['ID']]['Name']) for x in q['ChildQuests']]))
        LINES.append(dict(id=e['ID'],key=e['Title'],name=e['Name'],text=e['Description'],location=e['Location'],glyph=e['GlyphID'],xp=XP.get(e['ID'],0),pre=[p['QuestID'] if isinstance(p,dict) and 'QuestID' in p else str(p) for p in e['PrerequisiteQuests']],quests=qs))
    json.dump(dict(lines=LINES,beacons=B),open('F:/ODMapKit/Station/Data/quests.json','w'),indent=0); print('lines',len(LINES),'beacons',len(B),[(b['title'] or b['location'],b['duration'],len(b['chips'])//3) for b in B]); print(LINES[1]['pre'],[ (l['name'],l['glyph']) for l in LINES])
