"""The Drifter for Unity: skeleton, poses and settings -> Station/Assets/Station/Body/drifter.json, meshes -> Station/Data/drifter_mesh.json. Reads raw/body (ODBp and ODBody exports)."""
import json,os,re,math,numpy as np
R='F:/ODMapKit/'; I=R+'raw/body/'; O=R+'Station/Assets/Station/Body/'; os.makedirs(O,exist_ok=True); J=lambda n:json.load(open(I+n+'.json',encoding='utf-8'))
S=J('SK_A2RobotD_Skeleton'); sk=next(x for x in S if x['Type']=='Skeleton')['ReferenceSkeleton']; info=sk['FinalRefBoneInfo']; ref=sk['FinalRefBonePose']; names=[b['Name'] for b in info]
v=lambda d:[d['X'],d['Y'],d['Z']]; q=lambda d:[d['X'],d['Y'],d['Z'],d['W']]
def rot(q):
    x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y+z*w),2*(x*z-y*w)],[2*(x*y-z*w),1-2*(x*x+z*z),2*(y*z+x*w)],[2*(x*z+y*w),2*(y*z-x*w),1-2*(x*x+y*y)]])   # rows = axes
def rotator(p,y,r):
    p,y,r=(math.radians(a) for a in(p,y,r)); sp,cp,sy,cy,sr,cr=math.sin(p),math.cos(p),math.sin(y),math.cos(y),math.sin(r),math.cos(r); return np.array([[cp*cy,cp*sy,sp],[sr*sp*cy-cr*sy,sr*sp*sy+cr*cy,-sr*cp],[-(cr*sp*cy+sr*sy),cy*sr-cr*sp*sy,cr*cp]])
def socket(n):
    p=next(x['Properties'] for x in S if x['Type']=='SkeletalMeshSocket' and x['Properties']['SocketName']==n); a=p.get('RelativeRotation',{}); l=p.get('RelativeLocation',{'X':0,'Y':0,'Z':0}); return p['BoneName'],rotator(a.get('Pitch',0),a.get('Yaw',0),a.get('Roll',0)).flatten().tolist()+v(l)
kids=lambda i:[i]+[k for c,b in enumerate(info) if b['ParentIndex']==i for k in kids(c)]
def pose(n):
    c=J('PA_A2RobotD_'+n)['Properties'] if isinstance(J('PA_A2RobotD_'+n),dict) else J('PA_A2RobotD_'+n)[0]['Properties']; c=c['PoseContainer']; loc=c['Poses'][0]['LocalSpacePose']; got={t:loc[i['Influences'][0]['BoneTransformIndex']] for t,i in zip(c['Tracks'],c['TrackPoseInfluenceIndices']) if i['Influences']}
    use=[names.index(x) for x in('Root','Neck','Head','Chest')] if n.startswith('Look') else sorted(kids(names.index('Hand'+n[0]))[1:]); t=[got.get(names[b],ref[b]) for b in use]; print(n,len(use),'own',sum(names[b] in got for b in use),'scaled',sum(abs(x['Scale3D']['X']-1)>1e-3 for x in t)); return dict(name=n,bones=use,pos=sum((v(x['Translation']) for x in t),[]),rot=sum((q(x['Rotation']) for x in t),[]))
d=J('DA_Anim_RobotD'); d=(d if isinstance(d,dict) else d[0])['Properties']; L='HandNeutral HandOpen HandGrabBall HandFist HandPoint HandThumbsUp HoldObject HoldWrench'.split()
M=J('SK_A2RobotD.mesh'); assert [b['name'] for b in M['bones']]==names
out=dict(bones=[dict(name=b['Name'],parent=b['ParentIndex'],pos=v(r['Translation']),rot=q(r['Rotation'])) for b,r in zip(info,ref)],poses=[pose(n) for n in['LookUp','LookDown']+[s+x for s in('Left','Right') for x in L]],headSocket=socket(d['HeadSocket'])[1],leftSocket=socket('HandLIKSocket')[1],rightSocket=socket('HandRIKSocket')[1],pogoSocket=socket(d['PogoSocket'])[1],sway=d['SwayBones'],minArm=d['MinAdditionalArmLengthPercent'],maxUpper=d['MaxUpperArmExtension'],maxFore=d['MaxForearmExtension'],maxAbdomen=d['MaxAbdomentPogoCompression'],maxPelvis=d['MaxPelvisPogoCompression'],pogoIn=d.get('PogoCompressionRate',100.),pogoOut=d['PogoExtensionRate'])
out['wear']=[dict(part=p,bone=names.index(socket(s)[0]),at=socket(s)[1]) for p,s in(('heart','HeartballSocket'),('pad','ArmLSocket'),('pad','ArmRSocket'))]
json.dump(out,open(O+'drifter.json','w'),separators=(',',':'))
for n in('SK_A2RobotD','SK_A2RobotD_FP'):
    m=J(n+'.mesh'); l=m['lods'][0]; P=np.array(l['pos'],np.float32).reshape(-1,3); X=lambda a:np.asarray(a,np.float32)[:,[1,2,0]]   # Unity (x,y,z) = game (Y,Z,X)
    comp=[]; worst=0
    for b in m['bones']: A=np.eye(4); A[:3,:3]=rot(b['rot']); A[3,:3]=b['pos']; comp.append(A if b['parent']<0 else A@comp[b['parent']])
    for b,r in zip(m['bones'],ref): worst=max(worst,max(abs(a-c) for a,c in zip(b['pos'],v(r['Translation']))))
    NR=np.array(l['nrm'],np.float32).reshape(-1,4); TG=np.array(l['tan'],np.float32).reshape(-1,4); tri=np.array(l['tri'],np.int32); T=tri.reshape(-1,3); fn=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); agree=((fn*NR[T[:,0],:3]).sum(1)>0).mean()
    if agree<.5: tri=T[:,[0,2,1]].flatten()   # Unity shows the side the corners run clockwise on; pictures are flipped top to bottom, so the tangent sign turns round too
    w=np.zeros((len(P),2),np.float32); bi=np.zeros((len(P),2),np.int32)
    for i,x in enumerate(l['w']):
        for k,(b,a) in enumerate(sorted(x,key=lambda t:-t[1])[:2]): bi[i,k]=int(b); w[i,k]=a
    w/=w.sum(1,keepdims=True); near=np.median([np.linalg.norm(P[i]-comp[bi[i,0]][3,:3]) for i in range(0,len(P),7)])
    uv=[np.array(u,np.float32).reshape(-1,2) for u in l['uv']]; e=dict(name=n,pos=(X(P)*.01).flatten().round(6).tolist(),nrm=X(NR[:,:3]).flatten().round(5).tolist(),tan=np.concatenate([X(TG[:,:3]),-NR[:,3:4]],1).flatten().round(5).tolist(),bones=bi.flatten().tolist(),weights=w.flatten().round(5).tolist(),tri=tri.tolist(),bind=[float(x) for c in comp for x in c[:,:3].flatten()])
    for k in range(4): e[f'uv{k}']=np.stack([uv[k][:,0],1-uv[k][:,1]],1).flatten().round(6).tolist()
    json.dump(e,open(R+f'Station/Data/{n}.json','w'),separators=(',',':')); print(n,len(P),'corners',len(T),'triangles; normals agree with corner order',round(float(agree),3),'; bone rest differs from skeleton by',round(worst,4),'; typical distance corner to its bone',round(float(near),1),'cm')

# ---- the player version of the robot's shader: same code, but with the player's own colours, pattern, eyes, badge and blink (the game reads those from a small texture per player, dxbc 16012)
P_=R+'Station/Assets/Starforge/Shaders/Game/MI_A2RobotD.shader'; t=open(P_,encoding='utf-8').read()
def sub(a,b,n=1):
    global t; assert t.count(a)>=1,a; t=t.replace(a,b,n)
sub('Station/Game/MI_A2RobotD"','Station/Drifter"'); sub('translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.','as tools/gamemat.py translated it, with the per player values put back by tools/body.py. Do not edit; run that instead.')
sub('        [Enum(UnityEngine','''        _Color1("Primary", Color) = (.3,.3,.3,1)
        _Color2("Secondary", Color) = (.7,.7,.7,1)
        _Color3("Tertiary", Color) = (.5,.5,.5,1)
        [HDR] _Glow("Lights", Color) = (1,1,1,0)
        _Pick("Pattern, eyes, badge, base", Vector) = (0,0,0,0)
        _Number("Number, two digits", Vector) = (0,0,0,0)
        _Blink("Blink", Range(0,1)) = 0
        [Enum(UnityEngine'''); sub('float4 _M8; float _Cull;','float4 _M8; float _Cull; float4 _Color1; float4 _Color2; float4 _Color3; float4 _Glow; float4 _Pick; float4 _Number; float _Blink;')
L=t.split('\n'); k=next(i for i,l in enumerate(L) if l.strip()=='r1.x = uint1(asuint(0.0));'); assert 'frac' in L[k+1]; L[k]='            r1.x = uint1(asuint(_Blink));'; t='\n'.join(L)
sub('            r6.xy = uint2(asuint(0.0), asuint(0.0));','            r6.xy = uint2(asuint(_Number.x), asuint(_Number.y));')
for r,c in(('r6','x'),('r7','y'),('r8','z'),('r10','w')): sub(f'                {r}.z = uint1((0u));',f'                {r}.z = uint1(asuint(_Pick.{c}));')
def line(start,has,new):
    global t; L=t.split('\n'); k=[i for i,l in enumerate(L) if l.strip().startswith(start) and has in l]; assert len(k)==1,(start,has,len(k)); L[k[0]]=new(L[k[0]]); t='\n'.join(L)
def each(l,lit,name,f):
    for c in 'xyz': assert lit in l; l=l.replace(lit,f.format(f'{name}.{c}'),1)
    return l
line('r11.xyz','(-0.7)',lambda l:each(l,'(-0.7)','_Color1','({} - 1)')); line('r12.xyz','(0.7)',lambda l:each(l,'(0.7)','_Color2','{}')); line('r10.xyz','(0.5)',lambda l:each(l,'(0.5)','_Color3','{}'))
line('r7.xyz','(asfloat(r6.w) + asfloat(r7.x))',lambda l:'                { float3 e = lerp(_Glow.rgb, _M3.xyz, _Glow.a) * (asfloat(r6.w) + asfloat(r7.xyz)); r7.xyz = asuint(e); }')
open(R+'Station/Assets/Starforge/Shaders/Drifter.shader','w',encoding='utf-8',newline='\n').write(t.replace('#include "../','#include "'))
look=dict(preset='Boot Up Basic'); c=J('DT_ItemColorPresetMetadata')[0]['Rows']['ColorPresetDefault']; print('default colours',{k:c[k]['Hex'] for k in('PrimaryColor','SecondaryColor','TertiaryColor','EmissiveColor')})

# ---- the starter parts worn on the body: the heart and the default shoulder pads
import struct
def glb(f):
    b=open(f,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); d=b[28+n:]; CT={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}; NC=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4)
    def acc(i): a=j['accessors'][i]; w=j['bufferViews'][a['bufferView']]; t=np.dtype(CT[a['componentType']]); c=NC[a['type']]; o=w.get('byteOffset',0)+a.get('byteOffset',0); return np.ndarray((a['count'],c),t,d,o,(w.get('byteStride') or t.itemsize*c,t.itemsize)).copy()
    p=j['meshes'][0]['primitives'][0]; return {k:acc(i) for k,i in p['attributes'].items()},acc(p['indices']).ravel().astype(int)
for n,f in(('SM_A2HeartBallA01','HeartBall'),('SM_A2RobotD_ShoulderPadA','Cosmetics/Shoulder'),('SM_A2RobotD_ShoulderPadA_FP','Cosmetics/Shoulder')):
    a,t=glb(R+f'raw/wear/A2/Content/A2/Characters/{f}/{n}.glb'); X=lambda v:v[:,[2,1,0]]; P=X(a['POSITION']); NR=X(a['NORMAL']); T=t.reshape(-1,3); up=(np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]])*NR[T[:,0]]).sum(1); k=(up>0).mean(); T=T if k>.5 else T[:,[0,2,1]]
    e=dict(name=n,pos=P.flatten().round(6).tolist(),nrm=NR.flatten().round(5).tolist(),tan=np.c_[X(a['TANGENT'][:,:3]),a['TANGENT'][:,3]].flatten().round(5).tolist(),tri=T.flatten().tolist())
    for i in range(4): u=a.get(f'TEXCOORD_{i}',a['TEXCOORD_0']); e[f'uv{i}']=np.stack([u[:,0],1-u[:,1]],1).flatten().round(6).tolist()
    json.dump(e,open(R+f'Station/Data/{n}.json','w'),separators=(',',':')); print(n,len(P),'corners, faces outward',round(float(max(k,1-k)),2))
