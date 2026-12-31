"""bpview.py <blueprint> [props|code|all] [filter] : readable view of raw/bp/<blueprint>.json"""
import json,sys,re
d=json.load(open('F:/ODMapKit/raw/bp/'+sys.argv[1]+'.json',encoding='utf-8')); mode=sys.argv[2] if len(sys.argv)>2 else 'all'; flt=re.compile(sys.argv[3],re.I) if len(sys.argv)>3 else None
SK={'ObjectFlags','Class','UberGraphFrame','BodyInstance','bVisualizeComponent','CreationMethod','VariableGuid','LODSettings','ExpressionGUID','PersistentGuid','OverrideMaterials','bReplicates'}
def s(v,n=300):
    if isinstance(v,dict):
        if 'ObjectName' in v: return v['ObjectName'].split("'")[1].split('.')[-1] if "'" in v['ObjectName'] else v['ObjectName']
        if v and set(v)<=set('XYZW') and all(isinstance(q,(int,float)) for q in v.values()): return '('+','.join('%g'%v[k] for k in v)+')'
        if 'Pitch' in v: return 'rot(%g,%g,%g)'%(v['Pitch'],v['Yaw'],v['Roll'])
        return '{'+' '.join(f'{k}={s(q)}' for k,q in v.items() if k not in SK)[:n]+'}'
    if isinstance(v,list): return '['+', '.join(s(q) for q in v)[:n]+']'
    return str(v)
def nm(p):
    if not isinstance(p,dict): return str(p)
    if 'Property' in p and isinstance(p['Property'],dict): return p['Property'].get('Name','?')
    if 'Owner' in p and 'Name' in p: return p['Name']
    p=p.get('Variable',p); p=p.get('New',p) if isinstance(p,dict) else p; q=(p.get('Path') or p.get('path')) if isinstance(p,dict) else None
    if q: return '.'.join(x if isinstance(x,str) else s(x) for x in q)
    return s(p)
def e(x,z=0):
    if not isinstance(x,dict): return str(x)
    i=x.get('Inst') or x.get('Token') or x.get('$type') or '?'; i=i.replace('EX_','')
    a=[e(q) for q in x.get('Parameters',x.get('Params',[])) or []]
    if 'Function' in i or 'CallMath' in i: f=x.get('Function') or x.get('VirtualFunctionName') or x.get('StackNode'); return (s(f) if isinstance(f,dict) else str(f)).split(':')[-1]+'('+', '.join(a)+')'
    if i=='LetValueOnPersistentFrame': return nm(x['DestinationProperty'])+' = '+e(x['AssignmentExpression'])
    if i.startswith('Let'): return e(x.get('Variable') if isinstance(x.get('Variable'),dict) and ('Inst' in x['Variable'] or 'Token' in x['Variable']) else x.get('VariableExpression') or x.get('Assignment') or x.get('Variable'))+' = '+e(x.get('Expression') or x.get('AssignmentExpression'))
    if 'Variable' in i: return nm(x.get('Variable') or x)
    if 'Context' in i: return e(x.get('ObjectExpression') or x.get('Object'))+'.'+e(x.get('ContextExpression') or x.get('Expression'))
    if 'JumpIfNot' in i: return 'if not '+e(x.get('BooleanExpression') or x.get('Condition'))+' goto '+str(x.get('CodeOffset',x.get('Offset')))
    if i in('Return','EndOfScript','PopExecutionFlow','Nothing','Self','True','False','NoObject','Tracepoint','WireTracepoint'): return i
    if 'Jump' in i: return 'goto '+str(x.get('CodeOffset') or e(x.get('CodeOffsetExpression') or x.get('OffsetExpression')))
    if 'Value' in x: return s(x['Value'])
    r={k:v for k,v in x.items() if k not in('Inst','Token','StatementIndex','$type')}; return i+'<'+' '.join(f'{k}:{e(v) if isinstance(v,dict) and ("Inst" in v or "Token" in v) else [e(q) for q in v] if isinstance(v,list) else s(v)}' for k,v in r.items())[:400]+'>'
for x in d:
    t,n=x.get('Type'),x.get('Name'); code=x.get('ScriptBytecode')
    if code is not None:
        if mode in('code','all') and code and not(flt and not flt.search(n)):
            print(f'\nFUNC {n}'); 
            for c in code: 
                l=e(c); 
                if l not in('Tracepoint','WireTracepoint','Nothing'): print(f"  {c.get('StatementIndex','')}: {l[:420]}")
    elif mode in('props','all'):
        p={k:v for k,v in (x.get('Properties') or {}).items() if k not in SK}
        if p and not(flt and not flt.search(n+' '+str(t))): print(f'{t} {n}: '+' | '.join(f'{k}={s(v,1200)}' for k,v in p.items())[:1800])
