"""gamemat.py : every material that needs the game's own shader -> Unity shaders (Station/Assets/Starforge/Shaders/Game), pictures, and Station/Data/gamemats.json"""
import sys,re,json,os,glob,hashlib,struct; sys.path.insert(0,'F:/ODMapKit/tools'); import dxport as d,dxasm,dxuv,uniform,reftex
import numpy as np; from PIL import Image; import io
Image.MAX_IMAGE_PIXELS=None
K='F:/ODMapKit/'; TX=K+'Station/Assets/Starforge/Textures/Game/'; SH=K+'Station/Assets/Starforge/Shaders/Game/'; X=K+'raw/shader/tex/'
M={}
for q in('raw/dp/materials.json','raw/vb/materials.json','raw/sc/materials.json','raw/materials.json','raw/mp/materials.json','raw/st/materials.json'): M.update(json.load(open(K+q,encoding='utf-8'))['materials'])
T=json.load(open(K+'raw/shader/targets.json'))
class VP(d.Port):
    """vertex shader part"""
    def __init__(s,t,m):
        s.m=m; s.t=t; s.tex={}; s.maxr=0; s.cbs=set(); s.mat=max(int(x) for x in re.findall(r'dcl_constantbuffer CB(\d)',t)); s.sig={}; s.shift=0; s.ins={}; s.prim={(int(a),'41') for a,b in re.findall(r'dcl_constantbuffer CB(\d)\[(\d+)\]',t) if 4<=int(b)<=43}
        for l in re.findall(r'\n// (\S+)\s+(\d+)\s+([xyzw ]{4})\s+(\d+)\s+(\S+)\s+(\S+)',t[t.index('Input signature'):t.index('Output signature')]): s.ins[int(l[3])]=(l[0],int(l[1]))
    def reg(s,b,c,ty):
        m=re.fullmatch(r'v(\d+)',b)
        if m:
            n,i=s.ins[int(m[1])]
            if n!='ATTRIBUTE': return '0.0' if ty=='f' else '0u'
            e={0:'P',1:'TG',2:'NM',3+s.shift:'UA',4+s.shift:'UB'}.get(i); e=f'{e}.{c}' if e and not(i==0 and c=='w') else '0.0'
            return e if ty=='f' else f'asuint({e})'
        return super().reg(b,c,ty)
    def cb(s,n,i,c):
        if n==s.mat: s.cbs.add(i); return f'_M{i}.{c}'
        if (i,c) in((322,'x'),(163,'z')): return 'T'
        if i in(2,3,4) and c!='w' and (n,'41') in s.prim: return f'Axis({i-2}).{c}'
        if c!='w':
            if i in(84,164,124,244): return f'(-Cam.{c})'
            if i in(122,240): return f'Cam.{c}'
        return '0.0'
    def line(s,l):
        l=re.sub(r' \[precise[^\]]*\]','',l).strip('\x00 \t')
        m=re.match(r'ld_indexable\(buffer\)\S* (\S+), (\S+), t\d+\.([xyzw]+)',l)
        if m:
            i=s.src(m[2],[0],'u')[0]; w=m[1].partition('.')[2]; s.maxr=max(s.maxr,int(re.match(r'r(\d+)',m[1])[1])); q=f'q{s.nq}'; s.nq+=1
            return f"float4 {q} = Row({i}); {m[1]} = uint{len(w)}({', '.join('asuint(%s.%s)'%(q,m[3]['xyzw'.index(c)]) for c in w)});"
        return super().line(l)
def pport_cb(s,n,i,c):
    r=d.Port._cb(s,n,i,c)
    if n==s.mat: return r
    if n==1:
        if i==240 and c!='w': return f'Cam.{c}'
        if i==312: return '1.0' if c=='w' else '0.0'
        if i==317 and c=='x': return '1.0'
        if i==340 and c!='w': return f'Sun.{c}'
        if i==154: return {'x':'0.5','y':'-0.5','z':'0.5','w':'0.5'}[c]
    return r
if not hasattr(d.Port,'_cb'): d.Port._cb=d.Port.cb; d.Port.cb=pport_cb
_reg=d.Port.reg
def preg(s,b,c,ty):
    m=re.fullmatch(r'v(\d+)',b)
    if m and int(m[1])!=99 and s.sig.get(int(m[1]),[('',0,'')])[0][0]=='SV_IsFrontFace': return 'Face' if ty=='u' else 'asfloat(Face)'
    return _reg(s,b,c,ty)
d.Port.reg=preg
def vertex(m,need):
    best=None
    for f in glob.glob(K+f'raw/shader/dx/{m}/v*.dxbc'):
        t=dxasm.dis(open(f,'rb').read())
        if '\nvs_5_0' not in t: continue
        a=t[t.index('Input signature'):t.index('Output signature')]; o=re.findall(r'\n// (\S+)\s+(\d+)\s+([xyzw ]{4})\s+(\d+)',t[t.index('Output signature'):t.index('\nvs_5_0')]); O={a_+n:int(r) for a_,n,_,r in o}
        if not need<=set(O) or not re.search(r'ATTRIBUTE\s+3',a): continue
        at={int(x) for x in re.findall(r'ATTRIBUTE\s+(\d+)',a)}; q=(not at<={0,1,2,3,4,13},len(t))   # the version for plain objects; the ones for animated characters keep their coordinates elsewhere
        if best is None or q<best[3]: best=(f,t,O,q)
    if not best: raise ValueError('no vertex shader for '+m)
    f,t,O,q=best; t=dxasm.exact(open(f,'rb').read()); odd=q[0]; want={O[n] for n in need}; L=[re.sub(r' \[precise[^\]]*\]','',l).strip('\0 \t') for l in t[t.index('\nvs_5_0'):].split('\n')[1:]]; nd=set(); keep=[]
    for l in reversed(L):
        if not l or l.startswith(('dcl','ret','//')): continue
        op,_,a=l.partition(' '); A=d.split(re.sub(r'^\((?:float|uint|int|texture)[^)]*\)+(?:\([^)]*\))*\s*','',a))
        if op in('if_nz','if_z','else','endif','loop','endloop','break','breakc_nz','breakc_z') or not A: continue
        n=2 if op in('udiv','swapc','sincos','imul') else 1; ds=A[:n]; hit=False
        for x in ds:
            b,_,w=x.partition('.')
            if re.fullmatch(r'o\d+',b) and int(b[1:]) in want: hit=True
            if b[0]=='r':
                c={(b,q) for q in(w or 'xyzw')}
                if c&nd: hit=True; nd-=c
        if hit:
            keep.append(l); mask=next((x.partition('.')[2] for x in ds if '.' in x),'xyzw')
            for x in A[n:]:
                for b,w in re.findall(r'(r\d+)\.([xyzw]+)',x):
                    w4=(w+w[-1]*4)[:4]; nd|={(b,q) for q in (set(w) if op.startswith(('dp','sample','ld')) or len(w)==1 else {w4['xyzw'.index(q)] for q in mask})}
    if odd: p=VP(t,m); return p,['o%d = float4(UA.xy, 0, 0);'%O[n] for n in sorted(need)],{n:O[n] for n in sorted(need)}   # drawn by the game as a flat widget
    p=VP(t,m); p.shift=0; p.nq=0; p.used=set(); B=[p.line(l) for l in keep[::-1]]; return p,B,{n:O[n] for n in sorted(need)}
def translate(m):
    f=d.pick(m); t=f[2]; p=d.Port(t,m); body=t[t.index('\nps_5_0'):]; cb=re.findall(r'dcl_constantbuffer CB(\d)\[(\d+)\]',body)
    if cb and int(cb[-1][0])==3 and cb[-1][1]!='39': p.mat=3
    opaque=dict(cb).get('2')=='119' or 'cb0[157]' in body; lit='cb0[157]' in body
    LN=[re.sub(r' \[precise[^\]]*\]|\(structured_buffer, stride=\d+\)|\(mixed[^)]*\)','',l).strip('\0 ') for l in body.split('\n')]
    if lit:
        c=next(i for i,l in enumerate(LN) if 'cb0[157]' in l); A=d.split(LN[c].partition(' ')[2]); A[1]=next(x for x in A[1:] if 'cb0' not in x); e=[i for i,l in enumerate(LN) if 'cb0[161]' in l][-1]; E=d.split(next(l for l in LN[e-1:e-4:-1] if l.startswith('max')).partition(' ')[2])[1]; op=next((d.split(l.partition(' ')[2])[1] for l in LN if l.startswith('mov o0.w, r')),None) if dict(cb).get('2')!='128' else None; LN=LN[:c]
    # which buffer holds the per-object data: the one read with a row number made from 43 x the object's number
    rows={}   # register and channel -> row number
    for l in LN:
        mt=re.match(r'(?:imad|umad)\S* (r\d+)\.([xyzw]+), [^,]+, l\(([^)]*)\), l\(([^)]*)\)',l)
        if mt and '43' in [x.strip() for x in mt[3].split(',')]:
            add_=[x.strip() for x in mt[4].split(',')]; rows[mt[1]]=''
            for c in mt[2]: rows[mt[1]+'.'+c]=add_['xyzw'.index(c)] if len(add_)>1 else add_[0]
    oslot=next((mo[2] for l in LN for mo in [re.match(r'ld_structured\S* \S+, (r\d+)\.[xyzw], l\(0\), t(\d+)\.',l)] if mo and mo[1] in rows),'14')
    p.used=set(); p.nq=0; out=[]; pos=next(i for i,v in p.sig.items() if v[0][0]=='SV_Position')
    for l in LN:
        if re.search(r'cb1\[r\d+\.[xyzw] \+ (88|89|90)\]',l): l=re.sub(r'\bv%d\.(xxxx|yyyy|zzzz)'%pos,r'v99.\1',l)
        m_=re.match(r'ld_structured\S* (\S+), (\S+), l\((\d+)\), t14\.([xyzw]+)',re.sub(r'\(mixed[^)]*\)','',l))
        up=oslot!='14' and re.match(r'ld_structured\S* (\S+), (\S+), l\(0\), t%s\.([xyzw]+)'%oslot,l)
        if up and lit and up[2].split('.')[0] in rows and rows[up[2]] =='7':   # the way the object calls up (which side of a hill is grass)
            w=up[1].partition('.')[2]; q=f'q{p.nq}'; p.nq+=1; out.append(f"float4 {q} = Obj(7); {up[1]} = uint{len(w)}({', '.join('asuint(%s.%s)'%(q,up[3]['xyzw'.index(c)]) for c in w)});"); continue
        if m_ and lit:   # this object's own size and turn
            w=m_[1].partition('.')[2]; q=f'q{p.nq}'; p.nq+=1; i=p.src(m_[2],[0],'u')[0]; out.append(f"float4 {q} = Obj({i}); {m_[1]} = uint{len(w)}({', '.join('asuint(%s.%s)'%(q,m_[4]['xyzw'.index(c)]) for c in w)});"); continue
        ms=re.match(r'(sample\w*)\((texturecube|texture2darray)\)\S* (\S+), (\S+), t(\d+)\.([xyzw]+)',l)
        if ms and not (ms[2]=='texture2darray' and 'uint' in l):
            n=int(ms[5]); w=ms[3].partition('.')[2]; u=p.src(ms[4],[0,1,2]); q=f'q{p.nq}'; p.nq+=1; p.used.add(n); p.maxr=max(p.maxr,int(re.match(r'r(\d+)',ms[3])[1])); out.append(f"float4 {q} = S{n}A(float3({', '.join(u)})); {ms[3]} = uint{len(w)}({', '.join('asuint(%s.%s)'%(q,ms[6]['xyzw'.index(c)]) for c in w)});"); continue
        h=p.line(l)
        if h: out.append(h)
    if lit: g=lambda a:', '.join(p.src(a,[0,1,2])); out.append(f'return Lit(i, saturate(float3({g(A[1])})), max(0.0, float3({g(E)})));' if not op else f'float4 lit = Lit(i, saturate(float3({g(A[1])})), max(0.0, float3({g(E)}))); return float4(lit.rgb, saturate({p.src(op,[3])[0]}));')
    need={f'{a}{n}' for v in p.sig.values() for a,n,_ in v if a=='TEXCOORD' and n<3}; vv=vertex(m,need) if need else (None,[],{})
    if vv[0]: p.cbs|=vv[0].cbs
    end='\n'.join(LN[-8:]); mode='litblend' if lit and op else 'lit' if lit else 'opaque' if opaque else 'add' if re.search(r'mov o0\.w, l\(0',end) else 'blend'
    kinds={n:p.tex[n] for n in sorted(p.used)}; depth=set()
    if not lit:
        for l in LN:
            q=re.match(r'sample_l_indexable\(texture2d\)\S* \S+, \S+, t(\d+)',l)
            if q: depth.add(int(q[1]))
    if not lit and 'cb0[78]' not in body: depth=set()
    return dict(p=p,out=out,vs=vv,mode=mode,kinds=kinds,depth=depth,mask='discard' in '\n'.join(LN))
def shader(name,r):
    p,out,(vp,vb,vo),mode=r['p'],r['out'],r['vs'],r['mode']; R=range(max(p.cbs,default=-1)+1); I=[]; O=[]
    for i,v in sorted(p.sig.items()):
        s,n,_=v[0]
        if s=='SV_IsFrontFace': continue
        e={'SV_Position':'float4(i.cs.xy, i.cs.z, Dist)'}.get(s) or ({10:'float4(i.tg, 0)',11:'float4(i.nm.xyz, i.nm.w)',9:'float4(i.ws - Cam, 0)',7:'float4(0, 0, 0, 1)',0:'i.u0',1:'i.u1',2:'i.u2'}.get(n,'(float4)0') if s=='TEXCOORD' else '(float4)0')
        I.append(f'float4 v{i} = {e};')
    tx=[]; pr=[]
    for t,k in r['kinds'].items():
        if t in r['depth']:
            tx.append(f'float4 S{t}(float2 u, float l) {{ float e = LinearEyeDepth(SampleSceneDepth(Screen), _ZBufferParams) * 100; return 1 / e; }}'); continue
        if k=='texturecube': pr.append(f'[NoScaleOffset] _S{t}("Picture {t}", Cube) = "black" {{}}'); tx.append(f'TEXTURECUBE(_S{t}); SAMPLER(sampler_S{t}); float4 S{t}A(float3 u) {{ return SAMPLE_TEXTURECUBE(_S{t}, sampler_S{t}, u); }}')
        elif k=='texture2darray': pr.append(f'[NoScaleOffset] _S{t}("Picture {t}", 2DArray) = "" {{}}'); tx.append(f'TEXTURE2D_ARRAY(_S{t}); SAMPLER(sampler_S{t}); float4 S{t}A(float3 u) {{ return SAMPLE_TEXTURE2D_ARRAY(_S{t}, sampler_S{t}, u.xy, u.z); }}')
        else: pr.append(f'[NoScaleOffset] _S{t}("Picture {t}", 2D) = "black" {{}}'); tx.append(f'TEXTURE2D(_S{t}); SAMPLER(sampler_S{t}); float4 S{t}A(float2 u) {{ return SAMPLE_TEXTURE2D(_S{t}, sampler_S{t}, float2(u.x, 1 - u.y)); }} float4 S{t}(float2 u, float l) {{ return SAMPLE_TEXTURE2D_LOD(_S{t}, sampler_S{t}, float2(u.x, 1 - u.y), l); }} float4 S{t}G(float2 u, float2 a, float2 b) {{ return SAMPLE_TEXTURE2D_GRAD(_S{t}, sampler_S{t}, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }}')
    vr=''.join(f' uint4 r{k} = 0;' for k in range(vp.maxr+1)) if vp else ''; vouts=''.join(f' float4 o{n} = 0;' for n in sorted(set(vo.values()))); nl='\n                '
    ends={'add':'c.rgb * (MixFogOff)','blend':'','opaque':''}
    done={'add':'float4 Done(V i, float4 c) { return float4(max(0, c.rgb) * Fog(i), 1); }','blend':'float4 Done(V i, float4 c) { return float4(MixFog(max(0, c.rgb), i.fog), saturate(c.a)); }','opaque':'float4 Done(V i, float4 c) { return float4(MixFog(max(0, c.rgb), i.fog), 1); }','lit':'#include "../GameLit.hlsl"','litblend':'#include "../GameLit.hlsl"'}[mode]
    solid=mode in('opaque','lit'); code=nl.join(out).replace('return Done(o0);','return Done(i, o0);'); 
    frag=f'''float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {{
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                {' '.join(I)} float4 v99 = float4(i.ws - Cam, 1), o0 = 0;{''.join(f' uint4 r{k} = 0;' for k in range(p.maxr+1))}
                {code}
            }}'''
    passes=f'''Pass
        {{
            Name "ForwardLit" Tags {{ "LightMode"="{'UniversalForward' if solid else 'UniversalForward'}" }} Cull [_Cull] ZWrite {'On' if solid else 'Off'} Blend {'One Zero' if solid else 'One One' if mode=='add' else 'SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha'}
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #pragma multi_compile_fog{"""
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP""" if mode in('lit','litblend') else ''}
            ENDHLSL
        }}'''
    if solid: passes+='''
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } Cull [_Cull] ColorMask R
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment z
            #pragma multi_compile_instancing
            float4 z(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target { f(i, face); return i.cs.z; }
            ENDHLSL
        }'''
    regs=''.join(f' float4 _M{k};' for k in R); pr=[f'_M{k}("Value {k}", Vector) = (0,0,0,0)' for k in R]+pr
    return f'''// {name}: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/{name}"
{{
    Properties
    {{
        {(chr(10)+'        ').join(pr)}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }}
    SubShader
    {{
        Tags {{ "RenderPipeline"="UniversalPipeline" "Queue"="{'AlphaTest' if solid and r['mask'] else 'Geometry' if solid else 'Transparent'}" "RenderType"="{'Opaque' if solid else 'Transparent'}" }}
        HLSLINCLUDE
        #pragma target 4.5
        #include "../GameCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
           {regs} float _Cull;
        CBUFFER_END
        {(chr(10)+'        ').join(tx)}
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {{
            {vr}{vouts}
            {(chr(10)+'            ').join(b for b in vb if b)}
            {' '.join(f'z.u{n[-1]} = o{q};' for n,q in vo.items())}
        }}
        #include "../GameVertex.hlsl"
        {done}
        {frag}
        ENDHLSL
        {passes}
    }}
}}
'''
def dds(raw,fmt,w,h):
    cc={'PF_DXT1':b'DXT1','PF_DXT5':b'DXT5','PF_BC5':b'ATI2'}[fmt]; H=struct.pack('<4s7I44x2I4s5I5I',b'DDS ',124,0x81007,h,w,len(raw),0,0,32,4,cc,0,0,0,0,0,0x1000,0,0,0,0); return Image.open(io.BytesIO(H+raw))
def picture(n,done={}):
    """one of the game's pictures as a file, with the game's own import settings"""
    if n in done: return done[n]
    J=json.load(open(X+'json/'+n+'.json',encoding='utf-8')) if os.path.exists(X+'json/'+n+'.json') else []; P=J[0].get('Properties',{}) if J else {}; s=dict(file=n+'.png',srgb=P.get('SRGB',True) is not False,cx='Clamp' in str(P.get('AddressX')),cy='Clamp' in str(P.get('AddressY')),near='Nearest' in str(P.get('Filter')),kind='2d'); done[n]=s
    if n.startswith(('TC_','TA_')) or n=='T_2DArray_TeamLogos': s['kind']='cube' if n.startswith('TC_') else 'array'; s['file']=n+'.bytes'; return s
    if os.path.exists(TX+n+'.png'): return s
    f=glob.glob(X+'raw/'+n+'.PF_*.raw')
    if n.startswith('CRT_'): im=Image.new('RGB',(8,8))   # live camera screens: there is no picture, the game films it
    elif not f: im=Image.open(next(g for r in('raw/A2','raw/st/A2','raw/Engine','raw/mp/A2','raw/sc/A2','raw/vb/A2','raw/dp/A2') for g in glob.glob(K+r+'/**/'+n+'.png',recursive=True)))
    else:
        fm,sz=re.search(r'\.(PF_\w+)\.(\d+x\d+)x1\.raw',f[0]).groups(); w,h=map(int,sz.split('x')); b=open(f[0],'rb').read()
        if fm=='PF_G8': a=np.zeros((h,w,3),'u1'); a[...,0]=np.frombuffer(b,'u1',w*h).reshape(h,w); im=Image.fromarray(a)
        elif fm=='PF_B8G8R8A8': im=Image.fromarray(np.frombuffer(b,'u1',w*h*4).reshape(h,w,4)[...,[2,1,0,3]])
        else:
            aw,ah=(w+3)//4*4,(h+3)//4*4; im=dds(b,fm,aw,ah).crop((0,0,w,h))
    im.save(TX+n+'.png'); return s
def big(n):
    os.makedirs(K+'Station/Data/pics',exist_ok=True); o=K+'Station/Data/pics/'+n+'.bytes'
    if os.path.exists(o): return
    if n=='T_2DArray_TeamLogos': b=open(K+'raw/ui/T_2DArray_TeamLogos.uasset','rb').read(); open(o,'wb').write(struct.pack('<4i',1,1024,1024,20)+b[496:496+20971520]); return
    if n=='TC_Skybox_Nebula': open(o,'wb').write(struct.pack('<4i',2,1024,1024,6)+open(X+'raw/TC_Skybox_Nebula.PF_BC6H.1024x1024x1.raw','rb').read()); return
    f=glob.glob(X+'raw/'+n+'.PF_*.raw')
    if f and n not in('TC_SmallRoom_01d',):
        fm,w,h,z=re.search(r'\.(PF_\w+)\.(\d+)x(\d+)x(\d+)\.raw',f[0]).groups(); b=open(f[0],'rb').read(); w,h=int(w),int(h); per=w*h//2 if fm=='PF_DXT1' else w*h*8 if fm=='PF_FloatRGBA' else w*h*4 if fm=='PF_B8G8R8A8' else w*h; z=len(b)//per; code={'PF_DXT5':1,'PF_BC6H':2,'PF_DXT1':4,'PF_FloatRGBA':3,'PF_B8G8R8A8':5}[fm]; assert w==h; open(o,'wb').write(struct.pack('<4i',code,w,h,z)+b); print(n,fm,w,z); return
    f,S,D={'TC_SB_March26_LDR02':('big/March26.bin',2048,512),'TC_SB_August_06_low':('big/August.bin',1024,512),'TC_SmallRoom_01d':('tex/raw/TC_SmallRoom_01d.PF_FloatRGBA.256x256x1.raw',256,256)}[n]; b=open(K+'raw/shader/'+f,'rb').read(); N=S*S*48; at=0
    if len(b)>N: at=next(k for k in range(len(b)-N,-1,-1) if np.frombuffer(b,'<f2',S*4,k).reshape(-1,4)[:,3].min()==1 and np.frombuffer(b,'<f2',S*4,k).reshape(-1,4)[:,3].max()==1)
    a=np.frombuffer(b,'<f2',N//2,at).reshape(6,S,S,4); q=S//D; r=np.stack([a[k].astype('f4').reshape(D,q,D,q,4).mean((1,3)) for k in range(6)]); print(n,'data at',at,'max',r.max(),'mean',r[...,:3].mean((0,1,2))); open(o,'wb').write(struct.pack('<4i',3,D,D,6)+np.minimum(r,65000).astype('<f2').tobytes())
def params(chain):
    v={}; t={}; b={}
    for c in reversed(chain):
        P=M[c]['Properties']
        for q in P.get('ScalarParameterValues',[]): v[q['ParameterInfo']['Name']]=float(q['ParameterValue'])
        for q in P.get('VectorParameterValues',[]): w=q['ParameterValue']; v[q['ParameterInfo']['Name']]=[w['R'],w['G'],w['B'],w['A']]
        for q in P.get('TextureParameterValues',[]):
            if q['ParameterValue']: t[q['ParameterInfo']['Name']]=q['ParameterValue']['ObjectPath'].split('/')[-1].split('.')[0]
        if 'TwoSided' in P: b['two']=P['TwoSided']
        o=P.get('BasePropertyOverrides',{})
        if o.get('bOverride_TwoSided'): b['two']=o.get('TwoSided',False)
    return v,t,b
import functools
own_=lambda t: next((x.split('/')[-1].split('.')[0] for x,s in zip(t['chain'],t['static']) if s),t['base'])
@functools.lru_cache(3)
def tr(own): return translate(own)
def work(t):
    """everything about one material that needs no files written; runs in a helper process"""
    own=own_(t)
    try:
        r=tr(own); key=hashlib.md5(('\n'.join(r['out'])+'\n'.join(x or '' for x in r['vs'][1])+r['mode']+str(r['kinds'])).encode()).hexdigest(); v,tp,b=params(t['chain']); u=uniform.load(own,v); ref=reftex.refs(t['base']) or ([None,None,None,'Good64x64TilingNoiseHighFreq'] if t['base']=='M_GlassCheapDithered' else []); sl=[(n,(tp.get(n) if n in tp else None) or (ref[i] if i<len(ref) else None)) for n,i,_ in u['tex']]
        sl=[(n,'TC_SB_March26_LDR02' if x and x[0]=='?' else x) for n,x in sl]; kd=lambda x:'cube' if (x or '').startswith('TC_') else 'array' if (x or '').startswith(('T_2DArray','TA_')) else '2d'
        if sum(kd(x[1])=='2d' for x in sl)>sum(k=='texture2d' and n not in r['depth'] for n,k in r['kinds'].items()): sl=[x for x in sl if x[0]!='MaterialInstanceDataTexture']   # the per-player table is listed but not bound in this version: counting it moved every later picture one place along
        if not sl and any(k=='texture2d' for k in r['kinds'].values()): sl=[(None,next(iter(tp.values()),ref[0] if ref else None))]
        tex=[]; warn=[]
        for want,kind in(('texture2d','2d'),('texturecube','cube'),('texture2darray','array')):
            rg=[n for n,k in r['kinds'].items() if k==want and n not in r['depth']]; ss=[x for x in sl if kd(x[1])==kind]
            if len(ss)<len(rg): warn.append(f'{kind}: {len(rg)} wanted {rg}, {ss}')
            for n,(q,x) in zip(rg,ss):
                if x: tex.append((n,x))
                else: warn.append(f'no picture for {q}')
        tb=[i for i,w in r['p'].sig.items() if w[0][0]=='TEXCOORD' and w[0][1] in(10,11)]; tan=bool(tb) and bool(re.search('|'.join(r'\bv%d\.'%i for i in tb),'\n'.join(r['out']))); n=max(r['p'].cbs,default=-1)+1; g=[float(x) for x in u['regs']]+[0.]*64; q=[x for x in u['params'] if x[0]=='?']; miss=[x for x in v if x not in u['params']]
        return dict(t=t,own=own,key=key,text=shader(own,r),regs=[round(x,7) if x==x and abs(x)<1e30 else 0. for x in g[:4*n]],tex=tex,warn=warn,two=b.get('two'),mode=r['mode'],tangent=tan,depth=bool(r['depth']))
    except Exception as e: return dict(t=t,own=own,err=f'{type(e).__name__} {e}')
def main():
    from multiprocessing import Pool; import collections
    os.makedirs(TX,exist_ok=True); os.makedirs(SH,exist_ok=True); S={}; mats=[]; pics={}; bad=[]; only=sys.argv[1] if len(sys.argv)>1 else None; L=sorted(T,key=own_)
    if only: L=[t for t in L if only in t['name']]
    with Pool(4) as pool: R=pool.map(work,L,chunksize=4)
    if only:
        for r in R: print({k:v for k,v in r.items() if k not in('t','text')})
        return
    for r in R:
        n=r['t']['name']
        if n=='MI_TowBot_1a' and 'tex' in r: r['tex']=[(13,'T_TowBot_E'),(14,'T_A2RobotC_EyesBlink'),(15,'T_TowBot_BC')]   # its picture list also names a per-player data texture that this version does not bind
        if 'err' in r: bad.append(f"{n} ({r['own']}, base {r['t']['base']}, used {r['t']['use']}) {r['err']}"); continue
        if r['own']=='MM_BatchedGlyphMesh' and '_Glyph(' not in r['text']:   # which symbol: the game hands it over per beacon (QuestAssets)
            x=r['text']; assert x.count('r6.z = uint1((0u));')==1 and x.count('CBUFFER_END')==1; r['text']=x.replace('r6.z = uint1((0u));','r6.z = uint1(asuint(_Glyph));').replace('CBUFFER_END','float _Glyph; CBUFFER_END').replace('    Properties\n    {\n','    Properties\n    {\n        _Glyph("Which symbol", Float) = 0\n',1)
        if r['own']=='MI_SIM_Trim_Holo_01_CSM' and '_Fade(' not in r['text']:   # Scraprun's traps dissolve with this one (Fade Amount against the game's dissolve noise)
            x=r['text']; assert x.count('return Done(i, o0);')==1; r['text']=x.replace('return Done(i, o0);','clip(_Fade >= 1 ? 1 : _Fade - S7A(i.u0.xy).r * .98 - .01); return Done(i, o0);').replace('CBUFFER_END','float _Fade; CBUFFER_END').replace('    Properties\n    {\n','    Properties\n    {\n        _Fade("Fade Amount", Range(0, 1)) = 1\n',1)
        if r['own']=='MM_Reflective_ORM' and '/*metal*/' not in r['text']:   # polished metal is lit by what it mirrors; the game scales its reflections by the baked light, so the metal's share of the colour takes that light
            x=r['text']; b='return Lit(i, saturate(float3(asfloat(r8.x), asfloat(r8.y), asfloat(r8.z)))'; assert x.count(b)==1; r['text']=x.replace(b,'return Lit(i, saturate(float3(asfloat(r8.x) + asfloat(r10.x), asfloat(r8.y) + asfloat(r10.y), asfloat(r8.z) + asfloat(r10.z)) /*metal*/)')
        if r['key'] not in S: S[r['key']]=r['own']; open(SH+r['own']+'.shader','w',encoding='utf-8',newline='\n').write(r['text'])
        tex=[]; bad+=[n+' '+w for w in r['warn']]
        for k,x in r['tex']:
            try: pics[x]=picture(x)
            except Exception as e: bad.append(f'{n} picture {x} {type(e).__name__}'); pics.pop(x,None); continue
            if pics[x]['kind']!='2d': big(x)
            tex.append(dict(slot=f'_S{k}',tex=x))
        mats.append(dict(name=n,shader='Station/Game/'+S[r['key']],regs=r['regs'],tex=tex,cull=0 if r['two'] else 2,mode=r['mode'],tangent=r['tangent']))
    for f in glob.glob(SH+'*.shader'):
        if os.path.basename(f)[:-7] not in S.values(): os.remove(f); os.path.exists(f+'.meta') and os.remove(f+'.meta')
    json.dump(dict(materials=mats,textures=[dict(name=k,**v) for k,v in pics.items()]),open(K+'Station/Data/gamemats.json','w'),indent=0); print(len(mats),'materials',len(S),'shaders',len(pics),'pictures'); print('\n'.join(bad)); print(collections.Counter(m['mode'] for m in mats),'depth',sorted({r['own'] for r in R if r.get('depth')}))
if __name__=='__main__': main()
