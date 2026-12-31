"""dxmat.py <material> [v] : just the material's own maths from its simplest colour-writing pixel shader (or its vertex shader)"""
import sys,glob,re,os; sys.path.insert(0,'F:/ODMapKit/tools'); import dxasm
def clean(l): return re.sub(r' \[precise[^\]]*\]|\(float,float,float,float\)|_indexable|\(texture2d\)|000(?=[,)])','',l)
def core(m,v=False):
    r=[]
    for f in glob.glob(f'F:/ODMapKit/raw/shader/dx/{m}/*.dxbc'):
        if os.path.basename(f).startswith('v')!=v: continue
        t=dxasm.dis(open(f,'rb').read())
        if not v and (not re.search(r'\n(mul|mov|min|mad|add|max)[a-z_]* (\[precise[^\]]*\] )?o0\.',t) or re.search(r'mov o0\.xyzw, l\(0,0,0,0\)',t)): continue
        if t: r.append((len(t),f,t))
    if not r: return 'none'
    r.sort(); t=r[0][2]; L=t[t.index('\nvs_5_0' if v else '\nps_5_0'):].split('\n'); b=[clean(l) for l in L if l and not l.startswith(('dcl','//','ps_','vs_'))]
    if not v:
        e=next((i for i,l in enumerate(b) if 'cb0[161]' in l or 'cb2[96].x' in l or 'cb1[362].w' in l),len(b)); b=b[:e]
        b=[l for l in b if not re.search(r'cb1\[r\d\.x \+ (8|9|1[01]|8[89]|9[01]|238|244)\]|2097152|^div r0\.yzw, r1\.xxyz|^ishl',l)]
    return os.path.basename(r[0][1])+f' of {len(r)}  '+' '.join(re.findall(r'CB\d\[\d+\]',' '.join(l for l in L if l.startswith('dcl_constantbuffer'))))+' '+' '.join(sorted({''.join(l.split()[1:3]) for l in L if l.startswith('dcl_input')}))+'\n'+'\n'.join(b)
if __name__=='__main__':
    for m in sys.argv[1:]:
        if m!='v': print('########',m); print(core(m,'v' in sys.argv))
