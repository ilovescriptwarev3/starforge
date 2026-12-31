"""targets.py : adds every kit material in use that has a game shader to raw/shader/targets.json, and lists the files still to pull (ODBp/list23.txt)"""
import json,collections,os
R='F:/ODMapKit/'; M={}
for q in('raw/dp/materials.json','raw/vb/materials.json','raw/sc/materials.json','raw/materials.json','raw/mp/materials.json','raw/st/materials.json'): M.update(json.load(open(R+q,encoding='utf-8'))['materials'])
low={x.lower():x for x in M}; K=json.load(open(R+'Station/Assets/Starforge/kit.json'))['materials']; P=json.load(open(R+'Station/Data/place.json'))['place']; use=collections.Counter(m for p in P for m in p['mats'] if not p.get('hidden') or p['id'].startswith('TowBot|')); T=[t for t in json.load(open(R+'raw/shader/targets.json')) if use[t['name']] or t['name']=='MI_A2RobotD']; done={t['name'] for t in T}; new=[]
KEEP={'MI_TKB_Trim_Mech_03_CSMD'}   # the user wants the shuttle corridor as the kit rules draw it: the game shader's decals land in the wrong places there
T=[t for t in T if t['name'] not in KEEP]
for t in T: t['use']=use[t['name']]
SK={'WorldGridMaterial','BasicShapeMaterial','M_PlaceBallSign','MM_Flipbook','M_SPS_ShaderParticleSystem'}
for k in K:
    n=k['name']
    if n in KEEP or n in done or n.startswith('FAR_') or not use[n]: continue
    c=[]; s=k['source']
    while s and len(c)<12:
        s=low.get((s.rsplit('.',1)[0]+'.0').lower())
        if not s: break
        c.append(s); s=(M[s]['Properties'].get('Parent') or {}).get('ObjectPath')
    b=c[-1].split('/')[-1].split('.')[0] if c else 'WorldGridMaterial'; st=[bool(M[x]['Properties'].get('bHasStaticPermutationResource')) for x in c]
    if b in SK or (b=='MM_BasicColor' and not any(st)) or n.startswith('MI_VFX_TKBGoal'): continue
    new.append(dict(name=n,use=use[n],base=b,chain=c,static=st))
for t in T+new:   # the two fading versions have no shader of their own in the PC build: the plain one's, with their own values
    if t['name'].startswith('MI_SIM_Trim_Holo_01_CSM_') and t['name'].endswith('FadeOut'): t['chain']=[t['chain'][0],'/Game/A2/MaterialLibrary/Enviro/Trims/SIM/MI_SIM_Trim_Holo_01_CSM.0','/Game/A2/MaterialLibrary/Enviro/MM_SIM.0']; t['static']=[False,True,False]
json.dump(T+new,open(R+'raw/shader/targets.json','w'),indent=0); need=set(); print('targets',len(T+new),'new',[x['name'] for x in new][:20])
for t in T+new:
    need.add(t['chain'][-1]); o=next((x for x,s in zip(t['chain'],t['static']) if s),None)
    if o: need.add(o)
need=[x.rsplit('.',1)[0].replace('/Game/','A2/Content/').replace('/Engine/','Engine/Content/')+'.uasset' for x in need if not os.path.exists(R+'raw/shader/mat/'+x.split('/')[-1].split('.')[0]+'.uasset')]
open(R+'tools/ODBp/list23.txt','w',newline='\n').write('\n'.join(sorted(need))); print(len(need),'files to pull')
