"""sounds.py : the game's sound events -> Station/Data/sounds.json and the wav files they use (Assets/Station/Sound)"""
import sys,os; os.environ.setdefault('GUARD_MB','900'); sys.path.insert(0,'F:/ODMapKit/tools'); import guard,bank,json,glob,shutil,subprocess,concurrent.futures as cf
R='F:/ODMapKit/raw/audio/'; A='F:/ODMapKit/Station/Assets/Station/Sound/'; f=bank.fnv; T={f('BallTypeSwitch'):f('BallTypeTackleball')}; H={f('BallTypeSwitch'):f('BallTypeHeartball')}; out=[]; bad=[]
def add(key,ev,sw={},last=None):
    try: L=bank.plan(ev,sw)[0]
    except Exception as e: bad.append((key,str(e))); return
    m=json.load(open(R+ev+'.json',encoding='utf-8'))[0]; d=(m.get('Properties') or {}).get('MaxAttenuationRadius') or m.get('MaxAttenuationRadius') or 5000
    if not L: bad.append((key,'nothing')); return
    out.append(dict(key=key,far=d/100,layers=[dict(alts=l) for l in L]))
g=f('GamemodeSwitch')
for ev in('Play_10sec_Countdown_SFX_GameStart','Play_10sec_Countdown_SFX_GameEnd','Play_10sec_Countdown_SFX_AfterGoal','Play_Tackleball_GameStart_Buzzer','Play_end_game','Play_Goal_Score'):
    add(ev,ev,{g:f('Default')}); add(ev+'@Soccer',ev,{g:f('Soccer')})
for ev in('Play_Tackleball_CenterRing_Ball_Enter','Play_Tackleball_CenterRing_Ball_Lock','Play_Tackleball_CenterRing_CountdownCharge','Play_Tackleball_CenterRing_Ball_Launch','Play_Tackleball_MidfieldBarrier_Loop','Stop_Tackleball_MidfieldBarrier_Loop','Play_Player_IonThrust_GrabBoostSmall','Play_Player_IonThrust_GrabBoostLarge','Play_BoostPad_Jump','Play_Challenge_Start','Play_Quest_RedCoinTimed_Collected','Play_Quest_RedCoinTimed_Complete','Play_Quest_RedCoinTimed_TickTock','Play_GAIA_WelcomeBack','Play_PlayerStart_DoorOpen','Play_PlayerStart_DoorClose','Play_Amb_SpawnShuttle','Play_PlayerStart_DoorBatteryPlaced','Play_PlayerStart_DoorBatteryRemoved','Play_TowBot_VO_ApproachesPlayer','Play_TowBot_VO_DeliversPlayer','Play_TowBot_SFX_Spawn','Play_TowBot_SFX_De_Spawn','Play_TowBot_MovementDrone'): add(ev,ev)
for i,v in enumerate([336392950,3181566884,2028005210,1635037735,111023701]): add(f'Play_Ball_Collision@{i}','Play_Ball_Collision',{**T,1584658073:v}); add(f'Play_Ball_Collision@Z{i}','Play_Ball_Collision',{**H,1584658073:v})
for i,v in enumerate([944612502,3255305156,3552872570,2471554759,3107111029]): add(f'Play_Ball_Player_Hand_Hit@{i}','Play_Ball_Player_Hand_Hit',{**T,4156105633:v}); add(f'Play_Ball_Player_Hand_Hit@Z{i}','Play_Ball_Player_Hand_Hit',{**H,4156105633:v})
D=f('DriftballAnnouncerCharacterSwitch')
for p in glob.glob(R+'Play_GameAnnouncer_*.json'):
    ev=os.path.basename(p)[:-5]
    if ev in open('F:/ODMapKit/tools/scraprun_sounds.txt').read().split(): continue   # one voice, added below
    for c in('CrankshaftAndSpark','SirDimWatt','HowardCosine'):
        try: names=bank.plan(ev,{D:f(c)})[2].get('switch',{})
        except Exception as e: bad.append((ev,str(e))); continue
        line=[k for k in names if k!=D]; alts=[]
        for v in (names[line[0]] if line else [0]):
            l=bank.plan(ev,{D:f(c),**({line[0]:v} if line else {})})[0]
            for x in l:
                for a in x:
                    if a not in alts: alts.append(a)
        if alts: m=json.load(open(R+ev+'.json',encoding='utf-8'))[0]; out.append(dict(key=ev+'@'+c,far=50,layers=[dict(alts=alts)]))
# Scraprun: its traps, countdowns, music and announcer lines (BP_GameSoundManager's Scraprun part)
for ev in open('F:/ODMapKit/tools/scraprun_sounds.txt').read().split():
    if 'GameAnnouncer' in ev:
        names=bank.plan(ev,{})[2].get('switch',{}); alts=[]
        for k in names:
            for v in names[k]:
                for x in bank.plan(ev,{k:v})[0]: alts+=[a for a in x if a not in alts]
        alts=alts or [a for x in bank.plan(ev,{})[0] for a in x]; out.append(dict(key=ev,far=50,layers=[dict(alts=alts)]))
    elif ev in('Play_Scraprun_10secCountdownMusic','Play_Scraprun_EndStinger','Play_Scraprun_GameplayMusic_Loop'):   # music containers: their tracks one after another, at the container's volume
        m=json.load(open(R+ev+'.json',encoding='utf-8'))[0]['EventCookedData']['EventLanguageMap'][0]['Value']['Media']
        for i,q in enumerate(m): out.append(dict(key=ev+('@%d'%i if i else ''),far=80,layers=[dict(alts=[dict(wav=str(q['MediaId']),db=-21. if 'End' in ev else -18.,cents=0,delay=0)])]))
    else: add(ev,ev,{g:f('Default')})
for ev,db in(('Play_Sports_PreGame_Music_Loop',-23.),('Play_Sports_LastMinute_Music',-23.),('Play_OrionDrift_Sports_10sCountdown_Music',-20.)):   # Driftball's music (its containers' own volumes)
    m=json.load(open(R+ev+'.json',encoding='utf-8'))[0]; out.append(dict(key=ev,far=(m.get('MaxAttenuationRadius') or 8000)/100,layers=[dict(alts=[dict(wav=str(m['EventCookedData']['EventLanguageMap'][0]['Value']['Media'][0]['MediaId']),db=db,cents=0,delay=0)])]))
add('Play_Ball_Movement_Loop','Play_Ball_Movement_Loop')
for ev in('Play_PledgeCore_1_InitialBuildup','Play_PledgeCore_2_ReadyPing','Play_PledgeCore_3_ReadyLoop','Play_PledgeCore_4_OnGrab','Play_PledgeCore_5_OnPull','Play_PledgeCore_6_Reset','Play_PledgeCore_7_Disengage','Play_Error'): add(ev,ev)   # the heart in the chest
used={a['wav'] for e in out for l in e['layers'] for a in l['alts']}; os.makedirs(A,exist_ok=True); os.makedirs(R+'wav',exist_ok=True)
def go(i):
    o=R+f'wav/{i}.wav'
    if os.path.exists(A+i+'.ogg'): return True   # kept as ogg: plain wav would be 1 GB
    if not os.path.exists(o): subprocess.run(['F:/ODMapKit/tools/vgmstream/vgmstream-cli.exe','-i','-o',o,R+f'wem/{i}.wem'],capture_output=True,creationflags=0x4000)
    if os.path.exists(o) and not os.path.exists(A+i+'.wav'): shutil.copy(o,A+i+'.wav')
    return os.path.exists(A+i+'.wav')
with cf.ThreadPoolExecutor(3) as x: r=dict(zip(used,x.map(go,used)))
json.dump(dict(events=out),open('F:/ODMapKit/Station/Data/sounds.json','w')); print(len(out),'events',len(used),'files, not converted',sum(not v for v in r.values()),'problems',bad[:6]); print('MB',sum(os.path.getsize(p) for p in glob.glob(A+'*.wav'))>>20)
