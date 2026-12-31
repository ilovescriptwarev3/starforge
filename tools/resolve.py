"""Turn raw/materials.json into a simple kit.json for Unity and shard lists for the FBX conversion."""
import json, os, re, shutil, sys, collections
R='F:/ODMapKit/raw'; O='F:/ODMapKit/ODMap/Assets/Starforge'; d=json.load(open(R+'/materials.json',encoding='utf-8')); M=d['materials']
def chain(p):
    r=[]
    while p and M.get(p): r.append((p,M[p]['Properties'])); p=(r[-1][1].get('Parent') or {}).get('ObjectPath')
    return r
def f(gp):
    if not gp: return ''
    p=gp.rsplit('.',1)[0]; p=re.sub(r'^/Game/','A2/Content/',p); p=re.sub(r'^/Engine/','Engine/Content/',p); p=p.lstrip('/')+'.png'
    if os.path.exists(f'{R}/{p}'): return p
    miss[gp]+=1; return ''
miss=collections.Counter(); names={}; used=collections.Counter(); mats=[]; tex={}; bases=collections.Counter(); notex=[]; dropped=[]
def tname(p):
    if not p: return ''
    if p not in tex:
        n=os.path.basename(p); n=n if n not in tex.values() else p.replace('/','_'); tex[p]=n
    return tex[p]
for path in sorted({s['material'] for v in d['meshes'].values() for s in v if s['material']}):
    c=chain(path); T,S,V={}, {}, {}
    for _,P in reversed(c):
        for x in P.get('TextureParameterValues',[]): T[x['ParameterInfo']['Name'].strip()]=(x['ParameterValue'] or {}).get('ObjectPath')
        for x in P.get('ScalarParameterValues',[]): S[x['ParameterInfo']['Name']]=x['ParameterValue']
        for x in P.get('VectorParameterValues',[]): V[x['ParameterInfo']['Name']]=x['ParameterValue']
    n=path.split('/')[-1].split('.')[0]; base=c[-1][0].split('/')[-1].split('.')[0] if c else '?'; bases[base]+=1
    used[n]+=1; u=n if used[n]==1 else f'{n}__{used[n]}'; names[path]=u
    bk=next((k for k in ('BaseColor','Base Texture','Base Color','Diffuse','Albedo','Texture','Surface Layer') if f(T.get(k))),None) or next((k for k in T if re.search('base|color|diff|albedo',k,re.I) and 'Swatch' not in k and 'Detail' not in k and f(T[k])),None)
    b=f(T.get(bk)) if bk else ''; sw=f(T.get('ColorSwatch')); mk=f(T.get('RGBA Mask')) if sw and '_CSM' in n else ''
    e=f(T.get('Emissive Mask')) if base=='MM_Environment' and 'Grass' not in n else ''
    # a glow/palette mask only fits the panel texture it was authored with: drop it when the child swapped the panel
    own=lambda k: next((i for i,(_,P) in enumerate(c) if any(x['ParameterInfo']['Name'].strip()==k for x in P.get('TextureParameterValues',[]))),99)
    if e and own('Emissive Mask')>own('BaseColor'): e=''; dropped.append(u)
    if mk and own('RGBA Mask')>own('BaseColor'): mk=''
    t=V.get('Color Tint') or V.get('Tint Surface') or V.get('Surface Color') or (None if b else V.get('Color') or V.get('ColorA')) or dict(R=1,G=1,B=1)
    ec=V.get('Emissive Color') or dict(R=1,G=1,B=1); es=min(3,S.get('Emissive Strength',1)) if e else 0
    glass=bool(re.search('glass',n,re.I)) or any(P.get('BlendMode')=='EBlendMode::BLEND_Translucent' for _,P in c)
    if not b and not sw: notex.append(u)
    mats.append(dict(name=u,baseMap=tname(b),swatch=tname(sw),mask=tname(mk),emission=tname(e),tint=[min(1,max(0,t[k])) for k in 'RGB'],glow=[max(0,ec[k])*es for k in 'RGB'],glass=glass,source=path))
for p,n in tex.items():
    if not os.path.exists(f'{O}/Textures/{n}'): shutil.copy2(f'{R}/{p}',f'{O}/Textures/{n}')
models=[]; seen=set(); nofile=0
for m,sl in d['meshes'].items():
    src=f'{R}/'+m.replace('.uasset','.glb')
    if not os.path.exists(src): nofile+=1; continue
    q=m.split('/'); i=q.index('Enviro')+1 if 'Enviro' in q else 2
    folder='/'.join(q[i:-1][:3]) or 'Misc'; n=q[-1][:-7]; key=f'{folder}/{n}'
    if key.lower() in seen: key=f'{folder}/{n}__'+q[-2]
    seen.add(key.lower())
    models.append(dict(src=src,dst=key,slots={s['material'].split('/')[-1].split('.')[0]:names[s['material']] for s in sl if s['material']}))
json.dump(dict(materials=mats),open(O+'/kit.json','w',encoding='utf-8'),indent=1)
json.dump(models,open('F:/ODMapKit/raw/models.json','w',encoding='utf-8'))
print('materials',len(mats),'textures',len(tex),'models',len(models),'mesh without file',nofile,'materials with no texture',len(notex),notex[:25]); print('missing tex',len(miss),list(miss)[:8]); print('bases',bases.most_common(25))

print('mismatched glow masks dropped',len(dropped),dropped[:12])
