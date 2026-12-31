"""pose.py : the Drifter in a few poses (the game's own mesh, skeleton and hand poses) -> poses.npz, and its pictures -> base.png mask.png eyes.png. Run render.py in Blender afterwards."""
import json,struct,re,io,numpy as np; from PIL import Image
R='F:/ODMapKit/Station/'; d=json.load(open(R+'Assets/Station/Body/drifter.json',encoding='utf-8')); e=json.load(open(R+'Data/SK_A2RobotD.json')); B=d['bones']; N=[b['name'] for b in B]
def rot(q): x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y+z*w),2*(x*z-y*w)],[2*(x*y-z*w),1-2*(x*x+z*z),2*(y*z+x*w)],[2*(x*z+y*w),2*(y*z-x*w),1-2*(x*x+y*y)]])
def local(p,q): A=np.eye(4); A[:3,:3]=rot(q); A[3,:3]=p; return A
bind=np.array(e['bind']).reshape(-1,4,3); bind=np.concatenate([bind,np.tile([[0],[0],[0],[1]],(len(bind),1,1))],2); inv=np.linalg.inv(bind)
P=np.array(e['pos']).reshape(-1,3)[:,[2,0,1]]*100; Nn=np.array(e['nrm']).reshape(-1,3)[:,[2,0,1]]; bi=np.array(e['bones']).reshape(-1,2); w=np.array(e['weights']).reshape(-1,2)
def axis(a,deg): a=np.array(a,float); a/=np.linalg.norm(a); t=np.radians(deg); K=np.array([[0,-a[2],a[1]],[a[2],0,-a[0]],[-a[1],a[0],0]]); return (np.eye(3)+np.sin(t)*K+(1-np.cos(t))*K@K).T   # for rows
def between(a,b): a=a/np.linalg.norm(a); b=b/np.linalg.norm(b); c=np.cross(a,b); s=np.linalg.norm(c); return np.eye(3) if s<1e-6 else axis(c,np.degrees(np.arctan2(s,a@b)))
def kids(i): return [i]+[k for c,b in enumerate(B) if b['parent']==i for k in kids(c)]
class Body:
    def __init__(s,hands):
        L=[local(b['pos'],b['rot']) for b in B]
        for h in hands:
            p=next(x for x in d['poses'] if x['name']==h)
            for k,b in enumerate(p['bones']): L[b]=local(p['pos'][k*3:k*3+3],p['rot'][k*4:k*4+4])
        s.M=[]
        for l,b in zip(L,B): s.M.append(l if b['parent']<0 else l@s.M[b['parent']])
        s.M=np.array(s.M)
    def at(s,n): return s.M[N.index(n)][3,:3].copy()
    def turn(s,n,r):
        i=N.index(n); o=s.M[i][3,:3].copy()
        for k in kids(i): s.M[k][:3,:3]=s.M[k][:3,:3]@r; s.M[k][3,:3]=(s.M[k][3,:3]-o)@r+o
    def reach(s,side,to,elbow,hand=None):
        """puts the wrist at a place (cm from the head: forward, right, up), the elbow towards elbow"""
        C=lambda x:np.array([-x[1],x[0],x[2]],float); to=C(to); elbow=C(elbow); hand=hand and [C(x) for x in hand]; a,b,c='Arm'+side,'ForearmUpper'+side,'Hand'+side; A=s.at(a); to=np.array(to,float); l1=np.linalg.norm(s.at(b)-A); l2=np.linalg.norm(s.at(c)-s.at(b)); v=to-A; D=min(np.linalg.norm(v),(l1+l2)*.995); v/=np.linalg.norm(v); k=(l1*l1+D*D-l2*l2)/(2*D); h=np.sqrt(max(0,l1*l1-k*k)); o=np.array(elbow,float); o-=v*(o@v); o/=np.linalg.norm(o); E=A+v*k+o*h
        s.turn(a,between(s.at(b)-A,E-A)); s.turn(b,between(s.at(c)-s.at(b),A+v*D-s.at(b)))
        if hand: f,u=(np.array(x,float) for x in hand); m=s.at('Middle'+side+'A')-s.at(c); s.turn(c,between(m,f)); m=s.at('Middle'+side+'A')-s.at(c); m/=np.linalg.norm(m); i=s.at('Index'+side+'A')-s.at('Middle'+side+'A'); i-=m*(i@m); u-=m*(u@m); ang=np.degrees(np.arctan2(np.cross(i,u)@m,i@u)); s.turn(c,axis(m,ang))
    def skin(s):
        T=np.einsum('nij,njk->nik',inv,s.M); H=np.concatenate([P,np.ones((len(P),1))],1); v=sum(np.einsum('ni,nij->nj',H,T[bi[:,k]])[:,:3]*w[:,k:k+1] for k in(0,1)); n=sum(np.einsum('ni,nij->nj',Nn,T[bi[:,k]][:,:3,:3])*w[:,k:k+1] for k in(0,1)); n/=np.linalg.norm(n,axis=1,keepdims=True); g=lambda a:a*[-1,1,1]; return g(v)*.01,g(n)
out={}
def make(name,hands,f): b=Body(hands); f(b); out['v_'+name],out['n_'+name]=b.skin()
def print_rest():
    b=Body(['LeftHandNeutral','RightHandNeutral']); print({n:b.at(n).round(0).tolist() for n in('Neck','Head','Chest','Pelvis','ArmR','ArmLowerR','HandR','MiddleRA','IndexRA','ThumbRA','ArmL','HandL','LegR')})
print_rest(); F=(1,0,0)
def hero(b): b.reach('R',(12,46,-62),(-.3,1,-.2),((.2,.1,-1),(1,0,0))); b.reach('L',(12,-46,-62),(-.3,-1,-.2),((.2,-.1,-1),(1,0,0))); b.turn('Head',axis((0,0,1),-10))
def point(b): b.reach('R',(66,16,-14),(-.2,1,-.6),((1,-.05,.05),(0,0,1))); b.reach('L',(10,-44,-60),(-.3,-1,-.2),((.2,-.1,-1),(1,0,0)))
def ball(b): b.reach('R',(46,17,-36),(-.2,1,-.6),((1,-.3,.1),(0,0,1))); b.reach('L',(46,-17,-36),(-.2,-1,-.6),((1,.3,.1),(0,0,1)))
def wave(b): b.reach('R',(16,48,12),(0,1,-.8),((.05,.15,1),(0,-1,0))); b.reach('L',(12,-44,-60),(-.3,-1,-.2),((.2,-.1,-1),(1,0,0))); b.turn('Head',axis((0,0,1),-10))
def fly(b): b.reach('R',(52,24,18),(0,1,-.5),((1,0,.35),(0,-1,0))); b.reach('L',(-22,-40,-58),(-.5,-1,0),((-.5,-.2,-1),(1,0,0)))
make('stand',['LeftHandNeutral','RightHandNeutral'],hero); make('point',['LeftHandNeutral','RightHandPoint'],point); make('catch',['LeftHandOpen','RightHandOpen'],ball); make('wave',['LeftHandNeutral','RightHandOpen'],wave); make('fly',['LeftHandFist','RightHandOpen'],fly)
np.savez('poses.npz',tri=np.array(e['tri']).reshape(-1,3)[:,::-1],uv0=np.array(e['uv0']).reshape(-1,2),uv1=np.array(e['uv1']).reshape(-1,2),**out)
def pic(n,W,cc,size):
    t=open(R+f'Assets/Starforge/Textures/Game/{n}.asset','rb').read(); i=t.index(b'_typelessdata: ')+15; x=bytes.fromhex(t[i:i+size*2].decode()); h=b'DDS '+struct.pack('<7I',124,0x81007,W,W,size,0,0)+b'\0'*44+struct.pack('<2I4s5I',32,4,cc,0,0,0,0,0)+struct.pack('<5I',0x1000,0,0,0,0); return Image.open(io.BytesIO(h+x)).convert('RGBA')
pic('TA_A2RobotD_BaseColor',2048,b'DXT1',2097152).save('base.png'); m=pic('TA_A2RobotD_Masks',256,b'DXT5',65536); a=np.array(m); print('mask',a.reshape(-1,4).mean(0)); Image.fromarray(a[...,:3]).save('mask.png'); Image.fromarray(a[...,3]).save('lights.png'); pic('TA_EyeBlink',256,b'DXT1',32768).convert('RGB').save('eyes.png'); print('eyes',np.array(Image.open('eyes.png')).mean())
