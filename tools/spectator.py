"""Files for the spectator, from the game: recordings, overlay fonts and face picture, panel fonts -> Station/Assets. Run: python tools/spectator.py"""
import re,struct,os,shutil,glob
from PIL import Image
C='F:/Early-ZDrift-District-Update/A2/Content/'; A=os.environ.get('KIT_OUT','F:/ODMapKit/Station/Assets/'); O=A+'Station/Spectator/'; G='D:/A2Project/'
for d in(O,A+'StreamingAssets/Replays/MeetTheDevs',A+'StreamingAssets/Replays/Quests'): os.makedirs(d,exist_ok=True)
n=0
for f in glob.glob(C+'Replays/*/*.a2replay'): shutil.copyfile(f,A+'StreamingAssets/Replays/'+os.path.basename(os.path.dirname(f))+'/'+os.path.basename(f)); n+=1
H=C+'UI/Spectator/HTML/'; shutil.copyfile(H+'fonts/Excluded-z8XrX.ttf',O+'Excluded.ttf'); shutil.copyfile(H+'fonts/WorkSans.ttf',O+'WorkSans.ttf'); Image.open(H+'img/faceFaceWhite.webp').convert('RGBA').save(O+'Face.png')
# ImGui's own font (ProggyClean, base85 + stb compression) and the icon font
s=open(G+'Plugins/UnrealImGui/Source/ThirdParty/ImGui/Private/imgui_draw.cpp',encoding='utf-8',errors='replace').read(); s=s[s.index('proggy_clean_ttf_compressed_data_base85[11980 + 1]'):]; s=s[:s.index(';\n')] if s.index(';\n')>12000 else s[:20000]
t=''.join(m for m in re.findall(r'"((?:[^"\\]|\\.)*)"',s)); t=t.replace('\\?','?').replace('\\\\','\\').replace('\\"','"')[:11980]
d=lambda c:ord(c)-36 if c>='\\' else ord(c)-35
b=b''.join(struct.pack('<I',(d(t[i])+85*(d(t[i+1])+85*(d(t[i+2])+85*(d(t[i+3])+85*d(t[i+4])))))&0xffffffff) for i in range(0,len(t)-4,5))
u=lambda i,k:int.from_bytes(b[i:i+k],'big'); assert u(0,4)==0x57bC0000; size=u(8,4); out=bytearray(); i=16
def match(dist,ln):
    p=len(out)-dist
    for k in range(ln): out.append(out[p+k])
def lit(at,ln): out.extend(b[at:at+ln])
while True:
    c=b[i]
    if c>=0x20:
        if c>=0x80: match(b[i+1]+1,c-0x80+1); i+=2
        elif c>=0x40: match(u(i,2)-0x4000+1,b[i+2]+1); i+=3
        else: lit(i+1,c-0x20+1); i+=1+(c-0x20+1)
    elif c>=0x18: match(u(i,3)-0x180000+1,b[i+3]+1); i+=4
    elif c>=0x10: match(u(i,3)-0x100000+1,u(i+3,2)+1); i+=5
    elif c>=0x08: lit(i+2,u(i,2)-0x0800+1); i+=2+(u(i,2)-0x0800+1)
    elif c==0x07: lit(i+3,u(i+1,2)+1); i+=3+(u(i+1,2)+1)
    elif c==0x06: match(u(i+1,3)+1,b[i+4]+1); i+=5
    elif c==0x04: match(u(i+1,3)+1,u(i+4,2)+1); i+=6
    elif c==0x05: break
    else: raise SystemExit('bad font code %x'%c)
assert len(out)==size,(len(out),size); open(O+'ProggyClean.ttf','wb').write(out)
s=open(G+'Source/A2ImGui/Private/A2ImGuiFontData.inl').read(); s=s[s.index('GA2FontAwesomeData[202744]'):]; s=s[s.index('{')+1:s.index('}')]; f=bytes(int(x,0) for x in re.findall(r'0x[0-9a-fA-F]+|\d+',s)); assert len(f)==202744; open(O+'FontAwesome.ttf','wb').write(f)
print(n,'recordings;',size,'and',len(f),'byte fonts',out[:4],f[:4])
# the looks people wear in the recordings: colours, pattern, eyes and badge by their names in the game's tables
import json
B='F:/ODMapKit/raw/body/'; J=lambda n:json.load(open(B+n+'.json',encoding='utf-8'))[0]['Rows']; K=J('DT_ItemCatalogMetadata'); SL={'ColorPreset':8,'ChassisEyes':4,'ChassisPattern':3,'Badge':17}; T={}; used=set(); L=[]
for f in glob.glob(C+'Replays/*/*.a2replay'):
    b=open(f,'rb').read(); used|={x.decode() for x in re.findall(rb'[A-Z][A-Za-z0-9_]{3,60}(?=\0)',b[:struct.unpack_from('<H',b)[0]])}
for k in sorted(used):
    if k not in K: continue
    h=K[k]['ItemMetadataHandle']['TableRowHandle']; t=h['DataTable']['ObjectPath'].split('/')[-1][:-2]
    if not os.path.exists(B+t+'.json'): continue
    r=T.setdefault(t,J(t)).get(h['RowName']); s=SL.get(r['ItemType'].split('::')[-1]) if r else None
    if s: L.append(dict(id=k,slot=s,index=(r.get('TextureArrayEntry') or {}).get('TextureIndex',0),colors=['#'+r[c]['Hex'][-6:] for c in('PrimaryColor','SecondaryColor','TertiaryColor','EmissiveColor') if c in r]))
json.dump(dict(items=L),open(O+'looks.json','w'),indent=0); print(len(used),'names,',len(L),'looks', {s:sum(x['slot']==s for x in L) for s in SL.values()})
# the Station Camera's places, from its script
s=open(C+'Scripts/Cameras/Behaviors/aa.stationcam/main.luau',encoding='utf-8').read(); P=[dict(name=n,at=[float(x) for x in p.split(',')],turn=[float(x) for x in q.split(',')],fov=float(f),district=d) for n,p,q,f,d in re.findall(r'name = "([^"]+)",\s*position = Vec3\.new\(([^)]*)\),\s*rotation = Quat\.new\(([^)]*)\),\s*fieldOfView = ([\d.]+),\s*district = "(\w+)"',s)]
assert len(P)==s.count('name = "'); json.dump(dict(places=P),open(O+'places.json','w'),indent=0); print(len(P),'station camera places')
# the spectator bot (raw/wear holds the ODRip export)
import numpy as np
W='F:/ODMapKit/raw/wear/A2/Content/A2/Characters/SpectatorBot/'; g=W+'SM_SpectaterBot_Av02.glb'
if os.path.exists(g):
    b=open(g,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); q=b[28+n:]; CT={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}; NC=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4)
    def acc(i): a=j['accessors'][i]; w=j['bufferViews'][a['bufferView']]; t=np.dtype(CT[a['componentType']]); c=NC[a['type']]; o=w.get('byteOffset',0)+a.get('byteOffset',0); return np.ndarray((a['count'],c),t,q,o,(w.get('byteStride') or t.itemsize*c,t.itemsize)).copy()
    ps=j['meshes'][0]['primitives']; print('bot parts',len(ps),[j['materials'][p['material']]['name'] for p in ps if 'material' in p]); X=lambda v:v[:,[2,1,0]]; e=dict(name='SM_SpectaterBot_Av02',pos=[],nrm=[],tan=[],tri=[],uv0=[],uv1=[],uv2=[],uv3=[]); at=0
    for p in ps:
        a={k:acc(i) for k,i in p['attributes'].items()}; T=acc(p['indices']).ravel().astype(int).reshape(-1,3); P=X(a['POSITION']); N=X(a['NORMAL']); up=(np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]])*N[T[:,0]]).sum(1); T=T if (up>0).mean()>.5 else T[:,[0,2,1]]
        e['pos']+=P.flatten().round(6).tolist(); e['nrm']+=N.flatten().round(5).tolist(); e['tan']+=np.c_[X(a['TANGENT'][:,:3]),a['TANGENT'][:,3]].flatten().round(5).tolist(); e['tri']+=(T+at).flatten().tolist(); at+=len(P)
        for i in range(4): u=a.get(f'TEXCOORD_{i}',a['TEXCOORD_0']); e[f'uv{i}']+=np.stack([u[:,0],1-u[:,1]],1).flatten().round(6).tolist()
    P=np.array(e['pos']).reshape(-1,3); print('bot',at,'corners',len(e['tri'])//3,'triangles, size',(P.max(0)-P.min(0)).round(3)); os.makedirs(os.environ.get('KIT_DATA','F:/ODMapKit/Station/Data'),exist_ok=True); json.dump(e,open(os.environ.get('KIT_DATA','F:/ODMapKit/Station/Data')+'/SM_SpectaterBot_Av02.json','w'),separators=(',',':'))
    for f in glob.glob(W+'*extures/*.png'): shutil.copyfile(f,O+os.path.basename(f)); print(os.path.basename(f),Image.open(f).size)
else: print('no bot export yet')
