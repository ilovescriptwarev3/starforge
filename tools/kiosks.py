"""kiosks.py : where every live screen stands and which of the game's menus it shows -> Station/Data/kiosks.json"""
import json,re,collections,numpy as np,sys; sys.path.insert(0,'F:/ODMapKit/tools'); import ids
R='F:/ODMapKit/raw/'; S=json.load(open(R+'station.json',encoding='utf-8')); C=np.array([[-1,0,0],[0,0,1],[0,1,0]],float); import shop; shop.add(S); __import__('maps').add(S); shop.kiosks(S); ids.number(S['place']); PL={p['id']:p for p in json.load(open('F:/ODMapKit/Station/Data/place.json'))['place'] if p.get('id')}
A=collections.OrderedDict()
for x in S['place']:
    if not x.get('far') and x.get('actor') and not x['actor'].startswith('StaticMeshActor'): A.setdefault((re.sub(r'_C(_\d+)?$|_C_.*$','',x['actor']),x['level'],x['label'],x['n']),[]).append(x)
def un(M):
    p=C@M[3,:3]*.01; f=C@M[0,:3]; u=C@M[2,:3]; return dict(pos=p.round(4).tolist(),fwd=(f/np.linalg.norm(f)).round(5).tolist(),up=(u/np.linalg.norm(u)).round(5).tolist())
# actor : (menu, part the screen hangs on, width, height, metres it shows from)
SCREEN={'BP_SharedIAPKiosk':('WBP_SharedIAPKiosk','WidgetTarget',490,240,2.6),'BP_SharedATMKiosk':('WBP_SharedATMKiosk','WidgetTarget',490,240,5),'BP_SharedCustomizationKiosk':('WBP_Customization','WidgetTarget',800,380,8),'BP_SharedSettingsAndSafetyKiosk':('WBP_SettingsAndSafety','WidgetTarget',800,380,8),'BP_SettingsAndSafetyKiosk':('WBP_SettingsAndSafety','Widget',800,380,8),'BP_ArenaSettingsKiosk':('ARENA','Widget',800,380,8),'BP_UniversalQuestKiosk':('WBP_UniversalQuestKiosk','WidgetTarget',1024,714,5),
'BP_DriftballMatchmaker_Kiosk':('WBP_DriftballMatchmakerWidget','Widget',800,380,8),'BP_Station_Browser_Kiosk':('WBP_StationBrowser','Widget',800,380,8),'BP_RosterParent':('WBP_Roster','UI TargetPoint',540,880,30),'BP_RosterParent_ScraprunRunners':('WBP_Scraprun_RosterRunners','UI TargetPoint',540,880,30),'BP_Scraprun_Scoreboard_Global_Mirror':('WBP_Scoreboard_Scraprun_Global','Widget',500,250,40)}
# station name signs whose level turns the words round again, because the sign itself hangs upside down
TURN={}
import glob,os
for f in glob.glob(R+'signs/*.json'):
    J=json.load(open(f,encoding='utf-8')); act=[x['Name'] for x in J if x['Type']=='BP_Station_Nameplate_C']
    for x in J:
        p=x.get('Properties') or {}; r=p.get('RelativeRotation'); o=str((x.get('Outer') or {}).get('ObjectPath' if isinstance(x.get('Outer'),dict) else 0,'')) if isinstance(x.get('Outer'),dict) else ''
        if x['Type']=='AxTextRenderComponent' and r and o.rsplit('.',1)[-1].isdigit() and J[int(o.rsplit('.',1)[-1])]['Type']=='BP_Station_Nameplate_C':
            M=np.eye(4); M[:3,:3]=ids.rotm(r['Pitch'],r['Yaw'],r['Roll']); M[3,:3]=[p['RelativeLocation'][c] for c in 'XYZ']; TURN[os.path.basename(f)[:-5],J[int(o.rsplit('.',1)[-1])]['Name']]=M
print('turned signs',list(TURN))
PAR={'BP_ArenaSettingsKiosk':'BP_SettingsAndSafetyKiosk','BP_Scraprun_Scoreboard_Global_Mirror':'BP_Scraprun_Scoreboard_Global'}; K=[]; X=[]; miss=collections.Counter(); seen=collections.Counter()
def tree(bp):
    t=dict(ids.tree(PAR[bp])) if bp in PAR else {}; o=ids.tree(bp); t.update({k:v for k,v in o.items() if k not in t}); return t
for (bp,lv,lab,n),xs in A.items():
    T=None
    if bp in SCREEN or bp in('BP_Station_Nameplate','BP_MatchmakingStatusBoard','BP_MatchmakingStatusBoard_BigMap','BP_PartyBoxActor'):
        try: T=tree(bp if bp!='BP_MatchmakingStatusBoard_BigMap' else 'BP_MatchmakingStatusBoard')
        except FileNotFoundError: miss[bp+' no file']+=1; continue
        x=next((x for x in xs if x['comp'] in T and x['id'] in PL),None) or next((x for x in xs if x['id'] in PL),None)
        if x is None: miss[bp+' not placed']+=1; continue
        rel=T[x['comp']][0] if x['comp'] in T else np.eye(4); root=np.linalg.inv(rel)@np.array(x['m'],float).reshape(4,4); g=PL[x['id']]['group']; seen[bp]+=1
        if x['comp'] not in T: miss[bp+' part '+str(x['comp'])]+=1
    if bp in SCREEN:
        w,part,W,H,d=SCREEN[bp]
        if part not in T: miss[bp+' no '+part+' in '+str(list(T))[:200]]+=1; continue
        M=T[part][0]@root; K.append(dict(menu=w,actor=bp,group=g,level=lv.split('>')[-1],w=W,h=H,see=d,px=round(float(np.linalg.norm(M[1,:3]))*.01,6),**un(M)))
    elif T:
        for c,(m,p) in T.items():
            a=p.get('Text')
            if not a: continue
            if bp=='BP_Station_Nameplate': m=TURN.get((lv.split('>')[-1],lab),m)
            al=lambda k,d:{'Left':0,'Center':1,'Right':2,'TextTop':0,'TextCenter':1,'TextBottom':2,'QuadTop':0}.get(str(p.get(k,'')).split('_')[-1],d); s=(a.get('LocalizedString') or a.get('SourceString') or '').replace('<br>','\n'); M=m@root; tc=p.get('TextRenderColor') or {}
            X.append(dict(actor=bp,part=c,group=g,level=lv.split('>')[-1],text=s,size=round(p.get('WorldSize',26)*float(np.linalg.norm(M[2,:3]))*.01,5),h=al('HorizontalAlignment',0),v=al('VerticalAlignment',2),color=[tc.get(k,255) for k in 'RGBA'],see=p.get('RenderCullDistanceInMeters',60),**un(M)))
import maps
for x in S['place']:   # the call buttons of the tow robots
    if x.get('comp')=='ButtonMesh' and x['actor'].startswith('BP_TowbotTransportButton'):
        t=dict(ids.tree('BP_TowbotTransportButton')); w=ids.tree('BP_TowbotTransportButton_wPlinth'); b=next((y for y in S['place'] if y['level']==x['level'] and y['label']==x['label'] and y['comp']=='SM_SM_Podium_0Q'),None)
        if b is None or x['id'] not in PL: continue
        root=np.linalg.inv(w['SM_SM_Podium_0Q'][0])@np.array(b['m'],float).reshape(4,4); p=dict(t['AxTextRender'][1]); p.update(w['AxTextRender'][1]); M=w['AxTextRender'][0]@root; tc=p.get('TextRenderColor') or {}
        X.append(dict(actor='BP_TowbotTransportButton',part='AxTextRender',group=PL[x['id']]['group'],level=x['level'].split('>')[-1],text='Return to Plaza',size=round(p.get('WorldSize',26)*float(np.linalg.norm(M[2,:3]))*.01,5),h=1 if 'Center' in str(p.get('HorizontalAlignment')) else 0,v={'TextTop':0,'TextCenter':1}.get(str(p.get('VerticalAlignment','')).split('_')[-1],2),color=[tc.get(k,255) for k in 'RGBA'],see=20,**un(M)))
for mp,f in(('Shuttle','PlayerStart_FTUE'),):   # loose signs
    J=json.load(open(R+'levels/'+f+'.json',encoding='utf-8'))
    for x in J:
        p=x.get('Properties') or {}
        if x['Type']=='AxTextRenderComponent' and p.get('Text') and 'AxTextRenderActor' in json.dumps(x.get('Outer')):
            q=[(p.get(k) or {}) for k in('RelativeLocation','RelativeRotation','RelativeScale3D')]; M=np.eye(4); M[:3,:3]=np.diag([q[2].get(c,1) for c in 'XYZ'])@ids.rotm(*[q[1].get(c,0) for c in('Pitch','Yaw','Roll')]); M[3,:3]=[q[0].get(c,0) for c in 'XYZ']; tc=p.get('TextRenderColor') or {}
            X.append(dict(actor='AxTextRenderActor',part='Text',group=mp,level=f,text=p['Text']['SourceString'].replace('\r',''),size=round(p.get('WorldSize',26)*float(np.linalg.norm(M[2,:3]))*.01,5),h=1 if 'Center' in str(p.get('HorizontalAlignment')) else 0,v={'TextTop':0,'TextCenter':1}.get(str(p.get('VerticalAlignment','')).split('_')[-1],2),color=[tc.get(k,255) for k in 'RGBA'],see=p.get('RenderCullDistanceInMeters',60),**un(M)))
json.dump(dict(screens=K,texts=X),open('F:/ODMapKit/Station/Data/kiosks.json','w'),indent=0); print(len(K),'screens',collections.Counter((k['menu'],k['actor']) for k in K)); print(len(X),'texts',collections.Counter((k['actor'],k['part']) for k in X)); print('miss',dict(miss)); print(collections.Counter(k['px'] for k in K))
