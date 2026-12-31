"""reftex.py : the ordered list of pictures a material's compiled shader refers to (its ReferencedTextures), read from the .uasset"""
import struct,os
R='F:/ODMapKit/raw/shader/mat/'; IMP={}
for l in open('F:/ODMapKit/raw/shader/imports.txt',encoding='utf-8',errors='replace'):
    if '|' in l: a=l.rstrip('\n').split('|'); IMP[a[0].strip()]=a[1:]
# Two materials whose list is stored another way: taken from their load list (same order), with the one empty entry that makes BaseColor, Emissive Mask, Emissive Panner Mask and Dissolve Noise land on the right pictures.
FIX={'MM_SIM':['DefaultDiffuse','DebugNumberStrip','DebugNumberPeriod','Good64x64TilingNoiseHighFreq',None,'TC_SB_March26_LDR02','T_Pattern_Tech_D','T_Trim_Mech_03','T_ColorSwatch_TKB','T_SIM_Trim_01_Packed','TrianglePattern_StrangeTriangleTile_04','T_SIM_DotTile_03','T_SIM_Pattern_02a','T_Dot_Triangle_01','T_Trim_Mech_03_E','TC_SIM_Zero'],'MM_DesignBlockOut':'DefaultDiffuse T_Grid_Construction T_Grid ComingSoonTest T_Default_BaseColor T_Default_Normal'.split(),'MM_Environment':[x if x!='-' else None for x in 'DefaultDiffuse DebugNumberStrip DebugNumberPeriod T_MacroVariation T_MacroVariation BlendFunc_DefBase BlendFunc_DefBlend T_ArenaFloorA_ALB T_AnotherAxiom_Mask T_AnotherAxiom_Color T_Default_BaseColor T_Default_Normal - T_Grid_Construction T_DetailTextureTest_02 T_AnotherAxiom_Grid T_Pattern_Tech_D T_Trim_Mech_03 T_ColorSwatch_TKB T_Trim_Mech_03_BEMT T_PKR_DecalMaskA T_TilingNoise T_AnotherAxiom_Grayscale T_panner01a Good64x64TilingNoiseHighFreq flipbook T_TeamLogos'.split()]}
def refs(m):
    if m in FIX: return FIX[m]
    b=open(R+m+'.uasset','rb').read(); I=IMP.get(m,[]); T={-(i+1):x.split(':',1)[1].split('@')[0] for i,x in enumerate(I) if x.split(':')[0].startswith(('Texture','Media'))}; best=None
    for p in range(len(b)-8):
        n=struct.unpack_from('<i',b,p)[0]
        if not 0<n<48 or p+4+4*n>len(b): continue
        v=struct.unpack_from('<%di'%n,b,p+4)
        if len(set(T)&set(v))>=max(1,.55*len(T)) and all(-len(I)-6<=x<=0 for x in v) and v[0]<0 and sum(x not in T and x<0 for x in v)<=2 and (best is None or (len(set(T)&set(v)),-n)>(len(set(T)&set(best)),-len(best))): best=v
    return [(T.get(x) or ('?%d'%-x if x else None)) for x in best] if best and T else []
if __name__=='__main__':
    import json,sys; sys.path.insert(0,'F:/ODMapKit/tools'); import uniform
    T=json.load(open('F:/ODMapKit/raw/shader/targets.json')); own=[]
    for t in T:
        o=next((x.split('/')[-1].split('.')[0] for x,s in zip(t['chain'],t['static']) if s),t['base'])
        for q in(o,t['base']):
            if q not in own: own.append(q)
    for o in sorted(own):
        try: s=[(n,i) for n,i,_ in uniform.load(o)['tex']]
        except ValueError as e: s=str(e)
        print(o,refs(o),'|',s)
