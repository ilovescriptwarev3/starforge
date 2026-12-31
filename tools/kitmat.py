"""One set of material rules for both Unity projects, driven by the switches stored in the game's own materials (raw/switches.json)."""
import json,os,re,collections
from PIL import Image
import numpy as np
R='F:/ODMapKit/raw/'; SW={k.lower():v for k,v in json.load(open(R+'switches.json')).items()}
HLOD=json.load(open(R+'hlod/hlod.json')) if os.path.exists(R+'hlod/hlod.json') else {}
PLACEHOLDER=re.compile(r'T_AnotherAxiom_(Grayscale|Mask)|/T_(Black|White|Gray)(_|\.|$)|DefaultTexture|T_Default',re.I)
class Materials:
    def __init__(s,sources,out,known=None):
        """sources: folders under raw/ holding materials.json (first wins); known: {source path: name} to keep existing names"""
        s.src=sources; s.out=out; s.M={}; s.known=known or {}
        for q in reversed(sources): s.M.update({k:v for k,v in json.load(open(R+q+'materials.json',encoding='utf-8'))['materials'].items() if v})
        s.low={k.lower():k for k in s.M}; s.tex={}; s.names={}; s.kit=[]; s.use=collections.Counter(v.split('__')[0] for v in s.known.values()); s.why=collections.Counter(); s.paint={}
    def rel(s,g): g=g.rsplit('.',1)[0]; return re.sub(r'^/Engine/','Engine/Content/',re.sub(r'^/Game/','A2/Content/',g)).lstrip('/')
    def find(s,g,ext='.png'):
        for r in s.src:
            f=R+r+s.rel(g)+ext
            if os.path.exists(f): return f
    def key(s,p): return s.low.get((p.rsplit('.',1)[0]+'.0').lower()) if p else None
    def chain(s,k):
        r=[]
        while k and len(r)<12: r.append((k,s.M[k]['Properties'])); k=s.key((r[-1][1].get('Parent') or {}).get('ObjectPath'))
        return r
    def add(s,g,part=None):
        """copies a texture (or one channel of a packed one, as a normal picture) and returns its file name"""
        f=s.find(g) if g else None
        if not f or PLACEHOLDER.search(g): return ''
        k=(f,part)
        if k not in s.tex:
            n=os.path.basename(f) if not part else os.path.basename(f)[:-4]+'_'+part+'.png'
            if n in s.tex.values(): n=re.sub(r'[/\\]','_',f[len(R):-4])+('_'+part if part else '')+'.png'
            s.tex[k]=n; o=s.out+'Textures/'+n
            if not os.path.exists(o):
                if not part: open(o,'wb').write(open(f,'rb').read())
                else:
                    a=np.asarray(Image.open(f).convert('RGBA'))[...,'RGBA'.index(dict(Base='A',Mask='B')[part])].astype('f4')/255
                    if part=='Base': a=np.where(a<=.0031308,a*12.92,1.055*np.maximum(a,1e-6)**(1/2.4)-.055)   # packed channels are linear
                    Image.fromarray((a*255+.5).astype('u1')).convert('RGB').save(o)
        return s.tex[k]
    def far(s,p):
        """far-away copies: one baked picture each, kept inside the same game file"""
        if p in s.names: return s.names[p]
        f=R+'hlod/'+HLOD[p].get('BaseColorTexture','?').replace('.dds','.png'); b=''
        if os.path.exists(f):
            b=os.path.basename(f); s.tex[(f,None)]=b
            if not os.path.exists(s.out+'Textures/'+b): Image.open(f).save(s.out+'Textures/'+b)
        u='FAR_'+re.sub(r'\W+','_',p.split('/')[-1]); s.names[p]=u; s.why['far copies']+=1
        s.kit.append(dict(name=u,baseMap=b,swatch='',mask='',emission='',tint=[1,1,1],glow=[0,0,0],glass=False,tile=[1,1],glowSwatch=False,source=p)); return u
    def get(s,p):
        if p in HLOD: return s.far(p)
        k=s.key(p)
        if not k: return ''
        if k in s.names: return s.names[k]
        c=s.chain(k); T,S,V,X={},{},{},{}
        for q,P in reversed(c):
            for x in P.get('TextureParameterValues',[]): T[x['ParameterInfo']['Name'].strip()]=(x['ParameterValue'] or {}).get('ObjectPath')
            for x in P.get('ScalarParameterValues',[]): S[x['ParameterInfo']['Name'].strip()]=x['ParameterValue']
            for x in P.get('VectorParameterValues',[]): V[x['ParameterInfo']['Name'].strip()]=x['ParameterValue']
            X.update(SW.get(q.lower(),{}))
        n=k.split('/')[-1].split('.')[0]; base=c[-1][0].split('/')[-1].split('.')[0]; one=dict(R=1,G=1,B=1)
        if k in s.known: u=s.known[k]
        else: s.use[n]+=1; u=n if s.use[n]==1 else f'{n}__{s.use[n]}'
        s.names[k]=u; ok=lambda q: T.get(q) and s.find(T[q]) and not PLACEHOLDER.search(T[q]); env=base=='MM_Environment'; tile=[1,1]; es=False
        order=('BaseColor','Base Texture','Base Color','Diffuse','Albedo','Texture','Surface Layer')
        bk=next((q for q in order if ok(q)),None) or next((q for q in T if re.search('base|color|diff|albedo',q,re.I) and not re.search('Swatch|Detail|Mask',q) and ok(q)),None) or next((q for q in T if re.search('image|poster|ad|screen|sign|sprite|main',q,re.I) and ok(q)),None)
        if env:
            if X.get('Use Packed as BaseColor') and ok('PackedTexture'): b=s.add(T['PackedTexture'],'Base'); packed=True; s.why['base from packed texture']+=1
            else: b=s.add(T[bk]) if bk else ''; packed=False
            sw=s.add(T.get('ColorSwatch')) if X.get('Use ColorSwatch Workflow') else ''
            mk=(s.add(T['PackedTexture'],'Mask') if packed else s.add(T.get('RGBA Mask'))) if sw and X.get('Use Masked ColorSwatch') else ''
            t=(V.get('Color Tint') or one) if X.get('Use Color Tint') else one
            e=s.add(T.get('Emissive Mask')) if X.get('Use Emissive') else ''
            if T.get('Emissive Mask') and not X.get('Use Emissive'): s.why['glow switched off']+=1
            es=bool(e and sw and X.get('Use ColorSwatch as Emissive Color')); uv=V.get('UV.A Controls')
            if uv and uv['R']>0 and uv['G']>0: tile=[uv['R'],uv['G']]
            ec=V.get('Emissive Color') or one; st=min(3,S.get('Emissive Strength',1)) if e else 0; glass=bool(re.search('glass',n,re.I)) or X.get('Use Opacity',False)
        else:
            b=s.add(T[bk]) if bk else ''; sw=s.add(T.get('ColorSwatch')) if X.get('Use ColorSwatch Workflow',True) else ''; mk=''; e=''; st=0; ec=one
            t=V.get('Color Tint') or V.get('Tint Surface') or V.get('Surface Color') or (None if b else V.get('Color') or V.get('ColorA') or V.get('Base Color') or V.get('Tint')) or one
            if X.get('Use Color Tint') is False: t=one
            bl=[P.get('BlendMode') for _,P in c]; glass=bool(re.search('glass',n,re.I)) or any(x in('EBlendMode::BLEND_Translucent','EBlendMode::BLEND_Additive') for x in bl)
            if not b and not sw:
                cv=[V[q] for q in V if max(V[q].get(z,0) for z in 'RGB')>.02 and not re.search('UV|Control|Offset|Param$|Axis',q)]
                if cv and t is one: t=cv[0]
                mx=max(1,max(t[z] for z in 'RGB')); t={z:t[z]/mx for z in 'RGB'}
                if re.search('VFX|Holo|Forcefield|DoorFade|Projector|Fade|Arrows|Pulse|Beam|ProgressBar|SpineJuice|Panning',n+base,re.I): glass=True
                if re.search('Emissive|_E_|Light|Flash|VFX|Holo|Crystal|Spine',n,re.I): ec=t; st=.8 if glass else 1.5
        if base=='MM_VertexPaint':   # terrain: the lowest paint layer, with rock colour where it is steep
            s.paint[u]=[[V.get(q,one)[z] for z in 'RGB'] for q in('Lowest Layer Color','Angle Color')]; s.why['terrain colours']+=1; t=one
        x=dict(); C=lambda q,d=one: [max(0,(V.get(q) or d)[z]) for z in 'RGB']; F=lambda q,d=0.: float(S.get(q,d))
        if env and X.get('Use Detail BaseColor') and ok('Detail BaseColor'): x.update(detail=s.add(T['Detail BaseColor']),detailTile=F('Detail Tiling',1) or 1,detailAmount=min(1,F('Detail Intensity',.25)))
        if base=='MM_Arena_01' and ok('RGBA Mask') and X.get('Use Color Masking',True): x.update(team=s.add(T['RGBA Mask']),teamBase=C('Base'),teamHome=C('Home'),teamAway=C('Away')); s.why['team colours']+=1
        fx=None   # effects: two moving pictures, a colour, an edge glow
        def E(a='',bb='',color=one,opacity=.3,tileA=(1,1),tileB=(1,1),speedA=(0,0),speedB=(0,0),edge=.5,solid=False,dark=(0,0,0),power=1.): return dict(texA=s.add(T.get(a)) if a else '',texB=s.add(T.get(bb)) if bb else '',color=[min(8,c*power) for c in (color if isinstance(color,list) else [color[z] for z in 'RGB'])],opacity=opacity,tileA=list(tileA),tileB=list(tileB),speedA=list(speedA),speedB=list(speedB),edge=edge,solid=solid,dark=list(dark))
        if base.startswith('MM_ForcefieldEdge'): fx=E('Noise','Noise2',C('Color'),.45,speedA=(F('Speed X1',.05),F('Speed Y1')),speedB=(F('Speed X2',-.03),F('Speed Y2',.02)),power=1.5)
        elif base.startswith('MM_GlassFade'): fx=E('Mask','',C('Color'),max(.06,min(.5,F('OpacityMul',.1)*3)),(F('U Tiling',1),F('V Tiling',1)),edge=.2)
        elif base=='MM_VFX_HologramProjector01a': fx=E('Mask','',C('Emissive Color'),.16,edge=.8,power=1.5)
        elif base=='MM__VFX_ThrusterBig01a': fx=E(color=C('Emissive Color'),opacity=.55,speedA=(0,2),edge=1.,power=3); fx['noise']=True
        elif base=='MM_VFX_WallBounceDissolve01a': fx=E(color=C('Crossfade 1 Color'),opacity=.10,edge=.5); fx['noise']=True
        elif base=='MM_VFX_Spotlight01a': fx=E(color=C('EmissiveColor'),opacity=.07,edge=0)
        elif base=='MM_VFX_Nebula01a': fx=E(color=C('Paramb',one),opacity=.012,edge=0,power=1)
        elif base=='MM_CentralColumnIllumination': fx=E('Detail Color A','Emissive Mask 3',C('Emissive Fresnel Color'),1,(1,1),(.5,.5),(0,-.05),(0,-.1),.4,True,C('Emissive Color'),2.)
        elif base.startswith('MM_Parallax_CrystalEdge'): T.update({q:T.get(q) or '/Game/A2/Enviro/Sets/Parkour/Structures/Crystal/T_Parallax_Crystal01a.0' for q in('Base Texture','Detail Texture')}); fx=E('Base Texture','Detail Texture',C('Tint Surface'),1,(F('Texture X',.5),F('Texture Y',.5)),(1,1),edge=.8,solid=True,dark=C('Tint Depth'),power=1.4)
        elif base=='M_FlowTest':
            if T.get('Graffiti BC'): fx=E('Graffiti BC','',one,1,edge=0,solid=False); fx['cut']=s.add(T.get('Graffiti Mask'))
            else: fx=E('Mask 1','',C('Color1'),1,(2,2),speedA=(.02,.01),edge=.3,solid=True,dark=[c*.25 for c in C('Color2',V.get('Color1') or one)],power=2.)
        elif base=='MM_EntranceScreensTint01a': fx=E('Dissolve Noise Texture','',C('Team Color B',V.get('Team Banner Color') or one),1,(2,2),speedA=(.02,.02),edge=.3,solid=True,dark=C('Team Color A',dict(R=.02,G=.02,B=.03)),power=1.3)
        elif base=='MM_VFX_CelebrationBillboard01': T['_pat']='/Game/Developers/MitchelClayton/LookDev_Materials/Textures/TrianglePattern_StrangeTriangleTile_04.0'; fx=E('_pat','',C('a'),1,(2,2),edge=.15,solid=True,dark=[c*.45 for c in C('a')],power=.9,speedA=(.02,0))
        elif not b and re.search('Glass',base+n): fx=E(color=dict(R=.6,G=.75,B=1),opacity=.05,edge=.5)
        elif not env and not b and not sw and glass: fx=E(color=t,opacity=.22,speedA=(0,.1),edge=.7,power=1.4); fx['noise']=True
        if fx: s.why['effects']+=1; x['fx']=fx
        s.kit.append(dict(x,name=u,glowThird=bool(env and X.get('Use UV.C for Emissive Mask')),glowUV=[V.get('UV.C Controls',dict(R=1,G=1,B=0,A=0))[q] for q in 'RGBA'],baseMap=b,swatch=sw,mask=mk,emission=e,tint=[min(1,max(0,t[q])) for q in 'RGB'],glow=[max(0,ec[q])*st for q in 'RGB'],glass=bool(glass),tile=tile,glowSwatch=es,source=k)); return u
