import sys,json; sys.path.insert(0,'F:/ODMapKit/tools'); import dxport as d,os
bad=0
for l in open('F:/ODMapKit/tools/ODShader/list.txt'):
    m=l.strip().split('/')[-1][:-7]; r=d.pick(m); P=next((x['Properties'] for x in json.load(open(f'F:/ODMapKit/raw/shader/json/{m}.json',encoding='utf-8')) if x['Type']=='Material'),{})
    if not r: print(m,'no base pass'); continue
    try: p=d.Port(r[2],m); b=p.body(); print(m,'lines',len(b),{i:'+'.join(f'{a}{n}'.replace('TEXCOORD','T') for a,n,_ in v) for i,v in p.sig.items()},'tex',sorted(p.used),'cb',len(p.cbs),P.get('BlendMode','')[18:],P.get('ShadingModel','')[27:] or 'LIT','cuv',P.get('NumCustomizedUVs',0),'2S' if P.get('TwoSided') else '')
    except Exception as e: bad+=1; print(m,'FAILED',type(e).__name__,str(e)[:140])
print('failed',bad)
