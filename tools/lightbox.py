"""lightbox.py : the game's volumetric lightmaps, kept the way the game keeps them: a coarse map that says for every 8 metres which block of 5x5x5 lights to use, and the blocks. The detailed blocks of each area (37 pieces for Summer 26) are put in their place.
Orion = the current light (Summer 26), which the game only made round the Driftball district; OrionFar = the August 2025 light, which covers the rest, matched in brightness and colour where both exist.
-> Station/Data/light_<name>.bin (map as RGBA8: block number low, high, 0, size; average light RGB9E5; six RGBA8 layers for the direction) and .json. Check with: python tools/lightbox.py check"""
import sys,json,glob,os,re,numpy as np; sys.path.insert(0,'F:/ODMapKit/tools'); import vlm
K=np.array([.488603]*3+[1.092548,1.092548,4*.315392,1.092548,2*.546274])/.282095; R=vlm.R; W=64
def basis(d): x,y,z=d.T; return np.stack([np.full_like(x,.282095),-.488603*y,.488603*z,-.488603*x,1.092548*x*y,-1.092548*y*z,.315392*(3*z*z-1),-1.092548*x*z,.546274*(x*x-y*y)],-1)*np.array([1]+[2/3]*3+[.25]*5)
def blocks(n):
    """one file's blocks: average light and the 24 direction bytes, each [block, z, y, x]"""
    j=json.load(open(R+n+'.json')); D=[int(v) for v in re.findall(r': (\d+)',j['BrickDataDimensions'])]; raw=lambda k:np.fromfile(R+n+'.'+k+'.raw',np.uint8); a=raw('AmbientVector').view('<u4').reshape(D[2],D[1],D[0])
    def flt(b,m): e=b>>m; q=b&((1<<m)-1); return np.where(e==0,q/(1<<m)*2.**-14,(1+q/(1<<m))*2.**(e.astype(float)-15))
    amb=np.stack([flt(a&2047,6),flt(a>>11&2047,6),flt(a>>22,5)],-1); sh=np.stack([raw('SHCoefficients%d'%i).reshape(D[2],D[1],D[0],4) for i in range(6)],3); g=[D[2]//5,D[1]//5,D[0]//5]
    cut=lambda x:x.reshape(g[0],5,g[1],5,g[2],5,*x.shape[3:]).transpose(0,2,4,1,3,5,*range(6,x.ndim+3)).reshape(-1,5,5,5,*x.shape[3:]); return cut(amb),cut(sh),g
def build(base,extra=()):
    j=json.load(open(R+base+'.0.json')); f=[float(x) for x in re.findall(r'=(-?[\d.]+)',j['Bounds'])]; I=[int(v) for v in re.findall(r': (\d+)',j['IndirectionTextureDimensions'])]; ind=np.fromfile(R+base+'.0.IndirectionTexture.raw',np.uint8).reshape(I[2],I[1],I[0],4).astype(int); A,H,g=blocks(base+'.0'); num=ind[...,0]+ind[...,1]*g[2]+ind[...,2]*g[2]*g[1]; size=np.maximum(ind[...,3],1); A=[A]; H=[H]; at=len(A[0]); put=0
    more=[base+'.%d'%k for k in range(1,400) if os.path.exists(R+base+'.%d.json'%k)]+[f'{e}.{k}' for e in extra for k in range(40) if os.path.exists(f'{R}{e}.{k}.json')]
    for n in more:
        q=json.load(open(R+n+'.bricks.json')).get('SubLevelBrickPositions') or []
        if not q or not os.path.exists(R+n+'.AmbientVector.raw'): continue
        a,h,_=blocks(n); 
        for i,s in enumerate(q[:len(a)]):
            v=json.loads(s); x,y,z=v['X'],v['Y'],v['Z']
            if x<I[0] and y<I[1] and z<I[2]: num[z,y,x]=at+i; size[z,y,x]=1; put+=1
        A.append(a); H.append(h); at+=len(a)
    return dict(I=I,lo=np.array(f[-6:-3]),hi=np.array(f[-3:]),num=num,size=size,amb=np.concatenate(A),sh=np.concatenate(H),put=put)
def sample(V,p):
    u=np.clip((np.asarray(p,float)-V['lo'])/(V['hi']-V['lo']),0,.9999999)*V['I']; i=u.astype(int); n=V['num'][i[:,2],i[:,1],i[:,0]]; s=V['size'][i[:,2],i[:,1],i[:,0]]; fr=(u/s[:,None])%1.*4; lo=fr.astype(int); f=fr-lo; am=0; sh=0
    for z in(0,1):
        for y in(0,1):
            for x in(0,1): w=(f[:,0] if x else 1-f[:,0])*(f[:,1] if y else 1-f[:,1])*(f[:,2] if z else 1-f[:,2]); k=(n,lo[:,2]+z,lo[:,1]+y,lo[:,0]+x); am=am+w[:,None]*V['amb'][k]; sh=sh+w[:,None,None]*V['sh'][k]
    c=(sh/255.*2-1).reshape(len(n),3,8)*K*am[...,None]; return np.concatenate([am[...,None],c],-1)
def pack(x):
    m=np.maximum(x.max(-1),1e-9); e=np.clip(np.floor(np.log2(m)).astype(int)+1+15,0,31); s=2.**(e-15-9); q=np.round(x/s[...,None]).astype(np.int64); up=q.max(-1)>511; e=np.where(up,e+1,e); s=2.**(e-24); q=np.clip(np.round(x/s[...,None]).astype(np.int64),0,511); return (q[...,0]|q[...,1]<<9|q[...,2]<<18|e.astype(np.int64)<<27).astype('<u4')
# ---- rooms with baked light of their own (Spark's, the Upgrade Hive, the caves...): the game ships no light for moving things there that fits the station, so it is read off the room's own lit walls
def texels(raw,w,x,y):
    """only the asked-for pixels of a DXT5 picture, 0 to 1"""
    d=raw[(y//4)*(w//4)+x//4]; i=(y%4)*4+x%4; r=np.arange(len(d)); a0,a1=d[:,0].astype(int),d[:,1].astype(int); bits=np.zeros(len(d),np.uint64)
    for k in range(6): bits|=d[:,2+k].astype(np.uint64)<<np.uint64(8*k)
    c=((bits>>(3*i).astype(np.uint64))&np.uint64(7)).astype(int); g=a0>a1; A=np.where(c==0,a0,np.where(c==1,a1,np.where(g,((8-c)*a0+(c-1)*a1)/7,np.where(c==6,0,np.where(c==7,255,((6-c)*a0+(c-1)*a1)/5)))))
    v=d[:,8:12].copy().view('<u2'); f=lambda q:np.stack([(q>>11)/31,((q>>5)&63)/63,(q&31)/31],1); p0,p1=f(v[:,0]),f(v[:,1]); q=(d[:,12:16].copy().view('<u4')[:,0]>>(2*i).astype(np.uint32))&3; m=np.array([0,1,1/3,2/3])[q][:,None]; return np.c_[p0*(1-m)+p1*m,A/255]
def walls(ares=False):
    """points on every surface lit by a room's own light file: place, direction it faces, light it gets (game axes, cm)"""
    import struct; J=json.load(open('F:/ODMapKit/Station/Data/place.json')); T=J['lightTex']; L=J['lights']; use=[p for p in J['place'] if p['light']>=0 and not p['far'] and p['group']!='Shuttle' and (p['group'] in('Ares','Ares2'))==ares and 'LightingVista' not in T[L[p['light']]['tex']]['name'] and not re.match('SCP_|Scrap[rR]un|ZDT_|TransitStation',p['level'])]; need={p['mesh'] for p in use}; M={}; b=open('F:/ODMapKit/Station/Data/meshes.bin','rb').read(); o=0
    for i in range(len(J['meshes'])):
        n=struct.unpack_from('<H',b,o)[0]; o+=2+n; n,pc,u1,u2,u3=struct.unpack_from('<iBBBB',b,o); o+=8; at=o; o+=n*32; uv=np.frombuffer(b,'<f4',n*2,o if u1 else at+n*24); o+=n*8*(u1+u2+u3)+n*4*pc; k=struct.unpack_from('<i',b,o)[0]; o+=4; tr=[]
        for _ in range(k): c=struct.unpack_from('<i',b,o)[0]; tr.append((o+4,c)); o+=4+c*4
        if i in need: M[i]=(np.frombuffer(b,'<f4',n*3,at).reshape(-1,3),np.frombuffer(b,'<f4',n*3,at+n*12).reshape(-1,3),uv.reshape(-1,2),np.concatenate([np.frombuffer(b,'<i4',c,q) for q,c in tr]).reshape(-1,3))
    r=np.random.default_rng(5); X={}; out=[]
    for p in sorted(use,key=lambda p:L[p['light']]['tex']):
        l=L[p['light']]; h=T[l['tex']]; 
        if l['tex'] not in X: X={l['tex']:np.memmap('F:/ODMapKit/raw/lightmaps/'+h['name']+'.dxt',np.uint8,'r').reshape(-1,16)}
        I=X[l['tex']]; P,N,U,F=M[p['mesh']]; x,y,z,w=p['rot']; Q=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]); s=np.array(p['scale']); W=P*s@Q.T+p['pos']; ar=np.linalg.norm(np.cross(W[F[:,1]]-W[F[:,0]],W[F[:,2]]-W[F[:,0]]),axis=1)/2; tot=ar.sum()
        if tot<.3: continue
        k=int(min(400,max(6,tot*.7))); f=F[r.choice(len(F),k,p=ar/tot)]; g=r.random((k,2)); g=np.where(g.sum(1,keepdims=True)>1,1-g,g); g=np.c_[1-g.sum(1),g][...,None]; w_=(W[f]*g).sum(1); n=(N[f]*g).sum(1); n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9; u=(U[f]*g).sum(1)*l['st'][:2]+l['st'][2:]
        H=h['h']; px=np.clip((u[:,0]*h['w']).astype(int),0,h['w']-1); py=np.clip(((1-u[:,1])*.5*H).astype(int),0,H//2-1); a=texels(I,h['w'],px,py); c=texels(I,h['w'],px,py+H//2); nl=n@np.array(l['n']).reshape(3,3).T; nl/=np.linalg.norm(nl,axis=1,keepdims=True)+1e-9; S0,A0,S1,A1=(np.array(l[q]) for q in('s0','a0','s1','a1'))
        E=np.exp2((a[:,3]+c[:,3]/255-.5/255)*S0[3]+A0[3])-.01858136; col=a[:,:3]**2*S0[:3]+A0[:3]; d=np.maximum(0,((c[:,:3]*S1[:3]+A1[:3])*nl[:,[1,2,0]]).sum(1)+A1[3]); nw=(n/s)@Q.T; nw/=np.linalg.norm(nw,axis=1,keepdims=True)+1e-9
        out.append(np.c_[w_@np.array([[-1,0,0],[0,0,1],[0,1,0]]).T*100,nw@np.array([[-1,0,0],[0,0,1],[0,1,0]]).T,np.maximum(0,E*d)[:,None]*col])
    return np.concatenate(out)
def cells_of(V,p): u=(p-V['lo'])/(V['hi']-V['lo'])*V['I']; return u,((u>=0)&(u<V['I'])).all(1)
def rooms(V,Z,gain=np.ones(3),skip=None):
    from scipy.spatial import cKDTree; import time; t0=time.time()
    step=(V['hi']-V['lo'])/V['I']; u,inn=cells_of(V,Z[:,:3])
    if skip is not None: inn&=~cells_of(skip,Z[:,:3])[1]
    c=np.unique(np.concatenate([np.floor(u[inn]+d).astype(int) for d in np.array([[x,y,z] for x in(-.3,.3) for y in(-.3,.3) for z in(-.3,.3)])]),axis=0); c=c[((c>=0)&(c<V['I'])).all(1)]; t=np.stack(np.meshgrid(*[np.arange(5)/4.]*3,indexing='ij'),-1).transpose(2,1,0,3).reshape(-1,3); pos=(V['lo']+(c[:,None]+t[None])*step).reshape(-1,3); X=sample(V,pos); X[:]*=np.asarray(gain)[:,None]
    K_=cKDTree(Z[:,:3]); d,i=K_.query(pos,k=32,distance_upper_bound=600,workers=3); ok=np.isfinite(d); i=np.where(ok,i,0); v=pos[:,None]-Z[i,:3]; front=(v*Z[i,3:6]).sum(-1)>-20; w=np.where(ok&front,1/(d**2+150.**2),0)*150**2; got=w.sum(1)
    do=np.where(got>.35)[0]; Y=basis(np.array([[1.,0,0]])); 
    for s in range(0,len(do),20000):
        q=do[s:s+20000]; ww=w[q]; B=basis(Z[i[q],3:6].reshape(-1,3)).reshape(len(q),32,9)[...,:4]; G=np.einsum('qk,qka,qkb->qab',ww,B,B)+np.diag([.004,.05,.05,.05]); r_=np.einsum('qk,qka,qkc->qac',ww,B,np.minimum(Z[i[q],6:9],6)); x=np.linalg.solve(G,r_).transpose(0,2,1); full=np.zeros((len(q),3,9)); full[...,:4]=x; full[...,0]=np.maximum(full[...,0],1e-5); lim=1.6*full[...,:1]; full[...,1:4]=np.clip(full[...,1:4],-lim,lim); X[q]=full
    X/=np.asarray(gain)[:,None]; am=np.maximum(X[...,0],1e-6); sh=np.round((np.clip(X[...,1:]/(am[...,None]*K),-1,1)*.5+.5)*255).astype(np.uint8).reshape(-1,6,4); at=len(V['amb']); V['amb']=np.concatenate([V['amb'],am.reshape(-1,5,5,5,3)]); V['sh']=np.concatenate([V['sh'],sh.reshape(-1,5,5,5,6,4)]); V['num'][c[:,2],c[:,1],c[:,0]]=at+np.arange(len(c)); V['size'][c[:,2],c[:,1],c[:,0]]=1; print('  rooms:',len(c),'blocks,',len(do),'points lit from walls',round(time.time()-t0),'s')
def save(name,V,gain=np.ones(3)):
    n=len(V['amb']); rows=-(-n//W); T=lambda x:np.concatenate([x,np.zeros((rows*W-n,)+x.shape[1:],x.dtype)]).reshape(rows,W,5,5,5,*x.shape[4:]).transpose(2,0,3,1,4,*range(5,x.ndim+1)).reshape(5,rows*5,W*5,*x.shape[4:]); num=V['num']; m=np.stack([num&255,num>>8,num*0,V['size']],-1).astype(np.uint8)
    with open(f'F:/ODMapKit/Station/Data/light_{name}.bin','wb') as f:
        f.write(m.tobytes()); f.write(pack(T(V['amb']*gain)).tobytes()); s=T(V['sh'])
        for i in range(6): f.write(s[...,i,:].tobytes())
    json.dump(dict(size=V['I'],rows=rows,lo=V['lo'].tolist(),extent=(V['hi']-V['lo']).tolist()),open(f'F:/ODMapKit/Station/Data/light_{name}.json','w')); print(name,'map',V['I'],'blocks',n,'of which put in place',V['put'],'atlas',W*5,rows*5,5,round((m.size+n*125*28)/1e6,1),'MB, sizes',dict(zip(*[x.tolist() for x in np.unique(V['size'],return_counts=True)])))
if __name__=='__main__':
    S=build('LightingVista_Summer26_BuiltData'); A=build('Prime_LightingVista_August2025_BuiltData'); r=np.random.default_rng(1); q=S['lo']+r.random((40000,3))*(np.minimum(S['hi'],A['hi'])-S['lo']); a=sample(S,q)[...,0]; b=sample(A,q)[...,0]; m=(a.mean(1)>.05)&(b.mean(1)>.05); gain=np.median(a[m],0)/np.median(b[m],0); print('August -> Summer',gain.round(3))
    Z=walls(); far=Z[:,2]; print('wall points',len(Z),'light median',np.median(Z[:,6:9],0).round(3)); J=json.load(open('F:/ODMapKit/Station/Data/place.json')); rooms(S,Z); rooms(A,Z,gain,S)
    X=[f'Ares_{n}_BuiltData' for n in('Plaza','Plaza_Banners_LE','RingSection_Highway_01','Spine_4v4')]; save('Orion',S); save('OrionFar',A,gain); save('Shuttle',build('PlayerStart_P_BuiltData')); save('Ares',build('Station_Ares_4v4_01_P_BuiltData',X)); save('Ares2',build('Station_Ares_4v4_02_P_BuiltData',X))
    P=json.load(open('F:/ODMapKit/Station/Data/kiosks.json'))['screens']; old=vlm.load('LightingVista_Summer26_BuiltData.0')
    for t in('TackleBall','Club','Parkour','Central'):
        p=np.array([[-s['pos'][0]*100,s['pos'][2]*100,s['pos'][1]*100] for s in P if s['group']==t and s['menu']=='WBP_Customization']); inn=((p>S['lo'])&(p<S['hi'])).all(1); L=np.where(inn[:,None],sample(S,p)[...,0],sample(A,p)[...,0]*gain).mean(1); o=vlm.sample(old,p)[0][...,0].mean(1); print(t,'light at',len(p),'cosmetics kiosks: now',np.percentile(L,[0,25,50,100]).round(3),' before',np.percentile(o,[0,25,50,100]).round(3))
