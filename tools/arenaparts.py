"""arenaparts.py : the pieces a match brings with it (screens, ball, sign, shield doors, midfield walls) at the places the game's level files give. Called by hidden.py."""
import json,re,ids,numpy as np
L='F:/ODMapKit/raw/text/A2/Content/LevelDefinitions/'; T='/Game/A2/Enviro/Sets/Tackleball/Arena/'
FILE={'BP_Ethan_DriftballBigMapModuleSlot_C':'driftballtestmode_a2level','BP_JakeBallModuleSlotA_C':'arena_jakeball_a2level','BP_DriftballBigMapModuleSlot_Ares_C':'driftballcomp_a2level','BP_ZDriftModuleSlot_C':'Z-DriftGameJam2025/zdrift_a2level','BP_ZDriftModuleSlot_Ares_Simple_C':'Z-DriftGameJam2025/zdrift_a2level','BP_ModuleSlot_BigSoccer_C':'soccer/soccer_big_a2level'}
def trs(l,r=(0,0,0),s=(1,1,1)): m=np.eye(4); m[:3,:3]=np.diag(s)@ids.rotm(*r); m[3,:3]=l; return m
GOALFX='/Game/A2/Effects/TackleBall/Goal/MainGoal/Model/SM_VFX_TKBGoal'
def training():
    t=ids.tree('BP_TackleballTraining'); out=[]
    for n,(m,p) in t.items():
        s=(p.get('StaticMesh') or {}).get('ObjectPath','').rsplit('.',1)[0]
        if s and re.search('Button|Kiosk|monitor',n): out.append(('T_'+n,s,m))
    out.append(('T_BALL','/Game/netcore/Balls/Ball_TackleBall_A01/SM_Ball_TackleBallA01_1m',trs((0,540,-20),(0,0,0),(.34,)*3)))
    out.append(('T_GATE','/Game/Developers/JaxonStrembitsky/Meshes/SM_TKB_TrainingTeamChangeMesh',trs((2.93,0,0),(0,0,0),(.5,)*3)@trs((0,57.21,34.79),(0,-90,0),(1.0583,2.0274,2.025)))); return out
def parts(actor):
    if actor=='BP_TackleballTrainingModuleSlot_C': return training()
    if actor not in FILE: return []
    v=json.load(open(L+FILE[actor]+'/level.json',encoding='utf-8-sig'))['value']['objects']; n=dict(BOARD=0,GATE=0,MID=0); out=[]
    for o in v.values():
        q=o['value']; t=q.get('prefabType') or ''; p=q['position'] if isinstance(q['position'],list) else [0,0,0]; r=q['rotation'] if isinstance(q['rotation'],list) else [0,0,0]; s=q['scale'] if isinstance(q['scale'],list) else [q['scale']]*3; M=trs(p,r,s)
        if t in('Scoreboard','aa_se_BP_ScoreboardA_Sideboard'): out.append(('BOARD%d'%n['BOARD'],'/Game/A2/Enviro/Props/Monitor_Large_01/SM_Monitor_BL_03a',trs((0,-75 if t=='Scoreboard' else -71,-25),(0,0,0),(1.55,1.55,1.3))@M)); n['BOARD']+=1
        elif 'Spawner' in t:
            z='ZDrift' in actor; k=2 if z else .47 if 'Soccer' in actor else .34
            out.append(('BALL','/Game/A2/Characters/HeartBall/SM_A2HeartBallA01' if z else '/Game/netcore/Balls/Ball_TackleBall_A01/SM_Ball_TackleBallA01_1m',trs(p,(0,0,0),(k,)*3)))
        elif t=='PrimitiveCylinderPurpleTrigger': out.append(('SIGN','/Game/UI/Meshes/SM_PlaceBallSign',ids.tree('Prefab_BP_CylinderPrimitive_Trigger')['SM_PlaceBallSign'][0]@M))
        elif t=='teamChange': out.append(('GATE%d'%n['GATE'],T+'SM_TKB_Arena_Door_Shield',trs((20,0,-105))@M)); n['GATE']+=1
        elif t.endswith('TackleBallGoal01a') and 'Red' in q['name'] and s[0]>0 and actor.startswith('BP_JakeBall'): out+=[('FX_'+k.upper(),GOALFX+k+'01a',trs((0,0,0))) for k in('Screen','Text','Pulse')]
        elif t=='GoalJakeBall' and (q.get('serverData') or {}).get('default__goalShape')==3: out.append(('GOAL%d'%q['serverData']['default__team'],'/Game/A2/Effects/TackleBall/SM_WideGoalEffect_01',trs((0,0,0),(0,0,0),(1,.130819,1))@M))   # the shield in the goal mouth, in its team's colour (BP_GoalJakeBall, shape 3)
        elif t=='DiscTriggerC': out.append(('MID%d'%n['MID'],'/Game/A2/Effects/TackleBall/Midfield/Mesh/SM_VFX_MidfieldDiskTrigger01a',M)); n['MID']+=1
    return out
