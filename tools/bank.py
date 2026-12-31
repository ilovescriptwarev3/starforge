"""bank.py <event> : what a Wwise event really plays - layers, random choices, delays, volumes (dB), pitch"""
import struct,sys,json,glob
def load(n):
    b=open(f'F:/ODMapKit/raw/audio/bnk/{n}.bnk','rb').read(); o=0; H=[]; ver=0
    while o<len(b):
        t,z=b[o:o+4],struct.unpack_from('<I',b,o+4)[0]
        if t==b'BKHD': ver=struct.unpack_from('<I',b,o+8)[0]
        if t==b'HIRC':
            p=o+8; c=struct.unpack_from('<I',b,p)[0]; p+=4
            for _ in range(c): k,s=struct.unpack_from('<BI',b,p); H.append((k,struct.unpack_from('<I',b,p+5)[0],b[p+9:p+5+s])); p+=5+s
        o+=8+z
    return ver,H
def bundle(d,p):
    n=d[p]; ids=d[p+1:p+1+n]; v=[struct.unpack_from('<f',d,p+1+n+4*i)[0] for i in range(n)]; raw=[struct.unpack_from('<i',d,p+1+n+4*i)[0] for i in range(n)]; return {i:(a,r) for i,a,r in zip(ids,v,raw)},p+1+5*n
if __name__=='__main__':
    ver,H=load(sys.argv[1]); print('version',ver,[(k,i,len(d)) for k,i,d in H])
    for k,i,d in H: print(k,i,d[:110].hex())
def fnv(t):
    h=2166136261
    for c in t.lower().encode(): h=(h*16777619)&0xffffffff; h^=c
    return h
def plan(n,sw={}):
    """a switch that is set to a voice the game left empty stays silent; event -> list of layers; each layer is a list of alternatives; each alternative is {wav, db, cents, delay}"""
    ver,H=load(n); N={i:(k,d) for k,i,d in H}; names={}
    def base(k,d):
        p=14 if k==2 else 0
        fx=d[p+1]; p+=2
        if fx: p+=1+7*fx
        p+=1; m=d[p]; p+=1+6*m; p+=4; par=struct.unpack_from('<I',d,p)[0]; p+=5; pr,p=bundle(d,p); return par,pr
    def kids(d):
        for p in range(len(d)-8,-1,-1):
            c=struct.unpack_from('<I',d,p)[0]
            if 0<c<200 and p+4+4*c<=len(d):
                l=struct.unpack_from('<%dI'%c,d,p+4)
                if all(x in N for x in l): best=(p,l); return list(l)
        return []
    def kidsbest(d):
        r=[]
        for p in range(0,len(d)-7):
            c=struct.unpack_from('<I',d,p)[0]
            if 0<c<200 and p+4+4*c<=len(d):
                l=struct.unpack_from('<%dI'%c,d,p+4)
                if all(x in N for x in l) and len(l)>len(r): r=list(l)
        return r
    def props(i,seen=0):
        k,d=N[i]; par,pr=base(k,d); v=pr.get(0,(0,0))[0]+pr.get(5,(0,0))[0]; c=pr.get(1,(0,0))[0]; t=pr.get(0x22,(0,0))[0]
        if par in N and seen<9:
            try: a,b,e=props(par,seen+1); return v+a,c+b,t+e
            except (struct.error,IndexError): return v,c,t
        return v,c,t
    def walk(i):
        k,d=N[i]
        if k==2: v,c,t=props(i); return [[dict(wav=str(struct.unpack_from('<I',d,5)[0]),db=round(v,2),cents=round(c),delay=round(t,3))]]
        if k==6:
            ks=kidsbest(d); tail=None
            for p in range(0,len(d)-7):
                c=struct.unpack_from('<I',d,p)[0]
                if c==len(ks) and p+4+4*c<=len(d) and list(struct.unpack_from('<%dI'%c,d,p+4))==ks: tail=p; break
            g,df=struct.unpack_from('<II',d,tail-9); q=tail+4+4*len(ks); m={}; cnt=struct.unpack_from('<I',d,q)[0]; q+=4
            for _ in range(cnt): sid,c=struct.unpack_from('<II',d,q); m[sid]=list(struct.unpack_from('<%dI'%c,d,q+8)); q+=8+4*c
            names.setdefault('switch',{})[g]=list(m); v=sw.get(g,df); pick=m[v] if g in sw and v in m else m.get(v) or m.get(df) or (next(iter(m.values())) if m else []); return [x for i2 in pick for x in walk(i2)]
        ch=[walk(x) for x in kidsbest(d)]
        if k==5: return [[a for l in ch for x in l for a in x]] if all(len(l)==1 for l in ch) else ch[0]
        return [x for l in ch for x in l]
    out=[]; stop=False
    for k,i,d in H:
        if k==3:
            t=struct.unpack_from('<H',d,0)[0]; tgt=struct.unpack_from('<I',d,2)[0]; pr,_=bundle(d,7)
            if t>>8==4 and tgt in N:
                for l in walk(tgt): out.append([dict(a,delay=round(a['delay']+pr.get(0x22,(0,0))[1]*0,3)) for a in l])
            elif t>>8==1: stop=True
    return out,stop,names,sorted({k for k,_,_ in H})
