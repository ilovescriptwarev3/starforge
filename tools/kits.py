"""kits.py small : the arenas' little boost -> Station/Data/smallboost.json;  kits.py list : what an AI or the dashboard needs to know about every part -> Dashboard/parts.json"""
import sys,json,struct,os,numpy as np
S='F:/ODMapKit/Station/'
if sys.argv[1]=='small':
    b=open('F:/ODMapKit/raw/A2/Content/A2/Enviro/Props/Arena/SM_TKB_ArenaBoostSmallA.glb','rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); q=b[28+n:]; CT={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}; NC=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4)
    def acc(i): a=j['accessors'][i]; w=j['bufferViews'][a['bufferView']]; t=np.dtype(CT[a['componentType']]); c=NC[a['type']]; return np.ndarray((a['count'],c),t,q,w.get('byteOffset',0)+a.get('byteOffset',0),(w.get('byteStride') or t.itemsize*c,t.itemsize)).copy()
    P,N,U,T,at=[],[],[],[],0
    for p in j['meshes'][0]['primitives']: a=p['attributes']; v=acc(a['POSITION']); P.append(v*[-1,1,1]); N.append(acc(a['NORMAL'])*[-1,1,1]); U.append(acc(a['TEXCOORD_0'])*[1,-1]+[0,1]); T.append(acc(p['indices']).ravel().reshape(-1,3)[:,::-1].astype(int)+at); at+=len(v)
    c=lambda x:np.concatenate(x).ravel().tolist(); json.dump(dict(p=c(P),n=c(N),u=c(U),t=c(T)),open(S+'Data/smallboost.json','w')); v=np.concatenate(P); print('verts',len(v),'size',v.min(0),v.max(0))
else:
    k=json.load(open(S+'Assets/Station/Resources/Kits/list.json',encoding='utf-8'))['kits']; f=json.load(open(S+'Data/parts.json',encoding='utf-8')); out=[]; r=lambda a:[round(float(x),2) for x in a]
    # sizes in the game's own order: x, y along the ground, z up; the kits are written in Unity's (-x, z, y)
    for e in k: c,h=e['centre'],e['half']; out.append(dict(part=e['name'],title=e['title'],folder=e['folder'],low=r([-c[0]-h[0],c[2]-h[2],c[1]-h[1]]),high=r([-c[0]+h[0],c[2]+h[2],c[1]+h[1]]),colours=[],works=True,fixed_size=e['fixedSize']))
    for p in f['parts']: c=np.array(p['centre'])/100; h=np.abs(np.array(p['half']))/100; out.append(dict(part=p['name'],title=(p['name'][3:] if p['name'].startswith('SM_') else p['name']).replace('_',' '),folder=p['folder'],low=r(c-h),high=r(c+h),colours=[x['key'] for x in p['variants']],id=p['id'],colour=p['variant']))
    json.dump(out,open('F:/ODMapKit/Dashboard/parts.json','w',encoding='utf-8'),separators=(',',':')); print(len(out),'parts',os.path.getsize('F:/ODMapKit/Dashboard/parts.json')>>10,'KB')
