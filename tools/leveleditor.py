"""leveleditor.py : the level editor's parts -> Station/Data/parts.bin (models), parts.json (catalogue) and Assets/Station/Level/Icons.png. Reads raw/ledef (SEMeshAsset), raw/lem (models), raw/leicon/raw, raw/le/variant_mats.json."""
import json,glob,os,re,struct,sys,collections,numpy as np
from PIL import Image
sys.path.insert(0,'F:/ODMapKit/tools'); R='F:/ODMapKit/raw/'; D='F:/ODMapKit/Station/Data/'; O='F:/ODMapKit/Station/Assets/Station/Level/'; os.makedirs(O,exist_ok=True)
L=json.load(open(R+'ledef_all.json')); I=json.load(open(R+'le/variant_mats.json')); G={os.path.basename(f)[:-4]:f for f in glob.glob(R+'lem/**/*.glb',recursive=True)}; GV=dict(G); GV.update({os.path.basename(f)[:-4]:f for f in glob.glob(R+'lemv/**/*.glb',recursive=True)}); uvs=bytearray(); kinds=collections.Counter(); have={f[:-4] for f in os.listdir('F:/ODMapKit/Station/Assets/Station/Materials/Game') if f.endswith('.mat')}; M={}
for f in glob.glob(R+'lem/materials_0*.json'): M.update(json.load(open(f,encoding='utf-8'))['materials'])
CT={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}; NC=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4)
def glb(f):
    b=open(f,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); q=b[28+n:]
    def acc(i): a=j['accessors'][i]; w=j['bufferViews'][a['bufferView']]; t=np.dtype(CT[a['componentType']]); c=NC[a['type']]; return np.ndarray((a['count'],c),t,q,w.get('byteOffset',0)+a.get('byteOffset',0),(w.get('byteStride') or t.itemsize*c,t.itemsize)).copy()
    P,N,T,U,S,at=[],[],[],[[],[],[],[]],[],0
    for p in j['meshes'][0]['primitives']:
        a=p['attributes']; v=acc(a['POSITION']); P.append(v); N.append(acc(a['NORMAL'])); T.append(acc(a['TANGENT']) if 'TANGENT' in a else np.tile(np.array([1,0,0,1],'f4'),(len(v),1)))
        for k in range(4): U[k].append(acc(a[f'TEXCOORD_{k}']) if f'TEXCOORD_{k}' in a else np.zeros((len(v),2),'f4'))
        S.append((j['materials'][p['material']]['name'] if 'material' in p else '',acc(p['indices']).ravel().astype('i8')+at)); at+=len(v)
    c=np.concatenate; return c(P),c(N),c(T),[c(u) for u in U],S
def write(o,s): b=s.encode(); o.write(struct.pack('<H',len(b))+b)
out=open(D+'parts.bin','wb'); items=[]; lost=[]; usedm=collections.Counter(); done={}; tris=0; order=[]
for l in sorted(L,key=lambda l:(l['folder'],l['name'])):
    b=l['mesh']; n=b.rsplit('/',1)[-1] if b else ''
    if n not in G: lost.append(l['name']); continue
    P,N,T,U,S=glb(G[n]); short=lambda q:[m.split('@')[0] for m in I.get(q,[])]; base=short(b); slot=[]
    for m,_ in S: slot.append(base.index(m) if m in base else 0)
    def model(n,P,N,T,U,S):
        global tris
        if n in done: return
        done[n]=len(done); write(out,n); out.write(struct.pack('<ii',len(P),len(S))); f=lambda a:out.write(a.astype('<f4').tobytes()); X=np.array([-1,1,1],'f4'); f(P*X); f(N*X); f(np.c_[T[:,:3]*X,-T[:,3]])
        for k in range(4): f(np.stack([U[k][:,0],1-U[k][:,1]],1))
        for _,i in S: out.write(struct.pack('<i',len(i))); out.write(i.reshape(-1,3)[:,::-1].astype('<i4').tobytes()); tris+=len(i)//3
    model(n,P,N,T,U,S); var=[]
    for k,q in sorted(l['variants'].items()):
        v=short(q)
        if not v or k=='None': continue
        e=dict(key=k,mats=[v[s] if s<len(v) else v[0] for s in slot],mesh=-1,uv=-1); vn=q.rsplit('/',1)[-1]
        if vn!=n and vn in GV:   # a colour is another place on the shared colour sheet: usually only the first coordinates differ
            P2,N2,T2,U2,S2=glb(GV[vn])
            if len(P2)==len(P) and np.allclose(P2,P,atol=2e-4) and len(S2)==len(S) and all(len(a[1])==len(b[1]) and (a[1]==b[1]).all() for a,b in zip(S,S2)) and all(np.allclose(U2[c],U[c],atol=1e-4) for c in (1,2,3)):
                if np.allclose(U2[0],U[0],atol=1e-5): kinds['same']+=1
                else: e['uv']=len(uvs)//8; uvs.extend(np.stack([U2[0][:,0],1-U2[0][:,1]],1).astype('<f4').tobytes()); kinds['other place on the sheet']+=1
            else:
                model(vn,P2,N2,T2,U2,S2); e['mesh']=done[vn]; m2=[m for m,_ in S2]; e['mats']=[x or 'DefaultMaterial' for x in m2]; kinds['own model']+=1
        elif vn!=n: kinds['missing']+=1; continue
        var.append(e)
    mats=[m or 'DefaultMaterial' for m,_ in S]; [usedm.update([m]) for m in mats]; [usedm.update([m]) for v in var for m in v['mats']]
    own=next((v['key'] for v in var if b==l['variants'].get(v['key'])),''); d=re.sub(r'\bWindowz\b','Windows',l['folder'].replace('Enviroment','Environment')) or 'Other'; bt=l['bounds'] or {}; t,s=bt.get('Translation',{}),bt.get('Scale3D',{}); g=lambda q,d:[q.get(c,d) for c in 'XYZ']
    items.append(dict(name=l['name'],id=l['id'],folder=d,mesh=done[n],mats=mats,variant=own,variants=var,centre=g(t,0),half=g(s,50),icon=-1))
# icons
from importlib import import_module; dx=import_module('dxt'); ic={os.path.basename(f).split('.')[0]:f for f in glob.glob(R+'leicon/raw/*.raw')}; byname={l['name']:(l['icon'] or '').rsplit('/',1)[-1] for l in L}; W=32; H=(len(items)+W-1)//W; sheet=Image.new('RGB',(W*128,H*128)); k=0
def dxt1(b,w,h):
    d=np.frombuffer(b,'u1')[:w*h//2].reshape(-1,8); c=d[:,:4].copy().view('<u2').astype('i4'); f=lambda v:np.stack([(v>>11)*255/31,((v>>5)&63)*255/63,(v&31)*255/31],1); a,z=f(c[:,0]),f(c[:,1]); t=(c[:,0]>c[:,1])[:,None]; p=np.stack([a,z,np.where(t,(2*a+z)/3,(a+z)/2),np.where(t,(a+2*z)/3,0)],1); q=d[:,4:].copy().view('<u4')[:,0]; ix=np.stack([(q>>(2*i))&3 for i in range(16)],1); o=p[np.arange(len(d))[:,None],ix]; return o.reshape(h//4,w//4,4,4,3).transpose(0,2,1,3,4).reshape(h,w,3).astype('u1')
for i in items:
    f=ic.get(byname[i['name']])
    if f: sheet.paste(Image.fromarray(dxt1(open(f,'rb').read(),256,256)).resize((128,128),Image.LANCZOS),(k%W*128,k//W*128)); i['icon']=k
    k+=1
sheet.save(O+'Icons.png')
# the few materials the station does not have yet: colour and picture as the game's settings give them
new=[]
for m in sorted(set(usedm)-have):
    r=next((v for q,v in M.items() if q.split('/')[-1].split('.')[0]==m and v),None); p=(r or {}).get('Properties') or {}; col=next((x['ParameterValue'] for x in p.get('VectorParameterValues',[]) if 'olor' in x['ParameterInfo']['Name']),None); tex=next((x['ParameterValue']['ObjectPath'].split('/')[-1].split('.')[0] for x in p.get('TextureParameterValues',[]) if x.get('ParameterValue') and re.search('Alb|Base|Diff|Color|_D',x['ParameterInfo']['Name']+x['ParameterValue']['ObjectPath'])),''); g=[f for f in glob.glob(R+'lem/**/'+tex+'.png',recursive=True)] if tex else []
    if g: Image.open(g[0]).save(O+tex+'.png')
    new.append(dict(name=m,color=[col[c] for c in 'RGBA'] if col else [.5,.5,.5,1],texture=tex if g else ''))
open(O+'Colours.bytes','wb').write(bytes(uvs)); print('colours:',dict(kinds),len(uvs)>>10,'KB'); json.dump(dict(columns=W,rows=H,meshes=len(done),parts=items,materials=new),open(D+'parts.json','w'),separators=(',',':'))
print(len(items),'parts,',len(done),'models,',tris,'triangles,',os.path.getsize(D+'parts.bin')>>20,'MB; without a model',lost); print('icons',sum(i['icon']>=0 for i in items),sheet.size,'colours',sum(len(i['variants']) for i in items)); print('materials',len(usedm),'new',[(n['name'],n['texture'],[round(c,2) for c in n['color']]) for n in new]); print(collections.Counter(i['folder'] for i in items))
