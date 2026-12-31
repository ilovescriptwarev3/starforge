"""dxuv.py <material> : the part of the vertex shader that makes the texture coordinates"""
import sys,re,glob,os; sys.path.insert(0,'F:/ODMapKit/tools'); import dxasm,dxport as d
def slice_(m,want=('TEXCOORD0','TEXCOORD1','TEXCOORD2')):
    r=[]
    for f in glob.glob(f'F:/ODMapKit/raw/shader/dx/{m}/v*.dxbc'):
        t=dxasm.dis(open(f,'rb').read())
        if '\nvs_5_0' not in t: continue
        o=t[t.index('Output signature'):t.index('\nvs_5_0')]; sg=re.findall(r'\n// (\S+)\s+(\d+)\s+([xyzw ]{4})\s+(\d+)\s+(\S+)\s+(\S+)',o); R={int(a[3]):(a[0]+a[1],a[2].replace(' ','')) for a in sg if a[0]+a[1] in want}
        if R: r.append((len(t),f,t,R))
    if not r: return None
    r.sort(); _,f,t,R=r[0]; ins=re.findall(r'\n// (\S+)\s+(\d+)\s+([xyzw ]{4})\s+(\d+)\s+(\S+)\s+(\S+)',t[t.index('Input signature'):t.index('Output signature')]); L=[re.sub(r' \[precise[^\]]*\]','',l).strip('\0 \t') for l in t[t.index('\nvs_5_0'):].split('\n')[1:]]; need=set(); keep=[]
    for l in reversed(L):
        if not l or l.startswith(('dcl','ret','//')): continue
        op,_,a=l.partition(' '); A=d.split(re.sub(r'^\((?:float|uint|int|texture)[^)]*\)+(?:\([^)]*\))*\s*','',a))
        if op in('if_nz','if_z','else','endif','loop','endloop','break','breakc_nz','breakc_z') or not A: continue
        ds=A[:2] if op in('udiv','swapc','sincos','imul') else A[:1]; hit=False
        for x in ds:
            b,_,w=x.partition('.')
            if b.startswith('o') and b[1:].isdigit() and int(b[1:]) in R: hit=True
            if b.startswith('r'):
                c={(b,q) for q in (w or 'xyzw')}
                if c&need: hit=True; need-=c
        if hit:
            keep.append(l); mask=ds[0].partition('.')[2] or 'xyzw'
            for x in A[len(ds):]:
                for b,w in re.findall(r'(r\d+)\.([xyzw]+)',x):
                    ks=[('xyzw'.index(q)) for q in mask]; w4=(w+w[-1]*4)[:4]; sel=set(w) if op.startswith(('dp','sample','ld')) or len(w)==1 else {w4[i] for i in ks}; need|={(b,q) for q in sel}
    return os.path.basename(f),R,[(a[0]+a[1],a[2].strip(),int(a[3])) for a in ins],keep[::-1]
if __name__=='__main__':
    for m in sys.argv[1:]:
        r=slice_(m); print('##',m,r and (r[0],r[1],r[2])); [print('   ',l[:150]) for l in (r[3] if r else [])]
