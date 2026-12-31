"""uniform.py : a cooked material's shader registers, with the parameter names and defaults behind them, read from the .uasset"""
import struct,re,sys,json,math
R='F:/ODMapKit/raw/shader/mat/'
def headers(b):
    best=[]; at=None; i=-1
    while True:
        i=b.find(b'\0\0\0\0',i+1)
        if i<0 or i>len(b)-32: break
        r=[]; p=i; off=0; fi=0
        while p+16<=len(b):
            a,s,f,n=struct.unpack_from('<4I',b,p)
            if a!=off or f!=fi or not 0<s<600 or not 0<n<5: break
            r.append((a,s,f,n)); off+=s; fi+=n; p+=16
        if len(r)>len(best): best=r; at=i
    return at,best
SZ={1:4,2:8,3:12,4:16}
def ops(d):
    """opcode bytes -> list; raises if they do not decode exactly"""
    p=0; o=[]
    while p<len(d):
        c=d[p]; p+=1
        if c==3: o.append(('p',struct.unpack_from('<H',d,p)[0])); p+=2
        elif c==2:
            t=d[p]; p+=1; n={1:1,2:2,3:3,4:4}[t]; o.append(('c',struct.unpack_from('<%df'%n,d,p))); p+=4*n
        elif c==1: p+=1; o.append(('c',(0.,)*4))
        elif c==0x25: n=d[p]; o.append(('s',[x for x in d[p+1:p+5]][:n])); p+=5
        elif c==0 and p<len(d): pass
        elif c<0x40: o.append(('o',c))
        else: raise ValueError(c)
    return o
def run(o,val):
    s=[]; b2=lambda f:(lambda y,x:s.append(tuple(f(a,b) for a,b in zip(*((x*len(y),y) if len(x)==1 else (x,y*len(x)) if len(y)==1 else (x,y))))))(s.pop(),s.pop()); u=lambda f:s.append(tuple(f(a) for a in s.pop()))
    for k,v in o:
        if k=='p': s.append(tuple(val[v]))
        elif k=='c': s.append(tuple(v))
        elif k=='s': x=s.pop(); s.append(tuple((x[i] if i<len(x) else (x[0] if len(x)==1 else 0)) for i in v))
        else:
            if v==0: continue
            if v==4: b2(lambda a,b:a+b)
            elif v==5: b2(lambda a,b:a-b)
            elif v==6: b2(lambda a,b:a*b)
            elif v==7: b2(lambda a,b:a/b if b else 0)
            elif v==8: b2(lambda a,b:math.fmod(a,b) if b else 0)
            elif v==10: b2(min)
            elif v==11: b2(max)
            elif v==12: hi,lo,x=s.pop(),s.pop(),s.pop(); s.append(tuple(min(max(a,lo[min(i,len(lo)-1)]),hi[min(i,len(hi)-1)]) for i,a in enumerate(x)))
            elif v==13: u(math.sin)
            elif v==14: u(math.cos)
            elif v==20: b2(lambda a,b:a*b); s.append((sum(s.pop()),))
            elif v==25: x=s.pop(); l=math.sqrt(sum(a*a for a in x)) or 1; s.append(tuple(a/l for a in x))
            elif v==24: x=s.pop(); s.append((math.sqrt(sum(a*a for a in x)),))
            elif v==26: u(lambda a:min(max(a,0),1))
            elif v==27: u(abs)
            elif v==28: u(math.floor)
            elif v==33: u(lambda a:a-math.floor(a))
            elif v==22: u(lambda a:math.sqrt(max(a,0)))
            elif v==23: u(lambda a:1/a if a else 0)
            elif v==0x26: y,x=s.pop(),s.pop(); s.append(x+y)
            else: raise ValueError('opcode %d'%v)
    return s[-1] if s else (0.,)*4
def tables(b):
    """every name table in the file (count, bytes, hash version, hashes, big-endian lengths, text)"""
    r=[]; i=-1
    while True:
        i=b.find(b'\x00\x00\x64\xc1\x00\x00\x00\x00',i+1)
        if i<0: return r
        p=i-8
        if p<0: continue
        n,z=struct.unpack_from('<II',b,p); q=p+16+8*n
        if not 0<n<5000 or q+2*n+z>len(b): continue
        L=[struct.unpack_from('>H',b,q+2*k)[0]&0x7fff for k in range(n)]; q+=2*n; o=[]
        for w in L: o.append(b[q:q+w].decode('latin1')); q+=w
        r.append(o)
def load(m,over={}):
    """-> registers (flat list of floats), parameters {name: value}, texture parameter names in shader order"""
    b=open(R+m+'.uasset','rb').read(); at,h=headers(b); T=tables(b)
    if at is None: return dict(regs=[],params={},tex=textures(b,T,None))
    nf=h[-1][2]+h[-1][3]; tot=h[-1][0]+h[-1][1]; e=at+16*len(h); F=[struct.unpack_from('<3I',b,e+12*k) for k in range(nf)]; q=e+12*nf; code=None
    for s in range(q,min(len(b)-tot,q+60000)):
        if b[s] not in(1,2,3): continue
        try:
            for a,z,_,_ in h: ops(b[s+a:s+a+z])
            code=s; break
        except (ValueError,KeyError,struct.error,IndexError): continue
    n=0
    while b[q+28*n+12:q+28*n+16]==b'\xff\xff\xff\xff' and struct.unpack_from('<I',b,q+28*n+16)[0]&255==2 and struct.unpack_from('<I',b,q+28*n+20)[0] in(0,1) and struct.unpack_from('<I',b,q+28*n+24)[0]<16384: n+=1
    # which name belongs to which record: the name patches at the end of the shader data
    i0=b.find(b'FMaterialShaderMapContent')-4; N=[]; c0=struct.unpack_from('<I',b,i0-4)[0]; p=i0
    for _ in range(c0):
        l=struct.unpack_from('<I',b,p)[0]; N.append(b[p+4:p+3+l].decode('latin1')); p+=4+l+4
    fix={}; tail=b[-60000:] if len(b)>60000 else b; best=(0,None)
    pat=[]
    for p in range(len(b)-16):
        i,x,c=struct.unpack_from('<III',b,p)
        if i<len(N) and x==0 and 0<c<900 and p+12+4*c<=len(b):
            v=struct.unpack_from('<%dI'%c,b,p+12)
            if all(u<len(b) for u in v) and list(v)==sorted(set(v)): pat.append((p,i,v))
    chain=[]; bypos={p:(i,v) for p,i,v in pat}; bst=[]
    for p,i,v in pat:
        c=[]; k=p
        while k in bypos: c.append(bypos[k]); k+=12+4*len(bypos[k][1])
        if len(c)>len(bst): bst=c
    off={u:N[i] for i,v in bst for u in v}; base=next((o for o in sorted(off) if all(o+28*k in off for k in range(n)) and (o-28 not in off or True) and n),None)
    cand=[o for o in range(min(off,default=0)-28*n,max(off,default=0)) if n and sum(o+28*k in off for k in range(n))>=max(1,.6*n)] if off else []; G=lambda o:off.get(o,'?')
    frozen=None; D=code+tot; val=[]; pn=[]
    for k in range(n):
        ty,do=struct.unpack_from('<II',b,q+28*k+20); w=4 if ty==1 else 1; val.append(list(struct.unpack_from('<%df'%w,b,D+do)))
    # the right start is the one whose names agree with the package's own list
    kind=[struct.unpack_from('<I',b,q+28*k+20)[0] for k in range(n)]; W=re.compile('colou?r|tint|controls?$|paramb|vector',re.I); X=re.compile('strength|speed|tiling|offset|power|distance|amount|scale|frequency|radius|opacity|width|bias|index|phase|period|angle|intensity|contrast|percent',re.I)
    fit=lambda o:sum((2 if W.search(G(o+28*k)) else -2 if X.search(G(o+28*k)) else 0)*(1 if kind[k] else -1) for k in range(n))
    own=set(T[0]); cand.sort(key=lambda o:-fit(o)*10-sum(G(o+28*k) in own or G(o+28*k) in('SelectionColor','RefractionDepthBias') for k in range(n))); base=cand[0] if cand else None; pn=[off.get(base+28*k,'?%d'%k) for k in range(n)] if base is not None else ['?']*n; frozen=q-base if base is not None else None
    for k,x in enumerate(pn):
        if x in over: v=over[x]; val[k]=list(v)[:len(val[k])] if isinstance(v,(list,tuple)) else [float(v)]
        if x=='SelectionColor': val[k]=[0,0,0,0]
    regs=[0.]*(max(f[0] for f in F)+8)
    for a,z,fi,c in h:
        v=run(ops(b[code+a:code+a+z]),val); i=0
        for f in F[fi:fi+c]:
            w=f[2] if 1<=f[2]<=4 else 1; x=list(v[i:i+w]) if len(v)>1 or c>1 else [v[0]]*w; x+=[0.]*(w-len(x)); regs[f[0]:f[0]+w]=x; i+=w
    return dict(regs=regs,params=dict(zip(pn,val)),tex=textures(b,T,(off,frozen,q+28*n,code)))
def textures(b,T,x):
    if x is None: return []
    off,fz,s,e=x; r=[]
    # texture parameters: name record (16 bytes, association 2) then texture index
    p=s
    while p+20<=e:
        if b[p+12:p+16]==b'\xff\xff\xff\xff' and b[p+16]==2: r.append((off.get(p-(fz or 0)),struct.unpack_from('<i',b,p+20)[0],p-s)); p+=20
        else: p+=1
    return r
if __name__=='__main__':
    for m in sys.argv[1:]: r=load(m); print('##',m,'\n regs',[round(x,3) for x in r['regs']],'\n',{k:[round(q,3) for q in v] for k,v in r['params'].items()},'\n tex',r['tex'])
