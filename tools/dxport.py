"""dxport.py <material...> : the game's own pixel shader, instruction by instruction, as a Unity (URP) shader. Unlit materials only.
Registers: cb0 = view, cb1 = per-eye view, cb2 = pass, cb3 = object, cb4 = the material's own values. Positions are kept in Unreal's units and axes."""
import sys,re,glob,os,json,struct; sys.path.insert(0,'F:/ODMapKit/tools'); import dxasm,uniform
OUT='F:/ODMapKit/Station/Assets/Starforge/Shaders/Game/'; IMP={l.split('|')[0]:[x.split('@')[0].split(':')[1] for x in l.strip().split('|')[1:] if x.startswith('Texture')] for l in open('F:/ODMapKit/raw/shader/imports.txt',encoding='utf-8',errors='replace') if '|' in l}
def pick(m):
    r=[]
    for f in glob.glob(f'F:/ODMapKit/raw/shader/dx/{m}/*.dxbc'):
        if os.path.basename(f)[0]=='v': continue
        t=dxasm.dis(open(f,'rb').read())
        if 'dcl_constantbuffer CB1[491]' in t and re.search(r'\n(mul|mov|min|mad|add|max)[a-z_]* (\[precise[^\]]*\] )?o0\.',t) and 'SV_Target                1' not in t: r.append((len(t),f,t))
    r.sort(); return (r[0][0],r[0][1],dxasm.exact(open(r[0][1],'rb').read())) if r else None
def split(a):
    o=[]; d=0; c=''
    for ch in a:
        if ch in '([|' and not(ch=='|' and d and c.count('|')%2): d+=ch!='|'
        elif ch in ')]': d-=1
        if ch==',' and d==0: o.append(c.strip()); c=''
        else: c+=ch
    if c.strip(): o.append(c.strip())
    return o
C='xyzw'
class Port:
    def __init__(s,t,m):
        s.m=m; s.t=t; s.tex={}; s.sig={}; s.maxr=0; s.cbs=set()
        for l in re.findall(r'\n// (\S+)\s+(\d+)\s+([xyzw ]{4})\s+(\d+)\s+(\S+)\s+(\S+)',t[t.index('Input signature'):t.index('Output signature')]): s.sig.setdefault(int(l[3]),[]).append((l[0],int(l[1]),l[2]))
        for k,d in re.findall(r'dcl_resource_(\w+) (?:\([^)]*\) )?t(\d+)',t): s.tex[int(d)]=k
        n=max([int(x) for x in re.findall(r'dcl_constantbuffer CB(\d)',t)]); s.mat=n if n>=4 else None
    def src(s,a,comps,ty='f'):
        a=a.strip(); neg=a.startswith('-'); a=a[1:] if neg else a; ab=a.startswith('|'); a=a.strip('|') if ab else a
        if a.startswith('l('):
            v=[x.strip() for x in a[2:-1].split(',')]; r=[]
            for i,_ in enumerate(comps):
                x=v[comps[i]] if len(v)>1 else v[0]
                if '#INF' in x: r.append('asfloat(0x7f800000u)' if x[0]!='-' else 'asfloat(0xff800000u)')
                elif '#' in x: r.append('asfloat(0x7fc00000u)')
                elif x.startswith('0x'): r.append(f'{x}u' if ty=='u' else f'asfloat({x}u)')
                elif ty=='u': r.append(f'{x}u' if re.fullmatch(r'\d+',x) else f'asuint({int(x)})' if re.fullmatch(r'-\d+',x) else f'asuint({x})')
                else: r.append(x if '.' in x or 'e' in x else (f'asfloat({x}u)' if re.fullmatch(r'\d+',x) and x!='0' else f'{x}.0' if x=='0' else f'asfloat({x})'))
            r=[f'({x})' for x in r]
        else:
            b,_,w=a.rpartition('.'); 
            if not b or not re.fullmatch('[xyzw]+',w): b,w=a,'xyzw'
            w=(w+w[-1]*4)[:4] if len(w)<4 else w; r=[]
            for c in comps: r.append(s.reg(b,w[c],ty))
        if ab: r=[f'abs({x})' for x in r]
        if neg: r=[f'(-{x})' if ty=='f' else f'(0u-{x})' for x in r]
        return r
    def reg(s,b,c,ty):
        m=re.fullmatch(r'r(\d+)',b)
        if m: s.maxr=max(s.maxr,int(m[1])); return f'asfloat(r{m[1]}.{c})' if ty=='f' else f'r{m[1]}.{c}'
        m=re.fullmatch(r'v(\d+)',b)
        if m: return f'v{m[1]}.{c}' if ty=='f' else f'asuint(v{m[1]}.{c})'
        m=re.fullmatch(r'cb(\d)\[(.+)\]',b)
        if m:
            i=m[2]; n=int(m[1]); d=re.fullmatch(r'r(\d+)\.([xyzw])(?: \+ (\d+))?',i); base=int(d[3] or 0) if d else int(i); e=s.cb(n,base,c); return e if ty=='f' else f'asuint({e})'
        if b.startswith('t'): return b
        raise ValueError(b)
    def cb(s,n,i,c):
        if n==s.mat: s.cbs.add(i); return f'_M{i}.{c}'
        k={(0,163,'w'):'T',(0,163,'x'):'T',(0,156,'z'):'1.0',(0,156,'w'):'1.0',(0,319,'x'):'65504.0',(1,322,'x'):'T',(1,322,'y'):'T'}.get((n,i,c))
        if k: return k
        if n==0 and i==78: return f'DepthZ.{c}'
        if n==1:
            if i in(88,89,90,91): return '1.0' if C.index(c)==i-88 else '0.0'
            if i==244: return f'(-Cam.{c})' if c!='w' else '0.0'
            if i==144: return '0.0'
            if i==145: return f'Fwd.{c}' if c!='w' else '0.0'
            if i==59: return '0.0'
            if i in(148,149): return '0.0' if c!='w' else '0.0'
            if i==294: return '0.0'
            if i==296: return {'x':'_ScreenParams.x','y':'_ScreenParams.y','z':'(1.0/_ScreenParams.x)','w':'(1.0/_ScreenParams.y)'}[c]
            if i==154: return {'x':'0.5','y':'-0.5','z':'0.5','w':'0.5'}[c]
        return '0.0'
    def line(s,l):
        l=re.sub(r' \[precise[^\]]*\]|\(structured_buffer, stride=\d+\)|\(mixed[^)]*\)','',l).strip('\x00 \t'); 
        if not l or l.startswith(('dcl','ps_','//')): return None
        op,_,a=l.partition(' '); op=re.sub(r'\([^)]*\)','',op); a=re.sub(r'^\((?:float|uint|int|texture)[^)]*\)+(?:\([^)]*\))*\s*','',a); sat=op.endswith('_sat'); op=op[:-4] if sat else op; op=op.replace('_indexable','').replace('_aoffimmi',''); A=split(a)
        if op=='ret': return 'return Done(o0);'
        if op in('if_nz','if_z'): return f"if ({s.src(A[0],[0],'u')[0]} {'!=' if op=='if_nz' else '=='} 0u) {{"
        if op=='else': return '} else {'
        if op in('endif','endloop'): return '}'
        if op=='loop': return '[loop] for (int guard = 0; guard < 256; guard++) {'
        if op=='break': return 'break;'
        if op in('breakc_nz','breakc_z'): return f"if ({s.src(A[0],[0],'u')[0]} {'!=' if op.endswith('nz') else '=='} 0u) break;"
        if op in('discard_nz','discard_z'): return f"if ({s.src(A[0],[0],'u')[0]} {'!=' if op=='discard_nz' else '=='} 0u) discard;"
        def dst(d,vals,u=False):
            if d=='null': return ''
            b,_,w=d.partition('.'); ks=[C.index(c) for c in w] if w else [0,1,2,3]
            if b.startswith('r'): s.maxr=max(s.maxr,int(b[1:]))
            v=[(f'saturate({x})' if sat else x) for x in vals]
            if b.startswith('o'): return f"{b}.{w or 'xyzw'} = float{len(ks)}({', '.join(('asfloat(%s)'%x if u else x) for x in v)});"
            return f"{b}.{w or 'xyzw'} = uint{len(ks)}({', '.join(x if u else 'asuint(%s)'%x for x in v)});"
        def K(d): w=d.partition('.')[2]; return [C.index(c) for c in w] if w else [0,1,2,3]
        F=lambda i,k:s.src(A[i],k); U=lambda i,k:s.src(A[i],k,'u')
        if op.startswith('sincos'):
            r=''
            k=K(A[0]) if A[0]!='null' else K(A[1]); 
            if A[0]!='null': r+=dst(A[0],[f'sin({x})' for x in F(2,K(A[0]))])
            if A[1]!='null': r+=dst(A[1],[f'cos({x})' for x in F(2,K(A[1]))])
            return r
        if op=='udiv':
            r=''
            if A[0]!='null': r+=dst(A[0],[f'({x} / max(1u,{y}))' for x,y in zip(U(2,K(A[0])),U(3,K(A[0])))],True)
            if A[1]!='null': r+=dst(A[1],[f'({x} % max(1u,{y}))' for x,y in zip(U(2,K(A[1])),U(3,K(A[1])))],True)
            return r
        k=K(A[0]); n=len(k)
        two={'add':'({0} + {1})','mul':'({0} * {1})','div':'({0} / {1})','min':'min({0}, {1})','max':'max({0}, {1})'}
        one={'mov':'{0}','frc':'frac({0})','sqrt':'sqrt({0})','rsq':'rsqrt({0})','log':'log2({0})','exp':'exp2({0})','rcp':'rcp({0})','round_ni':'floor({0})','round_pi':'ceil({0})','round_z':'trunc({0})','round_ne':'round({0})','deriv_rtx':'ddx({0})','deriv_rty':'ddy({0})','deriv_rtx_coarse':'ddx({0})','deriv_rty_coarse':'ddy({0})','deriv_rtx_fine':'ddx({0})','deriv_rty_fine':'ddy({0})'}
        if op=='mov' and not sat: return dst(A[0],U(1,k) if not A[1].startswith(('-','|')) else [f'asuint({x})' for x in F(1,k)],True)
        if op in two: return dst(A[0],[two[op].format(x,y) for x,y in zip(F(1,k),F(2,k))])
        if op in one: return dst(A[0],[one[op].format(x) for x in F(1,k)])
        if op=='mad': return dst(A[0],[f'({x} * {y} + {z})' for x,y,z in zip(F(1,k),F(2,k),F(3,k))])
        if op in('dp2','dp3','dp4'): c=list(range(int(op[2]))); e=' + '.join(f'{x} * {y}' for x,y in zip(F(1,c),F(2,c))); return dst(A[0],[f'({e})']*n)
        cmp={'lt':('<','f'),'ge':('>=','f'),'eq':('==','f'),'ne':('!=','f'),'ilt':('<','i'),'ige':('>=','i'),'ieq':('==','u'),'ine':('!=','u'),'ult':('<','u'),'uge':('>=','u')}
        if op in cmp:
            c,t=cmp[op]; X,Y=(F(1,k),F(2,k)) if t=='f' else (U(1,k),U(2,k)); w=(lambda x:f'asint({x})') if t=='i' else (lambda x:x); return dst(A[0],[f'({w(x)} {c} {w(y)} ? 0xffffffffu : 0u)' for x,y in zip(X,Y)],True)
        if op=='movc':
            f=sat or any(A[i].startswith(('-','|')) for i in(2,3)); q=U(1,k)
            return dst(A[0],[f'({c} != 0u ? {x} : {y})' for c,x,y in zip(q,F(2,k),F(3,k))]) if f else dst(A[0],[f'({c} != 0u ? {x} : {y})' for c,x,y in zip(q,U(2,k),U(3,k))],True)
        iu={'and':'({0} & {1})','or':'({0} | {1})','xor':'({0} ^ {1})','iadd':'({0} + {1})','ishl':'({0} << ({1} & 31u))','ushr':'({0} >> ({1} & 31u))','ishr':'asuint(asint({0}) >> ({1} & 31u))','imax':'asuint(max(asint({0}), asint({1})))','imin':'asuint(min(asint({0}), asint({1})))','umax':'max({0}, {1})','umin':'min({0}, {1})'}
        if op in iu: return dst(A[0],[iu[op].format(x,y) for x,y in zip(U(1,k),U(2,k))],True)
        if op=='imul': return dst(A[1],[f'({x} * {y})' for x,y in zip(U(2,K(A[1])),U(3,K(A[1])))],True)
        if op=='imad': return dst(A[0],[f'({x} * {y} + {z})' for x,y,z in zip(U(1,k),U(2,k),U(3,k))],True)
        cv={'itof':'float(asint({0}))','utof':'float({0})'}
        if op in cv: return dst(A[0],[cv[op].format(x) for x in U(1,k)])
        if op=='ftoi': return dst(A[0],[f'asuint(int({x}))' for x in F(1,k)],True)
        if op=='ftou': return dst(A[0],[f'uint(max(0.0, {x}))' for x in F(1,k)],True)
        if op in('not','ineg'): return dst(A[0],[('(~%s)' if op=='not' else '(0u-%s)')%x for x in U(1,k)],True)
        if op=='ubfe': return dst(A[0],[f'(({z} >> {y}) & ((1u << {x}) - 1u))' for x,y,z in zip(U(1,k),U(2,k),U(3,k))],True)
        if op=='swapc':
            k0=K(A[0]); a=s.src(A[3],k0); b_=s.src(A[4],k0); c=s.src(A[2],k0,'u'); t=f'w{s.nq}'; s.nq+=1; n0=len(k0)
            return f"float{n0} {t}a = float{n0}({', '.join(f'({q} != 0u ? {y} : {x})' for q,x,y in zip(c,a,b_))}), {t}b = float{n0}({', '.join(f'({q} != 0u ? {x} : {y})' for q,x,y in zip(c,a,b_))}); "+dst(A[0],[f'{t}a.{C[i]}' if n0>1 else f'{t}a' for i in range(n0)])+dst(A[1],[f'{t}b.{C[i]}' if n0>1 else f'{t}b' for i in range(n0)])
        if op=='f16tof32': return dst(A[0],[f'f16tof32({x})' for x in U(1,k)])
        if op=='f32tof16': return dst(A[0],[f'f32tof16({x})' for x in F(1,k)],True)
        if op=='bfi': return dst(A[0],[f'((({z} & ((1u << {x}) - 1u)) << {y}) | ({v} & ~(((1u << {x}) - 1u) << {y})))' for x,y,z,v in zip(U(1,k),U(2,k),U(3,k),U(4,k))],True)
        if op.startswith(('sample','ld','gather4','resinfo')):
            q=re.match(r't(\d+)\.?([xyzw]*)',A[2]); t=int(q[1]) if q else -1; w=q[2] if q and q[2] else 'xyzw'; kind=s.tex.get(t,'')
            if op.startswith('ld_structured') or not kind.startswith('texture2d') or kind!='texture2d': return dst(A[0],['0.0']*n)
            c=F(1,[0,1]); uv=f'float2({c[0]}, {c[1]})'; s.used.add(t)
            if op.startswith('ld'): i=U(1,[0,1]); e=f'S{t}L(float2({i[0]}, {i[1]}))'
            elif op=='sample_l': e=f'S{t}(float2({c[0]}, {c[1]}), {F(4,[0])[0]})'
            elif op=='sample_d': x=F(4,[0,1]); y=F(5,[0,1]); e=f'S{t}G({uv}, float2({x[0]}, {x[1]}), float2({y[0]}, {y[1]}))'
            else: e=f'S{t}A({uv})'
            tmp=f'q{s.nq}'; s.nq+=1; return f'float4 {tmp} = {e}; '+dst(A[0],[f'{tmp}.{w[i]}' for i in k])
        raise ValueError(op+' '+a)
    def body(s):
        s.used=set(); s.nq=0; L=[]; t=s.t[s.t.index('\nps_5_0'):]
        for l in t.split('\n'):
            m=re.search(r'cb1\[r\d+\.[xyzw] \+ (88|89|90)\]',l); pos=next((i for i,v in s.sig.items() if v[0][0]=='SV_Position'),None)
            if m and pos is not None: l=re.sub(r'\bv%d\.(xxxx|yyyy|zzzz)'%pos,lambda q:'v99.'+q[1],l)
            h=s.line(l)
            if h: L.append(h)
        return L
