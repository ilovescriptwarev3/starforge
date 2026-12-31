"""dxasm.py <material> : readable assembly of its pixel shaders (Windows' own D3D disassembler), smallest colour-writing ones first"""
import ctypes,glob,os,sys,re,struct,numpy as np
D=ctypes.WinDLL('d3dcompiler_47.dll'); D.D3DDisassemble.argtypes=[ctypes.c_char_p,ctypes.c_size_t,ctypes.c_uint,ctypes.c_char_p,ctypes.POINTER(ctypes.c_void_p)]; D.D3DDisassemble.restype=ctypes.c_long
def dis(b): return _dis(b,0)
def exact(b):
    """The disassembler prints 6 decimals, which turns 1e-12 into 0. The same text with hex numbers gives the exact ones back."""
    t=_dis(b,0)
    if not t: return t
    h=_dis(b,0x80); A=t.split('\n'); B=h.split('\n')
    if len(A)!=len(B): return t
    lit=re.compile(r'(?<![\w.])l\(([^()]*)\)')
    def fix(a,b):
        x=lit.findall(a); y=lit.findall(b)
        if len(x)!=len(y): return a
        it=iter(y)
        def one(m):
            p=[q.strip() for q in m[1].split(',')]; q=[z.strip() for z in next(it).split(',')]
            if len(p)!=len(q): return m[0]
            out=[]
            for u,v in zip(p,q):
                if re.fullmatch(r'-?\d+\.\d+',u) and v.startswith('0x'):
                    f=struct.unpack('<f',struct.pack('<I',int(v,16)))[0]; u=np.format_float_positional(np.float32(f),unique=True,trim='0'); u=u if '.' in u else u+'.0'
                out.append(u)
            return 'l('+', '.join(out)+')'
        return lit.sub(one,a)
    return '\n'.join(fix(a,b) if 'l(' in a else a for a,b in zip(A,B))
def _dis(b,flags):
    p=ctypes.c_void_p(); r=D.D3DDisassemble(b,len(b),flags,None,ctypes.byref(p))
    if r: return ''
    v=ctypes.cast(ctypes.cast(p,ctypes.POINTER(ctypes.c_void_p))[0],ctypes.POINTER(ctypes.c_void_p)); P=ctypes.WINFUNCTYPE(ctypes.c_void_p,ctypes.c_void_p)(v[3])(p); n=ctypes.WINFUNCTYPE(ctypes.c_size_t,ctypes.c_void_p)(v[4])(p); return ctypes.string_at(P,n).decode('latin1')
if __name__=='__main__':
    r=[]
    for f in glob.glob('F:/ODMapKit/raw/shader/dx/'+sys.argv[1]+'/*.dxbc'):
        t=dis(open(f,'rb').read()); 
        if t: r.append((len(t),os.path.basename(f),t))
    r.sort(); print(len(r),'shaders',[(a,b,'SV_TARGET' in t.upper(),t.count('\nsample')) for a,b,t in r][:14]); k=int(sys.argv[2]) if len(sys.argv)>2 else 0
    if r: print(r[k][2][-6500:] if len(r[k][2])>6500 else r[k][2])
