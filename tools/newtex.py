"""newtex.py : lists the pictures the targets need that are not pulled yet -> tools/ODBp/list24.txt"""
import json,os
R='F:/ODMapKit/'; M={}
for q in('raw/dp/materials.json','raw/vb/materials.json','raw/sc/materials.json','raw/materials.json','raw/mp/materials.json','raw/st/materials.json'): M.update(json.load(open(R+q,encoding='utf-8'))['materials'])
imp=set()
for l in open(R+'raw/shader/imports.txt',encoding='utf-8',errors='replace'):
    for x in l.strip().split('|')[1:]:
        if x.startswith('Texture'): imp.add(x.split('@')[1])
for t in json.load(open(R+'raw/shader/targets.json')):
    for c in t['chain']:
        for q in M[c]['Properties'].get('TextureParameterValues',[]):
            if q['ParameterValue']: imp.add(q['ParameterValue']['ObjectPath'].rsplit('.',1)[0])
l=[p.replace('/Game/','A2/Content/').replace('/Engine/','Engine/Content/')+'.uasset' for p in sorted(imp) if not os.path.exists(R+'raw/shader/tex/json/'+p.split('/')[-1]+'.json') and p.startswith(('/Game','/Engine'))]
open(R+'tools/ODBp/list24.txt','w',newline='\n').write('\n'.join(l)); print(len(l),'new pictures')
