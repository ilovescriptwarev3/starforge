"""maprip.py : exports the models and materials that raw/maps/need.json lists into raw/mp (small batches, merged materials.json)"""
import json,os,subprocess,sys,re
R='F:/ODMapKit/raw/'; 
def need():
    have=set(); M=set(); O=set()
    for d in('st/',''): have|={k.lower().rsplit('.',1)[0] for k in json.load(open(R+d+'materials.json',encoding='utf-8'))['materials']}
    def rel(g): g=g.rsplit('.',1)[0]; return re.sub(r'^/Engine/','Engine/Content/',re.sub(r'^/Game/','A2/Content/',g)).lstrip('/')
    fp=lambda g: any(os.path.exists(R+r+c) for r in('st/','') for c in(rel(g)+'/'+g.rsplit('.',1)[1]+'.glb',rel(g)+'.glb'))
    for n in('Entry','PlayerStart_P','Ares_01','Ares_02'):
        for p in json.load(open(R+f'maps/{n}.json',encoding='utf-8'))['place']: M.add(p['mesh']); O|={m for m in p['mats'] if m}
    M|={'/Game/A2/Enviro/Sets/Tackleball/Arena/4v4/SM_TKB_4v4_ArenaDomeCollision_1b.SM_TKB_4v4_ArenaDomeCollision_1b','/Game/A2/Enviro/Sets/Tackleball/Arena/4v4/SM_TKB_4v4_Dome_1a.SM_TKB_4v4_Dome_1a'}
    M.add('/Game/A2/Characters/TowBot/SM_Towbot_lowpoly.SM_Towbot_lowpoly')
    return dict(mesh=sorted(m for m in M if not fp(m)),mat=sorted(m for m in O if m.lower().rsplit('.',1)[0] not in have))
N=need(); S='E:/claude-tmp/claude/s/870836600218/scratchpad/'
pk=sorted({m.rsplit('.',1)[0] for m in N['mesh'] if not re.search('Utility_Null|/Cosmetics/',m)}); mt=[m for m in N['mat'] if ':' not in m and '/Characters/' not in m]
mt+=['/Game/A2/Enviro/Props/Battery/MI_BatteryKey_Numbered.MI_BatteryKey_Numbered']
os.environ['DOTNET_ROOT']='F:\\a2rip\\dotnet'; os.makedirs(R+'mp',exist_ok=True); tot=dict(meshes={},materials={},textures={}); fails=[]
pk=[chr(10).join(pk)]
for k,b in enumerate(pk):
    open(S+'r.txt','w').write(b); open(S+'m.txt','w').write('\n'.join(mt if k==0 else []))
    for t in range(4):
        e=dict(os.environ); 
        if t>=2: e['NONANITE']='1'
        if os.path.exists(R+'mp/materials.json'): os.replace(R+'mp/materials.json',R+'mp/part.json')
        p=subprocess.run([sys.executable,'F:/ODMapKit/tools/run_safe.py','5','F:/a2rip/dotnet/dotnet.exe','F:/ODMapKit/tools/ODRip/bin/out2/ODRip.dll','F:/Early-ZDrift-District-Update/A2/Content/Paks',R+'mp','F:/5.5.3-74381+++A2+pod-cosmetics-staging-A2.usmap',S+'r.txt',S+'m.txt'],capture_output=True,text=True,encoding='utf-8',errors='replace',env=e)
        if os.path.exists(R+'mp/materials.json'): break
    print(k,b.split('/')[-1],'try',t+1,(p.stdout or '').strip().split('\n')[-2:],flush=True)
    if not os.path.exists(R+'mp/materials.json'): print('GAVE UP'); continue
    d=json.load(open(R+'mp/materials.json',encoding='utf-8'))
    for q in tot: tot[q].update(d[q])
    fails+=open(R+'mp/failures.txt',encoding='utf-8').read().split('\n')
json.dump(tot,open(R+'mp/materials.json','w',encoding='utf-8')); print({k:len(v) for k,v in tot.items()}); print('\n'.join(sorted({x[:160] for x in fails if x}))[:3000])
