"""questbook.py : the game's shipped quest book (Quests.quests, Unreal tagged properties) -> raw/quests.json"""
import struct,json,sys,collections
b=open('F:/ODMapKit/raw/text/A2/Content/LevelDefinitions/Quests.quests','rb').read()
def u(p,f): return struct.unpack_from('<'+f,b,p)[0]
def st(p):
    n=u(p,'i'); p+=4
    if n<0: return b[p:p-2*n].decode('utf-16le').rstrip('\0'),p-2*n
    return b[p:p+n].decode('utf-8','replace').rstrip('\0'),p+n
def ty(p):
    s,p=st(p); n=u(p,'i'); p+=4; a=[]
    for _ in range(n): x,p=ty(p); a.append(x)
    return (s,a),p
def props(p,end):
    r={}
    while p<end:
        k,p=st(p)
        if k=='None' or k=='': break
        t,p=ty(p); z=u(p,'i'); p+=4; fl=b[p]; p+=1
        if fl&1: p+=4
        if fl&2: p+=16
        if fl&4: p+=1
        try: r[k]=val(t,p,p+z,fl)
        except Exception as e: r[k]=f'?{t[0]} {e}'
        p+=z
    return r,p
def struct_(t,p,end,native):
    n=t[1][0][0] if t[1] else ''
    if n=='Guid': return b[p:p+16].hex(),p+16
    if n=='DateTime': return u(p,'q'),p+8
    if n=='GameplayTagContainer':
        c=u(p,'i'); p+=4; a=[]
        for _ in range(c): s,p=st(p); a.append(s)
        return a,p
    if n in('Vector','Rotator'): return [u(p+8*i,'d') for i in range(3)],p+24
    return props(p,end)
def val(t,p,end,fl=0): return one(t,p,end,fl)[0]
def one(t,p,end,fl=0):
    n=t[0]
    if n=='BoolProperty': return (bool(fl&16) if p==end else bool(b[p])),p+(p<end)
    if n in('StrProperty','NameProperty','EnumProperty','ObjectProperty','SoftObjectProperty'): return st(p)
    if n=='ByteProperty': return st(p) if t[1] or end-p>1 else (b[p],p+1)
    if n=='IntProperty': return u(p,'i'),p+4
    if n=='Int64Property': return u(p,'q'),p+8
    if n=='FloatProperty': return round(u(p,'f'),4),p+4
    if n=='DoubleProperty': return u(p,'d'),p+8
    if n=='TextProperty': return '(text)',end
    if n=='StructProperty': return struct_(t,p,end,fl&8)
    if n=='OptionalProperty':
        f=u(p,'i') if end-p>=4 else b[p]; 
        for w in(4,1):
            if (u(p,'i') if w==4 else b[p]) in(0,1): f=(u(p,'i') if w==4 else b[p]); q=p+w; break
        return (one(t[1][0],q,end)[0] if f else None),end
    if n in('ArrayProperty','SetProperty'):
        if n=='SetProperty': p+=4
        c=u(p,'i'); p+=4; a=[]
        for _ in range(c): v,p=one(t[1][0],p,end); a.append(v)
        return a,p
    if n=='MapProperty':
        p+=4; c=u(p,'i'); p+=4; a=[]
        for _ in range(c): k,p=one(t[1][0],p,end); v,p=one(t[1][1],p,end); a.append([k,v])
        return a,p
    raise ValueError(n)
if __name__=='__main__':
    p=0
    if u(0,'i') in(0,1): p=4
    if st(p)[0]!='Entries': p=next(i for i in range(12) if b[i:i+12]==b'\x08\0\0\0Entries\0')
    r,_=props(p,len(b)); E=r['Entries']; print(list(r),type(E),len(E) if isinstance(E,list) else E)
    json.dump(r,open('F:/ODMapKit/raw/quests.json','w'),indent=1); print(collections.Counter(e.get('Type') for e in E)); print(json.dumps(E[3])[:1500])
