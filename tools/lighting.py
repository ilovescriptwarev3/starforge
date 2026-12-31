"""Game lighting levels -> ODMap/Assets/Starforge/lighting.json (sun, ambient, sky rotation) + sky cubemaps."""
import sys,json,glob,os,shutil,math; sys.path.insert(0,'F:/ODMapKit/tools')
import hdr,cv2,numpy as np
L='F:/ODMapKit/raw/lighting/'; O='F:/ODMapKit/ODMap/Assets/Starforge/'
U=lambda v: np.array([-v[0],v[2],v[1]],float)              # Unreal axes -> the axes the kit pieces use
unit=lambda v: v/np.linalg.norm(v)
def dirs(w,h):                                            # Unity equirect (latitude-longitude) texel directions
    # Unity cylindrical import: u=0.5 looks along +X? resolved below through a runtime-checked convention: u -> atan2(z,x)
    u=(np.arange(w)+.5)/w; v=(np.arange(h)+.5)/h; az=(u-.5)*2*np.pi; el=(.5-v)*np.pi
    return np.stack([np.cos(el)[:,None]*np.sin(az)[None],np.repeat(np.sin(el)[:,None],w,1),np.cos(el)[:,None]*np.cos(az)[None]],-1)
sky={}
def load(n):
    if n not in sky:
        a=hdr.read(glob.glob(L+'sky/**/'+n+'.hdr',recursive=True)[0]); s=cv2.resize(a,(1024,512),interpolation=cv2.INTER_AREA); sky[n]=(s,dirs(1024,512)); shutil.copy2(glob.glob(L+'sky/**/'+n+'.hdr',recursive=True)[0],O+'Lighting/'+n+'.hdr')
    return sky[n]
def peak(n,box):
    s,d=load(n); g=cv2.GaussianBlur(np.minimum(s,4).sum(-1),(0,0),4); x0,x1,y0,y1=[int(v) for v in(box[0]*1024,box[1]*1024,box[2]*512,box[3]*512)]
    r=g[y0:y1,x0:x1]; y,x=np.unravel_index(r.argmax(),r.shape); return d[y+y0,x+x0]
def basis(a,b): a=unit(a); c=unit(np.cross(a,b)); return np.stack([a,np.cross(c,a),c],1)
def quat(R):
    w=math.sqrt(max(0,1+R[0,0]+R[1,1]+R[2,2]))/2
    if w>1e-3: return [(R[2,1]-R[1,2])/(4*w),(R[0,2]-R[2,0])/(4*w),(R[1,0]-R[0,1])/(4*w),w]
    q=np.linalg.eigh(np.array([[R[0,0]-R[1,1]-R[2,2],0,0,0],[R[1,0]+R[0,1],R[1,1]-R[0,0]-R[2,2],0,0],[R[2,0]+R[0,2],R[2,1]+R[1,2],R[2,2]-R[0,0]-R[1,1],0],[R[2,1]-R[1,2],R[0,2]-R[2,0],R[1,0]-R[0,1],R.trace()]]),UPLO='L')[1][:,-1]; return q.tolist()
def yaw(a,b): t=math.atan2(b[0],b[2])-math.atan2(a[0],a[2]); return np.array([[math.cos(t),0,math.sin(t)],[0,1,0],[-math.sin(t),0,math.cos(t)]])

def pos(u,v): return dirs(1024,512)[int(v*512),int(u*1024)]
def write(p,a):
    a=np.maximum(a,0).astype(np.float32); m=a.max(-1); f,e=np.frexp(m); k=np.where(m>1e-32,f*256/np.maximum(m,1e-32),0)
    open(p,'wb').write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n'%a.shape[:2]+np.concatenate([np.clip(a*k[...,None],0,255),np.where(m>1e-32,e+128,0)[...,None]],-1).astype(np.uint8).tobytes())
raw=lambda n: hdr.read(glob.glob(L+'sky/**/'+n+'.hdr',recursive=True)[0])
def march():
    """The sharp March cubemap is stored with heavy dither that only the game's material hides, so use the game's own clean capture."""
    return np.maximum(0,cv2.resize(np.minimum(raw('TC_SB_March26_Skylight'),12),(4096,2048),interpolation=cv2.INTER_CUBIC))
def rotated(src,R,h=512):
    """src as seen after rotation R, for reflections (Unity cannot rotate those)."""
    d=dirs(2*h,h)@R; u=(np.arctan2(d[...,0],d[...,2])/(2*np.pi)+.5)*src.shape[1]-.5; v=(.5-np.arcsin(np.clip(d[...,1],-1,1))/np.pi)*src.shape[0]-.5
    return cv2.remap(np.minimum(src,4),u.astype(np.float32),v.astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)
for f in glob.glob(O+'Lighting/*'): os.remove(f)
D=O+'Lighting/'; write(D+'Sky_March26.hdr',march()); shutil.copy2(glob.glob(L+'sky/**/TC_SB_August_06.hdr',recursive=True)[0],D+'Sky_August25.hdr'); shutil.copy2(glob.glob(L+'sky/**/TC_Skybox_Nebula.hdr',recursive=True)[0],D+'Sky_BlueNebula.hdr')
# picture coordinates (u,v) of the star, black hole and its jet, in the sharp sky and in the capture
CAP=[pos(.0645,.395),pos(.3595,.476),pos(.3585,.425)]
MAR=('Sky_March26',CAP,'TC_SB_March26_Skylight',CAP)
P=[('Summer 26','LightingVista_Summer26',MAR),('Spring 26','LightingVista_Spring26_NoScenario',MAR),('March 26','PlayerStart_Lighting_March26',MAR),('Winter 25','Prime_LightingVista_Winter2025',MAR),
   ('August 25','PlayerStart_Lighting_Aug25',('Sky_August25',[pos(.018,.40)],'TC_SB_August_06_low',[pos(.018,.40)])),('Blue nebula','Default_LightingVista',('Sky_BlueNebula',[pos(.31,.34)],'TC_Skybox_Nebula',[pos(.31,.34)]))]
out=[]; ang=lambda a,b: math.degrees(math.acos(np.clip(unit(a)@unit(b),-1,1)))
for name,lvl,(vis,va,amb,aa) in P:
    J=json.load(open(L+lvl+'.json',encoding='utf-8')); g=lambda t:[x['Properties'] for x in J if x['Type']==t]
    s=g('DirectionalLightComponent')[0]; r=s['RelativeRotation']; p,y=math.radians(r['Pitch']),math.radians(r['Yaw'])
    fwd=U([math.cos(p)*math.cos(y),math.cos(p)*math.sin(y),math.sin(p)]); lc=s['LightColor']; si=g('SkyLightComponent')[0].get('Intensity',1)
    cards={(m['OverrideMaterials'][0] or {}).get('ObjectName',''):m for m in g('StaticMeshComponent') if m.get('OverrideMaterials')}
    loc=lambda k: next((unit(U([m['RelativeLocation'][c] for c in 'XYZ'])) for n,m in cards.items() if k in n),None)
    A,B,T=loc('StarGlow'),loc('BlackHole_'),loc('BlackHoleTop')
    if A is not None and B is not None:
        R,Ra=basis(A,B)@basis(va[0],va[1]).T,basis(A,B)@basis(aa[0],aa[1]).T; mir=basis(A,B)@np.diag([1,1,-1])@basis(va[0],va[1]).T
        print(name,'star-hole angle: game %.0f, picture %.0f | jet error %.0f deg, if mirrored %.0f deg'%(ang(A,B),ang(va[0],va[1]),ang(R@va[2],T),ang(mir@va[2],T)) if T is not None else name)
    else: A=-fwd; R,Ra=yaw(va[0],A),yaw(aa[0],A)
    src=raw(amb); s2,d=cv2.resize(np.minimum(src,20),(1024,512),interpolation=cv2.INTER_AREA),dirs(1024,512); w=np.sqrt(np.maximum(0,1-d[...,1]**2)); wd=d@Ra.T; k=si*math.pi
    irr=lambda n:((np.maximum(0,wd@np.array(n,float))*w)[...,None]*s2).sum((0,1))/((np.maximum(0,wd@np.array(n,float))*w).sum())*k
    up,dn=irr([0,1,0]),irr([0,-1,0]); eq=np.mean([irr(n) for n in([1,0,0],[-1,0,0],[0,0,1],[0,0,-1])],0)
    refl='Reflection_'+name.replace(' ',''); write(D+refl+'.hdr',rotated(src,Ra))
    # Unreal's white diffuse is intensity/pi, Unity's is intensity: both sun and sky are scaled by pi, so their balance is the game's.
    out.append(dict(name=name,sky=vis,reflection=refl,star=(R@va[0]).tolist(),sunForward=fwd.tolist(),sunColor=[lc[c]/255 for c in 'RGB'],sunIntensity=s['Intensity'],ambientUp=up.tolist(),ambientSide=eq.tolist(),ambientDown=dn.tolist(),skyRotation=quat(R)))
    print('  ',name,'sun up %.0f deg'%-math.degrees(math.asin(fwd[1])),'ambient',np.round(up,3),np.round(eq,3),np.round(dn,3))
json.dump(dict(presets=out),open(O+'lighting.json','w'),indent=1)
