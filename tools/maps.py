"""maps.py : adds the game's other maps (raw/maps, from ODLevel) to the station's list of pieces. station.py, game.py and kiosks.py share it.
Everything in them has a level name that starts with >MAP_<name>."""
import json,re
R='F:/ODMapKit/raw/'; MAPS=(('Entry','Entry'),('Shuttle','PlayerStart_P'),('Ares','Ares_01'),('Ares2','Ares_02'))
PLAZA=-6000.   # the cooked map lost the offset of the plaza's levels: the spine's gap, the spawn points and the robots' plaza stop all put it here (Unreal Y)
isplaza=lambda lv: re.search('Ares_Plaza|SHP_Xpress',lv)
# the cooked map lost the shop's place too: it belongs behind its door in the plaza (SM_FadeDoor_6m_4m at -1818.57,0; floor at 25), turned to face it. Its back wall then meets the plaza's own shell (-3707).
def shop(m):
    x,y=m[12],m[13]
    for r in(0,4,8): m[r],m[r+1]=-m[r+1],m[r]
    m[12],m[13],m[14]=-1818.57-y,x,m[14]+25.
def read(m): return json.load(open(R+'maps/'+m+'.json',encoding='utf-8'))
def fourth(S):
    # the zero-gravity district's Spark's Supplies: only its shell (SM_TKB_OnboardingExteriorA) is in the station. In the other districts the shell's front, door and windows share one origin with the room inside,
    # so the room, door, windows and logo go to the shell the same way. (LIs_CZG_NoLightScenario, never loaded by this build, also names the shop, but 40 m from its shell: out of date.)
    import numpy as np
    M=lambda x:np.array(x['m'],float).reshape(4,4); U=lambda m:np.vstack([np.hstack([m[:3,:3]/np.linalg.norm(m[:3,:3],axis=1)[:,None],m[:3,3:]]),m[3:]])
    near=lambda x: '>LIs_TKB' in x['level'] and re.search('SM_TKB_Onboarding(ExteriorA_Messages|WindowsB|_DoorA)$|SM_TKB_SparkySuppliesLogo$',x['mesh'])
    src=[x for x in S['place'] if x['level'].endswith('>LIs_TKB_NoLightScenario>SHP_Fracture2026') or near(x)]; front=next(x for x in src if x['mesh'].endswith('OnboardingExteriorA_Messages')); shell=next(x for x in S['place'] if x['mesh'].endswith('.SM_TKB_OnboardingExteriorA') and 'CZG' in x['level'])
    B=np.linalg.inv(U(M(front)))@U(M(shell)); S['place']+=[dict(x,level='>Station_Prime_02_P>LIs_CZG_NoLightScenario>SHP_Fracture2026',m=(M(x)@B).ravel().tolist()) for x in src]
def add(S,LM=None,LT=None):
    import os
    for mp,mn in MAPS:
        q=read(mn)
        if mp.startswith('Ares'): I=[1.,0,0,0,0,1.,0,0,0,0,1.,0,0,0,0,1.]; q['place'].append(dict(level='>TowBot',actor='BP_TowBot_C',label='TowBot',comp='StaticMesh',mesh='/Game/A2/Characters/TowBot/SM_Towbot_lowpoly.SM_Towbot_lowpoly',m=I,own=I,lmres=0,mats=[],col='NoCollision',lightId=None,hidden=True))   # the model a call button brings
        for x in q['place']+q['starts']:
            if 'SHP_Xpress' in x['level']: shop(x['m'])
        for x in q['place']:
            if isplaza(x['level']): x['m'][13]+=PLAZA
        for x in q['place']+q['starts']: x['level']='>MAP_'+mp+x['level'].replace('.umap','')
        S['place']+=[x for x in q['place'] if not re.search('PlayerStart_LD$|PlayerStart_Lighting|LightingVista',x['level'])]   # PlayerStart_LD: the game never loads it by itself
        S['starts']=S.get('starts',[])+[dict(x,map=mp) for x in q['starts']]
        if LM is not None and mp=='Shuttle' and os.path.exists(R+'extra_maps.json'): S['place']+=json.load(open(R+'extra_maps.json'))   # match parts and invisible walls (hidden.py maps)
        if LM is not None: LM.update({k:v for k,v in q['lightmaps'].items() if k not in LM}); LT.update({k:v for k,v in q['lmtex'].items() if k not in LT})
    if S.get('meshes') or len(S['place'])>4000: fourth(S)
