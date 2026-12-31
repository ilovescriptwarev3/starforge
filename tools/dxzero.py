"""dxzero.py : values a material's own part reads that are still passed as zero, per material"""
import sys,re,json,collections; sys.path.insert(0,'F:/ODMapKit/tools'); import gamemat as g,dxport as d
o=d.Port.cb
KN={(1,144),(1,238),(1,294),(1,59),(0,174),(1,164),(1,88),(1,89),(1,90),(1,91),(1,8),(1,9),(1,10),(1,11),(0,164)}
def scan(own):
    Z=set()
    def cb(s,n,i,c):
        r=o(s,n,i,c)
        if r=='0.0' and (n,i) not in KN and s.__class__ is d.Port: Z.add((n,i,c))
        return r
    d.Port.cb=cb
    try:
        r=g.translate(own); t=d.pick(own)[2]; cbs=re.findall(r'dcl_constantbuffer CB(\d)\[(\d+)\]',t); body=t[t.index('\nps_5_0'):]; end=len(body)
        for w in('cb0[157]','cb2[96]'):
            k=body.find(w,body.find('\nmul') if '\nmul' in body else 0)
            if k>0: end=min(end,k)
        head=body[:end]; H=sorted({x for x in Z if re.search(r'cb%d\[(r\d+\.[xyzw] \+ )?%d\]'%(x[0],x[1]),head)})
        bufs=[(m[1],m[0]) for m in re.findall(r'(ld\w*)[^\n]*?, (t\d+)\.',head) if 't14' not in m[1]]
        return own,cbs[2:],r['p'].mat,collections.Counter((a,b) for a,b,_ in H),collections.Counter(bufs)
    except Exception as e: return own,str(e),None,{},{}
if __name__=='__main__':
    from multiprocessing import Pool
    L=sorted({g.own_(t):t['base'] for t in g.T}.items(),key=lambda x:x[1])
    with Pool(4) as p: R=p.map(scan,[x[0] for x in L],chunksize=4)
    G=collections.defaultdict(list)
    for (own,b),r in zip(L,R):
        if r[3] or r[4]: G[(b,str(sorted(r[3])),str(sorted(r[4])),str(r[1]),r[2])].append(own)
    for k,v in G.items(): print(k,len(v),v[:3])
